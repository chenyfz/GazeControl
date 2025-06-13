using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using GazeControl.Screen;

namespace GazeControl.Windows.Tasks;

public partial class FastPointingTaskWindow : Window
{
    private const double LineThickness = 1;
    private const double HitRadiusPx = 60;

    private static readonly string[] Emojis = ["😊", "👍", "🎉", "✨", "🌟", "💯", "🔥"];
    private static readonly string[] Words = ["Great!", "Perfect!", "Nice!", "Excellent!", "Awesome!"];

    private readonly Ellipse _clickMarker = new()
        { Width = 8, Height = 8, Stroke = Brushes.White, StrokeThickness = 2, Opacity = 0, IsHitTestVisible = false };

    private readonly ExperimentCondition _condition;

    private readonly TextBlock _feedback = new()
    {
        Text = "✓",
        FontSize = 24,
        Foreground = Brushes.White,
        FontFamily = new FontFamily("Segoe UI Emoji"),
        Visibility = Visibility.Collapsed,
        Opacity = 0
    };

    private readonly Line _hLine = new();
    private readonly ExperimentProgress _progress;
    private readonly Ellipse _targetDot = new();

    private readonly List<Point> _targetPositions = [];
    private readonly Line _vLine = new();
    private int _currentSequenceIndex = -1;
    private List<int> _displayOrder = [];
    private bool _waitingForNext;

    public FastPointingTaskWindow(ExperimentCondition condition, ExperimentProgress progress)
    {
        InitializeComponent();
        _condition = condition;
        _progress = progress;

        _progress.BeginTask(condition, ExperimentProgress.SubTask.FastPointing);

        SetupCanvasElements();
        SetupTargetList();
        ShowNextTarget();
    }

    public event EventHandler<PointTargetClickedEventArgs>? PointTargetClicked;

    private void SetupCanvasElements()
    {
        // configure lines
        _hLine.Stroke = Brushes.Yellow;
        _hLine.StrokeThickness = LineThickness;
        _vLine.Stroke = Brushes.Yellow;
        _vLine.StrokeThickness = LineThickness;

        var diameterPx = ScreenInfoManager.Instance.CurrentScreenInfo.LogicalPxPerDegree * 0.5;
        _targetDot.Width = diameterPx;
        _targetDot.Height = diameterPx;
        _targetDot.Fill = Brushes.White;
        _targetDot.IsHitTestVisible = false;

        PointsCanvas.Children.Clear();
        _hLine.IsHitTestVisible = false;
        _vLine.IsHitTestVisible = false;
        PointsCanvas.Children.Add(_hLine);
        PointsCanvas.Children.Add(_vLine);
        PointsCanvas.Children.Add(_targetDot);
        PointsCanvas.Children.Add(_feedback);
        PointsCanvas.Children.Add(_clickMarker);

        // register click handler
        PointsCanvas.MouseLeftButtonDown += OnCanvasClick;
    }

    private void SetupTargetList()
    {
        _targetPositions.Clear();

        var baseTargets = GenerateCrossTargets();
        _targetPositions.AddRange(baseTargets);

        // second round offset by (20,20)
        var offsetTargets = baseTargets.Select(p => new Point(p.X + 20, p.Y + 20));
        _targetPositions.AddRange(offsetTargets);

        _displayOrder = Enumerable.Range(0, _targetPositions.Count).ToList();
    }

    private void ShowNextTarget()
    {
        _currentSequenceIndex++;
        if (_currentSequenceIndex < _displayOrder.Count)
        {
            var idx = _displayOrder[_currentSequenceIndex];
            MoveCrossTo(_targetPositions[idx]);
        }
        else
        {
            CloseButton.Content = "Done";
        }
    }

    private void OnCanvasClick(object? sender, MouseButtonEventArgs e)
    {
        if (_waitingForNext) return;
        if (_currentSequenceIndex < 0 || _currentSequenceIndex >= _displayOrder.Count) return;
        var targetPos = _targetPositions[_displayOrder[_currentSequenceIndex]];

        var clickPos = e.GetPosition(PointsCanvas);
        var radius = _targetDot.Width / 2; // precise hit: must enter the dot
        var distSq = (clickPos.X - targetPos.X) * (clickPos.X - targetPos.X) +
                     (clickPos.Y - targetPos.Y) * (clickPos.Y - targetPos.Y);
        if (distSq > radius * radius) return; // miss

        var overallIndex = _displayOrder[_currentSequenceIndex];

        PointTargetClicked?.Invoke(this,
            new PointTargetClickedEventArgs(overallIndex, _currentSequenceIndex, null!, targetPos, DateTime.UtcNow));

        ShowFeedbackAndProceed(targetPos, clickPos);
    }

    private void MoveCrossTo(Point pos)
    {
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;

        _hLine.X1 = 0;
        _hLine.Y1 = pos.Y;
        _hLine.X2 = screenWidth;
        _hLine.Y2 = pos.Y;

        _vLine.X1 = pos.X;
        _vLine.Y1 = 0;
        _vLine.X2 = pos.X;
        _vLine.Y2 = screenHeight;

        // center the target dot
        Canvas.SetLeft(_targetDot, pos.X - _targetDot.Width / 2);
        Canvas.SetTop(_targetDot, pos.Y - _targetDot.Height / 2);
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        _progress.EndTask(_condition, ExperimentProgress.SubTask.FastPointing);
        _condition.MarkTask2Completed();
        Close();
    }

    private static List<Point> GenerateCrossTargets()
    {
        const int xCount = 4;
        const int yCount = 3;
        const double marginPercentage = 0.10;

        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;

        var stepX = (1 - marginPercentage * 2) / xCount;
        var stepY = (1 - marginPercentage * 2) / yCount;

        var gridPoints = new List<Point>();
        for (var y = 0; y < yCount; y++)
        for (var x = 0; x < xCount; x++)
        {
            var px = marginPercentage + stepX / 2 + x * stepX;
            var py = marginPercentage + stepY / 2 + y * stepY;
            gridPoints.Add(new Point(px * screenWidth, py * screenHeight));
        }

        var total = gridPoints.Count; // 12
        const int step = 5;
        var order = new List<int>();
        var index = 0;
        for (var i = 0; i < total; i++)
        {
            order.Add(index);
            index = (index + step) % total;
        }

        return order.Select(idx => gridPoints[idx]).ToList();
    }

    private void ShowFeedbackAndProceed(Point targetPos, Point clickPos)
    {
        _waitingForNext = true;
        var rand = RandomNumberGenerator.GetInt32(Emojis.Length);
        var rand2 = RandomNumberGenerator.GetInt32(Words.Length);
        _feedback.Text = $"{Emojis[rand]}  {Words[rand2]}";

        var offsetX = 20;
        var offsetY = -40;
        Canvas.SetLeft(_feedback, targetPos.X + offsetX);
        Canvas.SetTop(_feedback, targetPos.Y + offsetY);

        Canvas.SetLeft(_clickMarker, clickPos.X - _clickMarker.Width / 2);
        Canvas.SetTop(_clickMarker, clickPos.Y - _clickMarker.Height / 2);

        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2));
        _feedback.Visibility = Visibility.Visible;
        _clickMarker.Visibility = Visibility.Visible;
        _feedback.BeginAnimation(OpacityProperty, fadeIn);
        _clickMarker.BeginAnimation(OpacityProperty, fadeIn);

        var holdTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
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
                _progress.EndTask(_condition, ExperimentProgress.SubTask.FastPointing);
                _condition.MarkTask2Completed();
                Close();
            }
        };
        holdTimer.Start();
    }
}