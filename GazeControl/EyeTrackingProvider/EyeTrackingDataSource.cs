using System.Collections.Concurrent;
using GazeControl.Calibration;
using GazeControl.Filter;

namespace GazeControl.EyeTrackingProvider;

public class EyeTrackingDataSource
{
    private const int MaxQueueSize = 100;
    private const int StableWindowSize = 5;
    private const double MaxDistanceThreshold = 50;
    private static EyeTrackingDataSource? _instance;
    private readonly ConcurrentQueue<EyeTrackingData> _dataQueue;
    private EyeTrackingData _lastData;
    public ICalibrator Calibrator;

    private EyeTrackingDataSource()
    {
        _dataQueue = new ConcurrentQueue<EyeTrackingData>();
        _lastData = new EyeTrackingData();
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

    public event Action<EyeTrackingData>? OnDataUpdated;

    public void AddData(EyeTrackingData data)
    {
        _dataQueue.Enqueue(data);
        _lastData = data;

        while (_dataQueue.Count > MaxQueueSize) _dataQueue.TryDequeue(out _);

        OnDataUpdated?.Invoke(data);
    }

    public bool TryGetStableGazePoint(out EyeTrackingData calibrated, out EyeTrackingData uncalibrated)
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

    public EyeTrackingData? GetLatestData()
    {
        return _dataQueue.TryPeek(out var data) ? Calibrator.GetCalibratedGaze(data) : null;
    }

    public void Clear()
    {
        while (_dataQueue.TryDequeue(out _)) ;
    }
}