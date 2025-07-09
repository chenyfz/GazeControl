using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.Services;
using GazeControl.SystemHelpers;
using Serilog;

namespace GazeControl.Controller;

public abstract class GazeController : IGazeController
{
    public abstract string ControllerName { get; set; }
    public abstract bool ShowShortcutLog { get; set; }

    public event EventHandler<ControllerEvent>? EventOccurred;

    public void Start()
    {
        EyeTrackingDataSource.Instance.OnDataUpdated += OnEyeTrackingUpdate;
        KeyboardShortcutManager.ModifiersDown += OnModifiersDown;
        KeyboardShortcutManager.ModifiersUp += OnModifiersUp;
        KeyboardShortcutManager.ShortPress += OnShortPress;
        KeyboardShortcutManager.LongPressDown += OnLongPressDown;
        KeyboardShortcutManager.LongPressUp += OnLongPressUp;
        KeyboardShortcutManager.LongPressHolding += OnLongPressHolding;

        GestureService.Instance.HandAppeared += OnHandAppeared;
        GestureService.Instance.HandDisappeared += OnHandDisappeared;
        GestureService.Instance.HandGestureChanged += OnHandGestureChanged;
        GestureService.Instance.ReleaseDetected += OnReleaseDetected;

        KeyboardShortcutManager.Start();

        OnStart();
    }

    public void Stop()
    {
        EyeTrackingDataSource.Instance.OnDataUpdated -= OnEyeTrackingUpdate;
        KeyboardShortcutManager.ModifiersDown -= OnModifiersDown;
        KeyboardShortcutManager.ModifiersUp -= OnModifiersUp;
        KeyboardShortcutManager.ShortPress -= OnShortPress;
        KeyboardShortcutManager.LongPressDown -= OnLongPressDown;
        KeyboardShortcutManager.LongPressUp -= OnLongPressUp;
        KeyboardShortcutManager.LongPressHolding -= OnLongPressHolding;
        KeyboardShortcutManager.Stop();

        GestureService.Instance.HandAppeared -= OnHandAppeared;
        GestureService.Instance.HandDisappeared -= OnHandDisappeared;
        GestureService.Instance.HandGestureChanged -= OnHandGestureChanged;
        GestureService.Instance.ReleaseDetected -= OnReleaseDetected;

        OnStop();
    }

    // default: simulate click
    public virtual void ForceCommit()
    {
        WindowsMouseHelper.Click();
        Emit(ControllerEventKind.PressEnd);
    }

    protected void Emit(ControllerEventKind kind,
        ScreenPoint? actionPoint = null,
        ScreenPoint? gazePoint = null,
        double? magnification = null,
        ScreenPoint? refPoint = null,
        GazePointRecord? sample = null,
        object? extra = null)
    {
        var evt = new ControllerEvent(kind, DateTime.UtcNow, actionPoint, gazePoint, magnification, refPoint, sample,
            extra);
        EventOccurred?.Invoke(this, evt);

        Log.Information("{@CtrlEvt}", new { Type = "ControllerEvent", Controller = ControllerName, evt });
    }

    protected virtual void OnStart()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Started", ControllerName);
    }

    protected virtual void OnStop()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Stoped", ControllerName);
    }

    protected virtual void OnEyeTrackingUpdate(ScreenPoint data)
    {
    }

    protected virtual void OnModifiersDown()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Modifier Down", ControllerName);
    }

    protected virtual void OnModifiersUp()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Modifier Up", ControllerName);
    }

    protected virtual void OnShortPress()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Short Pressed", ControllerName);
        Emit(ControllerEventKind.Click);
    }

    protected virtual void OnLongPressDown()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Long Press Down", ControllerName);
        Emit(ControllerEventKind.PressBegin);
    }

    protected virtual void OnLongPressUp()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Long Press Up", ControllerName);
        Emit(ControllerEventKind.PressEnd);
    }

    protected virtual void OnLongPressHolding()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Long Press Holding", ControllerName);
    }

    protected virtual void OnHandAppeared()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Hand Appeared", ControllerName);
    }

    protected virtual void OnHandDisappeared()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Hand Disappeared", ControllerName);
    }

    protected virtual void OnHandGestureChanged(GestureType gestureType)
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Hand Gesture Changed to {G}", ControllerName, gestureType);
    }

    protected virtual void OnReleaseDetected()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Release Detected", ControllerName);
    }

    protected virtual void Recover()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Cancel Zoom", ControllerName);
    }

    protected void EmitMagnify(double factor, ControllerEventKind stage, ScreenPoint? refPt = null)
    {
        EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gp);
        Emit(stage, gazePoint: gp.Calibrated, magnification: factor, refPoint: refPt);
    }

    protected void EmitGazeStreaming(ScreenPoint gazePoint, ScreenPoint refPoint, GazePointRecord sample)
    {
        Emit(ControllerEventKind.GazeStreaming, gazePoint: gazePoint, refPoint: refPoint, sample: sample);
    }
}