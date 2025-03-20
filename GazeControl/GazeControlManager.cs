using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl;

public enum MagnificationState
{
    Idle,
    Magnifying,
    Magnified,
    Recovering
}

public class GazeControlManager(ScreenInfo screenInfo, IEyeTrackingProvider eyeTrackingProvider)
{
    private const float TargetZoom = 1.75f;
    private MagnificationState _magnificationState = MagnificationState.Idle;
    private PhysicalPosition _positionBeforeMagnified = new();
    private PhysicalPosition _target;
    private readonly GazeOverlayWindow _overlayWindow = new(screenInfo);

    public void Start()
    {
        eyeTrackingProvider.EyeTrackingUpdate += OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyUp += Console.WriteLine;
        WindowsKeyboardHelper.KeyDown += OnKeyDown;
        WindowsKeyboardHelper.KeyUp += OnKeyUp;
        _overlayWindow.Show();
    }

    public void Stop()
    {
        eyeTrackingProvider.EyeTrackingUpdate -= OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyUp -= Console.WriteLine;
        WindowsKeyboardHelper.KeyDown -= OnKeyDown;
        WindowsKeyboardHelper.KeyUp -= OnKeyUp;
        _overlayWindow.Close();
    }

    private void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        if (_magnificationState is MagnificationState.Magnifying or MagnificationState.Magnified)
        {
            if (!_positionBeforeMagnified.Initialized)
                _positionBeforeMagnified = new PhysicalPosition(data.PhysicalX, data.PhysicalY);

            _target = new PhysicalPosition(
                _positionBeforeMagnified.X + (int)((data.PhysicalX - _positionBeforeMagnified.X) / (TargetZoom - 1)),
                _positionBeforeMagnified.Y + (int)((data.PhysicalY - _positionBeforeMagnified.Y) / (TargetZoom - 1))
            );
        }
        else
        {
            _target = new PhysicalPosition(
                data.PhysicalX,
                data.PhysicalY);
        }

        _overlayWindow.UpdatePosition(_target.X, _target.Y);
    }

    private void OnKeyDown(int vkCode)
    {
        switch (vkCode)
        {
            case Keys.RControl:
                Magnify();
                break;
            case Keys.RAlt:
                MouseLeftButtonDown();
                break;
        }
    }

    private async Task Magnify()
    {
        _magnificationState = MagnificationState.Magnifying;
        await WindowsMagnificationHelper.Magnify(TargetZoom, _target.X, _target.Y);
        _magnificationState = MagnificationState.Magnified;
    }

    private async void MouseLeftButtonDown()
    {
        WindowsCursorHelper.MoveCursor(_target.X, _target.Y);
        await Task.Delay(16);
        WindowsCursorHelper.MouseLeftDown();
    }

    private void MouseRightButtonUp()
    {
        WindowsCursorHelper.MouseLeftUp();
    }

    private void OnKeyUp(int vkCode)
    {
        switch (vkCode)
        {
            case Keys.RControl:
                MagnifyRecover();
                break;
            case Keys.RAlt:
                MouseRightButtonUp();
                break;
        }
    }

    private async Task MagnifyRecover()
    {
        _magnificationState = MagnificationState.Recovering;
        await WindowsMagnificationHelper.Recover();
        _magnificationState = MagnificationState.Idle;
        _positionBeforeMagnified = new PhysicalPosition();
    }
}

public struct PhysicalPosition(int x, int y, bool initialized = true)
{
    public int X = x;
    public int Y = y;
    public bool Initialized = initialized;

    public PhysicalPosition() : this(-1, -1, false)
    {
    }
}