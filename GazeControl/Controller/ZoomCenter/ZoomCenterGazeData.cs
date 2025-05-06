using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller.ZoomCenter;

public class ZoomCenterGazeData (int queueSize)
{
    private readonly Queue<ScreenPoint> _recentGaze = new();
    
    public ScreenPoint Gaze = ScreenPoint.Zero();
    public ScreenPoint GazeSnapshot = ScreenPoint.Zero();
    
    public void Update(ScreenPoint uncalibrated)
    {
        Gaze = uncalibrated;
        EnqueueWithLimit(_recentGaze, uncalibrated);
    }
    
    public void Snapshot()
    {
        GazeSnapshot = EyeTrackingDataUtils.Average(_recentGaze);
    }
    
    private void EnqueueWithLimit(Queue<ScreenPoint> queue, ScreenPoint data)
    {
        if (queue.Count >= queueSize)
            queue.Dequeue();
        queue.Enqueue(data);
    }
}