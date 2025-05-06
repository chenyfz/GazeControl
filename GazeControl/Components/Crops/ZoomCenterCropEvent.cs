using GazeControl.Screen;

namespace GazeControl.Components.Crops;

public abstract class ZoomCenterCropEvent
{
    
    public static bool Show { get; private set; }

    public static event Action<bool, ScreenPoint>? ShowChanged;

    public static void SetShow(bool show, ScreenPoint location)
    {
        if (Show == show) return;
        Show = show;
        ShowChanged?.Invoke(show, location);
    }
    
    public static void Hide()
    {
        Show = false;
        ShowChanged?.Invoke(false, ScreenPoint.Zero());
    }
}