using GazeControl.EyeTrackingProvider;

namespace GazeControl.Calibration;

public class DoNothingCalibrator: ICalibrator
{
    public void AddCalibrationData(EyeTrackingData estimatedPoint, EyeTrackingData actualPoint)
    {
    }

    public void ClearCalibrationData()
    {
    }

    public EyeTrackingData GetCalibratedGaze(EyeTrackingData point)
    {
        return point;
    }
}