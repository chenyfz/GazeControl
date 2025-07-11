using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.Services;
using GazeControl.SystemHelpers;
using Serilog;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     Handles all gesture-related logic for the ZoomPursuit feature.
/// </summary>
internal class ZoomPursuitGestureHandler(
    PinchSession pinchSession,
    HandControlSession handControlSession,
    ZoomPursuitGazeData data)
{
    private const int REST_RECOVER_DELAY_MS = 180;

    private CancellationTokenSource _recoverDelayCts = new();

    private float GetDynamicCursorSensitivity()
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;

        // Angular error (degrees) between corrected and calibrated gaze.
        var compensationDeg = data.CurrentCorrection.LogicalLength() * screenInfo.DegreePerLogicalPx;

        // Base sensitivity configured in ZoomPursuitConfig.
        var baseMovementPerPalmDistance =
            ZoomPursuitConfig.DYNAMIC_CURSOR_BASE_SENSITIVITY * screenInfo.LogicalPxPerDegree;

        // Ensure a minimum multiplier of 1 so the cursor always moves even for tiny angular errors.
        var multiplier = (float)Math.Max(1.0, compensationDeg);

        return (float)baseMovementPerPalmDistance * multiplier;
    }

    public event Action? OnZoomRequested;
    public event Action? OnRecoverRequested;
    public event Func<ZoomPursuitState>? GetCurrentState;

    public void HandlePinchGesture()
    {
        _recoverDelayCts.Cancel();

        if (pinchSession.IsActive) EndPinchSession();

        var currentState = GetCurrentState?.Invoke() ?? ZoomPursuitState.Idle;
        if (currentState == ZoomPursuitState.Magnify)
        {
            if (handControlSession.IsActive)
                GestureService.Instance.HandPositionUpdated -= HandleHandMoveDuringHandControl;
            StartMagnifyStatePinchSession();
        }
        else
        {
            StartPinchSession();
        }
    }

    public void HandleRestingHandGesture()
    {
        EndPinchSession();

        var currentState = GetCurrentState?.Invoke() ?? ZoomPursuitState.Idle;
        if (currentState != ZoomPursuitState.Magnify) return;

        _recoverDelayCts.Cancel();
        _recoverDelayCts = new CancellationTokenSource();
        var token = _recoverDelayCts.Token;
        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(REST_RECOVER_DELAY_MS, token);
                if (!token.IsCancellationRequested) OnRecoverRequested?.Invoke();
            }
            catch (TaskCanceledException)
            {
                // ignored
            }
        }, token);
    }

    public void HandleOpenGesture()
    {
        _recoverDelayCts.Cancel();
        EndPinchSession();
        OnZoomRequested?.Invoke();
    }

    public void HandleReleaseDetected(bool causedByLostHand = false)
    {
        _recoverDelayCts.Cancel();
        EndPinchSession(!causedByLostHand);
    }

    private void StartPinchSession()
    {
        var shouldPreserveCursor = handControlSession.IsInGracePeriod(ZoomPursuitConfig.RECOVER_GRACE_PERIOD_MS) ||
                                   handControlSession.IsActive;

        var tapPoint = data.Calibrated;
        pinchSession.TapTargetPoint = tapPoint;

        Log.ForContext("ClickPoint", tapPoint, true)
            .ForContext("MagnificationSessionId", Guid.NewGuid())
            .Information("[ZoomPursuit] Direct Pinch");

        if (!shouldPreserveCursor)
            WindowsMouseHelper.MoveCursor(tapPoint);

        var handX = GestureService.Instance.LastPosX;
        var handY = GestureService.Instance.LastPosY;
        pinchSession.StartSession(handX, handY);
        handControlSession.JustRecovered = false;

        GestureService.Instance.HandPositionUpdated += OnHandPositionUpdatedDuringPinch;
    }

    private void StartMagnifyStatePinchSession()
    {
        var handX = GestureService.Instance.LastPosX;
        var handY = GestureService.Instance.LastPosY;
        pinchSession.StartSession(handX, handY, true);

        // Log the start of Magnified Pinch
        Log.ForContext("StartPoint", data.Corrected, true)
            .ForContext("MagnificationSessionId", data.MagnificationSessionId)
            .Information("[ZoomPursuit] Magnified Pinch Started");

        // Note: calibration data should be added upon successful completion, not at the start
        // EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
        //     data.UncalibratedSnapshot,
        //     data.Corrected);

        GestureService.Instance.HandPositionUpdated += OnHandPositionUpdatedDuringPinch;
    }

    private void EndPinchSession(bool performClick = true)
    {
        if (!pinchSession.IsActive) return;

        if (pinchSession.IsDragging)
            WindowsMouseHelper.MouseLeftUp();

        if (performClick)
        {
            if (pinchSession.IsMagnifyStateDragging)
            {
                var clickPoint = WindowsMouseHelper.GetCursorPosition();
                Log.ForContext("ClickPoint", clickPoint, true)
                    .ForContext("MagnificationSessionId", data.MagnificationSessionId)
                    .Information("[ZoomPursuit] Magnified Pinch Completed");
                WindowsMouseHelper.Click();

                // Add calibration data only when magnified pinch is successfully completed
                EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                    data.UncalibratedSnapshot,
                    data.Corrected);
            }
            else if (!pinchSession.IsDragging)
            {
                WindowsMouseHelper.MoveCursor(pinchSession.TapTargetPoint);
                WindowsMouseHelper.Click();
            }
        }
        else
        {
            // Log the cancellation of Magnified Pinch even if no click is performed
            if (pinchSession.IsMagnifyStateDragging)
            {
                var currentPoint = WindowsMouseHelper.GetCursorPosition();
                Log.ForContext("CancelledPoint", currentPoint, true)
                    .ForContext("MagnificationSessionId", data.MagnificationSessionId)
                    .Information("[ZoomPursuit] Magnified Pinch Cancelled");
            }
        }

        GestureService.Instance.HandPositionUpdated -= OnHandPositionUpdatedDuringPinch;
        pinchSession.Reset();
    }

    private void OnHandPositionUpdatedDuringPinch(float x, float y)
    {
        if (!pinchSession.IsActive) return;

        var deltaX = x - pinchSession.LastX;
        var deltaY = y - pinchSession.LastY;

        pinchSession.LastX = x;
        pinchSession.LastY = y;

        var elapsed = (DateTime.UtcNow - pinchSession.StartTime).TotalMilliseconds;

        if (!pinchSession.IsDragging && elapsed >= ZoomPursuitConfig.DRAG_ACTIVATION_MS)
        {
            pinchSession.IsDragging = true;
            WindowsMouseHelper.MouseLeftDown();
        }

        if (!pinchSession.IsDragging) return;

        var totalDistance =
            (float)Math.Sqrt(Math.Pow(x - pinchSession.StartX, 2) + Math.Pow(y - pinchSession.StartY, 2));
        if (!(totalDistance > ZoomPursuitConfig.DRAG_MOVEMENT_THRESHOLD)) return;

        var sensitivity = pinchSession.IsMagnifyStateDragging
            ? GetDynamicCursorSensitivity()
            : ZoomPursuitConfig.CURSOR_SENSITIVITY;
        var pxDx = (int)(-deltaX * sensitivity);
        var pxDy = (int)(deltaY * sensitivity);
        if (pxDx != 0 || pxDy != 0)
            WindowsMouseHelper.MoveCursorBy(pxDx, pxDy);
    }

    public void HandleHandMoveDuringHandControl(float x, float y)
    {
        if (pinchSession.IsActive) return;

        var dx = x - handControlSession.LastX;
        var dy = y - handControlSession.LastY;

        handControlSession.LastX = x;
        handControlSession.LastY = y;

        var zoomFactor = ZoomState.CurrentZoomLevel;
        var sensitivity = GetDynamicCursorSensitivity() / 2 / zoomFactor;
        var pxDx = (int)(-dx * sensitivity);
        var pxDy = (int)(dy * sensitivity);

        if (pxDx != 0 || pxDy != 0)
            WindowsMouseHelper.MoveCursorBy(pxDx, pxDy);
    }

    public void Cleanup()
    {
        _recoverDelayCts.Cancel();
        GestureService.Instance.HandPositionUpdated -= OnHandPositionUpdatedDuringPinch;
    }
}