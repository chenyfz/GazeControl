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
    public event Action<ScreenPoint>? EyeTrackingUpdate;
    private IMotionsEvent? _bufferedEvent = null;

    public void Start()
    {
        StartListening();
    }

    public void Stop()
    {
    }

    public void StartListening(string host = "127.0.0.1", int port = 8088)
    {
        Task.Run(async () =>
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(host, port);
                Console.WriteLine("Connected to IMotions Event Forwarding API");

                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8);

                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrEmpty(line)) continue;
                    var gazeData = JsonSerializer.Deserialize<IMotionsEvent>(line);

                    if (gazeData == null) continue;
                    
                    // for bad data, just continue using the data from last good data
                    if (gazeData.GazeLeftX is 0 or -1 && gazeData.GazeLeftY is 0 or -1 && _bufferedEvent is not null)
                        gazeData = _bufferedEvent;
                    EyeTrackingUpdate?.Invoke(GenerateScreenPointBasedOnEventData(gazeData));
                    _bufferedEvent = gazeData;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        });
    }

    private ScreenPoint GenerateScreenPointBasedOnEventData(IMotionsEvent e)
    {
        // todo make sure it is logical or physical
        // return ScreenPoint.FromPhysical((int)(0.5 * (e.GazeLeftX + e.GazeRightX)),
        //     (int)(0.5 * (e.GazeLeftY + e.GazeRightY)));
        return ScreenPoint.FromPhysical((int)e.GazeLeftX,
            (int)e.GazeLeftY);
    }
}