using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.UserControls.Calibration;

public struct Point(int x, int y)
{
    public readonly int X = x;
    public readonly int Y = y;
}

public struct Arrow
{
    public Point From { get; init; }
    public Point To { get; init; }
}

public partial class CalibrationVisualization : UserControl, IDisposable
{
    private const double HeadSize = 8;
    private const double Stroke = 2;
    private readonly List<Arrow> _arrows = [];

    private bool _isShow;

    public CalibrationVisualization()
    {
        InitializeComponent();
        CalibrationVisualizationEvent.UpdateCalibrationVisualization += GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown += OnModifiedKeyDown;
        GenerateAndDrawArrows();
    }

    private int ArrowGridCols { get; } = 32;
    private int ArrowGridRows { get; } = 18;

    public void Dispose()
    {
        CalibrationVisualizationEvent.UpdateCalibrationVisualization -= GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown -= OnModifiedKeyDown;
    }

    private void OnModifiedKeyDown(int vkCode)
    {
        if (vkCode != KeyConsts.V) return;
        _isShow = !_isShow;
        Console.WriteLine("[Calibration Visualization]: Show Calibration is set to " + _isShow);

        if (_isShow) GenerateAndDrawArrows();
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
                ScreenPoint.FromLogical(fx, fy)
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

            var line = new Line
            {
                X1 = arrow.From.X, Y1 = arrow.From.Y,
                X2 = arrow.To.X, Y2 = arrow.To.Y,
                Stroke = brush,
                StrokeThickness = Stroke,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            canvas.Children.Add(line);

            var dx = arrow.To.X - arrow.From.X;
            var dy = arrow.To.Y - arrow.From.Y;
            var theta = Math.Atan2(dy, dx);
            for (var sign = -1; sign <= 1; sign += 2)
            {
                var angle = theta + sign * Math.PI / 6; // 30 degrees
                var hx = arrow.To.X - HeadSize * Math.Cos(angle);
                var hy = arrow.To.Y - HeadSize * Math.Sin(angle);
                var headLine = new Line
                {
                    X1 = arrow.To.X, Y1 = arrow.To.Y,
                    X2 = hx, Y2 = hy,
                    Stroke = brush,
                    StrokeThickness = Stroke,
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