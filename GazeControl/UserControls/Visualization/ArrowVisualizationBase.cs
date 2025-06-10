using System;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GazeControl.UserControls.Visualization
{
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

    public abstract class ArrowVisualizationBase : UserControl, IDisposable
    {
        protected const double HeadSize = 8;
        protected const double Stroke = 2;
        protected readonly List<Arrow> Arrows = [];
        protected bool IsShow;

        protected abstract int ArrowGridCols { get; }
        protected abstract int ArrowGridRows { get; }
        protected abstract Canvas VisualizationCanvas { get; }

        public abstract void Dispose();

        protected void DrawAllArrows(Brush brush, double minLengthSquared = 16)
        {
            var canvas = VisualizationCanvas;
            canvas.Children.Clear();

            foreach (var arrow in Arrows)
            {
                var lengthSquared = Math.Pow(arrow.From.X - arrow.To.X, 2) + Math.Pow(arrow.From.Y - arrow.To.Y, 2);

                if (lengthSquared < minLengthSquared) continue;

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

        protected void Clear()
        {
            var canvas = VisualizationCanvas;
            canvas.Children.Clear();
        }
    }
} 