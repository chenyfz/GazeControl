using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Components
{
    public partial class GazeVisualization : UserControl, IDisposable
    {
        private bool _showGazeVis;

        public GazeVisualization()
        {
            InitializeComponent();
            
            GazeEllipse.Width = 80;
            GazeEllipse.Height = 80;
            
            WindowsCursorHelper.Backup();
            _showGazeVis = App.ShowGazeVisualization;
            UpdateGazeVisibility();
            App.ShowGazeVisualizationChanged += OnShowGazeVisualizationChanged;
            CompositionTarget.Rendering += OnRendering;
        }

        public void Dispose()
        {
            App.ShowGazeVisualizationChanged -= OnShowGazeVisualizationChanged;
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

            if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var gaze, out _))
            {
                GazeEllipse.Visibility = Visibility.Collapsed;
                CenterPoint.Visibility = Visibility.Collapsed;
                return;
            }
            
            var renderGaze = Math.Abs(ZoomManager.ZoomLevel - 1) > 0.001f ? ZoomManager.CorrectedScreenPointPoint : gaze;
                
            GazeEllipse.Visibility = Visibility.Visible;
            CenterPoint.Visibility = Visibility.Visible;

            var transform = (TranslateTransform)GazeEllipse.RenderTransform;
            transform.X = renderGaze.LogicalX - GazeEllipse.Width / 2;
            transform.Y = renderGaze.LogicalY - GazeEllipse.Height / 2;

            var centerTransform = (TranslateTransform)CenterPoint.RenderTransform;
            centerTransform.X = renderGaze.LogicalX - CenterPoint.Width / 2;
            centerTransform.Y = renderGaze.LogicalY - CenterPoint.Height / 2;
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
    }
} 