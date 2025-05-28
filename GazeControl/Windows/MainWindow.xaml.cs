using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GazeControl.Controller;
using GazeControl.Controller.ZoomCenter;
using GazeControl.Controller.ZoomPad;
using GazeControl.Controller.ZoomPursuit;
using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;
using GazeControl.UserControls.Calibration;
using GazeControl.Utils;

namespace GazeControl.Windows;

public partial class MainWindow : Window
{
    private IGazeController? _gazeControl;
    private bool _isExperimentRecording;
    private bool _isInitializing;
    private string _participantId = string.Empty;
    private IEyeTrackingProvider? _provider;
    private string _sessionId = string.Empty;

    public MainWindow()
    {
        InitializeComponent();

        try
        {
            LoadSettingsToUserInterface();
            InitializeProvider();
            InitializeSelectedController();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing application: {ex.Message}\\n\\nStackTrace: {ex.StackTrace}",
                "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        App.AppSettingsUpdated += OnAppSettingsUpdated;
        _isInitializing = false;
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

        InitializeSelectedController();
        InitializeProvider();
    }

    private void InitializeProvider()
    {
        try
        {
            ScreenInfoManager.Instance.UpdateScreenInfo();
            _provider?.Dispose();

            _provider = GetEyeTrackingProviderByName(App.AppSettings.EyeTracker.Name);
            _provider.Start();
            _provider.EyeTrackingUpdate += EyeTrackingDataSource.Instance.AddData;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to initialize eye tracking provider: {ex.Message}",
                "Provider Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void LoadSettingsToUserInterface()
    {
        _isInitializing = true;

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
        ZoomPursuitEnableCalibrationCheckbox.IsChecked = App.AppSettings.ZoomPursuitParameters.EnableCalibration;

        ZoomCenterZoomFactorInput.Text =
            App.AppSettings.ZoomCenterParameters.ZoomFactor.ToString(CultureInfo.InvariantCulture);
        ZoomCenterCropSizeInput.Text = App.AppSettings.ZoomCenterParameters.CropSize.ToString();
        ZoomCenterBorderThicknessInput.Text = App.AppSettings.ZoomCenterParameters.BorderThickness.ToString();

        ZoomPadZoomFactorInput.Text =
            App.AppSettings.ZoomPadParameters.ZoomFactor.ToString(CultureInfo.InvariantCulture);
        ZoomPadCropSizeInput.Text = App.AppSettings.ZoomPadParameters.CropSize.ToString();
        ZoomPadBorderThicknessInput.Text = App.AppSettings.ZoomPadParameters.BorderThickness.ToString();
        ZoomPadMovementPerUpdateInput.Text = App.AppSettings.ZoomPadParameters.MovementByLogicalPxPerUpdate.ToString();
        ZoomPadArrowThresholdInput.Text = App.AppSettings.ZoomPadParameters.ArrowControlDistanceThreshold.ToString();

        ScreenWidthInput.Text = App.AppSettings.Screen.WidthCm.ToString(CultureInfo.InvariantCulture);
        ScreenHeightInput.Text = App.AppSettings.Screen.HeightCm.ToString(CultureInfo.InvariantCulture);
        ScreenViewDistanceInput.Text = App.AppSettings.Screen.ViewDistanceCm.ToString(CultureInfo.InvariantCulture);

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

        _isInitializing = false;
    }

    private void InitializeSelectedController()
    {
        try
        {
            _gazeControl?.Stop();
            var controllerType = App.AppSettings.Controller;

            _gazeControl = controllerType switch
            {
                "Zoom Pursuit" => new ZoomPursuitController(),
                "Zoom Center" => new ZoomCenterController(),
                "Zoom Pad" => new ZoomPadController(),
                _ => new ZoomPursuitController()
            };

            _gazeControl.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to initialize controller: {ex.Message}",
                "Controller Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnControllerRadioButtonChecked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || sender is not RadioButton { IsChecked: true } radioButton) return;

        var controllerType = "Zoom Pursuit";
        if (radioButton == ControllerZoomPursuitRadio) controllerType = "Zoom Pursuit";
        else if (radioButton == ControllerZoomPadRadio) controllerType = "Zoom Pad";
        else if (radioButton == ControllerZoomCenterRadio) controllerType = "Zoom Center";

        if (App.AppSettings.Controller == controllerType) return;
        App.AppSettings.Controller = controllerType;
        App.NotifySettingsUpdated();
    }

    private void OnEyeTrackerRadioButtonChecked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || sender is not RadioButton { IsChecked: true } radioButton) return;

        var selectedTrackerName = string.Empty;
        if (radioButton == EyeTrackerIMotionsRadio) selectedTrackerName = "iMotions";
        else if (radioButton == EyeTrackerTobiiRadio) selectedTrackerName = "Tobii Eye Tracker 5";

        if (string.IsNullOrEmpty(selectedTrackerName) || App.AppSettings.EyeTracker.Name == selectedTrackerName) return;
        App.AppSettings.EyeTracker.Name = selectedTrackerName;
        App.NotifySettingsUpdated();
    }

    private void OnResetCalibration(object sender, RoutedEventArgs e)
    {
        try
        {
            EyeTrackingDataSource.Instance.Calibrator.Reset();
            CalibrationVisualizationEvent.InvokeUpdateCalibrationVisualization();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to reset calibration: {ex.Message}",
                "Calibration Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnStartAccuracyAssess(object sender, RoutedEventArgs e)
    {
        var accuracyAssessmentWindow = new AccuracyAssessmentWindow();
        accuracyAssessmentWindow.Show();
    }

    private void OnExperimentRecordingToggle(object sender, RoutedEventArgs e)
    {
        if (!_isExperimentRecording)
        {
            var experimentRecordingWindow = new ExperimentRecording { Owner = this };

            if (experimentRecordingWindow.ShowDialog() != true) return;

            _participantId = experimentRecordingWindow.ParticipantId;
            _sessionId = experimentRecordingWindow.SessionId;
            StartExperimentDataRecording(_participantId, _sessionId);
            ExperimentRecordingButton.Content = "Stop Experiment Recording";
            ExperimentRecordingButton.Background = Brushes.Red;
            ExperimentRecordingButton.Foreground = Brushes.White;
            _isExperimentRecording = true;
        }
        else
        {
            var result = MessageBox.Show("Are you sure you want to stop experiment recording?",
                "Confirm Stop Recording",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            StopExperimentDataRecording();
            ExperimentRecordingButton.Content = "Start Experiment Recording";
            ExperimentRecordingButton.Background = SystemColors.ControlBrush;
            ExperimentRecordingButton.Foreground = SystemColors.ControlTextBrush;
            _isExperimentRecording = false;
            _participantId = string.Empty;
            _sessionId = string.Empty;
        }
    }

    private void StartExperimentDataRecording(string participantId, string sessionId)
    {
        // TODO: Implement actual experiment data recording logic
    }

    private void StopExperimentDataRecording()
    {
        // TODO: Implement actual experiment data recording stop logic
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);

        _gazeControl?.Stop();
        _provider?.Stop();
        App.AppSettingsUpdated -= OnAppSettingsUpdated;
        Application.Current.Shutdown();
    }

    private void OnSettingsChanged(object? sender = null, EventArgs? e = null)
    {
        if (_isInitializing) return;

        var appSettings = App.AppSettings;

        var zpParams = appSettings.ZoomPursuitParameters;
        zpParams.InitialZoomFactor =
            InputUtils.GetFloatFromInput(ZoomPursuitInitialZoomFactorInput, zpParams.InitialZoomFactor, true);
        zpParams.ZoomFactorSteps =
            InputUtils.GetFloatFromInput(ZoomPursuitZoomFactorStepsInput, zpParams.ZoomFactorSteps, true);
        zpParams.EnableCalibration = ZoomPursuitEnableCalibrationCheckbox.IsChecked ?? true;
        appSettings.ZoomPursuitParameters = zpParams;

        var zcParams = appSettings.ZoomCenterParameters;
        zcParams.ZoomFactor = InputUtils.GetFloatFromInput(ZoomCenterZoomFactorInput, zcParams.ZoomFactor, true);
        zcParams.CropSize = InputUtils.GetIntFromInput(ZoomCenterCropSizeInput, zcParams.CropSize, positiveOnly: true);
        zcParams.BorderThickness =
            InputUtils.GetIntFromInput(ZoomCenterBorderThicknessInput, zcParams.BorderThickness, true);
        appSettings.ZoomCenterParameters = zcParams;

        var zpdParams = appSettings.ZoomPadParameters;
        zpdParams.ZoomFactor = InputUtils.GetFloatFromInput(ZoomPadZoomFactorInput, zpdParams.ZoomFactor, true);
        zpdParams.CropSize = InputUtils.GetIntFromInput(ZoomPadCropSizeInput, zpdParams.CropSize, positiveOnly: true);
        zpdParams.BorderThickness =
            InputUtils.GetIntFromInput(ZoomPadBorderThicknessInput, zpdParams.BorderThickness, true);
        zpdParams.MovementByLogicalPxPerUpdate =
            InputUtils.GetIntFromInput(ZoomPadMovementPerUpdateInput, zpdParams.MovementByLogicalPxPerUpdate,
                positiveOnly: true);
        zpdParams.ArrowControlDistanceThreshold = InputUtils.GetIntFromInput(ZoomPadArrowThresholdInput,
            zpdParams.ArrowControlDistanceThreshold, positiveOnly: true);
        appSettings.ZoomPadParameters = zpdParams;

        var screenParams = appSettings.Screen;
        screenParams.WidthCm = InputUtils.GetDoubleFromInput(ScreenWidthInput, screenParams.WidthCm, true);
        screenParams.HeightCm = InputUtils.GetDoubleFromInput(ScreenHeightInput, screenParams.HeightCm, true);
        screenParams.ViewDistanceCm =
            InputUtils.GetDoubleFromInput(ScreenViewDistanceInput, screenParams.ViewDistanceCm, true);
        appSettings.Screen = screenParams;

        var filterParams = appSettings.Filter;
        filterParams.BaseSaccadeVelocityDegPerSecond = InputUtils.GetDoubleFromInput(
            FilterBaseSaccadeVelocityInput, filterParams.BaseSaccadeVelocityDegPerSecond, true);
        filterParams.WindowSize =
            InputUtils.GetIntFromInput(FilterWindowSizeInput, filterParams.WindowSize, positiveOnly: true);
        filterParams.MadFactor = InputUtils.GetDoubleFromInput(FilterMadFactorInput, filterParams.MadFactor, true);
        filterParams.CoolDownFrame =
            InputUtils.GetIntFromInput(FilterCoolDownFrameInput, filterParams.CoolDownFrame, positiveOnly: true);
        appSettings.Filter = filterParams;

        var eyeTrackerParams = appSettings.EyeTracker;
        eyeTrackerParams.SamplingHz =
            InputUtils.GetIntFromInput(EyeTrackerSamplingHzInput, eyeTrackerParams.SamplingHz, positiveOnly: true);
        // Eye tracker name is handled by OnEyeTrackerRadioButtonChecked
        appSettings.EyeTracker = eyeTrackerParams;

        // Controller type is handled by OnControllerRadioButtonChecked
        App.NotifySettingsUpdated();
    }

    private void OnSettingsTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) OnSettingsChanged();
    }

    private void OnSettingsCheckBoxClick(object sender, RoutedEventArgs e)
    {
        if (!_isInitializing) OnSettingsChanged();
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
}