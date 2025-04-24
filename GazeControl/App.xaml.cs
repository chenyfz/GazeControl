using System.Windows;
using GazeControl.Services;

namespace GazeControl;

public partial class App : Application
{
    private static bool _showGazeVisualization;
    public static bool ShowGazeVisualization
    {
        get => _showGazeVisualization;
        set
        {
            if (_showGazeVisualization == value) return;
            _showGazeVisualization = value;
            ShowGazeVisualizationChanged?.Invoke(_showGazeVisualization);
        }
    }
    public static event Action<bool>? ShowGazeVisualizationChanged;
    
    public static event Action? UpdateCalibrationVisualization;

    public OverlayWindow? OverlayWindow { get; private set; }


    public static void InvokeUpdateCalibrationVisualization()
    {
        UpdateCalibrationVisualization?.Invoke();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Task.Run(WebController.StartWebServer);

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
        OverlayWindow = new OverlayWindow();
        OverlayWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        OverlayWindow?.Close();
        Console.WriteLine("exit");
    }
}