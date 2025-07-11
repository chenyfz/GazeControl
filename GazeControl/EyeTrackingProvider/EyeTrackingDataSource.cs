using System.Collections.Concurrent;
using GazeControl.Calibration;
using GazeControl.Filter;
using GazeControl.Screen;
using GazeControl.Windows;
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
        // Determine current provider type (may be null during startup)
        var providerTypeName = DeviceManager.Instance.EyeTrackingProvider?.GetType().Name ?? "<None>";

        var needFilter = App.AppSettings.Filter.EnableFilter;

        // Hard-coded mapping:
        // • IMotionsProvider → use the custom WA + Saccade filter
        // • TobiiEyeTracker5Provider and TobiiProEyeTrackerProvider → disable application-level filtering
        switch (providerTypeName)
        {
            case nameof(IMotionsProvider):
            case nameof(TobiiProEyeTrackerProvider):
                // keep setting value (EnableFilter)
                break;
            case nameof(TobiiEyeTracker5Provider):
                needFilter = false;
                break;
        }

        if (!needFilter)
        {
            _gazeFilter = new DummyFilter();
            Log.Information("Eye tracking filter disabled for provider {Provider}", providerTypeName);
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
        Log.Information("Using WA and Saccade Detect Filter for provider {Provider}", providerTypeName);
    }

    private void InitCalibrator()
    {
        Calibrator = new RLSCalibrator();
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

    public void UpdateFilterByProvider()
    {
        InitFilter();
    }

    public void ResetCalibrator()
    {
        if (Calibrator is RLSCalibrator rlsCalibrator)
            Log.ForContext("wX", rlsCalibrator.RlsX.WeightVector, true)
                .ForContext("wY", rlsCalibrator.RlsY.WeightVector, true)
                .Information("[EyeTrackingDataSource] Resetting calibrator and logging current weights.");
        else
            Log.Information("[EyeTrackingDataSource] Resetting calibrator.");

        Calibrator.Reset();
    }
}