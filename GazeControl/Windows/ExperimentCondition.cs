namespace GazeControl.Windows;

public enum ControllerEnum
{
    ZoomCenter,
    ZoomPad,
    ZoomPursuit
}

public class ExperimentCondition(ControllerEnum controllerName, string sizeOrder)
{
    public ControllerEnum ControllerName = controllerName;
    public string SizeOrder = sizeOrder;

    public static List<ExperimentCondition> GenerateExperimentConditionFromString(string value)
    {
        if (value.Length < 3)
            throw new ArgumentException("Input string must have at least 3 characters.");

        var sizeOrder = value.Length > 3 ? value[3..] : "";
        var list = new List<ExperimentCondition>(3);

        for (var i = 0; i < 3; i++)
        {
            var condition = value[i] switch
            {
                'A' => new ExperimentCondition(ControllerEnum.ZoomCenter, sizeOrder),
                'B' => new ExperimentCondition(ControllerEnum.ZoomPad, sizeOrder),
                'C' => new ExperimentCondition(ControllerEnum.ZoomPursuit, sizeOrder),
                _ => throw new ArgumentException($"Invalid character '{value[i]}' at position {i}")
            };

            list.Add(condition);
        }

        return list;
    }
}