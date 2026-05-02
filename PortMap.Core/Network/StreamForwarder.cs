using System.Net.Sockets;

namespace PortMap.Core.Network;

public class StreamForwarder
{
    private readonly NetworkStream _source;
    private readonly NetworkStream _destination;
    private readonly Action<long>? _onBytesTransferred;
    private readonly CancellationToken _cancellationToken;
    
    public StreamForwarder(NetworkStream source, NetworkStream destination, Action<long>? onBytesTransferred = null, CancellationToken cancellationToken = default)
    {
        _source = source;
        _destination = destination;
        _onBytesTransferred = onBytesTransferred;
        _cancellationToken = cancellationToken;
    }
    
    public async Task StartForwardingAsync()
    {
        await Task.WhenAny(
            ForwardAsync(_source, _destination, bytes => _onBytesTransferred?.Invoke(bytes)),
            ForwardAsync(_destination, _source, null)
        );
    }
    
    private async Task ForwardAsync(NetworkStream from, NetworkStream to, Action<long>? onTransferred)
    {
        var buffer = new byte[8192];
        try
        {
            int bytesRead;
            while ((bytesRead = await from.ReadAsync(buffer, _cancellationToken)) > 0)
            {
                await to.WriteAsync(buffer.AsMemory(0, bytesRead), _cancellationToken);
                onTransferred?.Invoke(bytesRead);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
    }
}
