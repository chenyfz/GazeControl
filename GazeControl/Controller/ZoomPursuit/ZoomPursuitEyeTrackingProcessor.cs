using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.Services;
using GazeControl.SystemHelpers;
using Serilog;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Processes eye tracking data for the ZoomPursuit feature,
///     handling the logic for different states based on gaze input.
/// </summary>
internal class ZoomPursuitEyeTrackingProcessor(
    ZoomPursuitGazeData data,
    HandControlSession handControlSession,
    ZoomPursuitMagnifier magnifier,
    ZoomPursuitGestureHandler gestureHandler,
    ZoomPursuitUIManager uiManager)
{
    public event Func<ZoomPursuitState>? GetCurrentState;

    public void ProcessEyeTrackingData()
    {
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gazePoint))
            return;

        data.Update(gazePoint.Calibrated, gazePoint.Uncalibrated);

        var currentState = GetCurrentState?.Invoke() ?? ZoomPursuitState.Idle;

        switch (currentState)
        {
            case ZoomPursuitState.Holding:
                ProcessHoldingState();
                break;
            case ZoomPursuitState.Magnify:
                ProcessMagnifyState(gazePoint);
                break;
            case ZoomPursuitState.Idle:
            default:
                // No special processing is needed in the Idle state.
                break;
        }
    }

    private void ProcessHoldingState()
    {
        // WindowsMouseHelper.MoveCursor(data.Calibrated);
    }

    private void ProcessMagnifyState(GazePointRecord gazePoint)
    {
        if (handControlSession.IsActive) return;
        magnifier.HandleMagnifyState();
        // OnGazeStreamingRequested?.Invoke(data.Calibrated, data.Corrected, gazePoint);

        if (handControlSession.MagnifyStartTime == default)
        {
            handControlSession.MagnifyStartTime = DateTime.UtcNow;
            return;
        }

        var elapsedMs = (DateTime.UtcNow - handControlSession.MagnifyStartTime).TotalMilliseconds;
        if (elapsedMs <= ZoomPursuitConfig.HAND_CONTROL_DELAY_MS + 600) return;

        // Enter precision adjustment phase: show the original cursor to allow the user to see the precise position.

        Log.ForContext("CompensatedPoint", data.Corrected, true)
            .ForContext("MagnificationSessionId", data.MagnificationSessionId)
            .Information("[ZoomPursuit] Magnify Compensated");

        uiManager.EnablePrecisionMode();

        handControlSession.IsActive = true;
        handControlSession.LastX = GestureService.Instance.LastPosX;
        handControlSession.LastY = GestureService.Instance.LastPosY;
        GestureService.Instance.HandPositionUpdated += gestureHandler.HandleHandMoveDuringHandControl;
    }
}