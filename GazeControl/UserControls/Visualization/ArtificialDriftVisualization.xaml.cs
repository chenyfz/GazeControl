using System;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.SystemHelpers;
using GazeControl.Utils;
using GazeControl.Windows;

namespace GazeControl.UserControls.Visualization;

public partial class ArtificialDriftVisualization : ArrowVisualizationBase
{
    public ArtificialDriftVisualization()
    {
        InitializeComponent();
        ArtificialDriftVisualizationEvent.UpdateVisualization += GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown += OnModifiedKeyDown;
        GenerateAndDrawArrows();
    }

    protected override int ArrowGridCols { get; } = 32;
    protected override int ArrowGridRows { get; } = 18;
    protected override Canvas VisualizationCanvas => ArrowCanvas;

    public override void Dispose()
    {
        ArtificialDriftVisualizationEvent.UpdateVisualization -= GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown -= OnModifiedKeyDown;
    }

    private void OnModifiedKeyDown(int vkCode)
    {
        if (vkCode != KeyConsts.D) return;
        IsShow = !IsShow;
        Console.WriteLine("[Artificial Drift Visualization]: Show is set to " + IsShow);

        if (IsShow) GenerateAndDrawArrows();
        else Clear();
    }

    private void GenerateAndDrawArrows()
    {
        if (!IsShow || DeviceManager.Instance.EyeTrackingProvider is not ArtificiallyDriftedProvider driftedProvider)
        {
            Clear();
            return;
        }

        Arrows.Clear();

        var w = VisualizationCanvas.ActualWidth;
        var h = VisualizationCanvas.ActualHeight;
        if (w <= 0 || h <= 0) return;

        for (var y = 0; y < ArrowGridRows; y++)
        for (var x = 0; x < ArrowGridCols; x++)
        {
            var fx = (int)((x + 0.5) / ArrowGridCols * w);
            var fy = (int)((y + 0.5) / ArrowGridRows * h);
            var originalPoint = ScreenPoint.FromLogical(fx, fy);
            var distortedPoint = driftedProvider.ApplyDistortion(originalPoint);

            Arrows.Add(new Arrow
            {
                From = new Point(originalPoint.LogicalX, originalPoint.LogicalY),
                To = new Point(distortedPoint.LogicalX, distortedPoint.LogicalY)
            });
        }
        
        DrawAllArrows(Brushes.Red, 9);
    }
}