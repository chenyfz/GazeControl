using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace GazeControl.Windows;

public partial class MainWindow : Window
{
    private readonly DeviceManager _deviceManager;
    private readonly ExperimentManager _experimentManager;
    private readonly bool _isInitializing;

    private readonly SettingsManager _settingsManager;

    public MainWindow()
    {
        InitializeComponent();
        _settingsManager = new SettingsManager(this);
        _experimentManager = new ExperimentManager(this);
        _deviceManager = new DeviceManager();

        _isInitializing = true;
        try
        {
            _settingsManager.LoadSettingsToUi();
            if (!_deviceManager.InitializeProvider())
                MessageBox.Show("Failed to initialize the eye tracking provider. Please check logs and settings.",
                    "Provider Initialization Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            if (!_deviceManager.InitializeController())
                MessageBox.Show("Failed to initialize the controller. Please check logs and settings.",
                    "Controller Initialization Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"A critical error occurred during application startup: {ex.Message}\n\nThe application will now exit.",
                "Application Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Application.Current.Shutdown(-1);
            return;
        }
        finally
        {
            _isInitializing = false;
        }

        App.AppSettingsUpdated += OnAppSettingsUpdated;
    }

    private void OnAppSettingsUpdated()
    {
        if (_isInitializing) return;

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
            MessageBox.Show($"Failed to save configuration file: {ex.Message}", "Error", MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        if (!_deviceManager.InitializeController())
            MessageBox.Show("Failed to re-initialize the controller after settings update. Please check logs.",
                "Controller Update Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        if (!_deviceManager.InitializeProvider())
            MessageBox.Show(
                "Failed to re-initialize the eye tracking provider after settings update. Please check logs.",
                "Provider Update Error", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void OnControllerRadioButtonChecked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || sender is not RadioButton { IsChecked: true } radioButton) return;

        var controllerType = App.AppSettings.Controller;
        if (radioButton == ControllerZoomPursuitRadio) controllerType = "Zoom Pursuit";
        else if (radioButton == ControllerZoomPadRadio) controllerType = "Zoom Pad";
        else if (radioButton == ControllerZoomCenterRadio) controllerType = "Zoom Center";

        if (App.AppSettings.Controller == controllerType) return;
        App.AppSettings.Controller = controllerType;
        _settingsManager.ApplyUiSettingsToAppSettings();
    }

    private void OnEyeTrackerRadioButtonChecked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || sender is not RadioButton { IsChecked: true } radioButton) return;

        var selectedTrackerName = App.AppSettings.EyeTracker.Name;
        if (radioButton == EyeTrackerIMotionsRadio) selectedTrackerName = "iMotions";
        else if (radioButton == EyeTrackerTobiiRadio) selectedTrackerName = "Tobii Eye Tracker 5";

        if (string.IsNullOrEmpty(selectedTrackerName) || App.AppSettings.EyeTracker.Name == selectedTrackerName) return;
        App.AppSettings.EyeTracker.Name = selectedTrackerName;
        _settingsManager.ApplyUiSettingsToAppSettings();
    }

    private void OnResetCalibration(object sender, RoutedEventArgs e)
    {
        if (!_deviceManager.ResetEyeTrackerCalibration())
            MessageBox.Show("Failed to reset eye tracker calibration. Please check logs.",
                "Calibration Reset Error", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void OnStartAccuracyAssess(object sender, RoutedEventArgs e)
    {
        var accuracyAssessmentWindow = new AccuracyAssessmentWindow();
        accuracyAssessmentWindow.Show();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _deviceManager.Dispose();
        App.AppSettingsUpdated -= OnAppSettingsUpdated;
        Application.Current.Shutdown();
    }

    private void OnSettingsTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) _settingsManager.ApplyUiSettingsToAppSettings();
    }

    private void OnSettingsCheckBoxClick(object sender, RoutedEventArgs e)
    {
        if (!_isInitializing) _settingsManager.ApplyUiSettingsToAppSettings();
    }

    private void OnExperimentRecordingToggle(object sender, RoutedEventArgs e)
    {
        _experimentManager.ToggleExperimentRecording();
    }
}