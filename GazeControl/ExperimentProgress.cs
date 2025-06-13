using GazeControl.Logging;
using GazeControl.Windows;

namespace GazeControl;

public class ExperimentProgress(List<ExperimentCondition> conditions)
{
    public enum SubTask
    {
        Trial,
        PrecisePointing,
        FastPointing
    }

    private readonly Dictionary<ExperimentCondition, ConditionProgress> _progressMap =
        conditions.ToDictionary(c => c, _ => new ConditionProgress());

    public bool IsValidationComplete { get; private set; }

    public bool IsExperimentCompleted => _progressMap.Values.All(cp => cp.IsConditionCompleted);

    public void MarkValidationCompleted()
    {
        IsValidationComplete = true;
    }

    public void MarkTaskCompleted(ExperimentCondition condition, SubTask task)
    {
        if (_progressMap.TryGetValue(condition, out var cp))
            cp.MarkTaskCompleted(task);
    }

    public bool IsTaskCompleted(ExperimentCondition condition, SubTask task)
    {
        return _progressMap.TryGetValue(condition, out var cp) && cp.IsTaskCompleted(task);
    }

    public bool IsConditionCompleted(ExperimentCondition condition)
    {
        return _progressMap.TryGetValue(condition, out var cp) && cp.IsConditionCompleted;
    }

    public void BeginTask(ExperimentCondition condition, SubTask task)
    {
        if (task is not SubTask.Trial)
            ExperimentLoggingManager.BeginGazeLogging();
    }

    public void EndTask(ExperimentCondition condition, SubTask task)
    {
        MarkTaskCompleted(condition, task);
        if (task is not SubTask.Trial)
            ExperimentLoggingManager.EndGazeLogging();
    }

    public IDisposable CreateTaskScope(ExperimentCondition condition, SubTask task)
    {
        BeginTask(condition, task);
        return new TaskScope(this, condition, task);
    }

    private class ConditionProgress
    {
        private readonly HashSet<SubTask> _completedTasks = [];

        public bool IsConditionCompleted => _completedTasks.Count == Enum.GetNames<SubTask>().Length;

        public bool IsTaskCompleted(SubTask task)
        {
            return _completedTasks.Contains(task);
        }

        public void MarkTaskCompleted(SubTask task)
        {
            _completedTasks.Add(task);
        }
    }

    private sealed class TaskScope(ExperimentProgress owner, ExperimentCondition cond, SubTask t) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            owner.EndTask(cond, t);
            _disposed = true;
        }
    }
}