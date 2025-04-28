using System.Timers;
using GazeControl.Utils;
using static GazeControl.Helpers.WindowsHookHelper;
using Timer = System.Timers.Timer;

namespace GazeControl.Helpers;

public static class KeyboardShortcutManager
{
    private const int LongPressThresholdMs = 128;
    private const int LongPressHoldingEventThresholdMs = 1000;

    private static Timer? _longPressTimer;
    private static Timer? _longPressHoldingEventTime;
    public static bool IsModifierPressed { get; private set; }
    public static bool IsSpacePressed { get; private set; }
    private static bool _isLongPressActive;
    private static int _lastKeyPressed;
    private static bool _isOtherKeyDown;

    public static event Action? ModifiersDown;
    public static event Action? ModifiersUp;
    public static event Action? ShortPress;
    public static event Action? LongPressDown;
    public static event Action? LongPressUp;
    public static event Action? LongPressHolding;
    public static event Action<int>? ModifiedKeyDown;
    public static event Action<int>? ModifiedKeyUp;

    public static void Start()
    {
        _longPressTimer = new Timer(LongPressThresholdMs) { AutoReset = false };
        _longPressTimer.Elapsed += OnLongPressThresholdReached;

        _longPressHoldingEventTime = new Timer(LongPressHoldingEventThresholdMs) { AutoReset = false };
        _longPressHoldingEventTime.Elapsed += OnLongPressHoldingThresholdReached;
        
        ResetState();
        WindowsHookHelper.Start(HandleKeyEvent);
    }

    public static void Stop()
    {
        WindowsHookHelper.Stop();
        if (_longPressTimer != null)
        {
            _longPressTimer.Stop();
            _longPressTimer.Elapsed -= OnLongPressThresholdReached;
            _longPressTimer.Dispose();
            _longPressTimer = null;
        }

        if (_longPressHoldingEventTime != null)
        {
            _longPressHoldingEventTime.Stop();
            _longPressHoldingEventTime.Elapsed -= OnLongPressHoldingThresholdReached;
            _longPressHoldingEventTime.Dispose();
            _longPressHoldingEventTime = null;
        }

        ResetState();
    }

    private static void ResetState()
    {
        IsModifierPressed = false;
        IsSpacePressed = false;
        _isLongPressActive = false;
        _lastKeyPressed = 0;
        _isOtherKeyDown = false;
        ResetTimer();
    }

    private static void ResetTimer()
    {
        _longPressTimer?.Stop();
        _longPressHoldingEventTime?.Stop();
    }

    private static void OnLongPressThresholdReached(object? sender, ElapsedEventArgs e)
    {
        if (!IsModifierPressed || !IsSpacePressed || _isLongPressActive) return;
        
        _isLongPressActive = true;
        LongPressDown?.Invoke();
        _longPressHoldingEventTime?.Stop();
        _longPressHoldingEventTime?.Start();
    }

    private static void OnLongPressHoldingThresholdReached(object? sender, ElapsedEventArgs e)
    {
        if (!IsModifierPressed || !IsSpacePressed || !_isLongPressActive) return;
        
        LongPressHolding?.Invoke();
        _longPressHoldingEventTime?.Start();
    }

    private static bool HandleKeyEvent(int vkCode, IntPtr wParam, KBDLLHOOKSTRUCT kbdStruct)
    {
        var isKeyDown = wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN;
        var isKeyUp = wParam == WM_KEYUP || wParam == WM_SYSKEYUP;
        var wasModifierPressed = IsModifierPressed;
        var wasSpacePressed = IsSpacePressed;
        var blockEvent = false;

        if (vkCode == KeyConsts.VK_NONAME)
        {
            IsModifierPressed = isKeyDown;
            blockEvent = true;

            if (isKeyDown && !wasModifierPressed)
            {
                ModifiersDown?.Invoke();
            }
            else if (isKeyUp && wasModifierPressed)
            {
                ResetTimer();
                
                if (_isLongPressActive)
                {
                    LongPressUp?.Invoke();
                    _isLongPressActive = false;
                }

                IsSpacePressed = false;
                ModifiersUp?.Invoke();
            }
        }
        else if (vkCode == KeyConsts.VK_SPACE)
        {
            if (IsModifierPressed)
            {
                blockEvent = true;

                if (isKeyDown && !wasSpacePressed)
                {
                    IsSpacePressed = true;
                    ResetTimer();
                    _longPressTimer?.Start();
                }
                else if (isKeyUp && wasSpacePressed)
                {
                    IsSpacePressed = false;
                    ResetTimer();

                    if (_isLongPressActive)
                    {
                        LongPressUp?.Invoke();
                        _isLongPressActive = false;
                    }
                    else
                    {
                        ShortPress?.Invoke();
                    }
                }
            }
            else
            {
                IsSpacePressed = isKeyDown;
                if (isKeyUp && wasSpacePressed)
                {
                    ResetTimer();
                }
            }
        }
        else
        {
            if (IsModifierPressed)
            {
                blockEvent = true;

                if (isKeyDown)
                {
                    if (!_isOtherKeyDown || _lastKeyPressed != vkCode)
                    {
                        _isOtherKeyDown = true;
                        _lastKeyPressed = vkCode;
                        ModifiedKeyDown?.Invoke(vkCode);
                    }
                }
                else if (isKeyUp)
                {
                    if (_lastKeyPressed == vkCode)
                    {
                        _isOtherKeyDown = false;
                        _lastKeyPressed = 0;
                        ModifiedKeyUp?.Invoke(vkCode);
                    }
                }
            }
        }

        return blockEvent;
    }
}