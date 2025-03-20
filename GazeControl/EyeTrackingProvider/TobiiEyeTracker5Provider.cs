using GazeControl.Screen;
using Tobii.GameIntegration.Net;

namespace GazeControl.EyeTrackingProvider;

// API from: https://developer.tobii.com/pc-gaming/develop/tobii-game-integration/
public class TobiiEyeTracker5Provider : IEyeTrackingProvider
{
    private const int PollingInterval = 1000 / 240;
    private CancellationTokenSource? _cts;
    private ScreenInfo _screenInfo;

    public TobiiEyeTracker5Provider()
    {
        InitTobiiGameIntegrationApi(ScreenInfoManager.Instance.CurrentScreenInfo);
        ScreenInfoManager.Instance.OnScreenInfoChanged += InitTobiiGameIntegrationApi;
    }

    public event Action<EyeTrackingData>? EyeTrackingUpdate;

    public void Start()
    {
        if (_cts != null) return;

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(PollingInterval, token);
                TobiiGameIntegrationApi.Update();

                if (!TobiiGameIntegrationApi.TryGetLatestGazePoint(out var latestGazePoint)) continue;

                var data = new EyeTrackingData
                {
                    Timestamp = DateTime.Now,
                    // (-1, 1) -> (0, 1), related to left top corner
                    PercentageX = (latestGazePoint.X + 1) / 2,
                    PercentageY = (-latestGazePoint.Y + 1) / 2,
                    // (-1, 1) -> (0, width or height)
                    LogicalX = (int)Math.Round(_screenInfo.logicalScreenWidth * (latestGazePoint.X + 1) / 2),
                    LogicalY = (int)Math.Round(_screenInfo.logicalScreenHeight * (-latestGazePoint.Y + 1) / 2),
                    PhysicalX = (int)Math.Round(_screenInfo.physicalScreenWidth * (latestGazePoint.X + 1) / 2),
                    PhysicalY = (int)Math.Round(_screenInfo.physicalScreenHeight * (-latestGazePoint.Y + 1) / 2)
                };

                EyeTrackingUpdate?.Invoke(data);
            }
        }, token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private void InitTobiiGameIntegrationApi(ScreenInfo screenInfo)
    {
        _screenInfo = screenInfo;

        TobiiGameIntegrationApi.TrackRectangle(new TobiiRectangle
        {
            Left = 0,
            Top = 0,
            Right = _screenInfo.logicalScreenWidth,
            Bottom = _screenInfo.logicalScreenHeight
        });
    }
}