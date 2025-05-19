using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.UserControls.Gaze;
using GazeControl.UserControls.Visuals;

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
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var calibrated, out var uncalibrated, out _))
            return;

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

    protected override void OnStart()
    {
        base.OnStart();
        WindowsMagnificationHelper.Start();
        App.AppSettingsUpdated += OnAppSettingsUpdated;
    }


    protected override void OnStop()
    {
        base.OnStop();
        WindowsMagnificationHelper.Stop();
    }

    private static void OnAppSettingsUpdated()
    {
        if (!App.AppSettings.ZoomPursuitParameters.EnableCalibration) EyeTrackingDataSource.Instance.Calibrator.Reset();
    }

    private void HandleMagnifyState()
    {
        var z = ZoomState.CurrentZoomLevel;
        var z0 = ZoomState.ZoomLevelBeforeMagnifying;

        if (Math.Abs(z - z0) < 0.01f) return;

        var baseGaze = Math.Abs(z0 - 1f) < 0.01f
            ? _data.CalibratedSnapshot
            : _data.CorrectedSnapshot;

        var offset = _data.Calibrated - _data.CalibratedSnapshot;
        if (offset.LogicalLengthSquare() > 300 * 300)
        {
            var currentGazeScreenPoint = _data.Calibrated / ZoomState.CurrentZoomLevel + ZoomState.ZoomOffset;
            ZoomState.RenderPointDuringZoom = currentGazeScreenPoint;
            ZoomState.CancelMode = true;
            WindowsMouseHelper.MoveCursor(currentGazeScreenPoint);
        }
        else
        {
            _data.CurrentCorrection = offset / (z - z0 + 0.01f);
            _data.UpdateCorrected(baseGaze + _data.CurrentCorrection);

            ZoomState.RenderPointDuringZoom = _data.Corrected;
            ZoomState.CancelMode = false;
            WindowsMouseHelper.MoveCursor(_data.Corrected);
        }
    }

    protected override void OnModifiersDown()
    {
        base.OnModifiersDown();
        _state = ZoomPursuitState.Holding;
        GazeVisualizationEvent.ShowGazeVisualization = true;
    }

    protected override void OnModifiersUp()
    {
        base.OnModifiersUp();
        _state = ZoomPursuitState.Idle;
        GazeVisualizationEvent.ShowGazeVisualization = false;
    }


    protected override void OnModifiedSpaceDown()
    {
        base.OnModifiedSpaceDown();

        CancelMaskEvent.SetShow(true, _data.Calibrated, 900);
    }

    protected override void OnShortPress()
    {
        base.OnShortPress();
        WindowsMouseHelper.Click();
        CancelMaskEvent.Hide();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        _data.SnapshotCalibrated();
        _data.SnapshotUncalibrated();

        _ = WindowsMagnificationHelper.Magnify(
            1f,
            App.AppSettings.ZoomPursuitParameters.InitialZoomFactor,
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
            ZoomState.CurrentZoomLevel + App.AppSettings.ZoomPursuitParameters.ZoomFactorSteps,
            ZoomState.ZoomOffset,
            _data.CorrectedSnapshot
        );
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();

        if (!ZoomState.CancelMode)
        {
            WindowsMouseHelper.Click();
            _data.SnapshotCorrected();
            if (ZoomState.CurrentZoomLevel > 1f &&
                App.AppSettings.ZoomPursuitParameters.EnableCalibration) // todo: think a better condition
                EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                    _data.UncalibratedSnapshot,
                    _data.Corrected);
        }

        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPursuitState.Holding : ZoomPursuitState.Idle;
        MagnifyRecover();
        _data.ClearCorrection();

        ZoomState.ZoomOffset = ScreenPoint.Zero();
        ZoomState.CancelMode = false;
        CancelMaskEvent.Hide();
    }

    private void MagnifyRecover()
    {
        _ = WindowsMagnificationHelper.Recover();
    }
}