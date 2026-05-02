using System.Collections.Concurrent;
using System.Net.Sockets;
using PortMap.Core.Messages;
using PortMap.Core.Models;
using PortMap.Core.Network;

namespace PortMap.Server;

public class ClientSession : IDisposable
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly ConcurrentDictionary<string, MappingListener> _mappings = new();
    private readonly CancellationTokenSource _cts = new();
    private bool _isDisposed;
    private readonly string _sessionId;
    
    public string SessionId => _sessionId;
    public bool IsConnected => _client.Connected;
    
    public ClientSession(TcpClient client)
    {
        _client = client;
        _stream = client.GetStream();
        _sessionId = Guid.NewGuid().ToString("N");
    }
    
    public async Task StartAsync()
    {
        Console.WriteLine($"[Session {_sessionId}] 客户端已连接");
        
        try
        {
            while (!_cts.Token.IsCancellationRequested && _client.Connected)
            {
                var message = await MessageProtocol.ReadMessageAsync(_stream, _cts.Token);
                if (message == null) break;
                
                await HandleMessageAsync(message);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Session {_sessionId}] 错误: {ex.Message}");
        }
        finally
        {
            Dispose();
            Console.WriteLine($"[Session {_sessionId}] 客户端已断开");
        }
    }
    
    private async Task HandleMessageAsync(Message message)
    {
        switch (message.Type)
        {
            case MessageType.Heartbeat:
                await SendMessageAsync(new Message { Type = MessageType.HeartbeatAck });
                break;
                
            case MessageType.CreateMapping:
                await HandleCreateMappingAsync(message);
                break;
                
            case MessageType.RemoveMapping:
                await HandleRemoveMappingAsync(message);
                break;
                
            case MessageType.ListMappings:
                await HandleListMappingsAsync();
                break;
                
            case MessageType.Data:
                await HandleDataAsync(message);
                break;
                
            case MessageType.NewConnection:
                await HandleNewConnectionAckAsync(message);
                break;
        }
    }
    
    private async Task HandleCreateMappingAsync(Message message)
    {
        var config = message.GetPayload<MappingConfig>();
        if (config == null)
        {
            await SendErrorAsync("无效的映射配置");
            return;
        }
        
        if (_mappings.ContainsKey(config.Id))
        {
            await SendErrorAsync($"映射 {config.Id} 已存在");
            return;
        }
        
        try
        {
            var listener = new MappingListener(config);
            listener.OnNewConnection += (mappingId, connectionId) => 
                OnNewConnectionAsync(mappingId, connectionId);
            
            listener.Start();
            _mappings.TryAdd(config.Id, listener);
            
            var response = new Message
            {
                Type = MessageType.CreateMappingAck,
                Payload = config.Id
            };
            await SendMessageAsync(response);
            
            Console.WriteLine($"[Session {_sessionId}] 创建映射: {config.Name} (本地:{config.LocalPort} -> 远程:{config.RemotePort})");
        }
        catch (Exception ex)
        {
            await SendErrorAsync($"创建映射失败: {ex.Message}");
        }
    }
    
    private async Task HandleRemoveMappingAsync(Message message)
    {
        var mappingId = message.Payload;
        if (string.IsNullOrEmpty(mappingId))
        {
            await SendErrorAsync("无效的映射ID");
            return;
        }
        
        if (_mappings.TryRemove(mappingId, out var listener))
        {
            listener.Stop();
            listener.Dispose();
            
            var response = new Message
            {
                Type = MessageType.RemoveMappingAck,
                Payload = mappingId
            };
            await SendMessageAsync(response);
            
            Console.WriteLine($"[Session {_sessionId}] 移除映射: {mappingId}");
        }
        else
        {
            await SendErrorAsync($"映射 {mappingId} 不存在");
        }
    }
    
    private async Task HandleListMappingsAsync()
    {
        var statuses = _mappings.Values.Select(m => new MappingStatus
        {
            Id = m.MappingId,
            IsRunning = m.IsRunning,
            BytesSent = m.BytesSent,
            BytesReceived = m.BytesReceived,
            ActiveConnections = m.ActiveConnections
        }).ToList();
        
        var response = new Message { Type = MessageType.ListMappingsAck };
        response.SetPayload(statuses);
        await SendMessageAsync(response);
    }
    
    private Task OnNewConnectionAsync(string mappingId, string connectionId)
    {
        var payload = new { MappingId = mappingId, ConnectionId = connectionId };
        var message = new Message { Type = MessageType.NewConnection };
        message.SetPayload(payload);
        return SendMessageAsync(message);
    }
    
    private async Task HandleNewConnectionAckAsync(Message message)
    {
        var payload = message.GetPayload<Dictionary<string, string>>();
        if (payload == null) return;
        
        if (!payload.TryGetValue("MappingId", out var mappingId) ||
            !payload.TryGetValue("ConnectionId", out var connectionId))
            return;
        
        if (_mappings.TryGetValue(mappingId, out var listener))
        {
            _ = listener.HandleDataChannelAsync(connectionId, _stream);
        }
    }
    
    private Task HandleDataAsync(Message message)
    {
        return Task.CompletedTask;
    }
    
    private async Task SendMessageAsync(Message message)
    {
        if (!_client.Connected) return;
        await MessageProtocol.WriteMessageAsync(_stream, message, _cts.Token);
    }
    
    private async Task SendErrorAsync(string errorMessage)
    {
        var message = new Message
        {
            Type = MessageType.Error,
            Payload = errorMessage
        };
        await SendMessageAsync(message);
    }
    
    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        
        _cts.Cancel();
        
        foreach (var mapping in _mappings.Values)
        {
            mapping.Stop();
            mapping.Dispose();
        }
        _mappings.Clear();
        
        try { _stream.Close(); } catch { }
        try { _client.Close(); } catch { }
        
        _cts.Dispose();
    }
}
