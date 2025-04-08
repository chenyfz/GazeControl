using System.Collections.Concurrent;
using GazeControl.Calibration;
using GazeControl.Filter;

namespace GazeControl.EyeTrackingProvider;

public class EyeTrackingDataManager
{
    private const int MaxQueueSize = 100;
    private const int StableWindowSize = 5;
    private const double MaxDistanceThreshold = 50;
    private static EyeTrackingDataManager? _instance;
    private readonly ConcurrentQueue<EyeTrackingData> _dataQueue;
    private EyeTrackingData _lastData;
    public ICalibrator Calibrator;

    private EyeTrackingDataManager()
    {
        _dataQueue = new ConcurrentQueue<EyeTrackingData>();
        _lastData = new EyeTrackingData();
        // Calibrator = new DemoDriftCalibrator();
        Calibrator = new AffineTransformCalibrator();
    }

    public static EyeTrackingDataManager Instance
    {
        get
        {
            _instance ??= new EyeTrackingDataManager();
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

    public bool TryGetStableGazePoint(out EyeTrackingData result, bool calibration = true)
    {
        result = _lastData;

        var recentData = _dataQueue.ToArray()
            .Reverse()
            .Take(StableWindowSize)
            .ToList();

        if (recentData.Count == 0) return false;

        result = TriangularWaWithOutlierFilter.Filter(recentData);
        
        if (calibration) result = Calibrator.GetCalibratedGaze(result);
        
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