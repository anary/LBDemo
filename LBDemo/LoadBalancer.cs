using LBDemo.Interfaces;
using LBDemo.Logging;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;

namespace LBDemo
{
    public class LoadBalancer : IDisposable
    {
        private readonly List<Server> _servers;
        private readonly ILoadBalancerLogger _logger;
        private readonly IProxyRelayFactory _proxyRelayFactory;
        private readonly object _lock = new();
        private TcpListener? _listener;
        private Timer? _healthCheckTimer;
        private const int HEALTH_CHECK_INTERVAL_MS = 5000;
        private const int HEALTH_CHECK_TIMEOUT_MS = 1000;
        private int _roundRobinIndex = -1;
        private volatile Server[]? _healthyServersCache;
        private bool _disposed = false;

        public LoadBalancer(
            List<Server> servers,
            ILoadBalancerLogger logger,
            IProxyRelayFactory proxyRelayFactory)
        {
            _servers = servers ?? throw new ArgumentNullException(nameof(servers)); ;
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _proxyRelayFactory = proxyRelayFactory ?? throw new ArgumentNullException(nameof(proxyRelayFactory));
            _healthyServersCache = [];
        }

        public async Task StartAsync(int port)
        {
            _healthCheckTimer = new Timer(HealthCheckCallback, null, 0, HEALTH_CHECK_INTERVAL_MS);
            _listener = new TcpListener(IPAddress.Any, port);

            _listener.Server.NoDelay = true;

            _listener.Start(100); // Allow backlog of 100 connections
            _logger.LogLoadBalancerStarted(port, "Round Robin - Optimized");

            while (true)
            {
                try
                {
                    Socket clientSocket = await _listener.AcceptSocketAsync();
                    _logger.LogConnectionAccepted(clientSocket.RemoteEndPoint);

                    // Fire and forget - handle client connection asynchronously
                    _ = HandleClientAsync(clientSocket);
                }
                catch (Exception ex)
                {
                    _logger.LogLoadBalancerError("accepting connection", ex);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _healthCheckTimer?.Dispose();
            _listener?.Stop();

            _disposed = true;
        }

        private async Task HandleClientAsync(Socket clientSocket)
        {
            Server? backendServer = GetNextHealthyBackendServer();
            if (backendServer == null || backendServer.CachedEndPoint == null)
            {
                _logger.LogConnectionRejected(clientSocket.RemoteEndPoint,
             "No available healthy backends");
                CloseSocket(clientSocket);
                return;
            }

            _logger.LogConnectionForwarded(clientSocket.RemoteEndPoint, backendServer);

            // *** OPTIMIZATION: Reuse socket creation pattern ***
            Socket backendSocket = new Socket(
          backendServer.CachedEndPoint.AddressFamily,
          SocketType.Stream,
                  ProtocolType.Tcp);

            try
            {
                backendServer.IncrementConnections();

                // *** OPTIMIZATION: Set connect timeout ***
                var connectTask = backendSocket.ConnectAsync(backendServer.CachedEndPoint);
                var timeoutTask = Task.Delay(5000);

                if (await Task.WhenAny(connectTask, timeoutTask) == timeoutTask)
                {
                    throw new TimeoutException("Backend connection timeout");
                }

                await connectTask;

                IProxyRelay relay = _proxyRelayFactory.Create(clientSocket, backendSocket, backendServer);
                await relay.StartAsync();
            }
            catch (Exception ex)
            {
                _logger.LogConnectionFailed(clientSocket.RemoteEndPoint, backendServer, ex.Message);
                backendServer.DecrementConnections();
                CloseSocket(clientSocket);
                CloseSocket(backendSocket);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void CloseSocket(Socket socket)
        {
            try { socket.Close(); } catch { }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Server? GetNextHealthyBackendServer()
        {
            var healthyServers = _healthyServersCache;

            if (healthyServers == null || healthyServers.Length == 0)
            {
                return null;
            }

            // round-robin using Interlocked
            int index = Interlocked.Increment(ref _roundRobinIndex);

            // Use modulo to wrap around (works even with negative overflow)
            int serverIndex = (index & 0x7FFFFFFF) % healthyServers.Length;

            return healthyServers[serverIndex];
        }

        private void UpdateHealthyServersCache()
        {
            lock (_lock)
            {
                var healthy = _servers.Where(s => s.IsHealthy && s.CachedEndPoint != null).ToArray();
                _healthyServersCache = healthy;
            }
        }

        private async void HealthCheckCallback(object? state)
        {
            _logger.LogHealthCheckStarted();

            List<Server> serversToCheck;
            lock (_lock)
            {
                serversToCheck = new List<Server>(_servers);
            }

            var healthCheckTasks = serversToCheck.Select(async server =>
              {
                  bool isAlive = await CheckServerHealthAsync(server);
                  return (server, isAlive);
              }).ToArray();

            var results = await Task.WhenAll(healthCheckTasks);

            bool hasChanges = false;
            foreach (var (server, isAlive) in results)
            {
                if (UpdateServerStatus(server, isAlive))
                {
                    hasChanges = true;
                }
            }

            if (hasChanges)
            {
                UpdateHealthyServersCache();
            }

            _logger.LogHealthCheckCompleted();
        }

        private async Task<bool> CheckServerHealthAsync(Server server)
        {
            IPEndPoint endPoint;
            try
            {
                // Try to reuse cached endpoint first
                if (server.CachedEndPoint != null)
                {
                    endPoint = server.CachedEndPoint;
                }
                else
                {
                    IPAddress[] addresses = await Dns.GetHostAddressesAsync(server.Host);
                    if (addresses.Length == 0)
                    {
                        _logger.LogDnsResolutionError(server.Host, "No addresses resolved");
                        return false;
                    }
                    endPoint = new IPEndPoint(addresses[0], server.Port);
                }
            }
            catch (Exception ex)
            {
                _logger.LogDnsResolutionError(server.Host, ex.Message);
                return false;
            }

            try
            {
                using Socket checkSocket = new Socket(endPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);

                checkSocket.NoDelay = true;
                await checkSocket.ConnectAsync(endPoint).WaitAsync(TimeSpan.FromMilliseconds(HEALTH_CHECK_TIMEOUT_MS));
                checkSocket.Close();
                server.SetEndPoint(endPoint);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogHealthCheckError(server, ex.Message);
                return false;
            }
        }

        private bool UpdateServerStatus(Server server, bool isAlive)
        {
            lock (_lock)
            {
                foreach (var s in _servers)
                {
                    if (s.Host == server.Host && s.Port == server.Port)
                    {
                        if (s.IsHealthy != isAlive)
                        {
                            s.IsHealthy = isAlive;
                            _logger.LogServerStatusChanged(s, isAlive);
                            if (!isAlive)
                            {
                                s.SetEndPoint(null);
                            }
                            return true; // Status changed
                        }
                        break;
                    }
                }
                return false; // No change
            }
        }
    }
}
