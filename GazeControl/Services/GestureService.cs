using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using GazeControl.Screen;

namespace GazeControl.Services;

public enum GestureType
{
    NoHandDetected,
    HandDetected,
    PinchGesture,
    RestingHand,
    IndexAndThumbOpen
}

public class GestureService : IDisposable
{
    private const string TCP_HOST = "127.0.0.1";
    private const int TCP_PORT = 65432;
    private const int RECONNECT_DELAY_MS = 5000; // 5 second reconnect interval

    private CancellationTokenSource? _cancellationTokenSource;
    private bool _disposed;
    private bool _isRunning;
    private bool _isConnected;

    // Singleton implementation
    private static GestureService? _instance;
    private static readonly object _lock = new object();

    public static GestureService Instance
    {
        get
        {
            lock (_lock)
            {
                return _instance ??= new GestureService();
            }
        }
    }

    // 只保留指定的事件
    public event Action? HandLost;
    public event Action? HandDetected;
    public event Action? PinchDetected;
    public event Action? RestingHandDetected;
    public event Action? IndexAndThumbOpenDetected;
    
    public GestureType CurrentGesture { get; private set; } = GestureType.NoHandDetected;
    public bool IsConnected => _isConnected;
    public bool EnableDebugLogs { get; set; } = true;

    // Private constructor ensures access only through singleton
    private GestureService()
    {
    }

    public void Start()
    {
        if (_isRunning) return;

        _cancellationTokenSource = new CancellationTokenSource();
        _isRunning = true;
        Task.Run(() => StartListening(_cancellationTokenSource.Token));
        Log("GestureService started.");
    }

    public void Stop()
    {
        if (!_isRunning) return;

        _isRunning = false;
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;

        Log("GestureService stopped.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        
        Stop();
        _disposed = true;
    }

    // Reset singleton instance, mainly for testing
    public static void ResetInstance()
    {
        lock (_lock)
        {
            _instance?.Dispose();
            _instance = null;
        }
    }

    private async Task StartListening(CancellationToken cancellationToken)
    {
        while (_isRunning && !cancellationToken.IsCancellationRequested)
        {
            _isConnected = false;
            using var client = new TcpClient();
            
            try
            {
                Log($"Connecting to gesture recognition service {TCP_HOST}:{TCP_PORT}...");
                await client.ConnectAsync(TCP_HOST, TCP_PORT, cancellationToken);
                _isConnected = true;
                Log("Connected to gesture recognition service!");

                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8);

                while (_isRunning && !cancellationToken.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync(cancellationToken);
                    if (line == null)
                    {
                        Log("Gesture recognition stream ended, reconnecting");
                        break;
                    }

                    // Log raw received data
                    if (EnableDebugLogs)
                    {
                        Log($"Received: {line}");
                    }

                    if (string.IsNullOrEmpty(line)) continue;

                    var gestureType = ParseGestureType(line);
                    
                    if (CurrentGesture != gestureType)
                    {
                        CurrentGesture = gestureType;
                        Log($"Gesture changed to: {CurrentGesture}");
                        
                        if (cancellationToken.IsCancellationRequested) break;
                        
                        // 简化的事件触发逻辑
                        try
                        {
                            switch (gestureType)
                            {
                                case GestureType.NoHandDetected:
                                    HandLost?.Invoke();
                                    break;
                                case GestureType.HandDetected:
                                    HandDetected?.Invoke();
                                    break;
                                case GestureType.PinchGesture:
                                    PinchDetected?.Invoke();
                                    break;
                                case GestureType.RestingHand:
                                    RestingHandDetected?.Invoke();
                                    break;
                                case GestureType.IndexAndThumbOpen:
                                    IndexAndThumbOpenDetected?.Invoke();
                                    break;
                            }
                        }
                        catch (Exception ex)
                        {
                            Log($"Error in event handler: {ex.Message}");
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return; // Normal cancellation
            }
            catch (Exception ex)
            {
                Log($"Connection error: {ex.Message}");
            }

            _isConnected = false;
            
            // Wait before retrying
            if (_isRunning && !cancellationToken.IsCancellationRequested)
            {
                Log($"Will retry connection in {RECONNECT_DELAY_MS/1000} seconds...");
                await Task.Delay(RECONNECT_DELAY_MS, cancellationToken);
            }
        }
    }

    private GestureType ParseGestureType(string gestureString)
    {
        return gestureString switch
        {
            "No Hand Detected" => GestureType.NoHandDetected,
            "Hand Detected" => GestureType.HandDetected,
            "Pinch Gesture" => GestureType.PinchGesture,
            "Resting Hand" => GestureType.RestingHand,
            "Index and Thumb Open" => GestureType.IndexAndThumbOpen,
            _ => GestureType.NoHandDetected
        };
    }
    
    private void Log(string message)
    {
        Console.WriteLine($"[GestureService] {message}");
    }
} 