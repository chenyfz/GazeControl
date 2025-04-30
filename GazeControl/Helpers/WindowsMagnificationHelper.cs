using System.Runtime.InteropServices;
using GazeControl.Config;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Helpers;

public abstract class WindowsMagnificationHelper
{
    private const int FrameDelay = 8;
    private static CancellationTokenSource? _cts;
    private static bool _isInit;
    
    public static async Task Magnify(float startZoom, float targetZoom, int startXFixate, int startYFixate, int targetXFixate, int targetYFixate,
        Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var duration = (int) (Math.Max(1, targetZoom - ZoomManager.ZoomLevel) * 300);
        
        await AnimateZoom(startZoom, targetZoom, duration, startXFixate, startYFixate, targetXFixate, targetYFixate, token, easingFunction).ConfigureAwait(false);
    }

    public static async Task Recover(Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var startZoom = ZoomManager.ZoomLevel;
        var startXFixate = ZoomManager.ZoomFixatePhysicalX;
        var startYFixate = ZoomManager.ZoomFixatePhysicalY;

        var targetXFixate = ZoomManager.ZoomFixatePhysicalX;
        var targetYFixate = ZoomManager.ZoomFixatePhysicalY;

        var duration = (int) (Math.Max(1, GlobalConfig.InitialZoomFactor) * 150);
        var completed = await AnimateZoom(startZoom, 1f, duration, startXFixate, startYFixate, targetXFixate, targetYFixate, token, easingFunction).ConfigureAwait(false);
        if (completed || token.IsCancellationRequested)
        {
            MagUninitialize();
            _isInit = false;
        }
    }

    private static async Task<bool> AnimateZoom(
        float startZoom,
        float targetZoom,
        int duration,
        int startXFixate,
        int startYFixate,
        int targetXFixate,
        int targetYFixate,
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

        ZoomManager.ZoomFixatePhysicalX = targetXFixate;
        ZoomManager.ZoomFixatePhysicalY = targetYFixate;

        easingFunction ??= AnimationUtils.Linear;
        var steps = Math.Max(1, duration / FrameDelay);

        ZoomManager.ZoomLevelBeforeMagnification = startZoom;
        for (var i = 0; i <= steps; i++)
        {
            if (token.IsCancellationRequested)
                return false;

            var t = i / (float)steps;
            var ease = easingFunction(t);
            var zoom = startZoom + (targetZoom - startZoom) * ease;
            ZoomManager.ZoomLevel = zoom;

            var startZoomOffsetX = startXFixate - startXFixate / startZoom;
            var startZoomOffsetY = startYFixate - startYFixate / startZoom;

            var x = targetXFixate - startZoomOffsetX;
            var y = targetYFixate - startZoomOffsetY;

            var newZoomOffsetX = x - x / (zoom / startZoom);
            var newZoomOffsetY = y - y / (zoom / startZoom);

            ZoomManager.ZoomOffsetX = (int)(startZoomOffsetX + newZoomOffsetX);
            ZoomManager.ZoomOffsetY = (int)(startZoomOffsetY + newZoomOffsetY);
            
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

    [DllImport("Magnification.dll", EntryPoint = "MagInitialize")]
    private static extern bool MagInitialize();

    [DllImport("Magnification.dll", EntryPoint = "MagUninitialize")]
    private static extern bool MagUninitialize();

    [DllImport("Magnification.dll", EntryPoint = "MagSetFullscreenTransform")]
    private static extern bool MagSetFullscreenTransform(float magLevel, int xOffset, int yOffset);
}