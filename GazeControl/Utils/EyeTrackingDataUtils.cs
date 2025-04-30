using GazeControl.EyeTrackingProvider;
using GazeControl.Screen;

namespace GazeControl.Utils;

public class EyeTrackingDataUtils
{
    public static EyeTrackingData ShiftByPercentage(EyeTrackingData data, float driftXPercentage,
        float driftYPercentage)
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

    public static EyeTrackingData GenerateByPercentage(float xPercentage, float yPercentage)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        return new EyeTrackingData
        {
            Timestamp = new DateTime(),
            PercentageX = xPercentage,
            PercentageY = yPercentage,
            LogicalX = (int)Math.Round(xPercentage * screenInfo.logicalScreenWidth),
            LogicalY = (int)Math.Round(yPercentage * screenInfo.logicalScreenHeight),
            PhysicalX = (int)Math.Round(xPercentage * screenInfo.physicalScreenWidth),
            PhysicalY = (int)Math.Round(yPercentage * screenInfo.physicalScreenHeight)
        };
    }
    
    // todo efficiency!
    public static EyeTrackingData GenerateByLogicalPixels(int logicalX, int logicalY)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        return GenerateByPercentage((float)logicalX / screenInfo.logicalScreenWidth,
            (float)logicalY / screenInfo.logicalScreenHeight);
    }
    
    // todo efficiency!
    public static EyeTrackingData GenerateByPhysicalPixels(int physicalX, int physicalY)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        return GenerateByPercentage((float)physicalX / screenInfo.physicalScreenWidth,
            (float)physicalY / screenInfo.physicalScreenHeight);
    }


    public static EyeTrackingData ShiftByPhysicalPixels(EyeTrackingData data, int driftX, int driftY)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        return new EyeTrackingData
        {
            Timestamp = data.Timestamp,
            PercentageX = data.PercentageX + (float)driftX / screenInfo.physicalScreenWidth,
            PercentageY = data.PercentageY + (float)driftY / screenInfo.physicalScreenHeight,
            LogicalX = data.LogicalX + (int)Math.Round(driftX / screenInfo.dpiScalingFactor),
            LogicalY = data.LogicalY + (int)Math.Round(driftY / screenInfo.dpiScalingFactor),
            PhysicalX = data.PhysicalX + driftX,
            PhysicalY = data.PhysicalY + driftY
        };
    }

    public static EyeTrackingData Scale(EyeTrackingData data, float scale)
    {
        return new EyeTrackingData
        {
            Timestamp = data.Timestamp,
            PercentageX = data.PercentageX * scale,
            PercentageY = data.PercentageY * scale,
            LogicalX = (int)(data.LogicalX * scale),
            LogicalY = (int)(data.LogicalY * scale),
            PhysicalX = (int)(data.PhysicalX * scale),
            PhysicalY = (int)(data.PhysicalY * scale)
        };
    }

    public static int GetLogicalByPhysical(int logical)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        return (int) screenInfo.dpiScalingFactor * logical;
    }

    public static EyeTrackingData Average(IEnumerable<EyeTrackingData> data)
    {
        var eyeData = data.ToList();
        return new EyeTrackingData
        {
            Timestamp = DateTime.Now,
            PhysicalX = (int)eyeData.Average(d => d.PhysicalX),
            PhysicalY = (int)eyeData.Average(d => d.PhysicalY),
            PercentageX = eyeData.Average(d => d.PercentageX),
            PercentageY = eyeData.Average(d => d.PercentageY),
            LogicalX = (int)eyeData.Average(d => d.LogicalX),
            LogicalY = (int)eyeData.Average(d => d.LogicalY)
        };
    }
}