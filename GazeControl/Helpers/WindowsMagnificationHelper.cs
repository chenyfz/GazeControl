using System.Runtime.InteropServices;
using GazeControl.Screen;

namespace GazeControl.Helpers;

public class WindowsMagnificationHelper
{
    private const int MagnifyAnimationDuration = 300;
    private const int RecoverAnimationDuration = 100;
    private const int FrameDelay = 16;
    private static int currentX;
    private static int currentY;
    private static CancellationTokenSource? _cts;

    public static async Task Magnify(float targetZoom, int x, int y,
        Func<float, float>? easingFunction = null)
    {
        if (!MagInitialize()) return;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        currentX = x;
        currentY = y;

        await AnimateZoom(1, targetZoom, MagnifyAnimationDuration, x, y, token, easingFunction)
            .ConfigureAwait(false);
    }

    public static async Task Recover(Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        await AnimateZoom(ZoomManager.ZoomLevel, 1f, RecoverAnimationDuration, currentX, currentY, token,
            easingFunction);
        MagUninitialize();
    }

    private static async Task<float> AnimateZoom(
        float startZoom,
        float targetZoom,
        int duration,
        int x,
        int y,
        CancellationToken token,
        Func<float, float>? easingFunction = null)
    {
        easingFunction ??= EaseOutCubic;
        var steps = Math.Max(1, duration / FrameDelay);
        var zoom = startZoom;
        for (var i = 0; i <= steps; i++)
        {
            if (token.IsCancellationRequested)
                break;

            var t = i / (float)steps;
            var ease = easingFunction(t);
            zoom = startZoom + (targetZoom - startZoom) * ease;

            ZoomManager.ZoomLevel = zoom;
            ZoomManager.ZoomOffsetX = (int)(x * (zoom - 1) / zoom);
            ZoomManager.ZoomOffsetY = (int)(y * (zoom - 1) / zoom);

            MagSetFullscreenTransform(zoom, ZoomManager.ZoomOffsetX, ZoomManager.ZoomOffsetY);

            try
            {
                await Task.Delay(FrameDelay, token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        return zoom;
    }

    private static float EaseOutCubic(float t)
    {
        return 1 - (float)Math.Pow(1 - t, 3);
    }

    private static float Linear(float t)
    {
        return t;
    }

    [DllImport("Magnification.dll", EntryPoint = "MagInitialize")]
    private static extern bool MagInitialize();

    [DllImport("Magnification.dll", EntryPoint = "MagUninitialize")]
    private static extern bool MagUninitialize();

    [DllImport("Magnification.dll", EntryPoint = "MagSetFullscreenTransform")]
    private static extern bool MagSetFullscreenTransform(float magLevel, int xOffset, int yOffset);
}