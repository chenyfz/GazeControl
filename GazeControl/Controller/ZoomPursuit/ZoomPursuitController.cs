using GazeControl.Screen;
using GazeControl.Services;
using GazeControl.UserControls.Gaze;
using Serilog;

namespace GazeControl.Controller.ZoomPursuit;

/// <summary>
///     The main controller for the ZoomPursuit feature, responsible for coordinating various components.
/// </summary>
public class ZoomPursuitController : GazeController
{
    private readonly ZoomPursuitGazeData _data = new(4);
    private readonly ZoomPursuitEyeTrackingProcessor _eyeTrackingProcessor;
    private readonly ZoomPursuitGestureHandler _gestureHandler;
    private readonly HandControlSession _handControlSession = new();
    private readonly ZoomPursuitHandEventRouter _handEventRouter;
    private readonly ZoomPursuitKeyboardHandler _keyboardHandler;
    private readonly ZoomPursuitMagnifier _magnifier;
    private readonly PinchSession _pinchSession = new();
    private readonly ZoomPursuitStateManager _stateManager;
    private readonly ZoomPursuitUIManager _uiManager;

    public ZoomPursuitController(CursorManager cursorManager)
    {
        _uiManager = new ZoomPursuitUIManager(cursorManager);
        _stateManager = new ZoomPursuitStateManager(ControllerName);
        _gestureHandler = new ZoomPursuitGestureHandler(_pinchSession, _handControlSession, _data);
        _magnifier = new ZoomPursuitMagnifier(_data, _pinchSession);
        _keyboardHandler = new ZoomPursuitKeyboardHandler(_uiManager);
        _handEventRouter = new ZoomPursuitHandEventRouter(_gestureHandler, _handControlSession, _pinchSession);
        _eyeTrackingProcessor =
            new ZoomPursuitEyeTrackingProcessor(_data, _handControlSession, _magnifier, _gestureHandler, _uiManager);

        _gestureHandler.OnZoomRequested += InitialZoom;
        _gestureHandler.OnRecoverRequested += Recover;
        _gestureHandler.GetCurrentState += () => _stateManager.CurrentState;

        // _magnifier.OnMagnifyEvent += (zoom, kind, point) => EmitMagnify(zoom, kind, point);

        _keyboardHandler.OnShortClickRequested += OnShortPress;
        _keyboardHandler.OnInitialZoomRequested += InitialZoom;
        _keyboardHandler.OnFollowUpZoomRequested += FollowUpZoom;
        _keyboardHandler.OnZoomConfirmRequested += ZoomConfirm;
        _keyboardHandler.OnRecoverRequested += Recover;
        _keyboardHandler.GetCurrentState += () => _stateManager.CurrentState;
        _keyboardHandler.SetCurrentState += state => _stateManager.SetState(state);

        _handEventRouter.GetCurrentState += () => _stateManager.CurrentState;
        _handEventRouter.SetCurrentState += state => _stateManager.SetState(state);

        _eyeTrackingProcessor.GetCurrentState += () => _stateManager.CurrentState;
        // _eyeTrackingProcessor.OnGazeStreamingRequested += EmitGazeStreaming;
    }

    private ZoomPursuitState State => _stateManager.CurrentState;

    public sealed override string ControllerName { get; set; } = "Zoom Pursuit Controller";
    public override bool ShowShortcutLog { get; set; } = true;

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);
        _eyeTrackingProcessor.ProcessEyeTrackingData();
    }

    protected override void OnStart()
    {
        base.OnStart();
        _magnifier.StartMagnification();
    }

    protected override void OnStop()
    {
        base.OnStop();
        _magnifier.StopMagnification();
        _gestureHandler.Cleanup();
        _keyboardHandler.Reset();
    }

    private void InitialZoom()
    {
        _uiManager.EnterMagnifyState();
        _magnifier.InitialZoom();
        _stateManager.TransitionToMagnify();
    }

    private void FollowUpZoom()
    {
        _uiManager.EnterMagnifyState();
        _magnifier.FollowUpZoom();
        _pinchSession.Reset();
    }

    private void ZoomConfirm()
    {
        _magnifier.ZoomConfirm();
    }

    protected override void Recover()
    {
        if (State != ZoomPursuitState.Magnify) return;

        var sessionId = _data.MagnificationSessionId;
        if (sessionId != Guid.Empty)
        {
            var eventType = _handControlSession.IsActive
                ? "[ZoomPursuit] Magnify Cancelled After Compensation"
                : "[ZoomPursuit] Magnify Cancelled Before Compensation";

            Log.ForContext("MagnificationSessionId", sessionId)
                .Information(eventType);
        }

        base.Recover();
        _stateManager.TransitionToIdle();
        _magnifier.RecoverFromMagnification();

        if (_handControlSession.IsActive)
        {
            GestureService.Instance.HandPositionUpdated -= _gestureHandler.HandleHandMoveDuringHandControl;
            _handControlSession.MarkRecovered();
        }

        _handControlSession.Reset();
        _pinchSession.Reset();

        _uiManager.UpdateStateOnRecover(GestureService.Instance.HasHandDetected);
    }

    public override void ForceCommit()
    {
        if (State != ZoomPursuitState.Magnify) return;
        ZoomConfirm();
        Recover();
        _stateManager.TransitionToIdle();
    }

    #region shortcut control

    protected override void OnModifiersDown()
    {
        _keyboardHandler.HandleModifiersDown();
    }

    protected override void OnModifiersUp()
    {
        _keyboardHandler.HandleModifiersUp();
    }

    protected override void OnShortPress()
    {
        _keyboardHandler.HandleShortPress();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        _keyboardHandler.HandleLongPressDown();
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();
        _keyboardHandler.HandleLongPressHolding();
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();
        _keyboardHandler.HandleLongPressUp();
    }

    #endregion shortcut control

    #region hand gesture control

    protected override void OnHandAppeared()
    {
        base.OnHandAppeared();
        _handEventRouter.HandleHandAppeared();
        _uiManager.UpdateStateOnHandAppeared(State);
    }

    protected override void OnHandDisappeared()
    {
        base.OnHandDisappeared();
        _handEventRouter.HandleHandDisappeared();
        _uiManager.UpdateStateOnHandDisappeared();
    }

    protected override void OnHandGestureChanged(GestureType gestureType)
    {
        base.OnHandGestureChanged(gestureType);
        _handEventRouter.HandleHandGestureChanged(gestureType);
    }

    protected override void OnReleaseDetected()
    {
        base.OnReleaseDetected();
        _handEventRouter.HandleReleaseDetected();
    }

    #endregion
}