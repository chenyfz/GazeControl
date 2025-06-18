using System.Windows;
using System.Windows.Controls;
using GazeControl.Screen;
using GazeControl.SystemHelpers;

namespace GazeControl.UserControls.Crops;

public partial class ZoomPadCrop : IDisposable
{
    public ZoomPadCrop()
    {
        InitializeComponent();
        ApplyZoomPadConfig();
        App.AppSettingsUpdated += ApplyZoomPadConfig;

        Visibility = Visibility.Collapsed;
        ZoomPadCropEvent.ShowChanged += OnShowChanged;
    }

    public void Dispose()
    {
        ZoomPadCropEvent.ShowChanged -= OnShowChanged;
    }

    private void ApplyZoomPadConfig()
    {
        var zoomParams = App.AppSettings.ZoomPadParameters;
        ImageBorder.Width = zoomParams.BorderSize;
        ImageBorder.Height = zoomParams.BorderSize;
        ImageBorder.BorderThickness = new Thickness(zoomParams.BorderThickness);
        ImageBorder.CornerRadius = new CornerRadius(zoomParams.BorderRadius);

        BackgroundRect.Width = zoomParams.BorderSize + 120;
        BackgroundRect.Height = zoomParams.BorderSize + 120;

        ClipGeometry.RadiusX = zoomParams.EllipseRadius;
        ClipGeometry.RadiusY = zoomParams.EllipseRadius;
        ClipGeometry.Center = new Point(zoomParams.EllipseRadius, zoomParams.EllipseRadius);

        MagnifiedImage.Width = zoomParams.ImageSize;
        MagnifiedImage.Height = zoomParams.ImageSize;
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
            var cropSize = App.AppSettings.ZoomPadParameters.CropSize;
            var sizeWithDpiFactor = (int)(cropSize * screenInfo.DpiScalingFactor);

            var bmp = WindowsCropZoomHelper.CropCurrentFrame(
                location.PhysicalX - sizeWithDpiFactor / 2,
                location.PhysicalY - sizeWithDpiFactor / 2,
                sizeWithDpiFactor, sizeWithDpiFactor);

            MagnifiedImage.Source = bmp;
        });
    }

    private void PositionControlAtLocation(ScreenPoint location)
    {
        var zoomParams = App.AppSettings.ZoomPadParameters;
        var controlWidth = zoomParams.BorderSize;
        var controlHeight = zoomParams.BorderSize;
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
        var distanceFromCenter = zoomParams.BorderSize / 2 + 10;
        var outerOffset = distanceFromCenter + 100;
        const int arrowSize = 32;

        Canvas.SetLeft(UpArrowContainer, location.LogicalX - arrowSize / 2f);
        Canvas.SetTop(UpArrowContainer, location.LogicalY - distanceFromCenter - arrowSize);

        Canvas.SetLeft(UpOuterArrowContainer, location.LogicalX - arrowSize / 2f);
        Canvas.SetTop(UpOuterArrowContainer, location.LogicalY - outerOffset - arrowSize);

        Canvas.SetLeft(DownArrowContainer, location.LogicalX - arrowSize / 2f);
        Canvas.SetTop(DownArrowContainer, location.LogicalY + distanceFromCenter);

        Canvas.SetLeft(DownOuterArrowContainer, location.LogicalX - arrowSize / 2f);
        Canvas.SetTop(DownOuterArrowContainer, location.LogicalY + outerOffset);

        Canvas.SetLeft(LeftArrowContainer, location.LogicalX - distanceFromCenter - arrowSize);
        Canvas.SetTop(LeftArrowContainer, location.LogicalY - arrowSize / 2f);

        Canvas.SetLeft(LeftOuterArrowContainer, location.LogicalX - outerOffset - arrowSize);
        Canvas.SetTop(LeftOuterArrowContainer, location.LogicalY - arrowSize / 2f);

        Canvas.SetLeft(RightArrowContainer, location.LogicalX + distanceFromCenter);
        Canvas.SetTop(RightArrowContainer, location.LogicalY - arrowSize / 2f);

        Canvas.SetLeft(RightOuterArrowContainer, location.LogicalX + outerOffset);
        Canvas.SetTop(RightOuterArrowContainer, location.LogicalY - arrowSize / 2f);
    }
}