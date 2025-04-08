using GazeControl.EyeTrackingProvider;

namespace GazeControl.Calibration;

public class PolynomialMappingCalibrator : ICalibrator
{
    public void AddCalibrationData(EyeTrackingData estimatedPoint, EyeTrackingData actualPoint)
    {
        throw new NotImplementedException();
    }

    public void Reset()
    {
        throw new NotImplementedException();
    }

    public EyeTrackingData GetCalibratedGaze(EyeTrackingData point)
    {
        throw new NotImplementedException();
    }
}