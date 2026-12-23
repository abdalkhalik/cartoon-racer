using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Three stars per campaign level stored as a 3-bit mask in PlayerPrefs:
    /// bit 0 = win (1st place), bit 1 = beat target time, bit 2 = reach stunt score.
    /// Key format: cr_stars_&lt;index&gt;.
    /// </summary>
    public static class Stars
    {
        public const int WinBit = 1 << 0;
        public const int TimeBit = 1 << 1;
        public const int StuntBit = 1 << 2;
        public const int AllBits = WinBit | TimeBit | StuntBit;

        const string KeyPrefix = "cr_stars_";

        static string KeyFor(int level)
        {
            return KeyPrefix + level;
        }

        /// <summary>Returns the saved 3-bit star mask (0..7) for a campaign level.</summary>
        public static int Get(int level)
        {
            if (level < 0 || level >= Levels.All.Length) return 0;
            return PlayerPrefs.GetInt(KeyFor(level), 0) & AllBits;
        }

        public static bool HasWin(int level) { return (Get(level) & WinBit) != 0; }
        public static bool HasTime(int level) { return (Get(level) & TimeBit) != 0; }
        public static bool HasStunt(int level) { return (Get(level) & StuntBit) != 0; }

        public static int MakeMask(bool win, bool beatTime, bool hitStunt)
        {
            int mask = 0;
            if (win) mask |= WinBit;
            if (beatTime) mask |= TimeBit;
            if (hitStunt) mask |= StuntBit;
            return mask;
        }

        public static int CountBits(int mask)
        {
            int m = mask & AllBits;
            int count = 0;
            if ((m & WinBit) != 0) count++;
            if ((m & TimeBit) != 0) count++;
            if ((m & StuntBit) != 0) count++;
            return count;
        }

        public static int CountForLevel(int level)
        {
            return CountBits(Get(level));
        }

        /// <summary>Total stars earned across all campaign levels.</summary>
        public static int Total
        {
            get
            {
                int sum = 0;
                int count = Levels.All.Length;
                for (int i = 0; i < count; i++)
                    sum += CountBits(Get(i));
                return sum;
            }
        }

        /// <summary>Maximum earnable stars across the campaign (3 per level).</summary>
        public static int MaxTotal
        {
            get { return Levels.All.Length * 3; }
        }

        static bool IsSaveBlocked()
        {
            if (AutoShot.Active || AutoShot.SuppressSaves) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return true;
#endif
            return false;
        }

        /// <summary>
        /// Merges newly earned star bits into the saved mask for a level and persists them.
        /// Returns the bitmask of stars earned for the first time on this level.
        /// </summary>
        public static int Record(int level, int earnedMask)
        {
            if (level < 0 || level >= Levels.All.Length) return 0;
            int clean = earnedMask & AllBits;
            int prev = Get(level);
            int updated = prev | clean;
            int newlyEarned = updated & ~prev;

            if (IsSaveBlocked()) return newlyEarned;
            if (updated != prev)
            {
                PlayerPrefs.SetInt(KeyFor(level), updated);
                PlayerPrefs.Save();
            }
            return newlyEarned;
        }

        public static void Set(int level, int mask)
        {
            if (level < 0 || level >= Levels.All.Length) return;
            if (IsSaveBlocked()) return;
            PlayerPrefs.SetInt(KeyFor(level), mask & AllBits);
            PlayerPrefs.Save();
        }
    }
}
