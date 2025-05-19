using System.Windows;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;

namespace GazeControl.Windows;

public partial class AccuracyAssessmentWindow : Window
{
    private const double ActivateThresholdDeg = 10;
    private readonly TestPointControl[] _testPoints;
    private TestPointControl? _lastActivatedPoint;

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

        _testPoints[0].CurrentState = TestPointState.Idle;
        EyeTrackingDataSource.Instance.OnDataUpdated += OnEyeTrackingUpdate;
    }

    protected override void OnClosed(EventArgs e)
    {
        EyeTrackingDataSource.Instance.OnDataUpdated -= OnEyeTrackingUpdate;
        base.OnClosed(e);
    }

    private TestPointControl CreateTestPoint(ScreenPoint screenPoint)
    {
        var pointControl = new TestPointControl(screenPoint);
        TestPointsCanvas.Children.Add(pointControl);

        return pointControl;
    }

    private void OnEyeTrackingUpdate(ScreenPoint obj)
    {
        EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var calibrated, out var uncalibrated,
            out var unfiltered);

        if (_testPoints.Length == 0) return;

        var closestTestPoint = _testPoints[0];
        var closestDistanceSquare = int.MaxValue;
        foreach (var testPoint in _testPoints)
        {
            if (testPoint.CurrentState is TestPointState.Hidden or TestPointState.Completed) continue;

            var distanceSquare = (testPoint.Position - calibrated).PhysicalLengthSquare();
            if (distanceSquare >= closestDistanceSquare) continue;

            closestDistanceSquare = distanceSquare;
            closestTestPoint = testPoint;
        }

        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        var closestDeg = Math.Sqrt(closestDistanceSquare) * screenInfo.DegreePerPhysicalPx;

        if (closestDeg > ActivateThresholdDeg) return;

        if (_lastActivatedPoint != closestTestPoint)
        {
            if (_lastActivatedPoint != null && _lastActivatedPoint.CurrentState == TestPointState.Activated)
                _lastActivatedPoint.CurrentState = TestPointState.Idle;

            closestTestPoint.CurrentState = TestPointState.Activated;
            _lastActivatedPoint = closestTestPoint;
        }
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}