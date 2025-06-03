using System.Windows;

namespace GazeControl.Windows.Tasks;

public partial class FormFillingTaskWindow : Window
{
    public FormFillingTaskWindow(ExperimentCondition condition)
    {
        InitializeComponent();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}