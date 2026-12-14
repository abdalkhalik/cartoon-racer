using UnityEngine;

namespace CartoonRacer
{
    public enum LookTier
    {
        Classic = 0,
        Balanced = 1,
        Best = 2
    }

    /// <summary>
    /// Runtime graphics tier persisted in PlayerPrefs. Lazy-loaded once so runtime code never
    /// touches PlayerPrefs per frame, with a non-persistent Override for editor capture tools.
    /// </summary>
    public static class LookSettings
    {
        const string TierKey = "cr_look_tier";

        static bool _loaded;
        static LookTier _tier = LookTier.Balanced;

        /// <summary>Non-persistent override for tools and audits (null = use the saved value).</summary>
        public static LookTier? Override;

        public static LookTier Current
        {
            get
            {
                if (Override.HasValue) return Clamp(Override.Value);
                EnsureLoaded();
                return _tier;
            }
            set
            {
                EnsureLoaded();
                _tier = Clamp(value);
                PlayerPrefs.SetInt(TierKey, (int)_tier);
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
                case LookTier.Classic: return "GFX: CLASSIC";
                case LookTier.Best:    return "GFX: BEST";
                default:               return "GFX: BALANCED";
            }
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            int raw = PlayerPrefs.GetInt(TierKey, (int)LookTier.Balanced);
            _tier = Clamp((LookTier)raw);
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
