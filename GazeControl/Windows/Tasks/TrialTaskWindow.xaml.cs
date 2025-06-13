using System.Windows;

namespace GazeControl.Windows.Tasks;

public partial class TrialTaskWindow : Window
{
    private readonly ExperimentCondition _condition;
    private readonly ExperimentProgress _progress;

    public TrialTaskWindow(ExperimentCondition condition, ExperimentProgress progress)
    {
        InitializeComponent();
        _condition = condition;
        _progress = progress;
        _progress.BeginTask(condition, ExperimentProgress.SubTask.Trial);
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        _progress.EndTask(_condition, ExperimentProgress.SubTask.Trial);
        _condition.MarkTrialCompleted();
        Close();
    }
}