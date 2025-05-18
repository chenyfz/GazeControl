using System.IO;
using System.Windows;
using GazeControl.Windows;

namespace GazeControl;

public partial class App : Application
{
    public OverlayWindow? OverlayWindow { get; private set; }
    public static AppSettings AppSettings { get; private set; } = null!;

    public static event Action? AppSettingsUpdated;

    public static void NotifySettingsUpdated()
    {
        AppSettingsUpdated?.Invoke();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

            if (!File.Exists(configPath))
            {
                MessageBox.Show(
                    $"Configuration file not found at: {configPath}\n\n" +
                    "Please ensure appsettings.json is marked as 'Copy to Output Directory' in project properties.",
                    "Configuration Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
                return;
            }

            AppSettings = AppSettingsLoader.Load();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load configuration file: {ex.Message}", "Error", MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        MainWindow = new MainWindow();
        MainWindow.Show();
        OverlayWindow = new OverlayWindow();
        OverlayWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        OverlayWindow?.Close();
        Console.WriteLine("[App]: Exit");
    }
}