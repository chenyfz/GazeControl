using System.Collections.Concurrent;
using GazeControl.Calibration;
using GazeControl.Filter;
using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider;

public class EyeTrackingDataSource
{
    private const int DataQueueCapacity = 36;
    private static EyeTrackingDataSource? _instance;
    private readonly ConcurrentQueue<ScreenPoint> _dataQueue;
    private readonly IFilter _gazeFilter;
    public readonly ICalibrator Calibrator;
    private ScreenPoint _lastData;

    private EyeTrackingDataSource()
    {
        _dataQueue = new ConcurrentQueue<ScreenPoint>();
        _lastData = ScreenPoint.Zero();
        Calibrator = new PolynomialMappingCalibrator();
        _gazeFilter = new WaAndSaccadeDetectFilter();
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
        if (data == null)
        {
            // 可以选择记录这个事件，例如使用 Console.WriteLine 或日志框架
            // Console.WriteLine("Warning: Attempted to add null ScreenPoint to EyeTrackingDataSource. Skipping.");
            return; // 不将 null 添加到队列
        }
        _dataQueue.Enqueue(data);
        _lastData = data;

        while (_dataQueue.Count > DataQueueCapacity) _dataQueue.TryDequeue(out _);

        OnDataUpdated?.Invoke(data);
    }

    public bool TryGetStableGazePoint(out ScreenPoint calibrated, out ScreenPoint uncalibrated)
    {
        var recentData = _dataQueue.ToList();

        if (recentData.Count == 0)
        {
            uncalibrated = _lastData;
            calibrated = Calibrator.GetCalibratedGaze(uncalibrated);
            return false;
        }

        uncalibrated = _gazeFilter.Filter(recentData);
        calibrated = Calibrator.GetCalibratedGaze(uncalibrated);

        return true;
    }
}