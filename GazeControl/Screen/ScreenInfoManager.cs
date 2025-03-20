using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace GazeControl.Screen;

public class ScreenInfoManager
{
    private static ScreenInfoManager? _instance;

    public event Action<ScreenInfo>? OnScreenInfoChanged;

    private ScreenInfoManager()
    {
        CurrentScreenInfo = GetScreenInfo();
    }

    public static ScreenInfoManager Instance
    {
        get
        {
            _instance ??= new ScreenInfoManager();
            return _instance;
        }
    }

    public ScreenInfo CurrentScreenInfo { get; private set; }

    public void UpdateScreenInfo()
    {
        var newScreenInfo = GetScreenInfo();
        if (newScreenInfo.Equals(CurrentScreenInfo)) return;
        CurrentScreenInfo = newScreenInfo;
        OnScreenInfoChanged?.Invoke(CurrentScreenInfo);
    }

    private static ScreenInfo GetScreenInfo()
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