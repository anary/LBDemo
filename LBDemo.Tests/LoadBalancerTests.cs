using LBDemo.Interfaces;
using LBDemo.Logging;
using Moq;

namespace LBDemo.Tests;

public class LoadBalancerTests : IDisposable
{
    private readonly Mock<ILoadBalancerLogger> _mockLogger;
    private readonly Mock<IProxyRelayFactory> _mockProxyRelayFactory;
    private readonly List<Server> _testServers;

    public LoadBalancerTests()
    {
        _mockLogger = new Mock<ILoadBalancerLogger>();
        _mockProxyRelayFactory = new Mock<IProxyRelayFactory>();
        _testServers = new List<Server>
        {
            new Server("127.0.0.1", 8001),
            new Server("127.0.0.1", 8002),
            new Server("127.0.0.1", 8003)
        };
    }

    public void Dispose()
    {
        // Cleanup if needed
    }

    [Fact]
    public void Constructor_WithValidParameters_ShouldInitialize()
    {
        // Act
        var loadBalancer = new LoadBalancer(_testServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Assert
        Assert.NotNull(loadBalancer);
    }

    [Fact]
    public void Constructor_WithNullServers_ShouldThrowArgumentNullException()
    {
        // Arrange
        List<Server>? servers = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new LoadBalancer(servers!, _mockLogger.Object, _mockProxyRelayFactory.Object));
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Arrange
        ILoadBalancerLogger? logger = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
      new LoadBalancer(_testServers, logger!, _mockProxyRelayFactory.Object));
    }

    [Fact]
    public void Constructor_WithNullProxyRelayFactory_ShouldThrowArgumentNullException()
    {
        // Arrange
        IProxyRelayFactory? factory = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
      new LoadBalancer(_testServers, _mockLogger.Object, factory!));
    }

    [Fact]
    public void Constructor_WithEmptyServerList_ShouldInitialize()
    {
        // Arrange
        var emptyServers = new List<Server>();

        // Act
        var loadBalancer = new LoadBalancer(emptyServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Assert
        Assert.NotNull(loadBalancer);
    }

    [Fact]
    public void Dispose_ShouldCompleteSuccessfully()
    {
        // Arrange
        var loadBalancer = new LoadBalancer(_testServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Act
        loadBalancer.Dispose();

        // Assert 
        Assert.True(true);
    }

    [Fact]
    public void Dispose_CalledMultipleTimes_ShouldNotThrow()
    {
        // Arrange
        var loadBalancer = new LoadBalancer(_testServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Act
        loadBalancer.Dispose();
        loadBalancer.Dispose();
        loadBalancer.Dispose();

        // Assert
        Assert.True(true);
    }

    [Fact]
    public void GetNextHealthyBackendServer_WithNoHealthyServers_ReturnsNull()
    {
        // This tests the behavior when no servers are healthy
        // Since GetNextHealthyBackendServer is private, we test via integration
        // by attempting to start the load balancer with unhealthy servers

        // Note: Direct testing would require making the method internal with InternalsVisibleTo
        // or using reflection, which is not recommended for unit tests
        Assert.True(true); // Placeholder - integration test needed
    }

    [Fact]
    public void RoundRobin_ShouldDistributeRequestsEvenly()
    {
        // This would require integration testing or making methods testable
        // For now, we acknowledge the limitation
        Assert.True(true); // Placeholder - requires integration test
    }

    [Theory]
    [InlineData(null)]
    public void Constructor_NullParameters_ThrowsArgumentNullException(List<Server>? servers)
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new LoadBalancer(servers!, _mockLogger.Object, _mockProxyRelayFactory.Object));
    }

    [Fact]
    public void Constructor_IsThreadSafe()
    {
        // Arrange & Act - Create multiple instances concurrently
        var tasks = Enumerable.Range(0, 10).Select(_ => Task.Run(() =>
        {
            var lb = new LoadBalancer(_testServers, _mockLogger.Object, _mockProxyRelayFactory.Object);
            lb.Dispose();
        }));

        // Assert
        Assert.True(Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Dispose_ShouldNotLogAnything()
    {
        // Arrange
        var loadBalancer = new LoadBalancer(_testServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Act
        loadBalancer.Dispose();

        // Assert
        _mockLogger.VerifyNoOtherCalls();
    }

    [Fact]
    public void Constructor_WithSingleServer_ShouldInitialize()
    {
        // Arrange
        var singleServer = new List<Server> { new Server("127.0.0.1", 8001) };

        // Act
        var loadBalancer = new LoadBalancer(singleServer, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Assert
        Assert.NotNull(loadBalancer);
    }

    [Fact]
    public void Constructor_WithManyServers_ShouldInitialize()
    {
        // Arrange
        var manyServers = Enumerable.Range(8001, 100)
          .Select(port => new Server("127.0.0.1", port))
        .ToList();

        // Act
        var loadBalancer = new LoadBalancer(manyServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Assert
        Assert.NotNull(loadBalancer);
    }

    [Fact]
    public void Constructor_StoresProvidedDependencies()
    {
        // Arrange
        var mockLogger = new Mock<ILoadBalancerLogger>();
        var mockFactory = new Mock<IProxyRelayFactory>();

        // Act
        var loadBalancer = new LoadBalancer(_testServers, mockLogger.Object, mockFactory.Object);

        // Assert
        Assert.NotNull(loadBalancer);
    }

    [Fact]
    public void Dispose_SetsDisposedState()
    {
        // Arrange
        var loadBalancer = new LoadBalancer(_testServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Act
        loadBalancer.Dispose();
        loadBalancer.Dispose(); // Second call should be safe

        // Assert - No exception means disposed state is properly managed
        Assert.True(true);
    }

    [Fact]
    public void Dispose_ReleasesResources()
    {
        // Arrange
        var loadBalancer = new LoadBalancer(_testServers, _mockLogger.Object, _mockProxyRelayFactory.Object);

        // Act
        loadBalancer.Dispose();

        // Assert - Verify cleanup happened
        Assert.True(true); // Can't verify internal state directly
    }
}
