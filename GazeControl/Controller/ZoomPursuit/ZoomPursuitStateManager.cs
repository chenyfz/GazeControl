namespace GazeControl.Controller.ZoomPursuit;

internal class ZoomPursuitStateManager(string controllerName)
{
    public ZoomPursuitState CurrentState { get; private set; } = ZoomPursuitState.Idle;


    public void SetState(ZoomPursuitState newState)
    {
        CurrentState = newState;
    }

    public bool IsInState(ZoomPursuitState state)
    {
        return CurrentState == state;
    }

    public bool IsNotInState(ZoomPursuitState state)
    {
        return CurrentState != state;
    }

    public void TransitionToHolding()
    {
        SetState(ZoomPursuitState.Holding);
    }

    public void TransitionToMagnify()
    {
        SetState(ZoomPursuitState.Magnify);
    }

    public void TransitionToIdle()
    {
        SetState(ZoomPursuitState.Idle);
    }
}