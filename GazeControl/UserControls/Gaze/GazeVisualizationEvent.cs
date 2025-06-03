using Serilog;

namespace GazeControl.UserControls.Gaze;

public abstract class GazeVisualizationEvent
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
            Log.ForContext("value", _showGazeVisualization).Information("ShowGazeVisualization updated");
        }
    }

    public static event Action<bool>? ShowGazeVisualizationChanged;
}