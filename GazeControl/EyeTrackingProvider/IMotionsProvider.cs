using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using GazeControl.Screen;

namespace GazeControl.EyeTrackingProvider;

internal class IMotionsEvent
{
    public float GazeLeftX { get; set; }
    public float GazeLeftY { get; set; }
    public float GazeRightX { get; set; }
    public float GazeRightY { get; set; }
}

public class IMotionsProvider : IEyeTrackingProvider
{
    private IMotionsEvent? _bufferedEvent;
    private bool _isRunning;
    public event Action<ScreenPoint>? EyeTrackingUpdate;

    public void Start()
    {
        if (_isRunning) return;

        _isRunning = true;
        StartListening();
    }

    public void Stop()
    {
        _isRunning = false;
    }

    public void StartListening(string host = "127.0.0.1", int port = 8088)
    {
        Task.Run(async () =>
        {
            try
            {
                using var client = new TcpClient();
                try
                {
                    await client.ConnectAsync(host, port);
                    Console.WriteLine("Connected to IMotions Event Forwarding API");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Connection error: {ex.Message}");
                    return;
                }

                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8);

                while (!reader.EndOfStream && _isRunning)
                {
                    string? line;
                    try
                    {
                        line = await reader.ReadLineAsync();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Reading error: {ex.Message}");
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

                    if (gazeData == null) continue;

                    var isInvalidData = gazeData.GazeLeftX is 0 or -1 && gazeData.GazeLeftY is 0 or -1;

                    if (isInvalidData)
                    {
                        if (_bufferedEvent != null)
                            gazeData = _bufferedEvent;
                        else
                            continue;
                    }

                    var screenPoint = GenerateScreenPointBasedOnEventData(gazeData);
                    EyeTrackingUpdate?.Invoke(screenPoint);
                    _bufferedEvent = gazeData;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                _isRunning = false;
            }
        });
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
}