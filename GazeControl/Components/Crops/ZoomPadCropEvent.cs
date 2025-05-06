using GazeControl.Screen;

namespace GazeControl.Components.Crops;

public abstract class ZoomPadCropEvent
{
    public static bool Show { get; set; }

    // Offset properties for position adjustment
    public static int OffsetX { get; private set; }
    public static int OffsetY { get; private set; }

    public static event Action<bool, ScreenPoint>? ShowChanged;
    public static event Action<int, int>? OffsetChanged;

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

    public static void SetOffset(int x, int y)
    {
        if (OffsetX == x && OffsetY == y) return;

        OffsetX = x;
        OffsetY = y;
        OffsetChanged?.Invoke(x, y);
    }

    public static void MoveOffset(int deltaX, int deltaY)
    {
        SetOffset(OffsetX + deltaX, OffsetY + deltaY);
    }

    public static void ResetOffset()
    {
        SetOffset(0, 0);
    }
}