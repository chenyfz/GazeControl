using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using GazeControl.Screen;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using Size = System.Drawing.Size;

namespace GazeControl.SystemHelpers;

public abstract class WindowsCropZoomHelper
{
    private static Bitmap _currentFrame = null!;

    public static void CaptureFullScreenFrame()
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        _currentFrame = new Bitmap(screenInfo.PhysicalScreenWidth, screenInfo.PhysicalScreenHeight,
            PixelFormat.Format32bppArgb);

        using var g = Graphics.FromImage(_currentFrame);
        g.CopyFromScreen(0, 0, 0, 0, new Size(screenInfo.PhysicalScreenWidth, screenInfo.PhysicalScreenHeight),
            CopyPixelOperation.SourceCopy);
    }

    public static BitmapSource CropCurrentFrame(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            width = 1;
            height = 1;
        }

        using var resultBmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(resultBmp))
        {
            g.Clear(Color.Black);

            var screenW = _currentFrame.Width;
            var screenH = _currentFrame.Height;

            var sourceX = Math.Max(0, x);
            var sourceY = Math.Max(0, y);

            var destX = Math.Max(0, -x);
            var destY = Math.Max(0, -y);

            var sourceWidth = Math.Min(x + width, screenW) - sourceX;
            var sourceHeight = Math.Min(y + height, screenH) - sourceY;

            if (sourceWidth > 0 && sourceHeight > 0)
            {
                var srcRect = new Rectangle(sourceX, sourceY, sourceWidth, sourceHeight);
                var destRect = new Rectangle(destX, destY, sourceWidth, sourceHeight);
                g.DrawImage(_currentFrame, destRect, srcRect, GraphicsUnit.Pixel);
            }
        }

        var hBitmap = resultBmp.GetHbitmap();
        try
        {
            var bs = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bs.Freeze();
            return bs;
        }
        finally
        {
            DeleteObject(hBitmap);
        }
    }

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}