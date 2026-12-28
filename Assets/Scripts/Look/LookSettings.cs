using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Which world is built: the old light one, the real one, or the real one with extras.</summary>
    public enum LookTier
    {
        Classic = 0,
        Balanced = 1,
        Best = 2
    }

    /// <summary>
    /// The graphics levels players know. Medium and High build the same world and differ only in how it
    /// is drawn (see <see cref="GraphicsQuality"/>), so the game can go from one to the other in a race.
    /// </summary>
    public enum GraphicsLevel
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    /// <summary>What a player picked in Settings.</summary>
    public enum GraphicsChoice
    {
        Automatic = -1,
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    /// <summary>
    /// The graphics level, kept in PlayerPrefs and read once, so that nothing touches PlayerPrefs per
    /// frame. Automatic (see <see cref="DeviceTier"/>) for everybody who never chose by hand.
    /// </summary>
    public static class LookSettings
    {
        const string LevelKey = "cr_gfx_level";
        const string OldTierKey = "cr_look_tier"; // until 1.3: -1 automatic, 0 light, 1 standard, 2 best

        static bool _loaded;
        static GraphicsChoice _choice = GraphicsChoice.Automatic;

        /// <summary>For tools and tests, never saved: builds this world (standard = level High).</summary>
        public static LookTier? Override;

        /// <summary>For tools and tests, never saved: exactly this level. Goes before <see cref="Override"/>.</summary>
        public static GraphicsLevel? LevelOverride;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _choice = GraphicsChoice.Automatic;
            Override = null;
            LevelOverride = null;
        }

        /// <summary>True while a tool decides about the look.</summary>
        public static bool Overridden
        {
            get { return Override.HasValue || LevelOverride.HasValue; }
        }

        /// <summary>True when the game picks the level itself.</summary>
        public static bool IsAutomatic
        {
            get { return !Overridden && Choice == GraphicsChoice.Automatic; }
        }

        /// <summary>What the player picked. Setting it saves it.</summary>
        public static GraphicsChoice Choice
        {
            get
            {
                if (Overridden) return (GraphicsChoice)(int)Level;
                EnsureLoaded();
                return _choice;
            }
            set
            {
                _loaded = true;
                _choice = Valid((int)value);
                PlayerPrefs.SetInt(LevelKey, (int)_choice);
                PlayerPrefs.Save();
                // Picking Automatic again gives the phone a new chance.
                if (_choice == GraphicsChoice.Automatic)
                    DeviceTier.DecideAgain();
            }
        }

        /// <summary>The level in use.</summary>
        public static GraphicsLevel Level
        {
            get
            {
                if (LevelOverride.HasValue) return LevelOverride.Value;
                if (Override.HasValue) return LevelOf(Override.Value);
                EnsureLoaded();
                return _choice == GraphicsChoice.Automatic ? DeviceTier.AutoLevel : (GraphicsLevel)(int)_choice;
            }
        }

        /// <summary>The world that belongs to the level in use.</summary>
        public static LookTier Current
        {
            get { return TierOf(Level); }
        }

        public static LookTier TierOf(GraphicsLevel level)
        {
            switch (level)
            {
                case GraphicsLevel.Low: return LookTier.Classic;
                case GraphicsLevel.Ultra: return LookTier.Best;
                default: return LookTier.Balanced;
            }
        }

        static GraphicsLevel LevelOf(LookTier tier)
        {
            switch (tier)
            {
                case LookTier.Classic: return GraphicsLevel.Low;
                case LookTier.Best: return GraphicsLevel.Ultra;
                default: return GraphicsLevel.High;
            }
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            if (PlayerPrefs.HasKey(LevelKey))
            {
                _choice = Valid(PlayerPrefs.GetInt(LevelKey, (int)GraphicsChoice.Automatic));
                return;
            }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Default to full quality on Windows. A later choice in Settings still wins.
            _choice = GraphicsChoice.Ultra;
#else
            _choice = FromOldVersion(PlayerPrefs.GetInt(OldTierKey, -1));
#endif
        }

        /// <summary>
        /// What a choice made in 1.3 or before stands for now. Whoever chose the light look by hand keeps it.
        /// The other two looks were drawn anew since then and need far more of a phone: there the game
        /// decides afresh.
        /// </summary>
        public static GraphicsChoice FromOldVersion(int oldTier)
        {
            return oldTier == (int)LookTier.Classic ? GraphicsChoice.Low : GraphicsChoice.Automatic;
        }

        static GraphicsChoice Valid(int value)
        {
            return value >= (int)GraphicsChoice.Low && value <= (int)GraphicsChoice.Ultra
                ? (GraphicsChoice)value
                : GraphicsChoice.Automatic;
        }
    }
}
