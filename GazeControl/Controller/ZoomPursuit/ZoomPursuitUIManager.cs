using GazeControl.UserControls.Gaze;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Manages the UI state for the ZoomPursuit feature,
///     controlling the visibility of the cursor and gaze visualization.
/// </summary>
internal class ZoomPursuitUIManager
{
    public void EnterInteractionState()
    {
        GazeVisualizationEvent.ShowGazeVisualization = true;
        CursorVisibilityEvent.ShowCursor = true;
    }

    public void EnterIdleState()
    {
        GazeVisualizationEvent.ShowGazeVisualization = false;
        CursorVisibilityEvent.ShowCursor = false;
    }

    public void EnterMagnifyState()
    {
        GazeVisualizationEvent.ShowGazeVisualization = false;
        CursorVisibilityEvent.ShowCursor = true;
    }

    public void UpdateStateOnHandAppeared(ZoomPursuitState currentState)
    {
        if (currentState != ZoomPursuitState.Magnify) EnterInteractionState();
    }

    public void UpdateStateOnHandDisappeared()
    {
        EnterIdleState();
    }

    public void UpdateStateOnRecover(bool hasHandDetected)
    {
        if (hasHandDetected)
            EnterInteractionState();
        else
            EnterIdleState();
    }

    public void UpdateStateOnModifierDown(ZoomPursuitState currentState)
    {
        if (currentState != ZoomPursuitState.Magnify) EnterInteractionState();
    }

    public void UpdateStateOnModifierUp(ZoomPursuitState currentState)
    {
        if (currentState != ZoomPursuitState.Magnify) EnterIdleState();
    }

    public void EnablePrecisionMode()
    {
        CursorVisibilityEvent.ShowCursor = false;
    }
}