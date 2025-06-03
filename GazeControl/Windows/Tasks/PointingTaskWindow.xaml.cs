using System.Windows;

namespace GazeControl.Windows.Tasks;

public partial class PointingTaskWindow : Window
{
    public PointingTaskWindow(ExperimentCondition condition)
    {
        InitializeComponent();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}