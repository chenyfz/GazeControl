using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GazeControl.Screen;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using Size = System.Drawing.Size;

namespace GazeControl.Helpers;

public abstract class WindowsCropZoomHelper
{
    private static Bitmap _currentFrame = null!;

    public static void CaptureFullScreenFrame()
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        _currentFrame = new Bitmap(screenInfo.PhysicalScreenWidth, screenInfo.PhysicalScreenHeight, PixelFormat.Format32bppArgb);

        using var g = Graphics.FromImage(_currentFrame);
        g.CopyFromScreen(0, 0, 0, 0, new Size(screenInfo.PhysicalScreenWidth, screenInfo.PhysicalScreenHeight), CopyPixelOperation.SourceCopy);
    }

    public static BitmapSource CropCurrentFrame(int x, int y, int width, int height)
    {
        var cropped = _currentFrame.Clone(new Rectangle(x, y, width, height), PixelFormat.Format32bppArgb);
        var hBitmap = cropped.GetHbitmap();

        var bs = Imaging.CreateBitmapSourceFromHBitmap(
            hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

        DeleteObject(hBitmap);
        return bs;
    }

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}
