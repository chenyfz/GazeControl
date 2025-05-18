using GazeControl.Screen;

namespace GazeControl.UserControls.Crops;

public abstract class ZoomPadCropEvent
{
    public static bool Show { get; set; }

    public static event Action<bool, ScreenPoint, bool>? ShowChanged;

    public static void SetShow(bool show, ScreenPoint location, bool useBufferFrame)
    {
        Show = show;
        ShowChanged?.Invoke(show, location, useBufferFrame);
    }

    public static void Hide()
    {
        Show = false;
        ShowChanged?.Invoke(false, ScreenPoint.Zero(), true);
    }
}