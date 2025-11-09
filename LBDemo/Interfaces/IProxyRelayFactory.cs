using System.Net.Sockets;

namespace LBDemo.Interfaces;

public interface IProxyRelayFactory
{
    IProxyRelay Create(Socket clientSocket, Socket backendSocket, Server server);
}
