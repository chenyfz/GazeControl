using System.ComponentModel;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using GazeControl.Screen;
using GazeControl.UserControls.Tasks;
using GazeControl.Utils;
using Serilog;

namespace GazeControl.Windows.Tasks;

public partial class PrecisePointingTaskWindow : Window
{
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

    private readonly List<Point> _targetPositions = [];
    private int _currentSequenceIndex = -1;

    private CrossTargetControl? _currentTargetControl;

    private List<int> _displayOrder = [];
    private bool _isTaskFinished;

    private int _totalScore;
    private bool _waitingForNext;

    public PrecisePointingTaskWindow()
    {
        InitializeComponent();
        Closing += OnWindowClosing;

        _hitRadiusPx = ScreenInfoManager.Instance.CurrentScreenInfo.LogicalPxPerDegree * HitRadiusDeg;
        SetupCanvasElements();
        SetupTargetList();
        ShowNextTarget();
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        Log.ForContext("TotalScore", _totalScore)
            .ForContext("TotalTargets", _displayOrder.Count)
            .Information("[PointingTask] Task finished and window closing.");
    }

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
            var targetCtrl = new CrossTargetControl(sp)
            {
                HitRadiusPx = _hitRadiusPx,
                IsClickEnabled = true
            };
            targetCtrl.TargetClicked += OnTargetClicked;
            PointsCanvas.Children.Add(targetCtrl);

            _currentTargetControl = targetCtrl;

            Log.ForContext("TargetIndex", idx)
                .ForContext("TargetPosition", sp)
                .Information("[PointingTask] New target displayed");
        }
        else
        {
            _isTaskFinished = true;
            var message = "Task Complete.\n\nClick OK to exit.";
            MessageBox.Show(this, message, "Precise Pointing Task", MessageBoxButton.OK);
            Close();
        }
    }

    private void OnTargetClicked(object? sender, Point clickPosInControl)
    {
        if (_waitingForNext) return;
        if (_currentSequenceIndex < 0 || _currentSequenceIndex >= _displayOrder.Count) return;

        if (sender is not CrossTargetControl targetCtrl) return;

        var clickPos = targetCtrl.TranslatePoint(clickPosInControl, PointsCanvas);
        var targetPos = _targetPositions[_displayOrder[_currentSequenceIndex]];

        var score = CalculateScore(Math.Sqrt((clickPos.X - targetPos.X) * (clickPos.X - targetPos.X) +
                                             (clickPos.Y - targetPos.Y) * (clickPos.Y - targetPos.Y)));
        _totalScore += score;
        TotalScoreText.Text = $"Score: {_totalScore}";

        ShowFeedbackAndProceed(targetPos, clickPos, score);
    }


    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        if (!_isTaskFinished)
        {
            var confirm = MessageBox.Show("Please do not exit unless the researcher confirms", "Exit",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;
        }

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
        var outerRadiusPx = pxPerDeg * 0.5;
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
            _clickMarker.BeginAnimation(OpacityProperty, fadeOut);

            void CheckDone(object? o, EventArgs a)
            {
                pending--;
                if (pending == 0)
                {
                    _waitingForNext = false;
                    ShowNextTarget();
                }
            }
        };
        holdTimer.Start();
    }

    private static int CalculateScore(double distPx)
    {
        var degPerPx = ScreenInfoManager.Instance.CurrentScreenInfo.DegreePerLogicalPx;
        var distDeg = distPx * degPerPx;
        const double centerDeg = 0.05;
        const double ringStepDeg = 0.1;

        if (distDeg <= centerDeg) return 10;
        if (distDeg <= ringStepDeg) return 8;
        if (distDeg <= ringStepDeg * 2) return 6;
        if (distDeg <= ringStepDeg * 3) return 4;
        if (distDeg <= ringStepDeg * 4) return 2;
        return 0;
    }
}