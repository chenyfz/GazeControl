using GazeControl.Services;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Routes hand gesture events to the appropriate handlers for the ZoomPursuit feature.
/// </summary>
internal class ZoomPursuitHandEventRouter(
    ZoomPursuitGestureHandler gestureHandler,
    HandControlSession handControlSession,
    PinchSession pinchSession)
{
    public event Func<ZoomPursuitState>? GetCurrentState;
    public event Action<ZoomPursuitState>? SetCurrentState;

    public void HandleHandAppeared()
    {
        // No specific logic here, handled by the main controller.
    }

    public void HandleHandDisappeared()
    {
        gestureHandler.HandleReleaseDetected(true);

        if (handControlSession.IsActive)
            GestureService.Instance.HandPositionUpdated -= gestureHandler.HandleHandMoveDuringHandControl;

        // Clear all session states as the hand is lost.
        handControlSession.Reset();
        pinchSession.Reset();

        // If not in magnify state, set the state to Idle.
        var currentState = GetCurrentState?.Invoke() ?? ZoomPursuitState.Idle;
        if (currentState != ZoomPursuitState.Magnify) SetCurrentState?.Invoke(ZoomPursuitState.Idle);
    }

    public void HandleHandGestureChanged(GestureType gestureType)
    {
        switch (gestureType)
        {
            case GestureType.PinchGesture:
                gestureHandler.HandlePinchGesture();
                break;
            case GestureType.RestingHand:
                gestureHandler.HandleRestingHandGesture();
                break;
            case GestureType.IndexAndThumbOpen:
                gestureHandler.HandleOpenGesture();
                break;
        }
    }

    public void HandleReleaseDetected()
    {
        gestureHandler.HandleReleaseDetected();
    }
}