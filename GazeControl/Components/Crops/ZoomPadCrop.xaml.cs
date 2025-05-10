using System.Windows;
using System.Windows.Controls;
using GazeControl.Components.Gaze;
using GazeControl.Controller.ZoomPad;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Components.Crops;

public partial class ZoomPadCrop : IDisposable
{
    public ZoomPadCrop()
    {
        InitializeComponent();
        ApplyZoomPadConfig();
        Visibility = Visibility.Collapsed;
        ZoomPadCropEvent.ShowChanged += OnShowChanged;
    }

    public void Dispose()
    {
        ZoomPadCropEvent.ShowChanged -= OnShowChanged;
    }

    private void ApplyZoomPadConfig()
    {
        ImageBorder.Width = ZoomPadConfig.BorderSize;
        ImageBorder.Height = ZoomPadConfig.BorderSize;
        ImageBorder.BorderThickness = new Thickness(ZoomPadConfig.BorderThickness);
        ImageBorder.CornerRadius = new CornerRadius(ZoomPadConfig.BorderRadius);

        BackgroundRect.Width = ZoomPadConfig.BorderSize + 120;
        BackgroundRect.Height = ZoomPadConfig.BorderSize + 120;

        ClipGeometry.RadiusX = ZoomPadConfig.EllipseRadius;
        ClipGeometry.RadiusY = ZoomPadConfig.EllipseRadius;
        ClipGeometry.Center = new Point(ZoomPadConfig.EllipseRadius, ZoomPadConfig.EllipseRadius);

        MagnifiedImage.Width = ZoomPadConfig.ImageSize;
        MagnifiedImage.Height = ZoomPadConfig.ImageSize;
    }

    private void OnShowChanged(bool show, ScreenPoint location, bool useBufferFrame)
    {
        Dispatcher.Invoke(async () =>
        {
            if (!useBufferFrame)
            {
                await Task.Delay(64);
                WindowsCropZoomHelper.CaptureFullScreenFrame();
            }
            
            Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (!show) return;
            
            PositionControlAtLocation(location);

            var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
            var sizeWithDpiFactor = (int)(ZoomPadConfig.CropSize * screenInfo.DpiScalingFactor);
            
            var bmp = WindowsCropZoomHelper.CropCurrentFrame(
                location.PhysicalX - sizeWithDpiFactor / 2,
                location.PhysicalY - sizeWithDpiFactor / 2,
                sizeWithDpiFactor, sizeWithDpiFactor);

            MagnifiedImage.Source = bmp;
        });
    }

    private void PositionControlAtLocation(ScreenPoint location)
    {
        var controlWidth = ZoomPadConfig.BorderSize;
        var controlHeight = ZoomPadConfig.BorderSize;
        var backgroundWidth = BackgroundRect.Width;
        var backgroundHeight = BackgroundRect.Height;

        var imageBorderLeft = location.LogicalX - controlWidth / 2d;
        var imageBorderTop = location.LogicalY - controlHeight / 2d;
        Canvas.SetLeft(ImageBorder, imageBorderLeft);
        Canvas.SetTop(ImageBorder, imageBorderTop);

        var backgroundOffsetX = (backgroundWidth - controlWidth) / 2;
        var backgroundOffsetY = (backgroundHeight - controlHeight) / 2;
        Canvas.SetLeft(BackgroundRect, imageBorderLeft - backgroundOffsetX);
        Canvas.SetTop(BackgroundRect, imageBorderTop - backgroundOffsetY);

        // arrows
        var distanceFromCenter = ZoomPadConfig.BorderSize / 2 + 10;
        const int arrowSize = 32;

        Canvas.SetLeft(UpArrowContainer, location.LogicalX - arrowSize / 2f);
        Canvas.SetTop(UpArrowContainer, location.LogicalY - distanceFromCenter - arrowSize);

        Canvas.SetLeft(DownArrowContainer, location.LogicalX - arrowSize / 2f);
        Canvas.SetTop(DownArrowContainer, location.LogicalY + distanceFromCenter);

        Canvas.SetLeft(LeftArrowContainer, location.LogicalX - distanceFromCenter - arrowSize);
        Canvas.SetTop(LeftArrowContainer, location.LogicalY - arrowSize / 2f);

        Canvas.SetLeft(RightArrowContainer, location.LogicalX + distanceFromCenter);
        Canvas.SetTop(RightArrowContainer, location.LogicalY - arrowSize / 2f);
    }
}