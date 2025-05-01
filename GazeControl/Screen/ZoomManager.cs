using GazeControl.EyeTrackingProvider;

namespace GazeControl.Screen;

public abstract class ZoomManager
{
    public static float ZoomLevel { get; set; } = 1;
    public static float ZoomLevelBeforeMagnification { get; set; } = 1;
    public static int ZoomFixatePhysicalX { get; set; }
    public static int ZoomFixatePhysicalY { get; set; }

    public static int ZoomOffsetX { get; set; }
    public static int ZoomOffsetY { get; set; }

    public static int CurrentCorrectionPhysicalX{ get; set; }
    public static int CurrentCorrectionPhysicalY{ get; set; }

    public static int HistoryCorrectionPhysicalX{ get; set; }
    public static int HistoryCorrectionPhysicalY{ get; set; }
    
    public static ScreenPoint CorrectedScreenPointPoint { get; set; }
    
    public static ScreenPoint CurrentZoomScreenPoint { get; set; }
}