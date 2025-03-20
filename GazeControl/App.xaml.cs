using System.Windows;
using GazeControl.Controller;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl;

public partial class App : Application
{
    private ZoomPursuit? _gazeControl;
    private IEyeTrackingProvider? _provider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var info = ScreenInfoHelper.GetScreenInfo();
        _provider = new TobiiEyeTracker5Provider(info);
        _provider.Start();
        _provider.EyeTrackingUpdate += data => { EyeTrackingDataManager.Instance.AddData(data); };

        _gazeControl = new ZoomPursuit(info, _provider);
        _gazeControl.Start();

        WindowsKeyboardHelper.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);

        _gazeControl?.Stop();
        _provider?.Stop();

        WindowsKeyboardHelper.Stop();
    }
}