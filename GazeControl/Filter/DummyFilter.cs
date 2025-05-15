using GazeControl.Screen;

namespace GazeControl.Filter;

public class DummyFilter : IFilter
{
    public ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        return recentData[^1];
    }
}