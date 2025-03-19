namespace GazeControl.EyeTrackingProvider;

public interface IEyeTrackingProvider
{
    public event Action<EyeTrackingData> EyeTrackingUpdate;

    public void Start();

    public void Stop();
}

public struct EyeTrackingData
{
    public DateTime Timestamp { get; set; }
    public float PercentageX { get; set; }
    public float PercentageY { get; set; }
    public int LogicalX { get; set; }
    public int LogicalY { get; set; }
    public int PhysicalX { get; set; }
    public int PhysicalY { get; set; }
}