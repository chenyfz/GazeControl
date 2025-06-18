using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.SystemHelpers;
using GazeControl.Utils;
using GazeControl.Windows;

namespace GazeControl.UserControls.Visualization;

public partial class AppliedBiasVisualization : ArrowVisualizationBase
{
    public AppliedBiasVisualization()
    {
        InitializeComponent();
        ScaledResidualVisualizationEvent.UpdateVisualization += GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown += OnModifiedKeyDown;
        GenerateAndDrawArrows();
    }

    protected override int ArrowGridCols { get; } = 32;
    protected override int ArrowGridRows { get; } = 18;
    protected override Canvas VisualizationCanvas => ArrowCanvas;

    public override void Dispose()
    {
        ScaledResidualVisualizationEvent.UpdateVisualization -= GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown -= OnModifiedKeyDown;
    }

    private void OnModifiedKeyDown(int vkCode)
    {
        if (vkCode != KeyConsts.B) return; // toggle with B key
        IsShow = !IsShow;
        Console.WriteLine("[Applied Bias Visualization]: Show is set to " + IsShow);

        if (IsShow) GenerateAndDrawArrows();
        else Clear();
    }

    private void GenerateAndDrawArrows()
    {
        if (!IsShow || DeviceManager.Instance.EyeTrackingProvider is not ScaledResidualEyeTrackingProvider provider)
        {
            Clear();
            return;
        }

        Arrows.Clear();

        var w = VisualizationCanvas.ActualWidth;
        var h = VisualizationCanvas.ActualHeight;
        if (w <= 0 || h <= 0) return;

        var k = provider.ScaleFactor;
        var factor = 1 - k;
        for (var y = 0; y < ArrowGridRows; y++)
        for (var x = 0; x < ArrowGridCols; x++)
        {
            var fx = (int)((x + 0.5) / ArrowGridCols * w);
            var fy = (int)((y + 0.5) / ArrowGridRows * h);
            var rawPt = ScreenPoint.FromLogical(fx, fy);
            var residual = provider.GetResidual(rawPt);
            var offset = residual * (float)factor;
            var corrected = rawPt - offset;

            Arrows.Add(new Arrow
            {
                From = new Point(rawPt.LogicalX, rawPt.LogicalY),
                To = new Point(corrected.LogicalX, corrected.LogicalY)
            });
        }

        DrawAllArrows(Brushes.Orange, 2);
    }
}