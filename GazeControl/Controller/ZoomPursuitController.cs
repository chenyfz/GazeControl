using GazeControl.Config;
using GazeControl.EyeTrackingProvider;
using GazeControl.Helpers;
using GazeControl.Screen;
using GazeControl.Utils;

namespace GazeControl.Controller;

public enum MagnificationState
{
    Idle,
    Holding, // Modifiers down, cursor active, waiting for space press or modifier release
    Magnifying,
    Magnified,
    Recovering
}

public class ZoomPursuitController : IGazeController
{
    private static CancellationTokenSource? _cts;
    private readonly List<EyeTrackingData> _gazeDataDuringHolding = [];
    private readonly List<EyeTrackingData> _uncalibratedGazeDataDuringHolding = [];
    private EyeTrackingData _correctedGaze;
    private EyeTrackingData _estimatedGaze;
    private MagnificationState _magnificationState = MagnificationState.Idle;
    private EyeTrackingData _uncalibratedGaze;

    public void Start()
    {
        EyeTrackingDataManager.Instance.OnDataUpdated += OnEyeTrackingUpdate;
        KeyboardShortcutManager.ModifiersDown += OnModifiersDown;
        KeyboardShortcutManager.ModifiersUp += OnModifiersUp;
        KeyboardShortcutManager.ShortPress += OnShortPress;
        KeyboardShortcutManager.LongPressDown += OnLongPressDown;
        KeyboardShortcutManager.LongPressUp += OnLongPressUp;
        KeyboardShortcutManager.Start();
        Console.WriteLine("ZoomPursuitController started, events registered");
    }

    public void Stop()
    {
        EyeTrackingDataManager.Instance.OnDataUpdated -= OnEyeTrackingUpdate;
        KeyboardShortcutManager.ModifiersDown -= OnModifiersDown;
        KeyboardShortcutManager.ModifiersUp -= OnModifiersUp;
        KeyboardShortcutManager.ShortPress -= OnShortPress;
        KeyboardShortcutManager.LongPressDown -= OnLongPressDown;
        KeyboardShortcutManager.LongPressUp -= OnLongPressUp;
        KeyboardShortcutManager.Stop();

        _cts?.Cancel();

        if (_magnificationState is MagnificationState.Magnifying or MagnificationState.Magnified
            or MagnificationState.Recovering) _ = WindowsMagnificationHelper.Recover(AnimationUtils.EaseOutCubic);
        _magnificationState = MagnificationState.Idle;
        Console.WriteLine("ZoomPursuitController stopped");
    }

    private void OnEyeTrackingUpdate(EyeTrackingData data)
    {
        if (!EyeTrackingDataManager.Instance.TryGetStableGazePoint(out var stableData))
            stableData = data;

        if (_magnificationState == MagnificationState.Idle) return;

        EyeTrackingDataManager.Instance.TryGetStableGazePoint(out _uncalibratedGaze, false);

        switch (_magnificationState)
        {
            case MagnificationState.Holding:
                _gazeDataDuringHolding.Add(stableData);
                _uncalibratedGazeDataDuringHolding.Add(_uncalibratedGaze);
                _correctedGaze = stableData;
                _estimatedGaze = stableData;
                break;
            case MagnificationState.Magnifying or MagnificationState.Magnified:
                _gazeDataDuringHolding.Add(stableData);
                _uncalibratedGazeDataDuringHolding.Add(_uncalibratedGaze);

                var recentData = _gazeDataDuringHolding.Count > 8
                    ? _gazeDataDuringHolding.Skip(Math.Max(0, _gazeDataDuringHolding.Count - 8)).ToList()
                    : _gazeDataDuringHolding;

                var recentUncalibratedData = _uncalibratedGazeDataDuringHolding.Count > 8
                    ? _uncalibratedGazeDataDuringHolding.Skip(Math.Max(0, _uncalibratedGazeDataDuringHolding.Count - 8))
                        .ToList()
                    : _uncalibratedGazeDataDuringHolding;

                if (GlobalConfig.EnableCompensation)
                {
                    _estimatedGaze = EyeTrackingDataUtils.Average(recentData);
                    _uncalibratedGaze = EyeTrackingDataUtils.Average(recentUncalibratedData);

                    // 1.1 -> prevent zoomLevel - 1 become too small
                    var zoomLevel = ZoomManager.ZoomLevel > 1.1 ? ZoomManager.ZoomLevel : GlobalConfig.ZoomFactor;

                    _correctedGaze = EyeTrackingDataUtils.ShiftByPercentage(
                        _estimatedGaze,
                        (stableData.PercentageX - _estimatedGaze.PercentageX) / (zoomLevel - 1),
                        (stableData.PercentageY - _estimatedGaze.PercentageY) / (zoomLevel - 1)
                    );
                }
                else
                {
                    _estimatedGaze = stableData;
                    _correctedGaze = stableData;

                    if (_magnificationState == MagnificationState.Magnified && ZoomManager.ZoomLevel > 1)
                        _correctedGaze = EyeTrackingDataUtils.ShiftByPhysicalPixels(
                            EyeTrackingDataUtils.Scale(stableData, 1 / ZoomManager.ZoomLevel),
                            ZoomManager.ZoomOffsetX,
                            ZoomManager.ZoomOffsetY
                        );
                }

                break;
            case MagnificationState.Recovering:
                return;
        }

        WindowsMouseHelper.MoveCursor(_correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
    }

    private void OnModifiersDown()
    {
        Console.WriteLine("Event: ModifiersDown triggered");
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _magnificationState = MagnificationState.Holding;
        _gazeDataDuringHolding.Clear();
        _uncalibratedGazeDataDuringHolding.Clear();
        App.ShowGazeVisualization = true;
    }

    private void OnModifiersUp()
    {
        Console.WriteLine("Event: ModifiersUp triggered");
        App.ShowGazeVisualization = false;
        if (_magnificationState is MagnificationState.Magnifying or MagnificationState.Magnified) _ = MagnifyRecover();
        _magnificationState = MagnificationState.Idle;
    }

    private void OnShortPress()
    {
        Console.WriteLine("Event: ShortPress triggered");
        WindowsMouseHelper.MoveCursor(_correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
        WindowsMouseHelper.MouseLeftDown();
        WindowsMouseHelper.MouseLeftUp();
    }

    private void OnLongPressDown()
    {
        Console.WriteLine("Event: LongPressDown triggered");
        if (_magnificationState != MagnificationState.Holding) return;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _ = Magnify(_cts.Token);
    }

    private async void OnLongPressUp()
    {
        Console.WriteLine("Event: LongPressUp triggered");
        WindowsMouseHelper.MoveCursor(_correctedGaze.PhysicalX, _correctedGaze.PhysicalY);
        WindowsMouseHelper.MouseLeftDown();
        WindowsMouseHelper.MouseLeftUp();
        EyeTrackingDataManager.Instance.Calibrator.AddCalibrationData(_uncalibratedGaze, _correctedGaze);

        _magnificationState = MagnificationState.Recovering;
        await MagnifyRecover();
        _magnificationState = MagnificationState.Idle;
    }

    private async Task Magnify(CancellationToken token)
    {
        _magnificationState = MagnificationState.Magnifying;

        var zoomCenterTarget = _gazeDataDuringHolding.Count > 0
            ? EyeTrackingDataUtils.Average(_gazeDataDuringHolding)
            : _correctedGaze;

        ZoomManager.ZoomCenterPhysicalX = zoomCenterTarget.PhysicalX;
        ZoomManager.ZoomCenterPhysicalY = zoomCenterTarget.PhysicalY;

        if (token.IsCancellationRequested)
        {
            _magnificationState = MagnificationState.Holding;
            return;
        }

        await WindowsMagnificationHelper.Magnify(GlobalConfig.ZoomFactor, ZoomManager.ZoomCenterPhysicalX,
            ZoomManager.ZoomCenterPhysicalY);

        if (token.IsCancellationRequested)
        {
            _ = MagnifyRecover();
            return;
        }

        _magnificationState = MagnificationState.Magnified;
    }

    private async Task MagnifyRecover()
    {
        _magnificationState = MagnificationState.Recovering;

        await WindowsMagnificationHelper.Recover(AnimationUtils.EaseOutCubic);
        _magnificationState = MagnificationState.Idle;
        _gazeDataDuringHolding.Clear();
        _uncalibratedGazeDataDuringHolding.Clear();
    }
}