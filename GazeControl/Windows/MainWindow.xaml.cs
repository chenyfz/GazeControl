using System.Diagnostics;
using System.IO;
using System.Windows;
using GazeControl;
using GazeControl.EyeTrackingProvider;
using GazeControl.Logging;
using GazeControl.Screen;
using GazeControl.UserControls.Visualization;
using GazeControl.Utils;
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
    private ExperimentState _currentState = ExperimentState.ParticipantInput;
    private string _participantId = string.Empty;
    private AppSettingWindow? _settingWindow;

    // Track completion status for each step
    private bool _basicSurveyCompleted = false;
    private bool _wikiTrialCompleted = false;
    private bool _wikiGameCompleted = false;
    private bool _susSurveyCompleted = false;
    private bool _selectionTrialCompleted = false;
    private bool _selectionTaskCompleted = false;
    private bool _accuracyAssessmentCompleted = false;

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
                MessageBox.Show("Please enter a participant ID.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _participantId = participantId;

            var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var participantDir = Path.Combine(documentsPath, "GazeControl_Experiment_Data", $"Participant_{participantId}");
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

            LoggingManager.BeginGazeLogging();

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
        WikiTrialStatusText.Text = _wikiTrialCompleted ? "✅" : string.Empty;
        WikiGameStatusText.Text = _wikiGameCompleted ? "✅" : string.Empty;
        SusSurveyStatusText.Text = _susSurveyCompleted ? "✅" : string.Empty;
        SelectionTrialStatusText.Text = _selectionTrialCompleted ? "✅" : string.Empty;
        SelectionTaskStatusText.Text = _selectionTaskCompleted ? "✅" : string.Empty;
        AccuracyStatusText.Text = _accuracyAssessmentCompleted ? "✅" : string.Empty;

        // Show finish button only when all tasks are completed
        var allCompleted = _basicSurveyCompleted && _wikiTrialCompleted && _wikiGameCompleted && 
                          _susSurveyCompleted && _selectionTrialCompleted && _selectionTaskCompleted && 
                          _accuracyAssessmentCompleted;
        FinishButton.Visibility = allCompleted ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnBasicSurvey(object sender, RoutedEventArgs e)
    {
        if (_basicSurveyCompleted && !ConfirmOverride("Basic survey already completed. Re-open it?"))
            return;

        var surveyUrl = $"https://survey.uu.nl/jfe/form/SV_basicinfo?pid={Uri.EscapeDataString(_participantId)}";
        try
        {
            Log.Information("Opening basic survey for participant {Pid}", _participantId);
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
        if (_wikiTrialCompleted && !ConfirmOverride("Wiki trial already completed. Re-open it?"))
            return;

        var appleWikiUrl = "https://en.wikipedia.org/wiki/Apple_Inc.";
        try
        {
            Log.Information("Opening Apple wiki page for trial");
            Process.Start(new ProcessStartInfo { FileName = appleWikiUrl, UseShellExecute = true });
            _wikiTrialCompleted = true;
            UpdateExperimentExecutionUi();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to open Apple wiki page");
            MessageBox.Show("Failed to open Apple wiki page.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnWikiGame(object sender, RoutedEventArgs e)
    {
        if (_wikiGameCompleted && !ConfirmOverride("WikiGame already completed. Re-open it?"))
            return;

        Log.Information("Opening WikiGame window");
        var wikiGameWindow = new WikiGameWindow();
        wikiGameWindow.Closed += (_, _) =>
        {
            _wikiGameCompleted = true;
            UpdateExperimentExecutionUi();
        };
        wikiGameWindow.Show();
    }

    private void OnSusSurvey(object sender, RoutedEventArgs e)
    {
        if (_susSurveyCompleted && !ConfirmOverride("SUS survey already completed. Re-open it?"))
            return;

        var susUrl = $"https://survey.uu.nl/jfe/form/SV_sus?pid={Uri.EscapeDataString(_participantId)}";
        try
        {
            Log.Information("Opening SUS survey for participant {Pid}", _participantId);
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
        var progress = new ExperimentProgress();
        var trialWindow = new TrialTaskWindow(progress);
        trialWindow.Closed += (_, _) =>
        {
            _selectionTrialCompleted = true;
            UpdateExperimentExecutionUi();
        };
        trialWindow.Show();
    }

    private void OnSelectionTask(object sender, RoutedEventArgs e)
    {
        if (!_selectionTrialCompleted && !ConfirmOverride("Selection trial not completed yet. Start Selection Task anyway?"))
            return;
        if (_selectionTaskCompleted && !ConfirmOverride("Selection task already completed. Re-run it?"))
            return;
        
        Log.Information("Starting Selection Task");
        var progress = new ExperimentProgress();
        var taskWindow = new PrecisePointingTaskWindow(progress);
        taskWindow.Closed += (_, _) =>
        {
            _selectionTaskCompleted = true;
            UpdateExperimentExecutionUi();
        };
        taskWindow.Show();
    }

    private void OnAccuracyAssessment(object sender, RoutedEventArgs e)
    {
        if (_accuracyAssessmentCompleted && !ConfirmOverride("Accuracy assessment already completed. Re-run it?"))
            return;

        Log.Information("Starting Accuracy Assessment");
        var progress = new ExperimentProgress();
        var accuracyWindow = new AccuracyAssessmentWindow(progress);
        accuracyWindow.Closed += (_, _) =>
        {
            _accuracyAssessmentCompleted = true;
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
        LoggingManager.EndGazeLogging();
        Application.Current.Shutdown();
    }
}