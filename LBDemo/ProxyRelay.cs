using LBDemo.Interfaces;
using LBDemo.Logging;
using System.Buffers;
using System.Net.Sockets;
using System.Runtime.CompilerServices;

namespace LBDemo;

internal class ProxyRelay : IProxyRelay
{
    private readonly Socket _clientSocket;
    private readonly Socket _backendSocket;
    private readonly Server _server;
    private readonly ILoadBalancerLogger _logger;
    private const int BUFFER_SIZE = 65536; // 64KB

    public ProxyRelay(Socket clientSocket, Socket backendSocket, Server server, ILoadBalancerLogger logger)
    {
        _clientSocket = clientSocket ?? throw new ArgumentNullException(nameof(clientSocket));
        _backendSocket = backendSocket ?? throw new ArgumentNullException(nameof(backendSocket));
        _server = server ?? throw new ArgumentNullException(nameof(server)); ;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        ConfigureSocket(_clientSocket);
        ConfigureSocket(_backendSocket);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ConfigureSocket(Socket socket)
    {
        // Disable for lower latency
        socket.NoDelay = true;

        socket.SendBufferSize = 65536;
        socket.ReceiveBufferSize = 65536;
    }

    public async Task StartAsync()
    {
        using var cts = new CancellationTokenSource();

        try
        {
            _logger.LogProxyRelayStarted(_server);

            var clientToBackend = RelayAsync(_clientSocket, _backendSocket, cts.Token);
            var backendToClient = RelayAsync(_backendSocket, _clientSocket, cts.Token);

            await Task.WhenAny(clientToBackend, backendToClient);

            cts.Cancel();
        }
        catch (Exception ex)
        {
            _logger.LogProxyRelayError(_server, ex.Message);
        }
        finally
        {
            _logger.LogProxyRelayClosing(_server);
            CloseSocket(_clientSocket);
            CloseSocket(_backendSocket);

            _server.DecrementConnections();
            _logger.LogConnectionClosed(_server);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void CloseSocket(Socket socket)
    {
        try
        {
            if (socket.Connected)
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            socket.Close();
        }
        catch { }
    }

    private static async Task RelayAsync(Socket source, Socket destination, CancellationToken token)
    {
        byte[] buffer = ArrayPool<byte>.Shared.Rent(BUFFER_SIZE);
        try
        {
            var bufferSegment = new ArraySegment<byte>(buffer, 0, BUFFER_SIZE);

            while (!token.IsCancellationRequested)
            {
                int bytesReceived;
                try
                {
                    if (!source.Connected || !destination.Connected)
                        break;

                    bytesReceived = await source.ReceiveAsync(bufferSegment, SocketFlags.None, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (SocketException)
                {
                    break;
                }

                if (bytesReceived == 0)
                {
                    break;
                }

                try
                {
                    var sendSegment = new ArraySegment<byte>(buffer, 0, bytesReceived);
                    await destination.SendAsync(sendSegment, SocketFlags.None, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (SocketException)
                {
                    break;
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
