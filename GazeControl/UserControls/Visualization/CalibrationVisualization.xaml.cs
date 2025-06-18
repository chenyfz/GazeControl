using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.Calibration;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.SystemHelpers;
using GazeControl.Utils;

namespace GazeControl.UserControls.Visualization;

public partial class CalibrationVisualization : ArrowVisualizationBase
{
    public CalibrationVisualization()
    {
        InitializeComponent();
        CalibrationVisualizationEvent.UpdateVisualization += GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown += OnModifiedKeyDown;
        GenerateAndDrawArrows();
    }

    protected override int ArrowGridCols { get; } = 32;
    protected override int ArrowGridRows { get; } = 18;
    protected override Canvas VisualizationCanvas => ArrowCanvas;

    public override void Dispose()
    {
        CalibrationVisualizationEvent.UpdateVisualization -= GenerateAndDrawArrows;
        KeyboardShortcutManager.ModifiedKeyDown -= OnModifiedKeyDown;
    }

    private void OnModifiedKeyDown(int vkCode)
    {
        if (vkCode != KeyConsts.V) return;
        IsShow = !IsShow;
        Console.WriteLine("[Calibration Visualization]: Show is set to " + IsShow);

        if (IsShow) GenerateAndDrawArrows();
        else Clear();
    }

    private void GenerateAndDrawArrows()
    {
        if (!IsShow)
        {
            Clear();
            return;
        }

        Arrows.Clear();

        var w = VisualizationCanvas.ActualWidth;
        var h = VisualizationCanvas.ActualHeight;
        if (w <= 0 || h <= 0) return;

        for (var y = 0; y < ArrowGridRows; y++)
        for (var x = 0; x < ArrowGridCols; x++)
        {
            var fx = (int)((x + 0.5) / ArrowGridCols * w);
            var fy = (int)((y + 0.5) / ArrowGridRows * h);

            ScreenPoint calibrated;
            var calibrator = EyeTrackingDataSource.Instance.Calibrator;
            var rawPoint = ScreenPoint.FromLogical(fx, fy);
            if (calibrator is DataCollectingCalibrator wrapper)
                calibrated = wrapper.InnerCalibrator.GetCalibratedGaze(rawPoint);
            else
                calibrated = calibrator.GetCalibratedGaze(rawPoint);

            Arrows.Add(new Arrow
            {
                From = new Point(fx, fy),
                To = new Point(calibrated.LogicalX, calibrated.LogicalY)
            });
        }

        DrawAllArrows(Brushes.Green);
    }
}