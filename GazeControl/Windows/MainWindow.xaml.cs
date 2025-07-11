using System.Diagnostics;
using System.IO;
using System.Windows;
using GazeControl.EyeTrackingProvider;
using GazeControl.Logging;
using GazeControl.Screen;
using GazeControl.Windows.Tasks;
using Microsoft.VisualBasic;
using Serilog;

namespace GazeControl.Windows;

public enum ExperimentState
{
    ParticipantInput,
    ExperimentExecution
}

public partial class MainWindow : Window
{
    private bool _accuracyAssessmentCompleted;

    // Track completion status for each step
    private bool _basicSurveyCompleted;
    private bool _calibrationCompleted;
    private ExperimentState _currentState = ExperimentState.ParticipantInput;
    private bool _finalAccuracyAssessmentCompleted;
    private string _participantId = string.Empty;
    private bool _postSelectionSurveyCompleted;
    private bool _selectionTaskCompleted;
    private bool _selectionTrialCompleted;
    private AppSettingWindow? _settingWindow;
    private bool _susSurveyCompleted;
    private bool _wikiGameCompleted;
    private bool _wikiTrialCompleted;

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

    private void OnConfirmParticipant(object sender, RoutedEventArgs e)
    {
        try
        {
            var participantId = ParticipantIdTextBox.Text.Trim();
            if (string.IsNullOrEmpty(participantId))
            {
                MessageBox.Show("Please enter a participant ID.", "Input Error", MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            _participantId = participantId;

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

            _currentState = ExperimentState.ExperimentExecution;
            UpdateUi();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"{ex.Message}\n", "Input Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UpdateUi()
    {
        ParticipantInputPanel.Visibility = Visibility.Collapsed;
        ExperimentExecutionPanel.Visibility = Visibility.Collapsed;

        switch (_currentState)
        {
            case ExperimentState.ParticipantInput:
                ParticipantInputPanel.Visibility = Visibility.Visible;
                break;
            case ExperimentState.ExperimentExecution:
                ExperimentExecutionPanel.Visibility = Visibility.Visible;
                UpdateExperimentExecutionUi();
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

    private void UpdateExperimentExecutionUi()
    {
        // Update completion markers
        BasicSurveyStatusText.Text = _basicSurveyCompleted ? "✅" : string.Empty;
        AccuracyStatusText.Text = _accuracyAssessmentCompleted ? "✅" : string.Empty;
        WikiTrialStatusText.Text = _wikiTrialCompleted ? "✅" : string.Empty;
        WikiGameStatusText.Text = _wikiGameCompleted ? "✅" : string.Empty;
        SusSurveyStatusText.Text = _susSurveyCompleted ? "✅" : string.Empty;
        SelectionTrialStatusText.Text = _selectionTrialCompleted ? "✅" : string.Empty;
        SelectionTaskStatusText.Text = _selectionTaskCompleted ? "✅" : string.Empty;
        PostSelectionSurveyStatusText.Text = _postSelectionSurveyCompleted ? "✅" : string.Empty;
        CalibrationStatusText.Text = _calibrationCompleted ? "✅" : string.Empty;
        FinalAccuracyStatusText.Text = _finalAccuracyAssessmentCompleted ? "✅" : string.Empty;

        // Show finish button only when all tasks are completed
        var allCompleted = _basicSurveyCompleted && _accuracyAssessmentCompleted && _wikiTrialCompleted &&
                           _wikiGameCompleted && _susSurveyCompleted && _selectionTrialCompleted &&
                           _selectionTaskCompleted && _postSelectionSurveyCompleted && _calibrationCompleted &&
                           _finalAccuracyAssessmentCompleted;
        FinishButton.Visibility = allCompleted ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnBasicSurvey(object sender, RoutedEventArgs e)
    {
        if (_basicSurveyCompleted && !ConfirmOverride("Basic survey already completed. Re-open it?"))
            return;

        var surveyUrl = $"https://survey.uu.nl/jfe/form/SV_a5yNqTnfdnLXBci?pid={Uri.EscapeDataString(_participantId)}";
        try
        {
            Log.Information("Starting basic survey for participant {Pid}", _participantId);
            Process.Start(new ProcessStartInfo { FileName = surveyUrl, UseShellExecute = true });
            _basicSurveyCompleted = true;
            UpdateExperimentExecutionUi();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to open basic survey link");
            MessageBox.Show("Failed to open basic survey link.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnWikiTrial(object sender, RoutedEventArgs e)
    {
        if (_wikiTrialCompleted && !ConfirmOverride("Wiki trial already completed. Re-run it?"))
            return;

        var wikiTrialUrl = "https://en.wikipedia.org/wiki/Mount_Everest";
        try
        {
            Log.Information("Starting WikiGame Trial for participant {Pid}", _participantId);
            Process.Start(new ProcessStartInfo { FileName = wikiTrialUrl, UseShellExecute = true });
            Log.Information("WikiGame Trial started - opened Mount Everest page");
            EyeTrackingDataSource.Instance.ResetCalibrator();
            _wikiTrialCompleted = true;
            UpdateExperimentExecutionUi();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to open WikiGame Trial page");
            MessageBox.Show("Failed to open WikiGame Trial page.", "Error", MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OnWikiGame(object sender, RoutedEventArgs e)
    {
        if (_wikiGameCompleted && !ConfirmOverride("WikiGame already marked as complete. Re-mark it?"))
            return;

        var wikiGameUrl = "https://www.wikipedia.org/";
        try
        {
            Log.Information("Starting WikiGame for participant {Pid}", _participantId);
            Process.Start(new ProcessStartInfo { FileName = wikiGameUrl, UseShellExecute = true });
            Log.Information("WikiGame started - opened Wikipedia main page");
            EyeTrackingDataSource.Instance.ResetCalibrator();
            _wikiGameCompleted = true;
            UpdateExperimentExecutionUi();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to open WikiGame page");
            MessageBox.Show("Failed to open WikiGame page.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnSusSurvey(object sender, RoutedEventArgs e)
    {
        if (_susSurveyCompleted && !ConfirmOverride("SUS survey already completed. Re-open it?"))
            return;

        var susUrl = $"https://survey.uu.nl/jfe/form/SV_6lg8F2VgFntoQlM?pid={Uri.EscapeDataString(_participantId)}";
        try
        {
            Log.Information("Starting SUS survey for participant {Pid}", _participantId);
            Process.Start(new ProcessStartInfo { FileName = susUrl, UseShellExecute = true });
            _susSurveyCompleted = true;
            UpdateExperimentExecutionUi();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to open SUS survey link");
            MessageBox.Show("Failed to open SUS survey link.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnSelectionTrial(object sender, RoutedEventArgs e)
    {
        if (_selectionTrialCompleted && !ConfirmOverride("Selection trial already completed. Re-run it?"))
            return;

        Log.Information("Starting Selection Trial");
        EyeTrackingDataSource.Instance.ResetCalibrator();
        var trialWindow = new TrialTaskWindow();
        trialWindow.Closed += (_, _) =>
        {
            _selectionTrialCompleted = true;
            UpdateExperimentExecutionUi();
        };
        trialWindow.Show();
    }

    private void OnSelectionTask(object sender, RoutedEventArgs e)
    {
        if (!_selectionTrialCompleted &&
            !ConfirmOverride("Selection trial not completed yet. Start Selection Task anyway?"))
            return;
        if (_selectionTaskCompleted && !ConfirmOverride("Selection task already completed. Re-run it?"))
            return;

        Log.Information("Starting Selection Task");
        EyeTrackingDataSource.Instance.ResetCalibrator();
        var taskWindow = new PrecisePointingTaskWindow();
        taskWindow.Closed += (_, _) =>
        {
            _selectionTaskCompleted = true;
            UpdateExperimentExecutionUi();
        };
        taskWindow.Show();
    }

    private void OnPostSelectionSurvey(object sender, RoutedEventArgs e)
    {
        if (_postSelectionSurveyCompleted && !ConfirmOverride("Post-selection survey already completed. Re-open it?"))
            return;

        var surveyUrl = $"https://survey.uu.nl/jfe/form/SV_eXKhFp3fCWJpdY2?pid={Uri.EscapeDataString(_participantId)}";
        try
        {
            Log.Information("Starting post-selection survey for participant {Pid}", _participantId);
            Process.Start(new ProcessStartInfo { FileName = surveyUrl, UseShellExecute = true });
            _postSelectionSurveyCompleted = true;
            UpdateExperimentExecutionUi();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to open post-selection survey link");
            MessageBox.Show("Failed to open post-selection survey link.", "Error", MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OnAccuracyAssessment(object sender, RoutedEventArgs e)
    {
        if (_accuracyAssessmentCompleted && !ConfirmOverride("Accuracy assessment already completed. Re-run it?"))
            return;

        Log.Information("Starting Initial Accuracy Assessment");
        var accuracyWindow = new AccuracyAssessmentWindow();
        accuracyWindow.Closed += (_, _) =>
        {
            _accuracyAssessmentCompleted = true;
            UpdateExperimentExecutionUi();
        };
        accuracyWindow.Show();
    }

    private void OnCalibration(object sender, RoutedEventArgs e)
    {
        if (_calibrationCompleted && !ConfirmOverride("Calibration already marked as complete. Re-run it?"))
            return;

        Log.Information("Starting calibration");
        EyeTrackingDataSource.Instance.ResetCalibrator();
        _calibrationCompleted = true;
        UpdateExperimentExecutionUi();
    }

    private void OnFinalAccuracyAssessment(object sender, RoutedEventArgs e)
    {
        if (_finalAccuracyAssessmentCompleted &&
            !ConfirmOverride("Final accuracy assessment already completed. Re-run it?"))
            return;

        Log.Information("Starting Final Accuracy Assessment (after Tobii Pro calibration)");
        var accuracyWindow = new AccuracyAssessmentWindow();
        accuracyWindow.Closed += (_, _) =>
        {
            _finalAccuracyAssessmentCompleted = true;
            UpdateExperimentExecutionUi();
        };
        accuracyWindow.Show();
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
}