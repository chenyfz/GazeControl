using GazeControl.Screen;

namespace GazeControl.Calibration;

public class DataCollectingCalibrator(ICalibrator innerCalibrator) : ICalibrator
{
    public ICalibrator InnerCalibrator { get; } = innerCalibrator;

    public void AddCalibrationData(ScreenPoint estimatedPoint, ScreenPoint actualPoint)
    {
        InnerCalibrator.AddCalibrationData(estimatedPoint, actualPoint);
    }

    public void Reset()
    {
        InnerCalibrator.Reset();
    }

    public ScreenPoint GetCalibratedGaze(ScreenPoint point)
    {
        return point;
    }
}