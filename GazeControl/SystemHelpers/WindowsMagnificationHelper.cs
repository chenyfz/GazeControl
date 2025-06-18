using System.Runtime.InteropServices;
using System.Windows;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.SystemHelpers;

public abstract class WindowsMagnificationHelper
{
    private const int FrameDelay = 8;
    private static CancellationTokenSource? _cts;

    public static void Start()
    {
        if (!MagInitialize())
            Console.WriteLine("[Windows Magnification Helper]: Error: Mag is not initialized correctly.");
    }

    public static void Stop()
    {
        if (!MagUninitialize())
            Console.WriteLine("[Windows Magnification Helper]: Error: Mag is not uninitialized correctly.");
    }

    public static async Task Magnify(float startZoom, float targetZoom,
        ScreenPoint startOffset, ScreenPoint targetFixation,
        Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var duration = (int)(Math.Max(1, targetZoom - ZoomState.CurrentZoomLevel) * 150);

        await AnimateZoom(startZoom, targetZoom, duration, startOffset, targetFixation,
            token, easingFunction).ConfigureAwait(false);
    }

    public static async Task Recover(Func<float, float>? easingFunction = null)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var startZoom = ZoomState.CurrentZoomLevel;

        var duration = (int)(Math.Max(1, App.AppSettings.ZoomPursuitParameters.InitialZoomFactor) * 50);
        await AnimateZoom(startZoom, 1f, duration, ZoomState.ZoomOffset,
            ZoomState.ZoomFixationPoint, token, easingFunction).ConfigureAwait(false);
    }

    private static async Task<bool> AnimateZoom(
        float startZoom,
        float targetZoom,
        int duration,
        ScreenPoint startOffset,
        ScreenPoint targetFixation,
        CancellationToken token,
        Func<float, float>? easingFunction = null)
    {
        if (Math.Abs(targetZoom - startZoom) < 0.001f) return true;

        ZoomState.ZoomFixationPoint = targetFixation;

        easingFunction ??= AnimationUtils.Linear;
        var steps = Math.Max(1, duration / FrameDelay);

        ZoomState.ZoomLevelBeforeMagnifying = startZoom;

        var delta = targetFixation - startOffset;

        for (var i = 0; i <= steps; i++)
        {
            if (token.IsCancellationRequested)
                return false;

            var t = i / (float)steps;
            var ease = easingFunction(t);
            var zoom = startZoom + (targetZoom - startZoom) * ease;
            ZoomState.CurrentZoomLevel = zoom;

            var newZoomOffset = delta - delta / (zoom / startZoom);

            ZoomState.ZoomOffset = startOffset + newZoomOffset;

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                MagSetFullscreenTransform(zoom, ZoomState.ZoomOffset.PhysicalX, ZoomState.ZoomOffset.PhysicalY);
            });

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