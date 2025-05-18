using GazeControl.Screen;

namespace GazeControl.UserControls.Visuals;

public abstract class CancelMaskEvent
{
    private static bool _showRadialMask;
    private static ScreenPoint _lastCenter = ScreenPoint.FromPercentage(0.5f, 0.5f);
    private static int _lastLogicalRadius = 100;

    public static bool ShowRadialMask
    {
        get => _showRadialMask;
        set
        {
            _showRadialMask = value;
            ShowRadialMaskChanged?.Invoke(_showRadialMask, _lastCenter, _lastLogicalRadius);
        }
    }

    public static event Action<bool, ScreenPoint, int>? ShowRadialMaskChanged;

    public static void SetShow(bool show, ScreenPoint center, int logicalRadius)
    {
        _showRadialMask = show;
        _lastCenter = center;
        _lastLogicalRadius = logicalRadius;
        ShowRadialMaskChanged?.Invoke(show, center, logicalRadius);
    }

    public static void Hide()
    {
        _showRadialMask = false;
        ShowRadialMaskChanged?.Invoke(false, _lastCenter, _lastLogicalRadius);
    }
}