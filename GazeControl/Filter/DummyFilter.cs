using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Filter;

public abstract class DummyFilter : IFilter
{
    public static ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        return recentData[^1];
    }
}