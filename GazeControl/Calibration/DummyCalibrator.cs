using GazeControl.Screen;

namespace GazeControl.Calibration;

public class DummyCalibrator : ICalibrator
{
    public void AddCalibrationData(ScreenPoint estimatedPoint, ScreenPoint actualPoint)
    {
    }

    public void Reset()
    {
    }

    public ScreenPoint GetCalibratedGaze(ScreenPoint point)
    {
        return point;
    }
}