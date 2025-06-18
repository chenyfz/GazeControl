using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using GazeControl.Controller;
using GazeControl.Controller.ZoomPad;
using GazeControl.Screen;
using GazeControl.UserControls.Tasks;
using GazeControl.Utils;
using Serilog;
using Serilog.Context;

namespace GazeControl.Windows.Tasks;

public class PointTargetClickedEventArgs(
    int overallIndex,
    int sequenceOrder,
    Point position,
    DateTime timestamp)
    : EventArgs
{
    public int ClickedPointOverallIndex { get; } = overallIndex;
    public int ClickedPointSequenceOrder { get; } = sequenceOrder;
    public Point Position { get; } = position;
    public DateTime Timestamp { get; } = timestamp;
}

public partial class PrecisePointingTaskWindow : Window
{
    private const double LineThickness = 1;
    private const double HitRadiusDeg = 2.0; // Score 2 boundary

    private static readonly string[] Emojis = ["😊", "👍", "🎉", "✨", "🌟", "💯", "🔥"];
    private static readonly string[] Words = ["Great!", "Perfect!", "Nice!", "Excellent!", "Awesome!"];

    private readonly Ellipse _clickMarker = new()
    {
        Width = 12,
        Height = 12,
        Fill = Brushes.Transparent,
        Stroke = Brushes.Black,
        StrokeThickness = 3,
        Opacity = 0,
        IsHitTestVisible = false
    };

    private readonly ExperimentCondition _condition;

    // ---- controller interaction ----
    private readonly IGazeController? _controller;

    private readonly TextBlock _feedback = new()
    {
        Text = "✓",
        FontSize = 24,
        Foreground = Brushes.White,
        FontFamily = new FontFamily("Segoe UI Emoji"),
        Visibility = Visibility.Collapsed,
        Opacity = 0
    };

    private readonly double _hitRadiusPx;

    private readonly Line _hLine = new();
    private readonly IDisposable _logContext;
    private readonly ExperimentProgress _progress;

    private readonly List<Point> _targetPositions = [];
    private readonly Line _vLine = new();
    private int _currentSequenceIndex = -1;

    private CrossTargetControl? _currentTargetControl;

    private ScreenPoint? _currentTargetSp;
    private List<int> _displayOrder = [];
    private bool _magnifyPhase;
    private bool _pressing;

    private int _totalScore;
    private bool _waitingForNext;

    public PrecisePointingTaskWindow(ExperimentCondition condition, ExperimentProgress progress)
    {
        InitializeComponent();
        _condition = condition;
        _progress = progress;

        _logContext = LogContext.PushProperty("ExperimentCondition", _condition.ControllerName.ToString());
        _progress.BeginTask(condition, ExperimentProgress.SubTask.PrecisePointing);

        _controller = DeviceManager.Instance.CurrentController;
        if (_controller != null) _controller.EventOccurred += OnControllerEvent;

        _hitRadiusPx = ScreenInfoManager.Instance.CurrentScreenInfo.LogicalPxPerDegree * HitRadiusDeg;
        SetupCanvasElements();
        SetupTargetList();
        ShowNextTarget();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (_controller != null) _controller.EventOccurred -= OnControllerEvent;

        _logContext.Dispose();
    }

    public event EventHandler<PointTargetClickedEventArgs>? PointTargetClicked;

    private void SetupCanvasElements()
    {
        PointsCanvas.Children.Clear();
        PointsCanvas.Children.Add(_feedback);
        PointsCanvas.Children.Add(_clickMarker);

        Panel.SetZIndex(_feedback, 2);
        Panel.SetZIndex(_clickMarker, 3);
    }

    private void SetupTargetList()
    {
        _targetPositions.Clear();
        foreach (var sp in TaskPointLayout.Points) _targetPositions.Add(new Point(sp.LogicalX, sp.LogicalY));

        var total = _targetPositions.Count;
        const int step = 7;
        var order = new List<int>(total);
        var idx = 0;
        for (var i = 0; i < total; i++)
        {
            order.Add(idx);
            idx = (idx + step) % total;
        }

        _displayOrder = order;
    }

    private void ShowNextTarget()
    {
        _currentSequenceIndex++;
        if (_currentSequenceIndex < _displayOrder.Count)
        {
            var idx = _displayOrder[_currentSequenceIndex];

            if (_currentTargetControl != null)
            {
                _currentTargetControl.TargetClicked -= OnTargetClicked;
                PointsCanvas.Children.Remove(_currentTargetControl);
            }

            var sp = TaskPointLayout.Points[idx];
            _currentTargetSp = sp;
            var targetCtrl = new CrossTargetControl(sp)
            {
                HitRadiusPx = _hitRadiusPx,
                IsClickEnabled = true
            };
            targetCtrl.TargetClicked += OnTargetClicked;
            PointsCanvas.Children.Add(targetCtrl);

            _currentTargetControl = targetCtrl;
        }
        else
        {
            CloseButton.Content = "Done";
        }
    }

    private void OnTargetClicked(object? sender, Point clickPosInControl)
    {
        if (_waitingForNext) return;
        if (_currentSequenceIndex < 0 || _currentSequenceIndex >= _displayOrder.Count) return;

        if (sender is not CrossTargetControl targetCtrl) return;

        var clickPos = targetCtrl.TranslatePoint(clickPosInControl, PointsCanvas);
        var targetPos = _targetPositions[_displayOrder[_currentSequenceIndex]];

        var overallIndex = _displayOrder[_currentSequenceIndex];

        PointTargetClicked?.Invoke(this,
            new PointTargetClickedEventArgs(overallIndex, _currentSequenceIndex, targetPos, DateTime.UtcNow));

        var score = CalculateScore(Math.Sqrt((clickPos.X - targetPos.X) * (clickPos.X - targetPos.X) +
                                             (clickPos.Y - targetPos.Y) * (clickPos.Y - targetPos.Y)));
        _totalScore += score;
        TotalScoreText.Text = $"Score: {_totalScore}";

        ShowFeedbackAndProceed(targetPos, clickPos, score);
    }


    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show("Please do not exit unless the researcher confirms", "Exit",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        _progress.EndTask(_condition, ExperimentProgress.SubTask.PrecisePointing);
        _condition.MarkTask1Completed();
        Close();
    }

    private void ShowFeedbackAndProceed(Point targetPos, Point clickPos, int score)
    {
        _waitingForNext = true;
        var rand = RandomNumberGenerator.GetInt32(Emojis.Length);
        var rand2 = RandomNumberGenerator.GetInt32(Words.Length);

        _feedback.Inlines.Clear();
        _feedback.Inlines.Add(new Run($"+{score} ") { Foreground = Brushes.Gold, FontWeight = FontWeights.Bold });
        _feedback.Inlines.Add(new Run($"{Words[rand2]} ") { Foreground = Brushes.White });
        _feedback.Inlines.Add(new Run(Emojis[rand]) { Foreground = Brushes.White });

        var pxPerDeg = ScreenInfoManager.Instance.CurrentScreenInfo.LogicalPxPerDegree;
        var outerRadiusPx = pxPerDeg * 2.0;
        var margin = 8.0;

        _feedback.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var fbWidth = _feedback.DesiredSize.Width;
        var fbHeight = _feedback.DesiredSize.Height;

        var offsetX = -fbWidth / 2 + 8; // center horizontally
        var offsetY = outerRadiusPx + margin; // below outer ring

        Canvas.SetLeft(_feedback, targetPos.X + offsetX);
        Canvas.SetTop(_feedback, targetPos.Y + offsetY);

        Canvas.SetLeft(_clickMarker, clickPos.X - _clickMarker.Width / 2);
        Canvas.SetTop(_clickMarker, clickPos.Y - _clickMarker.Height / 2);

        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2));
        _feedback.Visibility = Visibility.Visible;
        _clickMarker.Visibility = Visibility.Visible;
        _feedback.BeginAnimation(OpacityProperty, fadeIn);
        _clickMarker.BeginAnimation(OpacityProperty, fadeIn);

        var holdTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        holdTimer.Tick += (_, _) =>
        {
            holdTimer.Stop();

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.2));

            var pending = 2;

            fadeOut.Completed += CheckDone;
            _feedback.BeginAnimation(OpacityProperty, fadeOut);
            var fadeOutMarker = fadeOut.Clone();
            fadeOutMarker.Completed += CheckDone;
            _clickMarker.BeginAnimation(OpacityProperty, fadeOutMarker);
            return;

            void CheckDone(object? s, EventArgs e)
            {
                if (--pending != 0) return;
                _feedback.Visibility = Visibility.Collapsed;
                _clickMarker.Visibility = Visibility.Collapsed;
                _waitingForNext = false;
                ShowNextTarget();

                if (_currentSequenceIndex < _displayOrder.Count) return;
                MessageBox.Show("All targets completed!", "Completed", MessageBoxButton.OK,
                    MessageBoxImage.Information);
                _progress.EndTask(_condition, ExperimentProgress.SubTask.PrecisePointing);
                _condition.MarkTask1Completed();
                Close();
            }
        };
        holdTimer.Start();
    }

    private static int CalculateScore(double distPx)
    {
        var degPerPx = ScreenInfoManager.Instance.CurrentScreenInfo.DegreePerLogicalPx;
        var distDeg = distPx * degPerPx;
        const double centerDeg = 0.1;
        const double ringStepDeg = 0.5;

        if (distDeg <= centerDeg) return 10;
        if (distDeg <= ringStepDeg) return 8;
        if (distDeg <= ringStepDeg * 2) return 6;
        if (distDeg <= ringStepDeg * 3) return 4;
        if (distDeg <= ringStepDeg * 4) return 2;
        return 0;
    }

    private void OnControllerEvent(object? sender, ControllerEvent evt)
    {
        switch (evt.Kind)
        {
            case ControllerEventKind.PressBegin:
                _pressing = true;
                _magnifyPhase = false;
                LogPressEvent("PressBegin", evt);
                break;

            case ControllerEventKind.GazeStreaming when _pressing:
                LogFrame(evt);
                break;

            case ControllerEventKind.MagnifyBegin when _pressing:
                // Skip pre-magnify snapshot for ZoomPad (single-stage)
                if (_controller is not ZoomPadController) LogPreMagnify(evt);
                _magnifyPhase = true;
                break;

            case ControllerEventKind.PressEnd or ControllerEventKind.MagnifyEnd or ControllerEventKind.Click:
                if (_pressing)
                {
                    LogOperationEnd(evt);
                    _pressing = false;
                    _magnifyPhase = false;
                }

                break;
        }
    }

    private void LogPressEvent(string tag, ControllerEvent evt)
    {
        if (_currentTargetSp == null) return;
        Log.Information("{@PressEvt}", new
        {
            Type = "PointingTaskEvent",
            Tag = tag,
            Target = _currentTargetSp,
            evt.Timestamp
        });
    }

    private void LogFrame(ControllerEvent evt)
    {
        if (_currentTargetSp == null || evt.GazeSample == null) return;

        var predicted = evt.RefPoint ?? evt.ActionPoint ?? evt.GazePoint;
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        double? errDeg = null;
        if (predicted != null)
            errDeg = Math.Sqrt((predicted - _currentTargetSp).PhysicalLengthSquare()) * screenInfo.DegreePerPhysicalPx;

        Log.Information("{@Frame}", new
        {
            Type = "PointingTaskFrame",
            Target = _currentTargetSp,
            Gaze = evt.GazePoint,
            Predicted = predicted,
            ErrorDeg = errDeg,
            evt.Magnification,
            Sample = evt.GazeSample
        });
    }

    private void LogPreMagnify(ControllerEvent evt)
    {
        if (_currentTargetSp == null) return;
        var predicted = evt.RefPoint ?? evt.ActionPoint ?? evt.GazePoint;
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        var errDeg = predicted != null
            ? Math.Sqrt((predicted - _currentTargetSp).PhysicalLengthSquare()) *
              screenInfo.DegreePerPhysicalPx
            : (double?)null;

        Log.Information("{@PreMag}", new
        {
            Type = "PreMagnifySnapshot",
            Target = _currentTargetSp,
            Predicted = predicted,
            ErrorDeg = errDeg,
            evt.Magnification
        });
    }

    private void LogOperationEnd(ControllerEvent evt)
    {
        if (_currentTargetSp == null) return;
        var finalPos = evt.ActionPoint ?? evt.RefPoint ?? evt.GazePoint;
        Log.Information("{@EndEvt}", new
        {
            Type = "PointingTaskEnd",
            Target = _currentTargetSp,
            FinalPos = finalPos,
            evt.Magnification
        });
    }
}