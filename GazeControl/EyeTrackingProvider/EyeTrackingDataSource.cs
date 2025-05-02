using System.Collections.Concurrent;
using GazeControl.Calibration;
using GazeControl.Filter;
using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider;

public class EyeTrackingDataSource
{
    private const int MaxQueueSize = 100;
    private const int StableWindowSize = 5;
    private const double MaxDistanceThreshold = 50;
    private static EyeTrackingDataSource? _instance;
    private readonly ConcurrentQueue<ScreenPoint> _dataQueue;
    private ScreenPoint _lastData;
    public ICalibrator Calibrator;

    private EyeTrackingDataSource()
    {
        _dataQueue = new ConcurrentQueue<ScreenPoint>();
        _lastData = ScreenPoint.Zero();
        Calibrator = new PolynomialMappingCalibrator();
    }

    public static EyeTrackingDataSource Instance
    {
        get
        {
            _instance ??= new EyeTrackingDataSource();
            return _instance;
        }
    }

    public event Action<ScreenPoint>? OnDataUpdated;

    public void AddData(ScreenPoint data)
    {
        _dataQueue.Enqueue(data);
        _lastData = data;

        while (_dataQueue.Count > MaxQueueSize) _dataQueue.TryDequeue(out _);

        OnDataUpdated?.Invoke(data);
    }

    public bool TryGetStableGazePoint(out ScreenPoint calibrated, out ScreenPoint uncalibrated)
    {
        var recentData = _dataQueue.ToArray()
            .Reverse()
            .Take(StableWindowSize)
            .ToList();

        if (recentData.Count == 0)
        {
            uncalibrated = _lastData;
            calibrated = Calibrator.GetCalibratedGaze(uncalibrated);
            return false;
        }

        uncalibrated = TriangularWaWithOutlierFilter.Filter(recentData);
        calibrated = Calibrator.GetCalibratedGaze(uncalibrated);

        return true;
    }

    public ScreenPoint? GetLatestData()
    {
        return _dataQueue.TryPeek(out var data) ? Calibrator.GetCalibratedGaze(data) : null;
    }

    public void Clear()
    {
        while (_dataQueue.TryDequeue(out _)) ;
    }
}