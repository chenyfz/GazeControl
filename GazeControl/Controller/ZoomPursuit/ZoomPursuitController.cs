using GazeControl.Config;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Controller.ZoomPursuit;

public class ZoomPursuitController : GazeController
{
    private readonly ZoomPursuitGazeData _data = new(8);
    private ZoomPursuitState _state = ZoomPursuitState.Idle;
    public override string ControllerName { get; set; } = "Zoom Pursuit Controller";

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var calibrated, out var uncalibrated)) return;

        _data.Update(calibrated, uncalibrated);
        switch (_state)
        {
            case ZoomPursuitState.Idle:
                break;
            case ZoomPursuitState.Holding:
                HandleHoldingState();
                break;
            case ZoomPursuitState.Magnify:
                HandleMagnifyState();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void HandleHoldingState()
    {
        WindowsMouseHelper.MoveCursor(_data.Calibrated.PhysicalX,
            _data.Calibrated.PhysicalY);
    }

    private void HandleMagnifyState()
    {
        var baseGaze = _data.CalibratedSnapshot;
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;

        var z = ZoomState.ZoomLevel;
        var z0 = ZoomState.ZoomLevelBeforeMagnification;

        var currentGaze = _data.Calibrated + _data.HistoryCorrection / z;
        _data.CurrentCorrection = (currentGaze - ZoomState.ZoomFixationPoint) / (z - z0 + 0.01f);
        _data.UpdateCorrected(baseGaze + _data.CurrentCorrection + _data.HistoryCorrection);

        ZoomState.RenderPointDuringZoom = _data.Corrected;
        WindowsMouseHelper.MoveCursor(_data.Corrected.PhysicalX, _data.Corrected.PhysicalY);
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

        WindowsMouseHelper.MouseLeftDown();
        WindowsMouseHelper.MouseLeftUp();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        _data.ClearCorrection();

        _data.SnapshotCalibrated();
        _data.SnapshotUncalibrated();

        ZoomState.ZoomFixationPoint = _data.CalibratedSnapshot;

        _ = WindowsMagnificationHelper.Magnify(
            1f,
            GlobalConfig.InitialZoomFactor,
            0,
            0,
            ZoomState.ZoomFixationPoint.PhysicalX,
            ZoomState.ZoomFixationPoint.PhysicalY
        );
        _state = ZoomPursuitState.Magnify;
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();

        WindowsMouseHelper.MouseLeftDown();
        WindowsMouseHelper.MouseLeftUp();

        if (ZoomState.ZoomLevel > 1f)
            EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                _data.UncalibratedSnapshot,
                _data.Corrected);
        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPursuitState.Holding : ZoomPursuitState.Idle;
        MagnifyRecover();

        _data.ClearCorrection();
        ZoomState.ZoomOffset = ScreenPoint.Zero();
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();

        ZoomState.ZoomFixationPoint = _data.Corrected;
        _data.HistoryCorrection += _data.CurrentCorrection;
        _data.CurrentCorrection = ScreenPoint.Zero();

        _data.SnapshotCalibrated();

        _ = WindowsMagnificationHelper.Magnify(
            ZoomState.ZoomLevel,
            ZoomState.ZoomLevel + GlobalConfig.ZoomFactorSteps,
            ZoomState.ZoomOffset.PhysicalX,
            ZoomState.ZoomOffset.PhysicalY,
            ZoomState.ZoomFixationPoint.PhysicalX,
            ZoomState.ZoomFixationPoint.PhysicalY
        );
    }

    private void MagnifyRecover()
    {
        _ = WindowsMagnificationHelper.Recover();
    }

    private enum ZoomPursuitState
    {
        Idle,
        Holding,
        Magnify
    }
}