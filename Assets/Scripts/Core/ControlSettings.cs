using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace CartoonRacer
{
    public enum ControlScheme
    {
        Stick = 0,
        Tilt = 1,
        Buttons = 2
    }

    /// <summary>
    /// Player control preferences persisted in PlayerPrefs. Loaded lazily once, saved immediately
    /// on change, and kept purely in memory during automated runs, tests, or when -ctl is passed.
    /// </summary>
    public static class ControlSettings
    {
        const string SchemeKey = "cr_ctl_scheme";
        const string AutoGasKey = "cr_ctl_autogas";
        const string LeftHandedKey = "cr_ctl_left";
        const string VibrationKey = "cr_ctl_vibrate";
        const string PullToClimbKey = "cr_ctl_pullclimb";
        const string ButtonSizeKey = "cr_ctl_size";
        const string SteeringKey = "cr_ctl_steer";
        const string LayoutKey = "cr_ctl_layout";

        const ControlScheme DefaultScheme = ControlScheme.Stick;
        const bool DefaultAutoGas = true;
        const bool DefaultLeftHanded = false;
        const bool DefaultVibration = true;
        const bool DefaultPullToClimb = false;
        const float DefaultButtonSize = 0.5f;
        const float DefaultSteering = 0.5f;

        /// <summary>Fired after any setting or layout offset actually changes.</summary>
        public static event Action Changed;

        /// <summary>When true, settings never read from or write to PlayerPrefs (for tests).</summary>
        public static bool MemoryOnly;

        static bool _loaded;
        static bool _ctlParsed;
        static bool _hasCtlSwitch;

        static ControlScheme _scheme = DefaultScheme;
        static bool _autoGas = DefaultAutoGas;
        static bool _leftHanded = DefaultLeftHanded;
        static bool _vibration = DefaultVibration;
        static bool _pullToClimb = DefaultPullToClimb;
        static float _buttonSize = DefaultButtonSize;
        static float _steering = DefaultSteering;
        static readonly Dictionary<string, Vector2> _offsets = new Dictionary<string, Vector2>(8);
        static readonly StringBuilder _layoutSb = new StringBuilder(128);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Changed = null;
            MemoryOnly = false;
            _loaded = false;
            _ctlParsed = false;
            _hasCtlSwitch = false;
            _scheme = DefaultScheme;
            _autoGas = DefaultAutoGas;
            _leftHanded = DefaultLeftHanded;
            _vibration = DefaultVibration;
            _pullToClimb = DefaultPullToClimb;
            _buttonSize = DefaultButtonSize;
            _steering = DefaultSteering;
            _offsets.Clear();
        }

        /// <summary>False in automatic runs and with the -ctl test switch: then nothing may be saved.</summary>
        public static bool CanPersist
        {
            get { EnsureLoaded(); return !MemoryOnly && !_hasCtlSwitch && !GhostLap.IsAutomatedRun(); }
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _scheme = DefaultScheme;
            _autoGas = DefaultAutoGas;
            _leftHanded = DefaultLeftHanded;
            _vibration = DefaultVibration;
            _pullToClimb = DefaultPullToClimb;
            _buttonSize = DefaultButtonSize;
            _steering = DefaultSteering;
            _offsets.Clear();

            if (!MemoryOnly)
            {
                int rawScheme = PlayerPrefs.GetInt(SchemeKey, (int)DefaultScheme);
                _scheme = (ControlScheme)Mathf.Clamp(rawScheme, (int)ControlScheme.Stick, (int)ControlScheme.Buttons);
                _autoGas = PlayerPrefs.GetInt(AutoGasKey, DefaultAutoGas ? 1 : 0) != 0;
                _leftHanded = PlayerPrefs.GetInt(LeftHandedKey, DefaultLeftHanded ? 1 : 0) != 0;
                _vibration = PlayerPrefs.GetInt(VibrationKey, DefaultVibration ? 1 : 0) != 0;
                _pullToClimb = PlayerPrefs.GetInt(PullToClimbKey, DefaultPullToClimb ? 1 : 0) != 0;
                _buttonSize = Mathf.Clamp01(PlayerPrefs.GetFloat(ButtonSizeKey, DefaultButtonSize));
                _steering = Mathf.Clamp01(PlayerPrefs.GetFloat(SteeringKey, DefaultSteering));
                ParseLayout(PlayerPrefs.GetString(LayoutKey, ""));
                ParseCommandLineOnce();
            }
        }

        static void ParseCommandLineOnce()
        {
            if (_ctlParsed) return;
            _ctlParsed = true;

            string[] args = Environment.GetCommandLineArgs();
            if (args == null) return;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.IsNullOrEmpty(a)) continue;

                if (string.Equals(a, "-ctl", StringComparison.OrdinalIgnoreCase))
                {
                    _hasCtlSwitch = true;
                    if (i + 1 < args.Length)
                        ApplyCtlWords(args[i + 1]);
                    return;
                }

                if (a.StartsWith("-ctl=", StringComparison.OrdinalIgnoreCase))
                {
                    _hasCtlSwitch = true;
                    ApplyCtlWords(a.Substring(5));
                    return;
                }
            }
        }

        /// <summary>Applies comma-separated -ctl words in memory (for tests and startup).</summary>
        public static void ApplyCtlWords(string csv)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(csv)) return;

            string cleaned = csv.Trim().Trim('"');
            string[] parts = cleaned.Split(',');
            bool changed = false;

            for (int i = 0; i < parts.Length; i++)
            {
                string word = parts[i].Trim();
                if (string.IsNullOrEmpty(word)) continue;

                if (string.Equals(word, "stick", StringComparison.OrdinalIgnoreCase))
                {
                    if (_scheme != ControlScheme.Stick) { _scheme = ControlScheme.Stick; changed = true; }
                }
                else if (string.Equals(word, "tilt", StringComparison.OrdinalIgnoreCase))
                {
                    if (_scheme != ControlScheme.Tilt) { _scheme = ControlScheme.Tilt; changed = true; }
                }
                else if (string.Equals(word, "buttons", StringComparison.OrdinalIgnoreCase))
                {
                    if (_scheme != ControlScheme.Buttons) { _scheme = ControlScheme.Buttons; changed = true; }
                }
                else if (string.Equals(word, "auto", StringComparison.OrdinalIgnoreCase))
                {
                    if (!_autoGas) { _autoGas = true; changed = true; }
                }
                else if (string.Equals(word, "manual", StringComparison.OrdinalIgnoreCase))
                {
                    if (_autoGas) { _autoGas = false; changed = true; }
                }
                else if (string.Equals(word, "left", StringComparison.OrdinalIgnoreCase))
                {
                    if (!_leftHanded) { _leftHanded = true; changed = true; }
                }
                else if (string.Equals(word, "right", StringComparison.OrdinalIgnoreCase))
                {
                    if (_leftHanded) { _leftHanded = false; changed = true; }
                }
                else if (string.Equals(word, "buzz", StringComparison.OrdinalIgnoreCase))
                {
                    if (!_vibration) { _vibration = true; changed = true; }
                }
                else if (string.Equals(word, "nobuzz", StringComparison.OrdinalIgnoreCase))
                {
                    if (_vibration) { _vibration = false; changed = true; }
                }
                else if (string.Equals(word, "push", StringComparison.OrdinalIgnoreCase))
                {
                    if (_pullToClimb) { _pullToClimb = false; changed = true; }
                }
                else if (string.Equals(word, "pull", StringComparison.OrdinalIgnoreCase))
                {
                    if (!_pullToClimb) { _pullToClimb = true; changed = true; }
                }
                else if (word.StartsWith("size=", StringComparison.OrdinalIgnoreCase))
                {
                    float val;
                    if (float.TryParse(word.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                    {
                        float c = Mathf.Clamp01(val);
                        if (!Mathf.Approximately(c, _buttonSize)) { _buttonSize = c; changed = true; }
                    }
                }
                else if (word.StartsWith("steer=", StringComparison.OrdinalIgnoreCase))
                {
                    float val;
                    if (float.TryParse(word.Substring(6), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                    {
                        float c = Mathf.Clamp01(val);
                        if (!Mathf.Approximately(c, _steering)) { _steering = c; changed = true; }
                    }
                }
            }

            if (changed) NotifyChanged();
        }

        /// <summary>Clears lazy-load and -ctl flags so settings load cleanly (for tests).</summary>
        public static void ResetLoadedFlagForTest()
        {
            _loaded = false;
            _ctlParsed = false;
            _hasCtlSwitch = false;
        }

        /// <summary>Encodes custom layout offsets into one invariant-culture string (for tests and saving).</summary>
        public static string SerializeLayout()
        {
            EnsureLoaded();
            if (_offsets.Count == 0) return "";

            _layoutSb.Length = 0;
            bool first = true;
            foreach (KeyValuePair<string, Vector2> kv in _offsets)
            {
                if (!first) _layoutSb.Append(';');
                first = false;
                _layoutSb.Append(kv.Key);
                _layoutSb.Append(':');
                _layoutSb.Append(kv.Value.x.ToString("F1", CultureInfo.InvariantCulture));
                _layoutSb.Append(',');
                _layoutSb.Append(kv.Value.y.ToString("F1", CultureInfo.InvariantCulture));
            }
            return _layoutSb.ToString();
        }

        /// <summary>Loads custom layout offsets from an encoded string (for tests and loading).</summary>
        public static void ParseLayout(string raw)
        {
            _offsets.Clear();
            if (string.IsNullOrEmpty(raw)) return;

            string[] entries = raw.Split(';');
            for (int i = 0; i < entries.Length; i++)
            {
                string entry = entries[i];
                if (string.IsNullOrEmpty(entry)) continue;

                int colon = entry.IndexOf(':');
                if (colon <= 0 || colon >= entry.Length - 1) continue;

                string id = entry.Substring(0, colon).Trim();
                if (string.IsNullOrEmpty(id)) continue;

                string coords = entry.Substring(colon + 1);
                int comma = coords.IndexOf(',');
                if (comma <= 0 || comma >= coords.Length - 1) continue;

                float x, y;
                if (float.TryParse(coords.Substring(0, comma), NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                    && float.TryParse(coords.Substring(comma + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out y))
                {
                    if (Mathf.Abs(x) >= 0.005f || Mathf.Abs(y) >= 0.005f)
                        _offsets[id] = new Vector2(x, y);
                }
            }
        }

        static void NotifyChanged()
        {
            Action handler = Changed;
            if (handler != null) handler();
        }

        static void SaveInt(string key, int value)
        {
            if (!CanPersist) return;
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }

        static void SaveFloat(string key, float value)
        {
            if (!CanPersist) return;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }

        static void SaveLayout()
        {
            if (!CanPersist) return;
            if (_offsets.Count == 0)
                PlayerPrefs.DeleteKey(LayoutKey);
            else
                PlayerPrefs.SetString(LayoutKey, SerializeLayout());
            PlayerPrefs.Save();
        }

        public static ControlScheme Scheme
        {
            get
            {
                EnsureLoaded();
                return _scheme;
            }
            set
            {
                EnsureLoaded();
                ControlScheme clamped = (ControlScheme)Mathf.Clamp((int)value, (int)ControlScheme.Stick, (int)ControlScheme.Buttons);
                if (clamped == _scheme) return;
                _scheme = clamped;
                SaveInt(SchemeKey, (int)_scheme);
                NotifyChanged();
            }
        }

        public static bool AutoGas
        {
            get
            {
                EnsureLoaded();
                return _autoGas;
            }
            set
            {
                EnsureLoaded();
                if (value == _autoGas) return;
                _autoGas = value;
                SaveInt(AutoGasKey, value ? 1 : 0);
                NotifyChanged();
            }
        }

        public static bool LeftHanded
        {
            get
            {
                EnsureLoaded();
                return _leftHanded;
            }
            set
            {
                EnsureLoaded();
                if (value == _leftHanded) return;
                _leftHanded = value;
                SaveInt(LeftHandedKey, value ? 1 : 0);
                NotifyChanged();
            }
        }

        public static bool Vibration
        {
            get
            {
                EnsureLoaded();
                return _vibration;
            }
            set
            {
                EnsureLoaded();
                if (value == _vibration) return;
                _vibration = value;
                SaveInt(VibrationKey, value ? 1 : 0);
                if (!value) Haptics.Stop();
                NotifyChanged();
            }
        }

        public static bool PullToClimb
        {
            get
            {
                EnsureLoaded();
                return _pullToClimb;
            }
            set
            {
                EnsureLoaded();
                if (value == _pullToClimb) return;
                _pullToClimb = value;
                SaveInt(PullToClimbKey, value ? 1 : 0);
                NotifyChanged();
            }
        }

        public static float ButtonSize
        {
            get
            {
                EnsureLoaded();
                return _buttonSize;
            }
            set
            {
                EnsureLoaded();
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(clamped, _buttonSize)) return;
                _buttonSize = clamped;
                SaveFloat(ButtonSizeKey, _buttonSize);
                NotifyChanged();
            }
        }

        public static float Steering
        {
            get
            {
                EnsureLoaded();
                return _steering;
            }
            set
            {
                EnsureLoaded();
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(clamped, _steering)) return;
                _steering = clamped;
                SaveFloat(SteeringKey, _steering);
                NotifyChanged();
            }
        }

        /// <summary>Two linear segments: 0 -> 0.80, 0.5 -> 1.00, 1 -> 1.25.</summary>
        public static float ButtonScale
        {
            get
            {
                float s = ButtonSize;
                return s <= 0.5f
                    ? Mathf.Lerp(0.80f, 1.00f, s * 2f)
                    : Mathf.Lerp(1.00f, 1.25f, (s - 0.5f) * 2f);
            }
        }

        public static Vector2 GetOffset(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id)) return Vector2.zero;
            Vector2 off;
            return _offsets.TryGetValue(id, out off) ? off : Vector2.zero;
        }

        public static void SetOffset(string id, Vector2 offset)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id)) return;

            bool isZero = Mathf.Abs(offset.x) < 0.005f && Mathf.Abs(offset.y) < 0.005f;
            Vector2 existing;
            bool had = _offsets.TryGetValue(id, out existing);

            if (isZero)
            {
                if (!had) return;
                _offsets.Remove(id);
            }
            else
            {
                if (had && (existing - offset).sqrMagnitude < 1e-6f) return;
                _offsets[id] = offset;
            }

            SaveLayout();
            NotifyChanged();
        }

        public static bool HasOwnLayout
        {
            get
            {
                EnsureLoaded();
                return _offsets.Count > 0;
            }
        }

        public static void ResetLayout()
        {
            EnsureLoaded();
            if (_offsets.Count == 0) return;
            _offsets.Clear();
            SaveLayout();
            NotifyChanged();
        }

        public static void ResetAll()
        {
            EnsureLoaded();
            bool anyChanged =
                _scheme != DefaultScheme
                || _autoGas != DefaultAutoGas
                || _leftHanded != DefaultLeftHanded
                || _vibration != DefaultVibration
                || _pullToClimb != DefaultPullToClimb
                || !Mathf.Approximately(_buttonSize, DefaultButtonSize)
                || !Mathf.Approximately(_steering, DefaultSteering)
                || _offsets.Count > 0;

            if (!anyChanged) return;

            _scheme = DefaultScheme;
            _autoGas = DefaultAutoGas;
            _leftHanded = DefaultLeftHanded;
            _vibration = DefaultVibration;
            _pullToClimb = DefaultPullToClimb;
            _buttonSize = DefaultButtonSize;
            _steering = DefaultSteering;
            _offsets.Clear();

            if (CanPersist)
            {
                PlayerPrefs.SetInt(SchemeKey, (int)_scheme);
                PlayerPrefs.SetInt(AutoGasKey, _autoGas ? 1 : 0);
                PlayerPrefs.SetInt(LeftHandedKey, _leftHanded ? 1 : 0);
                PlayerPrefs.SetInt(VibrationKey, _vibration ? 1 : 0);
                PlayerPrefs.SetInt(PullToClimbKey, _pullToClimb ? 1 : 0);
                PlayerPrefs.SetFloat(ButtonSizeKey, _buttonSize);
                PlayerPrefs.SetFloat(SteeringKey, _steering);
                PlayerPrefs.DeleteKey(LayoutKey);
                PlayerPrefs.Save();
            }

            NotifyChanged();
        }
    }
}
