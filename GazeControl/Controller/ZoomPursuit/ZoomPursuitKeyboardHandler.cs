using GazeControl.SystemHelpers;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Handles all keyboard-related events for the ZoomPursuit feature. Cancel mode is deleted, checkout other branch for
///     related code.
/// </summary>
internal class ZoomPursuitKeyboardHandler(ZoomPursuitUIManager uiManager)
{
    private int _holdingInvokeCount; // Counter for long-press holding executions.

    public event Action? OnShortClickRequested;
    public event Action? OnInitialZoomRequested;
    public event Action? OnFollowUpZoomRequested;
    public event Action? OnZoomConfirmRequested;
    public event Action? OnRecoverRequested;
    public event Func<ZoomPursuitState>? GetCurrentState;
    public event Action<ZoomPursuitState>? SetCurrentState;

    public void HandleModifiersDown()
    {
        var currentState = GetCurrentState?.Invoke() ?? ZoomPursuitState.Idle;

        uiManager.UpdateStateOnModifierDown(currentState);
        if (currentState != ZoomPursuitState.Magnify) SetCurrentState?.Invoke(ZoomPursuitState.Holding);
    }

    public void HandleModifiersUp()
    {
        var currentState = GetCurrentState?.Invoke() ?? ZoomPursuitState.Idle;

        uiManager.UpdateStateOnModifierUp(currentState);
        if (currentState != ZoomPursuitState.Magnify) SetCurrentState?.Invoke(ZoomPursuitState.Idle);
    }

    public void HandleShortPress()
    {
        OnShortClickRequested?.Invoke();
        WindowsMouseHelper.Click();
    }

    public void HandleLongPressDown()
    {
        _holdingInvokeCount = 0; // Reset counter at the beginning of a long press.
        OnInitialZoomRequested?.Invoke();
    }

    public void HandleLongPressHolding()
    {
        if (_holdingInvokeCount >= 1) return; // Limit to one follow-up zoom.

        _holdingInvokeCount++;
        OnFollowUpZoomRequested?.Invoke();
    }

    public void HandleLongPressUp()
    {
        OnZoomConfirmRequested?.Invoke();
        OnRecoverRequested?.Invoke();
    }

    public void Reset()
    {
        _holdingInvokeCount = 0;
    }
}