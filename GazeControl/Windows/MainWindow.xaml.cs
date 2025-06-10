using System.Windows;
using GazeControl.Windows.Tasks;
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
    private bool _accuracyAssessmentCompleted;
    private int _currentMethodIndex;

    // Experiment state management
    private ExperimentState _currentState = ExperimentState.ConditionInput;
    private List<ExperimentCondition> _experimentConditions = [];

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
            _currentState = ExperimentState.AccuracyAssessment;
            UpdateUi();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"{ex.Message}\n",
                "Input Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        var pointTest = new PointingTaskWindow(ExperimentCondition.GenerateExperimentConditionFromString("ABC12")[0]);
        pointTest.Show();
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
        var currentMethod = _experimentConditions[_currentMethodIndex];
        MethodTitleText.Text = $"Method ({_currentMethodIndex + 1}/3): ";

        if (_currentMethodIndex >= 2)
        {
            NextMethodButton.Visibility = Visibility.Collapsed;
            FinishButton.Visibility = Visibility.Visible;
        }
        else
        {
            NextMethodButton.Visibility = Visibility.Visible;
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
        UpdateUi();
    }

    private void OnTrialTask(object sender, RoutedEventArgs e)
    {
        Log.Information("Trial task started for method {MethodIndex} ({Method})",
            _currentMethodIndex + 1, _experimentConditions[_currentMethodIndex].ControllerName);
        var trialWindow = new TrialTaskWindow(_experimentConditions[_currentMethodIndex]);
        trialWindow.Show();
    }

    private void OnPointingTask(object sender, RoutedEventArgs e)
    {
        Log.Information("Pointing task started for method {MethodIndex} ({Method})",
            _currentMethodIndex + 1, _experimentConditions[_currentMethodIndex].ControllerName);
        var pointingWindow = new PointingTaskWindow(_experimentConditions[_currentMethodIndex]);
        pointingWindow.Show();
    }

    private void OnFormFillingTask(object sender, RoutedEventArgs e)
    {
        Log.Information("Form filling task started for method {MethodIndex} ({Method})",
            _currentMethodIndex + 1, _experimentConditions[_currentMethodIndex].ControllerName);
        var formFillingWindow = new FormFillingTaskWindow(_experimentConditions[_currentMethodIndex]);
        formFillingWindow.Show();
    }

    private void OnNextMethod(object sender, RoutedEventArgs e)
    {
        if (_currentMethodIndex >= 2) return;

        var currentMethod = _experimentConditions[_currentMethodIndex].ControllerName;
        Log.Information("Completed method {MethodIndex} ({Method}), moving to next method",
            _currentMethodIndex + 1, currentMethod);
        _currentMethodIndex++;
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
}