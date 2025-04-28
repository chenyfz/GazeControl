using GazeControl.Config;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller;

public class ZoomPursuitController : GazeController
{
    public override string ControllerName { get; set; } = "Zoom Pursuit Controller";
    
    private enum ZoomPursuitState
    {
        Idle,
        Holding,
        Magnify,
    }
    
    private readonly GazeDataManager _gazeData = new(8);
    private EyeTrackingData _correctedGaze;
    private ZoomPursuitState _state = ZoomPursuitState.Idle;


    protected override void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        base.OnEyeTrackingUpdate(data);
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(
                out var calibrated,
                out var uncalibrated)) return;

        switch (_state)
        {
            case ZoomPursuitState.Idle:
                HandleIdleState(calibrated, uncalibrated);
                break;
            case ZoomPursuitState.Holding:
                HandleHoldingState(calibrated, uncalibrated);
                break;
            case ZoomPursuitState.Magnify:
                HandleMagnifyingState(calibrated, uncalibrated);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void HandleIdleState(EyeTrackingData calibrated, EyeTrackingData uncalibrated)
    {
        _gazeData.UpdateGazeData(calibrated, uncalibrated);
        _gazeData.PushGazeDataToHistory(calibrated, uncalibrated);
    }

    private void HandleHoldingState(EyeTrackingData calibrated, EyeTrackingData uncalibrated)
    {
        _gazeData.UpdateGazeData(calibrated, uncalibrated);
        _gazeData.PushGazeDataToHistory(calibrated, uncalibrated);
        WindowsMouseHelper.MoveCursor(_gazeData.CalibratedGaze.PhysicalX, _gazeData.CalibratedGaze.PhysicalY);
    }

    private void HandleMagnifyingState(EyeTrackingData calibrated, EyeTrackingData uncalibrated)
    {
        _gazeData.UpdateGazeData(calibrated, uncalibrated);
        var averageCalibrated = _gazeData.GetAverageHistoryCalibratedGaze();

        var zoomLevel = ZoomManager.ZoomLevel > 1.1 ? ZoomManager.ZoomLevel : GlobalConfig.ZoomFactor;

        _correctedGaze = EyeTrackingDataUtils.ShiftByPercentage(
            averageCalibrated,
            (_gazeData.CalibratedGaze.PercentageX - averageCalibrated.PercentageX) / (zoomLevel - 1),
            (_gazeData.CalibratedGaze.PercentageY - averageCalibrated.PercentageY) / (zoomLevel - 1)
        );

        WindowsMouseHelper.MoveCursor(_correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
    }


    protected override void OnModifiersDown()
    {
        base.OnModifiersDown();
        
        _state = ZoomPursuitState.Holding;
        App.ShowGazeVisualization = true;
    }

    protected override void OnModifiersUp()
    {
        base.OnModifiersUp();
        
        _state = ZoomPursuitState.Idle;
        App.ShowGazeVisualization = false;
    }

    protected override void OnShortPress()
    {
        base.OnShortPress();
        
        WindowsMouseHelper.MouseLeftDown();
        WindowsMouseHelper.MouseLeftUp();
    }

    protected override void OnLongPressDown()
    {
        base.OnLongPressDown();
        
        Magnify();
        _state = ZoomPursuitState.Magnify;
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();
        
        WindowsMouseHelper.MouseLeftDown();
        WindowsMouseHelper.MouseLeftUp();

        if (Math.Abs(ZoomManager.ZoomLevel - GlobalConfig.ZoomFactor) < 0.01f)
        {
            EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                _gazeData.GetAverageHistoryUncalibratedGaze(), 
                _correctedGaze);
        }
        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPursuitState.Holding : ZoomPursuitState.Idle;
        MagnifyRecover();
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();
    }

    private void Magnify()
    {
        var zoomCenterTarget = _gazeData.GetAverageHistoryCalibratedGaze();

        ZoomManager.ZoomCenterPhysicalX = zoomCenterTarget.PhysicalX;
        ZoomManager.ZoomCenterPhysicalY = zoomCenterTarget.PhysicalY;

        _ = WindowsMagnificationHelper.Magnify(GlobalConfig.ZoomFactor, ZoomManager.ZoomCenterPhysicalX,
            ZoomManager.ZoomCenterPhysicalY);
    }

    private void MagnifyRecover()
    {
        _ = WindowsMagnificationHelper.Recover();
    }
}