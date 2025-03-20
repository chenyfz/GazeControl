using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;

namespace GazeControl.Utils;

public class EyeTrackingDataUtils
{
    public static EyeTrackingData Shift(EyeTrackingData data, float driftXPercentage, float driftYPercentage)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        return new EyeTrackingData
        {
            Timestamp = data.Timestamp,
            PercentageX = data.PercentageX + driftXPercentage,
            PercentageY = data.PercentageY + driftYPercentage,
            LogicalX = data.LogicalX + (int)Math.Round(driftXPercentage * screenInfo.logicalScreenWidth),
            LogicalY = data.LogicalY + (int)Math.Round(driftYPercentage * screenInfo.logicalScreenHeight),
            PhysicalX = data.PhysicalX + (int)Math.Round(driftXPercentage * screenInfo.physicalScreenWidth),
            PhysicalY = data.PhysicalY + (int)Math.Round(driftYPercentage * screenInfo.physicalScreenHeight)
        };
    }
}