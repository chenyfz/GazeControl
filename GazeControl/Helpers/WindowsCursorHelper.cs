using System.IO;
using System.Runtime.InteropServices;

namespace GazeControl.Helpers;

public static class WindowsCursorHelper
{
    private const uint SPI_SETCURSORS = 0x0057;
    private const uint SPIF_UPDATEINIFILE = 0x01;
    private const uint SPIF_SENDCHANGE = 0x02;

    private const string DotCursorResourcePath = "Resources/cursor.cur";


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
    }

    public static void ReplaceWithDot()
    {
        ReplaceAll(DotCursorResourcePath);
    }

    public static void ReplaceAll(string path)
    {
        if (!File.Exists(path))
        {
            Console.WriteLine($"[Windows Cursor Helper]: Cursor file not found: {path}");
            return;
        }

        var hCursor = LoadCursorFromFile(path);
        if (hCursor == IntPtr.Zero)
        {
            Console.WriteLine("[Windows Cursor Helper]: Failed to load .cur file");
            return;
        }

        foreach (var id in CursorIds)
            SetSystemCursor(hCursor, id);
    }

    public static void Restore()
    {
        var ok = SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        var code = Marshal.GetLastWin32Error();
        Console.WriteLine(
            $"[Windows Cursor Helper]: {(ok && code is not 0 ? "Restored system cursor set" : $"Failed to restore, code={code}")}");

        foreach (var (id, hCursor) in BackupCursors)
            SetSystemCursor(hCursor, id);
    }
}