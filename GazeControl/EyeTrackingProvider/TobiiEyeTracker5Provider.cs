using GazeControl.Screen;
using Tobii.GameIntegration.Net;

namespace GazeControl.EyeTrackingProvider;

// API from: https://developer.tobii.com/pc-gaming/develop/tobii-game-integration/
public sealed class TobiiEyeTracker5Provider : IEyeTrackingProvider, IDisposable
{
    private const int PollingInterval = 1000 / 240;
    private readonly SynchronizationContext? _synchronizationContext;
    private CancellationTokenSource? _cts;
    private ScreenInfo _screenInfo;

    public TobiiEyeTracker5Provider()
    {
        _synchronizationContext = SynchronizationContext.Current;
        InitTobiiGameIntegrationApi(ScreenInfoManager.Instance.CurrentScreenInfo);
    }

    public event Action<ScreenPoint>? EyeTrackingUpdate;

    public void Start()
    {
        if (_cts != null) return;

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(PollingInterval, token);
                    TobiiGameIntegrationApi.Update();
                    if (!TobiiGameIntegrationApi.TryGetLatestGazePoint(out var latestGazePoint)) continue;
                    var data = ScreenPoint.FromPercentage((latestGazePoint.X + 1) / 2, (-latestGazePoint.Y + 1) / 2);
                    _synchronizationContext?.Post(d => EyeTrackingUpdate?.Invoke((ScreenPoint)d!), data);
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("TobiiEyeTracker5Provider: Background task was canceled.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"!!!!!!!!!! TobiiEyeTracker5Provider: Exception in background task: {ex.Message} !!!!!!!!!!");
                Console.WriteLine(ex.StackTrace);
            }
        }, token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    public void Dispose()
    {
        Stop();
    }

    private void InitTobiiGameIntegrationApi(ScreenInfo screenInfo)
    {
        _screenInfo = screenInfo;
        Console.WriteLine(
            $"TobiiEyeTracker5Provider: Initializing Tobii Game Integration API for screen: W={screenInfo.LogicalScreenWidth}, H={screenInfo.LogicalScreenHeight}");
        TobiiGameIntegrationApi.TrackRectangle(new TobiiRectangle
        {
            Left = 0,
            Top = 0,
            Right = _screenInfo.LogicalScreenWidth,
            Bottom = _screenInfo.LogicalScreenHeight
        });
    }
}