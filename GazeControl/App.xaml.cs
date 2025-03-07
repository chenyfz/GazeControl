using System.Configuration;
using System.Data;
using System.Windows;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;

namespace GazeControl;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private GazeControlManager? _gazeControl;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var info = ScreenInfoHelper.GetScreenInfo();
        IEyeTrackingProvider provider = new TobiiEyeTracker5Provider(info);
        provider.Start();
        _gazeControl = new GazeControlManager(info, provider);
        _gazeControl.Start();
        
        WindowsDrawingHelper.Init(info);
        WindowsKeyboardHelper.Start();
    }
    
    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        
        WindowsKeyboardHelper.Stop();
        _gazeControl?.Stop();
    }
}