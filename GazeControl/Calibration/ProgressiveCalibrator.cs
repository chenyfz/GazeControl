using GazeControl.EyeTrackingProvider;

namespace GazeControl.Calibration;

// progressively shift from drift to affine transformation to polynomial calibrator
public class ProgressiveCalibrator : ICalibrator
{
    private DriftCalibrator _driftCalibrator = new();
    private AffineTransformCalibrator _affineTransformCalibrator = new();
    private PolynomialMappingCalibrator _polynomialMappingCalibrator = new();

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