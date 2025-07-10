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
    public double HitRadiusPx { get; set; } = 12;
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
            Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 1, Width = 2, Height = 2,
            IsHitTestVisible = false
        };

        var pxPerDeg = ScreenInfoManager.Instance.CurrentScreenInfo.LogicalPxPerDegree;

        const double stepDeg = 0.12;
        const double maxRadDeg = 0.5;
        var diamDegList = new List<double>();
        for (var rad = stepDeg;
             rad <= maxRadDeg + 1e-6;
             rad += stepDeg) diamDegList.Add(rad * 2);

        Brush[] colors = [Brushes.Red, Brushes.White];
        int[] regionScores = [8, 6, 4, 2];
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
        }

        VisualCanvas.Width = outerDiam;
        VisualCanvas.Height = outerDiam;

        Width = VisualCanvas.Width;
        Root.Width = VisualCanvas.Width;

        Canvas.SetLeft(this, Position.LogicalX - VisualCanvas.Width / 2);
        Canvas.SetTop(this, Position.LogicalY - VisualCanvas.Height / 2);

        var centerX = VisualCanvas.Width / 2;
        var centerY = VisualCanvas.Height / 2;

        for (var i = 0; i < _layers.Count; i++)
        {
            var layer = _layers[i];
            var rad = ringRadiiPx[i];
            Canvas.SetLeft(layer, centerX - rad);
            Canvas.SetTop(layer, centerY - rad);
        }

        Canvas.SetLeft(_centerDot, centerX - _centerDot.Width / 2);
        Canvas.SetTop(_centerDot, centerY - _centerDot.Height / 2);
        VisualCanvas.Children.Add(_centerDot);
    }
}