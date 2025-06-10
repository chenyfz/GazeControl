using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider;

public class ArtificiallyDriftedProvider : IEyeTrackingProvider
{
    private readonly double _distortionFactor; // k1 in barrel/pincushion distortion

    private readonly float _offsetXPercentage;
    private readonly float _offsetYPercentage;
    private readonly IEyeTrackingProvider _sourceProvider;


    public ArtificiallyDriftedProvider(IEyeTrackingProvider sourceProvider, double offsetXDegrees,
        double offsetYDegrees, double distortionFactor)
    {
        _sourceProvider = sourceProvider;
        _distortionFactor = distortionFactor;

        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        if (screenInfo.LogicalScreenWidth > 0 && screenInfo.LogicalScreenHeight > 0)
        {
            _offsetXPercentage =
                (float)(offsetXDegrees * screenInfo.LogicalPxPerDegree / screenInfo.LogicalScreenWidth);
            _offsetYPercentage =
                (float)(offsetYDegrees * screenInfo.LogicalPxPerDegree / screenInfo.LogicalScreenHeight);
        }

        _sourceProvider.EyeTrackingUpdate += OnSourceEyeTrackingUpdate;
    }

    public void Dispose()
    {
        _sourceProvider.EyeTrackingUpdate -= OnSourceEyeTrackingUpdate;
        _sourceProvider.Dispose();
    }

    public event Action<ScreenPoint>? EyeTrackingUpdate;

    public void Start()
    {
        _sourceProvider.Start();
    }

    public void Stop()
    {
        _sourceProvider.Stop();
    }

    private void OnSourceEyeTrackingUpdate(ScreenPoint originalPoint)
    {
        var driftedPoint = ApplyDistortion(originalPoint);
        EyeTrackingUpdate?.Invoke(driftedPoint);
    }

    public ScreenPoint ApplyDistortion(ScreenPoint originalPoint)
    {
        // 1. Calculate lens distortion based on the original point's position
        var nX = originalPoint.PercentageX * 2.0 - 1.0;
        var nY = originalPoint.PercentageY * 2.0 - 1.0;

        var rSq = nX * nX + nY * nY;
        var distortion = 1 + _distortionFactor * rSq;

        var distortedNx = nX * distortion;
        var distortedNy = nY * distortion;

        // Convert back to [0,1] percentage space
        var distortedPercentageX = (float)((distortedNx + 1.0) / 2.0);
        var distortedPercentageY = (float)((distortedNy + 1.0) / 2.0);

        // 2. Apply the linear offset *after* the distortion is calculated
        var finalPercentageX = distortedPercentageX + _offsetXPercentage;
        var finalPercentageY = distortedPercentageY + _offsetYPercentage;

        return ScreenPoint.FromPercentage(finalPercentageX, finalPercentageY);
    }
}