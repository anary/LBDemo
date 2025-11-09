using System.Net;

namespace LBDemo.Logging;

public class LoadBalancerLogger : ILoadBalancerLogger
{
    public void LogLoadBalancerStarted(int port, string algorithm)
    {
        Console.WriteLine($"[INFO] Load Balancer started (Algorithm: {algorithm}) listening on port {port}");
    }

    public void LogLoadBalancerError(string operation, Exception ex)
    {
        Console.WriteLine($"[ERROR] LoadBalancer - Error during {operation}: {ex.Message}");
    }

    public void LogConnectionAccepted(EndPoint? remoteEndPoint)
    {
        Console.WriteLine($"[INFO] Connection accepted from {remoteEndPoint}");
    }

    public void LogConnectionForwarded(EndPoint? clientEndPoint, Server server)
    {
        Console.WriteLine($"[INFO] {clientEndPoint} -> Forwarding to {server}");
    }

    public void LogConnectionRejected(EndPoint? clientEndPoint, string reason)
    {
        Console.WriteLine($"[WARN] {clientEndPoint} -> Rejected: {reason}");
    }

    public void LogConnectionClosed(Server server)
    {
        Console.WriteLine($"[INFO] Connection to {server} closed");
    }

    public void LogConnectionFailed(EndPoint? clientEndPoint, Server server, string error)
    {
        Console.WriteLine($"[ERROR] {clientEndPoint} -> Failed to connect to {server}: {error}");
    }

    // Health Checks
    public void LogHealthCheckStarted()
    {
        Console.WriteLine($"[DEBUG] Running health checks...");
    }

    public void LogHealthCheckCompleted()
    {
        Console.WriteLine($"[DEBUG] Health checks completed");
    }

    public void LogServerStatusChanged(Server server, bool isHealthy)
    {
        var status = isHealthy ? "Online" : "Offline";
        var level = isHealthy ? "INFO" : "WARN";
        Console.WriteLine($"[{level}] Server {server} is now {status}");
    }

    public void LogHealthCheckError(Server server, string error)
    {
        Console.WriteLine($"[DEBUG] Health check failed for {server}: {error}");
    }

    public void LogDnsResolutionError(string host, string error)
    {
        Console.WriteLine($"[WARN] DNS resolution error for {host}: {error}");
    }

    public void LogProxyRelayStarted(Server server)
    {
        Console.WriteLine($"[DEBUG] Started relay for {server}");
    }

    public void LogProxyRelayError(Server server, string error)
    {
        Console.WriteLine($"[WARN] Proxy relay error for {server}: {error}");
    }

    public void LogProxyRelayClosing(Server server)
    {
        Console.WriteLine($"[DEBUG] Closing connection for {server}");
    }
}
