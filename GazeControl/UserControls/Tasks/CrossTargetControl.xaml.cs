using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using GazeControl.Screen;

namespace GazeControl.UserControls.Tasks;

public partial class CrossTargetControl : UserControl
{
    public static readonly DependencyProperty LineThicknessProperty = DependencyProperty.Register(
        nameof(LineThickness), typeof(double), typeof(CrossTargetControl), new PropertyMetadata(2.0));

    private readonly List<Ellipse> _layers = [];

    private Ellipse _centerDot = null!;

    public CrossTargetControl(ScreenPoint position)
    {
        InitializeComponent();
        Position = position;
        CreateBullseyeVisuals();
        MouseLeftButtonDown += OnMouseLeftButtonDown;
    }

    public double LineThickness
    {
        get => (double)GetValue(LineThicknessProperty);
        set => SetValue(LineThicknessProperty, value);
    }

    public ScreenPoint Position { get; }
    public double HitRadiusPx { get; set; } = 25;
    public bool IsClickEnabled { get; set; } = true;
    public event EventHandler<Point>? TargetClicked;

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsClickEnabled) return;
        var clickPos = e.GetPosition(this);
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var distSq = (clickPos.X - center.X) * (clickPos.X - center.X) +
                     (clickPos.Y - center.Y) * (clickPos.Y - center.Y);
        if (distSq <= HitRadiusPx * HitRadiusPx) TargetClicked?.Invoke(this, clickPos);
    }

    private void CreateBullseyeVisuals()
    {
        _centerDot = new Ellipse
        {
            Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 1, Width = 6, Height = 6,
            IsHitTestVisible = false
        };

        var pxPerDeg = ScreenInfoManager.Instance.CurrentScreenInfo.LogicalPxPerDegree;

        // Generate diameters with a step of 0.5° visual angle, stop at 4° (radius 2°)
        const double stepDeg = 0.5;
        const double maxRadDeg = 2.0; // outermost radius
        var diamDegList = new List<double>();
        for (var rad = stepDeg;
             rad <= maxRadDeg + 1e-6;
             rad += stepDeg) diamDegList.Add(rad * 2);

        Brush[] colors = [Brushes.Red, Brushes.White];
        int[] regionScores = [8, 6, 4, 2];
        var scoreLabels = new List<TextBlock>();
        var ringRadiiPx = new List<double>();

        double outerDiam = 0;
        for (var i = 0; i < diamDegList.Count; i++)
        {
            var d = diamDegList[i];
            var diamPx = d * pxPerDeg;
            outerDiam = Math.Max(outerDiam, diamPx);
            var layer = new Ellipse
            {
                Fill = colors[i % colors.Length],
                Stroke = Brushes.Black,
                StrokeThickness = 1,
                Width = diamPx,
                Height = diamPx,
                IsHitTestVisible = false
            };
            _layers.Add(layer);
            ringRadiiPx.Add(diamPx / 2);
            VisualCanvas.Children.Insert(0, layer);

            // ----- score label -----
            if (i >= regionScores.Length) continue;
            var label = new TextBlock
            {
                Text = regionScores[i].ToString(),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.Black,
                IsHitTestVisible = false
            };

            // Position label to the right of this ring (common horizontal line)
            var centerPx = outerDiam / 2;
            var radPx = diamPx / 2;
            const double offset = 6; // pixels outside ring
            Canvas.SetLeft(label, centerPx + radPx + offset);
            Canvas.SetTop(label, 0); // temporary, adjust later
            scoreLabels.Add(label);
            VisualCanvas.Children.Add(label);
        }

        // ---- compute final canvas size with margins for labels ----
        // Base distance from a ring edge to its label
        const double labelOffsetPx = 12;
        // One step (0.5°) in pixels, used to fine-tune label x-offsets
        var stepPx = pxPerDeg * 0.5;

        // Estimate label widths (assume 2-char max like "10") -> measure actual later
        const double labelExtraMargin = 20; // extra padding beyond label width

        VisualCanvas.Width = outerDiam + labelOffsetPx + labelExtraMargin + labelOffsetPx + labelExtraMargin;
        VisualCanvas.Height = outerDiam;

        Width = VisualCanvas.Width;
        Root.Width = VisualCanvas.Width;

        // Align whole control so bullseye center matches ScreenPoint
        Canvas.SetLeft(this, Position.LogicalX - VisualCanvas.Width / 2);
        Canvas.SetTop(this, Position.LogicalY - VisualCanvas.Height / 2);

        // Recompute center coordinates inside canvas
        var centerX = VisualCanvas.Width / 2;
        var centerY = VisualCanvas.Height / 2;

        for (var i = 0; i < _layers.Count; i++)
        {
            var layer = _layers[i];
            var rad = ringRadiiPx[i];
            Canvas.SetLeft(layer, centerX - rad);
            Canvas.SetTop(layer, centerY - rad);
        }

        // Center-dot score label (10) to the left of the dot, sharing same Y
        var centerLabel = new TextBlock
        {
            Text = "10",
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.Black,
            IsHitTestVisible = false
        };
        centerLabel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var label10Width = centerLabel.DesiredSize.Width;
        Canvas.SetLeft(centerLabel, centerX - _centerDot.Width / 2 - 2 - label10Width);
        Canvas.SetTop(centerLabel, centerY - centerLabel.FontSize * 0.6);
        VisualCanvas.Children.Add(centerLabel);

        Canvas.SetLeft(_centerDot, centerX - _centerDot.Width / 2);
        Canvas.SetTop(_centerDot, centerY - _centerDot.Height / 2);
        VisualCanvas.Children.Add(_centerDot);

        // ---------------- adjust all label Y positions to align horizontally ----------------
        var commonY = centerY - centerLabel.FontSize * 0.6;
        foreach (var lbl in scoreLabels) Canvas.SetTop(lbl, commonY);
        Canvas.SetTop(centerLabel, commonY);

        for (var i = 0; i < scoreLabels.Count; i++)
        {
            var lbl = scoreLabels[i];
            var rad = ringRadiiPx[i];
            Canvas.SetLeft(lbl, centerX + rad - stepPx + labelOffsetPx);
            Canvas.SetTop(lbl, commonY);
        }
    }
}