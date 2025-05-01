using GazeControl.EyeTrackingProvider;

namespace GazeControl.Filter;

public interface IFilter
{
    static abstract ScreenPoint Filter(List<ScreenPoint> recentData);
}