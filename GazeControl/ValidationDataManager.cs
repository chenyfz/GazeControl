using GazeControl.Screen;
using GazeControl.UserControls.Calibration;

namespace GazeControl;

public class ValidationPointSummary
{
    public ScreenPoint Target { get; init; }
    public ScreenPoint AverageUnfilteredGaze { get; init; }
    public int SampleCount { get; init; }
}

public static class ValidationDataManager
{
    public static List<DataCollectionCompletedEventArgs> ValidationSamples { get; set; }
    public static List<ValidationPointSummary> ValidationSummaries { get; set; }
}