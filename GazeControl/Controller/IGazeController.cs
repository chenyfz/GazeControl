namespace GazeControl.Controller;

public interface IGazeController
{
    public void Start();
    public void Stop();

    event EventHandler<ControllerEvent>? EventOccurred;

    // Called by experiment layer to force end of long press / magnify interaction
    void ForceCommit();
}