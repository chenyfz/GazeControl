using System.Windows;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;
using GazeControl.Utils;
using Serilog;

namespace GazeControl.Windows;

public partial class AccuracyAssessmentWindow : Window
{
    private readonly List<TestPointControl> _activeTestControls = [];
    private readonly List<ScreenPoint> _allPoints = [];
    private readonly List<DataCollectionCompletedEventArgs> _collectedResults = [];
    private int _currentPointIndex;
    private int _recollectRound;

    public AccuracyAssessmentWindow()
    {
        InitializeComponent();
        Focus();

        _allPoints.AddRange(TaskPointLayout.Points);

        LoadNextPoint();
    }

    private void LoadNextPoint()
    {
        CleanupCurrentControls();

        if (_currentPointIndex >= _allPoints.Count)
        {
            ProcessResults();
            return;
        }

        var currentScreenPoint = _allPoints[_currentPointIndex];

        var pointControl = CreateTestPoint(currentScreenPoint);
        pointControl.DataCollectionCompleted += OnPointDataCollectionCompleted;
        pointControl.StartTracking();
        _activeTestControls.Add(pointControl);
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

        _currentPointIndex++;
        LoadNextPoint();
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
            Target = result.TargetPosition,
            SampleCount = result.CollectedData.Count,
            Samples = result.CollectedData
        };

        Log.Information("{@PointData}", pointLogObj);
    }

    private void ProcessResults()
    {
        CleanupCurrentControls();

        var lowQualityTargets = IdentifyLowQualityTargets();

        if (lowQualityTargets.Count > 0 && _recollectRound < 3)
        {
            _recollectRound++;
            Log.Information("{Count} low-quality targets detected, enqueue for recollection round {Round}...",
                lowQualityTargets.Count, _recollectRound);

            _collectedResults.RemoveAll(r => lowQualityTargets.Any(t =>
                Math.Abs(t.PercentageX - r.TargetPosition.PercentageX) < 1e-4 &&
                Math.Abs(t.PercentageY - r.TargetPosition.PercentageY) < 1e-4));

            _allPoints.AddRange(lowQualityTargets);
            LoadNextPoint();
            return;
        }

        ValidationDataManager.ValidationSamples = new List<DataCollectionCompletedEventArgs>(_collectedResults);

        var summaries = _collectedResults
            .Where(r => r.CollectedData.Count > 0)
            .Select(r =>
            {
                var avgX = r.CollectedData.Average(d => d.Unfiltered.PercentageX);
                var avgY = r.CollectedData.Average(d => d.Unfiltered.PercentageY);
                var avgUnfiltered = ScreenPoint.FromPercentage(avgX, avgY);
                return new ValidationPointSummary
                {
                    Target = r.TargetPosition,
                    AverageUnfilteredGaze = avgUnfiltered,
                    SampleCount = r.CollectedData.Count
                };
            }).ToList();
        ValidationDataManager.ValidationSummaries = summaries;

        if (EyeTrackingDataSource.Instance.Calibrator is { } calibrator)
            calibrator.LogValidationSummary("[AccuracyAssessment] Initial validation complete (approximated)");

        SaveResultsToLog();
        DisplayCollectedData();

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

        var validPrecisionStats = perPointStats.Where(s => s.stdErr < double.MaxValue).ToList();
        if (validPrecisionStats.Count < 3) return badTargets;

        var avgStdErr = validPrecisionStats.Average(s => s.stdErr);
        var stdOfStdErr = Math.Sqrt(validPrecisionStats.Average(s => Math.Pow(s.stdErr - avgStdErr, 2)));

        foreach (var stat in validPrecisionStats)
        {
            var isImprecise = stat.stdErr > avgStdErr + 2.5 * stdOfStdErr;

            if (isImprecise) badTargets.Add(stat.target);
        }

        return badTargets;
    }

    private void SaveResultsToLog()
    {
        var summary = new
        {
            Type = "AccuracyAssessmentSummary",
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
        foreach (var targetPoint in _allPoints)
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
        CleanupCurrentControls();
        base.OnClosed(e);
    }

    private void CleanupCurrentControls()
    {
        foreach (var point in _activeTestControls)
        {
            point.DataCollectionCompleted -= OnPointDataCollectionCompleted;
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
}