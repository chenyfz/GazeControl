using GazeControl.EyeTrackingProvider;

namespace GazeControl.Calibration;

public interface ICalibrator
{
    public void AddCalibrationData(EyeTrackingData estimatedPoint, EyeTrackingData actualPoint);
    public void ClearCalibrationData();
    public EyeTrackingData GetCalibratedGaze(EyeTrackingData point);
}