using System.Diagnostics;
using System.Runtime.InteropServices;
using GazeControl.Utils;

namespace GazeControl.Helpers;

public static class WindowsKeyboardHelper
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;
    private const int WM_XBUTTONDOWN = 0x020B;
    private static IntPtr _hookId = IntPtr.Zero;
    private static readonly LowLevelKeyboardProc Proc = HookCallback;

    private static readonly HashSet<int> PressedKeys = [];

    public static event Action<int>? KeyDown;
    public static event Action<int>? KeyUp;

    public static void Start()
    {
        _hookId = SetHook(Proc);
    }

    public static void Stop()
    {
        UnhookWindowsHookEx(_hookId);
    }

    private static IntPtr SetHook(LowLevelKeyboardProc proc)
    {
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;

        if (curModule?.ModuleName != null)
            return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
        throw new Exception("curModule.ModuleName is null");
    }

    private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return CallNextHookEx(_hookId, nCode, wParam, lParam);

        var vkCode = Marshal.ReadInt32(lParam);

        switch (wParam)
        {
            case WM_KEYDOWN or WM_SYSKEYDOWN:
            {
                if (PressedKeys.Contains(vkCode)) break;
                
                KeyDown?.Invoke(vkCode);
                PressedKeys.Add(vkCode);
                
                // Prevent system response to RControl and RAlt, use them as custom keys
                if (vkCode is Keys.RControl or Keys.RAlt)
                {
                    return 1;
                }
                break;
            }
            case WM_KEYUP or WM_SYSKEYUP:
            {
                if (!PressedKeys.Contains(vkCode)) break;

                PressedKeys.Remove(vkCode);
                KeyUp?.Invoke(vkCode);
                
                break;
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
}