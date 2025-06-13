namespace GazeControl.Controller;

public interface IGazeController
{
    public void Start();
    public void Stop();

    event EventHandler<ControllerEvent>? EventOccurred;
}