using System.IO;
using System.Windows;
using GazeControl.Services;
using GazeControl.UserControls.Gaze;
using GazeControl.Windows;
using Serilog;

namespace GazeControl;

public partial class App : Application
{
    public CursorManager CursorManager { get; private set; } = null!;
    public OverlayWindow? OverlayWindow { get; private set; }
    public static AppSettings AppSettings { get; private set; } = null!;

    public static event Action? AppSettingsUpdated;

    public static void NotifySettingsUpdated()
    {
        AppSettingsUpdated?.Invoke();
        Log.ForContext("appSettings", AppSettings, true).Information("AppSettings updated");
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        InitConfiguration();
        InitializeGestureService();
        InitLogger();
        InitializeCursorManager();

        MainWindow = new MainWindow();
        MainWindow.Show();
        OverlayWindow = new OverlayWindow();
        OverlayWindow.Show();
    }

    private void InitConfiguration()
    {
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
        }
    }

    private void InitializeGestureService()
    {
        var gestureService = GestureService.Instance;
        gestureService.EnableDebugLogs = true;
        gestureService.Start(); // Disable for experiment

        Console.WriteLine("[App]: Gesture recognition service initialized");
    }

    private void InitLogger()
    {
        try
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console()
                .CreateLogger();

            Log.Information(
                "Application startup. Logger initialized. Experiment-specific logging will be configured upon experiment start.");
        }
        catch (Exception ex)
        {
            // Fatal Error for experiment setup. Shut down.
            MessageBox.Show($"Failed to initialize logging: {ex.Message}\nApplication will exit.",
                "Critical Logging Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Current.Shutdown(-2);
        }
    }

    private void InitializeCursorManager()
    {
        try
        {
            CursorManager = new CursorManager();
            Log.Information("CursorManager initialized successfully");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to initialize CursorManager");
            MessageBox.Show($"Failed to initialize cursor management: {ex.Message}",
                "Cursor Manager Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        GestureService.Instance.Stop();
        CursorManager?.Dispose();
        Log.Information("Application exiting. Flushing logs.");
        Log.CloseAndFlush();
        base.OnExit(e);
        OverlayWindow?.Close();
        Console.WriteLine("[App]: Exit");
    }
}