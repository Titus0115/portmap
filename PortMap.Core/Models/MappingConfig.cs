using System.Text.Json.Serialization;

namespace PortMap.Core.Models;

public class MappingConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("localPort")]
    public int LocalPort { get; set; }
    
    [JsonPropertyName("remotePort")]
    public int RemotePort { get; set; }
    
    [JsonPropertyName("localHost")]
    public string LocalHost { get; set; } = "127.0.0.1";
    
    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; } = true;
    
    [JsonPropertyName("isRunning")]
    public bool IsRunning { get; set; }
    
    [JsonIgnore]
    public long BytesSent { get; set; }
    
    [JsonIgnore]
    public long BytesReceived { get; set; }
    
    [JsonIgnore]
    public int ActiveConnections { get; set; }
    
    [JsonIgnore]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
