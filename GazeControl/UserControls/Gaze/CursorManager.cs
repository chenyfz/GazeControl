using GazeControl.SystemHelpers;

namespace GazeControl.UserControls.Gaze;

public class CursorManager : IDisposable
{
    private static CursorManager? _instance;
    private bool _currentShowCursor;

    private bool _isInitialized;

    private CursorManager()
    {
        Initialize();
    }

    public static CursorManager Instance => _instance ??= new CursorManager();

    public void Dispose()
    {
        if (!_isInitialized) return;

        CursorVisibilityEvent.ShowCursorChanged -= OnShowCursorChanged;
        WindowsCursorHelper.Restore();
        _isInitialized = false;
    }

    private void Initialize()
    {
        if (_isInitialized) return;

        WindowsCursorHelper.Backup();
        _currentShowCursor = CursorVisibilityEvent.ShowCursor;
        UpdateCursorVisibility();
        CursorVisibilityEvent.ShowCursorChanged += OnShowCursorChanged;
        _isInitialized = true;
    }

    private void OnShowCursorChanged(bool isVisible)
    {
        _currentShowCursor = isVisible;
        UpdateCursorVisibility();
    }

    private void UpdateCursorVisibility()
    {
        if (_currentShowCursor)
            WindowsCursorHelper.ReplaceWithDot();
        else
            WindowsCursorHelper.Restore();
    }
}