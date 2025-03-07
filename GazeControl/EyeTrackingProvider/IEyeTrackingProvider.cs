namespace GazeControl.EyeTrackingProvider;

public interface IEyeTrackingProvider
{
    public event Action<EyeTrackingData> EyeTrackingUpdate;

    public void Start();

    public void Stop();

    public EyeTrackingData GetEyeTrackingData();
}

public struct EyeTrackingData
{
    public float PercentageX;
    public float PercentageY;
    public int LogicalX;
    public int LogicalY;
    public int PhysicalX;
    public int PhysicalY;
}