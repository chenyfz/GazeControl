using GazeControl.Screen;

namespace GazeControl.UserControls.Crops;

public abstract class ZoomCenterCropEvent
{
    public static bool Show { get; private set; }

    public static event Action<bool, ScreenPoint, int, bool>? ShowChanged;

    public static void SetShow(bool show, ScreenPoint location, int extraFactor, bool useBufferFrame)
    {
        Show = show;
        ShowChanged?.Invoke(show, location, extraFactor, useBufferFrame);
    }

    public static void Hide()
    {
        Show = false;
        ShowChanged?.Invoke(false, ScreenPoint.Zero(), 1, false);
    }
}