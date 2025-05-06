using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using GazeControl.Components.Calibration;
using GazeControl.Config;
using GazeControl.Controller;
using GazeControl.Controller.ZoomCenter;
using GazeControl.Controller.ZoomPad;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;

namespace GazeControl.Windows;

public partial class MainWindow : Window
{
    private IGazeController? _gazeControl;
    private IEyeTrackingProvider? _provider;

    public MainWindow()
    {
        InitializeComponent();
        InitializeGazeControl();

        var inputText = ZoomFactorInput.Text.Replace(',', '.'); // 将逗号替换为小数点
        GlobalConfig.InitialZoomFactor =
            float.TryParse(inputText, NumberStyles.Float, CultureInfo.InvariantCulture, out var initialFactor)
                ? initialFactor
                : 1.5f;

        GlobalConfig.EnableCompensation = CompensationToggle.IsChecked == true;
        GlobalConfig.ZoomFactorSteps =
            float.TryParse(ZoomFactorStepInput.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
                out var step)
                ? step
                : 0.5f;
    }

    private void InitializeGazeControl()
    {
        ScreenInfoManager.Instance.UpdateScreenInfo();
        _provider = new TobiiEyeTracker5Provider();
        _provider.Start();
        _provider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;

        InitializeSelectedController();
    }

    private void InitializeSelectedController()
    {
        _gazeControl?.Stop();

        _gazeControl = ControllerSelector.SelectedIndex switch
        {
            0 => new ZoomPursuitController(),
            1 => new ZoomCenterController(),
            2 => new ZoomPadController(),
            _ => new ZoomPursuitController()
        };

        _gazeControl.Start();
    }

    private void OnControllerChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 0) return;
        InitializeSelectedController();
    }

    private void OnResetCalibration(object sender, RoutedEventArgs e)
    {
        EyeTrackingDataSource.Instance.Calibrator.Reset();
        CalibrationVisualizationEvent.InvokeUpdateCalibrationVisualization();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);

        _gazeControl?.Stop();
        _provider?.Stop();

        Application.Current.Shutdown();
    }

    private void OnZoomFactorChanged(object sender, TextChangedEventArgs e)
    {
        var inputText = ZoomFactorInput.Text.Replace(',', '.');
        if (float.TryParse(inputText, NumberStyles.Float, CultureInfo.InvariantCulture, out var factor) && factor > 0)
            GlobalConfig.InitialZoomFactor = factor;
    }

    private void OnZoomFactorStepChanged(object sender, TextChangedEventArgs e)
    {
        var inputText = ZoomFactorInput.Text.Replace(',', '.');
        if (float.TryParse(inputText, NumberStyles.Float, CultureInfo.InvariantCulture, out var factor) && factor > 0)
            GlobalConfig.ZoomFactorSteps = factor;
    }

    private void OnCompensationToggled(object sender, RoutedEventArgs e)
    {
        GlobalConfig.EnableCompensation = CompensationToggle.IsChecked == true;
    }
}