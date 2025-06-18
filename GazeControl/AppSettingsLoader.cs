using System.Text.Json.Serialization;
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
    private string _controller = "Zoom Pursuit";

    private EyeTrackerSettings _eyeTracker = null!;

    private FilterSettings _filter = null!;

    private ScreenSettings _screen = null!;

    private ZoomCenterParameters _zoomCenterParameters = new();

    private ZoomPadParameters _zoomPadParameters = new();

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

    public string Controller
    {
        get => _controller;
        set
        {
            if (_controller == value) return;
            _controller = value;
            ControllerChanged?.Invoke(_controller);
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

    public ZoomCenterParameters ZoomCenterParameters
    {
        get => _zoomCenterParameters;
        set
        {
            _zoomCenterParameters = value;
            ZoomCenterParametersChanged?.Invoke(_zoomCenterParameters);
        }
    }

    public ZoomPadParameters ZoomPadParameters
    {
        get => _zoomPadParameters;
        set
        {
            _zoomPadParameters = value;
            ZoomPadParametersChanged?.Invoke(_zoomPadParameters);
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
    public static event Action<string>? ControllerChanged;
    public static event Action<ZoomPursuitParameters>? ZoomPursuitParametersChanged;
    public static event Action<ZoomCenterParameters>? ZoomCenterParametersChanged;
    public static event Action<ZoomPadParameters>? ZoomPadParametersChanged;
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

    /// <summary>
    ///     是否启用校准数据收集。
    /// </summary>
    public bool EnableCalibrationDataCollecting { get; set; } = true;

    /// <summary>
    ///     是否将校准应用到 gaze 数据上。
    /// </summary>
    public bool ApplyCalibration { get; set; } = false;
}

// ReSharper disable once ClassNeverInstantiated.Global
internal class ArtificialDriftSettings
{
    public double OffsetXDegrees { get; set; }
    public double OffsetYDegrees { get; set; }
    public double DistortionFactor { get; set; }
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
    public bool EnableCalibration { get; set; } = true;
}

public class ZoomCenterParameters
{
    public float ZoomFactor { get; set; } = 3.0f;
    public int CropSize { get; set; } = 400;
    public int BorderThickness { get; set; } = 2;
    public float ExtraZoomFactorStep { get; set; } = 2.0f;

    [JsonIgnore] public int ImageSize => (int)(CropSize * ZoomFactor);

    [JsonIgnore] public int BorderSize => (int)(CropSize * ZoomFactor + BorderThickness * 2);

    [JsonIgnore] public int BorderRadius => ImageSize / 2;

    [JsonIgnore] public int EllipseRadius => ImageSize / 2;
}

public class ZoomPadParameters
{
    public float ZoomFactor { get; set; } = 3.0f;
    public int CropSize { get; set; } = 400;
    public int BorderThickness { get; set; } = 2;
    public int MovementByLogicalPxPerUpdate { get; set; } = 1;
    public int ArrowControlDistanceThreshold { get; set; } = 100;

    [JsonIgnore] public int ImageSize => (int)(CropSize * ZoomFactor);

    [JsonIgnore] public int BorderSize => (int)(CropSize * ZoomFactor + BorderThickness * 2);

    [JsonIgnore] public int BorderRadius => ImageSize / 2;

    [JsonIgnore] public int EllipseRadius => ImageSize / 2;
}