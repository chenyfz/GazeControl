using GazeControl.Config;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Controller.ZoomCenter;

internal enum ZoomCenterState
{
    Idle,
    Holding,
    Magnify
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
        
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var calibrated, out var uncalibrated)) return;
        
        _data.Update(calibrated, uncalibrated);
        if (_state is not ZoomCenterState.Idle) WindowsMouseHelper.MoveCursor(_data.Calibrated);
    }

    protected override void OnModifiersDown()
    {
        base.OnModifiersDown();
        _state = ZoomCenterState.Holding;
        App.ShowGazeVisualization = true;
    }

    protected override void OnModifiersUp()
    {
        base.OnModifiersUp();
        _state = ZoomCenterState.Idle;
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
        
        App.SetShowZoomCrop(true, _data.CalibratedSnapshot);
    }

    protected override void OnLongPressUp()
    { 
        base.OnLongPressUp();
        App.HideZoomCrop();
        var target = _data.Calibrated; 
        var centerPoint = ScreenPoint.FromPercentage(0.5f, 0.5f);
        if (!IsPointInCircle(target.PhysicalX, target.PhysicalY,
                centerPoint.PhysicalX, centerPoint.PhysicalY,
                ZoomCenterConfig.ImageSize / 2)) return;

        var offset = (target - centerPoint) / ZoomCenterConfig.ZoomFactor;
        WindowsMouseHelper.MoveCursor(_data.CalibratedSnapshot + offset);
        WindowsMouseHelper.Click();
        
    }
    
    public static bool IsPointInCircle(int x, int y, float centerX, float centerY, int radius)
    {
        var dx = x - centerX;
        var dy = y - centerY;
        var distanceSquared = dx * dx + dy * dy;
        return distanceSquared <= radius * radius;
    }
}