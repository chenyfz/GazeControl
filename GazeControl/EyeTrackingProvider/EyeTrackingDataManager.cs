using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Timers;

namespace GazeControl.EyeTrackingProvider;

public class EyeTrackingDataManager
{
    private const int MaxQueueSize = 100;
    private const int StableWindowSize = 5;
    private const double MaxDistanceThreshold = 50;
    private static EyeTrackingDataManager? _instance;
    private readonly ConcurrentQueue<EyeTrackingData> _dataQueue;
    private EyeTrackingData _lastData;

    public event Action<EyeTrackingData>? OnDataUpdated;

    private EyeTrackingDataManager()
    {
        _dataQueue = new ConcurrentQueue<EyeTrackingData>();
        _lastData = new EyeTrackingData();
    }

    public static EyeTrackingDataManager Instance
    {
        get
        {
            _instance ??= new EyeTrackingDataManager();
            return _instance;
        }
    }

    public void AddData(EyeTrackingData data)
    {
        _dataQueue.Enqueue(data);
        _lastData = data;

        while (_dataQueue.Count > MaxQueueSize) _dataQueue.TryDequeue(out _);
        
        OnDataUpdated?.Invoke(data);
    }

    public bool TryGetStableGazePoint(out EyeTrackingData result)
    {
        result = _lastData;

        var recentData = _dataQueue.ToArray()
            .Reverse()
            .Take(StableWindowSize)
            .ToList();

        if (recentData.Count == 0) return false;
        
        result = new EyeTrackingData
        {
            Timestamp = DateTime.Now,
            PhysicalX = (int)recentData.Average(d => d.PhysicalX),
            PhysicalY = (int)recentData.Average(d => d.PhysicalY),
            PercentageX = recentData.Average(d => d.PercentageX),
            PercentageY = recentData.Average(d => d.PercentageY),
            LogicalX = (int)recentData.Average(d => d.LogicalX),
            LogicalY = (int)recentData.Average(d => d.LogicalY)
        };

        return true;
    }

    public EyeTrackingData? GetLatestData()
    {
        return _dataQueue.TryPeek(out var data) ? data : null;
    }

    public IEnumerable<EyeTrackingData> GetAllData()
    {
        return _dataQueue.ToArray();
    }

    public IEnumerable<EyeTrackingData> GetDataInTimeRange(DateTime startTime, DateTime endTime)
    {
        return _dataQueue.Where(data => data.Timestamp >= startTime && data.Timestamp <= endTime);
    }

    public void Clear()
    {
        while (_dataQueue.TryDequeue(out _)) ;
    }

    public int GetDataCount()
    {
        return _dataQueue.Count;
    }

    public bool IsEmpty()
    {
        return _dataQueue.IsEmpty;
    }
}