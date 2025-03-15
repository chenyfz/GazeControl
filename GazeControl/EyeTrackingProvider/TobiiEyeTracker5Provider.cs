using GazeControl.Screen;
using GazeControl.Utils;
using Tobii.GameIntegration.Net;

namespace GazeControl.EyeTrackingProvider;

// https://developer.tobii.com/pc-gaming/develop/tobii-game-integration/
public class TobiiEyeTracker5Provider : IEyeTrackingProvider
{
    private CancellationTokenSource? _cts;

    private EyeTrackingData _lastSentData;

    private ScreenInfo _screenInfo;

    private const int PollingInterval = 1000 / 240;

    public TobiiEyeTracker5Provider(ScreenInfo screenInfo)
    {
        UpdateScreenInfo(screenInfo);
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

                if (FloatUtils.FloatEquals(latestGazePoint.X, _lastSentData.PercentageX) &&
                    FloatUtils.FloatEquals(latestGazePoint.Y, _lastSentData.PercentageY))
                    continue;

                _lastSentData = new EyeTrackingData
                {
                    PercentageX = latestGazePoint.X,
                    PercentageY = latestGazePoint.Y,
                    // (-1, 1) -> (0, width or height)
                    LogicalX = (int)Math.Round(_screenInfo.logicalScreenWidth * (latestGazePoint.X + 1) / 2),
                    LogicalY = (int)Math.Round(_screenInfo.logicalScreenHeight * (-latestGazePoint.Y + 1) / 2),
                    PhysicalX = (int)Math.Round(_screenInfo.physicalScreenWidth * (latestGazePoint.X + 1) / 2),
                    PhysicalY = (int)Math.Round(_screenInfo.physicalScreenHeight * (-latestGazePoint.Y + 1) / 2)
                };

                EyeTrackingUpdate?.Invoke(_lastSentData);
            }
        }, token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    public EyeTrackingData GetEyeTrackingData()
    {
        return _lastSentData;
    }

    public void UpdateScreenInfo(ScreenInfo screenInfo)
    {
        _screenInfo = screenInfo;
        InitTobiiGameIntegrationApi();
    }

    private void InitTobiiGameIntegrationApi()
    {
        TobiiGameIntegrationApi.TrackRectangle(new TobiiRectangle
        {
            Left = 0,
            Top = 0,
            Right = _screenInfo.logicalScreenWidth,
            Bottom = _screenInfo.logicalScreenHeight
        });
    }
}