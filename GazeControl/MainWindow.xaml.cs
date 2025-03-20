using System.Windows;
using GazeControl.Controller;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;

namespace GazeControl;

/// <summary>
///     Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private ZoomPursuitController? _gazeControl;
    private IEyeTrackingProvider? _provider;

    public MainWindow()
    {
        InitializeComponent();
        InitializeGazeControl();
    }

    private void InitializeGazeControl()
    {
        ScreenInfoManager.Instance.UpdateScreenInfo();
        _provider = new TobiiEyeTracker5Provider();
        _provider.Start();
        _provider.EyeTrackingUpdate += EyeTrackingDataManager.Instance.AddData;

        _gazeControl = new ZoomPursuitController();
        _gazeControl.Start();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        
        _gazeControl?.Stop();
        _provider?.Stop();
    }
}