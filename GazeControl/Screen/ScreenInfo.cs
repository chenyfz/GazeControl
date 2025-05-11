namespace GazeControl.Screen;

public readonly struct ScreenInfo
{
    public readonly int LogicalScreenWidth;
    public readonly int LogicalScreenHeight;
    public readonly int PhysicalScreenWidth;
    public readonly int PhysicalScreenHeight;

    /// <summary>
    ///     = Physical / Logical
    /// </summary>
    public readonly double DpiScalingFactor;

    public ScreenInfo(int logicalScreenWidth, int logicalScreenHeight, int physicalScreenWidth,
        int physicalScreenHeight)
    {
        LogicalScreenWidth = logicalScreenWidth;
        LogicalScreenHeight = logicalScreenHeight;
        PhysicalScreenWidth = physicalScreenWidth;
        PhysicalScreenHeight = physicalScreenHeight;

        if (Math.Abs((double)physicalScreenWidth / logicalScreenWidth -
                     (double)physicalScreenHeight / logicalScreenHeight) > 0.05)
            Console.WriteLine("[Screen Info]: Warning: Logic ratio does not equal to physical ratio");

        DpiScalingFactor = (double)physicalScreenWidth / logicalScreenWidth;
    }

    public bool Equals(ScreenInfo other)
    {
        return LogicalScreenWidth == other.LogicalScreenWidth &&
               LogicalScreenHeight == other.LogicalScreenHeight &&
               PhysicalScreenWidth == other.PhysicalScreenWidth &&
               PhysicalScreenHeight == other.PhysicalScreenHeight &&
               Math.Abs(DpiScalingFactor - other.DpiScalingFactor) < 0.0001;
    }

    public override bool Equals(object? obj)
    {
        return obj is ScreenInfo other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(LogicalScreenWidth, LogicalScreenHeight, PhysicalScreenWidth, PhysicalScreenHeight,
            DpiScalingFactor);
    }

    public static bool operator ==(ScreenInfo left, ScreenInfo right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ScreenInfo left, ScreenInfo right)
    {
        return !(left == right);
    }
}