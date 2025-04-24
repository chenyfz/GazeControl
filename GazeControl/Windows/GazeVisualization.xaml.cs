using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl;

public partial class GazeVisualization : Window, IDisposable
{
    private bool _showGazeVis;

    public GazeVisualization()
    {
        InitializeComponent();
    }

    public void Dispose()
    {
        App.ShowGazeVisualizationChanged -= OnShowGazeVisualizationChanged;
        CompositionTarget.Rendering -= OnRendering;
        WindowsCursorHelper.Restore();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        InitializeOverlayWindow();
    }

    private void InitializeOverlayWindow()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        TransparentWindowStyleHelper.ApplyOverlayWindowStyles(hwnd);

        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        Left = 0;
        Top = 0;
        Width = screenInfo.logicalScreenWidth;
        Height = screenInfo.logicalScreenHeight;

        GazeEllipse.Width = 80;
        GazeEllipse.Height = 80;

        CompositionTarget.Rendering += OnRendering;

        WindowsCursorHelper.Backup();
        _showGazeVis = App.ShowGazeVisualization;
        UpdateGazeVisibility();
        App.ShowGazeVisualizationChanged += OnShowGazeVisualizationChanged;
    }

    private void OnShowGazeVisualizationChanged(bool isVisible)
    {
        Dispatcher.Invoke(() =>
        {
            _showGazeVis = isVisible;
            UpdateGazeVisibility();
        });
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (!_showGazeVis) return;

        if (EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gaze, out _))
        {
            GazeEllipse.Visibility = Visibility.Visible;
            CenterPoint.Visibility = Visibility.Visible;

            var transform = (TranslateTransform)GazeEllipse.RenderTransform;
            transform.X = gaze.LogicalX - GazeEllipse.Width / 2;
            transform.Y = gaze.LogicalY - GazeEllipse.Height / 2;

            var centerTransform = (TranslateTransform)CenterPoint.RenderTransform;
            centerTransform.X = gaze.LogicalX - CenterPoint.Width / 2;
            centerTransform.Y = gaze.LogicalY - CenterPoint.Height / 2;
        }
        else
        {
            GazeEllipse.Visibility = Visibility.Collapsed;
            CenterPoint.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateGazeVisibility()
    {
        if (_showGazeVis)
        {
            GazeEllipse.Visibility = Visibility.Visible;
            CenterPoint.Visibility = Visibility.Visible;
            WindowsCursorHelper.ReplaceWithDot();
        }
        else
        {
            GazeEllipse.Visibility = Visibility.Collapsed;
            CenterPoint.Visibility = Visibility.Collapsed;
            WindowsCursorHelper.Restore();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        Dispose();
        base.OnClosed(e);
    }
}