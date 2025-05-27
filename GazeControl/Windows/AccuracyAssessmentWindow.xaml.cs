using System.Windows;
using System.Windows.Input;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;

namespace GazeControl.Windows;

public partial class AccuracyAssessmentWindow : Window
{
    private readonly List<DataCollectionCompletedEventArgs> _collectedResults = [];
    private readonly List<ScreenPoint> _batch0ScreenPoints = [];
    private readonly List<ScreenPoint> _batch1ScreenPoints = [];
    private readonly List<TestPointControl> _activeTestControls = [];
    private int _currentBatchIndex;
    private int _completedPointsCount;

    public AccuracyAssessmentWindow()
    {
        InitializeComponent();
        Focus();

        const int xCount = 6;
        const int yCount = 5;
        const float marginXPercentage = 0.1f;
        const float marginYPercentage = 0.1f;
        const float xStep = (1 - 2 * marginXPercentage) / (xCount - 1);
        const float yStep = (1 - 2 * marginYPercentage) / (yCount - 1);

        for (var y = 0; y < yCount; y++)
            for (var x = 0; x < xCount; x++)
            {
                var screenPoint = ScreenPoint.FromPercentage(marginXPercentage + x * xStep, marginYPercentage + y * yStep);
                if (y % 2 == x % 2)
                    _batch0ScreenPoints.Add(screenPoint);
                else
                    _batch1ScreenPoints.Add(screenPoint);
            }
        
        LoadBatch(_currentBatchIndex);
    }

    private void LoadBatch(int batchIndex)
    {
        CleanupCurrentBatchControls();
        _completedPointsCount = 0;
        
        var currentBatchScreenPoints = batchIndex == 0 ? _batch0ScreenPoints : _batch1ScreenPoints;

        foreach (var pointControl in currentBatchScreenPoints.Select(CreateTestPoint))
        {
            pointControl.DataCollectionCompleted += OnPointDataCollectionCompleted;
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
        _completedPointsCount++;

        if (_completedPointsCount < _activeTestControls.Count) return;
        if (_currentBatchIndex < 1) // 1: number of batches are 2. Need to improve if there are more than 2 batches.
        {
            _currentBatchIndex++;
            LoadBatch(_currentBatchIndex);
        }
        else
        {
            ProcessResults();
        }
    }

    private void ProcessResults()
    {
        // todo
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        CleanupCurrentBatchControls();
        base.OnClosed(e);
    }

    private void CleanupCurrentBatchControls()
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
        Close();
    }
}