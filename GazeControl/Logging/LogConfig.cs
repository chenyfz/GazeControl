using System.IO;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace GazeControl.Logging;

public static class LogConfig
{
    private const string FolderName = "GazeControl_Experiment_Data";
    private static string _currentParticipantId = string.Empty;
    private static string _currentSessionId = string.Empty;

    public static void Configure(string participantId, string sessionId)
    {
        _currentParticipantId = participantId;
        _currentSessionId = sessionId;

        ConfigLogger(participantId, sessionId);
    }

    public static void ReconfigureForNewSession(string newSessionId)
    {
        if (string.IsNullOrEmpty(_currentParticipantId))
            throw new InvalidOperationException(
                "Logger must be initially configured before reconfiguring for a new session.");

        Log.Information("Ending current session {OldSessionId} and starting new session {NewSessionId}",
            _currentSessionId, newSessionId);
        Log.CloseAndFlush();

        _currentSessionId = newSessionId;
        ConfigLogger(_currentParticipantId, newSessionId);
        Log.Information("Successfully switched to new session {NewSessionId} for participant {ParticipantId}",
            newSessionId, _currentParticipantId);
    }

    public static void ConfigLogger(string participantId, string sessionId)
    {
        var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var studyBaseDirectory = Path.Combine(documentsPath, FolderName);

        var participantDirectory = Path.Combine(studyBaseDirectory, $"Participant_{participantId}");

        Directory.CreateDirectory(participantDirectory);

        var verboseLogFileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_Verbose_P{participantId}_S{sessionId}_.jsonl";
        var verboseLogFilePath = Path.Combine(participantDirectory, verboseLogFileName);

        var infoLogFileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_Information_P{participantId}_S{sessionId}_.jsonl";
        var infoLogFilePath = Path.Combine(participantDirectory, infoLogFileName);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()

            // --- VERBOSE (and higher) logs ---
            .WriteTo.Logger(lc => lc
                .WriteTo.File(
                    new CompactJsonFormatter(),
                    verboseLogFilePath,
                    LogEventLevel.Verbose,
                    buffered: true,
                    flushToDiskInterval: TimeSpan.FromSeconds(5),
                    retainedFileCountLimit: null,
                    rollOnFileSizeLimit: false
                )
            )

            // --- Sink for INFORMATION (and higher) logs ---
            .WriteTo.Logger(lc => lc
                .WriteTo.File(
                    new CompactJsonFormatter(),
                    infoLogFilePath,
                    LogEventLevel.Information,
                    buffered: true,
                    flushToDiskInterval: TimeSpan.FromSeconds(5),
                    retainedFileCountLimit: null,
                    rollOnFileSizeLimit: false
                )
            )
            .WriteTo.Console(LogEventLevel.Information)
            .CreateLogger();

        Log.Information(
            "Logging initialized. Verbose logs: {VerboseLogFilePath}, Info logs: {InfoLogFilePath}",
            verboseLogFilePath, infoLogFilePath);
    }
}