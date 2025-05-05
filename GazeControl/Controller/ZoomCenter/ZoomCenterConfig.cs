namespace GazeControl.Controller.ZoomCenter;

public static class ZoomCenterConfig
{
    public const int CropSize = 400;
    public const float ZoomFactor = 2.0f;
    public const int BorderThickness = 2;
        
    public static int ImageSize => (int)(CropSize * ZoomFactor);
    public static int BorderSize => (int)(CropSize * ZoomFactor + BorderThickness * 2);
    public static int BorderRadius => ImageSize / 2;
    public static int EllipseRadius => ImageSize / 2;
}