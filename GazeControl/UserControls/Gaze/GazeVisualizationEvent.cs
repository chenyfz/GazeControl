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
        }
    }

    public static event Action<bool>? ShowGazeVisualizationChanged;
}