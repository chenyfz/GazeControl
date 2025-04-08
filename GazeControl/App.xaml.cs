using System.Windows;
using GazeControl.Helpers;
using GazeControl.Services;

namespace GazeControl;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        WindowsKeyboardHelper.Start();
        Task.Run(WebController.StartWebServer);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        WindowsKeyboardHelper.Stop();
    }
}