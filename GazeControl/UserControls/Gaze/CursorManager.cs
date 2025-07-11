using GazeControl.SystemHelpers;
using System;

namespace GazeControl.UserControls.Gaze;

public class CursorManager : IDisposable
{
    private bool _isDisposed;

    public CursorManager()
    {
        WindowsCursorHelper.Backup();
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        WindowsCursorHelper.Restore();
        _isDisposed = true;
        GC.SuppressFinalize(this);
    }

    public void ReplaceWithDot()
    {
        if (_isDisposed) return;
        WindowsCursorHelper.ReplaceWithDot();
    }

    public void RestoreSystemCursor()
    {
        if (_isDisposed) return;
        WindowsCursorHelper.Restore();
    }
}