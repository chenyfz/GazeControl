using GazeControl.EyeTrackingProvider;

namespace GazeControl.Controller;

public class GazeZoomController : GazeController
{
    public override string ControllerName { get; set; } = "Gaze Zoom Controller";

    private enum GazeZoomState
    {
        Idle, 
        Holding,
        Magnified
    }
    
    private readonly GazeDataManager _gazeData = new(8);
    private GazeZoomState _state = GazeZoomState.Idle;

    protected override void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        base.OnEyeTrackingUpdate(data);
        
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(
                out var calibrated,
                out var uncalibrated)) return;
        
        switch (_state)
        {
            case GazeZoomState.Idle:
                HandleIdleState(calibrated, uncalibrated);
                break;
            case GazeZoomState.Holding:
                HandleHoldingState(calibrated, uncalibrated);
                break;
            case GazeZoomState.Magnified:
                HandleMagnifiedState(calibrated, uncalibrated);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void HandleMagnifiedState(EyeTrackingData calibrated, EyeTrackingData uncalibrated)
    {
        throw new NotImplementedException();
    }

    private void HandleHoldingState(EyeTrackingData calibrated, EyeTrackingData uncalibrated)
    {
        throw new NotImplementedException();
    }

    private void HandleIdleState(EyeTrackingData calibrated, EyeTrackingData uncalibrated)
    {
        throw new NotImplementedException();
    }
    
    protected override void OnModifiersDown()
    {
        _state = GazeZoomState.Holding;
        App.ShowGazeVisualization = true;
    }
    
    protected override void OnModifiersUp()
    {
        _state = GazeZoomState.Idle;
        App.ShowGazeVisualization = false;
    }
}