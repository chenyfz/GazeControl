namespace GazeControl.Config;

public abstract class GlobalConfig
{
    public static float InitialZoomFactor { get; set; }
    public static float ZoomFactorSteps { get; set; }
    public static bool EnableCompensation { get; set; }
}