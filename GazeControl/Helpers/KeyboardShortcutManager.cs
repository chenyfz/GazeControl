using System.Timers;
using static GazeControl.Helpers.WindowsHookHelper;
using Timer = System.Timers.Timer;

namespace GazeControl.Helpers;

public static class KeyboardShortcutManager
{
    private const int LongPressThresholdMs = 128;
    private const byte VK_NONAME = 0xFC;
    private const byte VK_SPACE = 0x20;

    private static Timer? _longPressTimer;
    public static bool IsModifierPressed { get; private set; }
    public static bool IsSpacePressed { get; private set; }
    private static bool _isLongPressActive;

    public static event Action? ModifiersDown;
    public static event Action? ModifiersUp;
    public static event Action? ShortPress;
    public static event Action? LongPressDown;
    public static event Action? LongPressUp;

    public static void Start()
    {
        _longPressTimer = new Timer(LongPressThresholdMs) { AutoReset = false };
        _longPressTimer.Elapsed += OnLongPressThresholdReached;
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

        ResetState();
    }

    private static void ResetState()
    {
        IsModifierPressed = false;
        IsSpacePressed = false;
        _isLongPressActive = false;
    }

    private static void OnLongPressThresholdReached(object? sender, ElapsedEventArgs e)
    {
        if (IsModifierPressed && IsSpacePressed)
        {
            _isLongPressActive = true;
            LongPressDown?.Invoke();
        }
    }

    private static bool HandleKeyEvent(int vkCode, IntPtr wParam, KBDLLHOOKSTRUCT kbdStruct)
    {
        var isKeyDown = wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN;
        var isKeyUp = wParam == WM_KEYUP || wParam == WM_SYSKEYUP;
        var wasModifierPressed = IsModifierPressed;
        var wasSpacePressed = IsSpacePressed;
        var blockEvent = false;

        if (vkCode == VK_NONAME)
        {
            IsModifierPressed = isKeyDown;
            blockEvent = true;

            if (isKeyDown && !wasModifierPressed)
            {
                ModifiersDown?.Invoke();
            }
            else if (isKeyUp && wasModifierPressed)
            {
                if (_isLongPressActive)
                {
                    _longPressTimer?.Stop();
                    LongPressUp?.Invoke();
                    _isLongPressActive = false;
                }

                IsSpacePressed = false;
                ModifiersUp?.Invoke();
            }
        }
        else if (vkCode == VK_SPACE)
        {
            if (IsModifierPressed)
            {
                blockEvent = true;

                if (isKeyDown && !wasSpacePressed)
                {
                    IsSpacePressed = true;
                    _longPressTimer?.Start();
                }
                else if (isKeyUp && wasSpacePressed)
                {
                    IsSpacePressed = false;
                    _longPressTimer?.Stop();

                    if (_isLongPressActive)
                        LongPressUp?.Invoke();
                    else
                        ShortPress?.Invoke();

                    _isLongPressActive = false;
                }
            }
            else
            {
                IsSpacePressed = isKeyDown;
            }
        }

        return blockEvent;
    }
}