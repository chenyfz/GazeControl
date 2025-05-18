using GazeControl.Screen;

namespace GazeControl.Filter;

/// <summary>
///     For testing only, return the last item of recent data
/// </summary>
public class DummyFilter : IFilter
{
    public ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        return recentData[^1];
    }
}