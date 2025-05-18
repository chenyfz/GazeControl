using System.Globalization;
using System.Windows.Controls;

namespace GazeControl.Utils;

public static class InputUtils
{
    public static float GetFloatFromInput(TextBox textBox, float currentValue, bool positiveOnly = false)
    {
        if (!float.TryParse(textBox.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
                out var parsedValue) || (positiveOnly && parsedValue <= 0)) return currentValue;
        return parsedValue;
    }

    public static int GetIntFromInput(TextBox textBox, int currentValue, bool nonNegativeOnly = false,
        bool positiveOnly = false)
    {
        if (!int.TryParse(textBox.Text, out var parsedValue) || (positiveOnly && parsedValue <= 0) ||
            (nonNegativeOnly && parsedValue < 0)) return currentValue;
        return parsedValue;
    }

    public static double GetDoubleFromInput(TextBox textBox, double currentValue, bool positiveOnly = false)
    {
        if (!double.TryParse(textBox.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
                out var parsedValue) || (positiveOnly && parsedValue <= 0)) return currentValue;
        return parsedValue;
    }
}