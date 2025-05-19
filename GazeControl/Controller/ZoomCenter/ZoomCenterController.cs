using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.UserControls.Crops;
using GazeControl.UserControls.Gaze;

namespace GazeControl.Controller.ZoomCenter;

internal enum ZoomCenterState
{
    Idle,
    Holding,
    Locking
}

public class ZoomCenterController : GazeController
{
    private readonly ZoomCenterGazeData _data = new(8);
    private ZoomCenterState _state = ZoomCenterState.Idle;

    public override string ControllerName { get; set; } = "Zoom Center Controller";
    public override bool ShowShortcutLog { get; set; } = true;

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);

        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out _, out var uncalibrated, out _)) return;

        _data.Update(uncalibrated);
        if (_state is ZoomCenterState.Locking) return;
        if (_state is not ZoomCenterState.Idle) WindowsMouseHelper.MoveCursor(_data.Gaze);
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

        ZoomCenterCropEvent.SetShow(true, _data.GazeSnapshot);
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();
        _state = ZoomCenterState.Locking;
        ZoomCenterCropEvent.Hide();
        var target = _data.Gaze;
        var centerPoint = ScreenPoint.FromPercentage(0.5f, 0.5f);
        if (!IsPointInCircle(target.LogicalX, target.LogicalX,
                centerPoint.LogicalX, centerPoint.LogicalX,
                App.AppSettings.ZoomCenterParameters.ImageSize / 2)) return;

        var offset = (target - centerPoint) / App.AppSettings.ZoomCenterParameters.ZoomFactor;
        WindowsMouseHelper.MoveCursor(_data.GazeSnapshot + offset);
        WindowsMouseHelper.Click();
        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomCenterState.Holding : ZoomCenterState.Idle;
    }

    private static bool IsPointInCircle(int x, int y, float centerX, float centerY, int radius)
    {
        var dx = x - centerX;
        var dy = y - centerY;
        var distanceSquared = dx * dx + dy * dy;
        return distanceSquared <= radius * radius;
    }
}