using System.Windows;
using System.Windows.Input;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;

namespace GazeControl.Windows;

public partial class AccuracyAssessmentWindow : Window
{
    private readonly List<DataCollectionCompletedEventArgs> _collectedResults = [];
    private readonly List<List<ScreenPoint>> _allBatches = [];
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