using Microsoft.Extensions.Configuration;

namespace GazeControl;

public static class AppSettingsLoader
{
    public static AppSettings Load()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", false, true)
            .AddJsonFile("appsettings.Local.json", true, true)
            .Build();

        var appSettings = config.Get<AppSettings>();
        if (appSettings == null)
            throw new Exception("[AppSettingsLoader]: Failed to load app settings");
        return appSettings;
    }
}

public class AppSettings
{
    private EyeTrackerSettings _eyeTracker = null!;

    private FilterSettings _filter = null!;

    private ScreenSettings _screen = null!;

    private ZoomPursuitParameters _zoomPursuitParameters = new();

    public string? Name { get; set; }

    public required ScreenSettings Screen
    {
        get => _screen;
        set
        {
            _screen = value;
            ScreenSettingsChanged?.Invoke(_screen);
        }
    }

    public required FilterSettings Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            FilterSettingsChanged?.Invoke(_filter);
        }
    }

    public required EyeTrackerSettings EyeTracker
    {
        get => _eyeTracker;
        set
        {
            _eyeTracker = value;
            EyeTrackerSettingsChanged?.Invoke(_eyeTracker);
        }
    }

    public ZoomPursuitParameters ZoomPursuitParameters
    {
        get => _zoomPursuitParameters;
        set
        {
            _zoomPursuitParameters = value;
            ZoomPursuitParametersChanged?.Invoke(_zoomPursuitParameters);
        }
    }

    private static AppSettings Load()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", false, true)
            .AddJsonFile("appsettings.Local.json", true, true)
            .Build();

        var appSettings = config.Get<AppSettings>();
        if (appSettings == null)
            throw new Exception("[AppSettingsLoader]: Failed to load app settings");
        return appSettings;
    }

    public static event Action<ScreenSettings>? ScreenSettingsChanged;
    public static event Action<FilterSettings>? FilterSettingsChanged;
    public static event Action<EyeTrackerSettings>? EyeTrackerSettingsChanged;
    public static event Action<ZoomPursuitParameters>? ZoomPursuitParametersChanged;
}

public class ScreenSettings
{
    public required double WidthCm { get; set; }
    public required double HeightCm { get; set; }
    public required double ViewDistanceCm { get; set; }
}

public class EyeTrackerSettings
{
    public required string Name { get; set; }
    public required int SamplingHz { get; set; }
}

public class FilterSettings
{
    public bool EnableFilter { get; set; } = true;
    public string? Name { get; set; }
    public required double BaseSaccadeVelocityDegPerSecond { get; set; }
    public required int WindowSize { get; set; }
    public required double MadFactor { get; set; }
    public required int CoolDownFrame { get; set; }
}

public class ZoomPursuitParameters
{
    public float InitialZoomFactor { get; set; } = 2.0f;
    public float ZoomFactorSteps { get; set; } = 1.0f;
}