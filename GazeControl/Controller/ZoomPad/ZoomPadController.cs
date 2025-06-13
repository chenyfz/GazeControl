using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.SystemHelpers;
using GazeControl.UserControls.Crops;
using GazeControl.UserControls.Gaze;
using GazeControl.UserControls.Visuals;

namespace GazeControl.Controller.ZoomPad;

internal enum ZoomPadState
{
    Idle,
    Holding,
    Magnified
}

public class ZoomPadController : GazeController
{
    private readonly ZoomPadGazeData _data = new(8);
    private ZoomPadState _state = ZoomPadState.Idle;
    public override string ControllerName { get; set; } = "Zoom Pad Controller";
    public override bool ShowShortcutLog { get; set; } = true;
    private float BaseMagnifyFactor => App.AppSettings.ZoomPadParameters.ZoomFactor;

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);

        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gazePointRecord)) return;

        _data.Update(gazePointRecord);
        switch (_state)
        {
            case ZoomPadState.Holding:
                WindowsMouseHelper.MoveCursor(_data.Calibrated);
                break;
            case ZoomPadState.Magnified:
                HandleMagnifiedState();

                // streaming gaze during magnify
                EmitGazeStreaming(_data.Calibrated, _data.CurrentZoomCenterPoint, gazePointRecord);
                break;
            case ZoomPadState.Idle:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void HandleMagnifiedState()
    {
        var distance = EyeTrackingDataSource.Instance.GetCalibratedGaze(_data.UnfilteredGaze) -
                       _data.CurrentZoomCenterPoint;
        var moveDirection = ScreenPoint.FromLogical(
            Math.Abs(distance.LogicalX) > Math.Abs(distance.LogicalY) ? Math.Sign(distance.LogicalX) : 0,
            Math.Abs(distance.LogicalX) <= Math.Abs(distance.LogicalY) ? Math.Sign(distance.LogicalY) : 0
        );

        var arrowControlDistanceThreshold = App.AppSettings.ZoomPadParameters.ArrowControlDistanceThreshold;
        if (Math.Abs(distance.LogicalX) <= arrowControlDistanceThreshold &&
            Math.Abs(distance.LogicalY) <= arrowControlDistanceThreshold) return;

        ZoomState.CancelMode = distance.LogicalLengthSquare() > 600 * 600;
        if (ZoomState.CancelMode)
        {
            ZoomState.RenderPointDuringZoom = _data.Calibrated;
            WindowsMouseHelper.MoveCursor(_data.Calibrated);
            return;
        }

        var movementByLogicalPxPerUpdate = App.AppSettings.ZoomPadParameters.MovementByLogicalPxPerUpdate;
        var moveVector = ScreenPoint.FromLogical(moveDirection.LogicalX * movementByLogicalPxPerUpdate,
            moveDirection.LogicalY * movementByLogicalPxPerUpdate);
        var newCenter = _data.CurrentZoomCenterPoint + moveVector;

        _data.AdjustZoomCenterPoint(newCenter);
        WindowsMouseHelper.MoveCursor(newCenter);
        ZoomPadCropEvent.SetShow(true, newCenter, true);
        CancelMaskEvent.SetShow(true, newCenter);

        // emit center movement as MagnifyUpdate (factor unchanged)
        EmitMagnify(BaseMagnifyFactor, ControllerEventKind.MagnifyUpdate, newCenter);
    }

    protected override void OnModifiersDown()
    {
        base.OnModifiersDown();
        _state = ZoomPadState.Holding;
        GazeVisualizationEvent.ShowGazeVisualization = true;
    }

    protected override void OnModifiersUp()
    {
        base.OnModifiersUp();
        _state = ZoomPadState.Idle;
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
        _data.SetZoomCenterPoint();
        _data.SetZoomCenterPoint();
        EmitMagnify(BaseMagnifyFactor, ControllerEventKind.MagnifyBegin, _data.CurrentZoomCenterPoint);
        GazeVisualizationEvent.ShowGazeVisualization = false;

        ZoomPadCropEvent.SetShow(true, _data.CurrentZoomCenterPoint, false);
        CancelMaskEvent.SetShow(true, _data.CurrentZoomCenterPoint);
        _state = ZoomPadState.Magnified;
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();
        CommitMagnify();
    }

    private void CommitMagnify()
    {
        if (_state != ZoomPadState.Magnified) return;

        WindowsMouseHelper.Click();
        EmitMagnify(BaseMagnifyFactor, ControllerEventKind.MagnifyEnd, _data.CurrentZoomCenterPoint);
        ZoomPadCropEvent.Hide();
        CancelMaskEvent.Hide();

        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPadState.Holding : ZoomPadState.Idle;
        if (_state is ZoomPadState.Holding) GazeVisualizationEvent.ShowGazeVisualization = true;

        if (App.AppSettings.ZoomPursuitParameters.EnableCalibration)
            EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                _data.OriginalZoomCenterPoint,
                _data.CurrentZoomCenterPoint);
    }

    public override void ForceCommit()
    {
        CommitMagnify();
    }
}