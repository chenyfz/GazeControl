using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.Components.Gaze;
using GazeControl.Controller.ZoomPad;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Components.Crops;

public partial class ZoomPadCrop : IDisposable
{
    private const int MoveStep = 20;
    private ScreenPoint _currentLocation = ScreenPoint.Zero();
    private bool _showZoomCrop;

    public ZoomPadCrop()
    {
        InitializeComponent();

        ApplyZoomPadConfig();
        SetupArrowEvents();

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

    private void SetupArrowEvents()
    {
        // 为箭头本身添加事件
        UpArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(0, -MoveStep);
        DownArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(0, MoveStep);
        LeftArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(-MoveStep, 0);
        RightArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(MoveStep, 0);
        
        // 为箭头容器添加事件
        UpArrowContainer.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(0, -MoveStep);
        DownArrowContainer.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(0, MoveStep);
        LeftArrowContainer.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(-MoveStep, 0);
        RightArrowContainer.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(MoveStep, 0);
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

        // 放置主要边框和图像
        var imageBorderLeft = location.LogicalX - controlWidth / 2d;
        var imageBorderTop = location.LogicalY - controlHeight / 2d;
        Canvas.SetLeft(ImageBorder, imageBorderLeft);
        Canvas.SetTop(ImageBorder, imageBorderTop);

        // 放置背景框
        var backgroundOffsetX = (backgroundWidth - controlWidth) / 2;
        var backgroundOffsetY = (backgroundHeight - controlHeight) / 2;
        Canvas.SetLeft(BackgroundRect, imageBorderLeft - backgroundOffsetX);
        Canvas.SetTop(BackgroundRect, imageBorderTop - backgroundOffsetY);

        // 放置箭头
        ConfigureArrowPositions(location.LogicalX, location.LogicalY);
    }

    private void ConfigureArrowPositions(double centerX, double centerY)
    {
        var offset = ZoomPadConfig.BorderSize / 2 + 30;

        // 上箭头容器
        Canvas.SetLeft(UpArrowContainer, centerX - 20);
        Canvas.SetTop(UpArrowContainer, centerY - offset - 20);

        // 下箭头容器
        Canvas.SetLeft(DownArrowContainer, centerX - 20);
        Canvas.SetTop(DownArrowContainer, centerY + offset - 20);

        // 左箭头容器
        Canvas.SetLeft(LeftArrowContainer, centerX - offset - 20);
        Canvas.SetTop(LeftArrowContainer, centerY - 20);

        // 右箭头容器
        Canvas.SetLeft(RightArrowContainer, centerX + offset - 20);
        Canvas.SetTop(RightArrowContainer, centerY - 20);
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