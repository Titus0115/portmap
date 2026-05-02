namespace PortMap.Core.Models;

public class TrafficStats
{
    public long BytesSent { get; set; }
    public long BytesReceived { get; set; }
    public int ActiveConnections { get; set; }
    
    public string FormattedBytesSent => FormatBytes(BytesSent);
    public string FormattedBytesReceived => FormatBytes(BytesReceived);
    
    private static string FormatBytes(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
        int i = 0;
        double size = bytes;
        while (size >= 1024 && i < suffixes.Length - 1)
        {
            size /= 1024;
            i++;
        }
        return $"{size:F2} {suffixes[i]}";
    }
    
    public void AddSent(long bytes) => BytesSent += bytes;
    public void AddReceived(long bytes) => BytesReceived += bytes;
    public void Reset()
    {
        BytesSent = 0;
        BytesReceived = 0;
        ActiveConnections = 0;
    }
}
