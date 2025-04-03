using System.Text.Json;

namespace GazeControl.Services;

public class Status
{
    public int Offset { get; set; }
    public DateTime Timestamp { get; set; }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this);
    }
}

public class StatusService
{
    public string Url { get; }
}
