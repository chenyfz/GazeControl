using System.Windows;
using GazeControl.Controller;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using Serilog;

namespace GazeControl.Windows;

public class DeviceManager : IDisposable
{
    private static readonly Lazy<DeviceManager> LazyInstance = new(() => new DeviceManager());

    private DeviceManager()
    {
    }

    public static DeviceManager Instance => LazyInstance.Value;
    public IEyeTrackingProvider? EyeTrackingProvider { get; private set; }
    public GazeController? CurrentController { get; private set; }

    public void Dispose()
    {
        StopDevices();
        EyeTrackingProvider?.Dispose();
        GC.SuppressFinalize(this);
    }

    public bool InitializeProvider()
    {
        try
        {
            ScreenInfoManager.Instance.UpdateScreenInfo();

            var providerName = App.AppSettings.EyeTracker.Name;
            var newProvider = GetEyeTrackingProviderByName(providerName);

            EyeTrackingProvider?.Stop();
            EyeTrackingProvider?.Dispose();

            EyeTrackingProvider = newProvider;
            EyeTrackingProvider.Start();
            EyeTrackingProvider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;
            EyeTrackingDataSource.Instance.UpdateFilterByProvider();
            Log.Information("Eye tracking provider initialized: {ProviderName}", providerName);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to initialize eye tracking provider: {ProviderName}",
                App.AppSettings.EyeTracker.Name);
            return false;
        }
    }

    public bool InitializeController()
    {
        var app = (App)Application.Current;
        CurrentController?.Stop();
        CurrentController = new ZoomPursuitController(app.CursorManager);
        CurrentController.Start();
        return true;
    }

    private static IEyeTrackingProvider GetEyeTrackingProviderByName(string name)
    {
        IEyeTrackingProvider provider = name.Trim() switch
        {
            "Tobii Eye Tracker 5" => new TobiiEyeTracker5Provider(),
            "Tobii Pro" => new TobiiProEyeTrackerProvider(),
            "iMotions" => new IMotionsProvider(),
            _ => throw new ArgumentException($"Invalid eye tracking provider name: {name}", nameof(name))
        };

        return provider;
    }

    public void StopDevices()
    {
        CurrentController?.Stop();
        EyeTrackingProvider?.Stop();
        Log.Information("Devices stopped.");
    }
}