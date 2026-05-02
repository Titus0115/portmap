using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using portmap.Models;
using portmap.ViewModels;
using Windows.UI;

namespace portmap;

public sealed partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    
    public MainWindow()
    {
        InitializeComponent();
        
        _viewModel = new MainViewModel();
        SetupListView();
        MappingListView.ItemsSource = _viewModel.Mappings;
        
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        MappingListView.SelectionChanged += MappingListView_SelectionChanged;
        UpdateUI();
    }
    
    private void SetupListView()
    {
        var template = new DataTemplate(() =>
        {
            var rootGrid = new Grid { Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 8) };
            rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            
            var statusDot = new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 6, 12, 0)
            };
            statusDot.SetBinding(BackgroundProperty, new Binding { Path = new PropertyPath("StatusColor"), Converter = new HexToBrushConverter() });
            Grid.SetColumn(statusDot, 0);
            
            var contentStack = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            
            var nameText = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 14 };
            nameText.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
            
            var addressText = new TextBlock { FontSize = 12, Foreground = (SolidColorBrush)Application.Current.Resources["TextFillColorSecondaryBrush"] };
            var addressBinding = new Binding { Path = new PropertyPath("LocalHost") };
            addressText.SetBinding(TextBlock.TextProperty, addressBinding);
            
            var detailsStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            
            var statusBorder = CreateStatusBorder();
            statusBorder.SetBinding(ContentProperty, new Binding { Path = new PropertyPath("StatusText") });
            
            var trafficBorder = CreateTrafficBorder();
            var trafficBinding = new Binding { Path = new PropertyPath("FormattedBytesSent") };
            trafficBorder.SetBinding(ContentProperty, trafficBinding);
            
            var connBorder = CreateConnBorder();
            connBorder.SetBinding(ContentProperty, new Binding { Path = new PropertyPath("ActiveConnections") });
            
            detailsStack.Children.Add(statusBorder);
            detailsStack.Children.Add(trafficBorder);
            detailsStack.Children.Add(connBorder);
            
            contentStack.Children.Add(nameText);
            contentStack.Children.Add(CreateAddressText());
            contentStack.Children.Add(detailsStack);
            
            Grid.SetColumn(contentStack, 1);
            
            rootGrid.Children.Add(statusDot);
            rootGrid.Children.Add(contentStack);
            
            return rootGrid;
        });
        
        MappingListView.ItemTemplate = template;
        MappingListView.ItemContainerStyle = new Style(typeof(ListViewItem));
        MappingListView.ItemContainerStyle.Setters.Add(new Setter(ListViewItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        MappingListView.ItemContainerStyle.Setters.Add(new Setter(ListViewItem.PaddingProperty, new Thickness(0)));
        MappingListView.ItemContainerStyle.Setters.Add(new Setter(ListViewItem.MarginProperty, new Thickness(0)));
    }
    
    private TextBlock CreateAddressText()
    {
        var textBlock = new TextBlock { FontSize = 12 };
        textBlock.Foreground = (SolidColorBrush)Application.Current.Resources["TextFillColorSecondaryBrush"];
        
        var localHostRun = new Run { Text = "本地:" };
        var localHostBind = new Run();
        localHostBind.SetBinding(Run.TextProperty, new Binding { Path = new PropertyPath("LocalHost") });
        var colonRun = new Run { Text = ":" };
        var localPortBind = new Run();
        localPortBind.SetBinding(Run.TextProperty, new Binding { Path = new PropertyPath("LocalPort") });
        var arrowRun = new Run { Text = " → 远程:" };
        var remotePortBind = new Run();
        remotePortBind.SetBinding(Run.TextProperty, new Binding { Path = new PropertyPath("RemotePort") });
        
        textBlock.Inlines.Add(localHostRun);
        textBlock.Inlines.Add(localHostBind);
        textBlock.Inlines.Add(colonRun);
        textBlock.Inlines.Add(localPortBind);
        textBlock.Inlines.Add(arrowRun);
        textBlock.Inlines.Add(remotePortBind);
        
        return textBlock;
    }
    
    private Border CreateStatusBorder()
    {
        return new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["AcrylicBackgroundFillColorDefaultBrush"],
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 2),
            Margin = new Thickness(0, 0, 8, 0),
            Child = new TextBlock { FontSize = 11 }
        };
    }
    
    private Border CreateTrafficBorder()
    {
        var textBlock = new TextBlock { FontSize = 11 };
        var upRun = new Run { Text = "↑ " };
        var valueRun = new Run();
        valueRun.SetBinding(Run.TextProperty, new Binding { Path = new PropertyPath("FormattedBytesSent") });
        var sepRun = new Run { Text = " | ↓ " };
        var downRun = new Run();
        downRun.SetBinding(Run.TextProperty, new Binding { Path = new PropertyPath("FormattedBytesReceived") });
        
        textBlock.Inlines.Add(upRun);
        textBlock.Inlines.Add(valueRun);
        textBlock.Inlines.Add(sepRun);
        textBlock.Inlines.Add(downRun);
        
        return new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["AcrylicBackgroundFillColorDefaultBrush"],
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 2),
            Margin = new Thickness(0, 0, 8, 0),
            Child = textBlock
        };
    }
    
    private Border CreateConnBorder()
    {
        var textBlock = new TextBlock { FontSize = 11 };
        var labelRun = new Run { Text = "连接: " };
        var valueRun = new Run();
        valueRun.SetBinding(Run.TextProperty, new Binding { Path = new PropertyPath("ActiveConnections") });
        
        textBlock.Inlines.Add(labelRun);
        textBlock.Inlines.Add(valueRun);
        
        return new Border
        {
            Background = (SolidColorBrush)Application.Current.Resources["AcrylicBackgroundFillColorDefaultBrush"],
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 2),
            Child = textBlock
        };
    }
    
    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            UpdateUI();
        });
    }
    
    private void UpdateUI()
    {
        StatusTextBlock.Text = _viewModel.StatusMessage;
        ConnectButton.Content = _viewModel.ConnectionButtonText;
        ConnectButton.IsEnabled = _viewModel.IsConnectionButtonEnabled;
        AddMappingButton.IsEnabled = _viewModel.CanCreateMapping;
        DeleteMappingButton.IsEnabled = _viewModel.CanDeleteMapping;
        
        if (_viewModel.IsConnected)
        {
            StatusTextBlock.Foreground = (SolidColorBrush)Application.Current.Resources["SystemAccentColorLight3Brush"];
        }
        else
        {
            StatusTextBlock.Foreground = (SolidColorBrush)Application.Current.Resources["TextFillColorSecondaryBrush"];
        }
    }
    
    private async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(ServerPortTextBox.Text, out var port))
        {
            _viewModel.ServerHost = ServerHostTextBox.Text;
            _viewModel.ServerPort = port;
            await _viewModel.ToggleConnectionAsync();
        }
    }
    
    private async void AddMappingButton_Click(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(LocalPortTextBox.Text, out var localPort) &&
            int.TryParse(RemotePortTextBox.Text, out var remotePort))
        {
            _viewModel.NewMappingName = MappingNameTextBox.Text;
            _viewModel.NewLocalHost = LocalHostTextBox.Text;
            _viewModel.NewLocalPort = localPort;
            _viewModel.NewRemotePort = remotePort;
            
            await _viewModel.CreateMappingAsync();
            
            MappingNameTextBox.Text = string.Empty;
        }
    }
    
    private async void DeleteMappingButton_Click(object sender, RoutedEventArgs e)
    {
        if (MappingListView.SelectedItem is MappingViewModel selected)
        {
            _viewModel.SelectedMapping = selected;
            await _viewModel.DeleteMappingAsync();
        }
    }
    
    private void MappingListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MappingListView.SelectedItem is MappingViewModel selected)
        {
            _viewModel.SelectedMapping = selected;
        }
        else
        {
            _viewModel.SelectedMapping = null;
        }
        UpdateUI();
    }
}

public class HexToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is string hex && hex.StartsWith("#"))
        {
            try
            {
                var color = Color.FromArgb(
                    0xFF,
                    System.Convert.ToByte(hex.Substring(1, 2), 16),
                    System.Convert.ToByte(hex.Substring(3, 2), 16),
                    System.Convert.ToByte(hex.Substring(5, 2), 16)
                );
                return new SolidColorBrush(color);
            }
            catch
            {
                return new SolidColorBrush(Colors.Gray);
            }
        }
        return new SolidColorBrush(Colors.Gray);
    }
    
    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
