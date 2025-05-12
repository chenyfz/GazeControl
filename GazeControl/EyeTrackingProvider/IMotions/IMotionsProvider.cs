using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider.IMotions;

public class IMotionsProvider: IEyeTrackingProvider
{
    public event Action<ScreenPoint>? EyeTrackingUpdate;
    public void Start()
    {
        _ = IMotionsEventListener.StartListening();
    }

    public void Stop()
    {

    }
}