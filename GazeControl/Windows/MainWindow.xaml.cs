using System.Windows;
using GazeControl.Windows.Tasks;
using Serilog;
using GazeControl.Controller;

namespace GazeControl.Windows;

public enum ExperimentState
{
    ConditionInput,
    AccuracyAssessment,
    MethodExecution
}

public partial class MainWindow : Window
{
    private bool _accuracyAssessmentCompleted;
    private int _currentMethodIndex;

    // Experiment state management
    private ExperimentState _currentState = ExperimentState.ConditionInput;
    private List<ExperimentCondition> _experimentConditions = [];
    private ExperimentProgress? _experimentProgress;

    private AppSettingWindow? _settingWindow;

    public MainWindow()
    {
        InitializeComponent();
        InitializeDevices();
        UpdateUi();

        EnableDriftCheckBox.IsChecked = App.AppSettings.EyeTracker.EnableArtificialDrift;

        App.AppSettingsUpdated += OnAppSettingsUpdated;
    }

    private void OnAppSettingsUpdated()
    {
        InitializeDevices();
    }

    private void InitializeDevices()
    {
        var providerInitialized = DeviceManager.Instance.InitializeProvider();
        var controllerInitialized = DeviceManager.Instance.InitializeController();
        if (providerInitialized && controllerInitialized) return;

        var message = "Device initialization issues:\n";
        if (!providerInitialized) message += "- Eye tracking provider initialization failed\n";
        if (!controllerInitialized) message += "- Controller initialization failed\n";
        message += "\nPlease check settings and device connections.";
        MessageBox.Show(message, "Device Initialization Warning",
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void OnConfirmCondition(object sender, RoutedEventArgs e)
    {
        try
        {
            var condition = ConditionTextBox.Text.Trim();
            _experimentConditions = ExperimentCondition.GenerateExperimentConditionFromString(condition);
            _experimentProgress = new ExperimentProgress(_experimentConditions);
            _currentState = ExperimentState.AccuracyAssessment;
            UpdateUi();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"{ex.Message}\n",
                "Input Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UpdateUi()
    {
        ConditionInputPanel.Visibility = Visibility.Collapsed;
        AccuracyAssessmentPanel.Visibility = Visibility.Collapsed;
        MethodExecutionPanel.Visibility = Visibility.Collapsed;

        switch (_currentState)
        {
            case ExperimentState.ConditionInput:
                ConditionInputPanel.Visibility = Visibility.Visible;
                break;
            case ExperimentState.AccuracyAssessment:
                AccuracyAssessmentPanel.Visibility = Visibility.Visible;
                NextToMethodsButton.Visibility =
                    _accuracyAssessmentCompleted ? Visibility.Visible : Visibility.Collapsed;
                break;
            case ExperimentState.MethodExecution:
                MethodExecutionPanel.Visibility = Visibility.Visible;
                UpdateMethodExecutionUi();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void UpdateMethodExecutionUi()
    {
        if (_experimentConditions.Count == 0) throw new Exception("No experiment conditions found.");
        var currentCondition = _experimentConditions[_currentMethodIndex];
        MethodTitleText.Text = $"Method ({_currentMethodIndex + 1}/3): ";

        // Update button enabled state – only allow next unfinished step
        TrialButton.IsEnabled = !currentCondition.TrialCompleted;
        PrecisePointingTaskButton.IsEnabled = currentCondition.TrialCompleted && !currentCondition.Task1Completed;
        FastPointingTaskButton.IsEnabled = currentCondition.Task1Completed && !currentCondition.Task2Completed;
        QuestionnaireButton.IsEnabled = currentCondition.Task2Completed && !currentCondition.QuestionnaireCompleted;

        // Update completion markers
        TrialStatusText.Text = currentCondition.TrialCompleted ? "✅" : string.Empty;
        Task1StatusText.Text = currentCondition.Task1Completed ? "✅" : string.Empty;
        Task2StatusText.Text = currentCondition.Task2Completed ? "✅" : string.Empty;
        QuestionnaireStatusText.Text = currentCondition.QuestionnaireCompleted ? "✅" : string.Empty;

        // Navigation buttons visibility
        if (_currentMethodIndex >= 2)
        {
            NextMethodButton.Visibility = Visibility.Collapsed;
            FinishButton.Visibility =
                currentCondition.QuestionnaireCompleted ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            NextMethodButton.Visibility =
                currentCondition.QuestionnaireCompleted ? Visibility.Visible : Visibility.Collapsed;
            FinishButton.Visibility = Visibility.Collapsed;
        }
    }

    private void OnStartAccuracyAssessment(object sender, RoutedEventArgs e)
    {
        Log.Information("Starting accuracy assessment");
        var accuracyAssessmentWindow = new AccuracyAssessmentWindow();
        accuracyAssessmentWindow.Closed += OnAccuracyAssessmentWindowClosed;
        accuracyAssessmentWindow.Show();
    }

    private void OnAccuracyAssessmentWindowClosed(object? sender, EventArgs e)
    {
        _accuracyAssessmentCompleted = true;
        Log.Information("Accuracy assessment completed");
        UpdateUi();
    }

    private void OnNextToMethods(object sender, RoutedEventArgs e)
    {
        _currentState = ExperimentState.MethodExecution;
        _currentMethodIndex = 0;
        Log.Information("Starting method execution phase");
        ApplyControllerForCurrentCondition();
        DeviceManager.Instance.ResetEyeTrackerCalibration();
        UpdateUi();
    }

    private void OnStartTrialTask(object sender, RoutedEventArgs e)
    {
        ApplyControllerForCurrentCondition();
        Log.Information("Trial task started for method {MethodIndex} ({Method})",
            _currentMethodIndex + 1, _experimentConditions[_currentMethodIndex].ControllerName);
        var trialWindow = new TrialTaskWindow(_experimentConditions[_currentMethodIndex], _experimentProgress!);
        trialWindow.Closed += OnTaskWindowClosed;
        trialWindow.Show();
    }

    private void OnStartPrecisePointingTask(object sender, RoutedEventArgs e)
    {
        ApplyControllerForCurrentCondition();
        ResetCalibrationAndSetCalibrationFlag(false);
        Log.Information("Precise pointing task started for method {MethodIndex} ({Method})",
            _currentMethodIndex + 1, _experimentConditions[_currentMethodIndex].ControllerName);
        var pointingWindow =
            new PrecisePointingTaskWindow(_experimentConditions[_currentMethodIndex], _experimentProgress!);
        pointingWindow.Closed += OnTaskWindowClosed;
        pointingWindow.Show();
    }

    private void OnStartFastPointingTask(object sender, RoutedEventArgs e)
    {
        ApplyControllerForCurrentCondition();
        ResetCalibrationAndSetCalibrationFlag(true);
        Log.Information("Fast Pointing task started for method {MethodIndex} ({Method})",
            _currentMethodIndex + 1, _experimentConditions[_currentMethodIndex].ControllerName);
        var fastWindow = new FastPointingTaskWindow(_experimentConditions[_currentMethodIndex], _experimentProgress!);
        fastWindow.Closed += OnTaskWindowClosed;
        fastWindow.Show();
    }

    private void OnNextMethod(object sender, RoutedEventArgs e)
    {
        if (_currentMethodIndex >= 2) return;

        var currentMethod = _experimentConditions[_currentMethodIndex].ControllerName;
        Log.Information("Completed method {MethodIndex} ({Method}), moving to next method",
            _currentMethodIndex + 1, currentMethod);
        _currentMethodIndex++;
        ApplyControllerForCurrentCondition();
        DeviceManager.Instance.ResetEyeTrackerCalibration();
        UpdateMethodExecutionUi();
    }

    private void OnFinishExperiment(object sender, RoutedEventArgs e)
    {
        Log.Information("Experiment completed successfully");
        MessageBox.Show("Experiment completed! Logs have been saved.", "Completed", MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void OnOpenSettings(object sender, RoutedEventArgs e)
    {
        _settingWindow = new AppSettingWindow();
        _settingWindow.Show();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        App.AppSettingsUpdated -= OnAppSettingsUpdated;
        DeviceManager.Instance.Dispose();
        Application.Current.Shutdown();
    }

    private void OnEnableDriftChanged(object sender, RoutedEventArgs e)
    {
        if (App.AppSettings.EyeTracker.EnableArtificialDrift == EnableDriftCheckBox.IsChecked) return;
        App.AppSettings.EyeTracker.EnableArtificialDrift = EnableDriftCheckBox.IsChecked ?? false;
        App.NotifySettingsUpdated();
    }

    // Event handler for questionnaire done
    private void OnQuestionnaireDone(object sender, RoutedEventArgs e)
    {
        var currentCondition = _experimentConditions[_currentMethodIndex];
        currentCondition.MarkQuestionnaireCompleted();
        UpdateMethodExecutionUi();
    }

    private void OnTaskWindowClosed(object? sender, EventArgs e)
    {
        // Update status based on what was completed in the condition
        UpdateMethodExecutionUi();
    }

    // Helper to set the controller according to current condition
    private void ApplyControllerForCurrentCondition()
    {
        if (_experimentConditions.Count == 0) return;
        var controllerEnum = _experimentConditions[_currentMethodIndex].ControllerName;
        var controllerNameStr = controllerEnum switch
        {
            ControllerEnum.ZoomCenter   => "Zoom Center",
            ControllerEnum.ZoomPad     => "Zoom Pad",
            ControllerEnum.ZoomPursuit => "Zoom Pursuit",
            _                           => "Zoom Pursuit"
        };

        if (App.AppSettings.Controller != controllerNameStr)
        {
            App.AppSettings.Controller = controllerNameStr;
            DeviceManager.Instance.InitializeController();
            App.NotifySettingsUpdated();
            Log.Information("Switched controller to {Controller}", controllerNameStr);
        }
    }

    private void ResetCalibrationAndSetCalibrationFlag(bool enable)
    {
        DeviceManager.Instance.ResetEyeTrackerCalibration();

        if (App.AppSettings.ZoomPursuitParameters.EnableCalibration != enable)
        {
            App.AppSettings.ZoomPursuitParameters.EnableCalibration = enable;
            App.NotifySettingsUpdated();
            Log.Information("Calibration flag set to {Flag}", enable);
        }
    }
}