namespace GazeControl.Windows;

public enum ControllerEnum
{
    ZoomCenter,
    ZoomPad,
    ZoomPursuit
}

public class ExperimentCondition(ControllerEnum controllerName)
{
    public ControllerEnum ControllerName = controllerName;

    // Progress flags
    public bool TrialCompleted { get; private set; }
    public bool Task1Completed { get; private set; }
    public bool Task2Completed { get; private set; }
    public bool QuestionnaireCompleted { get; private set; }
    public bool AccuracyAssessmentCompleted { get; private set; }

    // Markers
    public void MarkTrialCompleted()
    {
        TrialCompleted = true;
    }

    public void MarkTask1Completed()
    {
        Task1Completed = true;
    }

    public void MarkTask2Completed()
    {
        Task2Completed = true;
    }

    public void MarkQuestionnaireCompleted()
    {
        QuestionnaireCompleted = true;
    }

    public void MarkAccuracyAssessmentCompleted()
    {
        AccuracyAssessmentCompleted = true;
    }

    public static List<ExperimentCondition> GenerateExperimentConditionFromString(string value)
    {
        if (value.Length < 3)
            throw new ArgumentException("Input string must have at least 3 characters.");

        var list = new List<ExperimentCondition>(3);

        for (var i = 0; i < 3; i++)
        {
            var condition = value[i] switch
            {
                'A' => new ExperimentCondition(ControllerEnum.ZoomCenter),
                'B' => new ExperimentCondition(ControllerEnum.ZoomPad),
                'C' => new ExperimentCondition(ControllerEnum.ZoomPursuit),
                _ => throw new ArgumentException($"Invalid character '{value[i]}' at position {i}")
            };

            list.Add(condition);
        }

        return list;
    }
}