using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Reads the device accelerometer and converts phone tilt into a smoothed -1..1 steering value.
    /// On devices without an accelerometer, Available is false and callers fall back to the stick.
    /// </summary>
    public static class TiltSteer
    {
        const float DeadZoneDeg = 2.5f;
        const float SmoothRate = 12f;

        static bool _active;
        static float _smoothed;
        static int _lastReadFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _active = false;
            _smoothed = 0f;
            _lastReadFrame = -1;
        }

        /// <summary>True when the current device exposes an accelerometer.</summary>
        public static bool Available
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Accelerometer.current != null;
#else
                return false;
#endif
            }
        }

        /// <summary>Enables or disables the accelerometer sensor to save power when unused.</summary>
        public static void SetActive(bool on)
        {
            _active = on;
            if (!on)
            {
                _smoothed = 0f;
                _lastReadFrame = -1;
            }

#if ENABLE_INPUT_SYSTEM
            Accelerometer accel = Accelerometer.current;
            if (accel == null) return;

            if (on)
            {
                if (!accel.enabled) InputSystem.EnableDevice(accel);
            }
            else
            {
                if (accel.enabled) InputSystem.DisableDevice(accel);
            }
#endif
        }

        /// <summary>
        /// Pure tilt-to-steer conversion from raw gravity vector and Steering setting (0..1).
        /// Tilting the right side down yields a positive (right) steering value.
        /// </summary>
        public static float FromAcceleration(Vector3 a, float steering)
        {
            float angleDeg = Mathf.Atan2(a.x, Mathf.Max(0.45f, -a.y)) * Mathf.Rad2Deg;
            float absAngle = Mathf.Abs(angleDeg);
            if (absAngle <= DeadZoneDeg) return 0f;

            float s = Mathf.Clamp01(steering);
            float fullDeg = Mathf.Lerp(42f, 18f, s);
            float t = Mathf.Clamp01((absAngle - DeadZoneDeg) / Mathf.Max(1f, fullDeg - DeadZoneDeg));

            // Mild softness around straight ahead when Steering is low; linear at full sharpness.
            float curved = Mathf.Lerp(t, t * t, Mathf.Lerp(0.45f, 0f, s));
            return angleDeg < 0f ? -curved : curved;
        }

        /// <summary>Returns smoothed tilt steering in -1..1. Safe to call multiple times per frame.</summary>
        public static float Read()
        {
            if (!_active) return 0f;

#if ENABLE_INPUT_SYSTEM
            Accelerometer accel = Accelerometer.current;
            if (accel == null) return 0f;
            if (!accel.enabled) InputSystem.EnableDevice(accel);

            int frame = Time.frameCount;
            if (frame != _lastReadFrame)
            {
                _lastReadFrame = frame;
                float target = FromAcceleration(accel.acceleration.ReadValue(), ControlSettings.Steering);
                float dt = Mathf.Min(Time.deltaTime, 0.1f);
                if (dt > 0f)
                {
                    float alpha = 1f - Mathf.Exp(-SmoothRate * dt);
                    _smoothed = Mathf.Lerp(_smoothed, target, alpha);
                }
            }
            return _smoothed;
#else
            return 0f;
#endif
        }
    }
}
