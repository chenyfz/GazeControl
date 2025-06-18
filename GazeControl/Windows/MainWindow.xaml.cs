using System.Diagnostics;
using System.IO;
using System.Windows;
using GazeControl.Logging;
using GazeControl.Screen;
using GazeControl.Utils;
using GazeControl.Windows.Tasks;
using Microsoft.VisualBasic;
using Serilog;

namespace GazeControl.Windows;

public enum ExperimentState
{
    ConditionInput,
    AccuracyAssessment,
    MethodExecution
}

public partial class MainWindow : Window
{
    private string _conditionOrder = string.Empty;
    private int _currentMethodIndex;

    private ExperimentState _currentState = ExperimentState.ConditionInput;
    private List<ExperimentCondition> _experimentConditions = [];
    private ExperimentProgress? _experimentProgress;

    private string _participantId = string.Empty;

    private AppSettingWindow? _settingWindow;

    public MainWindow()
    {
        InitializeComponent();
        InitializeDevices();
        UpdateUi();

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
            var participantId = ParticipantIdTextBox.Text.Trim();

            _participantId = participantId;
            _conditionOrder = condition;

            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var participantDir =
                Path.Combine(documentsPath, "GazeControl_Experiment_Data", $"Participant_{participantId}");
            var logFilePath = Path.Combine(participantDir, $"Information_P{participantId}.jsonl");
            if (File.Exists(logFilePath))
            {
                var msg = $"A log file for participant '{participantId}' already exists.\n\n" +
                          "Click Yes to continue and append to the existing file, or No to cancel.";
                var res = MessageBox.Show(msg, "Existing Log File Detected", MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (res != MessageBoxResult.Yes) return;
            }

            LogConfig.Configure(participantId);
            Log.Information("Logging started for Participant {Pid}", participantId);

            var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
            var screenInfoLogObj = new
            {
                Type = "ScreenInfo",
                screenInfo.LogicalScreenWidth,
                screenInfo.LogicalScreenHeight,
                screenInfo.PhysicalScreenWidth,
                screenInfo.PhysicalScreenHeight,
                screenInfo.LogicalPxPerDegree,
                screenInfo.DegreePerLogicalPx,
                screenInfo.DpiScalingFactor
            };
            Log.Information("{@ScreenInfo}", screenInfoLogObj);

            ExperimentLoggingManager.BeginGazeLogging();

            _experimentConditions = ExperimentCondition.GenerateExperimentConditionFromString(condition);
            _experimentProgress = new ExperimentProgress(_experimentConditions);
            _currentState = ExperimentState.MethodExecution;
            UpdateUi();

            var angleParam = Err1DegRadio.IsChecked == true ? "1" : "2.5";
            var initialSurveyUrl =
                $"https://survey.uu.nl/jfe/form/SV_cPfHIMxiIMw9DG6?pid={Uri.EscapeDataString(_participantId)}&order={Uri.EscapeDataString(_conditionOrder)}&angle={angleParam}";
            try
            {
                Process.Start(new ProcessStartInfo { FileName = initialSurveyUrl, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to open initial survey link");
            }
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
        MethodExecutionPanel.Visibility = Visibility.Collapsed;

        switch (_currentState)
        {
            case ExperimentState.ConditionInput:
                ConditionInputPanel.Visibility = Visibility.Visible;
                break;
            case ExperimentState.MethodExecution:
                MethodExecutionPanel.Visibility = Visibility.Visible;
                UpdateMethodExecutionUi();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private bool ConfirmOverride(string message)
    {
        var input = Interaction.InputBox(message + "\n\nEnter password to continue:", "Confirmation", string.Empty);
        return input == "p";
    }

    private void UpdateMethodExecutionUi()
    {
        if (_experimentConditions.Count == 0) throw new Exception("No experiment conditions found.");
        var currentCondition = _experimentConditions[_currentMethodIndex];
        MethodTitleText.Text = $"Method ({_currentMethodIndex + 1}/3): ";

        // Buttons are always enabled
        AccuracyAssessmentButton.IsEnabled = true;
        TrialButton.IsEnabled = true;
        PrecisePointingTaskButton.IsEnabled = true;
        QuestionnaireButton.IsEnabled = true;

        // Update completion markers
        AccuracyStatusText.Text = currentCondition.AccuracyAssessmentCompleted ? "✅" : string.Empty;
        TrialStatusText.Text = currentCondition.TrialCompleted ? "✅" : string.Empty;
        Task1StatusText.Text = currentCondition.Task1Completed ? "✅" : string.Empty;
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

    // Accuracy button
    private void OnStartAccuracyAssessment(object sender, RoutedEventArgs e)
    {
        var currentCondition = _experimentConditions[_currentMethodIndex];

        if (currentCondition.AccuracyAssessmentCompleted)
            if (!ConfirmOverride("Accuracy assessment already completed for this method. Re-run it?"))
                return;

        DeviceManager.Instance.ClearScaledResidualCorrection();
        Log.Information("Starting per-method accuracy assessment (button) for method {Method}",
            currentCondition.ControllerName);

        var accWindow = new AccuracyAssessmentWindow(currentCondition);
        accWindow.Closed += (_, _) =>
        {
            currentCondition.MarkAccuracyAssessmentCompleted();
            UpdateMethodExecutionUi();
        };
        accWindow.Show();
    }

    // Override existing Trial handler to add password logic
    private void OnStartTrialTask(object sender, RoutedEventArgs e)
    {
        var currentCondition = _experimentConditions[_currentMethodIndex];

        if (!currentCondition.AccuracyAssessmentCompleted)
            if (!ConfirmOverride("Accuracy assessment not completed yet. Continue to Trial anyway?"))
                return;

        ApplyControllerForCurrentCondition();
        ResetCalibrationAndSetCalibrationFlag(false);
        Log.Information("Trial task started for method {Idx} ({Method})", _currentMethodIndex + 1,
            currentCondition.ControllerName);
        var trialWindow = new TrialTaskWindow(currentCondition, _experimentProgress!);
        trialWindow.Closed += OnTaskWindowClosed;
        trialWindow.Show();
    }

    private void OnStartPrecisePointingTask(object sender, RoutedEventArgs e)
    {
        var currentCondition = _experimentConditions[_currentMethodIndex];

        if (!currentCondition.TrialCompleted)
            if (!ConfirmOverride("Trial not completed yet. Start Task 1 anyway?"))
                return;

        ApplyControllerForCurrentCondition();
        ResetCalibrationAndSetCalibrationFlag(false);
        Log.Information("Task1 started for method {Idx} ({Method})", _currentMethodIndex + 1,
            currentCondition.ControllerName);
        var pointingWindow = new PrecisePointingTaskWindow(currentCondition, _experimentProgress!);
        pointingWindow.Closed += OnTaskWindowClosed;
        pointingWindow.Show();
    }

    private void OnQuestionnaireDone(object sender, RoutedEventArgs e)
    {
        var currentCondition = _experimentConditions[_currentMethodIndex];

        if (!currentCondition.Task1Completed)
            if (!ConfirmOverride("Task 1 not completed yet. Mark questionnaire as done anyway?"))
                return;

        // ----- Open per-method questionnaire link -----
        if (!string.IsNullOrEmpty(_participantId) && !string.IsNullOrEmpty(_conditionOrder))
        {
            var methodChar = _conditionOrder.Length > _currentMethodIndex ? _conditionOrder[_currentMethodIndex] : 'A';
            var methodSurveyUrl =
                $"https://survey.uu.nl/jfe/form/SV_1Bt4AKssSFOZfQq?pid={Uri.EscapeDataString(_participantId)}&method={methodChar}";
            try
            {
                Process.Start(new ProcessStartInfo { FileName = methodSurveyUrl, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to open method survey link");
            }
        }

        currentCondition.MarkQuestionnaireCompleted();
        UpdateMethodExecutionUi();
    }

    private void OnSkipMethod(object sender, RoutedEventArgs e)
    {
        if (!ConfirmOverride("Skip current method?")) return;

        var currentCondition = _experimentConditions[_currentMethodIndex];
        currentCondition.MarkAccuracyAssessmentCompleted();
        currentCondition.MarkTrialCompleted();
        currentCondition.MarkTask1Completed();
        currentCondition.MarkQuestionnaireCompleted();

        OnNextMethod(sender, e);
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
        ExperimentLoggingManager.EndGazeLogging();
        Application.Current.Shutdown();
    }

    private void OnTaskWindowClosed(object? sender, EventArgs e)
    {
        UpdateMethodExecutionUi();
    }

    // Helper to set the controller according to current condition
    private void ApplyControllerForCurrentCondition()
    {
        if (_experimentConditions.Count == 0) return;
        var controllerEnum = _experimentConditions[_currentMethodIndex].ControllerName;
        var controllerNameStr = controllerEnum switch
        {
            ControllerEnum.ZoomCenter => "Zoom Center",
            ControllerEnum.ZoomPad => "Zoom Pad",
            ControllerEnum.ZoomPursuit => "Zoom Pursuit",
            _ => "Zoom Pursuit"
        };

        if (App.AppSettings.Controller != controllerNameStr)
        {
            App.AppSettings.Controller = controllerNameStr;
            DeviceManager.Instance.InitializeController();
            App.NotifySettingsUpdated();
            Log.Information("Switched controller to {Controller}", controllerNameStr);
        }
    }

    private void ResetCalibrationAndSetCalibrationFlag(bool applyCalibration)
    {
        DeviceManager.Instance.ResetEyeTrackerCalibration();

        if (App.AppSettings.EyeTracker.ApplyCalibration == applyCalibration) return;

        App.AppSettings.EyeTracker.ApplyCalibration = applyCalibration;
        App.NotifySettingsUpdated();
        Log.Information("ApplyCalibration flag set to {Flag}", applyCalibration);
    }

    private void OnTargetErrorChanged(object sender, RoutedEventArgs e)
    {
        if (Err1DegRadio.IsChecked == true)
            BiasConfig.TargetMeanErrorDeg = 1.0;
        else if (Err3DegRadio.IsChecked == true)
            BiasConfig.TargetMeanErrorDeg = 2.5;
        Log.Information("Target mean error set to {ErrDeg}°", BiasConfig.TargetMeanErrorDeg);
    }
}