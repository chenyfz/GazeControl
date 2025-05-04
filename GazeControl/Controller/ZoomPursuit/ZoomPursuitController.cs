using GazeControl.Config;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Controller.ZoomPursuit;

internal enum ZoomPursuitState
{
    Idle,
    Holding,
    Magnify
}

public class ZoomPursuitController : GazeController
{
    private readonly ZoomPursuitGazeData _data = new(8);
    private ZoomPursuitState _state = ZoomPursuitState.Idle;
    public override string ControllerName { get; set; } = "Zoom Pursuit Controller";
    public override bool ShowShortcutLog { get; set; } = true;

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var calibrated, out var uncalibrated)) return;

        _data.Update(calibrated, uncalibrated);
        switch (_state)
        {
            case ZoomPursuitState.Holding:
                WindowsMouseHelper.MoveCursor(_data.Calibrated);
                break;
            case ZoomPursuitState.Magnify:
                HandleMagnifyState();
                break;
            case ZoomPursuitState.Idle:
            default:
                break;
        }
    }

    private void HandleMagnifyState()
    {
        var z = ZoomState.CurrentZoomLevel;
        var z0 = ZoomState.ZoomLevelBeforeMagnifying;

        var baseGaze = Math.Abs(z0 - 1f) < 0.01f
            ? _data.CalibratedSnapshot
            : _data.CorrectedSnapshot;
        var currentGaze = Math.Abs(z0 - 1f) < 0.01f
            ? _data.Calibrated
            : _data.Calibrated + _data.HistoryCorrection / z;

        _data.CurrentCorrection = z - z0 > 0.2f ? (currentGaze - baseGaze) / (z - z0 + 0.01f) : ScreenPoint.Zero();
        _data.UpdateCorrected(baseGaze + _data.CurrentCorrection);

        ZoomState.RenderPointDuringZoom = _data.Corrected;
        WindowsMouseHelper.MoveCursor(_data.Corrected);
    }


    protected override void OnModifiersDown()
    {
        base.OnModifiersDown();
        _state = ZoomPursuitState.Holding;
        App.ShowGazeVisualization = true;
    }

    protected override void OnModifiersUp()
    {
        base.OnModifiersUp();
        _state = ZoomPursuitState.Idle;
        App.ShowGazeVisualization = false;
    }

    protected override void OnShortPress()
    {
        base.OnShortPress();
        WindowsMouseHelper.Click();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        _data.SnapshotCalibrated();
        _data.SnapshotUncalibrated();

        _ = WindowsMagnificationHelper.Magnify(
            1f,
            GlobalConfig.InitialZoomFactor,
            ScreenPoint.Zero(),
            _data.CalibratedSnapshot
        );
        _state = ZoomPursuitState.Magnify;
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();

        _data.SnapshotCorrected();
        _data.SnapshotCalibrated();

        _data.HistoryCorrection += _data.CurrentCorrection;
        _data.CurrentCorrection = ScreenPoint.Zero();

        _ = WindowsMagnificationHelper.Magnify(
            ZoomState.CurrentZoomLevel,
            ZoomState.CurrentZoomLevel + GlobalConfig.ZoomFactorSteps,
            ZoomState.ZoomOffset,
            _data.Corrected
        );
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();
        WindowsMouseHelper.Click();
        _data.SnapshotCorrected();

        if (ZoomState.CurrentZoomLevel > 1f) // todo: think a better condition
            EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                _data.UncalibratedSnapshot,
                _data.Corrected);
        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPursuitState.Holding : ZoomPursuitState.Idle;
        MagnifyRecover();

        _data.ClearCorrection();
        ZoomState.ZoomOffset = ScreenPoint.Zero();
    }

    private void MagnifyRecover()
    {
        _ = WindowsMagnificationHelper.Recover();
    }
}