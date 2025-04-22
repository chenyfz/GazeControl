using System.IO;
using System.Runtime.InteropServices;

namespace GazeControl.Helpers;

public static class WindowsCursorHelper
{
    // Win32 API 常量与声明
    private const uint SPI_SETCURSORS = 0x0057;
    private const uint SPIF_UPDATEINIFILE = 0x01;
    private const uint SPIF_SENDCHANGE = 0x02;

    private static readonly uint[] CursorIds =
    {
        32512, // OCR_NORMAL
        32513, // OCR_IBEAM
        32514, // OCR_WAIT
        32642, // OCR_HAND
        32644, // OCR_SIZEALL
        32645 // OCR_NO
    };

    private static readonly Dictionary<uint, IntPtr> BackupCursors = new();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr LoadCursorFromFile(string lpFileName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetSystemCursor(IntPtr hcur, uint id);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

    public static void Backup()
    {
        BackupCursors.Clear();
        foreach (var id in CursorIds)
        {
            var h = LoadCursor(IntPtr.Zero, (int)id);
            if (h != IntPtr.Zero)
                BackupCursors[id] = h;
        }

        Console.WriteLine("Cursor backup complete");
    }

    public static void ReplaceAll(string path)
    {
        if (!File.Exists(path))
        {
            Console.WriteLine($"Cursor file not found: {path}");
            return;
        }

        var hCursor = LoadCursorFromFile(path);
        if (hCursor == IntPtr.Zero)
        {
            Console.WriteLine("Failed to load .cur file");
            return;
        }

        foreach (var id in CursorIds)
            SetSystemCursor(hCursor, id);

        Console.WriteLine("System cursors replaced");
    }

    public static void Restore()
    {
        // 先让系统尝试恢复注册表中默认配置
        var ok = SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        Console.WriteLine(ok ? "Restored system cursor set" : $"Failed to restore, code={Marshal.GetLastWin32Error()}");

        // 双重保险：用备份的句柄还原
        foreach (var (id, hCursor) in BackupCursors)
            SetSystemCursor(hCursor, id);

        Console.WriteLine("Cursors restored from backup");
    }
}