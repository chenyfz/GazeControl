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
        Magnify
    }
    
    private readonly GazeDataManager _gazeData = new(8);
    private ZoomPursuitState _state = ZoomPursuitState.Idle;

    protected override void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        base.OnEyeTrackingUpdate(data);
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(
                out var calibrated,
                out var uncalibrated)) return;

        _gazeData.UpdateGazeData(calibrated, uncalibrated);
        
        switch (_state)
        {
            case ZoomPursuitState.Idle:
                HandleIdleState();
                break;
            case ZoomPursuitState.Holding:
                HandleHoldingState();
                break;
            case ZoomPursuitState.Magnify:
                HandleMagnifyState();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void HandleIdleState() { }

    private void HandleHoldingState()
    {
        WindowsMouseHelper.MoveCursor(_gazeData.CalibratedGaze.PhysicalX, _gazeData.CalibratedGaze.PhysicalY);
    }

    private void HandleMagnifyState()
    {
        var averageCalibrated = _gazeData.LastAverageCalibratedGaze;

        var zoomLevel = ZoomManager.ZoomLevel;
        var baseGaze = EyeTrackingDataUtils.ShiftByPhysicalPixels(_gazeData.CalibratedGaze,
            ZoomManager.HistoryCorrectionPhysicalX,
            ZoomManager.HistoryCorrectionPhysicalY);
        
        ZoomManager.CurrentCorrectionPhysicalX = 
            (int)((baseGaze.PhysicalX - ZoomManager.ZoomFixatePhysicalX)
                  / (zoomLevel / ZoomManager.ZoomLevelBeforeMagnification - 1)
                  / zoomLevel);
        ZoomManager.CurrentCorrectionPhysicalY = 
            (int)((baseGaze.PhysicalY - ZoomManager.ZoomFixatePhysicalY)
                  / (zoomLevel / ZoomManager.ZoomLevelBeforeMagnification - 1)
                  / zoomLevel);
        
        ZoomManager.CorrectedGazePoint = EyeTrackingDataUtils.ShiftByPhysicalPixels(
            averageCalibrated,
            ZoomManager.CurrentCorrectionPhysicalX + ZoomManager.HistoryCorrectionPhysicalX,
            ZoomManager.CurrentCorrectionPhysicalY + ZoomManager.HistoryCorrectionPhysicalY
        );

        WindowsMouseHelper.MoveCursor(ZoomManager.CorrectedGazePoint.PhysicalX, ZoomManager.CorrectedGazePoint.PhysicalY);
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
        ClearCorrection();
        
        _gazeData.UpdateAverageHistoryCalibratedGaze();
        _gazeData.UpdateAverageHistoryUncalibratedGaze();
        
        var zoomFixateTarget = _gazeData.LastAverageCalibratedGaze;
        
        _ = WindowsMagnificationHelper.Magnify(
            1f,
            GlobalConfig.InitialZoomFactor,
            zoomFixateTarget.PhysicalX,
            zoomFixateTarget.PhysicalY,
            zoomFixateTarget.PhysicalX,
            zoomFixateTarget.PhysicalY
        );
        _state = ZoomPursuitState.Magnify;
    }

    protected override void OnLongPressUp()
    {
        base.OnLongPressUp();
        
        WindowsMouseHelper.MouseLeftDown();
        WindowsMouseHelper.MouseLeftUp();

        if (ZoomManager.ZoomLevel > 1f)
        {
            EyeTrackingDataSource.Instance.Calibrator.AddCalibrationData(
                _gazeData.LastAverageUncalibratedGaze, 
                ZoomManager.CorrectedGazePoint);
        }
        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPursuitState.Holding : ZoomPursuitState.Idle;
        MagnifyRecover();
        
        ClearCorrection();

        ZoomManager.CorrectedGazePoint = new EyeTrackingData();
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();

        _gazeData.LastCorrectedGaze = ZoomManager.CorrectedGazePoint;
        
        ZoomManager.HistoryCorrectionPhysicalX += ZoomManager.CurrentCorrectionPhysicalX;
        ZoomManager.HistoryCorrectionPhysicalY += ZoomManager.CurrentCorrectionPhysicalY;

        ZoomManager.CurrentCorrectionPhysicalX = 0;
        ZoomManager.CurrentCorrectionPhysicalY = 0;
        
        _gazeData.UpdateAverageHistoryCalibratedGaze();
        
        _ = WindowsMagnificationHelper.Magnify(
            ZoomManager.ZoomLevel,
            ZoomManager.ZoomLevel + GlobalConfig.ZoomFactorSteps,
            ZoomManager.ZoomFixatePhysicalX,
            ZoomManager.ZoomFixatePhysicalY,
            ZoomManager.CorrectedGazePoint.PhysicalX,
            ZoomManager.CorrectedGazePoint.PhysicalY
        );
    }
    
    private void MagnifyRecover()
    {
        _ = WindowsMagnificationHelper.Recover();
    }

    private void ClearCorrection()
    {
        ZoomManager.HistoryCorrectionPhysicalX = 0;
        ZoomManager.HistoryCorrectionPhysicalY = 0;
        ZoomManager.CurrentCorrectionPhysicalX = 0;
        ZoomManager.CurrentCorrectionPhysicalY = 0;
    }
}