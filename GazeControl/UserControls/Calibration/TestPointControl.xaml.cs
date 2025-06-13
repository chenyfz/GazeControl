using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
    List<GazePointRecord> collectedData)
    : EventArgs
{
    public ScreenPoint TargetPosition { get; } = targetPosition;
    public List<GazePointRecord> CollectedData { get; } = collectedData;
}

public partial class TestPointControl : UserControl
{
    private const double ActivateThresholdDeg = 10;
    private const double FixationThresholdDeg = 5;
    private const int FixationTimeThresholdMs = 500;
    private const int CompletionTimeThresholdMs = 1000;

    private static readonly Duration AnimationDuration = new(TimeSpan.FromMilliseconds(250));
    private readonly List<GazePointRecord> _collectedData = [];

    private TestPointState _currentStateField;

    private DateTime _fixationStartTime;
    private bool _inFixation;

    public TestPointControl(ScreenPoint position)
    {
        InitializeComponent();

        Position = position;
        Canvas.SetLeft(this, Position.LogicalX - Width / 2);
        Canvas.SetTop(this, Position.LogicalY - Height / 2);
        // Ellipse 无 CornerRadius，保留初始外观即可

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
            var old = _currentStateField;
            _currentStateField = value;

            if (value == TestPointState.Activated && old != TestPointState.Activated)
            {
                Activated?.Invoke(this, EventArgs.Empty);
            }
            UpdateVisualState();
        }
    }

    public event EventHandler<DataCollectionCompletedEventArgs>? DataCollectionCompleted;
    public event EventHandler? Activated;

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

        EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gazePoint);

        var distanceSquare = (Position - gazePoint.Calibrated).PhysicalLengthSquare();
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

        if (CurrentState is TestPointState.Fixation)
            _collectedData.Add(gazePoint);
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

    private void AnimateVisual(double targetSize, Color targetColor)
    {
        SolidColorBrush scb;
        if (VisualHost.Fill is SolidColorBrush existing && !existing.IsFrozen)
        {
            scb = existing;
        }
        else
        {
            scb = new SolidColorBrush(targetColor);
            VisualHost.Fill = scb;
        }

        var widthAnim = new DoubleAnimation(targetSize, AnimationDuration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        var heightAnim = new DoubleAnimation(targetSize, AnimationDuration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        var colorAnim = new ColorAnimation(targetColor, AnimationDuration)
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };

        VisualHost.BeginAnimation(WidthProperty, widthAnim);
        VisualHost.BeginAnimation(HeightProperty, heightAnim);
        scb.BeginAnimation(SolidColorBrush.ColorProperty, colorAnim);
    }

    private void ShowAsIdle()
    {
        AnimateVisual(32, Colors.Gray);
    }

    private void ShowAsActivated()
    {
        AnimateVisual(12, Colors.LightBlue);
    }

    private void ShowAsFixating()
    {
        AnimateVisual(12, Colors.Orange);
    }

    public void ResetToIdle()
    {
        _inFixation = false;
        CurrentState = TestPointState.Idle;
    }
}