namespace GazeControl.Utils;

public static class FloatUtils
{
    private const double Tolerance = 1e-6;

    public static bool FloatEquals(float a, float b)
    {
        return Math.Abs(a - b) < Tolerance;
    }
    
    public static bool FloatEquals(double a, double b)
    {
        return Math.Abs(a - b) < Tolerance;
    }
}