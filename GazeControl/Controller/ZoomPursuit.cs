using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller;

public enum MagnificationState
{
    Idle,
    Magnifying,
    Magnified,
    Recovering
}

public class ZoomPursuit(ScreenInfo screenInfo, IEyeTrackingProvider eyeTrackingProvider)
{
    private const float TargetZoom = 1.75f;
    private MagnificationState _magnificationState = MagnificationState.Idle;
    private PhysicalPosition _positionBeforeMagnified = new();
    private PhysicalPosition _target;

    public void Start()
    {
        eyeTrackingProvider.EyeTrackingUpdate += OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyDown += OnKeyDown;
        WindowsKeyboardHelper.KeyUp += OnKeyUp;
    }

    public void Stop()
    {
        eyeTrackingProvider.EyeTrackingUpdate -= OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyDown -= OnKeyDown;
        WindowsKeyboardHelper.KeyUp -= OnKeyUp;
    }

    private void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        if (!EyeTrackingDataManager.Instance.TryGetStableGazePoint(out var stableData))
            stableData = data;

        if (_magnificationState is MagnificationState.Magnifying or MagnificationState.Magnified)
        {
            if (!_positionBeforeMagnified.Initialized)
                _positionBeforeMagnified = new PhysicalPosition(stableData.PhysicalX, stableData.PhysicalY);

            _target = new PhysicalPosition(
                _positionBeforeMagnified.X + (int)((stableData.PhysicalX - _positionBeforeMagnified.X) / (TargetZoom - 1)),
                _positionBeforeMagnified.Y + (int)((stableData.PhysicalY - _positionBeforeMagnified.Y) / (TargetZoom - 1))
            );
        }
        else
        {
            _target = new PhysicalPosition(
                stableData.PhysicalX,
                stableData.PhysicalY);
        }

        WindowsCursorHelper.MoveCursor(_target.X, _target.Y);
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

    private void MouseLeftButtonDown()
    {
        WindowsCursorHelper.MoveCursor(_target.X, _target.Y);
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
    public readonly int X = x;
    public readonly int Y = y;
    public readonly bool Initialized = initialized;

    public PhysicalPosition() : this(-1, -1, false)
    {
    }
}