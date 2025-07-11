using GazeControl.Screen;

namespace GazeControl.Calibration;

public interface ICalibrator
{
    public void AddCalibrationData(ScreenPoint estimatedPoint, ScreenPoint actualPoint);
    public void Reset();

    /// <summary>
    ///     Gets the calibrated gaze for a given screen point.
    /// </summary>
    /// <param name="point">The screen point to calibrate.</param>
    /// <returns>The calibrated screen point.</returns>
    ScreenPoint GetCalibratedGaze(ScreenPoint point);

    /// <summary>
    ///     Logs a summary of the current validation state against the data in ValidationDataManager.
    /// </summary>
    void LogValidationSummary(string contextMessage);
}