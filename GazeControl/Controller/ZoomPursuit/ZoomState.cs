using GazeControl.Screen;

namespace GazeControl.Controller.ZoomPursuit;

public abstract class ZoomState
{
    // Expose this as static for gaze visualization.
    public static ScreenPoint RenderPointDuringZoom = ScreenPoint.Zero();
    public static bool CancelMode = false;
    public static float CurrentZoomLevel { get; set; } = 1;
    public static float ZoomLevelBeforeMagnifying { get; set; } = 1;
    public static ScreenPoint ZoomFixationPoint { get; set; } = ScreenPoint.Zero();
    public static ScreenPoint ZoomOffset { get; set; } = ScreenPoint.Zero();
}