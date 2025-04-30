namespace GazeControl.Utils;

public static class AnimationUtils
{
    public static float EaseOutCubic(float t)
    {
        return 1 - (float)Math.Pow(1 - t, 3);
    }
    
    public static float Linear(float t)
    {
        return t;
    }
}