using GazeControl.Screen;
using GazeControl.Utils;
using Tobii.GameIntegration.Net;

namespace GazeControl.EyeTrackingProvider;

public class TobiiEyeTracker5Provider : IEyeTrackingProvider
{
    public event Action<EyeTrackingData>? EyeTrackingUpdate;

    private ScreenInfo _screenInfo;

    private EyeTrackingData _lastSentData;
    private CancellationTokenSource? _cts;

    public TobiiEyeTracker5Provider(ScreenInfo screenInfo)
    {
        UpdateScreenInfo(screenInfo);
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
    
    public void Start()
    {
        if (_cts != null) return;
        
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                TobiiGameIntegrationApi.Update();
                if (!TobiiGameIntegrationApi.TryGetLatestGazePoint(out var latestGazePoint)
                    || FloatUtils.FloatEquals(latestGazePoint.X, _lastSentData.PercentageX)
                    && FloatUtils.FloatEquals(latestGazePoint.Y, _lastSentData.PercentageY))
                {
                    await Task.Delay(6, token);
                    continue;
                }
                
                if (FloatUtils.FloatEquals(latestGazePoint.X, 0))
                {
                    Console.WriteLine("error");
                }

                var data = new EyeTrackingData
                {
                    PercentageX = latestGazePoint.X,
                    PercentageY = latestGazePoint.Y,
                    LogicalX = (int)(_screenInfo.logicalScreenWidth * (latestGazePoint.X + 1) / 2),
                    LogicalY = (int)(_screenInfo.logicalScreenHeight * (-latestGazePoint.Y + 1) / 2),
                    PhysicalX = (int)(_screenInfo.physicalScreenWidth * (latestGazePoint.X + 1) / 2),
                    PhysicalY = (int)(_screenInfo.physicalScreenHeight * (-latestGazePoint.Y + 1) / 2)
                };
                _lastSentData = data;
                EyeTrackingUpdate?.Invoke(data);
                await Task.Delay(6, token);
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
}