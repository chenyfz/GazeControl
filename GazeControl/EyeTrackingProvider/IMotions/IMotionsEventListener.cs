using System.IO;
using System.Net.Sockets;
using SharpDX.Text;
using Encoding = System.Text.Encoding;

namespace GazeControl.EyeTrackingProvider.IMotions;

public abstract class IMotionsEventListener
{
    public static async Task StartListening(string host = "127.0.0.1", int port = 8088)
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
                if (!string.IsNullOrEmpty(line))
                {
                    Console.WriteLine($"Received: {line}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}