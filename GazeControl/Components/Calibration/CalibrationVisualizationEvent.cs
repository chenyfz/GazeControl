namespace GazeControl.Components.Calibration;

public abstract class CalibrationVisualizationEvent
{
    public static event Action? UpdateCalibrationVisualization;


    public static void InvokeUpdateCalibrationVisualization()
    {
        Console.WriteLine("Invoke Calibration Update");
        UpdateCalibrationVisualization?.Invoke();
    }

}