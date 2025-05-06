using System.Windows;
using System.Windows.Media.Imaging;
using GazeControl.Config;
using GazeControl.Screen;

namespace GazeControl;

public partial class App : Application
{
    public OverlayWindow? OverlayWindow { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
        OverlayWindow = new OverlayWindow();
        OverlayWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        OverlayWindow?.Close();
        Console.WriteLine("exit");
    }
}