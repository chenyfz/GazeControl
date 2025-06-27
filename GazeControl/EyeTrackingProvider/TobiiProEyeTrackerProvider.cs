using System;
using System.Linq;
using System.Threading;
using GazeControl.Screen;
using Tobii.Research;

namespace GazeControl.EyeTrackingProvider;

public sealed class TobiiProEyeTrackerProvider : IEyeTrackingProvider, IDisposable
{
    private readonly SynchronizationContext? _synchronizationContext = SynchronizationContext.Current;
    private IEyeTracker? _eyeTracker;
    private bool _isStarted;

    public event Action<ScreenPoint>? EyeTrackingUpdate;

    public void Start()
    {
        if (_isStarted) return;

        _eyeTracker = EyeTrackingOperations.FindAllEyeTrackers()
            .FirstOrDefault();

        if (_eyeTracker == null)
        {
            Console.WriteLine("TobiiProEyeTrackerProvider: No eye tracker found.");
            return;
        }

        Console.WriteLine(
            $"TobiiProEyeTrackerProvider: Connected to eye tracker {_eyeTracker.SerialNumber} - {_eyeTracker.Model}.");

        _eyeTracker.GazeDataReceived += OnGazeDataReceived;
        _isStarted = true;
    }

    public void Stop()
    {
        if (!_isStarted) return;
        if (_eyeTracker != null) _eyeTracker.GazeDataReceived -= OnGazeDataReceived;
        _isStarted = false;
    }

    public void Dispose()
    {
        Stop();
    }

    private void OnGazeDataReceived(object? sender, GazeDataEventArgs e)
    {
        double x = e.LeftEye.GazePoint.PositionOnDisplayArea.X + e.RightEye.GazePoint.PositionOnDisplayArea.X;
        double y = e.LeftEye.GazePoint.PositionOnDisplayArea.Y + e.RightEye.GazePoint.PositionOnDisplayArea.Y;

        var gazePoint = ScreenPoint.FromPercentage((float)(x / 2), (float)(y / 2));

        if (_synchronizationContext != null)
            _synchronizationContext.Post(d => EyeTrackingUpdate?.Invoke((ScreenPoint)d!), gazePoint);
        else
            EyeTrackingUpdate?.Invoke(gazePoint);
    }
}