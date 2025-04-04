namespace GazeControl.Screen;

public abstract class ZoomManager
{
    public static float ZoomLevel { get; set; } = 1;

    public static int ZoomCenterPhysicalX { get; set; } = 0;
    public static int ZoomCenterPhysicalY { get; set; } = 0;

    public static int ZoomOffsetX { get; set; } = 0;
    public static int ZoomOffsetY { get; set; } = 0;
}