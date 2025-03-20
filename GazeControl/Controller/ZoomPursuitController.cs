using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Utils;

namespace GazeControl.Controller;

public enum MagnificationState
{
    Idle,
    Magnifying,
    Magnified,
    Recovering
}

public class ZoomPursuitController : IGazeController
{
    private const float TargetZoom = 1.75f;
    private MagnificationState _magnificationState = MagnificationState.Idle;
    private EyeTrackingData _estimatedGaze;
    private EyeTrackingData _correctedGaze;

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
        if (!EyeTrackingDataManager.Instance.TryGetStableGazePoint(out var stableData))
            stableData = data;

        switch (_magnificationState)
        {
            case MagnificationState.Idle or MagnificationState.Recovering:
                _estimatedGaze = stableData;
                _correctedGaze = stableData;
                break;
            case MagnificationState.Magnifying or MagnificationState.Magnified:
                _correctedGaze = EyeTrackingDataUtils.Shift(
                    _estimatedGaze,
                    (stableData.PercentageX - _estimatedGaze.PercentageX) / (TargetZoom - 1),
                    (stableData.PercentageY - _estimatedGaze.PercentageY) / (TargetZoom - 1)
                );
                break;
        }

        WindowsCursorHelper.MoveCursor(_correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
    }

    private void OnKeyDown(int vkCode)
    {
        switch (vkCode)
        {
            case Keys.RControl:
                Magnify();
                break;
            case Keys.RAlt:
                MouseLeftButtonDown();
                break;
        }
    }

    private async Task Magnify()
    {
        _magnificationState = MagnificationState.Magnifying;
        await WindowsMagnificationHelper.Magnify(TargetZoom, _correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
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
        switch (vkCode)
        {
            case Keys.RControl:
                MagnifyRecover();
                break;
            case Keys.RAlt:
                MouseRightButtonUp();
                break;
        }
    }

    private async Task MagnifyRecover()
    {
        _magnificationState = MagnificationState.Recovering;
        await WindowsMagnificationHelper.Recover();
        _magnificationState = MagnificationState.Idle;
    }
}