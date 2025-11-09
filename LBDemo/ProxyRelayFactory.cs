using LBDemo.Interfaces;
using LBDemo.Logging;
using System.Net.Sockets;

namespace LBDemo;

/// <summary>
/// Wapper for creating ProxyRelay instances with injected logger.
/// </summary>
public class ProxyRelayFactory : IProxyRelayFactory
{
    private readonly ILoadBalancerLogger _logger;

    public ProxyRelayFactory(ILoadBalancerLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IProxyRelay Create(Socket clientSocket, Socket backendSocket, Server server)
    {
        return new ProxyRelay(clientSocket, backendSocket, server, _logger);
    }
}
