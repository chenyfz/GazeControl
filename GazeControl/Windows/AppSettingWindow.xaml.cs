using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using GazeControl.Utils;

namespace GazeControl.Windows;

public partial class AppSettingWindow : Window
{
    private readonly bool _isInitializing;

    public AppSettingWindow()
    {
        InitializeComponent();

        _isInitializing = true;
        try
        {
            LoadSettingsToUi();

            if (!DeviceManager.Instance.InitializeProvider())
                MessageBox.Show("Failed to initialize eye tracking provider. Please check logs and settings.",
                    "Provider Initialization Error", MessageBoxButton.OK, MessageBoxImage.Warning);

            if (!DeviceManager.Instance.InitializeController())
                MessageBox.Show("Failed to initialize controller. Please check logs and settings.",
                    "Controller Initialization Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"A critical error occurred during application startup: {ex.Message}\n\nThe application will now exit.",
                "Application Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }
        finally
        {
            _isInitializing = false;
        }

        App.AppSettingsUpdated += OnAppSettingsUpdated;
    }

    private void LoadSettingsToUi()
    {
        switch (App.AppSettings.Controller)
        {
            case "Zoom Pursuit":
                ControllerZoomPursuitRadio.IsChecked = true;
                break;
            case "Zoom Center":
                ControllerZoomCenterRadio.IsChecked = true;
                break;
            case "Zoom Pad":
                ControllerZoomPadRadio.IsChecked = true;
                break;
            default:
                ControllerZoomPursuitRadio.IsChecked = true;
                break;
        }

        ZoomPursuitInitialZoomFactorInput.Text =
            App.AppSettings.ZoomPursuitParameters.InitialZoomFactor.ToString(CultureInfo.InvariantCulture);
        ZoomPursuitZoomFactorStepsInput.Text =
            App.AppSettings.ZoomPursuitParameters.ZoomFactorSteps.ToString(CultureInfo.InvariantCulture);
        ZoomPursuitEnableCalibrationCheckbox.IsChecked =
            App.AppSettings.ZoomPursuitParameters.EnableCalibration;

        ZoomCenterZoomFactorInput.Text =
            App.AppSettings.ZoomCenterParameters.ZoomFactor.ToString(CultureInfo.InvariantCulture);
        ZoomCenterCropSizeInput.Text = App.AppSettings.ZoomCenterParameters.CropSize.ToString();
        ZoomCenterBorderThicknessInput.Text =
            App.AppSettings.ZoomCenterParameters.BorderThickness.ToString();
        ZoomCenterExtraZoomStepInput.Text =
            App.AppSettings.ZoomCenterParameters.ExtraZoomFactorStep.ToString(CultureInfo.InvariantCulture);

        ZoomPadZoomFactorInput.Text =
            App.AppSettings.ZoomPadParameters.ZoomFactor.ToString(CultureInfo.InvariantCulture);
        ZoomPadCropSizeInput.Text = App.AppSettings.ZoomPadParameters.CropSize.ToString();
        ZoomPadBorderThicknessInput.Text = App.AppSettings.ZoomPadParameters.BorderThickness.ToString();
        ZoomPadMovementPerUpdateInput.Text =
            App.AppSettings.ZoomPadParameters.MovementByLogicalPxPerUpdate.ToString();
        ZoomPadArrowThresholdInput.Text =
            App.AppSettings.ZoomPadParameters.ArrowControlDistanceThreshold.ToString();

        ScreenWidthInput.Text = App.AppSettings.Screen.WidthCm.ToString(CultureInfo.InvariantCulture);
        ScreenHeightInput.Text = App.AppSettings.Screen.HeightCm.ToString(CultureInfo.InvariantCulture);
        ScreenViewDistanceInput.Text =
            App.AppSettings.Screen.ViewDistanceCm.ToString(CultureInfo.InvariantCulture);

        EnableFilterCheckbox.IsChecked = App.AppSettings.Filter.EnableFilter;
        FilterBaseSaccadeVelocityInput.Text =
            App.AppSettings.Filter.BaseSaccadeVelocityDegPerSecond.ToString(CultureInfo.InvariantCulture);
        FilterWindowSizeInput.Text = App.AppSettings.Filter.WindowSize.ToString();
        FilterMadFactorInput.Text = App.AppSettings.Filter.MadFactor.ToString(CultureInfo.InvariantCulture);
        FilterCoolDownFrameInput.Text = App.AppSettings.Filter.CoolDownFrame.ToString();

        switch (App.AppSettings.EyeTracker.Name)
        {
            case "Tobii Eye Tracker 5":
                EyeTrackerTobiiRadio.IsChecked = true;
                break;
            case "iMotions":
                EyeTrackerIMotionsRadio.IsChecked = true;
                break;
            default:
                EyeTrackerTobiiRadio.IsChecked = true;
                break;
        }

        EyeTrackerSamplingHzInput.Text = App.AppSettings.EyeTracker.SamplingHz.ToString();
        DriftOffsetXInput.Text =
            App.AppSettings.EyeTracker.ArtificialDrift.OffsetXDegrees.ToString(CultureInfo.InvariantCulture);
        DriftOffsetYInput.Text =
            App.AppSettings.EyeTracker.ArtificialDrift.OffsetYDegrees.ToString(CultureInfo.InvariantCulture);
        DriftDistortionInput.Text =
            App.AppSettings.EyeTracker.ArtificialDrift.DistortionFactor.ToString(CultureInfo.InvariantCulture);
    }

    private void ApplyUiSettingsToAppSettings()
    {
        ApplyControllerSettings();
        ApplyEyeTrackerSettings();
        ApplyScreenSettings();
        ApplyFilterSettings();
        ApplyZoomPursuitParameters();
        ApplyZoomCenterParameters();
        ApplyZoomPadParameters();

        App.NotifySettingsUpdated();
    }

    private void ApplyControllerSettings()
    {
        if (ControllerZoomPursuitRadio.IsChecked == true) App.AppSettings.Controller = "Zoom Pursuit";
        else if (ControllerZoomPadRadio.IsChecked == true) App.AppSettings.Controller = "Zoom Pad";
        else if (ControllerZoomCenterRadio.IsChecked == true) App.AppSettings.Controller = "Zoom Center";
    }

    private void ApplyEyeTrackerSettings()
    {
        var settings = App.AppSettings.EyeTracker;
        if (EyeTrackerIMotionsRadio.IsChecked == true) settings.Name = "iMotions";
        else if (EyeTrackerTobiiRadio.IsChecked == true) settings.Name = "Tobii Eye Tracker 5";
        settings.SamplingHz =
            InputUtils.GetIntFromInput(EyeTrackerSamplingHzInput, settings.SamplingHz, positiveOnly: true);

        var driftSettings = settings.ArtificialDrift;
        driftSettings.OffsetXDegrees =
            InputUtils.GetDoubleFromInput(DriftOffsetXInput, driftSettings.OffsetXDegrees);
        driftSettings.OffsetYDegrees =
            InputUtils.GetDoubleFromInput(DriftOffsetYInput, driftSettings.OffsetYDegrees);
        driftSettings.DistortionFactor =
            InputUtils.GetDoubleFromInput(DriftDistortionInput, driftSettings.DistortionFactor);
        settings.ArtificialDrift = driftSettings;

        App.AppSettings.EyeTracker = settings;
    }

    private void ApplyScreenSettings()
    {
        var settings = App.AppSettings.Screen;
        settings.WidthCm = InputUtils.GetDoubleFromInput(ScreenWidthInput, settings.WidthCm, true);
        settings.HeightCm = InputUtils.GetDoubleFromInput(ScreenHeightInput, settings.HeightCm, true);
        settings.ViewDistanceCm =
            InputUtils.GetDoubleFromInput(ScreenViewDistanceInput, settings.ViewDistanceCm, true);
        App.AppSettings.Screen = settings;
    }

    private void ApplyFilterSettings()
    {
        var settings = App.AppSettings.Filter;
        settings.EnableFilter = EnableFilterCheckbox.IsChecked ?? true;
        settings.BaseSaccadeVelocityDegPerSecond = InputUtils.GetDoubleFromInput(
            FilterBaseSaccadeVelocityInput, settings.BaseSaccadeVelocityDegPerSecond, true);
        settings.WindowSize =
            InputUtils.GetIntFromInput(FilterWindowSizeInput, settings.WindowSize, positiveOnly: true);
        settings.MadFactor = InputUtils.GetDoubleFromInput(FilterMadFactorInput, settings.MadFactor, true);
        settings.CoolDownFrame =
            InputUtils.GetIntFromInput(FilterCoolDownFrameInput, settings.CoolDownFrame, positiveOnly: true);
        App.AppSettings.Filter = settings;
    }

    private void ApplyZoomPursuitParameters()
    {
        var settings = App.AppSettings.ZoomPursuitParameters;
        settings.InitialZoomFactor =
            InputUtils.GetFloatFromInput(ZoomPursuitInitialZoomFactorInput, settings.InitialZoomFactor, true);
        settings.ZoomFactorSteps =
            InputUtils.GetFloatFromInput(ZoomPursuitZoomFactorStepsInput, settings.ZoomFactorSteps, true);
        settings.EnableCalibration = ZoomPursuitEnableCalibrationCheckbox.IsChecked ?? true;
        App.AppSettings.ZoomPursuitParameters = settings;
    }

    private void ApplyZoomCenterParameters()
    {
        var settings = App.AppSettings.ZoomCenterParameters;
        settings.ZoomFactor = InputUtils.GetFloatFromInput(ZoomCenterZoomFactorInput, settings.ZoomFactor, true);
        settings.CropSize =
            InputUtils.GetIntFromInput(ZoomCenterCropSizeInput, settings.CropSize, positiveOnly: true);
        settings.BorderThickness =
            InputUtils.GetIntFromInput(ZoomCenterBorderThicknessInput, settings.BorderThickness, true);
        settings.ExtraZoomFactorStep =
            InputUtils.GetFloatFromInput(ZoomCenterExtraZoomStepInput, settings.ExtraZoomFactorStep, true);
        App.AppSettings.ZoomCenterParameters = settings;
    }

    private void ApplyZoomPadParameters()
    {
        var settings = App.AppSettings.ZoomPadParameters;
        settings.ZoomFactor = InputUtils.GetFloatFromInput(ZoomPadZoomFactorInput, settings.ZoomFactor, true);
        settings.CropSize =
            InputUtils.GetIntFromInput(ZoomPadCropSizeInput, settings.CropSize, positiveOnly: true);
        settings.BorderThickness =
            InputUtils.GetIntFromInput(ZoomPadBorderThicknessInput, settings.BorderThickness, true);
        settings.MovementByLogicalPxPerUpdate = InputUtils.GetIntFromInput(ZoomPadMovementPerUpdateInput,
            settings.MovementByLogicalPxPerUpdate, positiveOnly: true);
        settings.ArrowControlDistanceThreshold = InputUtils.GetIntFromInput(ZoomPadArrowThresholdInput,
            settings.ArrowControlDistanceThreshold, positiveOnly: true);
        App.AppSettings.ZoomPadParameters = settings;
    }

    private void OnAppSettingsUpdated()
    {
        if (_isInitializing) return;

        try
        {
            SaveSettingsToFile();
            ReinitializeDevices();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to update settings: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveSettingsToFile()
    {
        try
        {
            var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
            var jsonString = JsonSerializer.Serialize(App.AppSettings, options);
            File.WriteAllText(configPath, jsonString);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save configuration file: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ReinitializeDevices()
    {
        if (!DeviceManager.Instance.InitializeController())
            MessageBox.Show("Failed to re-initialize controller after settings update. Please check logs.",
                "Controller Update Error", MessageBoxButton.OK, MessageBoxImage.Warning);

        if (!DeviceManager.Instance.InitializeProvider())
            MessageBox.Show("Failed to re-initialize eye tracking provider after settings update. Please check logs.",
                "Provider Update Error", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void OnApplySettings(object sender, RoutedEventArgs e)
    {
        try
        {
            ApplyUiSettingsToAppSettings();
            MessageBox.Show("Settings applied successfully.", "Settings",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to apply settings: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnCloseWindow(object sender, RoutedEventArgs e)
    {
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);

        App.AppSettingsUpdated -= OnAppSettingsUpdated;
    }
}