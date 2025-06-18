using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.SystemHelpers;
using GazeControl.UserControls.Gaze;
using GazeControl.UserControls.Visuals;
using Serilog;

namespace GazeControl.Controller.ZoomPursuit;

internal enum ZoomPursuitState
{
    Idle,
    Holding,
    Magnify
}

public class ZoomPursuitController : GazeController
{
    private readonly ZoomPursuitGazeData _data = new(4);
    private int _holdingInvokeCount; // counter for long-press holding executions
    private ZoomPursuitState _state = ZoomPursuitState.Idle;

    private ZoomPursuitState State
    {
        get => _state;
        set
        {
            if (_state == value) return;
            var oldState = _state;
            _state = value;
            Log.ForContext("Name", ControllerName)
                .ForContext("OldState", oldState.ToString())
                .ForContext("NewState", value.ToString())
                .Information("State changed");
        }
    }

    public override string ControllerName { get; set; } = "Zoom Pursuit Controller";
    public override bool ShowShortcutLog { get; set; } = true;

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gazePoint))
            return;

        _data.Update(gazePoint.Calibrated, gazePoint.Uncalibrated);
        switch (State)
        {
            case ZoomPursuitState.Holding:
                WindowsMouseHelper.MoveCursor(_data.Calibrated);
                break;
            case ZoomPursuitState.Magnify:
                HandleMagnifyState();
                EmitGazeStreaming(gazePoint.Calibrated, _data.Corrected, gazePoint);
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
    }

    protected override void OnStop()
    {
        base.OnStop();
        WindowsMagnificationHelper.Stop();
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

        var cancelThreshold = (int)(ScreenInfoManager.Instance.CurrentScreenInfo.LogicalScreenHeight /
                                    ZoomState.CurrentZoomLevel);

        ZoomState.CancelMode = offset.LogicalLengthSquare() > cancelThreshold * cancelThreshold;
        if (ZoomState.CancelMode)
        {
            var currentGazeScreenPoint = _data.Calibrated / ZoomState.CurrentZoomLevel + ZoomState.ZoomOffset;
            ZoomState.RenderPointDuringZoom = currentGazeScreenPoint;
            WindowsMouseHelper.MoveCursor(currentGazeScreenPoint);
            return;
        }

        _data.CurrentCorrection = offset / (z - z0 + 0.01f);
        _data.UpdateCorrected(baseGaze + _data.CurrentCorrection);
        ZoomState.RenderPointDuringZoom = _data.Corrected;
        WindowsMouseHelper.MoveCursor(_data.Corrected);
    }

    private void ShowGazeVisualization()
    {
        base.OnModifiersDown();
        State = ZoomPursuitState.Holding;
        GazeVisualizationEvent.ShowGazeVisualization = true;
    }

    private void HideGazeVisualization()
    {
        base.OnModifiersUp();
        State = ZoomPursuitState.Idle;
        GazeVisualizationEvent.ShowGazeVisualization = false;
    }

    private void InitialZoom()
    {
        _data.SnapshotCalibrated();
        _data.SnapshotUncalibrated();

        var targetZoom = App.AppSettings.ZoomPursuitParameters.InitialZoomFactor;

        _ = WindowsMagnificationHelper.Magnify(
            1f,
            targetZoom,
            ScreenPoint.Zero(),
            _data.CalibratedSnapshot
        );

        EmitMagnify(targetZoom, ControllerEventKind.MagnifyBegin, _data.CalibratedSnapshot);

        CancelMaskEvent.SetShow(true, _data.CalibratedSnapshot, targetZoom);
        State = ZoomPursuitState.Magnify;
    }

    private void FollowUpZoom()
    {
        _data.SnapshotCorrected();
        _data.SnapshotCalibrated();

        _data.HistoryCorrection += _data.CurrentCorrection;
        _data.CurrentCorrection = ScreenPoint.Zero();

        var targetZoom = ZoomState.CurrentZoomLevel + App.AppSettings.ZoomPursuitParameters.ZoomFactorSteps;
        _ = WindowsMagnificationHelper.Magnify(
            ZoomState.CurrentZoomLevel,
            targetZoom,
            ZoomState.ZoomOffset,
            _data.CorrectedSnapshot
        );
        CancelMaskEvent.SetShow(true, _data.CorrectedSnapshot, targetZoom);

        EmitMagnify(targetZoom, ControllerEventKind.MagnifyUpdate, _data.CorrectedSnapshot);
    }

    private void ZoomConfirm()
    {
        if (ZoomState.CancelMode)
        {
            Emit(ControllerEventKind.Cancel, gazePoint: _data.Corrected);
            return;
        }

        WindowsMouseHelper.Click();
        _data.SnapshotCorrected();
        if (ZoomState.CurrentZoomLevel > 1f &&
            App.AppSettings.EyeTracker.EnableCalibrationDataCollecting) // todo: think a better condition
            EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                _data.UncalibratedSnapshot,
                _data.Corrected);

        EmitMagnify(ZoomState.CurrentZoomLevel, ControllerEventKind.MagnifyEnd, _data.Corrected);
    }

    protected override void Recover()
    {
        if (State != ZoomPursuitState.Magnify) return;

        base.Recover();
        State = KeyboardShortcutManager.IsModifierPressed ? ZoomPursuitState.Holding : ZoomPursuitState.Idle;
        _ = WindowsMagnificationHelper.Recover();
        _data.ClearCorrection();

        ZoomState.ZoomOffset = ScreenPoint.Zero();
        ZoomState.CancelMode = false;
        CancelMaskEvent.Hide();
    }

    public override void ForceCommit()
    {
        if (State != ZoomPursuitState.Magnify) return;
        ZoomConfirm();
        CancelMaskEvent.Hide();
        Recover(); // ensure system state and CancelMode reset
        State = ZoomPursuitState.Idle;
    }

    #region shortcut control

    protected override void OnModifiersDown()
    {
        ShowGazeVisualization();
    }

    protected override void OnModifiersUp()
    {
        HideGazeVisualization();
    }

    protected override void OnShortPress()
    {
        base.OnShortPress();
        // WindowsMouseHelper.Click();
        CancelMaskEvent.Hide();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        _holdingInvokeCount = 0; // reset counter at the beginning of a long press
        InitialZoom();
    }

    protected override void OnLongPressHolding()
    {
        if (_holdingInvokeCount >= 1) return; // limit to two follow-up zooms

        base.OnLongPressHolding();
        _holdingInvokeCount++;

        FollowUpZoom();
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();

        ZoomConfirm();
        Recover();
    }

    #endregion shortcut control

    #region hand gesture control

    protected override void OnHandLost()
    {
        base.OnHandLost();
        HideGazeVisualization();
    }

    protected override void OnHandDetected()
    {
        base.OnHandDetected();
        ShowGazeVisualization();
    }

    protected override void OnPinchDetected()
    {
        base.OnPinchDetected();
        if (State is ZoomPursuitState.Holding or ZoomPursuitState.Idle)
        {
            WindowsMouseHelper.MoveCursor(_data.Calibrated);
            WindowsMouseHelper.Click();
        }
        else
        {
            ZoomConfirm();
            Recover();
        }
    }

    protected override void OnRestingHandDetected()
    {
        base.OnRestingHandDetected();
        if (State is ZoomPursuitState.Magnify) Recover();
    }

    protected override void OnIndexAndThumbOpenDetected()
    {
        base.OnIndexAndThumbOpenDetected();
        InitialZoom();
    }

    #endregion
}