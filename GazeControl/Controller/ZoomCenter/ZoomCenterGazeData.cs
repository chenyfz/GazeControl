using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller.ZoomCenter;

public class ZoomCenterGazeData (int queueSize)
{
    private readonly Queue<ScreenPoint> _recentCalibrated = new();
    private readonly Queue<ScreenPoint> _recentUncalibrated = new();

    public ScreenPoint Calibrated = ScreenPoint.Zero();
    public ScreenPoint CalibratedSnapshot = ScreenPoint.Zero();
    
    public ScreenPoint Uncalibrated = ScreenPoint.Zero();
    public ScreenPoint UncalibratedSnapshot = ScreenPoint.Zero();
    
    public void Update(ScreenPoint calibrated, ScreenPoint uncalibrated)
    {
        Calibrated = calibrated;
        Uncalibrated = uncalibrated;
        EnqueueWithLimit(_recentCalibrated, calibrated);
        EnqueueWithLimit(_recentUncalibrated, uncalibrated);
    }
    
    public void SnapshotCalibrated()
    {
        CalibratedSnapshot = EyeTrackingDataUtils.Average(_recentCalibrated);
    }

    public void SnapshotUncalibrated()
    {
        UncalibratedSnapshot = EyeTrackingDataUtils.Average(_recentUncalibrated);
    }

    
    private void EnqueueWithLimit(Queue<ScreenPoint> queue, ScreenPoint data)
    {
        if (queue.Count >= queueSize)
            queue.Dequeue();
        queue.Enqueue(data);
    }
}