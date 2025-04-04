using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller;

public enum MagnificationState
{
    Idle,
    Holding, // a time before magnifying to collect stable data and show cursor. Allows action.
    Magnifying,
    Magnified,
    Recovering
}

public class ZoomPursuitController : IGazeController
{
    private const float TargetZoom = 3f;
    private MagnificationState _magnificationState = MagnificationState.Idle;
    private EyeTrackingData _estimatedGaze;
    private readonly List<EyeTrackingData> _gazeDataDuringHolding = [];
    private EyeTrackingData _correctedGaze;
    private static CancellationTokenSource? _cts;

    public void Start()
    {
        EyeTrackingDataManager.Instance.OnDataUpdated += OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyDown += OnKeyDown;
        WindowsKeyboardHelper.KeyUp += OnKeyUp;
    }

    public void Stop()
    {
        EyeTrackingDataManager.Instance.OnDataUpdated -= OnEyeTrackingUpdate;
        WindowsKeyboardHelper.KeyDown -= OnKeyDown;
        WindowsKeyboardHelper.KeyUp -= OnKeyUp;
    }

    private void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        if (_magnificationState is MagnificationState.Idle or MagnificationState.Recovering)
            return;

        if (!EyeTrackingDataManager.Instance.TryGetStableGazePoint(out var stableData))
            stableData = data;

        switch (_magnificationState)
        {
            case MagnificationState.Holding:
                _gazeDataDuringHolding.Add(stableData);
                _estimatedGaze = stableData;
                _correctedGaze = stableData;
                break;
            case MagnificationState.Magnifying or MagnificationState.Magnified:
                var recentData = _gazeDataDuringHolding.Count > 8
                    ? _gazeDataDuringHolding.Skip(Math.Max(0, _gazeDataDuringHolding.Count - 8)).ToList()
                    : _gazeDataDuringHolding;

                var setCorrection = false;
                if (setCorrection)
                {
                    _estimatedGaze = EyeTrackingDataUtils.Average(recentData);
                    _correctedGaze = EyeTrackingDataUtils.ShiftByPercentage(
                        _estimatedGaze,
                        (stableData.PercentageX - _estimatedGaze.PercentageX) / (ZoomManager.ZoomLevel - 1),
                        (stableData.PercentageY - _estimatedGaze.PercentageY) / (ZoomManager.ZoomLevel - 1)
                    );
                }
                else
                {
                    _estimatedGaze = stableData;
                    _correctedGaze = EyeTrackingDataUtils.ShiftByPhysicalPixels(
                        EyeTrackingDataUtils.Scale(stableData , 1 / ZoomManager.ZoomLevel),
                        ZoomManager.ZoomOffsetX,
                        ZoomManager.ZoomOffsetY
                    );
                }
                break;
        }

        WindowsCursorHelper.MoveCursor(_correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
    }

    private void OnKeyDown(int vkCode)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        switch (vkCode)
        {
            case Keys.RControl:
                Magnify(token);
                break;
            case Keys.RAlt:
                MouseLeftButtonDown();
                break;
        }
    }

    private async Task Magnify(CancellationToken token)
    {
        _magnificationState = MagnificationState.Holding;
        await Task.Delay(300, token);

        if (token.IsCancellationRequested) return;
        
        _magnificationState = MagnificationState.Magnifying;
        ZoomManager.ZoomCenterPhysicalX = _correctedGaze.PhysicalX;
        ZoomManager.ZoomCenterPhysicalY = _correctedGaze.PhysicalY;
        
        await WindowsMagnificationHelper.Magnify(TargetZoom, ZoomManager.ZoomCenterPhysicalX, ZoomManager.ZoomCenterPhysicalY);
        _magnificationState = MagnificationState.Magnified;
    }

    private void MouseLeftButtonDown()
    {
        WindowsCursorHelper.MoveCursor(_correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
        WindowsCursorHelper.MouseLeftDown();
    }

    private void MouseRightButtonUp()
    {
        WindowsCursorHelper.MouseLeftUp();
        EyeTrackingDataManager.Instance.Calibrator.AddCalibrationData(_estimatedGaze, _correctedGaze);
    }

    private void OnKeyUp(int vkCode)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        switch (vkCode)
        {
            case Keys.RControl:
                MagnifyRecover(token);
                break;
            case Keys.RAlt:
                MouseRightButtonUp();
                break;
        }
    }

    private async Task MagnifyRecover(CancellationToken token)
    {
        _magnificationState = MagnificationState.Recovering;
        await WindowsMagnificationHelper.Recover();
        _magnificationState = MagnificationState.Idle;
    }
}