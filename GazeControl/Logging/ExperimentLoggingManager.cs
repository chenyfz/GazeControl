namespace GazeControl.Logging;

public static class ExperimentLoggingManager
{
    private static int _enableRefCount;

    public static bool IsGazeLoggingEnabled => _enableRefCount > 0;

    public static void BeginGazeLogging()
    {
        Interlocked.Increment(ref _enableRefCount);
    }

    public static void EndGazeLogging()
    {
        var newValue = Interlocked.Decrement(ref _enableRefCount);
        if (newValue < 0)
            Interlocked.Exchange(ref _enableRefCount, 0);
    }

    public static IDisposable CreateLoggingScope()
    {
        BeginGazeLogging();
        return new Scope();
    }

    private sealed class Scope : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            EndGazeLogging();
            _disposed = true;
        }
    }
}