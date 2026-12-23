using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Translates keyboard/gamepad/touch into <see cref="CarInput"/>. The project is configured for
    /// the new Input System, so devices are polled directly — no .inputactions asset required.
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
        public float CarStickNonLinearity = 0.35f;

        const float DoubleTapWindow = 0.28f;

        CarController _car;
        PowerUpUser _power;
        StuntTracker _stunt;
        float _steer;
        float _throttle;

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
        }

        void Update()
        {
            // Clear latched one-shot CarInput pulses once at least one FixedUpdate has run.
            float fixedNow = Time.fixedTime;
            if (_loopLatch && fixedNow > _loopLatchFixed) _loopLatch = false;
            if (_rollLeftLatch && fixedNow > _rollLeftLatchFixed) _rollLeftLatch = false;
            if (_rollRightLatch && fixedNow > _rollRightLatchFixed) _rollRightLatch = false;

            bool tank = _car.Vehicle == VehicleType.Tank;
            bool plane = _car.Vehicle == VehicleType.Plane;

            float rawSteer, rawThrottle;
            bool handbrake, usePower, boostRequest, loopRequest, rollLeftRequest, rollRightRequest;
            ReadDevices(tank, plane,
                out rawSteer, out rawThrottle, out handbrake, out usePower,
                out boostRequest, out loopRequest, out rollLeftRequest, out rollRightRequest);

            if (!_car.ControlsEnabled)
            {
                rawSteer = 0f;
                rawThrottle = 0f;
                handbrake = false;
                usePower = false;
                boostRequest = false;
                loopRequest = false;
                rollLeftRequest = false;
                rollRightRequest = false;
                _loopLatch = false;
                _rollLeftLatch = false;
                _rollRightLatch = false;
            }

            float shapedSteer = ShapeCarSteer(rawSteer, Time.deltaTime);
            _steer = shapedSteer;
            _throttle = Mathf.MoveTowards(_throttle, rawThrottle, ThrottleSmoothing * Time.deltaTime);

            // Single boost firing path: StuntTracker.TryFireBoost() calls CarController.AddBoost directly.
            // Input.Boost stays false so boost can never be counted twice.
            if (!tank && boostRequest && _stunt != null)
                _stunt.TryFireBoost();

            // Plane double-tap aerobatics: UP = Loop, arrows = RollLeft / RollRight.
            if (plane)
            {
                if (loopRequest)
                {
                    _loopLatch = true;
                    _loopLatchFixed = fixedNow;
                }
                if (rollLeftRequest)
                {
                    _rollLeftLatch = true;
                    _rollLeftLatchFixed = fixedNow;
                }
                if (rollRightRequest)
                {
                    _rollRightLatch = true;
                    _rollRightLatchFixed = fixedNow;
                }
                if ((loopRequest || rollLeftRequest || rollRightRequest) && _stunt != null)
                    _stunt.NotifyPlaneManeuver(loopRequest, rollLeftRequest, rollRightRequest);
            }

            // A tank has nothing to drift, so its drift control becomes the gun trigger.
            var input = new CarInput
            {
                Steer = _steer,
                Throttle = _throttle,
                Handbrake = !tank && handbrake,
                UsePower = usePower,
                Fire = tank && handbrake,
                RollLeft = plane && _rollLeftLatch,
                RollRight = plane && _rollRightLatch,
                Loop = plane && _loopLatch,
                Boost = false
            };
            _car.Input = input;

            if (usePower && _power != null) _power.TryUse();
        }

        float ShapeCarSteer(float rawSteer, float dt)
        {
            if (_car == null || _car.Vehicle != VehicleType.Car || !PhysicsSettings.UseTyreModel)
                return Mathf.MoveTowards(_steer, rawSteer, SteerSmoothing * dt);

            // Mild non-linear curve gives analog sticks fine precision around the 7 deg tyre peak
            // while preserving full lock at +/-1 (and leaving digital +/-1 inputs unchanged).
            float absRaw = Mathf.Abs(rawSteer);
            float curved = absRaw > 0.001f
                ? Mathf.Sign(rawSteer) * Mathf.Lerp(absRaw, absRaw * absRaw, Mathf.Clamp01(CarStickNonLinearity))
                : 0f;

            // Returning toward centre or snapping across zero to countersteer stays fast;
            // building turn-in at high speed ramps more progressively so tap-steering never twitches.
            bool reversingOrCentering = absRaw < 0.05f
                || (rawSteer * _steer < 0f)
                || absRaw < Mathf.Abs(_steer);
            bool countersteering = _car.LateralSpeed * rawSteer > 0.5f && _car.ForwardSpeed > 4f;

            float rate = (reversingOrCentering || countersteering)
                ? CarSteerReturnRate
                : Mathf.Lerp(CarSteerLowSpeedRate, CarSteerHighSpeedRate, Mathf.Clamp01(_car.SpeedFactor));

            return Mathf.MoveTowards(_steer, curved, rate * dt);
        }

        void ReadDevices(bool tank, bool plane,
                         out float steer, out float throttle, out bool handbrake, out bool usePower,
                         out bool boostRequest, out bool loopRequest,
                         out bool rollLeftRequest, out bool rollRightRequest)
        {
            steer = 0f;
            throttle = 0f;
            handbrake = false;
            usePower = false;
            boostRequest = false;
            loopRequest = false;
            rollLeftRequest = false;
            rollRightRequest = false;

            float now = Time.unscaledTime;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.spaceKey.isPressed) handbrake = true;
                if (kb.leftShiftKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
                    usePower = true;
                if (!tank && kb.eKey.wasPressedThisFrame)
                    boostRequest = true;

                // Keyboard double-taps mirror touch double-taps (within 0.28 s).
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                {
                    if (now - _lastUpTap <= DoubleTapWindow)
                    {
                        _lastUpTap = -10f;
                        if (plane) loopRequest = true;
                        else if (!tank) boostRequest = true;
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
                        rollLeftRequest = true;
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
                        rollRightRequest = true;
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
                        boostRequest = true;
                    }
                    else
                    {
                        _lastSpaceTap = now;
                    }
                }
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (Mathf.Abs(stick.x) > Mathf.Abs(steer)) steer = stick.x;
                float pedals = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(pedals) > Mathf.Abs(throttle)) throttle = pedals;
                if (pad.buttonSouth.isPressed) handbrake = true;
                if (pad.buttonWest.wasPressedThisFrame) usePower = true;
                if (!tank && pad.buttonEast.wasPressedThisFrame) boostRequest = true;
            }
#else
            steer = UnityEngine.Input.GetAxisRaw("Horizontal");
            throttle = UnityEngine.Input.GetAxisRaw("Vertical");
            handbrake = UnityEngine.Input.GetKey(KeyCode.Space);
            usePower = UnityEngine.Input.GetKeyDown(KeyCode.LeftShift) || UnityEngine.Input.GetKeyDown(KeyCode.LeftControl);
            if (!tank && UnityEngine.Input.GetKeyDown(KeyCode.E)) boostRequest = true;

            if (UnityEngine.Input.GetKeyDown(KeyCode.W) || UnityEngine.Input.GetKeyDown(KeyCode.UpArrow))
            {
                if (now - _lastUpTap <= DoubleTapWindow)
                {
                    _lastUpTap = -10f;
                    if (plane) loopRequest = true;
                    else if (!tank) boostRequest = true;
                }
                else
                {
                    _lastUpTap = now;
                }
            }
            if (plane && (UnityEngine.Input.GetKeyDown(KeyCode.A) || UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow)))
            {
                if (now - _lastLeftTap <= DoubleTapWindow) { _lastLeftTap = -10f; rollLeftRequest = true; }
                else _lastLeftTap = now;
            }
            if (plane && (UnityEngine.Input.GetKeyDown(KeyCode.D) || UnityEngine.Input.GetKeyDown(KeyCode.RightArrow)))
            {
                if (now - _lastRightTap <= DoubleTapWindow) { _lastRightTap = -10f; rollRightRequest = true; }
                else _lastRightTap = now;
            }
            if (plane && UnityEngine.Input.GetKeyDown(KeyCode.Space))
            {
                if (now - _lastSpaceTap <= DoubleTapWindow) { _lastSpaceTap = -10f; boostRequest = true; }
                else _lastSpaceTap = now;
            }
#endif
            // On-screen buttons (phones/tablets) merge with everything else.
            var touch = TouchControls.Instance;
            if (touch != null && touch.Visible)
            {
                if (Mathf.Abs(touch.Steer) > Mathf.Abs(steer)) steer = touch.Steer;
                if (Mathf.Abs(touch.Throttle) > Mathf.Abs(throttle)) throttle = touch.Throttle;
                if (touch.Drift) handbrake = true;
                if (touch.ConsumePowerPress()) usePower = true;
                if (touch.ConsumeBoostPress()) boostRequest = true;
                if (touch.ConsumeLoopPress()) loopRequest = true;
                if (touch.ConsumeRollLeftPress()) rollLeftRequest = true;
                if (touch.ConsumeRollRightPress()) rollRightRequest = true;
            }

            steer = Mathf.Clamp(steer, -1f, 1f);
            throttle = Mathf.Clamp(throttle, -1f, 1f);
        }
    }
}
