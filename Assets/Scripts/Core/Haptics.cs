using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Short driving vibrations on Android phones and connected game controllers. Never throws:
    /// after any Android Java error, phone vibration switches off for the rest of the session.
    /// </summary>
    public static class Haptics
    {
        const float HumChangeThreshold = 0.25f;

        /// <summary>Public counters inspected by automated checks.</summary>
        public static int TickCount { get; private set; }
        public static int ThumpCount { get; private set; }
        public static bool HumOn { get; private set; }

        static float _humStrength = -1f;
        static bool _humOnPad;                  // the device the running hum is on: controller or phone

        // Controller rumble pulse and motor state
        static float _pulseLow;
        static float _pulseHigh;
        static float _pulseUntil;
        static float _lastMotorLow;
        static float _lastMotorHigh;
        static HapticsRunner _runner;
#if ENABLE_INPUT_SYSTEM
        static Gamepad _lastGamepad;
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        static bool _androidInit;
        static bool _androidDisabled;
        static int _sdkInt;
        static bool _hasAmplitudeControl;
        static AndroidJavaObject _vibrator;
        static AndroidJavaClass _vibrationEffectClass;
        static bool _androidHumInterrupted;
        static float _androidResumeHumAt;
        static readonly long[] HumTimings = { 0L, 22L, 34L };
        static readonly int[] HumAmps = new int[3];
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            TickCount = 0;
            ThumpCount = 0;
            HumOn = false;
            _humStrength = -1f;
            _humOnPad = false;
            _pulseLow = 0f;
            _pulseHigh = 0f;
            _pulseUntil = 0f;
            _lastMotorLow = 0f;
            _lastMotorHigh = 0f;
            _runner = null;
#if ENABLE_INPUT_SYSTEM
            _lastGamepad = null;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            _androidInit = false;
            _androidDisabled = false;
            _sdkInt = 0;
            _hasAmplitudeControl = false;
            _vibrator = null;
            _vibrationEffectClass = null;
            _androidHumInterrupted = false;
            _androidResumeHumAt = 0f;
#endif
        }

        /// <summary>Stops vibration and resets test counters (for tests).</summary>
        public static void ResetCountersForTest()
        {
            Stop();
            TickCount = 0;
            ThumpCount = 0;
        }

        /// <summary>Very short, light tap (for example when the stick reaches full throw).</summary>
        public static void Tick()
        {
            if (!ControlSettings.Vibration) return;
            TickCount++;

            if (UseControllerRumble())
            {
                StartGamepadPulse(0f, 0.35f, 0.04f);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidTick();
#endif
        }

        /// <summary>Single impact push scaled by strength01 (boost, tank shot, landing).</summary>
        public static void Thump(float strength01)
        {
            if (!ControlSettings.Vibration) return;
            float s = Mathf.Clamp01(strength01);
            ThumpCount++;

            if (UseControllerRumble())
            {
                float low = Mathf.Lerp(0.28f, 0.85f, s);
                float high = Mathf.Lerp(0.20f, 0.65f, s);
                float dur = Mathf.Lerp(0.06f, 0.14f, s);
                StartGamepadPulse(low, high, dur);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidThump(s);
#endif
        }

        /// <summary>Light continuous hum while drifting; safe to call every frame.</summary>
        public static void Hum(bool on, float strength01)
        {
            if (!ControlSettings.Vibration)
            {
                if (HumOn) Stop();
                return;
            }

            // Changed between touch and controller in the middle of a drift: silence the first one.
            bool usePad = UseControllerRumble();
            if (HumOn && usePad != _humOnPad) Stop();

            float s = on ? Mathf.Clamp01(strength01) : 0f;
            if (on == HumOn && (!on || Mathf.Abs(s - _humStrength) <= HumChangeThreshold))
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (on && _androidHumInterrupted && Time.unscaledTime >= _androidResumeHumAt && !usePad)
                {
                    _androidHumInterrupted = false;
                    _androidResumeHumAt = 0f;
                    _humStrength = s;
                    AndroidHum(true, s);
                }
#endif
                return;
            }

            HumOn = on;
            _humStrength = on ? s : -1f;
            _humOnPad = on && usePad;

            if (on) EnsureRunner();

            if (usePad)
            {
                ApplyGamepadMotors();
                return;
            }

            // If we switched away from a controller, make sure its motors are zeroed.
            ZeroGamepadMotors();

#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidHum(on, s);
#endif
        }

        /// <summary>Stops all phone and controller vibrations immediately.</summary>
        public static void Stop()
        {
            bool wasHum = HumOn;
            HumOn = false;
            _humStrength = -1f;
            _pulseLow = 0f;
            _pulseHigh = 0f;
            _pulseUntil = 0f;

            ZeroGamepadMotors();

#if UNITY_ANDROID && !UNITY_EDITOR
            _androidHumInterrupted = false;
            _androidResumeHumAt = 0f;
            if (wasHum || (_androidInit && !_androidDisabled))
                AndroidCancel();
#else
            _ = wasHum;
#endif
        }

        static bool UseControllerRumble()
        {
#if ENABLE_INPUT_SYSTEM
            return ControlDevices.Last == ControlDevice.Controller && Gamepad.current != null;
#else
            return false;
#endif
        }

        static void EnsureRunner()
        {
            if (_runner != null || !Application.isPlaying) return;
            var go = new GameObject("HapticsRunner");
            go.hideFlags = HideFlags.HideInHierarchy;
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<HapticsRunner>();
        }

        static void StartGamepadPulse(float low, float high, float duration)
        {
            if (!Application.isPlaying) return;
            EnsureRunner();
            float now = Time.unscaledTime;
            if (now < _pulseUntil)
            {
                _pulseLow = Mathf.Max(_pulseLow, low);
                _pulseHigh = Mathf.Max(_pulseHigh, high);
                _pulseUntil = Mathf.Max(_pulseUntil, now + duration);
            }
            else
            {
                _pulseLow = low;
                _pulseHigh = high;
                _pulseUntil = now + duration;
            }
            ApplyGamepadMotors();
        }

        static void ApplyGamepadMotors()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad pad = Gamepad.current;
            if (_lastGamepad != null && _lastGamepad != pad)
            {
                SafeSetMotorSpeeds(_lastGamepad, 0f, 0f);
                _lastGamepad = null;
                _lastMotorLow = 0f;
                _lastMotorHigh = 0f;
            }

            if (pad == null) return;

            float low = 0f;
            float high = 0f;
            if (HumOn && _humStrength >= 0f)
            {
                low = Mathf.Lerp(0.08f, 0.24f, _humStrength);
                high = Mathf.Lerp(0.12f, 0.34f, _humStrength);
            }
            if (_pulseUntil > 0f && Time.unscaledTime < _pulseUntil)
            {
                low = Mathf.Max(low, _pulseLow);
                high = Mathf.Max(high, _pulseHigh);
            }

            if (Mathf.Approximately(low, _lastMotorLow) && Mathf.Approximately(high, _lastMotorHigh) && _lastGamepad == pad)
                return;

            SafeSetMotorSpeeds(pad, low, high);
            _lastGamepad = (low > 0f || high > 0f) ? pad : null;
            _lastMotorLow = low;
            _lastMotorHigh = high;
#endif
        }

        static void ZeroGamepadMotors()
        {
#if ENABLE_INPUT_SYSTEM
            if (_lastGamepad != null)
            {
                SafeSetMotorSpeeds(_lastGamepad, 0f, 0f);
                _lastGamepad = null;
            }
            else if (_lastMotorLow > 0f || _lastMotorHigh > 0f)
            {
                Gamepad pad = Gamepad.current;
                if (pad != null) SafeSetMotorSpeeds(pad, 0f, 0f);
            }
            _lastMotorLow = 0f;
            _lastMotorHigh = 0f;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static void SafeSetMotorSpeeds(Gamepad pad, float low, float high)
        {
            try
            {
                if (pad != null && pad.added)
                    pad.SetMotorSpeeds(low, high);
            }
            catch
            {
                // Ignore disconnected or non-rumble gamepads.
            }
        }
#endif

        static void TickRunner()
        {
            if (!ControlSettings.Vibration || Time.timeScale <= 0f)
            {
                if (HumOn || _pulseUntil > 0f || _lastMotorLow > 0f || _lastMotorHigh > 0f)
                    Stop();
                return;
            }

            if (!UseControllerRumble())
            {
                if (_pulseUntil > 0f || _lastMotorLow > 0f || _lastMotorHigh > 0f)
                {
                    _pulseUntil = 0f;
                    _pulseLow = 0f;
                    _pulseHigh = 0f;
                    ZeroGamepadMotors();
                }
                return;
            }

            if (_pulseUntil > 0f && Time.unscaledTime >= _pulseUntil)
            {
                _pulseUntil = 0f;
                _pulseLow = 0f;
                _pulseHigh = 0f;
                ApplyGamepadMotors();
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static bool EnsureAndroidVibrator()
        {
            if (_androidDisabled) return false;
            if (_androidInit) return _vibrator != null;
            _androidInit = true;

            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    _sdkInt = version.GetStatic<int>("SDK_INT");

                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null) { _androidDisabled = true; return false; }
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }

                if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator"))
                {
                    _vibrator = null;
                    _androidDisabled = true;
                    return false;
                }

                if (_sdkInt >= 26)
                {
                    _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    _hasAmplitudeControl = _vibrator.Call<bool>("hasAmplitudeControl");
                }
                return true;
            }
            catch
            {
                _androidDisabled = true;
                _vibrator = null;
                _vibrationEffectClass = null;
                return false;
            }
        }

        static void AndroidTick()
        {
            if (!EnsureAndroidVibrator()) return;
            try
            {
                if (_sdkInt >= 29 && _vibrationEffectClass != null)
                {
                    // EFFECT_TICK = 2 on API 29+.
                    using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createPredefined", 2))
                        _vibrator.Call("vibrate", effect);
                }
                else if (_sdkInt >= 26 && _vibrationEffectClass != null)
                {
                    int amp = _hasAmplitudeControl ? 60 : -1;
                    using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", 12L, amp))
                        _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", 12L);
                }

                if (HumOn)
                {
                    _androidHumInterrupted = true;
                    float resumeAt = Time.unscaledTime + 0.042f; // 12 ms tick + 30 ms margin
                    if (resumeAt > _androidResumeHumAt) _androidResumeHumAt = resumeAt;
                }
            }
            catch
            {
                _androidDisabled = true;
            }
        }

        static void AndroidThump(float strength01)
        {
            if (!EnsureAndroidVibrator()) return;
            try
            {
                long ms = (long)Mathf.RoundToInt(Mathf.Lerp(18f, 45f, strength01));
                if (_sdkInt >= 26 && _vibrationEffectClass != null)
                {
                    int amp = _hasAmplitudeControl ? Mathf.RoundToInt(Mathf.Lerp(90f, 220f, strength01)) : -1;
                    using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amp))
                        _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", ms);
                }

                if (HumOn)
                {
                    _androidHumInterrupted = true;
                    float resumeAt = Time.unscaledTime + ms * 0.001f + 0.030f;
                    if (resumeAt > _androidResumeHumAt) _androidResumeHumAt = resumeAt;
                }
            }
            catch
            {
                _androidDisabled = true;
            }
        }

        static void AndroidHum(bool on, float strength01)
        {
            _androidHumInterrupted = false;
            _androidResumeHumAt = 0f;
            if (!EnsureAndroidVibrator()) return;
            try
            {
                if (!on)
                {
                    _vibrator.Call("cancel");
                    return;
                }
                if (_sdkInt < 26 || !_hasAmplitudeControl || _vibrationEffectClass == null)
                    return;

                int amp = Mathf.RoundToInt(Mathf.Lerp(25f, 70f, strength01));
                HumAmps[0] = 0;
                HumAmps[1] = amp;
                HumAmps[2] = 0;
                using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", HumTimings, HumAmps, 0))
                    _vibrator.Call("vibrate", effect);
            }
            catch
            {
                _androidDisabled = true;
            }
        }

        static void AndroidCancel()
        {
            if (_androidDisabled || _vibrator == null) return;
            try
            {
                _vibrator.Call("cancel");
            }
            catch
            {
                _androidDisabled = true;
            }
        }
#endif

        sealed class HapticsRunner : MonoBehaviour
        {
            void Update()
            {
                TickRunner();
            }

            void OnApplicationPause(bool paused)
            {
                if (paused) Stop();
            }

            void OnApplicationFocus(bool hasFocus)
            {
                if (!hasFocus) Stop();
            }

            void OnApplicationQuit()
            {
                Stop();
            }

            void OnDestroy()
            {
                Stop();
                if (_runner == this) _runner = null;
            }
        }
    }
}
