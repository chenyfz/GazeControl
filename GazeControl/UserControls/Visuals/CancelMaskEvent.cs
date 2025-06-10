using GazeControl.Screen;

namespace GazeControl.UserControls.Visuals;

public abstract class CancelMaskEvent
{
    private static bool _showRadialMask; // currently no code need to know this
    private static ScreenPoint _lastCenter = ScreenPoint.ScreenCenter();
    private static int _lastLogicalRadius = 100;

    public static event Action<bool, ScreenPoint, int>? ShowRadialMaskChanged;

    public static void SetShow(bool show, ScreenPoint center, float zoomFactor = 1f)
    {
        var radius = (int)(ScreenInfoManager.Instance.CurrentScreenInfo.LogicalScreenHeight * 1.3 / zoomFactor);
        Console.WriteLine(radius);

        _showRadialMask = show;
        _lastCenter = center;
        _lastLogicalRadius = radius;
        ShowRadialMaskChanged?.Invoke(show, center, radius);
    }

    public static void Hide()
    {
        _showRadialMask = false;
        ShowRadialMaskChanged?.Invoke(false, _lastCenter, _lastLogicalRadius);
    }
}