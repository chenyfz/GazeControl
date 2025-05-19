using System.Diagnostics;
using GazeControl.Screen;
using Tobii.GameIntegration.Net;

namespace GazeControl.EyeTrackingProvider;

// API from: https://developer.tobii.com/pc-gaming/develop/tobii-game-integration/
public class TobiiEyeTracker5Provider : IEyeTrackingProvider, IDisposable
{
    private const int PollingInterval = 1000 / 240;
    private CancellationTokenSource? _cts;
    private bool _disposed;
    private ScreenInfo _screenInfo;

    public TobiiEyeTracker5Provider()
    {
        InitTobiiGameIntegrationApi(ScreenInfoManager.Instance.CurrentScreenInfo);
    }

    public event Action<ScreenPoint>? EyeTrackingUpdate;

    public void Start()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(TobiiEyeTracker5Provider));
        if (_cts != null) return;

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        Task.Run(async () =>
        {
            try
            {
                Debug.WriteLine("TobiiEyeTracker5Provider: Task started.");
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(PollingInterval, token);
                    TobiiGameIntegrationApi.Update();
                    if (!TobiiGameIntegrationApi.TryGetLatestGazePoint(out var latestGazePoint)) continue;
                    var data = ScreenPoint.FromPercentage((latestGazePoint.X + 1) / 2, (-latestGazePoint.Y + 1) / 2);
                    EyeTrackingUpdate?.Invoke(data);
                }

                Debug.WriteLine("TobiiEyeTracker5Provider: Task gracefully stopping due to cancellation.");
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("TobiiEyeTracker5Provider: Task canceled as expected.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"!!!!!!!!!! TobiiEyeTracker5Provider: Exception in background task: {ex.Message} !!!!!!!!!!");
                Debug.WriteLine(ex.StackTrace);
            }
            finally
            {
                Debug.WriteLine("TobiiEyeTracker5Provider: Task finished.");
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
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void InitTobiiGameIntegrationApi(ScreenInfo screenInfo)
    {
        _screenInfo = screenInfo;
        Debug.WriteLine(
            $"TobiiEyeTracker5Provider: Initializing Tobii Game Integration API for screen: W={screenInfo.LogicalScreenWidth}, H={screenInfo.LogicalScreenHeight}");
        TobiiGameIntegrationApi.TrackRectangle(new TobiiRectangle
        {
            Left = 0,
            Top = 0,
            Right = _screenInfo.LogicalScreenWidth,
            Bottom = _screenInfo.LogicalScreenHeight
        });
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            Debug.WriteLine("TobiiEyeTracker5Provider: Disposing.");
            Stop();
            ScreenInfoManager.Instance.OnScreenInfoChanged -= InitTobiiGameIntegrationApi;
        }

        _disposed = true;
    }
}