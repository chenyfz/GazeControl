namespace GazeControl.Screen;

public struct ScreenInfo
{
    public int logicalScreenWidth;
    public int logicalScreenHeight;
    public int physicalScreenWidth;
    public int physicalScreenHeight;
    public double dpiScalingFactor;

    public ScreenInfo(int logicalScreenWidth, int logicalScreenHeight, int physicalScreenWidth,
        int physicalScreenHeight)
    {
        this.logicalScreenWidth = logicalScreenWidth;
        this.logicalScreenHeight = logicalScreenHeight;
        this.physicalScreenWidth = physicalScreenWidth;
        this.physicalScreenHeight = physicalScreenHeight;

        if (Math.Abs((double)physicalScreenWidth / logicalScreenWidth -
                     (double)physicalScreenHeight / logicalScreenHeight) > 0.0001)
            // todo better error handling
            Console.WriteLine("logic ratio does not equal to physical ratio");

        dpiScalingFactor = (double)physicalScreenWidth / logicalScreenWidth;
    }

    public bool Equals(ScreenInfo other)
    {
        return logicalScreenWidth == other.logicalScreenWidth &&
               logicalScreenHeight == other.logicalScreenHeight &&
               physicalScreenWidth == other.physicalScreenWidth &&
               physicalScreenHeight == other.physicalScreenHeight &&
               Math.Abs(dpiScalingFactor - other.dpiScalingFactor) < 0.0001;
    }

    public override bool Equals(object? obj)
    {
        return obj is ScreenInfo other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(logicalScreenWidth, logicalScreenHeight, physicalScreenWidth, physicalScreenHeight,
            dpiScalingFactor);
    }
}