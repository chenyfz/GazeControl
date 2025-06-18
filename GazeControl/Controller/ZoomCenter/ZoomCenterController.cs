using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.SystemHelpers;
using GazeControl.UserControls.Crops;
using GazeControl.UserControls.Gaze;
using GazeControl.UserControls.Visuals;

namespace GazeControl.Controller.ZoomCenter;

internal enum ZoomCenterState
{
    Idle,
    Holding,
    Magnified,
    Locking
}

public class ZoomCenterController : GazeController
{
    private readonly ZoomCenterGazeData _data = new(8);
    private ScreenPoint _currentCenter = ScreenPoint.Zero();
    private int _extraFactor = 1;
    private int _holdingInvokeCount; // counter for OnLongPressHolding calls
    private ZoomCenterState _state = ZoomCenterState.Idle;
    private float BaseMagnifyFactor => App.AppSettings.ZoomCenterParameters.ZoomFactor;

    public override string ControllerName { get; set; } = "Zoom Center Controller";
    public override bool ShowShortcutLog { get; set; } = true;

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);

        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gazePoint)) return;

        _data.Update(gazePoint.Calibrated);
        if (_state is ZoomCenterState.Locking) return;
        if (_state is not ZoomCenterState.Idle) WindowsMouseHelper.MoveCursor(_data.Gaze);
        if (_state is ZoomCenterState.Magnified) HandleMagnifiedState();

        if (_state is ZoomCenterState.Magnified)
            EmitGazeStreaming(gazePoint.Calibrated, GetGazeLocationAfterMagnified(), gazePoint);
    }

    private void HandleMagnifiedState()
    {
        var distance = _data.Gaze - ScreenPoint.ScreenCenter();

        ZoomState.CancelMode = distance.LogicalLengthSquare() > 600 * 600;
        if (ZoomState.CancelMode)
        {
            ZoomState.RenderPointDuringZoom = _data.Gaze;
            WindowsMouseHelper.MoveCursor(_data.Gaze);
        }
    }

    protected override void OnModifiersDown()
    {
        base.OnModifiersDown();
        _state = ZoomCenterState.Holding;
        GazeVisualizationEvent.ShowGazeVisualization = true;
    }

    protected override void OnModifiersUp()
    {
        base.OnModifiersUp();
        _state = ZoomCenterState.Idle;
        GazeVisualizationEvent.ShowGazeVisualization = false;
    }

    protected override void OnShortPress()
    {
        base.OnShortPress();
        // WindowsMouseHelper.Click();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        _holdingInvokeCount = 0; // reset counter
        _data.Snapshot();
        _currentCenter = _data.GazeSnapshot;
        EmitMagnify(BaseMagnifyFactor, ControllerEventKind.MagnifyBegin, _currentCenter);
        _state = ZoomCenterState.Magnified;
        CancelMaskEvent.SetShow(true, ScreenPoint.ScreenCenter());
        ZoomCenterCropEvent.SetShow(true, _data.GazeSnapshot, _extraFactor, false);
    }

    protected override void OnLongPressHolding()
    {
        if (_holdingInvokeCount >= 1) return; // limit to two extra zoom steps

        base.OnLongPressHolding();
        _holdingInvokeCount++;
        _extraFactor *= (int)App.AppSettings.ZoomCenterParameters.ExtraZoomFactorStep;
        _currentCenter = GetGazeLocationAfterMagnified();
        EmitMagnify(BaseMagnifyFactor * _extraFactor, ControllerEventKind.MagnifyUpdate, _currentCenter);
        ZoomCenterCropEvent.SetShow(true, _currentCenter, _extraFactor, true);
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();
        CommitMagnify();
    }

    private void CommitMagnify()
    {
        if (_state != ZoomCenterState.Magnified) return;

        _state = ZoomCenterState.Locking;

        if (ZoomState.CancelMode)
        {
            Emit(ControllerEventKind.Cancel, gazePoint: _data.Gaze);
        }
        else
        {
            var targetPoint = GetGazeLocationAfterMagnified();
            WindowsMouseHelper.MoveCursor(targetPoint);
            WindowsMouseHelper.Click();
            EmitMagnify(BaseMagnifyFactor * _extraFactor, ControllerEventKind.MagnifyEnd, targetPoint);

            if (App.AppSettings.EyeTracker.EnableCalibrationDataCollecting)
                EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                    _data.GazeSnapshot,
                    targetPoint);
        }

        ZoomCenterCropEvent.Hide();
        CancelMaskEvent.Hide();

        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomCenterState.Holding : ZoomCenterState.Idle;
        _extraFactor = 1;

        ZoomState.CancelMode = false;
    }

    private ScreenPoint GetGazeLocationAfterMagnified()
    {
        var target = _data.Gaze;
        var centerPoint = ScreenPoint.ScreenCenter();
        if (!IsPointInCircle(target.LogicalX, target.LogicalY,
                centerPoint.LogicalX, centerPoint.LogicalY,
                App.AppSettings.ZoomCenterParameters.ImageSize / 2))
            return _data.Gaze;

        var offset = (target - centerPoint) / BaseMagnifyFactor / _extraFactor;
        return _currentCenter + offset;
    }

    private static bool IsPointInCircle(int x, int y, float centerX, float centerY, int radius)
    {
        var dx = x - centerX;
        var dy = y - centerY;
        var distanceSquared = dx * dx + dy * dy;
        return distanceSquared <= radius * radius;
    }

    public override void ForceCommit()
    {
        CommitMagnify();
    }
}