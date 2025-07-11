using System.IO;
using GazeControl.Screen;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace GazeControl.Logging;

public static class LogConfig
{
    private const string FolderName = "GazeControl_Experiment_Data";

    public static void Configure(string participantId)
    {
        ConfigLogger(participantId);
    }

    private static void ConfigLogger(string participantId)
    {
        var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var studyBaseDirectory = Path.Combine(documentsPath, FolderName);

        var participantDirectory = Path.Combine(studyBaseDirectory, $"Participant_{participantId}");

        Directory.CreateDirectory(participantDirectory);

        var infoLogFileName = $"Information_P{participantId}.jsonl";
        var infoLogFilePath = Path.Combine(participantDirectory, infoLogFileName);

        Log.Logger = new LoggerConfiguration()
            .Enrich.WithProperty("ParticipantId", participantId)
            .Destructure.ByTransforming<ScreenPoint>(p => new { x = p.PercentageX, y = p.PercentageY })
            .MinimumLevel.Information()
            .WriteTo.File(
                new CompactJsonFormatter(),
                infoLogFilePath,
                LogEventLevel.Information,
                buffered: true,
                flushToDiskInterval: TimeSpan.FromSeconds(5),
                retainedFileCountLimit: null,
                rollOnFileSizeLimit: false
            )
            .WriteTo.Console(LogEventLevel.Information)
            .CreateLogger();

        Log.Information(
            "Logging initialized. Info logs will be written to {InfoLogFilePath}",
            infoLogFilePath);
    }
}