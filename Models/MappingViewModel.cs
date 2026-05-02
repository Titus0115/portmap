using System.ComponentModel;
using System.Runtime.CompilerServices;
using PortMap.Core.Models;

namespace portmap.Models;

public class MappingViewModel : INotifyPropertyChanged
{
    private MappingConfig _config;
    private bool _isRunning;
    private long _bytesSent;
    private long _bytesReceived;
    private int _activeConnections;
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    public MappingConfig Config => _config;
    
    public string Id => _config.Id;
    public string Name
    {
        get => _config.Name;
        set
        {
            if (_config.Name != value)
            {
                _config.Name = value;
                OnPropertyChanged();
            }
        }
    }
    
    public int LocalPort
    {
        get => _config.LocalPort;
        set
        {
            if (_config.LocalPort != value)
            {
                _config.LocalPort = value;
                OnPropertyChanged();
            }
        }
    }
    
    public int RemotePort
    {
        get => _config.RemotePort;
        set
        {
            if (_config.RemotePort != value)
            {
                _config.RemotePort = value;
                OnPropertyChanged();
            }
        }
    }
    
    public string LocalHost
    {
        get => _config.LocalHost;
        set
        {
            if (_config.LocalHost != value)
            {
                _config.LocalHost = value;
                OnPropertyChanged();
            }
        }
    }
    
    public bool IsEnabled
    {
        get => _config.IsEnabled;
        set
        {
            if (_config.IsEnabled != value)
            {
                _config.IsEnabled = value;
                OnPropertyChanged();
            }
        }
    }
    
    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (_isRunning != value)
            {
                _isRunning = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(StatusColor));
            }
        }
    }
    
    public long BytesSent
    {
        get => _bytesSent;
        set
        {
            if (_bytesSent != value)
            {
                _bytesSent = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FormattedBytesSent));
            }
        }
    }
    
    public long BytesReceived
    {
        get => _bytesReceived;
        set
        {
            if (_bytesReceived != value)
            {
                _bytesReceived = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FormattedBytesReceived));
            }
        }
    }
    
    public int ActiveConnections
    {
        get => _activeConnections;
        set
        {
            if (_activeConnections != value)
            {
                _activeConnections = value;
                OnPropertyChanged();
            }
        }
    }
    
    public string StatusText => IsRunning ? "运行中" : "已停止";
    public string StatusColor => IsRunning ? "#4CAF50" : "#9E9E9E";
    
    public string FormattedBytesSent => FormatBytes(BytesSent);
    public string FormattedBytesReceived => FormatBytes(BytesReceived);
    
    public MappingViewModel(MappingConfig config)
    {
        _config = config;
        _isRunning = config.IsRunning;
        _bytesSent = config.BytesSent;
        _bytesReceived = config.BytesReceived;
        _activeConnections = config.ActiveConnections;
    }
    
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
    
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
