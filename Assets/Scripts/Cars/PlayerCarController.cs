using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Translates keyboard, game controller and on-screen controls into <see cref="CarInput"/>.
    /// The project uses the new Input System directly without an .inputactions asset.
    /// WASD or arrow keys steer, Space drifts (or fires tank gun / slows plane), Left Shift /
    /// Left Ctrl fires the held power-up, E or double-tap GAS fires the stunt boost bar.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class PlayerCarController : MonoBehaviour
    {
        public float SteerSmoothing = 14f;
        public float ThrottleSmoothing = 10f;
        public float CarSteerLowSpeedRate = 11.5f;
        public float CarSteerHighSpeedRate = 6.0f;
        public float CarSteerReturnRate = 17f;

        const float LeanSmoothing = 8f;
        const float DoubleTapWindow = 0.28f;

        CarController _car;
        PowerUpUser _power;
        float _bananaPressed = -1;

        static bool HoldingItem()
        {
            if (TouchControls.Instance && TouchControls.Instance.ItemHeld) return true;
#if ENABLE_INPUT_SYSTEM
            var keys = Keyboard.current;
            return (keys != null && (keys.leftShiftKey.isPressed || keys.leftCtrlKey.isPressed))
                || (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);
#else
            return UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.LeftControl);
#endif
        }
        StuntTracker _stunt;
        UIManager _ui;

        float _steer;
        float _throttle;
        float _lean;
        bool _padTankReversing;
        bool _wasDriving;
        bool _landHooked;

        // Keyboard double-tap timestamps
        float _lastUpTap = -10f;
        float _lastLeftTap = -10f;
        float _lastRightTap = -10f;
        float _lastSpaceTap = -10f;

        // One-FixedUpdate latches so fast Update frames never drop plane double-tap pulses
        bool _loopLatch;
        float _loopLatchFixed = -1f;
        bool _rollLeftLatch;
        float _rollLeftLatchFixed = -1f;
        bool _rollRightLatch;
        float _rollRightLatchFixed = -1f;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _power = GetComponent<PowerUpUser>();
            _stunt = GetComponent<StuntTracker>();
            if (_stunt == null) _stunt = gameObject.AddComponent<StuntTracker>();
            _car.IsPlayer = true;
            HookLanding();
        }

        void OnEnable()
        {
            if (_car == null) _car = GetComponent<CarController>();
            HookLanding();
        }

        void OnDisable()
        {
            UnhookLanding();
            _wasDriving = false;
            Haptics.Stop();
        }

        void OnDestroy()
        {
            UnhookLanding();
            _wasDriving = false;
            Haptics.Stop();
        }

        void HookLanding()
        {
            if (_landHooked || _car == null) return;
            _landHooked = true;
            _car.OnLanded += HandleLanded;
        }

        void UnhookLanding()
        {
            if (!_landHooked || _car == null) return;
            _landHooked = false;
            _car.OnLanded -= HandleLanded;
        }

        void HandleLanded()
        {
            if (_car == null || !_car.IsPlayer || !_car.ControlsEnabled || Time.timeScale <= 0f)
                return;
            if (_car.AirTime > 0.35f)
                Haptics.Thump(Mathf.Clamp01(_car.AirTime / 1.2f));
        }

        UIManager ResolveUI()
        {
            if (_ui != null) return _ui;
            if (GameDirector.Instance != null)
                _ui = GameDirector.Instance.GetComponent<UIManager>();
            if (_ui == null)
                _ui = FindAnyObjectByType<UIManager>();
            return _ui;
        }

        void Update()
        {
            if (_car == null) return;

            ControlDevices.Poll();

#if ENABLE_INPUT_SYSTEM
            Gamepad padForPause = Gamepad.current;
            if (padForPause != null && padForPause.startButton.wasPressedThisFrame && !ControlsPage.IsOpen)
            {
                UIManager ui = ResolveUI();
                if (ui != null) ui.TogglePause();
            }
#endif

            if (Time.timeScale <= 0f)
            {
                // Nothing pressed before the pause may still count on the first step after it.
                _steer = 0f;
                _throttle = 0f;
                _lean = 0f;
                _padTankReversing = false;
                _loopLatch = false;
                _rollLeftLatch = false;
                _rollRightLatch = false;
                _car.Input.Clear();
                if (_wasDriving || Haptics.HumOn)
                {
                    _wasDriving = false;
                    Haptics.Stop();
                }
                return;
            }

            // Clear latched one-shot CarInput pulses once at least one FixedUpdate has run.
            float fixedNow = Time.fixedTime;
            if (_loopLatch && fixedNow > _loopLatchFixed) _loopLatch = false;
            if (_rollLeftLatch && fixedNow > _rollLeftLatchFixed) _rollLeftLatch = false;
            if (_rollRightLatch && fixedNow > _rollRightLatchFixed) _rollRightLatch = false;

            VehicleType vehicle = _car.Vehicle;
            bool tank = vehicle == VehicleType.Tank;
            bool plane = vehicle == VehicleType.Plane;

            DriverIntent intent = ReadKeyboard(tank, plane);
            DriverIntent padIntent = ReadController(vehicle);
            ControlMap.Merge(ref intent, in padIntent);

            DriverIntent screenIntent = default;
            ReadScreen(ref screenIntent);
            ControlMap.Merge(ref intent, in screenIntent);

            intent.Steer = Mathf.Clamp(intent.Steer, -1f, 1f);
            intent.Throttle = Mathf.Clamp(intent.Throttle, -1f, 1f);
            intent.Lean = Mathf.Clamp(intent.Lean, -1f, 1f);

            if (!_car.ControlsEnabled)
            {
                intent = default;
                _loopLatch = false;
                _rollLeftLatch = false;
                _rollRightLatch = false;
            }

            float dt = Time.deltaTime;
            _steer = ShapeCarSteer(intent.Steer, dt);
            _throttle = Mathf.MoveTowards(_throttle, intent.Throttle, ThrottleSmoothing * dt);
            _lean = Mathf.MoveTowards(_lean, intent.Lean, LeanSmoothing * dt);

            // Single boost firing path: StuntTracker.TryFireBoost() calls CarController.AddBoost directly.
            // Input.Boost stays false so boost can never be counted twice.
            if (!tank && intent.Boost && _stunt != null)
            {
                if (_stunt.TryFireBoost())
                    Haptics.Thump(0.6f);
            }

            // Plane aerobatics: latched across fast Update frames so FixedUpdate never drops a pulse.
            if (plane)
            {
                if (intent.Loop)
                {
                    _loopLatch = true;
                    _loopLatchFixed = fixedNow;
                }
                if (intent.RollLeft)
                {
                    _rollLeftLatch = true;
                    _rollLeftLatchFixed = fixedNow;
                }
                if (intent.RollRight)
                {
                    _rollRightLatch = true;
                    _rollRightLatchFixed = fixedNow;
                }
                if ((intent.Loop || intent.RollLeft || intent.RollRight) && _stunt != null)
                    _stunt.NotifyPlaneManeuver(intent.Loop, intent.RollLeft, intent.RollRight);
            }

            float aimYaw = 0f;
            if (tank && intent.HasAim)
            {
                float camYaw = transform.eulerAngles.y;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 camFwd = cam.transform.forward;
                    camFwd.y = 0f;
                    if (camFwd.sqrMagnitude > 0.0001f)
                        camYaw = Mathf.Atan2(camFwd.x, camFwd.z) * Mathf.Rad2Deg;
                }
                aimYaw = camYaw + intent.AimAngle;
            }

            // Tanks never drift; Handbrake stays false for them while Fire drives TankGun.
            var input = new CarInput
            {
                Steer = _steer,
                Throttle = _throttle,
                Handbrake = !tank && intent.Handbrake,
                UsePower = intent.UsePower,
                Fire = tank && intent.Fire,
                RollLeft = plane && _rollLeftLatch,
                RollRight = plane && _rollRightLatch,
                Loop = plane && _loopLatch,
                Boost = false,
                Lean = _lean,
                UseLean = intent.UseLean,
                HasAim = tank && intent.HasAim,
                AimYaw = aimYaw
            };
            _car.Input = input;

            if (intent.UsePower && _power != null)
            {
                if (_power.Held == PowerUpType.Banana && _power.OnRoad) _bananaPressed = Time.time;
                else _power.TryUse();
            }
            if (_bananaPressed >= 0)
            {
                bool forward = Time.time - _bananaPressed >= 0.35f;
                if (_power.Held != PowerUpType.Banana || !_power.OnRoad) _bananaPressed = -1;
                else if (forward || !HoldingItem())
                {
                    _bananaPressed = -1;
                    _power.TryUse(forward);
                }
            }

            bool driving = _car.IsPlayer && _car.ControlsEnabled && !_car.Frozen && !_car.IsTumbling;
            if (driving)
            {
                _wasDriving = true;
                Haptics.Hum(_car.IsDrifting, 0.35f);
            }
            else if (_wasDriving || Haptics.HumOn)
            {
                _wasDriving = false;
                Haptics.Stop();
            }
        }

        float ShapeCarSteer(float rawSteer, float dt)
        {
            if (_car == null || _car.Vehicle != VehicleType.Car || !PhysicsSettings.UseTyreModel)
                return Mathf.MoveTowards(_steer, rawSteer, SteerSmoothing * dt);

            float absRaw = Mathf.Abs(rawSteer);

            // Returning toward centre or snapping across zero to countersteer stays fast;
            // building turn-in at high speed ramps more progressively so tap-steering never twitches.
            bool reversingOrCentering = absRaw < 0.05f
                || (rawSteer * _steer < 0f)
                || absRaw < Mathf.Abs(_steer);
            bool countersteering = _car.LateralSpeed * rawSteer > 0.5f && _car.ForwardSpeed > 4f;

            float rate = (reversingOrCentering || countersteering)
                ? CarSteerReturnRate
                : Mathf.Lerp(CarSteerLowSpeedRate, CarSteerHighSpeedRate, Mathf.Clamp01(_car.SpeedFactor));

            return Mathf.MoveTowards(_steer, rawSteer, rate * dt);
        }

        DriverIntent ReadKeyboard(bool tank, bool plane)
        {
            DriverIntent intent = default;
            float now = Time.unscaledTime;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) intent.Steer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) intent.Steer += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) intent.Throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) intent.Throttle -= 1f;
                if (kb.spaceKey.isPressed)
                {
                    if (tank) intent.Fire = true;
                    else intent.Handbrake = true;
                }
                if (kb.leftShiftKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
                    intent.UsePower = true;
                if (!tank && kb.eKey.wasPressedThisFrame)
                    intent.Boost = true;

                // Keyboard double-taps (within 0.28 s).
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                {
                    if (now - _lastUpTap <= DoubleTapWindow)
                    {
                        _lastUpTap = -10f;
                        if (plane) intent.Loop = true;
                        else if (!tank) intent.Boost = true;
                    }
                    else
                    {
                        _lastUpTap = now;
                    }
                }

                if (plane && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame))
                {
                    if (now - _lastLeftTap <= DoubleTapWindow)
                    {
                        _lastLeftTap = -10f;
                        intent.RollLeft = true;
                    }
                    else
                    {
                        _lastLeftTap = now;
                    }
                }

                if (plane && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))
                {
                    if (now - _lastRightTap <= DoubleTapWindow)
                    {
                        _lastRightTap = -10f;
                        intent.RollRight = true;
                    }
                    else
                    {
                        _lastRightTap = now;
                    }
                }

                if (plane && kb.spaceKey.wasPressedThisFrame)
                {
                    if (now - _lastSpaceTap <= DoubleTapWindow)
                    {
                        _lastSpaceTap = -10f;
                        intent.Boost = true;
                    }
                    else
                    {
                        _lastSpaceTap = now;
                    }
                }
            }
#else
            intent.Steer = UnityEngine.Input.GetAxisRaw("Horizontal");
            intent.Throttle = UnityEngine.Input.GetAxisRaw("Vertical");
            if (UnityEngine.Input.GetKey(KeyCode.Space))
            {
                if (tank) intent.Fire = true;
                else intent.Handbrake = true;
            }
            intent.UsePower = UnityEngine.Input.GetKeyDown(KeyCode.LeftShift) || UnityEngine.Input.GetKeyDown(KeyCode.LeftControl);
            if (!tank && UnityEngine.Input.GetKeyDown(KeyCode.E)) intent.Boost = true;

            if (UnityEngine.Input.GetKeyDown(KeyCode.W) || UnityEngine.Input.GetKeyDown(KeyCode.UpArrow))
            {
                if (now - _lastUpTap <= DoubleTapWindow)
                {
                    _lastUpTap = -10f;
                    if (plane) intent.Loop = true;
                    else if (!tank) intent.Boost = true;
                }
                else
                {
                    _lastUpTap = now;
                }
            }
            if (plane && (UnityEngine.Input.GetKeyDown(KeyCode.A) || UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow)))
            {
                if (now - _lastLeftTap <= DoubleTapWindow) { _lastLeftTap = -10f; intent.RollLeft = true; }
                else _lastLeftTap = now;
            }
            if (plane && (UnityEngine.Input.GetKeyDown(KeyCode.D) || UnityEngine.Input.GetKeyDown(KeyCode.RightArrow)))
            {
                if (now - _lastRightTap <= DoubleTapWindow) { _lastRightTap = -10f; intent.RollRight = true; }
                else _lastRightTap = now;
            }
            if (plane && UnityEngine.Input.GetKeyDown(KeyCode.Space))
            {
                if (now - _lastSpaceTap <= DoubleTapWindow) { _lastSpaceTap = -10f; intent.Boost = true; }
                else _lastSpaceTap = now;
            }
#endif
            return intent;
        }

        DriverIntent ReadController(VehicleType vehicle)
        {
            DriverIntent intent = default;
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return intent;

            Vector2 left = pad.leftStick.ReadValue();
            Vector2 right = pad.rightStick.ReadValue();
            float rt = pad.rightTrigger.ReadValue();
            float lt = pad.leftTrigger.ReadValue();

            if (vehicle == VehicleType.Tank)
            {
                ControlMap.Tank(left, _car.ForwardSpeed, ref _padTankReversing, out intent.Throttle, out intent.Steer);
                if (lt > 0.15f) intent.Throttle = Mathf.Min(intent.Throttle, -lt);

                if (right.sqrMagnitude > 0.25f * 0.25f)
                {
                    intent.HasAim = true;
                    intent.AimAngle = Mathf.Atan2(right.x, right.y) * Mathf.Rad2Deg;
                }

                intent.Fire = rt > 0.25f || pad.buttonSouth.isPressed;
            }
            else if (vehicle == VehicleType.Plane)
            {
                intent.Steer = ControlMap.Steer(left.x);
                intent.Throttle = ControlMap.Climb(left.y);
                intent.Handbrake = lt > 0.15f;

                if (pad.leftShoulder.wasPressedThisFrame) intent.RollLeft = true;
                if (pad.rightShoulder.wasPressedThisFrame) intent.RollRight = true;

                if (pad.buttonSouth.wasPressedThisFrame)
                {
                    if (left.x < -0.4f) intent.RollLeft = true;
                    else if (left.x > 0.4f) intent.RollRight = true;
                    else intent.Loop = true;
                }
            }
            else
            {
                intent.Steer = ControlMap.Steer(left.x);
                float gas = rt > 0.05f ? rt : 0f;
                float brake = lt > 0.05f ? lt : 0f;
                intent.Throttle = brake > 0.05f ? -brake : gas;
                intent.Handbrake = pad.buttonSouth.isPressed;

                if (vehicle == VehicleType.Bike || vehicle.IsWater())
                {
                    intent.Lean = ControlMap.Lean(left.y);
                    intent.UseLean = ControlDevices.Last == ControlDevice.Controller;
                }
            }

            if (pad.buttonWest.wasPressedThisFrame) intent.UsePower = true;
            if (vehicle != VehicleType.Tank && pad.buttonEast.wasPressedThisFrame) intent.Boost = true;
#endif
            return intent;
        }

        void ReadScreen(ref DriverIntent intent)
        {
            var touch = TouchControls.Instance;
            if (touch != null && touch.Visible)
                touch.Read(_car, ref intent);
        }
    }
}
