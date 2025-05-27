using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.Screen;

namespace GazeControl.UserControls.Calibration;

public partial class SimpleDotControl : UserControl
{
    public SimpleDotControl(ScreenPoint position, double size, Brush color)
    {
        InitializeComponent();

        DotRectangle.Width = size;
        DotRectangle.Height = size;
        DotRectangle.Fill = color;

        Canvas.SetLeft(this, position.LogicalX - size / 2);
        Canvas.SetTop(this, position.LogicalY - size / 2);
    }
}