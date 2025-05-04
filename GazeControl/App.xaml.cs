using System.Windows;
using System.Windows.Media.Imaging;
using GazeControl.Screen;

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

    public static bool ShowZoomCrop { get; private set; }

    public static event Action<bool, ScreenPoint, int>? ShowZoomCropChanged;

    public static void SetShowZoomCrop(bool show, ScreenPoint location, int size)
    {
        if (ShowZoomCrop == show) return;
        ShowZoomCrop = show;
        ShowZoomCropChanged?.Invoke(show, location, size);
    }
    
    public static void HideZoomCrop()
    {
        ShowZoomCrop = false;
        ShowZoomCropChanged?.Invoke(false, ScreenPoint.Zero(), 0);
    }

    public OverlayWindow? OverlayWindow { get; private set; }
    public static event Action? UpdateCalibrationVisualization;


    public static void InvokeUpdateCalibrationVisualization()
    {
        UpdateCalibrationVisualization?.Invoke();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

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