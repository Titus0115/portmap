using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using PortMap.Core.Messages;
using PortMap.Core.Models;
using PortMap.Core.Network;

namespace PortMap.Server;

public class MappingListener : IDisposable
{
    private readonly TcpListener _listener;
    private readonly MappingConfig _config;
    private readonly ConcurrentDictionary<string, TcpClient> _activeConnections = new();
    private readonly ConcurrentDictionary<string, NetworkStream> _dataChannels = new();
    private readonly CancellationTokenSource _cts = new();
    private bool _isRunning;
    private readonly object _lock = new();
    
    public int RemotePort => _config.RemotePort;
    public string MappingId => _config.Id;
    public bool IsRunning => _isRunning;
    public long BytesSent => _config.BytesSent;
    public long BytesReceived => _config.BytesReceived;
    public int ActiveConnections => _activeConnections.Count;
    
    public event Func<string, string, Task>? OnNewConnection;
    public event Action<string>? OnConnectionClosed;
    
    public MappingListener(MappingConfig config)
    {
        _config = config;
        _listener = new TcpListener(IPAddress.Any, config.RemotePort);
    }
    
    public void Start()
    {
        lock (_lock)
        {
            if (_isRunning) return;
            
            _listener.Start();
            _isRunning = true;
            _config.IsRunning = true;
            _ = AcceptConnectionsAsync(_cts.Token);
            
            Console.WriteLine($"[Mapping {_config.Name}] 开始监听端口 {_config.RemotePort}");
        }
    }
    
    public void Stop()
    {
        lock (_lock)
        {
            if (!_isRunning) return;
            
            _cts.Cancel();
            _listener.Stop();
            
            foreach (var conn in _activeConnections.Values)
            {
                try { conn.Close(); } catch { }
            }
            _activeConnections.Clear();
            _dataChannels.Clear();
            
            _isRunning = false;
            _config.IsRunning = false;
            
            Console.WriteLine($"[Mapping {_config.Name}] 停止监听端口 {_config.RemotePort}");
        }
    }
    
    private async Task AcceptConnectionsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken);
                var connectionId = Guid.NewGuid().ToString("N");
                
                _activeConnections.TryAdd(connectionId, client);
                _config.ActiveConnections = _activeConnections.Count;
                
                Console.WriteLine($"[Mapping {_config.Name}] 新连接 {connectionId}");
                
                if (OnNewConnection != null)
                {
                    await OnNewConnection.Invoke(_config.Id, connectionId);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Mapping {_config.Name}] 接受连接错误: {ex.Message}");
            }
        }
    }
    
    public async Task HandleDataChannelAsync(string connectionId, NetworkStream dataStream)
    {
        if (!_activeConnections.TryGetValue(connectionId, out var client))
        {
            Console.WriteLine($"[Mapping {_config.Name}] 连接 {connectionId} 不存在");
            return;
        }
        
        _dataChannels.TryAdd(connectionId, dataStream);
        
        try
        {
            var clientStream = client.GetStream();
            
            var forwarder = new StreamForwarder(
                clientStream, 
                dataStream,
                bytes => 
                {
                    _config.BytesSent += bytes;
                },
                _cts.Token
            );
            
            await forwarder.StartForwardingAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Mapping {_config.Name}] 数据转发错误: {ex.Message}");
        }
        finally
        {
            _activeConnections.TryRemove(connectionId, out _);
            _dataChannels.TryRemove(connectionId, out _);
            _config.ActiveConnections = _activeConnections.Count;
            
            try { client.Close(); } catch { }
            try { dataStream.Close(); } catch { }
            
            OnConnectionClosed?.Invoke(connectionId);
            Console.WriteLine($"[Mapping {_config.Name}] 连接 {connectionId} 已关闭");
        }
    }
    
    public void Dispose()
    {
        Stop();
        _cts.Dispose();
    }
}
