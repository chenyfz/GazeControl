using GazeControl.EyeTrackingProvider;
using GazeControl.Utils;

namespace GazeControl.Controller;

public class GazeDataManager(int maxCount)
{
    private readonly Queue<EyeTrackingData> _historyCalibratedGaze = new();
    private readonly Queue<EyeTrackingData> _historyUncalibratedGaze = new();
    private readonly Queue<EyeTrackingData> _historyCorrectedGaze = new();
    
    public EyeTrackingData LastAverageCalibratedGaze;
    public EyeTrackingData LastAverageUncalibratedGaze;

    public EyeTrackingData LastCorrectedGaze = new();

    public EyeTrackingData CalibratedGaze;
    public EyeTrackingData UncalibratedGaze;

    public void UpdateGazeData(EyeTrackingData calibratedData, EyeTrackingData uncalibratedData)
    {
        CalibratedGaze = calibratedData;
        UncalibratedGaze = uncalibratedData;
        
        EnqueueWithLimit(_historyCalibratedGaze, calibratedData);
        EnqueueWithLimit(_historyUncalibratedGaze, uncalibratedData);
    }

    public void UpdateAverageHistoryCalibratedGaze()
    {
        LastAverageCalibratedGaze = EyeTrackingDataUtils.Average(_historyCalibratedGaze);
    }

    public void UpdateAverageHistoryUncalibratedGaze()
    {
        LastAverageUncalibratedGaze = EyeTrackingDataUtils.Average(_historyUncalibratedGaze);
    }

    private void EnqueueWithLimit(Queue<EyeTrackingData> queue, EyeTrackingData data)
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