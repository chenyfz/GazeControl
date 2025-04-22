using System;
using System.Timers;
using GazeControl.Utils;
using static GazeControl.Helpers.WindowsHookHelper;
using Timer = System.Timers.Timer;

namespace GazeControl.Helpers
{
    public static class KeyboardShortcutManager
    {
        private const int LongPressThresholdMs = 300;
        private const byte VK_OEM_CLEAR = 0xFE;
        private const byte VK_SPACE = 0x20;
        
        private static Timer? _longPressTimer;
        private static bool _isModifierPressed;
        private static bool _isSpacePressed;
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
            _isModifierPressed = false;
            _isSpacePressed = false;
            _isLongPressActive = false;
        }

        private static void OnLongPressThresholdReached(object? sender, ElapsedEventArgs e)
        {            
            if (_isModifierPressed && _isSpacePressed)
            {
                _isLongPressActive = true;
                LongPressDown?.Invoke();
            }
        }

        private static bool HandleKeyEvent(int vkCode, IntPtr wParam, KBDLLHOOKSTRUCT kbdStruct)
        {
            bool isKeyDown = wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN;
            bool isKeyUp = wParam == WM_KEYUP || wParam == WM_SYSKEYUP;
            bool wasModifierPressed = _isModifierPressed;
            bool wasSpacePressed = _isSpacePressed;
            bool blockEvent = false;

            if (vkCode == VK_OEM_CLEAR)
            {
                _isModifierPressed = isKeyDown;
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
                    
                    _isSpacePressed = false;
                    ModifiersUp?.Invoke();
                }
            }
            else if (vkCode == VK_SPACE)
            {
                if (_isModifierPressed)
                {
                    blockEvent = true;
                    
                    if (isKeyDown && !wasSpacePressed)
                    {
                        _isSpacePressed = true;
                        _longPressTimer?.Start();
                    }
                    else if (isKeyUp && wasSpacePressed)
                    {
                        _isSpacePressed = false;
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
                    _isSpacePressed = isKeyDown;
                }
            }

            return blockEvent;
        }
    }
} 