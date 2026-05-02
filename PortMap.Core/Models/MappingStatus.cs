using System.Text.Json.Serialization;

namespace PortMap.Core.Models;

public class MappingStatus
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("localPort")]
    public int LocalPort { get; set; }
    
    [JsonPropertyName("remotePort")]
    public int RemotePort { get; set; }
    
    [JsonPropertyName("isRunning")]
    public bool IsRunning { get; set; }
    
    [JsonPropertyName("bytesSent")]
    public long BytesSent { get; set; }
    
    [JsonPropertyName("bytesReceived")]
    public long BytesReceived { get; set; }
    
    [JsonPropertyName("activeConnections")]
    public int ActiveConnections { get; set; }
}
