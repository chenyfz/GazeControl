using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;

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
    }
} 