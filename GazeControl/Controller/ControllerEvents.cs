using GazeControl.Screen;

namespace GazeControl.Controller;

public enum ControllerEventKind
{
    Click,
    PressBegin,
    PressEnd,
    MagnifyBegin,
    MagnifyUpdate,
    MagnifyEnd,
    GazeStreaming,
    Cancel,
    Move
}

public record ControllerEvent
(
    ControllerEventKind Kind,
    DateTime            Timestamp,
    ScreenPoint?        ActionPoint   = null,
    ScreenPoint?        GazePoint     = null,
    double?             Magnification = null,
    ScreenPoint?        RefPoint      = null,
    GazePointRecord?    GazeSample    = null,
    object?             Extra         = null
); 