namespace GazeControl.Utils;

public static class AnimationUtils
{
    public static float EaseOut(float t)
    {
        return EaseOutBase(t, 2f);
    }

    private static float EaseOutBase(float t, float exponent = 3f)
    {
        t = Math.Clamp(t, 0f, 1f);
        return 1f - MathF.Pow(1f - t, exponent);
    }

    public static float EaseOutCubic(float t)
    {
        return EaseOutBase(t);
    }

    public static float Linear(float t)
    {
        return t;
    }
}