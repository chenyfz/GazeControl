using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Calibration;

public class DemoDriftCalibrator : ICalibrator
{
    private const int MaxQueueSize = 20;
    private readonly Queue<(EyeTrackingData estimated, EyeTrackingData actual)> _dataQueue = new();
    

    public void AddCalibrationData(EyeTrackingData estimatedPoint, EyeTrackingData actualPoint)
    {
        _dataQueue.Enqueue((estimatedPoint, actualPoint));
        if (_dataQueue.Count > MaxQueueSize) _dataQueue.Dequeue();
    }

    public void ClearCalibrationData()
    {
        _dataQueue.Clear();
    }

    public EyeTrackingData GetCalibratedGaze(EyeTrackingData point)
    {
        if (_dataQueue.Count == 0) return point;
        
        float driftXTotal = 0;
        float driftYTotal = 0;

        foreach (var data in _dataQueue)
        {
            driftXTotal += data.actual.PercentageX - data.estimated.PercentageX;
            driftYTotal += data.actual.PercentageY - data.estimated.PercentageY;
        }

        var driftX = driftXTotal / _dataQueue.Count;
        var driftY = driftYTotal / _dataQueue.Count;
        
        return EyeTrackingDataUtils.ShiftByPercentage(point, driftX, driftY);
    }
}