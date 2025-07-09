using Serilog;

namespace GazeControl.UserControls.Gaze;

public abstract class CursorVisibilityEvent
{
    private static bool _showCursor = true;

    public static bool ShowCursor
    {
        get => _showCursor;
        set
        {
            _showCursor = value;
            ShowCursorChanged?.Invoke(_showCursor);
            Log.ForContext("value", _showCursor).Information("ShowCursor updated");
        }
    }

    public static event Action<bool>? ShowCursorChanged;
}