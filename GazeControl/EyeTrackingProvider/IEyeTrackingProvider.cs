using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider;

public interface IEyeTrackingProvider : IDisposable
{
    public event Action<ScreenPoint> EyeTrackingUpdate;

    public void Start();

    public void Stop();
}