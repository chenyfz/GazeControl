using GazeControl.Controller;
using GazeControl.Controller.ZoomCenter;
using GazeControl.Controller.ZoomPad;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.UserControls.Visualization;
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
    public IGazeController? CurrentController { get; private set; }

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
            EyeTrackingProvider?.Stop();
            EyeTrackingProvider?.Dispose();

            EyeTrackingProvider = GetEyeTrackingProviderByName(App.AppSettings.EyeTracker.Name);
            EyeTrackingProvider.Start();
            EyeTrackingProvider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;
            Log.Information("Eye tracking provider initialized: {ProviderName}", App.AppSettings.EyeTracker.Name);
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
        try
        {
            CurrentController?.Stop();

            var controllerType = App.AppSettings.Controller;
            CurrentController = controllerType switch
            {
                "Zoom Pursuit" => new ZoomPursuitController(),
                "Zoom Center" => new ZoomCenterController(),
                "Zoom Pad" => new ZoomPadController(),
                _ => new ZoomPursuitController()
            };
            CurrentController.Start();
            Log.Information("Controller initialized: {ControllerType}", controllerType);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to initialize controller: {ControllerType}", App.AppSettings.Controller);
            return false;
        }
    }

    private static IEyeTrackingProvider GetEyeTrackingProviderByName(string name)
    {
        IEyeTrackingProvider provider = name.Trim() switch
        {
            "Tobii Eye Tracker 5" => new TobiiEyeTracker5Provider(),
            "iMotions" => new IMotionsProvider(),
            _ => throw new ArgumentException($"Invalid eye tracking provider name: {name}", nameof(name))
        };

        if (App.AppSettings.EyeTracker.EnableArtificialDrift)
        {
            var driftSettings = App.AppSettings.EyeTracker.ArtificialDrift;
            provider = new ArtificiallyDriftedProvider(provider,
                driftSettings.OffsetXDegrees,
                driftSettings.OffsetYDegrees,
                driftSettings.DistortionFactor);
        }

        return provider;
    }

    public bool ResetEyeTrackerCalibration()
    {
        try
        {
            EyeTrackingDataSource.Instance.Calibrator.Reset();
            CalibrationVisualizationEvent.InvokeUpdateVisualization();
            Log.Information("Eye tracker calibration reset.");
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to reset eye tracker calibration.");
            return false;
        }
    }

    public void StopDevices()
    {
        CurrentController?.Stop();
        EyeTrackingProvider?.Stop();
        Log.Information("Devices stopped.");
    }
}