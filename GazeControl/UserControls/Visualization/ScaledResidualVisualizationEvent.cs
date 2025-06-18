namespace GazeControl.UserControls.Visualization;

public static class ScaledResidualVisualizationEvent
{
    public static event Action? UpdateVisualization;

    public static void InvokeUpdateVisualization()
    {
        UpdateVisualization?.Invoke();
    }
}