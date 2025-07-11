using GazeControl.UserControls.Gaze;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Manages the UI state for the ZoomPursuit feature,
///     controlling the visibility of the cursor and gaze visualization.
/// </summary>
internal class ZoomPursuitUIManager
{
    private readonly CursorManager _cursorManager;

    public ZoomPursuitUIManager(CursorManager cursorManager)
    {
        _cursorManager = cursorManager;
    }

    public void EnterInteractionState()
    {
        GazeVisualizationEvent.ShowGazeVisualization = true;
        _cursorManager.ReplaceWithDot();
    }

    public void EnterIdleState()
    {
        GazeVisualizationEvent.ShowGazeVisualization = false;
        _cursorManager.RestoreSystemCursor();
    }

    public void EnterMagnifyState()
    {
        GazeVisualizationEvent.ShowGazeVisualization = false;
        _cursorManager.ReplaceWithDot();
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
        _cursorManager.RestoreSystemCursor();
    }
}