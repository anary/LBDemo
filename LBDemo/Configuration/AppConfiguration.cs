namespace LBDemo.Configuration;

public class AppConfiguration
{
    public LoadBalancerConfig LoadBalancer { get; set; } = new();
    public List<ServerConfig> BackendServers { get; set; } = [];
}

public class LoadBalancerConfig
{
    public int Port { get; set; } = 8080;
}

public class ServerConfig
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
}
