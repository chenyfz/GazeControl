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
    private int _extraFactor = 1;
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
            EmitGazeStreaming(gazePoint.Calibrated, ScreenPoint.ScreenCenter(), gazePoint);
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
        WindowsMouseHelper.Click();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        _data.Snapshot();
        EmitMagnify(BaseMagnifyFactor, ControllerEventKind.MagnifyBegin, ScreenPoint.ScreenCenter());
        _state = ZoomCenterState.Magnified;
        CancelMaskEvent.SetShow(true, ScreenPoint.ScreenCenter());
        ZoomCenterCropEvent.SetShow(true, _data.GazeSnapshot, _extraFactor, false);
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();
        _extraFactor *= (int)App.AppSettings.ZoomCenterParameters.ExtraZoomFactorStep;
        EmitMagnify(BaseMagnifyFactor * _extraFactor, ControllerEventKind.MagnifyUpdate, ScreenPoint.ScreenCenter());
        ZoomCenterCropEvent.SetShow(true, GetGazeLocationAfterMagnified(), _extraFactor, true);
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
        EmitMagnify(BaseMagnifyFactor * _extraFactor, ControllerEventKind.MagnifyEnd, ScreenPoint.ScreenCenter());

        ZoomCenterCropEvent.Hide();
        CancelMaskEvent.Hide();

        var targetPoint = GetGazeLocationAfterMagnified();
        WindowsMouseHelper.MoveCursor(targetPoint);
        WindowsMouseHelper.Click();

        if (App.AppSettings.ZoomPursuitParameters.EnableCalibration)
            EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                _data.GazeSnapshot,
                targetPoint);

        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomCenterState.Holding : ZoomCenterState.Idle;
        _extraFactor = 1;
    }

    private ScreenPoint GetGazeLocationAfterMagnified()
    {
        var target = _data.Gaze;
        var centerPoint = ScreenPoint.ScreenCenter();
        if (!IsPointInCircle(target.LogicalX, target.LogicalX,
                centerPoint.LogicalX, centerPoint.LogicalX,
                App.AppSettings.ZoomCenterParameters.ImageSize / 2))
            return _data.Gaze;

        var offset = (target - centerPoint) / BaseMagnifyFactor / _extraFactor;
        var location = _data.GazeSnapshot + offset;
        return location;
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