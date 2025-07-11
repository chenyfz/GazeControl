using GazeControl.Screen;
using Tobii.Research;

namespace GazeControl.EyeTrackingProvider;

public sealed class TobiiProEyeTrackerProvider : IEyeTrackingProvider, IDisposable
{
    private readonly SynchronizationContext? _synchronizationContext = SynchronizationContext.Current;
    private IEyeTracker? _eyeTracker;
    private bool _isStarted;
    private ScreenPoint? _lastGazePoint;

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
        var leftPoint = e.LeftEye.GazePoint;
        var rightPoint = e.RightEye.GazePoint;

        var leftIsValid = leftPoint.Validity == Validity.Valid;
        var rightIsValid = rightPoint.Validity == Validity.Valid;

        if (leftIsValid && rightIsValid)
        {
            var x = (leftPoint.PositionOnDisplayArea.X + rightPoint.PositionOnDisplayArea.X) / 2f;
            var y = (leftPoint.PositionOnDisplayArea.Y + rightPoint.PositionOnDisplayArea.Y) / 2f;
            _lastGazePoint = ScreenPoint.FromPercentage(x, y);
        }

        if (_lastGazePoint == null) return;

        if (_synchronizationContext != null)
            _synchronizationContext.Post(d => EyeTrackingUpdate?.Invoke((ScreenPoint)d!), _lastGazePoint);
        else
            EyeTrackingUpdate?.Invoke(_lastGazePoint);
    }
}