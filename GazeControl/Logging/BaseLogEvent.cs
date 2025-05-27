namespace GazeControl.Logging;

public abstract class BaseLogEvent(GazeControlLogEventType eventType)
{
    public GazeControlLogEventType EventType { get; } = eventType;
}