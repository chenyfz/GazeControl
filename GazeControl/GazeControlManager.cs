using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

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
    private const float TargetZoom = 2f;
    private MagnificationState _magnificationState = MagnificationState.Idle;
    private PhysicalPosition _positionBeforeMagnified = new();
    private PhysicalPosition _target;

    public void Start()
    {
        eyeTrackingProvider.EyeTrackingUpdate += OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyUp += Console.WriteLine;
        WindowsKeyboardHelper.KeyDown += OnKeyDown;
        WindowsKeyboardHelper.KeyUp += OnKeyUp;
    }

    public void Stop()
    {
        eyeTrackingProvider.EyeTrackingUpdate -= OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyUp -= Console.WriteLine;
        WindowsKeyboardHelper.KeyDown -= OnKeyDown;
        WindowsKeyboardHelper.KeyUp -= OnKeyUp;
    }

    private void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        // WindowsDrawingHelper.DrawCircle(_target.X, _target.Y);
        if (_magnificationState == MagnificationState.Magnifying)
        {
            if (_positionBeforeMagnified.X == -1)
                _positionBeforeMagnified = new PhysicalPosition(data.PhysicalX, data.PhysicalY);
            
            // _target = new PhysicalPosition(
            //     2 * _positionBeforeMagnified.X - data.PhysicalX + (int)((data.PhysicalX - _positionBeforeMagnified.X) / TargetZoom),
            //     2 * _positionBeforeMagnified.Y - data.PhysicalY + (int)((data.PhysicalY - _positionBeforeMagnified.Y) / TargetZoom));
            
            // todo special case for 2x, need to figure out the right formula
        }

        _target = new PhysicalPosition(
            data.PhysicalX,
            data.PhysicalY);
        WindowsCursorHelper.MoveCursor(_target.X, _target.Y);
    }

    private void OnKeyDown(int vkCode)
    {
        switch (vkCode)
        {
            case 38: // temporary code, up key
                Magnify();
                break;
            case 39: // temporary code, right key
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
        WindowsCursorHelper.MoveCursorAndClick(_target.X, _target.Y);
    }

    private void OnKeyUp(int vkCode)
    {
        switch (vkCode)
        {
            case 38: // temporary code, up key
                MagnifyRecover();
                break;
            case 39: // temporary code, right key
                MouseLeftButtonUp();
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

    private void MouseLeftButtonUp()
    {
    }
}

public struct PhysicalPosition(int x, int y)
{
    public int X = x;
    public int Y = y;

    public PhysicalPosition() : this(-1, -1)
    {
    }
}