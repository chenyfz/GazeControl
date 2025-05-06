using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GazeControl.Components.Gaze;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Controller.ZoomCenter;

namespace GazeControl.Components.Crops;

public partial class ZoomCenterCrop : UserControl, IDisposable
{
    private bool _showZoomCrop;

    public ZoomCenterCrop()
    {
        InitializeComponent();
        ApplyZoomConfig();

        _showZoomCrop = ZoomCenterCropEvent.Show;
        UpdateZoomCropVisibility();
        ZoomCenterCropEvent.ShowChanged += OnShowChanged;
    }

    private void ApplyZoomConfig()
    {
        ImageBorder.Width = ZoomCenterConfig.BorderSize;
        ImageBorder.Height = ZoomCenterConfig.BorderSize;
        ImageBorder.CornerRadius = new CornerRadius(ZoomCenterConfig.BorderRadius);
        ImageBorder.BorderThickness = new Thickness(ZoomCenterConfig.BorderThickness);
        
        ClipGeometry.RadiusX = ZoomCenterConfig.EllipseRadius;
        ClipGeometry.RadiusY = ZoomCenterConfig.EllipseRadius;
        ClipGeometry.Center = new System.Windows.Point(ZoomCenterConfig.EllipseRadius, ZoomCenterConfig.EllipseRadius);

        MagnifiedImage.Width = ZoomCenterConfig.ImageSize;
        MagnifiedImage.Height = ZoomCenterConfig.ImageSize;
    }
    
    public void Dispose()
    {
        ZoomCenterCropEvent.ShowChanged -= OnShowChanged;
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

                var sizeWithDpiFactor = (int)(ZoomCenterConfig.CropSize * ScreenInfoManager.Instance.CurrentScreenInfo.DpiScalingFactor);

                var bmp = WindowsCropZoomHelper.CaptureScreenArea(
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