using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;

namespace GazeControl.UserControls.Calibration;

public enum TestPointState
{
    Hidden,
    Idle,
    Activated,
    Fixation,
    Completed
}

public class DataCollectionCompletedEventArgs(
    ScreenPoint targetPosition,
    List<GazeDataPoint> collectedData)
    : EventArgs
{
    public ScreenPoint TargetPosition { get; } = targetPosition;
    public List<GazeDataPoint> CollectedData { get; } = collectedData;
}

public class GazeDataPoint
{
    public ScreenPoint? CalibratedGaze { get; set; }
    public ScreenPoint? UncalibratedGaze { get; set; }
    public ScreenPoint? UnfilteredGaze { get; set; }
    public DateTime Timestamp { get; set; }
}

public partial class TestPointControl : UserControl
{
    private const double ActivateThresholdDeg = 10;
    private const double FixationThresholdDeg = 5;
    private const int FixationTimeThresholdMs = 300;
    private const int CompletionTimeThresholdMs = 1000;
    private readonly List<GazeDataPoint> _collectedData = [];

    private TestPointState _currentStateField;

    private DateTime _fixationStartTime;
    private bool _inFixation;

    public TestPointControl(ScreenPoint position)
    {
        InitializeComponent();

        Position = position;
        Canvas.SetLeft(this, Position.LogicalX - Width / 2);
        Canvas.SetTop(this, Position.LogicalY - Height / 2);
        VisualHost.CornerRadius = new CornerRadius(100);

        CurrentState = TestPointState.Hidden;
        UpdateVisualState();
    }

    public ScreenPoint Position { get; }

    public TestPointState CurrentState
    {
        get => _currentStateField;
        set
        {
            if (_currentStateField == value) return;
            _currentStateField = value;
            UpdateVisualState();
        }
    }

    public event EventHandler<DataCollectionCompletedEventArgs>? DataCollectionCompleted;

    public void StartTracking()
    {
        CurrentState = TestPointState.Idle;
        EyeTrackingDataSource.Instance.OnDataUpdated += OnEyeTrackingUpdate;
    }

    public void StopTracking()
    {
        EyeTrackingDataSource.Instance.OnDataUpdated -= OnEyeTrackingUpdate;
    }

    private void OnEyeTrackingUpdate(ScreenPoint rawGazePoint)
    {
        if (CurrentState is TestPointState.Completed or TestPointState.Hidden) return;

        EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var calibratedGaze, out var uncalibratedGaze,
            out var unfilteredGaze);

        var distanceSquare = (Position - calibratedGaze).PhysicalLengthSquare();
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        var distanceDeg = Math.Sqrt(distanceSquare) * screenInfo.DegreePerPhysicalPx;

        switch (distanceDeg)
        {
            case <= FixationThresholdDeg:
                HandleInFixationRange();
                break;
            case > ActivateThresholdDeg:
                if (CurrentState is TestPointState.Activated or TestPointState.Fixation)
                {
                    _inFixation = false;
                    CurrentState = TestPointState.Idle;
                }

                break;
            default:
                if (CurrentState == TestPointState.Fixation)
                {
                    CurrentState = TestPointState.Activated;
                    _inFixation = false;
                }
                else if (CurrentState == TestPointState.Activated)
                {
                    _inFixation = false;
                }
                break;
        }

        if (CurrentState is TestPointState.Activated or TestPointState.Fixation)
            _collectedData.Add(new GazeDataPoint
            {
                CalibratedGaze = calibratedGaze,
                UncalibratedGaze = uncalibratedGaze,
                UnfilteredGaze = unfilteredGaze,
                Timestamp = DateTime.Now
            });
    }

    private void HandleInFixationRange()
    {
        switch (CurrentState)
        {
            case TestPointState.Idle:
                CurrentState = TestPointState.Activated;
                _fixationStartTime = DateTime.Now;
                _inFixation = true;
                break;
            case TestPointState.Activated:
                if (!_inFixation)
                {
                    _inFixation = true;
                    _fixationStartTime = DateTime.Now;
                }
                
                if ((DateTime.Now - _fixationStartTime).TotalMilliseconds >= FixationTimeThresholdMs)
                {
                    CurrentState = TestPointState.Fixation;
                    _fixationStartTime = DateTime.Now;
                }
                break;
            case TestPointState.Fixation:
                if ((DateTime.Now - _fixationStartTime).TotalMilliseconds >= CompletionTimeThresholdMs)
                    CompleteDataCollection();
                break;
        }
    }

    private void CompleteDataCollection()
    {
        CurrentState = TestPointState.Completed;
        DataCollectionCompleted?.Invoke(this, new DataCollectionCompletedEventArgs(Position, [.._collectedData]));
        StopTracking();
    }

    private void UpdateVisualState()
    {
        var shouldBeVisible = CurrentState != TestPointState.Hidden && CurrentState != TestPointState.Completed;
        Visibility = shouldBeVisible ? Visibility.Visible : Visibility.Collapsed;

        if (VisualHost == null) return;

        switch (CurrentState)
        {
            case TestPointState.Hidden: break;
            case TestPointState.Idle: ShowAsIdle(); break;
            case TestPointState.Activated: ShowAsActivated(); break;
            case TestPointState.Fixation: ShowAsFixating(); break;
            case TestPointState.Completed: break;
            default:
                throw new ArgumentOutOfRangeException(nameof(CurrentState), CurrentState, "Unhandled TestPointState.");
        }
    }

    private void ShowAsIdle()
    {
        VisualHost.Background = Brushes.Gray;
        VisualHost.Width = 16;
        VisualHost.Height = 16;
    }

    private void ShowAsActivated()
    {
        VisualHost.Background = Brushes.LightBlue;
        VisualHost.Width = 10;
        VisualHost.Height = 10;
    }

    private void ShowAsFixating()
    {
        VisualHost.Background = Brushes.Orange;
        VisualHost.Width = 10;
        VisualHost.Height = 10;
    }
}