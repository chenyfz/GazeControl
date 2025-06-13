using System.Windows;

namespace GazeControl.Windows.Tasks;

public partial class FastPointingTaskWindow : Window
{
    private readonly ExperimentCondition _condition;
    private readonly ExperimentProgress _progress;

    public FastPointingTaskWindow(ExperimentCondition condition, ExperimentProgress progress)
    {
        InitializeComponent();
        _condition = condition;
        _progress = progress;
        _progress.BeginTask(condition, ExperimentProgress.SubTask.FastPointing);
        // Optionally, set the selected date for the DatePicker if it needs to be dynamic
        // Example: DatePickerControlName.SelectedDate = DateTime.Now; 
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        _progress.EndTask(_condition, ExperimentProgress.SubTask.FastPointing);
        _condition.MarkTask2Completed();
        Close();
    }

    private void SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        _progress.EndTask(_condition, ExperimentProgress.SubTask.FastPointing);
        _condition.MarkTask2Completed();
        Close();
    }
}