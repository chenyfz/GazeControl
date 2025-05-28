using System.Windows;
using System.Windows.Media;
using GazeControl.Logging;
using Serilog;

namespace GazeControl.Windows;

public class ExperimentManager(MainWindow mainWindow)
{
    private string _currentLogParticipantId = string.Empty;
    private string _currentLogSessionId = string.Empty;
    private bool _isExperimentRecording;
    private string _participantId = string.Empty;
    private string _sessionId = string.Empty;

    public void ToggleExperimentRecording()
    {
        if (!_isExperimentRecording)
        {
            var experimentRecordingWindow = new ExperimentRecording { Owner = mainWindow };

            if (experimentRecordingWindow.ShowDialog() != true) return;
            
            _participantId = experimentRecordingWindow.ParticipantId;
            _sessionId = experimentRecordingWindow.SessionId;
            
            if (!StartRecordingInternal(_participantId, _sessionId)) return;
            
            mainWindow.ExperimentRecordingButton.Content = "Stop Experiment Recording";
            mainWindow.ExperimentRecordingButton.Background = Brushes.Red;
            mainWindow.ExperimentRecordingButton.Foreground = Brushes.White;
            _isExperimentRecording = true;
        }
        else
        {
            var result = MessageBox.Show("Are you sure you want to stop experiment recording?",
                "Confirm Stop Recording",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;
            
            StopRecordingInternal();
            mainWindow.ExperimentRecordingButton.Content = "Start Experiment Recording";
            mainWindow.ExperimentRecordingButton.Background = SystemColors.ControlBrush;
            mainWindow.ExperimentRecordingButton.Foreground = SystemColors.ControlTextBrush;
            _isExperimentRecording = false;
        }
    }

    private bool StartRecordingInternal(string participantId, string sessionId)
    {
        try
        {
            if (_currentLogParticipantId != participantId || _currentLogSessionId != sessionId)
            {
                if (_currentLogParticipantId != participantId)
                {
                    Log.Information("Configuring logger for new participant {ParticipantId} and session {SessionId}.",
                        participantId, sessionId);
                    LogConfig.Configure(participantId, sessionId);
                }
                else // Same participant, new session
                {
                    Log.Information(
                        "Reconfiguring logger for existing participant {ParticipantId} with new session {SessionId}.",
                        participantId, sessionId);
                    LogConfig.ReconfigureForNewSession(sessionId);
                }

                _currentLogParticipantId = participantId;
                _currentLogSessionId = sessionId;
            }
            else
            {
                Log.Information("Resuming logging for participant {ParticipantId}, session {SessionId}.", participantId,
                    sessionId);
            }

            Log.Information("Experiment recording started. {@LogEvent}",
                new ExperimentStartLogEvent(participantId, sessionId));
            return true;
        }
        catch (Exception ex)
        {
            var errorMessage =
                $"Critical error configuring logging for Participant ID: {participantId}, Session ID: {sessionId}.\n\nDetails: {ex.Message}\n\nThe application cannot continue without functioning logging and will now exit.";
            Log.Error(ex, "Logging configuration failed critically.");
            MessageBox.Show(errorMessage, "Critical Logging Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Log.CloseAndFlush();
            Application.Current.Shutdown(-1);
            return false;
        }
    }

    private void StopRecordingInternal()
    {
        if (string.IsNullOrEmpty(_currentLogParticipantId) || string.IsNullOrEmpty(_currentLogSessionId))
        {
            Log.Warning("StopRecordingInternal called but no active logging session found.");
            _participantId = string.Empty;
            _sessionId = string.Empty;
            return;
        }

        try
        {
            Log.Information("Experiment recording stopped. {@LogEvent}",
                new ExperimentStopLogEvent(_currentLogParticipantId, _currentLogSessionId));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to log experiment stop: {ex.Message}", "Logging Error", MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            _participantId = string.Empty;
            _sessionId = string.Empty;
        }
    }
}