using System.Collections.Concurrent;

namespace GazeControl.EyeTrackingProvider;

public class EyeTrackingDataManager
{
    private const int MaxQueueSize = 1000;
    private static EyeTrackingDataManager? _instance;
    private readonly ConcurrentQueue<EyeTrackingData> _dataQueue;
    private readonly Lock _lock = new();

    private EyeTrackingDataManager()
    {
        _dataQueue = new ConcurrentQueue<EyeTrackingData>();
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
        lock (_lock)
        {
            _dataQueue.Enqueue(data);

            while (_dataQueue.Count > MaxQueueSize) _dataQueue.TryDequeue(out _);
        }
    }

    public EyeTrackingData? GetLatestData()
    {
        lock (_lock)
        {
            return _dataQueue.TryPeek(out var data) ? data : null;
        }
    }

    public IEnumerable<EyeTrackingData> GetAllData()
    {
        lock (_lock)
        {
            return _dataQueue.ToArray();
        }
    }

    public IEnumerable<EyeTrackingData> GetDataInTimeRange(DateTime startTime, DateTime endTime)
    {
        lock (_lock)
        {
            return _dataQueue.Where(data => data.Timestamp >= startTime && data.Timestamp <= endTime);
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            while (_dataQueue.TryDequeue(out _))
            {
            }
        }
    }

    public int GetDataCount()
    {
        lock (_lock)
        {
            return _dataQueue.Count;
        }
    }

    public bool IsEmpty()
    {
        lock (_lock)
        {
            return _dataQueue.IsEmpty;
        }
    }
}