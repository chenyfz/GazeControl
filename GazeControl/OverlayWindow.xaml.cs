using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl;

public partial class OverlayWindow : Window, IDisposable
{
    private const string CursorResourcePath = "Resources/cursor.cur";
    public bool showGazeVis;

    public OverlayWindow()
    {
        InitializeComponent();
    }

    public void Dispose()
    {
        // Unsubscribe from the event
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
        WindowsCursorHelper.ReplaceAll(CursorResourcePath);

        // Initialize state from App and subscribe to changes
        showGazeVis = App.ShowGazeVisualization;
        UpdateGazeVisibility(); // Apply initial state
        App.ShowGazeVisualizationChanged += OnShowGazeVisualizationChanged;
    }

    private void OnShowGazeVisualizationChanged(bool isVisible)
    {
        // Use Dispatcher to ensure UI updates happen on the UI thread
        Dispatcher.Invoke(() =>
        {
            showGazeVis = isVisible;
            UpdateGazeVisibility();
        });
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (!showGazeVis) return;

        if (EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gaze, out _))
        {
            GazeEllipse.Visibility = Visibility.Visible;

            var transform = (TranslateTransform)GazeEllipse.RenderTransform;
            transform.X = gaze.LogicalX - GazeEllipse.Width / 2;
            transform.Y = gaze.LogicalY - GazeEllipse.Height / 2;
        }
        else
        {
            GazeEllipse.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateGazeVisibility()
    {
        GazeEllipse.Visibility = showGazeVis ? Visibility.Visible : Visibility.Collapsed;
    }

    protected override void OnClosed(EventArgs e)
    {
        Dispose();
        base.OnClosed(e);
    }
}