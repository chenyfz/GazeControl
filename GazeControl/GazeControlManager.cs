using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl;

public class GazeControlManager(ScreenInfo screenInfo, IEyeTrackingProvider eyeTrackingProvider)
{
    private const float TargetZoom = 2f;
    private bool _isMagnifyEnded;
    private bool _isMagnifyRecoverEnded;
    private bool _isMagnifyRecoverStarted;
    private bool _isMagnifyStarted;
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
    }

    private void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        // WindowsDrawingHelper.DrawCircle(_target.X, _target.Y);
        if (_isMagnifyStarted)
        {
            if (_positionBeforeMagnified.X == -1)
                _positionBeforeMagnified = new PhysicalPosition(data.PhysicalX, data.PhysicalY);
            // _target = new PhysicalPosition(
            //     2 * _positionBeforeMagnified.X - data.PhysicalX + (int)((data.PhysicalX - _positionBeforeMagnified.X) / TargetZoom),
            //     2 * _positionBeforeMagnified.Y - data.PhysicalY + (int)((data.PhysicalY - _positionBeforeMagnified.Y) / TargetZoom));
            
            // todo special case for 2x, need to figure out the right formula
            _target = new PhysicalPosition(
                data.PhysicalX,
                data.PhysicalY);
        }

        else
        {
            _target = new PhysicalPosition(data.PhysicalX, data.PhysicalY);
        }
        
        WindowsCursorHelper.MoveCursor(_target.X, _target.Y);
    }

    private void OnKeyDown(int vkCode)
    {
        if (vkCode == 38) Magnify();
        else if (vkCode == 39) MouseLeftButtonDown();
    }

    private async Task Magnify()
    {
        _isMagnifyRecoverStarted = false;
        _isMagnifyRecoverEnded = false;

        _isMagnifyStarted = true;
        await WindowsMagnificationHelper.Magnify(TargetZoom, _target.X, _target.Y);
        _isMagnifyEnded = true;
    }

    private void MouseLeftButtonDown()
    {
        WindowsCursorHelper.MoveCursorAndClick(_target.X, _target.Y);
    }

    private void OnKeyUp(int vkCode)
    {
        if (vkCode == 38) MagnifyRecover();
        else if (vkCode == 39) MouseLeftButtonUp();
    }

    private async Task MagnifyRecover()
    {
        _isMagnifyStarted = false;
        _isMagnifyEnded = false;
        _isMagnifyRecoverStarted = true;
        await WindowsMagnificationHelper.Recover();
        _isMagnifyRecoverEnded = true;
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