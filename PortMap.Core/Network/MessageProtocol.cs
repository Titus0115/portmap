using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using PortMap.Core.Messages;

namespace PortMap.Core.Network;

public class MessageProtocol
{
    private const int HeaderSize = 4;
    
    public static async Task<Message?> ReadMessageAsync(NetworkStream stream, CancellationToken cancellationToken = default)
    {
        var headerBuffer = new byte[HeaderSize];
        var bytesRead = await ReadExactlyAsync(stream, headerBuffer, cancellationToken);
        if (bytesRead < HeaderSize) return null;
        
        var messageLength = BinaryPrimitives.ReadInt32BigEndian(headerBuffer);
        if (messageLength <= 0 || messageLength > 1024 * 1024) 
            return null;
        
        var messageBuffer = new byte[messageLength];
        bytesRead = await ReadExactlyAsync(stream, messageBuffer, cancellationToken);
        if (bytesRead < messageLength) return null;
        
        var json = Encoding.UTF8.GetString(messageBuffer);
        return Message.FromJson(json);
    }
    
    public static async Task WriteMessageAsync(NetworkStream stream, Message message, CancellationToken cancellationToken = default)
    {
        var json = message.ToJson();
        var messageBytes = Encoding.UTF8.GetBytes(json);
        
        var headerBuffer = new byte[HeaderSize];
        BinaryPrimitives.WriteInt32BigEndian(headerBuffer, messageBytes.Length);
        
        await stream.WriteAsync(headerBuffer, cancellationToken);
        await stream.WriteAsync(messageBytes, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
    
    private static async Task<int> ReadExactlyAsync(NetworkStream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var totalRead = 0;
        var remaining = buffer.Length;
        
        while (remaining > 0)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(totalRead, remaining), cancellationToken);
            if (read == 0) break;
            totalRead += read;
            remaining -= read;
        }
        
        return totalRead;
    }
}
