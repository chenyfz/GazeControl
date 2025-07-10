using GazeControl.Logging;
using GazeControl.Windows;

namespace GazeControl;

public class ExperimentProgress
{
    public enum SubTask
    {
        Trial,
        PrecisePointing,
        FastPointing,
        AccuracyAssessment
    }

    private readonly ConditionProgress _progress = new();

    public bool IsValidationComplete { get; private set; }

    public bool IsExperimentCompleted => _progress.IsConditionCompleted;

    public void MarkValidationCompleted()
    {
        IsValidationComplete = true;
    }

    public void MarkTaskCompleted(SubTask task)
    {
        _progress.MarkTaskCompleted(task);
    }

    public bool IsTaskCompleted(SubTask task)
    {
        return _progress.IsTaskCompleted(task);
    }

    public bool IsConditionCompleted()
    {
        return _progress.IsConditionCompleted;
    }

    public void BeginTask(SubTask task)
    {
        if (task is not SubTask.Trial)
            LoggingManager.BeginGazeLogging();
    }

    public void EndTask(SubTask task)
    {
        MarkTaskCompleted(task);
        if (task is not SubTask.Trial)
            LoggingManager.EndGazeLogging();
    }

    public IDisposable CreateTaskScope(SubTask task)
    {
        BeginTask(task);
        return new TaskScope(this, task);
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

    private sealed class TaskScope(ExperimentProgress owner, SubTask t) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            owner.EndTask(t);
            _disposed = true;
        }
    }
}