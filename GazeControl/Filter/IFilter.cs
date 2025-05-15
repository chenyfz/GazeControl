using GazeControl.Screen;

namespace GazeControl.Filter;

public interface IFilter
{
    ScreenPoint Filter(List<ScreenPoint> recentData);
}