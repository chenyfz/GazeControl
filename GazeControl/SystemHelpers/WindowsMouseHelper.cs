using System.Runtime.InteropServices;
using GazeControl.Screen;

namespace GazeControl.SystemHelpers;

public static class WindowsMouseHelper
{
    private const int INPUT_MOUSE = 0;
    private const int MOUSEEVENTF_LEFTDOWN = 0x02;
    private const int MOUSEEVENTF_LEFTUP = 0x04;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    public static void MoveCursor(ScreenPoint screenPoint)
    {
        SetCursorPos(screenPoint.PhysicalX, screenPoint.PhysicalY);
    }

    public static void Click()
    {
        MouseLeftDown();
        MouseLeftUp();
    }

    public static void MouseLeftDown()
    {
        var inputs = new INPUT[1];

        inputs[0].type = INPUT_MOUSE;
        inputs[0].mi.dwFlags = MOUSEEVENTF_LEFTDOWN;

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
    }

    public static void MouseLeftUp()
    {
        {
            var inputs = new INPUT[1];

            inputs[0].type = INPUT_MOUSE;
            inputs[0].mi.dwFlags = MOUSEEVENTF_LEFTUP;

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }
    }

    public static ScreenPoint GetCursorPosition()
    {
        GetCursorPos(out var pt);
        return ScreenPoint.FromPhysical(pt.X, pt.Y);
    }

    public static void MoveCursorBy(int dx, int dy)
    {
        GetCursorPos(out var pt);
        SetCursorPos(pt.X + dx, pt.Y + dy);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public int type;
        public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public int mouseData;
        public int dwFlags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }
}