using System.Collections.Concurrent;
using System.Net.Sockets;
using PortMap.Core.Messages;
using PortMap.Core.Models;
using PortMap.Core.Network;

namespace portmap.Services;

public class PortMapClient : IDisposable
{
    private TcpClient? _client;
    private NetworkStream? _stream;
    private string? _serverHost;
    private int _serverPort;
    private readonly ConcurrentDictionary<string, MappingConfig> _mappings = new();
    private readonly ConcurrentDictionary<string, Task> _dataConnections = new();
    private CancellationTokenSource? _cts;
    private bool _isConnected;
    private readonly object _lock = new();
    
    public bool IsConnected => _isConnected;
    public IReadOnlyDictionary<string, MappingConfig> Mappings => _mappings;
    
    public event Action? ConnectionStatusChanged;
    public event Action<string>? MappingCreated;
    public event Action<string>? MappingRemoved;
    public event Action? MappingListUpdated;
    public event Action<string>? ErrorOccurred;
    
    public async Task<bool> ConnectAsync(string host, int port)
    {
        try
        {
            lock (_lock)
            {
                if (_isConnected) return true;
            }
            
            _serverHost = host;
            _serverPort = port;
            _cts = new CancellationTokenSource();
            
            _client = new TcpClient();
            await _client.ConnectAsync(host, port, _cts.Token);
            _stream = _client.GetStream();
            
            _isConnected = true;
            ConnectionStatusChanged?.Invoke();
            
            _ = ReceiveMessagesAsync(_cts.Token);
            _ = HeartbeatLoopAsync(_cts.Token);
            
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"连接失败: {ex.Message}");
            Disconnect();
            return false;
        }
    }
    
    public void Disconnect()
    {
        lock (_lock)
        {
            if (!_isConnected) return;
            
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            
            try { _stream?.Close(); } catch { }
            try { _client?.Close(); } catch { }
            
            _stream = null;
            _client = null;
            _isConnected = false;
            
            foreach (var mapping in _mappings.Values)
            {
                mapping.IsRunning = false;
            }
            
            ConnectionStatusChanged?.Invoke();
            MappingListUpdated?.Invoke();
        }
    }
    
    public async Task<bool> CreateMappingAsync(MappingConfig config)
    {
        if (!_isConnected || _stream == null)
        {
            ErrorOccurred?.Invoke("未连接到服务器");
            return false;
        }
        
        try
        {
            var message = new Message { Type = MessageType.CreateMapping };
            message.SetPayload(config);
            await MessageProtocol.WriteMessageAsync(_stream, message);
            
            var response = await WaitForResponseAsync(MessageType.CreateMappingAck, MessageType.Error);
            if (response == null)
            {
                ErrorOccurred?.Invoke("创建映射超时");
                return false;
            }
            
            if (response.Type == MessageType.Error)
            {
                ErrorOccurred?.Invoke(response.Payload ?? "创建映射失败");
                return false;
            }
            
            config.IsRunning = true;
            _mappings.TryAdd(config.Id, config);
            MappingCreated?.Invoke(config.Id);
            MappingListUpdated?.Invoke();
            
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"创建映射失败: {ex.Message}");
            return false;
        }
    }
    
    public async Task<bool> RemoveMappingAsync(string mappingId)
    {
        if (!_isConnected || _stream == null)
        {
            ErrorOccurred?.Invoke("未连接到服务器");
            return false;
        }
        
        try
        {
            var message = new Message
            {
                Type = MessageType.RemoveMapping,
                Payload = mappingId
            };
            await MessageProtocol.WriteMessageAsync(_stream, message);
            
            var response = await WaitForResponseAsync(MessageType.RemoveMappingAck, MessageType.Error);
            if (response == null)
            {
                ErrorOccurred?.Invoke("删除映射超时");
                return false;
            }
            
            if (response.Type == MessageType.Error)
            {
                ErrorOccurred?.Invoke(response.Payload ?? "删除映射失败");
                return false;
            }
            
            _mappings.TryRemove(mappingId, out _);
            MappingRemoved?.Invoke(mappingId);
            MappingListUpdated?.Invoke();
            
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"删除映射失败: {ex.Message}");
            return false;
        }
    }
    
    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _isConnected && _stream != null)
        {
            try
            {
                var message = await MessageProtocol.ReadMessageAsync(_stream, cancellationToken);
                if (message == null) break;
                
                await HandleMessageAsync(message);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    Disconnect();
                }
                break;
            }
        }
    }
    
    private async Task HandleMessageAsync(Message message)
    {
        switch (message.Type)
        {
            case MessageType.HeartbeatAck:
                break;
                
            case MessageType.NewConnection:
                await HandleNewConnectionAsync(message);
                break;
                
            case MessageType.Error:
                ErrorOccurred?.Invoke(message.Payload ?? "服务器返回错误");
                break;
        }
    }
    
    private async Task HandleNewConnectionAsync(Message message)
    {
        var payload = message.GetPayload<Dictionary<string, string>>();
        if (payload == null) return;
        
        if (!payload.TryGetValue("MappingId", out var mappingId) ||
            !payload.TryGetValue("ConnectionId", out var connectionId))
            return;
        
        if (!_mappings.TryGetValue(mappingId, out var mapping))
            return;
        
        var task = Task.Run(() => HandleDataConnectionAsync(mapping, connectionId));
        _dataConnections.TryAdd(connectionId, task);
    }
    
    private async Task HandleDataConnectionAsync(MappingConfig mapping, string connectionId)
    {
        TcpClient? localClient = null;
        NetworkStream? localStream = null;
        
        try
        {
            mapping.ActiveConnections++;
            MappingListUpdated?.Invoke();
            
            localClient = new TcpClient();
            await localClient.ConnectAsync(mapping.LocalHost, mapping.LocalPort);
            localStream = localClient.GetStream();
            
            var ackPayload = new { MappingId = mapping.Id, ConnectionId = connectionId };
            var ackMessage = new Message { Type = MessageType.NewConnection };
            ackMessage.SetPayload(ackPayload);
            
            if (_stream != null)
            {
                await MessageProtocol.WriteMessageAsync(_stream, ackMessage);
            }
            
            var forwarder = new StreamForwarder(
                _stream!,
                localStream,
                bytes =>
                {
                    mapping.BytesReceived += bytes;
                    MappingListUpdated?.Invoke();
                }
            );
            
            await forwarder.StartForwardingAsync();
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"数据连接错误: {ex.Message}");
        }
        finally
        {
            mapping.ActiveConnections--;
            MappingListUpdated?.Invoke();
            
            try { localStream?.Close(); } catch { }
            try { localClient?.Close(); } catch { }
            
            _dataConnections.TryRemove(connectionId, out _);
        }
    }
    
    private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _isConnected && _stream != null)
        {
            try
            {
                await Task.Delay(30000, cancellationToken);
                
                if (!cancellationToken.IsCancellationRequested)
                {
                    var heartbeat = new Message { Type = MessageType.Heartbeat };
                    await MessageProtocol.WriteMessageAsync(_stream, heartbeat, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    Disconnect();
                }
                break;
            }
        }
    }
    
    private async Task<Message?> WaitForResponseAsync(params MessageType[] expectedTypes)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        
        while (!cts.Token.IsCancellationRequested && _stream != null)
        {
            try
            {
                var message = await MessageProtocol.ReadMessageAsync(_stream, cts.Token);
                if (message == null) return null;
                
                if (expectedTypes.Contains(message.Type))
                {
                    return message;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
        
        return null;
    }
    
    public void Dispose()
    {
        Disconnect();
    }
}
