using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;

namespace GazeControl.Controller;

public abstract class GazeController : IGazeController
{
    public void Start()
    {
        EyeTrackingDataSource.Instance.OnDataUpdated += OnEyeTrackingUpdate;
        KeyboardShortcutManager.ModifiersDown += OnModifiersDown;
        KeyboardShortcutManager.ModifiersUp += OnModifiersUp;
        KeyboardShortcutManager.ShortPress += OnShortPress;
        KeyboardShortcutManager.LongPressDown += OnLongPressDown;
        KeyboardShortcutManager.LongPressUp += OnLongPressUp;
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
        KeyboardShortcutManager.Stop();

        OnStop();
    }

    protected virtual void OnStart()
    {
    }

    protected virtual void OnStop()
    {
    }

    protected virtual void OnEyeTrackingUpdate(EyeTrackingData data)
    {
    }

    protected virtual void OnModifiersDown()
    {
    }

    protected virtual void OnModifiersUp()
    {
    }

    protected virtual void OnShortPress()
    {
    }

    protected virtual void OnLongPressDown()
    {
    }

    protected virtual void OnLongPressUp()
    {
    }
}