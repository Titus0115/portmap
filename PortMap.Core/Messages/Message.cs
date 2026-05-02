using System.Text.Json;
using System.Text.Json.Serialization;

namespace PortMap.Core.Messages;

public class Message
{
    [JsonPropertyName("type")]
    public MessageType Type { get; set; }
    
    [JsonPropertyName("payload")]
    public string? Payload { get; set; }
    
    public static Message? FromJson(string json)
    {
        return JsonSerializer.Deserialize<Message>(json);
    }
    
    public string ToJson()
    {
        return JsonSerializer.Serialize(this);
    }
    
    public T? GetPayload<T>() where T : class
    {
        if (Payload == null) return null;
        return JsonSerializer.Deserialize<T>(Payload);
    }
    
    public void SetPayload<T>(T payload) where T : class
    {
        Payload = JsonSerializer.Serialize(payload);
    }
}
