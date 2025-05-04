using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PixelFormat = System.Drawing.Imaging.PixelFormat;

namespace GazeControl.Helpers;

public abstract class WindowsCropZoomHelper
{
    public static BitmapSource CaptureScreenArea(int x, int y, int width, int height)
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(width, height), CopyPixelOperation.SourceCopy);
        }

        var hBitmap = bitmap.GetHbitmap();
        var bs = Imaging.CreateBitmapSourceFromHBitmap(
            hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        DeleteObject(hBitmap);
        return bs;
    }

    public static BitmapSource Test()
    {
        const int width = 100;
        const int height = 100;
        const int stride = width * 4;
        var pixels = new byte[height * stride];
        
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var index = y * stride + x * 4;
                pixels[index] = 0;
                pixels[index + 1] = 0;
                pixels[index + 2] = 255;
                pixels[index + 3] = 255; 
            }
        }
        
        return BitmapSource.Create(
            width, height, 96, 96, 
            PixelFormats.Bgra32, null, 
            pixels, stride);
    }

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}