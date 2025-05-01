using System.Runtime.InteropServices;
using GazeControl.Config;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.Utils;

namespace GazeControl.Helpers;

public abstract class WindowsMagnificationHelper
{
    private const int FrameDelay = 8;
    private static CancellationTokenSource? _cts;
    private static bool _isInit;

    public static async Task Magnify(float startZoom, float targetZoom, int startXFixate, int startYFixate,
        int targetXFixate, int targetYFixate,
        Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var duration = (int)(Math.Max(1, targetZoom - ZoomState.ZoomLevel) * 300);

        await AnimateZoom(startZoom, targetZoom, duration, startXFixate, startYFixate, targetXFixate, targetYFixate,
            token, easingFunction).ConfigureAwait(false);
    }

    public static async Task Recover(Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var startZoom = ZoomState.ZoomLevel;
        var startXFixate = ZoomState.ZoomFixationPoint.PhysicalX;
        var startYFixate = ZoomState.ZoomFixationPoint.PhysicalY;

        var targetXFixate = ZoomState.ZoomFixationPoint.PhysicalX;
        var targetYFixate = ZoomState.ZoomFixationPoint.PhysicalY;

        var duration = (int)(Math.Max(1, GlobalConfig.InitialZoomFactor) * 150);
        var completed = await AnimateZoom(startZoom, 1f, duration, startXFixate, startYFixate, targetXFixate,
            targetYFixate, token, easingFunction).ConfigureAwait(false);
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
        int startXOffset,
        int startYOffset,
        int targetXFixate,
        int targetYFixate,
        CancellationToken token,
        Func<float, float>? easingFunction = null)
    {
        if (Math.Abs(targetZoom - startZoom) < 0.001f) return true;

        if (!_isInit)
        {
            MagInitialize();
            _isInit = true;
        }

        ZoomState.ZoomFixationPoint = ScreenPoint.FromPhysical(targetXFixate, targetYFixate);

        easingFunction ??= AnimationUtils.Linear;
        var steps = Math.Max(1, duration / FrameDelay);

        ZoomState.ZoomLevelBeforeMagnification = startZoom;

        var x = targetXFixate - startXOffset;
        var y = targetYFixate - startYOffset;

        for (var i = 0; i <= steps; i++)
        {
            if (token.IsCancellationRequested)
                return false;

            var t = i / (float)steps;
            var ease = easingFunction(t);
            var zoom = startZoom + (targetZoom - startZoom) * ease;
            ZoomState.ZoomLevel = zoom;

            var newZoomOffsetX = x - x / (zoom / startZoom);
            var newZoomOffsetY = y - y / (zoom / startZoom);

            ZoomState.ZoomOffset = ScreenPoint.FromPhysical((int)(startXOffset + newZoomOffsetX),
                (int)(startYOffset + newZoomOffsetY));

            MagSetFullscreenTransform(zoom, ZoomState.ZoomOffset.PhysicalX, ZoomState.ZoomOffset.PhysicalY);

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