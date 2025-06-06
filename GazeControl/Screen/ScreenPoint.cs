namespace GazeControl.Screen;

public class ScreenPoint
{
    private ScreenPoint(float percentageX, float percentageY)
    {
        PercentageX = percentageX;
        PercentageY = percentageY;
    }

    public float PercentageX { get; }
    public float PercentageY { get; }

    public int LogicalX =>
        (int)Math.Round(PercentageX * ScreenInfoManager.Instance.CurrentScreenInfo.LogicalScreenWidth);

    public int LogicalY =>
        (int)Math.Round(PercentageY * ScreenInfoManager.Instance.CurrentScreenInfo.LogicalScreenHeight);

    public int PhysicalX =>
        (int)Math.Round(PercentageX * ScreenInfoManager.Instance.CurrentScreenInfo.PhysicalScreenWidth);

    public int PhysicalY =>
        (int)Math.Round(PercentageY * ScreenInfoManager.Instance.CurrentScreenInfo.PhysicalScreenHeight);

    public static ScreenPoint FromPercentage(float percentageX, float percentageY)
    {
        return new ScreenPoint(percentageX, percentageY);
    }

    public static ScreenPoint ScreenCenter()
    {
        return new ScreenPoint(0.5f, 0.5f);
    }

    public static ScreenPoint FromLogical(int logicalX, int logicalY)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        if (screenInfo.LogicalScreenWidth == 0 || screenInfo.LogicalScreenHeight == 0)
            throw new InvalidOperationException("ScreenInfo not set.");

        var px = (float)logicalX / screenInfo.LogicalScreenWidth;
        var py = (float)logicalY / screenInfo.LogicalScreenHeight;
        return new ScreenPoint(px, py);
    }

    public static ScreenPoint FromPhysical(int physicalX, int physicalY)
    {
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;
        if (screenInfo.PhysicalScreenWidth == 0 || screenInfo.PhysicalScreenHeight == 0)
            throw new InvalidOperationException("ScreenInfo not set.");

        var px = (float)physicalX / screenInfo.PhysicalScreenWidth;
        var py = (float)physicalY / screenInfo.PhysicalScreenHeight;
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

    public int PhysicalLengthSquare()
    {
        return PhysicalX * PhysicalX + PhysicalY * PhysicalY;
    }

    public int LogicalLengthSquare()
    {
        return LogicalX * LogicalX + LogicalY * LogicalY;
    }

    public double LogicalLength()
    {
        return Math.Sqrt(LogicalLengthSquare());
    }
}