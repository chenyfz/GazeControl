using GazeControl.Config;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller.ZoomPursuit;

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

    protected override void OnEyeTrackingUpdate(ScreenPoint data)
    {
        base.OnEyeTrackingUpdate(data);
        if (!EyeTrackingDataSource.Instance.TryGetStableGazePoint(out var calibrated, out var uncalibrated))
        {
            Console.WriteLine("Didn't get eye tracking data");
            return;
        }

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
        WindowsMouseHelper.MoveCursor(_gazeData.CalibratedScreenPoint.PhysicalX, _gazeData.CalibratedScreenPoint.PhysicalY);
    }

    private void HandleMagnifyState()
    {
        var baseGaze = _gazeData.LastAverageCalibratedScreenPoint;
        var screenInfo = ScreenInfoManager.Instance.CurrentScreenInfo;

        var z = ZoomManager.ZoomLevel;
        var z0 = ZoomManager.ZoomLevelBeforeMagnification;

        var currentGaze = _gazeData.CalibratedScreenPoint + ScreenPoint.FromPhysical(
            (int)(ZoomManager.HistoryCorrectionPhysicalX / z), (int)(ZoomManager.HistoryCorrectionPhysicalY / z));
        
        ZoomManager.CurrentCorrectionPhysicalX =
            (int)(screenInfo.physicalScreenWidth * (currentGaze.PercentageX - ZoomManager.CurrentZoomScreenPoint.PercentageX) / (z - z0 + 0.01f));
        ZoomManager.CurrentCorrectionPhysicalY = 
            (int)(screenInfo.physicalScreenHeight * (currentGaze.PercentageY - ZoomManager.CurrentZoomScreenPoint.PercentageY) / (z - z0 + 0.01f));

        ZoomManager.CorrectedScreenPointPoint = baseGaze + ScreenPoint.FromPhysical(
            ZoomManager.CurrentCorrectionPhysicalX + ZoomManager.HistoryCorrectionPhysicalX,
            ZoomManager.CurrentCorrectionPhysicalY + ZoomManager.HistoryCorrectionPhysicalY);

        WindowsMouseHelper.MoveCursor(ZoomManager.CorrectedScreenPointPoint.PhysicalX, ZoomManager.CorrectedScreenPointPoint.PhysicalY);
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
        
        ZoomManager.CurrentZoomScreenPoint = _gazeData.LastAverageCalibratedScreenPoint;
        
        _ = WindowsMagnificationHelper.Magnify(
            1f,
            GlobalConfig.InitialZoomFactor,
            0,
            0,
            ZoomManager.CurrentZoomScreenPoint.PhysicalX,
            ZoomManager.CurrentZoomScreenPoint.PhysicalY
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
                _gazeData.LastAverageUncalibratedScreenPoint, 
                ZoomManager.CorrectedScreenPointPoint);
        }
        _state = KeyboardShortcutManager.IsModifierPressed ? ZoomPursuitState.Holding : ZoomPursuitState.Idle;
        MagnifyRecover();
        
        ClearCorrection();

        ZoomManager.CorrectedScreenPointPoint = ScreenPoint.FromPercentage(0f, 0f);
        ZoomManager.ZoomOffsetX = 0;
        ZoomManager.ZoomOffsetY = 0;
    }

    protected override void OnLongPressHolding()
    {
        base.OnLongPressHolding();

        ZoomManager.CurrentZoomScreenPoint = ScreenPoint.FromPhysical(ZoomManager.CorrectedScreenPointPoint.PhysicalX,
                ZoomManager.CorrectedScreenPointPoint.PhysicalY);
                
        ZoomManager.HistoryCorrectionPhysicalX += ZoomManager.CurrentCorrectionPhysicalX;
        ZoomManager.HistoryCorrectionPhysicalY += ZoomManager.CurrentCorrectionPhysicalY;
        
        ZoomManager.CurrentCorrectionPhysicalX = 0;
        ZoomManager.CurrentCorrectionPhysicalY = 0;
        
        _gazeData.UpdateAverageHistoryCalibratedGaze();
        
        _ = WindowsMagnificationHelper.Magnify(
            ZoomManager.ZoomLevel,
            ZoomManager.ZoomLevel + GlobalConfig.ZoomFactorSteps,
            ZoomManager.ZoomOffsetX,
            ZoomManager.ZoomOffsetY,
            ZoomManager.CurrentZoomScreenPoint.PhysicalX,
            ZoomManager.CurrentZoomScreenPoint.PhysicalY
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