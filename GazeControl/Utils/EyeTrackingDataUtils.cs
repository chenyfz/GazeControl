using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;

namespace GazeControl.Utils;

public static class EyeTrackingDataUtils
{
    public static ScreenPoint Average(IEnumerable<ScreenPoint> data)
    {
        var eyeData = data.ToList();
        return ScreenPoint.FromPercentage(
            eyeData.Average(d => d.PercentageX),
            eyeData.Average(d => d.PercentageY));
    }
}