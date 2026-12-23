using UnityEngine;

namespace CartoonRacer
{
    public enum LookTier
    {
        Classic = 0,
        Balanced = 1,
        Best = 2
    }

    public enum LookChoice
    {
        Automatic = -1,
        Light = 0,
        Standard = 1,
        Best = 2
    }

    /// <summary>
    /// Runtime graphics tier persisted in PlayerPrefs. Lazy-loaded once so runtime code never
    /// touches PlayerPrefs per frame, with a non-persistent Override for editor capture tools.
    /// Defaults to Automatic for anyone who has never chosen by hand; existing saved integer
    /// values (0/1/2) count as chosen by hand.
    /// </summary>
    public static class LookSettings
    {
        const string TierKey = "cr_look_tier";
        const int AutomaticRawValue = -1;

        static bool _loaded;
        static bool _isAutomatic = true;
        static LookTier _manualTier = LookTier.Balanced;

        /// <summary>Non-persistent override for tools and audits (null = use the saved value).</summary>
        public static LookTier? Override;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _isAutomatic = true;
            _manualTier = LookTier.Balanced;
            Override = null;
        }

        /// <summary>True when Automatic mode is active (no manual override chosen and no tool Override set).</summary>
        public static bool IsAutomatic
        {
            get
            {
                if (Override.HasValue) return false;
                EnsureLoaded();
                return _isAutomatic;
            }
        }

        /// <summary>Player-facing graphics choice (Automatic, Light, Standard, Best).</summary>
        public static LookChoice Choice
        {
            get
            {
                if (Override.HasValue) return (LookChoice)(int)Clamp(Override.Value);
                EnsureLoaded();
                return _isAutomatic ? LookChoice.Automatic : (LookChoice)(int)_manualTier;
            }
            set
            {
                EnsureLoaded();
                if (value == LookChoice.Automatic)
                {
                    _isAutomatic = true;
                    PlayerPrefs.SetInt(TierKey, AutomaticRawValue);
                    PlayerPrefs.Save();
                }
                else
                {
                    _isAutomatic = false;
                    _manualTier = Clamp((LookTier)(int)value);
                    PlayerPrefs.SetInt(TierKey, (int)_manualTier);
                    PlayerPrefs.Save();
                }
            }
        }

        public static LookTier Current
        {
            get
            {
                if (Override.HasValue) return Clamp(Override.Value);
                EnsureLoaded();
                return _isAutomatic ? DeviceTier.ResolvedAutoTier : _manualTier;
            }
            set
            {
                EnsureLoaded();
                _isAutomatic = false;
                _manualTier = Clamp(value);
                PlayerPrefs.SetInt(TierKey, (int)_manualTier);
                PlayerPrefs.Save();
            }
        }

        public static LookTier Cycle()
        {
            LookTier next = (LookTier)(((int)Current + 1) % 3);
            Current = next;
            return next;
        }

        public static string Label(LookTier tier)
        {
            switch (tier)
            {
                case LookTier.Classic: return "GFX: LIGHT";
                case LookTier.Best:    return "GFX: BEST";
                default:               return "GFX: STANDARD";
            }
        }

        public static string ChoiceLabel(LookChoice choice)
        {
            switch (choice)
            {
                case LookChoice.Automatic: return "Automatic";
                case LookChoice.Light:     return "Light";
                case LookChoice.Best:      return "Best";
                default:                   return "Standard";
            }
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            if (!PlayerPrefs.HasKey(TierKey))
            {
                _isAutomatic = true;
                return;
            }

            int raw = PlayerPrefs.GetInt(TierKey, AutomaticRawValue);
            if (raw == AutomaticRawValue)
            {
                _isAutomatic = true;
                return;
            }

            _isAutomatic = false;
            _manualTier = Clamp((LookTier)raw);
        }

        static LookTier Clamp(LookTier value)
        {
            int i = (int)value;
            if (i < (int)LookTier.Classic || i > (int)LookTier.Best)
                return LookTier.Balanced;
            return value;
        }
    }
}
