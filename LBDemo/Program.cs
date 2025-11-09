using LBDemo.Configuration;
using LBDemo.Logging;
using Microsoft.Extensions.Configuration;

namespace LBDemo
{
    class Program
    {
        static async Task Main(string[] args)
        {
            AppConfiguration appConfig = GetAppConfig(args);
            // Validate configuration
            if (appConfig.BackendServers == null || appConfig.BackendServers.Count == 0)
            {
                Console.WriteLine("ERROR: No backend servers configured!");
                return;
            }

            var logger = new LoadBalancerLogger();
            var proxyRelayFactory = new ProxyRelayFactory(logger);
            List<Server> backendServers = GenerateServersFromConfig(appConfig);

            ConsoleServersToClient(appConfig, backendServers);

            using LoadBalancer lb = new LoadBalancer(backendServers, logger, proxyRelayFactory);
            await lb.StartAsync(appConfig.LoadBalancer.Port);
        }

        #region private methods
        private static void ConsoleServersToClient(AppConfiguration appConfig, List<Server> backendServers)
        {
            for (int i = 0; i < backendServers.Count; i++)
            {
                Console.WriteLine($"  [{i + 1}] {appConfig.BackendServers[i].Host}:{appConfig.BackendServers[i].Port}");
            }
            Console.WriteLine();
        }

        private static List<Server> GenerateServersFromConfig(AppConfiguration appConfig)
        {
            var backendServers = appConfig.BackendServers
                .Select(s => new Server(s.Host, s.Port))
                .ToList();

            Console.WriteLine($"Backend servers: {backendServers.Count}");
            return backendServers;
        }

        private static AppConfiguration GetAppConfig(string[] args)
        {
            // Build configuration using IConfigurationRoot
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddEnvironmentVariables()
                .AddCommandLine(args)
                .Build();
            var appConfig = new AppConfiguration();
            configuration.Bind(appConfig);
            return appConfig;
        }
        #endregion
    }
}
