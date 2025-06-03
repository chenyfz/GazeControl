using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using GazeControl.Utils;

namespace GazeControl.Windows;

public partial class AppSettingWindow : Window
{
    private readonly DeviceManager _deviceManager;
    private readonly bool _isInitializing;

    public AppSettingWindow()
    {
        InitializeComponent();

        _deviceManager = new DeviceManager();

        _isInitializing = true;
        try
        {
            LoadSettingsToUi();

            if (!_deviceManager.InitializeProvider())
                MessageBox.Show("Failed to initialize eye tracking provider. Please check logs and settings.",
                    "Provider Initialization Error", MessageBoxButton.OK, MessageBoxImage.Warning);

            if (!_deviceManager.InitializeController())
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
    }

    private void ApplyUiSettingsToAppSettings()
    {
        var appSettings = App.AppSettings;

        var zpParams = appSettings.ZoomPursuitParameters;
        zpParams.InitialZoomFactor = InputUtils.GetFloatFromInput(ZoomPursuitInitialZoomFactorInput,
            zpParams.InitialZoomFactor, true);
        zpParams.ZoomFactorSteps = InputUtils.GetFloatFromInput(ZoomPursuitZoomFactorStepsInput,
            zpParams.ZoomFactorSteps, true);
        zpParams.EnableCalibration = ZoomPursuitEnableCalibrationCheckbox.IsChecked ?? true;
        appSettings.ZoomPursuitParameters = zpParams;

        var zcParams = appSettings.ZoomCenterParameters;
        zcParams.ZoomFactor =
            InputUtils.GetFloatFromInput(ZoomCenterZoomFactorInput, zcParams.ZoomFactor, true);
        zcParams.CropSize =
            InputUtils.GetIntFromInput(ZoomCenterCropSizeInput, zcParams.CropSize, positiveOnly: true);
        zcParams.BorderThickness =
            InputUtils.GetIntFromInput(ZoomCenterBorderThicknessInput, zcParams.BorderThickness, true);
        appSettings.ZoomCenterParameters = zcParams;

        var zpdParams = appSettings.ZoomPadParameters;
        zpdParams.ZoomFactor =
            InputUtils.GetFloatFromInput(ZoomPadZoomFactorInput, zpdParams.ZoomFactor, true);
        zpdParams.CropSize =
            InputUtils.GetIntFromInput(ZoomPadCropSizeInput, zpdParams.CropSize, positiveOnly: true);
        zpdParams.BorderThickness =
            InputUtils.GetIntFromInput(ZoomPadBorderThicknessInput, zpdParams.BorderThickness, true);
        zpdParams.MovementByLogicalPxPerUpdate = InputUtils.GetIntFromInput(ZoomPadMovementPerUpdateInput,
            zpdParams.MovementByLogicalPxPerUpdate, positiveOnly: true);
        zpdParams.ArrowControlDistanceThreshold = InputUtils.GetIntFromInput(ZoomPadArrowThresholdInput,
            zpdParams.ArrowControlDistanceThreshold, positiveOnly: true);
        appSettings.ZoomPadParameters = zpdParams;

        var screenParams = appSettings.Screen;
        screenParams.WidthCm = InputUtils.GetDoubleFromInput(ScreenWidthInput, screenParams.WidthCm, true);
        screenParams.HeightCm =
            InputUtils.GetDoubleFromInput(ScreenHeightInput, screenParams.HeightCm, true);
        screenParams.ViewDistanceCm =
            InputUtils.GetDoubleFromInput(ScreenViewDistanceInput, screenParams.ViewDistanceCm, true);
        appSettings.Screen = screenParams;

        var filterParams = appSettings.Filter;
        filterParams.BaseSaccadeVelocityDegPerSecond = InputUtils.GetDoubleFromInput(
            FilterBaseSaccadeVelocityInput, filterParams.BaseSaccadeVelocityDegPerSecond, true);
        filterParams.WindowSize = InputUtils.GetIntFromInput(FilterWindowSizeInput, filterParams.WindowSize,
            positiveOnly: true);
        filterParams.MadFactor =
            InputUtils.GetDoubleFromInput(FilterMadFactorInput, filterParams.MadFactor, true);
        filterParams.CoolDownFrame = InputUtils.GetIntFromInput(FilterCoolDownFrameInput,
            filterParams.CoolDownFrame, positiveOnly: true);
        appSettings.Filter = filterParams;

        var eyeTrackerParams = appSettings.EyeTracker;
        eyeTrackerParams.SamplingHz = InputUtils.GetIntFromInput(EyeTrackerSamplingHzInput,
            eyeTrackerParams.SamplingHz, positiveOnly: true);
        appSettings.EyeTracker = eyeTrackerParams;

        App.NotifySettingsUpdated();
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
        if (!_deviceManager.InitializeController())
            MessageBox.Show("Failed to re-initialize controller after settings update. Please check logs.",
                "Controller Update Error", MessageBoxButton.OK, MessageBoxImage.Warning);

        if (!_deviceManager.InitializeProvider())
            MessageBox.Show("Failed to re-initialize eye tracking provider after settings update. Please check logs.",
                "Provider Update Error", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void OnControllerRadioButtonChecked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || sender is not RadioButton { IsChecked: true } radioButton) return;

        var controllerType = App.AppSettings.Controller;
        if (radioButton == ControllerZoomPursuitRadio)
            controllerType = "Zoom Pursuit";
        else if (radioButton == ControllerZoomPadRadio)
            controllerType = "Zoom Pad";
        else if (radioButton == ControllerZoomCenterRadio)
            controllerType = "Zoom Center";

        if (App.AppSettings.Controller == controllerType) return;

        App.AppSettings.Controller = controllerType;
        ApplyUiSettingsToAppSettings();
    }

    private void OnEyeTrackerRadioButtonChecked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || sender is not RadioButton { IsChecked: true } radioButton) return;

        var selectedTrackerName = App.AppSettings.EyeTracker.Name;
        if (radioButton == EyeTrackerIMotionsRadio)
            selectedTrackerName = "iMotions";
        else if (radioButton == EyeTrackerTobiiRadio)
            selectedTrackerName = "Tobii Eye Tracker 5";

        if (string.IsNullOrEmpty(selectedTrackerName) ||
            App.AppSettings.EyeTracker.Name == selectedTrackerName) return;

        App.AppSettings.EyeTracker.Name = selectedTrackerName;
        ApplyUiSettingsToAppSettings();
    }

    private void OnSettingsTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) ApplyUiSettingsToAppSettings();
    }

    private void OnSettingsCheckBoxClick(object sender, RoutedEventArgs e)
    {
        if (!_isInitializing) ApplyUiSettingsToAppSettings();
    }

    private void OnApplySettings(object sender, RoutedEventArgs e)
    {
        try
        {
            ApplyUiSettingsToAppSettings();
            MessageBox.Show("Settings applied successfully.", "Settings",
                MessageBoxButton.OK, MessageBoxImage.Information);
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
        _deviceManager?.Dispose();
    }
}