using GazeControl.Controller;
using GazeControl.Controller.ZoomCenter;
using GazeControl.Controller.ZoomPad;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;
using Serilog;

namespace GazeControl.Core;

public class DeviceManager : IDisposable
{
    private static readonly Lazy<DeviceManager> LazyInstance = new(() => new DeviceManager());

    private IEyeTrackingProvider? _eyeTrackingProvider;
    private IGazeController? _gazeController;

    private DeviceManager()
    {
    }

    public static DeviceManager Instance => LazyInstance.Value;

    public void Dispose()
    {
        StopDevices();
        _eyeTrackingProvider?.Dispose();
        GC.SuppressFinalize(this);
    }

    public bool InitializeProvider()
    {
        try
        {
            ScreenInfoManager.Instance.UpdateScreenInfo();
            _eyeTrackingProvider?.Stop();
            _eyeTrackingProvider?.Dispose();

            _eyeTrackingProvider = GetEyeTrackingProviderByName(App.AppSettings.EyeTracker.Name);
            _eyeTrackingProvider.Start();
            _eyeTrackingProvider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;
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
            _gazeController?.Stop();

            var controllerType = App.AppSettings.Controller;
            _gazeController = controllerType switch
            {
                "Zoom Pursuit" => new ZoomPursuitController(),
                "Zoom Center" => new ZoomCenterController(),
                "Zoom Pad" => new ZoomPadController(),
                _ => new ZoomPursuitController()
            };
            _gazeController.Start();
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
        return name.Trim() switch
        {
            "Tobii Eye Tracker 5" => new TobiiEyeTracker5Provider(),
            "iMotions" => new IMotionsProvider(),
            _ => throw new ArgumentException($"Invalid eye tracking provider name: {name}", nameof(name))
        };
    }

    public bool ResetEyeTrackerCalibration()
    {
        try
        {
            EyeTrackingDataSource.Instance.Calibrator.Reset();
            CalibrationVisualizationEvent.InvokeUpdateCalibrationVisualization();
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
        _gazeController?.Stop();
        _eyeTrackingProvider?.Stop();
        Log.Information("Devices stopped.");
    }
}