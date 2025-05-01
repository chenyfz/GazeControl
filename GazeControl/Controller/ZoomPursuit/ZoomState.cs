namespace GazeControl.Controller.ZoomPursuit;

public class ZoomState
{
    public static float ZoomLevel { get; set; } = 1;
    public static float ZoomLevelBeforeMagnification { get; set; } = 1;
    public static int ZoomFixatePhysicalX { get; set; }
    public static int ZoomFixatePhysicalY { get; set; }

    public static int ZoomOffsetX { get; set; }
    public static int ZoomOffsetY { get; set; }
}