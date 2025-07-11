using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller.ZoomPursuit;

public class ZoomPursuitGazeData(int queueSize)
{
    private readonly Queue<ScreenPoint> _recentCalibrated = new();
    private readonly Queue<ScreenPoint> _recentCorrected = new();
    private readonly Queue<ScreenPoint> _recentUncalibrated = new();

    public ScreenPoint Calibrated = ScreenPoint.Zero();

    // Snapshot: keep a snapshot of state before zoom in for calculation.
    public ScreenPoint CalibratedSnapshot = ScreenPoint.Zero();
    public ScreenPoint Corrected = ScreenPoint.Zero();
    public ScreenPoint CorrectedSnapshot = ScreenPoint.Zero();

    public ScreenPoint CurrentCorrection = ScreenPoint.Zero();
    public ScreenPoint HistoryCorrection = ScreenPoint.Zero();
    public ScreenPoint Uncalibrated = ScreenPoint.Zero();
    public ScreenPoint UncalibratedSnapshot = ScreenPoint.Zero();

    public Guid MagnificationSessionId { get; set; }

    public void Update(ScreenPoint calibrated, ScreenPoint uncalibrated)
    {
        Calibrated = calibrated;
        Uncalibrated = uncalibrated;
        EnqueueWithLimit(_recentCalibrated, calibrated);
        EnqueueWithLimit(_recentUncalibrated, uncalibrated);
    }

    public void UpdateCorrected(ScreenPoint corrected)
    {
        Corrected = corrected;
        EnqueueWithLimit(_recentCorrected, corrected);
    }

    public void SnapshotCalibrated()
    {
        CalibratedSnapshot = EyeTrackingDataUtils.Average(_recentCalibrated);
    }

    public void SnapshotUncalibrated()
    {
        UncalibratedSnapshot = EyeTrackingDataUtils.Average(_recentUncalibrated);
    }

    public void SnapshotCorrected()
    {
        CorrectedSnapshot = EyeTrackingDataUtils.Average(_recentCorrected);
    }

    public void ClearCorrection()
    {
        CurrentCorrection = ScreenPoint.Zero();
        HistoryCorrection = ScreenPoint.Zero();
        MagnificationSessionId = Guid.Empty;
    }

    private void EnqueueWithLimit(Queue<ScreenPoint> queue, ScreenPoint data)
    {
        if (queue.Count >= queueSize)
            queue.Dequeue();
        queue.Enqueue(data);
    }
}