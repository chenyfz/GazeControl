using System.Windows;

namespace GazeControl.Windows.Tasks;

public partial class TrialTaskWindow : Window
{
    public TrialTaskWindow(ExperimentCondition condition)
    {
        InitializeComponent();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}