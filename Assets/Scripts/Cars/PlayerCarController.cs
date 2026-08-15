using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Translates keyboard/gamepad into <see cref="CarInput"/>. The project is configured for the
    /// new Input System, so devices are polled directly — no .inputactions asset required.
    /// WASD or arrow keys steer, Space drifts, Left Shift / Left Ctrl fires the held power-up.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class PlayerCarController : MonoBehaviour
    {
        public float SteerSmoothing = 14f;
        public float ThrottleSmoothing = 10f;

        CarController _car;
        PowerUpUser _power;
        float _steer;
        float _throttle;
        bool _wasHandbrake;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _power = GetComponent<PowerUpUser>();
            _car.IsPlayer = true;
        }

        void Update()
        {
            float rawSteer, rawThrottle;
            bool handbrake, usePower;
            ReadDevices(out rawSteer, out rawThrottle, out handbrake, out usePower);

            if (!_car.ControlsEnabled)
            {
                rawSteer = 0f;
                rawThrottle = 0f;
                handbrake = false;
                usePower = false;
            }

            _steer = Mathf.MoveTowards(_steer, rawSteer, SteerSmoothing * Time.deltaTime);
            _throttle = Mathf.MoveTowards(_throttle, rawThrottle, ThrottleSmoothing * Time.deltaTime);

            // A tank has nothing to drift, so its drift control becomes the gun trigger.
            bool tank = _car.Vehicle == VehicleType.Tank;

            var input = new CarInput
            {
                Steer = _steer,
                Throttle = _throttle,
                Handbrake = !tank && handbrake,
                UsePower = usePower,
                Fire = tank && handbrake
            };
            _car.Input = input;

            // Letting go of the handbrake after a long slide pays out a mini boost.
            if (!tank)
            {
                if (_wasHandbrake && !handbrake) _car.ReleaseDriftBoost();
                _wasHandbrake = handbrake;
            }

            if (usePower && _power != null) _power.TryUse();
        }

        void ReadDevices(out float steer, out float throttle, out bool handbrake, out bool usePower)
        {
            steer = 0f;
            throttle = 0f;
            handbrake = false;
            usePower = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.spaceKey.isPressed) handbrake = true;
                if (kb.leftShiftKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame ||
                    kb.eKey.wasPressedThisFrame) usePower = true;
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
            }

            // On-screen buttons (phones/tablets) merge with everything else.
            var touch = TouchControls.Instance;
            if (touch != null && touch.Visible)
            {
                if (Mathf.Abs(touch.Steer) > Mathf.Abs(steer)) steer = touch.Steer;
                if (Mathf.Abs(touch.Throttle) > Mathf.Abs(throttle)) throttle = touch.Throttle;
                if (touch.Drift) handbrake = true;
                if (touch.ConsumePowerPress()) usePower = true;
            }
#else
            steer = UnityEngine.Input.GetAxisRaw("Horizontal");
            throttle = UnityEngine.Input.GetAxisRaw("Vertical");
            handbrake = UnityEngine.Input.GetKey(KeyCode.Space);
            usePower = UnityEngine.Input.GetKeyDown(KeyCode.LeftShift);
#endif
            steer = Mathf.Clamp(steer, -1f, 1f);
            throttle = Mathf.Clamp(throttle, -1f, 1f);
        }
    }
}
