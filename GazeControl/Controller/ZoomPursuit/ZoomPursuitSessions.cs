using GazeControl.Screen;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Defines the states for the ZoomPursuit feature.
/// </summary>
internal enum ZoomPursuitState
{
    Idle,
    Holding,
    Magnify
}

/// <summary>
///     Manages the session state for pinch gestures.
/// </summary>
internal class PinchSession
{
    public bool IsActive { get; set; }
    public bool IsDragging { get; set; }
    public bool IsMagnifyStateDragging { get; set; }
    public DateTime StartTime { get; set; }
    public float StartX { get; set; }
    public float StartY { get; set; }
    public float LastX { get; set; }
    public float LastY { get; set; }
    public ScreenPoint MagnifyDragStartPoint { get; set; } = ScreenPoint.Zero();
    public ScreenPoint TapTargetPoint { get; set; } = ScreenPoint.Zero();

    public void Reset()
    {
        IsActive = false;
        IsDragging = false;
        IsMagnifyStateDragging = false;
        StartTime = default;
        StartX = StartY = LastX = LastY = 0f;
        MagnifyDragStartPoint = ScreenPoint.Zero();
        TapTargetPoint = ScreenPoint.Zero();
    }

    public void StartSession(float x, float y, bool isMagnifyDragging = false)
    {
        IsActive = true;
        IsDragging = false;
        IsMagnifyStateDragging = isMagnifyDragging;
        StartTime = DateTime.UtcNow;
        StartX = LastX = x;
        StartY = LastY = y;
    }
}

/// <summary>
///     Manages the session for hand control during the precision adjustment phase after magnification.
/// </summary>
internal class HandControlSession
{
    public bool IsActive { get; set; }
    public bool JustRecovered { get; set; }
    public DateTime LastRecoverTime { get; set; }
    public int PostMagnifyFrameCount { get; set; }
    public DateTime MagnifyStartTime { get; set; }
    public float LastX { get; set; }
    public float LastY { get; set; }

    public void Reset()
    {
        IsActive = false;
        JustRecovered = false;
        LastRecoverTime = default;
        PostMagnifyFrameCount = 0;
        MagnifyStartTime = default;
        LastX = LastY = 0f;
    }

    public void MarkRecovered()
    {
        JustRecovered = true;
        LastRecoverTime = DateTime.UtcNow;
    }

    public bool IsInGracePeriod(int gracePeriodMs)
    {
        return JustRecovered && (DateTime.UtcNow - LastRecoverTime).TotalMilliseconds < gracePeriodMs;
    }
}