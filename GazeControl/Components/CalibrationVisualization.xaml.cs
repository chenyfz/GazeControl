using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Utils;

namespace GazeControl.Components;

public struct Point (int x, int y)
{
    public readonly int X = x;
    public readonly int Y = y;
}

public struct Arrow
{
    public Point From { get; set; }
    public Point To { get; set; }
}

public partial class CalibrationVisualization : UserControl, IDisposable
{
    private readonly List<Arrow> _arrows = [];
    
    public int ArrowGridCols { get; set; } = 32;
    public int ArrowGridRows { get; set; } = 18;
            
    public const double HEAD_SIZE = 8;
    public const double STROKE = 2;

    private bool _isShow;
    
    public CalibrationVisualization()
    {
        InitializeComponent();
        App.UpdateCalibrationVisualization += GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown += OnModifiedKeyDown;
        GenerateAndDrawArrows();
    }
    
    public void Dispose()
    {
        App.UpdateCalibrationVisualization -= GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown -= OnModifiedKeyDown;
    }

    private void OnModifiedKeyDown(int vkCode)
    {
        if (vkCode != KeyConsts.V) return;
        Console.WriteLine("test");
        _isShow = !_isShow;
        if (_isShow) DrawAllArrows();
        else Clear();
    }
    
    private void GenerateAndDrawArrows()
    {
        if (!_isShow) return;

        _arrows.Clear();

        var w = ArrowCanvas.ActualWidth;
        var h = ArrowCanvas.ActualHeight;
        if (w <= 0 || h <= 0) return;

        for (var y = 0; y < ArrowGridRows; y++)
            for (var x = 0; x < ArrowGridCols; x++)
            {
                var fx = (int)((x + 0.5) / ArrowGridCols * w);
                var fy = (int)((y + 0.5) / ArrowGridRows * h);

                var calibrated = EyeTrackingDataSource.Instance.Calibrator.GetCalibratedGaze(
                    EyeTrackingDataUtils.GenerateByLogicalPixels(fx, fy)
                );
                _arrows.Add(new Arrow
                {
                    From = new Point(fx, fy),
                    To = new Point(calibrated.LogicalX, calibrated.LogicalY)
                });
            }

        DrawAllArrows();
    }
    
    private void DrawAllArrows()
    {
        var canvas = ArrowCanvas;
        canvas.Children.Clear();
        var brush = Brushes.Green;

        foreach (var arrow in _arrows)
        {
            var lengthSquared = Math.Pow(arrow.From.X - arrow.To.X, 2) + Math.Pow(arrow.From.Y - arrow.To.Y, 2);
            
            if (lengthSquared < 16) continue;

            var line = new Line {
                X1 = arrow.From.X, Y1 = arrow.From.Y,
                X2 = arrow.To.X, Y2 = arrow.To.Y,
                Stroke = brush,
                StrokeThickness = STROKE,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            canvas.Children.Add(line);

            var dx = arrow.To.X - arrow.From.X;
            var dy = arrow.To.Y - arrow.From.Y;
            var theta = Math.Atan2(dy, dx);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var angle = theta + sign * Math.PI / 6; // 30 degrees
                var hx = arrow.To.X - HEAD_SIZE * Math.Cos(angle);
                var hy = arrow.To.Y - HEAD_SIZE * Math.Sin(angle);
                var headLine = new Line {
                    X1 = arrow.To.X, Y1 = arrow.To.Y,
                    X2 = hx,   Y2 = hy,
                    Stroke = brush,
                    StrokeThickness = STROKE,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                canvas.Children.Add(headLine);
            }
        }
    }

    private void Clear()
    {
        var canvas = ArrowCanvas;
        canvas.Children.Clear();
    }
}