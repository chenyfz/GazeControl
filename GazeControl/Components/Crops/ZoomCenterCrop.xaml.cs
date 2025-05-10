using System.Windows;
using System.Windows.Media.Imaging;
using GazeControl.Components.Gaze;
using GazeControl.Controller.ZoomCenter;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl.Components.Crops;

public partial class ZoomCenterCrop : IDisposable
{
    private bool _showZoomCrop;

    public ZoomCenterCrop()
    {
        InitializeComponent();
        ApplyZoomCenterConfig();

        _showZoomCrop = ZoomCenterCropEvent.Show;
        UpdateZoomCropVisibility();
        ZoomCenterCropEvent.ShowChanged += OnShowChanged;
    }

    public void Dispose()
    {
        ZoomCenterCropEvent.ShowChanged -= OnShowChanged;
    }

    private void ApplyZoomCenterConfig()
    {
        ImageBorder.Width = ZoomCenterConfig.BorderSize;
        ImageBorder.Height = ZoomCenterConfig.BorderSize;
        ImageBorder.CornerRadius = new CornerRadius(ZoomCenterConfig.BorderRadius);
        ImageBorder.BorderThickness = new Thickness(ZoomCenterConfig.BorderThickness);

        ClipGeometry.RadiusX = ZoomCenterConfig.EllipseRadius;
        ClipGeometry.RadiusY = ZoomCenterConfig.EllipseRadius;
        ClipGeometry.Center = new Point(ZoomCenterConfig.EllipseRadius, ZoomCenterConfig.EllipseRadius);

        MagnifiedImage.Width = ZoomCenterConfig.ImageSize;
        MagnifiedImage.Height = ZoomCenterConfig.ImageSize;
    }

    private void OnShowChanged(bool show, ScreenPoint location)
    {
        Dispatcher.Invoke(async () =>
        {
            _showZoomCrop = show;

            if (show)
            {
                GazeVisualizationEvent.ShowGazeVisualization = false;

                await Task.Delay(64);

                var sizeWithDpiFactor = (int)(ZoomCenterConfig.CropSize *
                                              ScreenInfoManager.Instance.CurrentScreenInfo.DpiScalingFactor);
                WindowsCropZoomHelper.CaptureFullScreenFrame();
                var bmp = WindowsCropZoomHelper.CropCurrentFrame(
                    location.PhysicalX - sizeWithDpiFactor / 2,
                    location.PhysicalY - sizeWithDpiFactor / 2,
                    sizeWithDpiFactor, sizeWithDpiFactor);
                ApplyBitmap(bmp);
                GazeVisualizationEvent.ShowGazeVisualization = true;
            }

            UpdateZoomCropVisibility();
        });
    }

    private void UpdateZoomCropVisibility()
    {
        Visibility = _showZoomCrop ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyBitmap(BitmapSource bmp)
    {
        MagnifiedImage.Source = bmp;
    }
}