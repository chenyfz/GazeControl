using System.Drawing;
using System.Runtime.InteropServices;
using GazeControl.Screen;

namespace GazeControl.Helpers;

public static class WindowsDrawingHelper
{
    private static ScreenInfo _screenInfo;

    public static void Init(ScreenInfo info)
    {
        _screenInfo = info;
    }

    public static void DrawCircle(int x, int y)
    {
        var screenWidth = _screenInfo.physicalScreenWidth;
        var screenHeight = _screenInfo.physicalScreenHeight;

        var desktopDC = GetDC(IntPtr.Zero);
        var g = Graphics.FromHdc(desktopDC);
        var pen = new Pen(Color.CornflowerBlue, 5);

        g.DrawEllipse(pen, x, y, 20, 20);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
}