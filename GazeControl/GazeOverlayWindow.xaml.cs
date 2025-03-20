using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using GazeControl.Screen;

namespace GazeControl;

public partial class GazeOverlayWindow : Window
{
    private const int CrossSize = 10;
    private const int HalfCrossSize = CrossSize / 2;
    private readonly ScreenInfo _screenInfo;

    public GazeOverlayWindow(ScreenInfo screenInfo)
    {
        _screenInfo = screenInfo;
        InitializeComponent();
    }

    public void UpdatePosition(int x, int y)
    {
        Dispatcher.Invoke(() =>
        {
            var logicalX = x / _screenInfo.dpiScalingFactor;
            var logicalY = y / _screenInfo.dpiScalingFactor;

            HorizontalLine.X1 = logicalX - HalfCrossSize;
            HorizontalLine.Y1 = logicalY;
            HorizontalLine.X2 = logicalX + HalfCrossSize;
            HorizontalLine.Y2 = logicalY;

            VerticalLine.X1 = logicalX;
            VerticalLine.Y1 = logicalY - HalfCrossSize;
            VerticalLine.X2 = logicalX;
            VerticalLine.Y2 = logicalY + HalfCrossSize;
        });
    }
} 