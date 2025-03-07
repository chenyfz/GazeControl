using System.Runtime.InteropServices;

namespace GazeControl.Helpers;

public class WindowsMagnificationHelper
{
    private const int MagnifyAnimationDuration = 150;
    private const int MagnifyRecoverAnimationDuration = 100;
    private const int FrameDelay = 8;
    private static int currentX;
    private static int currentY;
    private static float currentZoom;
    public static async Task Magnify(float targetZoom, int x, int y, float startZoom = 1)
    {
        if (!MagInitialize()) return;
        currentX = x;
        currentY = y;
        currentZoom = targetZoom;
        
        const int steps = MagnifyAnimationDuration / FrameDelay;

        for (var i = 0; i <= steps; i++)
        {
            var t = i / (float)steps;
            var ease = 1 - (float)Math.Pow(1 - t, 3);
            var currentZoom = 1 + (targetZoom - 1) * ease;
            var offsetX = (int)((x * currentZoom - x) / currentZoom);
            var offsetY = (int)((y * currentZoom - y) / currentZoom);

            MagSetFullscreenTransform(currentZoom, offsetX, offsetY);

            await Task.Delay(FrameDelay);
        }
    }

    public static Task Recover()
    {
        MagUninitialize();
        return Task.CompletedTask;
    }
    
    [DllImport("Magnification.dll", EntryPoint = "MagInitialize")]
    private static extern bool MagInitialize();

    [DllImport("Magnification.dll", EntryPoint = "MagUninitialize")]
    private static extern bool MagUninitialize();

    [DllImport("Magnification.dll", EntryPoint = "MagSetFullscreenTransform")]
    private static extern bool MagSetFullscreenTransform(float magLevel, int xOffset, int yOffset);
}