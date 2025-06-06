using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller.ZoomPad;

public class ZoomPadGazeData(int queueSize)
{
    private readonly Queue<ScreenPoint> _recentGaze = new();
    public ScreenPoint Calibrated = ScreenPoint.Zero();

    public ScreenPoint Uncalibrated = ScreenPoint.Zero();
    public ScreenPoint UnfilteredGaze = ScreenPoint.Zero();
    public ScreenPoint ZoomCenterPoint = ScreenPoint.Zero();

    public void Update(GazePointRecord record)
    {
        Uncalibrated = record.Uncalibrated;
        Calibrated = record.Calibrated;
        UnfilteredGaze = record.Unfiltered;
        EnqueueWithLimit(_recentGaze, Uncalibrated);
    }

    public void SetZoomCenterPointByRecentData()
    {
        ZoomCenterPoint = EyeTrackingDataUtils.Average(_recentGaze);
    }

    public void SetZoomCenterPoint(ScreenPoint point)
    {
        ZoomCenterPoint = point;
    }

    private void EnqueueWithLimit(Queue<ScreenPoint> queue, ScreenPoint data)
    {
        if (queue.Count >= queueSize)
            queue.Dequeue();
        queue.Enqueue(data);
    }
}