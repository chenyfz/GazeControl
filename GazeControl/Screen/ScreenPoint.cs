using GazeControl.Screen;

public class ScreenPoint
{
    private ScreenPoint(float percentageX, float percentageY)
    {
        PercentageX = percentageX;
        PercentageY = percentageY;
    }

    public float PercentageX { get; }
    public float PercentageY { get; }

    public int LogicalX => (int)(PercentageX * ScreenInfoManager.Instance.CurrentScreenInfo.logicalScreenWidth);
    public int LogicalY => (int)(PercentageY * ScreenInfoManager.Instance.CurrentScreenInfo.logicalScreenHeight);

    public int PhysicalX => (int)(PercentageX * ScreenInfoManager.Instance.CurrentScreenInfo.physicalScreenWidth);
    public int PhysicalY => (int)(PercentageY * ScreenInfoManager.Instance.CurrentScreenInfo.physicalScreenHeight);

    public static ScreenPoint FromPercentage(float percentageX, float percentageY)
    {
        return new ScreenPoint(percentageX, percentageY);
    }

    public static ScreenPoint FromLogical(int logicalX, int logicalY)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        if (screenInfo.logicalScreenWidth == 0 || screenInfo.logicalScreenHeight == 0)
            throw new InvalidOperationException("ScreenInfo not set.");

        var px = (float)logicalX / screenInfo.logicalScreenWidth;
        var py = (float)logicalY / screenInfo.logicalScreenHeight;
        return new ScreenPoint(px, py);
    }

    public static ScreenPoint FromPhysical(int physicalX, int physicalY)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        if (screenInfo.physicalScreenWidth == 0 || screenInfo.physicalScreenHeight == 0)
            throw new InvalidOperationException("ScreenInfo not set.");

        var px = (float)physicalX / screenInfo.physicalScreenWidth;
        var py = (float)physicalY / screenInfo.physicalScreenHeight;
        return new ScreenPoint(px, py);
    }

    public static ScreenPoint Zero()
    {
        return new ScreenPoint(0f, 0f);
    }

    public static ScreenPoint operator +(ScreenPoint a, ScreenPoint b)
    {
        return new ScreenPoint(a.PercentageX + b.PercentageX, a.PercentageY + b.PercentageY);
    }

    public static ScreenPoint operator -(ScreenPoint a, ScreenPoint b)
    {
        return new ScreenPoint(a.PercentageX - b.PercentageX, a.PercentageY - b.PercentageY);
    }

    public static ScreenPoint operator *(ScreenPoint pt, float scale)
    {
        return new ScreenPoint(pt.PercentageX * scale, pt.PercentageY * scale);
    }

    public static ScreenPoint operator /(ScreenPoint pt, float scale)
    {
        if (scale == 0f)
            throw new DivideByZeroException("Cannot divide ScreenPoint by zero scale.");
        return new ScreenPoint(pt.PercentageX / scale, pt.PercentageY / scale);
    }


    public override string ToString()
    {
        return
            $"Percentage: ({PercentageX:F4}, {PercentageY:F4}) | Logical: ({LogicalX}, {LogicalY}) | Physical: ({PhysicalX}, {PhysicalY})";
    }
}