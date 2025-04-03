using GazeControl.EyeTrackingProvider;

namespace GazeControl.Filter;

public interface IFilter
{
    static abstract EyeTrackingData Filter(List<EyeTrackingData> recentData);
}