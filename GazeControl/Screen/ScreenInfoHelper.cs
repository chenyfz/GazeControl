using System.Runtime.InteropServices;
using System.Windows;

namespace GazeControl.Screen;

public static class ScreenInfoHelper
{
    public static ScreenInfo GetScreenInfo()
    {
        return new ScreenInfo(
            (int)SystemParameters.PrimaryScreenWidth,
            (int)SystemParameters.PrimaryScreenHeight,
            GetSystemMetrics(0),
            GetSystemMetrics(1)
        );
    }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);
}