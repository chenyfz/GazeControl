namespace GazeControl.Screen;

public class GazePointRecord(ScreenPoint calibrated, ScreenPoint uncalibrated, ScreenPoint unfiltered)
{
    public ScreenPoint Calibrated { get; } = calibrated;
    public ScreenPoint Uncalibrated { get; } = uncalibrated;
    public ScreenPoint Unfiltered { get; } = unfiltered;
}