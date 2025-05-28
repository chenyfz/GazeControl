using System.Windows;

namespace GazeControl.Windows;

public partial class ExperimentRecording : Window
{
    public ExperimentRecording()
    {
        InitializeComponent();
    }

    public string ParticipantId { get; private set; } = string.Empty;
    public string SessionId { get; private set; } = string.Empty;

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        ParticipantId = ParticipantIdTextBox.Text;
        SessionId = SessionIdTextBox.Text;

        if (string.IsNullOrWhiteSpace(ParticipantId) || string.IsNullOrWhiteSpace(SessionId))
        {
            MessageBox.Show("Participant ID and Session ID cannot be empty.", "Input Error", MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}