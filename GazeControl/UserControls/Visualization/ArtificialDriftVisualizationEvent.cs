using System;

namespace GazeControl.UserControls.Visualization;

public abstract class ArtificialDriftVisualizationEvent
{
    public static event Action? UpdateVisualization;

    public static void InvokeUpdateVisualization()
    {
        Console.WriteLine("[Artificial Drift Visualization Event]: Invoke Update");
        UpdateVisualization?.Invoke();
    }
} 