namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Configuration constants for the ZoomPursuit controller.
/// </summary>
public static class ZoomPursuitConfig
{
    /// <summary>
    ///     Drag activation time in milliseconds.
    /// </summary>
    public const int DRAG_ACTIVATION_MS = 350;

    /// <summary>
    ///     Cursor movement sensitivity.
    /// </summary>
    public const float CURSOR_SENSITIVITY = 400f;

    /// <summary>
    ///     Base sensitivity used to compute dynamic cursor movements during magnified adjustment.
    /// </summary>
    public const float DYNAMIC_CURSOR_BASE_SENSITIVITY = 200f;

    /// <summary>
    ///     Delay in milliseconds before entering hand control mode after magnification.
    /// </summary>
    public const int HAND_CONTROL_DELAY_MS = 150;

    /// <summary>
    ///     Grace period in milliseconds after recovery.
    /// </summary>
    public const int RECOVER_GRACE_PERIOD_MS = 100;

    /// <summary>
    ///     The minimum distance the hand must move to initiate cursor movement during a drag.
    /// </summary>
    public const float DRAG_MOVEMENT_THRESHOLD = 0.015f;
}