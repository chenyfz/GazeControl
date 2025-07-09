using GazeControl.Screen;
using GazeControl.SystemHelpers;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Manages all zoom-related logic for the ZoomPursuit feature.
/// </summary>
internal class ZoomPursuitMagnifier(ZoomPursuitGazeData data, PinchSession pinchSession)
{
    public event Action<float, ControllerEventKind, ScreenPoint>? OnMagnifyEvent;

    public void HandleMagnifyState()
    {
        var z = ZoomState.CurrentZoomLevel;
        var z0 = ZoomState.ZoomLevelBeforeMagnifying;

        if (Math.Abs(z - z0) < 0.01f) return;

        var baseGaze = Math.Abs(z0 - 1f) < 0.01f
            ? data.CalibratedSnapshot
            : data.CorrectedSnapshot;
        var offset = data.Calibrated - data.CalibratedSnapshot;

        data.CurrentCorrection = offset / (z - z0 + 0.01f);
        data.UpdateCorrected(baseGaze + data.CurrentCorrection);
        ZoomState.RenderPointDuringZoom = data.Corrected;
        WindowsMouseHelper.MoveCursor(data.Corrected);
    }

    public void InitialZoom()
    {
        data.SnapshotCalibrated();
        data.SnapshotUncalibrated();

        var targetZoom = App.AppSettings.ZoomPursuitParameters.InitialZoomFactor;

        // Save the point selected at magnification time as the starting point for subsequent dragging.
        pinchSession.MagnifyDragStartPoint = data.CalibratedSnapshot;

        _ = WindowsMagnificationHelper.Magnify(
            1f,
            targetZoom,
            ScreenPoint.Zero(),
            data.CalibratedSnapshot
        );

        OnMagnifyEvent?.Invoke(targetZoom, ControllerEventKind.MagnifyBegin, data.CalibratedSnapshot);
    }

    public void FollowUpZoom()
    {
        data.SnapshotCorrected();
        data.SnapshotCalibrated();

        data.HistoryCorrection += data.CurrentCorrection;
        data.CurrentCorrection = ScreenPoint.Zero();

        var targetZoom = ZoomState.CurrentZoomLevel + App.AppSettings.ZoomPursuitParameters.ZoomFactorSteps;
        _ = WindowsMagnificationHelper.Magnify(
            ZoomState.CurrentZoomLevel,
            targetZoom,
            ZoomState.ZoomOffset,
            data.CorrectedSnapshot
        );

        OnMagnifyEvent?.Invoke(targetZoom, ControllerEventKind.MagnifyUpdate, data.CorrectedSnapshot);
    }

    public void ZoomConfirm()
    {
        data.SnapshotCorrected();
        OnMagnifyEvent?.Invoke(ZoomState.CurrentZoomLevel, ControllerEventKind.MagnifyEnd, data.Corrected);
    }

    public void StartMagnification()
    {
        WindowsMagnificationHelper.Start();
    }

    public void StopMagnification()
    {
        WindowsMagnificationHelper.Stop();
    }

    public void RecoverFromMagnification()
    {
        _ = WindowsMagnificationHelper.Recover();
        data.ClearCorrection();

        ZoomState.ZoomOffset = ScreenPoint.Zero();
    }
}