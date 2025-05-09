using System.Windows;
using System.Windows.Controls;
using GazeControl.Components.Gaze;
using GazeControl.Controller.ZoomPad;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Components.Crops;

public partial class ZoomPadCrop : IDisposable
{
    private ScreenPoint _currentLocation = ScreenPoint.Zero();
    private bool _showZoomCrop;

    public ZoomPadCrop()
    {
        InitializeComponent();

        ApplyZoomPadConfig();

        _showZoomCrop = ZoomPadCropEvent.Show;
        UpdateZoomCropVisibility();
        ZoomPadCropEvent.ShowChanged += OnShowChanged;
        ZoomPadCropEvent.OffsetChanged += OnOffsetChanged;
    }

    public void Dispose()
    {
        ZoomPadCropEvent.ShowChanged -= OnShowChanged;
        ZoomPadCropEvent.OffsetChanged -= OnOffsetChanged;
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

    private void OnShowChanged(bool show, ScreenPoint location)
    {
        Dispatcher.Invoke(async () =>
        {
            _showZoomCrop = show;
            _currentLocation = location;

            if (show)
            {
                ZoomPadCropEvent.ResetOffset();
                GazeVisualizationEvent.ShowGazeVisualization = false;
                PositionControlAtLocation(location);

                await Task.Delay(64);
                UpdateCapturedImage();
                GazeVisualizationEvent.ShowGazeVisualization = true;
            }

            UpdateZoomCropVisibility();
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

        ConfigureArrowPositions(location.LogicalX, location.LogicalY);
    }

    private void ConfigureArrowPositions(double centerX, double centerY)
    {
        var distanceFromCenter = ZoomPadConfig.BorderSize / 2 + 10;
        var arrowSize = 32;

        Canvas.SetLeft(UpArrowContainer, centerX - arrowSize / 2f);
        Canvas.SetTop(UpArrowContainer, centerY - distanceFromCenter - arrowSize);

        Canvas.SetLeft(DownArrowContainer, centerX - arrowSize / 2f);
        Canvas.SetTop(DownArrowContainer, centerY + distanceFromCenter);

        Canvas.SetLeft(LeftArrowContainer, centerX - distanceFromCenter - arrowSize);
        Canvas.SetTop(LeftArrowContainer, centerY - arrowSize / 2f);

        Canvas.SetLeft(RightArrowContainer, centerX + distanceFromCenter);
        Canvas.SetTop(RightArrowContainer, centerY - arrowSize / 2f);
    }

    private void OnOffsetChanged(int offsetX, int offsetY)
    {
        if (!_showZoomCrop) return;
        Dispatcher.Invoke(() =>
        {
            MoveControlWithOffset(offsetX, offsetY);
            UpdateCapturedImage();
        });
    }

    private void MoveControlWithOffset(int offsetX, int offsetY)
    {
        PositionControlAtLocation(ScreenPoint.FromLogical(
            _currentLocation.LogicalX + offsetX,
            _currentLocation.LogicalY + offsetY));
    }

    private void UpdateCapturedImage()
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        var sizeWithDpiFactor = (int)(ZoomPadConfig.CropSize * screenInfo.DpiScalingFactor);
        var offsetX = (int)(ZoomPadCropEvent.OffsetX * screenInfo.DpiScalingFactor);
        var offsetY = (int)(ZoomPadCropEvent.OffsetY * screenInfo.DpiScalingFactor);

        var bmp = WindowsCropZoomHelper.CaptureScreenArea(
            _currentLocation.PhysicalX - sizeWithDpiFactor / 2 + offsetX,
            _currentLocation.PhysicalY - sizeWithDpiFactor / 2 + offsetY,
            sizeWithDpiFactor, sizeWithDpiFactor);

        MagnifiedImage.Source = bmp;
    }

    private void UpdateZoomCropVisibility()
    {
        Visibility = _showZoomCrop ? Visibility.Visible : Visibility.Collapsed;
    }
}