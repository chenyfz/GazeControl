using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GazeControl.Config;
using GazeControl.Helpers;
using GazeControl.Screen;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using GazeControl.Controller.ZoomCenter;

namespace GazeControl.Components;

public partial class ZoomCrop : UserControl, IDisposable
{
    private bool _showZoomCrop;

    public ZoomCrop()
    {
        InitializeComponent();
        ApplyZoomConfig();

        _showZoomCrop = App.ShowZoomCrop;
        UpdateZoomCropVisibility();
        App.ShowZoomCropChanged += OnShowZoomCropChanged;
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
        App.ShowZoomCropChanged -= OnShowZoomCropChanged;
    }

    private void OnShowZoomCropChanged(bool show, ScreenPoint location)
    {
        Dispatcher.Invoke(async () =>
        {
            _showZoomCrop = show;

            if (show)
            {
                App.ShowGazeVisualization = false;

                await Task.Delay(64);

                var bmp = WindowsCropZoomHelper.CaptureScreenArea(
                    location.PhysicalX - ZoomCenterConfig.CropSize / 2,
                    location.PhysicalY - ZoomCenterConfig.CropSize / 2,
                    ZoomCenterConfig.CropSize, ZoomCenterConfig.CropSize);
                ApplyBitmap(bmp);
                App.ShowGazeVisualization = true;
            }

            UpdateZoomCropVisibility();
        });
    }
    
    private void UpdateZoomCropVisibility()
    {
        this.Visibility = _showZoomCrop ? Visibility.Visible : Visibility.Collapsed;
    }
    
    private void ApplyBitmap(BitmapSource bmp)
    {
        MagnifiedImage.Source = bmp;
    }
}