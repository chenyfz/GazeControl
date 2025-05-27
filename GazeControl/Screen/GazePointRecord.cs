namespace GazeControl.Screen;

public class GazePointRecord(ScreenPoint calibrated, ScreenPoint uncalibrated, ScreenPoint unfiltered)
{
    public ScreenPoint Calibrated = calibrated;
    public ScreenPoint Uncalibrated = uncalibrated;
    public ScreenPoint Unfiltered = unfiltered;
}