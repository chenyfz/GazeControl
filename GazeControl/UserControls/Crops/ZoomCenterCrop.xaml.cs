using System.Windows;
using System.Windows.Media.Imaging;
using GazeControl.Screen;
using GazeControl.SystemHelpers;
using GazeControl.UserControls.Gaze;

namespace GazeControl.UserControls.Crops;

public partial class ZoomCenterCrop : IDisposable
{
    private bool _showZoomCrop;

    public ZoomCenterCrop()
    {
        InitializeComponent();
        ApplyZoomCenterConfig();
        App.AppSettingsUpdated += ApplyZoomCenterConfig;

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
        var zoomParams = App.AppSettings.ZoomCenterParameters;
        ImageBorder.Width = zoomParams.BorderSize;
        ImageBorder.Height = zoomParams.BorderSize;
        ImageBorder.CornerRadius = new CornerRadius(zoomParams.BorderRadius);
        ImageBorder.BorderThickness = new Thickness(zoomParams.BorderThickness);

        ClipGeometry.RadiusX = zoomParams.EllipseRadius;
        ClipGeometry.RadiusY = zoomParams.EllipseRadius;
        ClipGeometry.Center = new Point(zoomParams.EllipseRadius, zoomParams.EllipseRadius);

        MagnifiedImage.Width = zoomParams.ImageSize;
        MagnifiedImage.Height = zoomParams.ImageSize;
    }

    private void OnShowChanged(bool show, ScreenPoint location, int extraFactor, bool useBufferFrame)
    {
        Dispatcher.Invoke(async () =>
        {
            _showZoomCrop = show;

            if (show)
            {
                GazeVisualizationEvent.ShowGazeVisualization = false;


                if (!useBufferFrame)
                {
                    await Task.Delay(64);
                    WindowsCropZoomHelper.CaptureFullScreenFrame();
                }

                var sizeWithDpiFactor = (int)((double)App.AppSettings.ZoomCenterParameters.CropSize / extraFactor *
                                              ScreenInfoManager.Instance.CurrentScreenInfo.DpiScalingFactor);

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