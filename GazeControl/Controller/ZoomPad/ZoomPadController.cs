using GazeControl.Components.Crops;
using GazeControl.Components.Gaze;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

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

        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out _, out var uncalibrated)) return;

        _data.Update(uncalibrated);
        if (_state is not ZoomPadState.Idle) WindowsMouseHelper.MoveCursor(_data.Gaze);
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
        _data.Snapshot();

        ZoomPadCropEvent.SetShow(true, _data.GazeSnapshot);
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();

        ZoomPadCropEvent.SetShow(false, ScreenPoint.Zero());
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();
    }
}