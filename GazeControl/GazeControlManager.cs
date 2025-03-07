using System.Runtime.InteropServices;
using System.Windows;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl;

public class GazeControlManager(ScreenInfo screenInfo, IEyeTrackingProvider eyeTrackingProvider)
{
    private PhysicalPosition _target;
    private bool _isMagnifyStarted;
    private bool _isMagnifyEnded;
    private bool _isMagnifyRecoverStarted;
    private bool _isMagnifyRecoverEnded;
    private PhysicalPosition _positionBeforeMagnified = new();

    private const float TargetZoom = 1.5f;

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
        WindowsDrawingHelper.DrawCircle(_target.X, _target.Y);

        if (_isMagnifyStarted )
        {
            if (_positionBeforeMagnified.X == -1)
                _positionBeforeMagnified = new PhysicalPosition(x: data.PhysicalX, y: data.PhysicalY);
            _target = new PhysicalPosition(
                x: data.PhysicalX + (int) ((data.PhysicalX - _positionBeforeMagnified.X) / TargetZoom),
                y: data.PhysicalY + (int) ((data.PhysicalY - _positionBeforeMagnified.Y) / TargetZoom));
        }
        
        else
        {
            _target = new PhysicalPosition(x: data.PhysicalX, y: data.PhysicalY);
        }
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