using GazeControl.EyeTrackingProvider;
using GazeControl.Utils;

namespace GazeControl.Filter;

public abstract class SimpleAverageFilter : IFilter
{
    public static ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        return EyeTrackingDataUtils.Average(recentData);
    }
}