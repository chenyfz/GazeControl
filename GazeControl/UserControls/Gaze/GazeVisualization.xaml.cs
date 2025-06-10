using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.SystemHelpers;

namespace GazeControl.UserControls.Gaze;

public partial class GazeVisualization : UserControl, IDisposable
{
    private bool _showGazeVis;

    public GazeVisualization()
    {
        InitializeComponent();

        WindowsCursorHelper.Backup();
        _showGazeVis = GazeVisualizationEvent.ShowGazeVisualization;
        UpdateGazeVisibility();
        GazeVisualizationEvent.ShowGazeVisualizationChanged += OnShowGazeVisualizationChanged;
        CompositionTarget.Rendering += OnRendering;
    }

    public void Dispose()
    {
        GazeVisualizationEvent.ShowGazeVisualizationChanged -= OnShowGazeVisualizationChanged;
        CompositionTarget.Rendering -= OnRendering;
        WindowsCursorHelper.Restore();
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

        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gazePoint))
        {
            GazeGroup.Visibility = Visibility.Collapsed;
            CenterPointGroup.Visibility = Visibility.Collapsed;
            return;
        }

        var renderGaze = Math.Abs(ZoomState.CurrentZoomLevel - 1) > 0.001f
            ? ZoomState.RenderPointDuringZoom
            : gazePoint.Calibrated;

        GazeGroup.Visibility = Visibility.Visible;
        CenterPointGroup.Visibility = Visibility.Visible;

        var transformGazeGroup = (TranslateTransform)GazeGroup.RenderTransform;
        // Center the GazeGroup based on GazeEllipseOuter's dimensions, as GazeEllipseOuter is at (0,0) within GazeGroup
        transformGazeGroup.X = renderGaze.LogicalX - GazeEllipseOuter.Width / 2;
        transformGazeGroup.Y = renderGaze.LogicalY - GazeEllipseOuter.Height / 2;

        var transformCenterGroup = (TranslateTransform)CenterPointGroup.RenderTransform;
        // Center the CenterPointGroup based on CenterPointOuterWhite's dimensions, as CenterPointOuterWhite is at (0,0) within CenterPointGroup
        transformCenterGroup.X = renderGaze.LogicalX - CenterPointOuterWhite.Width / 2;
        transformCenterGroup.Y = renderGaze.LogicalY - CenterPointOuterWhite.Height / 2;
    }

    private void UpdateGazeVisibility()
    {
        if (_showGazeVis)
        {
            GazeGroup.Visibility = Visibility.Visible;
            CenterPointGroup.Visibility = Visibility.Visible;
            WindowsCursorHelper.ReplaceWithDot();
        }
        else
        {
            GazeGroup.Visibility = Visibility.Collapsed;
            CenterPointGroup.Visibility = Visibility.Collapsed;
            WindowsCursorHelper.Restore();
        }
    }
}