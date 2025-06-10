using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider;

internal class IMotionsEvent
{
    public string SampleName { get; init; }
    public float GazeLeftX { get; init; }
    public float GazeLeftY { get; init; }
    public float GazeRightX { get; init; }
    public float GazeRightY { get; init; }
}

public class IMotionsProvider : IEyeTrackingProvider, IDisposable
{
    private IMotionsEvent? _bufferedEvent;
    private CancellationTokenSource? _cancellationTokenSource;
    private bool _disposed;
    private bool _isRunning;
    private readonly SynchronizationContext? _synchronizationContext;

    public IMotionsProvider()
    {
        _synchronizationContext = SynchronizationContext.Current;
    }

    public event Action<ScreenPoint>? EyeTrackingUpdate;

    public void Start()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(IMotionsProvider));
        if (_isRunning) return;

        _cancellationTokenSource = new CancellationTokenSource();
        _isRunning = true;
        Task.Run(() => StartListening(_cancellationTokenSource.Token));
    }

    public void Stop()
    {
        if (!_isRunning && _cancellationTokenSource == null) return;

        _isRunning = false;

        try
        {
            _cancellationTokenSource?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Ignore if already disposed
        }

        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;

        Console.WriteLine("IMotionsProvider stopped.");
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private async Task StartListening(CancellationToken cancellationToken, string host = "127.0.0.1", int port = 8088)
    {
        try
        {
            using var client = new TcpClient();
            try
            {
                await client.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
                Console.WriteLine("Connected to IMotions Event Forwarding API");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Connection attempt was canceled.");
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Connection error: {ex.Message}");
                return;
            }

            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);

            while (_isRunning && !cancellationToken.IsCancellationRequested)
            {
                string? line;
                try
                {
                    line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);

                    if (line == null)
                    {
                        Console.WriteLine("IMotions stream ended.");
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    Console.WriteLine("IMotions listening task was canceled during read.");
                    break;
                }
                catch (IOException ex)
                {
                    Console.WriteLine($"IMotions reading error (IO): {ex.Message}");
                    if (!_isRunning || cancellationToken.IsCancellationRequested) break;
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Reading error: {ex.Message}");
                    if (!_isRunning || cancellationToken.IsCancellationRequested) break;
                    continue;
                }

                if (string.IsNullOrEmpty(line)) continue;

                IMotionsEvent? gazeData;
                try
                {
                    gazeData = JsonSerializer.Deserialize<IMotionsEvent>(line);
                }
                catch (JsonException ex)
                {
                    Console.WriteLine($"JSON parsing error: {ex.Message}");
                    continue;
                }

                if (gazeData is not { SampleName: "EyeData" }) continue;

                var isInvalidData = gazeData.GazeLeftX is 0 or -1 && gazeData.GazeLeftY is 0 or -1;

                if (isInvalidData)
                {
                    if (_bufferedEvent != null)
                        gazeData = _bufferedEvent;
                    else
                        continue;
                }

                var screenPoint = GenerateScreenPointBasedOnEventData(gazeData);
                if (cancellationToken.IsCancellationRequested) break;
                _synchronizationContext?.Post(d => EyeTrackingUpdate?.Invoke((ScreenPoint)d!), screenPoint);
                _bufferedEvent = gazeData;
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("[IMotions Provider] Task was canceled.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[IMotions Provider] Error in listener task: {ex.Message}");
        }
        finally
        {
            _isRunning = false;
            Console.WriteLine("[IMotions Provider] Listener task finished.");
        }
    }

    private ScreenPoint GenerateScreenPointBasedOnEventData(IMotionsEvent e)
    {
        var leftX = e.GazeLeftX;
        var leftY = e.GazeLeftY;
        var rightX = e.GazeRightX;
        var rightY = e.GazeRightY;

        var useAverage = !(leftX is 0 or -1 || leftY is 0 or -1 || rightX is 0 or -1 || rightY is 0 or -1);

        if (useAverage) return ScreenPoint.FromPhysical((int)(0.5 * (leftX + rightX)), (int)(0.5 * (leftY + rightY)));

        if (!(leftX is 0 or -1 || leftY is 0 or -1)) return ScreenPoint.FromPhysical((int)leftX, (int)leftY);

        if (!(rightX is 0 or -1 || rightY is 0 or -1)) return ScreenPoint.FromPhysical((int)rightX, (int)rightY);

        return ScreenPoint.Zero();
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                Stop();

                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }

            _bufferedEvent = null;
            _disposed = true;
        }
    }
}