using GazeControl.EyeTrackingProvider;
using GazeControl.Utils;

namespace GazeControl.Controller;

public class GazeDataManager(int maxCount)
{
    private readonly Queue<ScreenPoint> _historyCalibratedGaze = new();
    private readonly Queue<ScreenPoint> _historyUncalibratedGaze = new();
    
    public ScreenPoint LastAverageCalibratedScreenPoint;
    public ScreenPoint LastAverageUncalibratedScreenPoint;
    
    public ScreenPoint CalibratedScreenPoint;
    public ScreenPoint UncalibratedScreenPoint;

    public void UpdateGazeData(ScreenPoint calibratedData, ScreenPoint uncalibratedData)
    {
        CalibratedScreenPoint = calibratedData;
        UncalibratedScreenPoint = uncalibratedData;
        
        EnqueueWithLimit(_historyCalibratedGaze, calibratedData);
        EnqueueWithLimit(_historyUncalibratedGaze, uncalibratedData);
    }

    public void UpdateAverageHistoryCalibratedGaze()
    {
        LastAverageCalibratedScreenPoint = EyeTrackingDataUtils.Average(_historyCalibratedGaze);
    }

    public void UpdateAverageHistoryUncalibratedGaze()
    {
        LastAverageUncalibratedScreenPoint = EyeTrackingDataUtils.Average(_historyUncalibratedGaze);
    }

    private void EnqueueWithLimit(Queue<ScreenPoint> queue, ScreenPoint data)
    {
        if (queue.Count >= maxCount)
            queue.Dequeue();
        queue.Enqueue(data);
    }

    public void ClearHistory()
    {
        _historyCalibratedGaze.Clear();
        _historyUncalibratedGaze.Clear();
    }
}