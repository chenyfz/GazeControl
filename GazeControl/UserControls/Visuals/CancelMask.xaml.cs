using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.Screen;

namespace GazeControl.UserControls.Visuals;

public partial class CancelMask : UserControl, IDisposable
{
    private double _textOffsetX;
    private double _textOffsetY;

    public CancelMask()
    {
        InitializeComponent();
        Loaded += UpdateTextOffset;
        CancelMaskEvent.ShowRadialMaskChanged += OnShowRadialMaskChanged;
        CompositionTarget.Rendering += OnRendering;
    }

    public void Dispose()
    {
        CancelMaskEvent.ShowRadialMaskChanged -= OnShowRadialMaskChanged;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnShowRadialMaskChanged(bool showMask, ScreenPoint center, int logicalRadius)
    {
        Dispatcher.Invoke(() =>
        {
            var centerPointForBrush = new Point(center.PercentageX, center.PercentageY);

            MaskBrush.Center = centerPointForBrush;
            MaskBrush.GradientOrigin = centerPointForBrush;

            var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;

            MaskBrush.RadiusX = (double)logicalRadius / screenInfo.LogicalScreenWidth;
            MaskBrush.RadiusY = (double)logicalRadius / screenInfo.LogicalScreenHeight;

            var animation = new DoubleAnimation
            {
                To = showMask ? 1.0 : 0.0,
                Duration = TimeSpan.FromMilliseconds(500),
                FillBehavior = FillBehavior.HoldEnd,
                EasingFunction = showMask
                    ? new CubicEase { EasingMode = EasingMode.EaseInOut }
                    : new CubicEase { EasingMode = EasingMode.EaseOut },
                BeginTime = showMask ? TimeSpan.FromMilliseconds(48) : TimeSpan.FromMilliseconds(0)
            };

            RootControl.BeginAnimation(OpacityProperty, animation);
        });
    }

    private void UpdateTextOffset(object? _, EventArgs __)
    {
        _textOffsetX = CancelText.ActualWidth / 2;
        _textOffsetY = CancelText.ActualHeight / 2;
        CancelText.Visibility = Visibility.Collapsed;
        Loaded -= UpdateTextOffset;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (CancelText == null) return;

        var currentGazePoint = ZoomState.RenderPointDuringZoom;

        if (ZoomState.CancelMode)
        {
            var transform = (TranslateTransform)CancelText.RenderTransform;
            transform.X = currentGazePoint.LogicalX - _textOffsetX;
            transform.Y = currentGazePoint.LogicalY - _textOffsetY;

            CancelText.Visibility = Visibility.Visible;
        }
        else
        {
            CancelText.Visibility = Visibility.Collapsed;
        }
    }
}