using System.Windows;

namespace GazeControl.Windows.Tasks;

public partial class FormFillingTaskWindow : Window
{
    public FormFillingTaskWindow(ExperimentCondition condition)
    {
        InitializeComponent();
        // Optionally, set the selected date for the DatePicker if it needs to be dynamic
        // Example: DatePickerControlName.SelectedDate = DateTime.Now; 
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        // For now, simply close the window.
        // Later, this can be expanded to collect form data.
        Close();
    }
}