using System.Windows;
using System.Windows.Media;
using GazeControl.Logging;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;
using Serilog;

namespace GazeControl.Windows;

public partial class AccuracyAssessmentWindow : Window
{
    private readonly List<TestPointControl> _activeTestControls = [];
    private readonly List<List<ScreenPoint>> _allBatches = [];
    private readonly List<DataCollectionCompletedEventArgs> _collectedResults = [];
    private int _completedPointsCount;
    private int _currentBatchIndex;

    public AccuracyAssessmentWindow()
    {
        InitializeComponent();
        Focus();

        ExperimentLoggingManager.BeginGazeLogging();

        const int xCount = 6;
        const int yCount = 5;
        const float marginXPercentage = 0.1f;
        const float marginYPercentage = 0.1f;
        const float xStep = (1 - 2 * marginXPercentage) / (xCount - 1);
        const float yStep = (1 - 2 * marginYPercentage) / (yCount - 1);

        var batch0Points = new List<ScreenPoint>();
        var batch1Points = new List<ScreenPoint>();

        for (var y = 0; y < yCount; y++)
        for (var x = 0; x < xCount; x++)
        {
            var screenPoint = ScreenPoint.FromPercentage(marginXPercentage + x * xStep, marginYPercentage + y * yStep);
            if (y % 2 == x % 2)
                batch0Points.Add(screenPoint);
            else
                batch1Points.Add(screenPoint);
        }

        _allBatches.Add(batch0Points);
        _allBatches.Add(batch1Points);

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

            if (point.CurrentState is TestPointState.Activated or TestPointState.Fixation)
            {
                point.ResetToIdle();
            }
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
        CleanupCurrentBatchControls();
        SaveResultsToLog();
        DisplayCollectedData();

        MessageBox.Show("Accuracy assessment completed!", "Completed", MessageBoxButton.OK,
            MessageBoxImage.Information);

        Close();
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
}