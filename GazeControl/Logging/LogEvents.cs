using GazeControl.Screen;

namespace GazeControl.Logging;

public enum GazeControlLogEventType
{
    GazeUpdate
}

public class GazeUpdateLogEvent(GazePointRecord gazePointRecord) : BaseLogEvent(GazeControlLogEventType.GazeUpdate)
{
    public GazePointRecord GazePointRecord = gazePointRecord;
}