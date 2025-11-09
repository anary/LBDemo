using System.Net;

namespace LBDemo.Logging;

public interface ILoadBalancerLogger
{
    void LogLoadBalancerStarted(int port, string algorithm);
    void LogLoadBalancerError(string operation, Exception ex);
    void LogConnectionAccepted(EndPoint? remoteEndPoint);
    void LogConnectionForwarded(EndPoint? clientEndPoint, Server server);
    void LogConnectionRejected(EndPoint? clientEndPoint, string reason);
    void LogConnectionClosed(Server server);
    void LogConnectionFailed(EndPoint? clientEndPoint, Server server, string error);
    void LogHealthCheckStarted();
    void LogHealthCheckCompleted();
    void LogServerStatusChanged(Server server, bool isHealthy);
    void LogHealthCheckError(Server server, string error);
    void LogDnsResolutionError(string host, string error);
    void LogProxyRelayStarted(Server server);
    void LogProxyRelayError(Server server, string error);
    void LogProxyRelayClosing(Server server);
}
