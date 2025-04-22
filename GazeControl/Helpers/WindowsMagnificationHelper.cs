using System.Runtime.InteropServices;
using GazeControl.Config;
using GazeControl.Screen;

namespace GazeControl.Helpers;

public abstract class WindowsMagnificationHelper
{
    private const int FrameDelay = 8;
    private static CancellationTokenSource? _cts;
    private static bool _isInit;

    public static async Task Magnify(float targetZoom, int x, int y,
        Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var duration = Math.Max(1, GlobalConfig.ZoomFactor * 120);
        await AnimateZoom(1f, targetZoom, duration, x, y, token, easingFunction).ConfigureAwait(false);
    }

    public static async Task Recover(Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var startZoom = ZoomManager.ZoomLevel;
        var x = ZoomManager.ZoomCenterPhysicalX;
        var y = ZoomManager.ZoomCenterPhysicalY;

        var duration = Math.Max(1, GlobalConfig.ZoomFactor * 120);
        var completed = await AnimateZoom(startZoom, 1f, duration, x, y, token, easingFunction).ConfigureAwait(false);
        if (completed)
        {
            MagUninitialize();
            _isInit = false;
        }
    }

    private static async Task<bool> AnimateZoom(
        float startZoom,
        float targetZoom,
        int duration,
        int x,
        int y,
        CancellationToken token,
        Func<float, float>? easingFunction = null)
    {
        if (Math.Abs(targetZoom - startZoom) < 0.001f)
            return true;

        if (!_isInit)
        {
            MagInitialize();
            _isInit = true;
        }

        easingFunction ??= EaseOutCubic;
        var steps = Math.Max(1, duration / FrameDelay);
        for (var i = 0; i <= steps; i++)
        {
            if (token.IsCancellationRequested)
                return false;

            var t = i / (float)steps;
            var ease = easingFunction(t);
            var zoom = startZoom + (targetZoom - startZoom) * ease;

            ZoomManager.ZoomLevel = zoom;
            ZoomManager.ZoomOffsetX = (int)(x * (zoom - 1) / zoom);
            ZoomManager.ZoomOffsetY = (int)(y * (zoom - 1) / zoom);

            MagSetFullscreenTransform(zoom, ZoomManager.ZoomOffsetX, ZoomManager.ZoomOffsetY);

            try
            {
                await Task.Delay(FrameDelay, token).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                return false;
            }
        }

        return true;
    }

    private static float EaseOutCubic(float t)
    {
        return 1f - (float)Math.Pow(1 - t, 3);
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