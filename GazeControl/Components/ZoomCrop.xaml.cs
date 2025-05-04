using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GazeControl.Helpers;
using GazeControl.Screen;
using System.Windows.Threading;
using System.Threading.Tasks;

namespace GazeControl.Components;

public partial class ZoomCrop : UserControl, IDisposable
{
    private bool _showZoomCrop;
    private const double ZoomFactor = 2.0;

    public ZoomCrop()
    {
        InitializeComponent();

        _showZoomCrop = App.ShowZoomCrop;
        UpdateZoomCropVisibility();
        App.ShowZoomCropChanged += OnShowZoomCropChanged;
    }
    
    public void Dispose()
    {
        App.ShowZoomCropChanged -= OnShowZoomCropChanged;
    }

    private void OnShowZoomCropChanged(bool show, ScreenPoint location, int size)
    {
        Dispatcher.Invoke(async () =>
        {
            _showZoomCrop = show;

            if (show)
            {
                App.ShowGazeVisualization = false;

                await Task.Delay(64);

                var bmp = WindowsCropZoomHelper.CaptureScreenArea(
                    location.PhysicalX - size / 2,
                    location.PhysicalY - size / 2,
                    size, size);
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
        MagnifiedImage.Width = bmp.PixelWidth * ZoomFactor;
        MagnifiedImage.Height = bmp.PixelHeight * ZoomFactor;
    }
}