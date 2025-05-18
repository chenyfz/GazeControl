namespace GazeControl.UserControls.Calibration;

public abstract class CalibrationVisualizationEvent
{
    public static event Action? UpdateCalibrationVisualization;


    public static void InvokeUpdateCalibrationVisualization()
    {
        Console.WriteLine("[Calibration Visualization Event]: Invoke Calibration Update");
        UpdateCalibrationVisualization?.Invoke();
    }
}