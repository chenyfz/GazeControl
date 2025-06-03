using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Services;
using Serilog;

namespace GazeControl.Controller;

public abstract class GazeController : IGazeController
{
    public abstract string ControllerName { get; set; }
    public abstract bool ShowShortcutLog { get; set; }

    public void Start()
    {
        EyeTrackingDataSource.Instance.OnDataUpdated += OnEyeTrackingUpdate;
        KeyboardShortcutManager.ModifiersDown += OnModifiersDown;
        KeyboardShortcutManager.ModifiersUp += OnModifiersUp;
        KeyboardShortcutManager.ShortPress += OnShortPress;
        KeyboardShortcutManager.LongPressDown += OnLongPressDown;
        KeyboardShortcutManager.LongPressUp += OnLongPressUp;
        KeyboardShortcutManager.LongPressHolding += OnLongPressHolding;
        KeyboardShortcutManager.ModifiedSpaceDown += OnModifiedSpaceDown;
        GestureService.Instance.HandLost += OnHandLost;
        GestureService.Instance.HandDetected += OnHandDetected;
        GestureService.Instance.PinchDetected += OnPinchDetected;
        GestureService.Instance.RestingHandDetected += OnRestingHandDetected;
        GestureService.Instance.IndexAndThumbOpenDetected += OnIndexAndThumbOpenDetected;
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
        KeyboardShortcutManager.ModifiedSpaceDown -= OnModifiedSpaceDown;
        KeyboardShortcutManager.Stop();

        OnStop();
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

    protected virtual void OnModifiedSpaceDown()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Modifier and Space Down", ControllerName);
    }

    protected virtual void OnShortPress()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Short Pressed", ControllerName);
    }

    protected virtual void OnLongPressDown()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Long Press Down", ControllerName);
    }

    protected virtual void OnLongPressUp()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Long Press Up", ControllerName);
    }

    protected virtual void OnLongPressHolding()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Long Press Holding", ControllerName);
    }

    protected virtual void OnHandLost()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Hand Lost", ControllerName);
    }

    protected virtual void OnHandDetected()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Hand Detected", ControllerName);
    }

    protected virtual void OnPinchDetected()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Pinch Detected", ControllerName);
    }

    protected virtual void OnRestingHandDetected()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Resting Hand Detected", ControllerName);
    }

    protected virtual void OnIndexAndThumbOpenDetected()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Index and Thumb Open Detected", ControllerName);
    }

    protected virtual void Recover()
    {
        if (ShowShortcutLog) Log.Information("[{S}]: Cancel Zoom", ControllerName);
    }
}