using GazeControl.EyeTrackingProvider;
using GazeControl.Utils;

namespace GazeControl.Filter;

public abstract class SimpleAverageFilter : IFilter
{
    public static EyeTrackingData Filter(List<EyeTrackingData> recentData)
    {
        return EyeTrackingDataUtils.Average(recentData);
    }
}