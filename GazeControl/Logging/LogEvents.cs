using GazeControl.Screen;

namespace GazeControl.Logging;

public enum GazeControlLogEventType
{
    GazeUpdate,
    ExperimentStart,
    ExperimentStop
}

public class GazeUpdateLogEvent(GazePointRecord gazePointRecord) : BaseLogEvent(GazeControlLogEventType.GazeUpdate)
{
    public GazePointRecord GazePointRecord { get; } = gazePointRecord;
}

public class ExperimentStartLogEvent(string participantId, string sessionId)
    : BaseLogEvent(GazeControlLogEventType.ExperimentStart)
{
    public string ParticipantId { get; } = participantId;
    public string SessionId { get; } = sessionId;
}

public class ExperimentStopLogEvent(string participantId, string sessionId)
    : BaseLogEvent(GazeControlLogEventType.ExperimentStop)
{
    public string ParticipantId { get; } = participantId;
    public string SessionId { get; } = sessionId;
}