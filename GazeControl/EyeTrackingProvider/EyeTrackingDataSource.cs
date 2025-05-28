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
    public readonly ICalibrator Calibrator;
    private IFilter _gazeFilter = null!;
    private ScreenPoint _lastData;

    private EyeTrackingDataSource()
    {
        _dataQueue = new ConcurrentQueue<ScreenPoint>();
        _lastData = ScreenPoint.Zero();
        Calibrator = new PolynomialMappingCalibrator();
        InitFilter();
        App.AppSettingsUpdated += InitFilter;
    }

    public static EyeTrackingDataSource Instance
    {
        get
        {
            _instance ??= new EyeTrackingDataSource();
            return _instance;
        }
    }

    private void InitFilter()
    {
        _gazeFilter = new DummyFilter();
    }

    public event Action<ScreenPoint>? OnDataUpdated;

    public void AddData(ScreenPoint data)
    {
        if (data == null) return;
        _dataQueue.Enqueue(data);
        _lastData = data;

        while (_dataQueue.Count > DataQueueCapacity) _dataQueue.TryDequeue(out _);

        OnDataUpdated?.Invoke(data);
    }
    
    public bool TryGetStableGazePoint(out GazePointRecord gazePoint)
    {
        var recentData = _dataQueue.ToList();

        ScreenPoint? unfiltered;
        ScreenPoint? uncalibrated;
        ScreenPoint? calibrated;
        
        if (recentData.Count == 0)
        {
            unfiltered = _lastData;
            uncalibrated = _lastData;
            calibrated = Calibrator.GetCalibratedGaze(uncalibrated);
            gazePoint = new GazePointRecord(calibrated, uncalibrated, unfiltered);
            return false;
        }

        unfiltered = recentData[^1];
        uncalibrated = _gazeFilter.Filter(recentData);
        calibrated = Calibrator.GetCalibratedGaze(uncalibrated);
        gazePoint = new GazePointRecord(calibrated, uncalibrated, unfiltered);

        return true;
    }
}