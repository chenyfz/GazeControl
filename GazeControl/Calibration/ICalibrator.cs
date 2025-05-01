using GazeControl.EyeTrackingProvider;

namespace GazeControl.Calibration;

public interface ICalibrator
{
    public void AddCalibrationData(ScreenPoint estimatedPoint, ScreenPoint actualPoint);
    public void Reset();
    public ScreenPoint GetCalibratedGaze(ScreenPoint point);
}