using LBDemo.Logging;
using Moq;
using System.Net.Sockets;

namespace LBDemo.Tests;

public class ProxyRelayTests
{
    private readonly Mock<ILoadBalancerLogger> _mockLogger;
    private readonly Server _testServer;

    public ProxyRelayTests()
    {
        _mockLogger = new Mock<ILoadBalancerLogger>();
        _testServer = new Server("127.0.0.1", 8001);
    }

    [Fact]
    public void Constructor_ShouldConfigureSocketProperties()
    {
        // Arrange
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        // Act
        var relay = new ProxyRelay(clientSocket, backendSocket, _testServer, _mockLogger.Object);

        // Assert
        Assert.NotNull(relay);
        Assert.True(clientSocket.NoDelay);
        Assert.Equal(65536, clientSocket.SendBufferSize);
        Assert.Equal(65536, clientSocket.ReceiveBufferSize);
        Assert.True(backendSocket.NoDelay);
        Assert.Equal(65536, backendSocket.SendBufferSize);
        Assert.Equal(65536, backendSocket.ReceiveBufferSize);
    }

    [Fact]
    public void Constructor_WithNullClientSocket_ShouldThrow()
    {
        // Arrange
        Socket? clientSocket = null;
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new ProxyRelay(clientSocket!, backendSocket, _testServer, _mockLogger.Object));
    }

    [Fact]
    public void Constructor_WithNullBackendSocket_ShouldThrow()
    {
        // Arrange
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        Socket? backendSocket = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
       new ProxyRelay(clientSocket, backendSocket!, _testServer, _mockLogger.Object));
    }

    [Fact]
    public void Constructor_WithNullServer_ShouldThrow()
    {
        // Arrange
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
      new ProxyRelay(clientSocket, backendSocket, null!, _mockLogger.Object));
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrow()
    {
        // Arrange
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
   new ProxyRelay(clientSocket, backendSocket, _testServer, null!));
    }

    [Fact]
    public async Task StartAsync_WithDisconnectedSockets_CompletesQuickly()
    {
        // Arrange
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var relay = new ProxyRelay(clientSocket, backendSocket, _testServer, _mockLogger.Object);

        // Act
        var startTime = DateTime.UtcNow;
        await relay.StartAsync();
        var duration = DateTime.UtcNow - startTime;

        // Assert - Should complete quickly (< 1 second)
        Assert.True(duration.TotalMilliseconds < 1000);
        _mockLogger.Verify(l => l.LogProxyRelayStarted(_testServer), Times.Once);
        _mockLogger.Verify(l => l.LogProxyRelayClosing(_testServer), Times.Once);
        _mockLogger.Verify(l => l.LogConnectionClosed(_testServer), Times.Once);
    }

    [Fact]
    public async Task StartAsync_DecrementsServerConnections()
    {
        // Arrange
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        _testServer.IncrementConnections();
        var initialCount = _testServer.ActiveConnections;

        var relay = new ProxyRelay(clientSocket, backendSocket, _testServer, _mockLogger.Object);

        // Act
        await relay.StartAsync();

        // Assert
        Assert.Equal(initialCount - 1, _testServer.ActiveConnections);
    }

    [Fact]
    public async Task StartAsync_LogsAllRequiredEvents()
    {
        // Arrange
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var relay = new ProxyRelay(clientSocket, backendSocket, _testServer, _mockLogger.Object);

        // Act
        await relay.StartAsync();

        // Assert
        _mockLogger.Verify(l => l.LogProxyRelayStarted(_testServer), Times.Once);
        _mockLogger.Verify(l => l.LogProxyRelayClosing(_testServer), Times.Once);
        _mockLogger.Verify(l => l.LogConnectionClosed(_testServer), Times.Once);
    }

    [Fact]
    public void SocketConfiguration_NoDelay_IsEnabled()
    {
        // Arrange & Act
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var relay = new ProxyRelay(clientSocket, backendSocket, _testServer, _mockLogger.Object);

        // Assert
        Assert.True(clientSocket.NoDelay);
        Assert.True(backendSocket.NoDelay);
    }

    [Fact]
    public void SocketConfiguration_BufferSizes_AreSet()
    {
        // Arrange & Act
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var backendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var relay = new ProxyRelay(clientSocket, backendSocket, _testServer, _mockLogger.Object);

        // Assert
        Assert.Equal(65536, clientSocket.SendBufferSize);
        Assert.Equal(65536, clientSocket.ReceiveBufferSize);
        Assert.Equal(65536, backendSocket.SendBufferSize);
        Assert.Equal(65536, backendSocket.ReceiveBufferSize);
    }
}
