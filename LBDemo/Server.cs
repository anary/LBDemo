using System.Net;
using System.Runtime.CompilerServices;

namespace LBDemo;
public class Server
{
    private volatile IPEndPoint? _cachedEndPoint;
    public IPEndPoint? CachedEndPoint => _cachedEndPoint;

    private volatile bool _isHealthy;
    public bool IsHealthy
    {
        get => _isHealthy;
        set => _isHealthy = value;
    }

    public string Host { get; }
    public int Port { get; }

    private int _activeConnections = 0;
    public int ActiveConnections => _activeConnections;

    public Server(string host, int port)
    {
        this.Host = host;
        this.Port = port;
        this._isHealthy = false;
        this._cachedEndPoint = null;
    }

    public void SetEndPoint(IPEndPoint? endPoint)
    {
        _cachedEndPoint = endPoint;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void IncrementConnections()
    {
        Interlocked.Increment(ref _activeConnections);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void DecrementConnections()
    {
        Interlocked.Decrement(ref _activeConnections);
    }

    public override string ToString()
    {
        return $"{Host}:{Port} (Active: {ActiveConnections}, Status: {(IsHealthy ? "Online" : "Offline")})";
    }
}
