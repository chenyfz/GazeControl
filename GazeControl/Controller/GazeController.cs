using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Controller;

public abstract class GazeController : IGazeController
{
    public abstract string ControllerName { get; set; }

    public void Start()
    {
        EyeTrackingDataSource.Instance.OnDataUpdated += OnEyeTrackingUpdate;
        KeyboardShortcutManager.ModifiersDown += OnModifiersDown;
        KeyboardShortcutManager.ModifiersUp += OnModifiersUp;
        KeyboardShortcutManager.ShortPress += OnShortPress;
        KeyboardShortcutManager.LongPressDown += OnLongPressDown;
        KeyboardShortcutManager.LongPressUp += OnLongPressUp;
        KeyboardShortcutManager.LongPressHolding += OnLongPressHolding;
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

        OnStop();
    }

    protected virtual void OnStart()
    {
        Console.WriteLine(ControllerName + " Started");
    }

    protected virtual void OnStop()
    {
        Console.WriteLine(ControllerName + " Stoped");
    }

    protected virtual void OnEyeTrackingUpdate(ScreenPoint data)
    {
    }

    protected virtual void OnModifiersDown()
    {
        Console.WriteLine(ControllerName + ": Modifier Down");
    }

    protected virtual void OnModifiersUp()
    {
        Console.WriteLine(ControllerName + ": Modifier Up");
    }

    protected virtual void OnShortPress()
    {
        Console.WriteLine(ControllerName + ": Short Pressed");
    }

    protected virtual void OnLongPressDown()
    {
        Console.WriteLine(ControllerName + ": Long Press Down");
    }

    protected virtual void OnLongPressUp()
    {
        Console.WriteLine(ControllerName + ": Long Press Up");
    }

    protected virtual void OnLongPressHolding()
    {
        Console.WriteLine(ControllerName + ": Long Press Holding");
    }
}