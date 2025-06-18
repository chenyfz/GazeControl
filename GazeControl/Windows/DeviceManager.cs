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

            // 创建新的底层 provider
            var providerName = App.AppSettings.EyeTracker.Name;
            var newProvider = GetEyeTrackingProviderByName(providerName);

            // 如果当前 provider 是带残差缩放的 wrapper，则仅替换其内部 provider
            if (EyeTrackingProvider is ScaledResidualEyeTrackingProvider scaledProvider)
            {
                scaledProvider.ReplaceSourceProvider(newProvider);
                Log.Information("Eye tracking provider updated inside ScaledResidual wrapper: {ProviderName}",
                    providerName);
                return true;
            }

            // 否则按照常规流程替换整个 provider
            EyeTrackingProvider?.Stop();
            EyeTrackingProvider?.Dispose();

            EyeTrackingProvider = newProvider;
            EyeTrackingProvider.Start();
            EyeTrackingProvider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;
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

    public void ReplaceEyeTrackingProvider(IEyeTrackingProvider newProvider)
    {
        if (EyeTrackingProvider != null)
            EyeTrackingProvider.EyeTrackingUpdate -= EyeTrackingDataSource.Instance.AddData;

        EyeTrackingProvider = newProvider;
        EyeTrackingProvider.Start();
        EyeTrackingProvider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;

        Log.Information("Eye tracking provider replaced: {ProviderType}", newProvider.GetType().Name);
    }

    public void ClearScaledResidualCorrection()
    {
        if (EyeTrackingProvider is not ScaledResidualEyeTrackingProvider)
            return;

        // 停止并释放包装器
        EyeTrackingProvider.EyeTrackingUpdate -= EyeTrackingDataSource.Instance.AddData;
        EyeTrackingProvider.Stop();
        EyeTrackingProvider.Dispose();

        // 创建新的原始 provider
        var providerName = App.AppSettings.EyeTracker.Name;
        var newProvider = GetEyeTrackingProviderByName(providerName);
        EyeTrackingProvider = newProvider;
        EyeTrackingProvider.Start();
        EyeTrackingProvider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;

        Log.Information("Scaled residual correction cleared; provider reset to raw: {ProviderName}", providerName);
    }
}