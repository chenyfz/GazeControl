using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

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
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Started");
    }

    protected virtual void OnStop()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Stoped");
    }

    protected virtual void OnEyeTrackingUpdate(ScreenPoint data)
    {
    }

    protected virtual void OnModifiersDown()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Modifier Down");
    }

    protected virtual void OnModifiersUp()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Modifier Up");
    }

    protected virtual void OnModifiedSpaceDown()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Modifier and Space Down");
    }

    protected virtual void OnShortPress()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Short Pressed");
    }

    protected virtual void OnLongPressDown()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Long Press Down");
    }

    protected virtual void OnLongPressUp()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Long Press Up");
    }

    protected virtual void OnLongPressHolding()
    {
        if (ShowShortcutLog) Console.WriteLine($"[{ControllerName}]: Long Press Holding");
    }
}