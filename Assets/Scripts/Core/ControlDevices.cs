using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    public enum ControlDevice
    {
        Touch,
        Keyboard,
        Controller
    }

    /// <summary>
    /// Tracks which input device the player used last and whether a game controller is connected.
    /// Polls at most once per frame with zero allocations so UI and haptics can query it freely.
    /// </summary>
    public static class ControlDevices
    {
        const float StickThresholdSq = 0.25f * 0.25f;
        const float TriggerThreshold = 0.15f;

        static bool _initialized;
        static bool _checkedTouchSwitch;
        static bool _hasTouchSwitch;
        static int _lastPollFrame = -1;
        static ControlDevice _last;
        static bool _controllerConnected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _initialized = false;
            _checkedTouchSwitch = false;
            _hasTouchSwitch = false;
            _lastPollFrame = -1;
            _last = ControlDevice.Keyboard;
            _controllerConnected = false;
        }

        static ControlDevice StartDevice()
        {
            if (!_checkedTouchSwitch)
            {
                _checkedTouchSwitch = true;
                string[] args = Environment.GetCommandLineArgs();
                if (args != null)
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "-touchui", StringComparison.OrdinalIgnoreCase))
                        {
                            _hasTouchSwitch = true;
                            break;
                        }
                    }
                }
            }

            bool isTouch = Application.isMobilePlatform || TouchControls.ForceShow || _hasTouchSwitch;
            return isTouch ? ControlDevice.Touch : ControlDevice.Keyboard;
        }

        static void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;
            _last = StartDevice();
        }

        public static ControlDevice Last
        {
            get
            {
                EnsureInit();
                return _last;
            }
        }

        public static bool ControllerConnected
        {
            get
            {
                EnsureInit();
                return _controllerConnected;
            }
        }

#if ENABLE_INPUT_SYSTEM
        // A tap shorter than one frame is already up again when it is read.
        static bool Down(UnityEngine.InputSystem.Controls.ButtonControl b)
        {
            return b.isPressed || b.wasPressedThisFrame;
        }
#endif

        /// <summary>Reads connected input devices once per frame; extra calls in the same frame do nothing.</summary>
        public static void Poll()
        {
            EnsureInit();

            int frame = Time.frameCount;
            if (frame == _lastPollFrame) return;
            _lastPollFrame = frame;

#if ENABLE_INPUT_SYSTEM
            Gamepad pad = Gamepad.current;
            _controllerConnected = pad != null;

            // If the controller that was driving disconnects, fall back to the platform default.
            if (!_controllerConnected && _last == ControlDevice.Controller)
                _last = StartDevice();

            bool controllerUsed = false;
            if (pad != null)
            {
                if (pad.leftStick.ReadValue().sqrMagnitude > StickThresholdSq
                    || pad.rightStick.ReadValue().sqrMagnitude > StickThresholdSq
                    || pad.leftTrigger.ReadValue() > TriggerThreshold
                    || pad.rightTrigger.ReadValue() > TriggerThreshold
                    || Down(pad.buttonSouth)
                    || Down(pad.buttonNorth)
                    || Down(pad.buttonEast)
                    || Down(pad.buttonWest)
                    || Down(pad.leftShoulder)
                    || Down(pad.rightShoulder)
                    || Down(pad.startButton)
                    || Down(pad.dpad.up)
                    || Down(pad.dpad.down)
                    || Down(pad.dpad.left)
                    || Down(pad.dpad.right))
                {
                    controllerUsed = true;
                }
            }

            bool touchUsed = false;
            Touchscreen touch = Touchscreen.current;
            if (touch != null)
            {
                if (Down(touch.primaryTouch.press))
                {
                    touchUsed = true;
                }
                else
                {
                    var touches = touch.touches;
                    for (int i = 0; i < touches.Count; i++)
                    {
                        if (Down(touches[i].press))
                        {
                            touchUsed = true;
                            break;
                        }
                    }
                }
            }

            bool keyboardUsed = false;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (Down(kb.wKey) || Down(kb.aKey) || Down(kb.sKey) || Down(kb.dKey)
                    || Down(kb.upArrowKey) || Down(kb.downArrowKey)
                    || Down(kb.leftArrowKey) || Down(kb.rightArrowKey)
                    || Down(kb.spaceKey)
                    || Down(kb.leftShiftKey) || Down(kb.rightShiftKey)
                    || Down(kb.leftCtrlKey) || Down(kb.rightCtrlKey)
                    || Down(kb.eKey))
                {
                    keyboardUsed = true;
                }
            }

            if (controllerUsed)
                _last = ControlDevice.Controller;
            else if (touchUsed)
                _last = ControlDevice.Touch;
            else if (keyboardUsed)
                _last = ControlDevice.Keyboard;
#else
            _controllerConnected = false;
            if (UnityEngine.Input.touchCount > 0)
            {
                _last = ControlDevice.Touch;
            }
            else if (UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.A)
                || UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.D)
                || UnityEngine.Input.GetKey(KeyCode.UpArrow) || UnityEngine.Input.GetKey(KeyCode.DownArrow)
                || UnityEngine.Input.GetKey(KeyCode.LeftArrow) || UnityEngine.Input.GetKey(KeyCode.RightArrow)
                || UnityEngine.Input.GetKey(KeyCode.Space)
                || UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift)
                || UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl)
                || UnityEngine.Input.GetKey(KeyCode.E))
            {
                _last = ControlDevice.Keyboard;
            }
#endif
        }
    }
}
