using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.UserControls.Crops;
using GazeControl.UserControls.Gaze;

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

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);

        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out _, out var uncalibrated, out var unfiltered))
            return;

        _data.Update(uncalibrated, unfiltered);
        switch (_state)
        {
            case ZoomPadState.Holding:
                WindowsMouseHelper.MoveCursor(_data.Gaze);
                break;
            case ZoomPadState.Magnified:
                HandleMagnifiedState();
                break;
            case ZoomPadState.Idle:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void HandleMagnifiedState()
    {
        var distance = _data.UnfilteredGaze - _data.ZoomCenterPoint;
        var moveDirection = ScreenPoint.FromLogical(
            Math.Abs(distance.LogicalX) > Math.Abs(distance.LogicalY) ? Math.Sign(distance.LogicalX) : 0,
            Math.Abs(distance.LogicalX) <= Math.Abs(distance.LogicalY) ? Math.Sign(distance.LogicalY) : 0
        );

        var arrowControlDistanceThreshold = App.AppSettings.ZoomPadParameters.ArrowControlDistanceThreshold;
        if (Math.Abs(distance.LogicalX) <= arrowControlDistanceThreshold &&
            Math.Abs(distance.LogicalY) <= arrowControlDistanceThreshold) return;

        var movementByLogicalPxPerUpdate = App.AppSettings.ZoomPadParameters.MovementByLogicalPxPerUpdate;
        var moveVector = ScreenPoint.FromLogical(moveDirection.LogicalX * movementByLogicalPxPerUpdate,
            moveDirection.LogicalY * movementByLogicalPxPerUpdate);
        _data.SetZoomCenterPoint(_data.ZoomCenterPoint + moveVector);
        WindowsMouseHelper.MoveCursor(_data.ZoomCenterPoint);
        ZoomPadCropEvent.SetShow(true, _data.ZoomCenterPoint, true);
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
        _data.SetZoomCenterPointByRecentData();
        GazeVisualizationEvent.ShowGazeVisualization = false;

        ZoomPadCropEvent.SetShow(true, _data.ZoomCenterPoint, false);
        _state = ZoomPadState.Magnified;
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();

        WindowsMouseHelper.Click();
        ZoomPadCropEvent.Hide();

        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPadState.Holding : ZoomPadState.Idle;
        if (_state is ZoomPadState.Holding) GazeVisualizationEvent.ShowGazeVisualization = true;
    }
}