using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Filter;

/// <summary>
///     For testing only, simply average everything, super smooth and laggy
/// </summary>
public class SimpleAverageFilter : IFilter
{
    public ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        return EyeTrackingDataUtils.Average(recentData);
    }
}