using System.Collections.Concurrent;
using GazeControl.Calibration;
using GazeControl.Filter;
using GazeControl.Screen;
using Serilog;

namespace GazeControl.EyeTrackingProvider;

public class EyeTrackingDataSource
{
    private const int DataQueueCapacity = 36;
    private static EyeTrackingDataSource? _instance;
    private readonly ConcurrentQueue<ScreenPoint> _dataQueue;
    private IFilter _gazeFilter = null!;
    private ScreenPoint _lastData;

    private EyeTrackingDataSource()
    {
        _dataQueue = new ConcurrentQueue<ScreenPoint>();
        _lastData = ScreenPoint.Zero();

        InitCalibrator();
        InitFilter();

        App.AppSettingsUpdated += () =>
        {
            InitFilter();
            InitCalibrator();
        };
    }

    public ICalibrator Calibrator { get; private set; } = null!;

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
        if (App.AppSettings.Filter.EnableFilter == false)
        {
            _gazeFilter = new DummyFilter();
            Log.Information("Eye tracking filter is disabled by settings.");
            return;
        }

        _gazeFilter = new WaAndSaccadeDetectFilter(new WaAndSaccadeDetectFilter.Config(
            App.AppSettings.Filter.WindowSize,
            App.AppSettings.Filter.BaseSaccadeVelocityDegPerSecond,
            ScreenInfoManager.Instance.CurrentScreenInfo.DegreePerPhysicalPx,
            App.AppSettings.EyeTracker.SamplingHz,
            App.AppSettings.Filter.CoolDownFrame,
            App.AppSettings.Filter.MadFactor)
        );
        Log.Information("Using WA and Saccade Detect Filter.");
    }

    private void InitCalibrator()
    {
        var eyeTrackerSettings = App.AppSettings.EyeTracker;

        if (!eyeTrackerSettings.EnableCalibrationDataCollecting)
        {
            Calibrator = new DummyCalibrator();
            return;
        }

        var baseCalibrator = new PolynomialMappingCalibrator();

        Calibrator = eyeTrackerSettings.ApplyCalibration
            ? baseCalibrator
            : new DataCollectingCalibrator(baseCalibrator);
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

        if (recentData.Count == 0)
            recentData.Add(_lastData);

        var unfiltered = recentData[^1];
        var uncalibrated = _gazeFilter.Filter(recentData);
        var calibrated = GetCalibratedGaze(uncalibrated);

        gazePoint = new GazePointRecord(calibrated, uncalibrated, unfiltered);
        return !_dataQueue.IsEmpty;
    }

    public ScreenPoint GetCalibratedGaze(ScreenPoint point)
    {
        return Calibrator.GetCalibratedGaze(point);
    }
}