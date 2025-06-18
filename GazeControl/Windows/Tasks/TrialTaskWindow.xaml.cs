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

namespace GazeControl.Windows.Tasks;

public partial class TrialTaskWindow : Window
{
    private const double HitRadiusDeg = 2.0;

    private static readonly string[] Emojis = ["😊", "👍", "🎉", "✨", "🌟", "💯"];
    private static readonly string[] Words = ["Great!", "Nice!", "Awesome!", "Perfect!"];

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

    private readonly TextBlock _feedback = new()
    {
        FontSize = 24,
        Foreground = Brushes.White,
        FontFamily = new FontFamily("Segoe UI Emoji"),
        Visibility = Visibility.Collapsed,
        Opacity = 0,
        IsHitTestVisible = false
    };

    private readonly double _hitRadiusPx;

    private readonly Canvas _overlayCanvas = new()
    {
        Background = Brushes.Transparent,
        IsHitTestVisible = false,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
        Width = SystemParameters.PrimaryScreenWidth,
        Height = SystemParameters.PrimaryScreenHeight
    };

    private readonly ExperimentProgress _progress;

    private readonly List<ScreenPoint> _targetPositions = [];
    private CrossTargetControl? _currentTargetControl;
    private int _currentTargetIndex = -1;

    public TrialTaskWindow(ExperimentCondition condition, ExperimentProgress progress)
    {
        InitializeComponent();
        _condition = condition;
        _progress = progress;
        _progress.BeginTask(condition, ExperimentProgress.SubTask.Trial);

        _hitRadiusPx = ScreenInfoManager.Instance.CurrentScreenInfo.LogicalPxPerDegree * HitRadiusDeg;

        RootGrid.Children.Add(_overlayCanvas);
        Panel.SetZIndex(_overlayCanvas, 99);

        _overlayCanvas.Children.Add(_clickMarker);
        _overlayCanvas.Children.Add(_feedback);

        Panel.SetZIndex(_clickMarker, 2);
        Panel.SetZIndex(_feedback, 3);

        ContentPanel.Width = SystemParameters.PrimaryScreenWidth * 0.65;

        UpdateInstructionContent();

        SetupTargetPositions();
        ShowNextTarget();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show("Please do not exit unless the researcher confirms", "Exit",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        _progress.EndTask(_condition, ExperimentProgress.SubTask.Trial);
        _condition.MarkTrialCompleted();
        Close();
    }

    // ---------------- Cross-target logic ----------------

    private void SetupTargetPositions()
    {
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;

        var centerY = (int)Math.Round(screenHeight * 0.65); // slightly lower than center

        // Three positions across the width: 35%, 50%, 65%
        var x1 = (int)Math.Round(screenWidth * 0.35);
        var x2 = (int)Math.Round(screenWidth * 0.5);
        var x3 = (int)Math.Round(screenWidth * 0.65);

        _targetPositions.Add(ScreenPoint.FromLogical(x1, centerY));
        _targetPositions.Add(ScreenPoint.FromLogical(x2, centerY));
        _targetPositions.Add(ScreenPoint.FromLogical(x3, centerY));
    }

    private void ShowNextTarget()
    {
        _currentTargetIndex = (_currentTargetIndex + 1) % _targetPositions.Count;

        if (_currentTargetControl != null)
        {
            _currentTargetControl.TargetClicked -= OnTargetClicked;
            PointsCanvas.Children.Remove(_currentTargetControl);
            _currentTargetControl = null;
        }

        var sp = _targetPositions[_currentTargetIndex];
        var targetCtrl = new CrossTargetControl(sp)
        {
            HitRadiusPx = _hitRadiusPx,
            IsClickEnabled = true
        };
        targetCtrl.TargetClicked += OnTargetClicked;
        PointsCanvas.Children.Add(targetCtrl);
        Panel.SetZIndex(targetCtrl, 1);

        _currentTargetControl = targetCtrl;
    }

    private void OnTargetClicked(object? sender, Point clickPosInControl)
    {
        if (sender is not CrossTargetControl targetCtrl) return;

        // ------------ visual feedback (marker + text) ------------

        var clickPos = targetCtrl.TranslatePoint(clickPosInControl, _overlayCanvas);
        Canvas.SetLeft(_clickMarker, clickPos.X - _clickMarker.Width / 2);
        Canvas.SetTop(_clickMarker, clickPos.Y - _clickMarker.Height / 2);
        _clickMarker.Visibility = Visibility.Visible;

        // Compute score based on distance to target center
        var targetCenter = targetCtrl.TranslatePoint(
            new Point(targetCtrl.ActualWidth / 2, targetCtrl.ActualHeight / 2), _overlayCanvas);
        var distPx = Math.Sqrt((clickPos.X - targetCenter.X) * (clickPos.X - targetCenter.X) +
                               (clickPos.Y - targetCenter.Y) * (clickPos.Y - targetCenter.Y));
        var score = CalculateScore(distPx);

        // Rebuild feedback content: +score + word + emoji
        var randIdx = RandomNumberGenerator.GetInt32(Words.Length);
        var randEmoji = RandomNumberGenerator.GetInt32(Emojis.Length);

        _feedback.Inlines.Clear();
        _feedback.Inlines.Add(new Run($"+{score} ") { Foreground = Brushes.Gold, FontWeight = FontWeights.Bold });
        _feedback.Inlines.Add(new Run($"{Words[randIdx]} ") { Foreground = Brushes.White });
        _feedback.Inlines.Add(new Run(Emojis[randEmoji]) { Foreground = Brushes.White });

        // Position feedback below target center
        _feedback.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var fbWidth = _feedback.DesiredSize.Width;
        var offsetY = _hitRadiusPx + 12;
        Canvas.SetLeft(_feedback, targetCenter.X - fbWidth / 2);
        Canvas.SetTop(_feedback, targetCenter.Y + offsetY);
        _feedback.Visibility = Visibility.Visible;

        // Fade-in
        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.2));
        _clickMarker.BeginAnimation(OpacityProperty, fadeIn);
        _feedback.BeginAnimation(OpacityProperty, fadeIn);

        // Hold 1.5s then fade-out like PrecisePointing
        var holdTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        holdTimer.Tick += (_, _) =>
        {
            holdTimer.Stop();

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.2));

            var pending = 2;
            fadeOut.Completed += CheckDone;
            _clickMarker.BeginAnimation(OpacityProperty, fadeOut);
            var fadeOutFb = fadeOut.Clone();
            fadeOutFb.Completed += CheckDone;
            _feedback.BeginAnimation(OpacityProperty, fadeOutFb);
            return;

            void CheckDone(object? s, EventArgs e)
            {
                if (--pending != 0) return;
                _feedback.Visibility = Visibility.Collapsed;
                _clickMarker.Visibility = Visibility.Collapsed;
                ShowNextTarget();
            }
        };
        holdTimer.Start();

        // Disable current control immediately to prevent multiple clicks
        targetCtrl.IsClickEnabled = false;
    }

    private static int CalculateScore(double distPx)
    {
        var degPerPx = ScreenInfoManager.Instance.CurrentScreenInfo.DegreePerLogicalPx;
        var distDeg = distPx * degPerPx;
        const double centerDeg = 0.1;
        const double ringStepDeg = 0.5; // Matches CrossTargetControl

        if (distDeg <= centerDeg) return 10;
        if (distDeg <= ringStepDeg) return 8;
        if (distDeg <= ringStepDeg * 2) return 6;
        if (distDeg <= ringStepDeg * 3) return 4;
        if (distDeg <= ringStepDeg * 4) return 2;
        return 0;
    }

    private void UpdateInstructionContent()
    {
        var text = _condition.ControllerName switch
        {
            ControllerEnum.ZoomCenter =>
                "Hold the Space bar to magnify the content you are gazing at in the center area. " +
                "Gaze at the same target again and release Space to select it. " +
                "If you keep fixating on the target while holding Space you can magnify once more, up to two levels.\n" +
                "Look at the surrounding dark shaded area to cancel the magnification and the operation.",
            ControllerEnum.ZoomPad =>
                "Hold the Space bar to spawn a control pad at the gaze location. " +
                "Look at one of the arrows to move the pad; release Space to click the point in the pad's center crosshair.\n" +
                "Look at the surrounding dark shaded area to cancel the magnification and the operation.",
            ControllerEnum.ZoomPursuit =>
                "First gaze at the target location. Then hold the Space bar to magnify the region around your current gaze. " +
                "Keep gazing at the target; the pointer will converge on it. Release Space to select it. " +
                "If you keep fixating on the target while holding Space you can magnify once more, up to two levels.\n" +
                "Look at the surrounding dark shaded area to cancel the magnification and the operation.",
            _ => "Follow the instructions shown here to perform the trial."
        };

        InstructionText.Text = text;
    }
}