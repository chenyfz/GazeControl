using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Filter;

public class SimpleAverageFilter : IFilter
{
    public ScreenPoint Filter(List<ScreenPoint> recentData)
    {
        return EyeTrackingDataUtils.Average(recentData);
    }
}