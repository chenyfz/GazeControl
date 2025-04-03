using GazeControl.EyeTrackingProvider;

namespace GazeControl.Filter;

public abstract class SimpleAverageFilter : IFilter
{
    public static EyeTrackingData Filter(List<EyeTrackingData> recentData)
    {
        return new EyeTrackingData
        {
            Timestamp = DateTime.Now,
            PhysicalX = (int)recentData.Average(d => d.PhysicalX),
            PhysicalY = (int)recentData.Average(d => d.PhysicalY),
            PercentageX = recentData.Average(d => d.PercentageX),
            PercentageY = recentData.Average(d => d.PercentageY),
            LogicalX = (int)recentData.Average(d => d.LogicalX),
            LogicalY = (int)recentData.Average(d => d.LogicalY)
        };
    }
}