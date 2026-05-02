using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using portmap.Models;
using portmap.Services;
using PortMap.Core.Models;

namespace portmap.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly PortMapClient _client;
    private string _serverHost = "127.0.0.1";
    private int _serverPort = 8888;
    private bool _isConnected;
    private string _statusMessage = "未连接";
    private string _newMappingName = string.Empty;
    private int _newLocalPort = 80;
    private int _newRemotePort = 8080;
    private string _newLocalHost = "127.0.0.1";
    private MappingViewModel? _selectedMapping;
    private bool _isConnecting;
    private bool _isCreatingMapping;
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    public string ServerHost
    {
        get => _serverHost;
        set
        {
            if (_serverHost != value)
            {
                _serverHost = value;
                OnPropertyChanged();
            }
        }
    }
    
    public int ServerPort
    {
        get => _serverPort;
        set
        {
            if (_serverPort != value)
            {
                _serverPort = value;
                OnPropertyChanged();
            }
        }
    }
    
    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (_isConnected != value)
            {
                _isConnected = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanCreateMapping));
                OnPropertyChanged(nameof(ConnectionButtonText));
                OnPropertyChanged(nameof(IsConnectionButtonEnabled));
            }
        }
    }
    
    public bool IsConnecting
    {
        get => _isConnecting;
        set
        {
            if (_isConnecting != value)
            {
                _isConnecting = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsConnectionButtonEnabled));
            }
        }
    }
    
    public string ConnectionButtonText => IsConnected ? "断开连接" : "连接";
    
    public bool IsConnectionButtonEnabled => !IsConnecting;
    
    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }
    }
    
    public string NewMappingName
    {
        get => _newMappingName;
        set
        {
            if (_newMappingName != value)
            {
                _newMappingName = value;
                OnPropertyChanged();
            }
        }
    }
    
    public int NewLocalPort
    {
        get => _newLocalPort;
        set
        {
            if (_newLocalPort != value)
            {
                _newLocalPort = value;
                OnPropertyChanged();
            }
        }
    }
    
    public int NewRemotePort
    {
        get => _newRemotePort;
        set
        {
            if (_newRemotePort != value)
            {
                _newRemotePort = value;
                OnPropertyChanged();
            }
        }
    }
    
    public string NewLocalHost
    {
        get => _newLocalHost;
        set
        {
            if (_newLocalHost != value)
            {
                _newLocalHost = value;
                OnPropertyChanged();
            }
        }
    }
    
    public MappingViewModel? SelectedMapping
    {
        get => _selectedMapping;
        set
        {
            if (_selectedMapping != value)
            {
                _selectedMapping = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanDeleteMapping));
            }
        }
    }
    
    public bool IsCreatingMapping
    {
        get => _isCreatingMapping;
        set
        {
            if (_isCreatingMapping != value)
            {
                _isCreatingMapping = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanCreateMapping));
            }
        }
    }
    
    public bool CanCreateMapping => IsConnected && !IsCreatingMapping;
    public bool CanDeleteMapping => SelectedMapping != null && IsConnected;
    
    public ObservableCollection<MappingViewModel> Mappings { get; } = new();
    
    public MainViewModel()
    {
        _client = new PortMapClient();
        _client.ConnectionStatusChanged += OnConnectionStatusChanged;
        _client.MappingListUpdated += OnMappingListUpdated;
        _client.ErrorOccurred += OnErrorOccurred;
    }
    
    private void OnConnectionStatusChanged()
    {
        IsConnected = _client.IsConnected;
        StatusMessage = IsConnected ? "已连接到服务器" : "未连接";
    }
    
    private void OnMappingListUpdated()
    {
        foreach (var kvp in _client.Mappings)
        {
            var existing = Mappings.FirstOrDefault(m => m.Id == kvp.Key);
            if (existing != null)
            {
                existing.IsRunning = kvp.Value.IsRunning;
                existing.BytesSent = kvp.Value.BytesSent;
                existing.BytesReceived = kvp.Value.BytesReceived;
                existing.ActiveConnections = kvp.Value.ActiveConnections;
            }
        }
    }
    
    private void OnErrorOccurred(string message)
    {
        StatusMessage = $"错误: {message}";
    }
    
    public async Task ToggleConnectionAsync()
    {
        if (IsConnecting) return;
        
        IsConnecting = true;
        
        if (IsConnected)
        {
            _client.Disconnect();
        }
        else
        {
            StatusMessage = "正在连接...";
            var success = await _client.ConnectAsync(ServerHost, ServerPort);
            if (!success)
            {
                StatusMessage = "连接失败";
            }
        }
        
        IsConnecting = false;
    }
    
    public async Task CreateMappingAsync()
    {
        if (!CanCreateMapping) return;
        
        IsCreatingMapping = true;
        
        var config = new MappingConfig
        {
            Name = string.IsNullOrWhiteSpace(NewMappingName) ? $"映射 {Mappings.Count + 1}" : NewMappingName,
            LocalHost = NewLocalHost,
            LocalPort = NewLocalPort,
            RemotePort = NewRemotePort,
            IsEnabled = true
        };
        
        var success = await _client.CreateMappingAsync(config);
        if (success)
        {
            var vm = new MappingViewModel(config);
            Mappings.Add(vm);
            NewMappingName = string.Empty;
            StatusMessage = $"已创建映射: {config.Name}";
        }
        
        IsCreatingMapping = false;
    }
    
    public async Task DeleteMappingAsync()
    {
        if (SelectedMapping == null || !IsConnected) return;
        
        var mappingId = SelectedMapping.Id;
        var success = await _client.RemoveMappingAsync(mappingId);
        if (success)
        {
            Mappings.Remove(SelectedMapping);
            SelectedMapping = null;
            StatusMessage = $"已删除映射";
        }
    }
    
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
