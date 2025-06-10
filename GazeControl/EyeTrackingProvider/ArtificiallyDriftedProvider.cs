using System;
using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider;

public class ArtificiallyDriftedProvider : IEyeTrackingProvider
{
    private readonly IEyeTrackingProvider _sourceProvider;
    private readonly double _distortionFactor; // k1 in barrel/pincushion distortion

    private readonly float _offsetXPercentage;
    private readonly float _offsetYPercentage;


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
        // Apply offset in percentage space
        var offsetX = originalPoint.PercentageX + _offsetXPercentage;
        var offsetY = originalPoint.PercentageY + _offsetYPercentage;

        // Apply lens distortion, calculations are done in a [-1, 1] normalized space for simplicity
        // where the center of the screen is (0,0)
        var nX = offsetX * 2.0 - 1.0; // from [0,1] to [-1,1]
        var nY = offsetY * 2.0 - 1.0; // from [0,1] to [-1,1]

        var rSq = nX * nX + nY * nY;
        var distortion = 1 + _distortionFactor * rSq;

        var distortedNx = nX * distortion;
        var distortedNy = nY * distortion;

        // Convert back to [0,1] percentage space
        var finalPercentageX = (float)((distortedNx + 1.0) / 2.0);
        var finalPercentageY = (float)((distortedNy + 1.0) / 2.0);

        return ScreenPoint.FromPercentage(finalPercentageX, finalPercentageY);
    }
}