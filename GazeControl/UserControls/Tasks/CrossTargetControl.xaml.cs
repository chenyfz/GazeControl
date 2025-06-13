using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GazeControl.UserControls.Tasks;

public partial class CrossTargetControl : UserControl
{
    public static readonly DependencyProperty LineThicknessProperty = DependencyProperty.Register(
        nameof(LineThickness), typeof(double), typeof(CrossTargetControl), new PropertyMetadata(2.0));

    public CrossTargetControl()
    {
        InitializeComponent();
        MouseLeftButtonDown += OnMouseLeftButtonDown;
    }

    public double LineThickness
    {
        get => (double)GetValue(LineThicknessProperty);
        set => SetValue(LineThicknessProperty, value);
    }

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
        if (distSq <= HitRadiusPx * HitRadiusPx) TargetClicked?.Invoke(this, center);
    }
}