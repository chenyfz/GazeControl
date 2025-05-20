using System.Windows;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;

namespace GazeControl.Windows;

public partial class AccuracyAssessmentWindow : Window
{
    private readonly List<DataCollectionCompletedEventArgs> _collectedResults = [];
    private readonly TestPointControl[] _testPoints;
    private int _completedPointsCount;

    public AccuracyAssessmentWindow()
    {
        InitializeComponent();

        _testPoints = new[]
        {
            ScreenPoint.FromPercentage(0.5f, 0.5f),
            ScreenPoint.FromPercentage(0.25f, 0.25f),
            ScreenPoint.FromPercentage(0.75f, 0.25f),
            ScreenPoint.FromPercentage(0.25f, 0.75f),
            ScreenPoint.FromPercentage(0.75f, 0.75f)
        }.Select(CreateTestPoint).ToArray();

        SetupTestPoints();
    }

    private void SetupTestPoints()
    {
        for (var i = 0; i < _testPoints.Length; i++)
        {
            var point = _testPoints[i];
            point.DataCollectionCompleted += OnPointDataCollectionCompleted;
            point.StartTracking();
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

        if (_completedPointsCount >= _testPoints.Length) ProcessResults();
    }

    private void ProcessResults()
    {
        // todo
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        CleanupTestPoints();
        base.OnClosed(e);
    }

    private void CleanupTestPoints()
    {
        foreach (var point in _testPoints)
        {
            point.DataCollectionCompleted -= OnPointDataCollectionCompleted;
            point.StopTracking();
        }
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}