using System.Windows;
using GazeControl.Logging;

namespace GazeControl.Windows;

public partial class MainWindow : Window
{
    private AppSettingWindow? _settingWindow;

    public MainWindow()
    {
        InitializeComponent();
        InitializeDevices();

        App.AppSettingsUpdated += OnAppSettingsUpdated;
    }

    private void OnAppSettingsUpdated()
    {
        InitializeDevices();
    }

    private void InitializeDevices()
    {
        var providerInitialized = DeviceManager.Instance.InitializeProvider();
        var controllerInitialized = DeviceManager.Instance.InitializeController();
        if (providerInitialized && controllerInitialized) return;

        var message = "Device initialization issues:\n";
        if (!providerInitialized) message += "- Eye tracking provider initialization failed\n";
        if (!controllerInitialized) message += "- Controller initialization failed\n";
        message += "\nPlease check settings and device connections.";
        MessageBox.Show(message, "Device Initialization Warning",
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void OnOpenSettings(object sender, RoutedEventArgs e)
    {
        _settingWindow ??= new AppSettingWindow();
        _settingWindow.Show();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        App.AppSettingsUpdated -= OnAppSettingsUpdated;
        DeviceManager.Instance.Dispose();
        LoggingManager.EndGazeLogging();
        Application.Current.Shutdown();
    }
}