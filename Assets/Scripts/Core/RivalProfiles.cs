using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Fixed on-track personality for one of the five crafted riders. All driving traits are in
    /// the 0..1 range and intentionally spread so each rival reads differently on the track.
    /// </summary>
    public readonly struct RivalProfile
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly Color Color;
        public readonly int PaintIndex;
        public readonly string Habit;           // <= 45 chars, shown on start grid
        public readonly float Aggression;       // 0..1: inside-line attacks & close racing
        public readonly float CornerMargin;     // 0..1: early braking & cautious corner entry
        public readonly float DriftLove;        // 0..1: eagerness to kick the rear out
        public readonly float BoostLate;        // 0..1: saves boost for the final lap
        public readonly float PowerUpPatience;  // 0..1: waits for the right moment to fire
        public readonly float Consistency;      // 0..1: steadiness (1 = virtually no mistakes)
        public readonly float StartReaction;    // 0..1: launch speed off the start lights

        public RivalProfile(string id, string displayName, int paintIndex, Color color, string habit,
                            float aggression, float cornerMargin, float driftLove, float boostLate,
                            float powerUpPatience, float consistency, float startReaction)
        {
            Id = id;
            DisplayName = displayName;
            PaintIndex = paintIndex;
            Color = color;
            Habit = habit;
            Aggression = aggression;
            CornerMargin = cornerMargin;
            DriftLove = driftLove;
            BoostLate = boostLate;
            PowerUpPatience = powerUpPatience;
            Consistency = consistency;
            StartReaction = startReaction;
        }
    }

    /// <summary>
    /// Fixed rival personalities, start-grid rival ordering, per-level duel pairings, and saved
    /// duel win/loss records for the five riders in <see cref="RiderCatalog"/>.
    /// Zero allocations in all per-frame getters.
    /// </summary>
    public static class RivalProfiles
    {
        public const int RiderCount = 5;
        public const int DuelRewardPoints = 40;
        public const int MaxHabitLength = 45;

        const string DefaultKeyPrefix = "cr_";

#if UNITY_EDITOR
        static string _keyPrefix = DefaultKeyPrefix;
        static string KeyPrefix { get { return string.IsNullOrEmpty(_keyPrefix) ? DefaultKeyPrefix : _keyPrefix; } }
#else
        const string KeyPrefix = DefaultKeyPrefix;
#endif

        static readonly RivalProfile[] Profiles =
        {
            // Layla: attacks inside lines
            new RivalProfile(
                "layla", "Layla", 0, Palette.CarBody[0],
                "Dives down the inside at every corner.",
                aggression: 0.92f, cornerMargin: 0.18f, driftLove: 0.62f,
                boostLate: 0.35f, powerUpPatience: 0.25f, consistency: 0.72f, startReaction: 0.68f),

            // Sami: drifts everything
            new RivalProfile(
                "sami", "Sami", 5, Palette.CarBody[5],
                "Drifts sideways through every single bend.",
                aggression: 0.58f, cornerMargin: 0.42f, driftLove: 0.96f,
                boostLate: 0.18f, powerUpPatience: 0.20f, consistency: 0.48f, startReaction: 0.60f),

            // Captain Nuri: early braker who never makes mistakes
            new RivalProfile(
                "nuri", "Captain Nuri", 2, Palette.CarBody[2],
                "Brakes early and never puts a wheel wrong.",
                aggression: 0.18f, cornerMargin: 0.92f, driftLove: 0.22f,
                boostLate: 0.52f, powerUpPatience: 0.78f, consistency: 0.97f, startReaction: 0.45f),

            // Adam: quick off the line
            new RivalProfile(
                "adam", "Adam", 1, Palette.CarBody[1],
                "Rockets off the start grid ahead of all.",
                aggression: 0.54f, cornerMargin: 0.48f, driftLove: 0.40f,
                boostLate: 0.30f, powerUpPatience: 0.45f, consistency: 0.66f, startReaction: 0.96f),

            // Auntie Huda: saves the boost for the last lap
            new RivalProfile(
                "huda", "Auntie Huda", 4, Palette.CarBody[4],
                "Saves her boost for a late final-lap surge.",
                aggression: 0.34f, cornerMargin: 0.70f, driftLove: 0.46f,
                boostLate: 0.95f, powerUpPatience: 0.92f, consistency: 0.88f, startReaction: 0.38f)
        };

        static readonly ReadOnlyCollection<RivalProfile> AllReadOnly = Array.AsReadOnly(Profiles);

        // Prebuilt 4-rival grids for each of the 5 possible player riders (zero alloc per call).
        static readonly ReadOnlyCollection<string>[] Grids = BuildGrids();

        static readonly int[] _duelsWon = new int[RiderCount];
        static readonly int[] _duelsLost = new int[RiderCount];
        static bool _loaded;

        static ReadOnlyCollection<string>[] BuildGrids()
        {
            var result = new ReadOnlyCollection<string>[RiderCount];
            for (int skip = 0; skip < RiderCount; skip++)
            {
                var ids = new string[RiderCount - 1];
                int cursor = 0;
                for (int i = 0; i < RiderCount; i++)
                {
                    if (i == skip) continue;
                    ids[cursor++] = Profiles[i].Id;
                }
                result[skip] = Array.AsReadOnly(ids);
            }
            return result;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
#if UNITY_EDITOR
            _keyPrefix = DefaultKeyPrefix;
#endif
        }

        static bool IsPromoActive()
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            return PromoShot.Active;
#else
            return false;
#endif
        }

        /// <summary>All five rider profiles in fixed <see cref="RiderCatalog"/> order.</summary>
        public static IReadOnlyList<RivalProfile> All { get { return AllReadOnly; } }

        /// <summary>Returns the fixed profile for <paramref name="id"/> (defaults to Layla if unknown).</summary>
        public static RivalProfile For(string id)
        {
            int idx = IndexOf(id);
            return idx >= 0 ? Profiles[idx] : Profiles[0];
        }

        /// <summary>Looks up a profile without falling back on unknown ids.</summary>
        public static bool TryFind(string id, out RivalProfile profile)
        {
            int idx = IndexOf(id);
            if (idx >= 0)
            {
                profile = Profiles[idx];
                return true;
            }
            profile = default;
            return false;
        }

        /// <summary>Returns the four rival ids (excluding <paramref name="playerId"/>) in fixed order.</summary>
        public static IReadOnlyList<string> Grid(string playerId)
        {
            int idx = IndexOf(playerId);
            if (idx < 0) idx = 0;
            return Grids[idx];
        }

        /// <summary>Returns the four rival ids for the currently selected rider.</summary>
        public static IReadOnlyList<string> Grid()
        {
            return Grid(RiderCatalog.Selected);
        }

        /// <summary>
        /// Deterministic duel partner for <paramref name="levelIndex"/>, never equal to
        /// <paramref name="playerId"/>. Zero allocations per call.
        /// </summary>
        public static string DuelRival(int levelIndex, string playerId)
        {
            IReadOnlyList<string> grid = Grid(playerId);
            int count = grid.Count;
            int slot = ((levelIndex % count) + count) % count;
            return grid[slot];
        }

        public static string DuelRival(int levelIndex)
        {
            return DuelRival(levelIndex, RiderCatalog.Selected);
        }

        /// <summary>Total duels won by the player against rival <paramref name="id"/>.</summary>
        public static int DuelsWon(string id)
        {
            int idx = IndexOf(id);
            if (idx < 0) return 0;
            EnsureLoaded();
            return _duelsWon[idx];
        }

        /// <summary>Total duels lost by the player against rival <paramref name="id"/>.</summary>
        public static int DuelsLost(string id)
        {
            int idx = IndexOf(id);
            if (idx < 0) return 0;
            EnsureLoaded();
            return _duelsLost[idx];
        }

        /// <summary>
        /// Records a completed duel against <paramref name="id"/>. Beating the duel rival pays
        /// <see cref="DuelRewardPoints"/> (40) into <see cref="Wallet"/> and returns the points paid.
        /// </summary>
        public static int RecordDuel(string id, bool won)
        {
            if (IsPromoActive()) return 0;
            int idx = IndexOf(id);
            if (idx < 0) return 0;

            EnsureLoaded();
            if (won)
            {
                _duelsWon[idx]++;
                PlayerPrefs.SetInt(WonKey(idx), _duelsWon[idx]);
                PlayerPrefs.Save();
                Wallet.Add(DuelRewardPoints);
                return DuelRewardPoints;
            }

            _duelsLost[idx]++;
            PlayerPrefs.SetInt(LostKey(idx), _duelsLost[idx]);
            PlayerPrefs.Save();
            return 0;
        }

        static int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < Profiles.Length; i++)
            {
                if (string.Equals(Profiles[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            for (int i = 0; i < RiderCount; i++)
            {
                _duelsWon[i] = Mathf.Max(0, PlayerPrefs.GetInt(WonKey(i), 0));
                _duelsLost[i] = Mathf.Max(0, PlayerPrefs.GetInt(LostKey(i), 0));
            }
        }

        static string WonKey(int idx) { return KeyPrefix + "rival_won_" + Profiles[idx].Id; }
        static string LostKey(int idx) { return KeyPrefix + "rival_lost_" + Profiles[idx].Id; }

#if UNITY_EDITOR
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void SetTestKeyPrefix(string prefix)
        {
            _keyPrefix = string.IsNullOrEmpty(prefix) ? DefaultKeyPrefix : prefix;
            _loaded = false;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ReloadFromPrefs()
        {
            _loaded = false;
            EnsureLoaded();
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ClearCurrentPrefixKeys()
        {
            for (int i = 0; i < RiderCount; i++)
            {
                PlayerPrefs.DeleteKey(WonKey(i));
                PlayerPrefs.DeleteKey(LostKey(i));
            }
            PlayerPrefs.Save();
            _loaded = false;
        }
#endif
    }
}
