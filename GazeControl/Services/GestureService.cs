using System.IO;
using System.Net.Sockets;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Windows;
using GazeControl.Filter;

namespace GazeControl.Services;

public enum GestureType
{
    NoHandDetected,
    RestingHand,
    PinchGesture,
    IndexAndThumbOpen
}

/// <summary>
///     Gesture recognition service that receives JSON messages over TCP from the Python hand-tracking process.
///     Supported messages:
///     - Gesture: {"gesture": "PINCH|REST|OPEN|NO_HAND", "dx": 0.1, "dy": -0.2}
///     - Event:   {"event": "RELEASE|HAND_DETECTED|NO_HAND_DETECTED"}
/// </summary>
public class GestureService : IDisposable
{
    private const string TCP_HOST = "127.0.0.1";
    private const int TCP_PORT = 65432;
    private const int RECONNECT_DELAY_MS = 5000; // 5 second reconnect interval
    private const int HAND_LOST_GRACE_MS = 300;

    // Singleton implementation
    private static GestureService? _instance;
    private static readonly object _lock = new();

    private readonly HandPositionFilter _handFilter = new();

    private CancellationTokenSource? _cancellationTokenSource;
    private bool _disposed;
    private bool _isRunning;

    // Timestamp of the last gesture change (used for logging only)
    private DateTime _lastGestureChangeUtc = DateTime.UtcNow;

    private DateTime _lastHandPresentUtc = DateTime.UtcNow;

    // Private constructor ensures access only through singleton
    private GestureService()
    {
    }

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

    public GestureType CurrentGesture { get; private set; } = GestureType.NoHandDetected;
    public bool IsConnected { get; private set; }

    /// <summary>
    ///     Returns true if a hand is currently detected.
    /// </summary>
    public bool HasHandDetected => CurrentGesture != GestureType.NoHandDetected;

    // Debug raw line logging (per message). Default false to avoid log spam.
    public bool EnableDebugLogs { get; set; } = false;

    /// <summary>
    ///     Latest hand position (palm-width units relative to image center).
    /// </summary>
    public float LastPosX { get; private set; }

    public float LastPosY { get; private set; }

    public void Dispose()
    {
        if (_disposed) return;

        Stop();
        _disposed = true;
    }

    /// <summary>
    ///     Fired when the hand position is updated (x, y).
    /// </summary>
    public event Action<float, float>? HandPositionUpdated;

    // Hand-presence events
    /// <summary>
    ///     Fired when a hand first appears.
    /// </summary>
    public event Action? HandAppeared;

    /// <summary>
    ///     Fired when the last hand disappears.
    /// </summary>
    public event Action? HandDisappeared;

    // Gesture-state events
    /// <summary>
    ///     Fired when the gesture type changes.
    /// </summary>
    public event Action<GestureType>? HandGestureChanged;

    // Special events
    /// <summary>
    ///     Fired when a gesture release (e.g., pinch release) is detected.
    /// </summary>
    public event Action? ReleaseDetected;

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
            IsConnected = false;
            using var client = new TcpClient();

            try
            {
                Log($"Connecting to gesture recognition service {TCP_HOST}:{TCP_PORT}...");
                await client.ConnectAsync(TCP_HOST, TCP_PORT, cancellationToken);
                IsConnected = true;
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

                    if (string.IsNullOrEmpty(line)) continue;

                    // Handle transition-only events like RELEASE
                    if (TryParseEvent(line, out var evt) && evt == "RELEASE")
                        Application.Current.Dispatcher.BeginInvoke(() =>
                        {
                            try
                            {
                                ReleaseDetected?.Invoke();
                            }
                            catch (Exception ex)
                            {
                                Log($"Error in ReleaseDetected handler: {ex.Message}");
                            }
                        });

                    var gestureType = ParseGestureType(line);

                    // Update the timestamp of the last detected hand
                    if (gestureType != GestureType.NoHandDetected)
                    {
                        _lastHandPresentUtc = DateTime.UtcNow;
                    }
                    else
                    {
                        var sinceLost = DateTime.UtcNow - _lastHandPresentUtc;
                        if (sinceLost.TotalMilliseconds < HAND_LOST_GRACE_MS)
                            // Allow brief hand-loss by keeping the previous gesture
                            gestureType = CurrentGesture;
                    }

                    if (CurrentGesture != gestureType)
                    {
                        var previousGesture = CurrentGesture;
                        CurrentGesture = gestureType;
                        _lastGestureChangeUtc = DateTime.UtcNow;

                        // Detect transition from Pinch to non-Pinch and trigger ReleaseDetected
                        if (previousGesture == GestureType.PinchGesture && gestureType != GestureType.PinchGesture)
                            Application.Current.Dispatcher.BeginInvoke(() =>
                            {
                                try
                                {
                                    Log("Triggering ReleaseDetected event (implicit)");
                                    ReleaseDetected?.Invoke();
                                }
                                catch (Exception ex)
                                {
                                    Log($"Error in ReleaseDetected handler: {ex.Message}");
                                }
                            });

                        Log($"Gesture changed from {previousGesture} to: {CurrentGesture}");

                        if (cancellationToken.IsCancellationRequested) break;

                        // Handle hand-presence events
                        var hadHand = previousGesture != GestureType.NoHandDetected;
                        var hasHand = gestureType != GestureType.NoHandDetected;

                        if (!hadHand && hasHand)
                            // From "no hand" to "hand present"
                            Application.Current.Dispatcher.BeginInvoke(() =>
                            {
                                try
                                {
                                    Log("Triggering HandAppeared event");
                                    HandAppeared?.Invoke();
                                }
                                catch (Exception ex)
                                {
                                    Log($"Error in HandAppeared handler: {ex.Message}");
                                }
                            });
                        else if (hadHand && !hasHand)
                            // From "hand present" to "no hand"
                            Application.Current.Dispatcher.BeginInvoke(() =>
                            {
                                try
                                {
                                    Log("Triggering HandDisappeared event");
                                    HandDisappeared?.Invoke();
                                }
                                catch (Exception ex)
                                {
                                    Log($"Error in HandDisappeared handler: {ex.Message}");
                                }
                            });

                        // Handle gesture-state change events
                        Application.Current.Dispatcher.BeginInvoke(() =>
                        {
                            try
                            {
                                Log($"Triggering HandGestureChanged event with gesture: {gestureType}");
                                HandGestureChanged?.Invoke(gestureType);
                            }
                            catch (Exception ex)
                            {
                                Log($"Error in HandGestureChanged handler: {ex.Message}");
                            }
                        });
                    }

                    // Parse and dispatch position updates (even if the gesture did not change)
                    if (TryParsePosition(line, out var x, out var y))
                    {
                        var filtered = _handFilter.Filter(new Vector2(x, y));
                        LastPosX = filtered.X;
                        LastPosY = filtered.Y;
                        Application.Current.Dispatcher.BeginInvoke(() =>
                        {
                            try
                            {
                                HandPositionUpdated?.Invoke(filtered.X, filtered.Y);
                            }
                            catch (Exception ex)
                            {
                                Log($"Error in HandPositionUpdated handler: {ex.Message}");
                            }
                        });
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

            IsConnected = false;

            // Wait before retrying
            if (_isRunning && !cancellationToken.IsCancellationRequested)
            {
                Log($"Will retry connection in {RECONNECT_DELAY_MS / 1000} seconds...");
                await Task.Delay(RECONNECT_DELAY_MS, cancellationToken);
            }
        }
    }

    private bool TryParseEvent(string message, out string? evt)
    {
        evt = null;
        if (string.IsNullOrEmpty(message) || message == "PING") return false;

        try
        {
            using var doc = JsonDocument.Parse(message);
            if (doc.RootElement.TryGetProperty("event", out var eventProp))
            {
                evt = eventProp.GetString();
                return !string.IsNullOrEmpty(evt);
            }
        }
        catch (JsonException ex)
        {
            Log($"Failed to parse event from message: {message}. Error: {ex.Message}");
        }

        return false;
    }

    private GestureType ParseGestureType(string message)
    {
        // Ignore heartbeat messages
        if (message == "PING") return CurrentGesture;

        try
        {
            using var doc = JsonDocument.Parse(message);

            // Prefer the "gesture" field
            if (doc.RootElement.TryGetProperty("gesture", out var gestureProp))
            {
                var gestureStr = gestureProp.GetString();
                return gestureStr switch
                {
                    "NO_HAND" => GestureType.NoHandDetected,
                    "PINCH" => GestureType.PinchGesture,
                    "REST" => GestureType.RestingHand,
                    "OPEN" => GestureType.IndexAndThumbOpen,
                    _ => GestureType.RestingHand // default to resting when a hand is present
                };
            }

            // Fallback to the "event" field if present
            if (doc.RootElement.TryGetProperty("event", out var eventProp))
            {
                var evt = eventProp.GetString();
                return evt switch
                {
                    "NO_HAND_DETECTED" => GestureType.NoHandDetected,
                    "HAND_DETECTED" => GestureType.RestingHand,
                    "PINCH" => GestureType.PinchGesture,
                    "HAND_OPEN" => GestureType.IndexAndThumbOpen,
                    "RESTING_HAND" => GestureType.RestingHand,
                    _ => CurrentGesture
                };
            }
        }
        catch (JsonException ex)
        {
            Log($"Failed to parse gesture from message: {message}. Error: {ex.Message}");
        }

        // Keep the current gesture if parsing fails
        return CurrentGesture;
    }

    /// <summary>
    ///     Extract hand coordinates from a JSON message.
    /// </summary>
    private static bool TryParsePosition(string message, out float x, out float y)
    {
        x = y = 0;
        if (message.Length < 2 || message == "PING") return false;

        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;
            if (root.TryGetProperty("dx", out var xProp) && root.TryGetProperty("dy", out var yProp))
                if (xProp.TryGetSingle(out x) && yProp.TryGetSingle(out y))
                    return true;
        }
        catch (JsonException ex)
        {
            // Suppress log spam on coordinate-parse failures
        }

        return false;
    }

    private void Log(string message)
    {
        Console.WriteLine($"[GestureService] {message}");
    }
}