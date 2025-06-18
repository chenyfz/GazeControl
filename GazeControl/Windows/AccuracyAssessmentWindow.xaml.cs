using System.Windows;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Logging;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;
using GazeControl.UserControls.Visualization;
using GazeControl.Utils;
using Serilog;

// 引入 ExperimentCondition

namespace GazeControl.Windows;

public partial class AccuracyAssessmentWindow : Window
{
    private readonly List<TestPointControl> _activeTestControls = [];
    private readonly List<List<ScreenPoint>> _allBatches = [];
    private readonly List<DataCollectionCompletedEventArgs> _collectedResults = [];
    private readonly ExperimentCondition _condition;
    private int _completedPointsCount;
    private int _currentBatchIndex;
    private int _recollectRound;

    public AccuracyAssessmentWindow(ExperimentCondition condition)
    {
        InitializeComponent();
        Focus();

        _condition = condition;

        ExperimentLoggingManager.BeginGazeLogging();

        const int xCount = 5;
        var allPoints = TaskPointLayout.Points;

        var batch0 = new List<ScreenPoint>();
        var batch1 = new List<ScreenPoint>();

        for (var i = 0; i < allPoints.Count; i++)
        {
            var pt = allPoints[i];
            var (xIdx, yIdx) = (i % xCount, i / xCount);
            if (yIdx % 2 == xIdx % 2)
                batch0.Add(pt);
            else
                batch1.Add(pt);
        }

        _allBatches.Add(batch0);
        _allBatches.Add(batch1);

        LoadBatch(_currentBatchIndex);
    }

    private void LoadBatch(int batchIndex)
    {
        CleanupCurrentBatchControls();
        _completedPointsCount = 0;

        var currentBatchScreenPoints = _allBatches[batchIndex];

        foreach (var pointControl in currentBatchScreenPoints.Select(CreateTestPoint))
        {
            pointControl.DataCollectionCompleted += OnPointDataCollectionCompleted;
            pointControl.Activated += OnPointActivated;
            pointControl.StartTracking();
            _activeTestControls.Add(pointControl);
        }
    }

    private TestPointControl CreateTestPoint(ScreenPoint screenPoint)
    {
        var pointControl = new TestPointControl(screenPoint);
        TestPointsCanvas.Children.Add(pointControl);
        return pointControl;
    }

    private void OnPointDataCollectionCompleted(object? sender, DataCollectionCompletedEventArgs e)
    {
        _collectedResults.Add(e);
        LogPointData(e);
        _completedPointsCount++;

        if (_completedPointsCount < _activeTestControls.Count) return;
        if (_currentBatchIndex < _allBatches.Count - 1)
        {
            _currentBatchIndex++;
            LoadBatch(_currentBatchIndex);
        }
        else
        {
            ProcessResults();
        }
    }

    private void OnPointActivated(object? sender, EventArgs e)
    {
        if (sender is not TestPointControl activated) return;

        foreach (var point in _activeTestControls)
        {
            if (point == activated) continue;

            if (point.CurrentState is TestPointState.Activated or TestPointState.Fixation) point.ResetToIdle();
        }
    }

    private void LogPointData(DataCollectionCompletedEventArgs result)
    {
        var pointLogObj = new
        {
            Type = "AccuracyPoint",
            Controller = _condition.ControllerName.ToString(),
            Target = result.TargetPosition,
            SampleCount = result.CollectedData.Count,
            Samples = result.CollectedData
        };

        Log.Information("{@PointData}", pointLogObj);
    }

    private void ProcessResults()
    {
        CleanupCurrentBatchControls();

        var lowQualityTargets = IdentifyLowQualityTargets();

        if (lowQualityTargets.Count > 0)
        {
            Log.Information("{Count} low-quality targets detected, enqueue for recollection…", lowQualityTargets.Count);

            _collectedResults.RemoveAll(r => lowQualityTargets.Any(t =>
                Math.Abs(t.PercentageX - r.TargetPosition.PercentageX) < 1e-4 &&
                Math.Abs(t.PercentageY - r.TargetPosition.PercentageY) < 1e-4));

            foreach (var tgt in lowQualityTargets) _allBatches.Add([tgt]);
            _currentBatchIndex = _allBatches.Count - lowQualityTargets.Count;
            LoadBatch(_currentBatchIndex);
            return;
        }

        SaveResultsToLog();
        DisplayCollectedData();

        ApplyScaledResidualProvider();

        Log.Information("Scaled residual eye-tracking provider has been applied.");

        MessageBox.Show("Accuracy assessment completed!", "Completed", MessageBoxButton.OK,
            MessageBoxImage.Information);

        Close();
    }

    private List<ScreenPoint> IdentifyLowQualityTargets()
    {
        var badTargets = new List<ScreenPoint>();
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;

        var perPointStats = new List<(ScreenPoint target, double meanErr, double stdErr, double corr)>();

        foreach (var res in _collectedResults)
        {
            var samples = res.CollectedData;
            if (samples.Count < 5)
            {
                perPointStats.Add((res.TargetPosition, double.MaxValue, double.MaxValue, 0));
                continue;
            }

            var errsDeg = samples.Select(s =>
            {
                var distPx = Math.Sqrt((s.Calibrated - res.TargetPosition).PhysicalLengthSquare());
                return distPx * screenInfo.DegreePerPhysicalPx;
            }).ToList();

            var meanErr = errsDeg.Average();
            var stdErr = Math.Sqrt(errsDeg.Average(e => Math.Pow(e - meanErr, 2)));

            double corr = 0;
            if (samples.Count > 1)
            {
                var xs = samples.Select(s => (double)s.Calibrated.LogicalX).ToList();
                var ys = samples.Select(s => (double)s.Calibrated.LogicalY).ToList();
                var meanX = xs.Average();
                var meanY = ys.Average();
                double sumXY = 0, sumX2 = 0, sumY2 = 0;
                for (var i = 0; i < xs.Count; i++)
                {
                    var dx = xs[i] - meanX;
                    var dy = ys[i] - meanY;
                    sumXY += dx * dy;
                    sumX2 += dx * dx;
                    sumY2 += dy * dy;
                }

                var denom = Math.Sqrt(sumX2 * sumY2);
                if (denom > 0) corr = sumXY / denom;
            }

            perPointStats.Add((res.TargetPosition, meanErr, stdErr, corr));
        }

        var validStats = perPointStats.Where(s => s.meanErr < double.MaxValue).ToList();
        var overallMean = validStats.Count != 0 ? validStats.Average(s => s.meanErr) : 0;
        var overallStd =
            validStats.Count != 0 ? Math.Sqrt(validStats.Average(s => Math.Pow(s.meanErr - overallMean, 2))) : 0;

        foreach (var stat in perPointStats)
            if (stat.meanErr > overallMean + 2 * overallStd || stat.stdErr > overallStd * 2 ||
                Math.Abs(stat.corr) > 0.9)
                badTargets.Add(stat.target);

        return badTargets;
    }

    private void SaveResultsToLog()
    {
        var summary = new
        {
            Type = "AccuracyAssessmentSummary",
            Controller = _condition.ControllerName.ToString(),
            TotalPoints = _collectedResults.Count,
            Points = _collectedResults.Select(r => new
            {
                Target = r.TargetPosition,
                Samples = r.CollectedData
            })
        };

        Log.Information("{@Assessment}", summary);
    }

    private void DisplayCollectedData()
    {
        foreach (var batch in _allBatches)
        foreach (var targetPoint in batch)
        {
            var dot = new SimpleDotControl(targetPoint, 5, Brushes.Red);
            TestPointsCanvas.Children.Add(dot);
        }

        foreach (var result in _collectedResults)
        {
            var dataCount = result.CollectedData.Count;
            for (var i = 0; i < dataCount; i++)
            {
                var gazeDataPoint = result.CollectedData[i];

                var t = dataCount > 1 ? (float)i / (dataCount - 1) : 0.5f;

                var startColor = Colors.LightSeaGreen;
                var endColor = Colors.DarkBlue;

                var r = (byte)(startColor.R * (1 - t) + endColor.R * t);
                var g = (byte)(startColor.G * (1 - t) + endColor.G * t);
                var b = (byte)(startColor.B * (1 - t) + endColor.B * t);

                var dotColor = Color.FromRgb(r, g, b);
                var dot = new SimpleDotControl(gazeDataPoint.Unfiltered, 2, new SolidColorBrush(dotColor));
                TestPointsCanvas.Children.Add(dot);
            }
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        CleanupCurrentBatchControls();
        ExperimentLoggingManager.EndGazeLogging();
        base.OnClosed(e);
    }

    private void CleanupCurrentBatchControls()
    {
        foreach (var point in _activeTestControls)
        {
            point.DataCollectionCompleted -= OnPointDataCollectionCompleted;
            point.Activated -= OnPointActivated;
            point.StopTracking();
            TestPointsCanvas.Children.Remove(point);
        }

        _activeTestControls.Clear();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show("Please do not exit unless the researcher confirms", "Exit",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        SaveResultsToLog();
        Close();
    }

    private void ApplyScaledResidualProvider()
    {
        var currentProvider = DeviceManager.Instance.EyeTrackingProvider;
        if (currentProvider == null)
            return;

        var pairs = new List<(ScreenPoint target, ScreenPoint measured)>();

        foreach (var res in _collectedResults)
        {
            if (res.CollectedData.Count == 0) continue;

            var avgMeasured = ScreenPoint.FromPercentage(
                res.CollectedData.Average(r => r.Calibrated.PercentageX),
                res.CollectedData.Average(r => r.Calibrated.PercentageY));

            pairs.Add((res.TargetPosition, avgMeasured));
        }

        var scaledProvider = new ScaledResidualEyeTrackingProvider(
            currentProvider, pairs, BiasConfig.TargetMeanErrorDeg, _condition.ControllerName.ToString());

        var preErr = scaledProvider.PreMeanErrorDeg;
        var postErr = preErr * scaledProvider.ScaleFactor;
        Log.Information("{Summary}",
            new
            {
                Type = "ScaledResidualSummary", PreMeanErrDeg = preErr, PostMeanErrDeg = postErr,
                Controller = _condition.ControllerName.ToString(),
                scaledProvider.ScaleFactor
            });

        DeviceManager.Instance.ReplaceEyeTrackingProvider(scaledProvider);

        ScaledResidualVisualizationEvent.InvokeUpdateVisualization();
    }
}