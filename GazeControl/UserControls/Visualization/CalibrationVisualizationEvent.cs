using System;

namespace GazeControl.UserControls.Visualization;

public abstract class CalibrationVisualizationEvent
{
    public static event Action? UpdateVisualization;

    public static void InvokeUpdateVisualization()
    {
        Console.WriteLine("[Calibration Visualization Event]: Invoke Update");
        UpdateVisualization?.Invoke();
    }
} 