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
    private readonly TranslateTransform _translateTransform = new();
    private ScreenPoint _currentLocation = ScreenPoint.Zero();
    private bool _showZoomCrop;

    public ZoomPadCrop()
    {
        InitializeComponent();
        RenderTransform = _translateTransform;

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

        BackgroundRect.Width = ZoomPadConfig.BorderSize + 80;
        BackgroundRect.Height = ZoomPadConfig.BorderSize + 80;

        ClipGeometry.RadiusX = ZoomPadConfig.EllipseRadius;
        ClipGeometry.RadiusY = ZoomPadConfig.EllipseRadius;
        ClipGeometry.Center = new Point(ZoomPadConfig.EllipseRadius, ZoomPadConfig.EllipseRadius);

        MagnifiedImage.Width = ZoomPadConfig.ImageSize;
        MagnifiedImage.Height = ZoomPadConfig.ImageSize;

        Loaded += (_, _) => PositionElements();
        SizeChanged += (_, _) => PositionElements();
    }

    private void SetupArrowEvents()
    {
        UpArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(0, -MoveStep);
        DownArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(0, MoveStep);
        LeftArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(-MoveStep, 0);
        RightArrow.MouseLeftButtonDown += (_, _) => ZoomPadCropEvent.MoveOffset(MoveStep, 0);
    }

    private void PositionElements()
    {
        var centerX = ActualWidth / 2;
        var centerY = ActualHeight / 2;

        Canvas.SetLeft(CenterPoint, centerX - ImageBorder.Width / 2);
        Canvas.SetTop(CenterPoint, centerY - ImageBorder.Height / 2);

        var bgOffsetX = (BackgroundRect.Width - ImageBorder.Width) / 2;
        var bgOffsetY = (BackgroundRect.Height - ImageBorder.Height) / 2;
        Canvas.SetLeft(BackgroundRect, centerX - ImageBorder.Width / 2 - bgOffsetX);
        Canvas.SetTop(BackgroundRect, centerY - ImageBorder.Height / 2 - bgOffsetY);

        ConfigureArrowPositions(centerX, centerY);
    }

    private void ConfigureArrowPositions(double centerX, double centerY)
    {
        var offset = ZoomPadConfig.BorderSize / 2 + 30;

        Canvas.SetLeft(UpArrow, centerX);
        Canvas.SetTop(UpArrow, centerY - offset);

        Canvas.SetLeft(DownArrow, centerX);
        Canvas.SetTop(DownArrow, centerY + offset);

        Canvas.SetLeft(LeftArrow, centerX - offset);
        Canvas.SetTop(LeftArrow, centerY);

        Canvas.SetLeft(RightArrow, centerX + offset);
        Canvas.SetTop(RightArrow, centerY);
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
        var controlWidth = ZoomPadConfig.BorderSize + 80;
        var controlHeight = ZoomPadConfig.BorderSize + 80;

        _translateTransform.X = location.LogicalX - controlWidth / 2f;
        _translateTransform.Y = location.LogicalY - controlHeight / 2f;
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