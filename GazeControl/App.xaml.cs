using System.Windows;
using GazeControl.Helpers;

namespace GazeControl;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        WindowsKeyboardHelper.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        WindowsKeyboardHelper.Stop();
    }
}