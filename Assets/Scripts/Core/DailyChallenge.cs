using System;
using System.ComponentModel;
using System.Globalization;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>The six challenge goal kinds that a daily challenge can ask for.</summary>
    public enum DailyGoalKind
    {
        TopTwoNoPowerUps = 0,
        CollectCoins = 1,
        ReachStuntScore = 2,
        NoRespawn = 3,
        BeatTargetTime = 4,
        WinWithFastRival = 5
    }

    /// <summary>Post-race measurements passed to <see cref="DailyChallenge.Evaluate"/>.</summary>
    public struct DailyResult
    {
        public int LevelIndex;
        public bool Finished;
        public int Position;       // 1-based finishing position
        public float FinishTime;   // seconds
        public int CoinsCollected;
        public int StuntScore;
        public int PowerUpsUsed;
        public int Respawns;
    }

    /// <summary>The active daily challenge derived deterministically from the local calendar date.</summary>
    public readonly struct DailyChallengeInfo
    {
        public readonly int DateKey;           // yyyymmdd
        public readonly int LevelIndex;        // 0..Levels.All.Length-1
        public readonly DailyGoalKind Goal;
        public readonly int TargetInt;         // coin target, stunt score target, or max place
        public readonly float TargetTime;      // seconds (for BeatTargetTime, else 0)
        public readonly string FastRivalId;    // rival id (for WinWithFastRival, else "")
        public readonly float RivalSpeedBoost; // >1 speed multiplier for FastRivalId, else 1
        public readonly int RewardPoints;      // 150 + 25 * min(streak, 7)
        public readonly string CardText;       // <= 60 chars, plain words

        public DailyChallengeInfo(int dateKey, int levelIndex, DailyGoalKind goal,
                                  int targetInt, float targetTime, string fastRivalId,
                                  float rivalSpeedBoost, int rewardPoints, string cardText)
        {
            DateKey = dateKey;
            LevelIndex = levelIndex;
            Goal = goal;
            TargetInt = targetInt;
            TargetTime = targetTime;
            FastRivalId = fastRivalId;
            RivalSpeedBoost = rivalSpeedBoost;
            RewardPoints = rewardPoints;
            CardText = cardText;
        }
    }

    /// <summary>Outcome of evaluating a race against <see cref="DailyChallenge.Today"/>.</summary>
    public readonly struct DailyEvaluation
    {
        public readonly bool MatchesLevel;
        public readonly bool GoalMet;
        public readonly bool NewlyClaimed;
        public readonly bool AlreadyClaimed;
        public readonly int RewardPoints;
        public readonly int Streak;

        public DailyEvaluation(bool matchesLevel, bool goalMet, bool newlyClaimed,
                               bool alreadyClaimed, int rewardPoints, int streak)
        {
            MatchesLevel = matchesLevel;
            GoalMet = goalMet;
            NewlyClaimed = newlyClaimed;
            AlreadyClaimed = alreadyClaimed;
            RewardPoints = rewardPoints;
            Streak = streak;
        }
    }

    /// <summary>
    /// One daily challenge generated purely from the local calendar date (<c>yyyymmdd</c>) using
    /// a deterministic 32-bit integer hash (never System.Random or string.GetHashCode). The chosen
    /// level is pinned to the date on first read so unlocking new levels mid-day does not change it.
    /// Moving the device clock backwards can never pay out twice.
    /// </summary>
    public static class DailyChallenge
    {
        public const int BaseRewardPoints = 150;
        public const int StreakBonusPoints = 25;
        public const int MaxStreakDays = 7;
        public const int MaxCardTextLength = 60;
        public const float FastRivalSpeedMultiplier = 1.06f;

        const int GoalKindCount = 6;
        const string DefaultKeyPrefix = "cr_";

#if UNITY_EDITOR
        static string _keyPrefix = DefaultKeyPrefix;
        static string KeyPrefix { get { return string.IsNullOrEmpty(_keyPrefix) ? DefaultKeyPrefix : _keyPrefix; } }
        static DateTime? _testNow;
        static DateTime LocalNow() { return _testNow.HasValue ? _testNow.Value : DateTime.Now; }
#else
        const string KeyPrefix = DefaultKeyPrefix;
        static DateTime LocalNow() { return DateTime.Now; }
#endif

        static readonly float[] StuntFactors = { 0.70f, 0.80f, 0.85f, 0.90f };
        static readonly float[] TankStuntFactors = { 0.45f, 0.50f, 0.55f, 0.60f };
        static readonly float[] TimeFactors = { 1.00f, 1.03f, 1.06f, 1.08f };
        static readonly int[] CoinJitter = { -1, 0, 1, 2 };

        static bool _loaded;
        static int _pickDate;
        static int _pickLevel = -1;
        static int _lastClaimDate;
        static int _maxClaimDate;
        static int _savedStreak;
        static int _claimedReward;

        // Cached DailyChallengeInfo for zero per-frame allocation on Today.
        static bool _todayCached;
        static int _cachedDateKey;
        static string _cachedPlayerId = "";
        static bool _cachedClaimed;
        static int _cachedReward;
        static DailyChallengeInfo _cachedToday;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _todayCached = false;
            _cachedDateKey = 0;
            _cachedPlayerId = "";
            _cachedClaimed = false;
            _cachedReward = 0;
#if UNITY_EDITOR
            _keyPrefix = DefaultKeyPrefix;
            _testNow = null;
#endif
        }

        static bool IsPromoActive()
        {
            if (AutoShot.Active || AutoShot.SuppressSaves) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            return PromoShot.Active;
#else
            return false;
#endif
        }

        /// <summary>Today's challenge for the current local date. Cached for zero per-frame allocations.</summary>
        public static DailyChallengeInfo Today
        {
            get
            {
                EnsureLoaded();
                int dateKey = CurrentDateKey();
                string playerId = RiderCatalog.Selected;
                bool claimed = IsClaimedForDate(dateKey);
                int reward = RewardForDate(dateKey, claimed);

                if (_todayCached &&
                    _cachedDateKey == dateKey &&
                    _cachedClaimed == claimed &&
                    _cachedReward == reward &&
                    string.Equals(_cachedPlayerId, playerId, StringComparison.Ordinal))
                {
                    return _cachedToday;
                }

                int levelIndex = ResolveLevelForDate(dateKey);
                DailyChallengeInfo info = BuildChallenge(dateKey, levelIndex, playerId, reward);

                _cachedDateKey = dateKey;
                _cachedPlayerId = playerId;
                _cachedClaimed = claimed;
                _cachedReward = reward;
                _cachedToday = info;
                _todayCached = true;
                return info;
            }
        }

        /// <summary>True when today's reward has already been claimed (or clock was moved backwards).</summary>
        public static bool Claimed
        {
            get
            {
                EnsureLoaded();
                return IsClaimedForDate(CurrentDateKey());
            }
        }

        /// <summary>Current active streak in consecutive days (0 if none or broken).</summary>
        public static int Streak
        {
            get
            {
                EnsureLoaded();
                return ActiveStreakForDate(CurrentDateKey());
            }
        }

        /// <summary>Time remaining until the next local midnight flips to a new challenge.</summary>
        public static TimeSpan TimeUntilNext
        {
            get
            {
                DateTime now = LocalNow();
                DateTime nextMidnight = now.Date.AddDays(1);
                TimeSpan diff = nextMidnight - now;
                if (diff < TimeSpan.Zero) return TimeSpan.Zero;
                TimeSpan oneDay = TimeSpan.FromDays(1);
                return diff > oneDay ? oneDay : diff;
            }
        }

        /// <summary>Reward formula: 150 + 25 per day of current streak, capped at 7 streak days.</summary>
        public static int RewardForStreak(int currentStreak)
        {
            int clamped = Mathf.Clamp(currentStreak, 0, MaxStreakDays);
            return BaseRewardPoints + StreakBonusPoints * clamped;
        }

        /// <summary>
        /// Evaluates a finished race against <see cref="Today"/>. On the first qualifying completion
        /// for today (and never when the clock was moved backwards), updates the streak, saves the
        /// claim, and pays the reward into <see cref="Wallet"/>.
        /// </summary>
        public static DailyEvaluation Evaluate(in DailyResult result)
        {
            DailyChallengeInfo today = Today;
            bool matchesLevel = result.LevelIndex == today.LevelIndex;
            bool goalMet = matchesLevel && CheckGoal(in today, in result);
            bool alreadyClaimed = IsClaimedForDate(today.DateKey);

            if (!goalMet)
                return new DailyEvaluation(matchesLevel, false, false, alreadyClaimed, 0, ActiveStreakForDate(today.DateKey));

            if (alreadyClaimed)
                return new DailyEvaluation(true, true, false, true, 0, ActiveStreakForDate(today.DateKey));

            if (IsPromoActive())
                return new DailyEvaluation(true, true, false, false, 0, ActiveStreakForDate(today.DateKey));

            int enteringStreak = ActiveStreakForDate(today.DateKey);
            int reward = RewardForStreak(enteringStreak);

            int newStreak = 1;
            if (_lastClaimDate > 0 && _savedStreak > 0 && DaysBetween(_lastClaimDate, today.DateKey) == 1)
                newStreak = _savedStreak + 1;

            _savedStreak = newStreak;
            _lastClaimDate = today.DateKey;
            if (today.DateKey > _maxClaimDate) _maxClaimDate = today.DateKey;
            _claimedReward = reward;

            PlayerPrefs.SetInt(KeyLastClaimDate(), _lastClaimDate);
            PlayerPrefs.SetInt(KeyMaxClaimDate(), _maxClaimDate);
            PlayerPrefs.SetInt(KeyStreak(), _savedStreak);
            PlayerPrefs.SetInt(KeyClaimedReward(), _claimedReward);
            PlayerPrefs.Save();

            Wallet.Add(reward);

            _todayCached = false;
            return new DailyEvaluation(true, true, true, false, reward, _savedStreak);
        }

        static bool CheckGoal(in DailyChallengeInfo c, in DailyResult r)
        {
            if (!r.Finished) return false;

            switch (c.Goal)
            {
                case DailyGoalKind.TopTwoNoPowerUps:
                    return r.Position >= 1 && r.Position <= 2 && r.PowerUpsUsed == 0;

                case DailyGoalKind.CollectCoins:
                    return r.CoinsCollected >= c.TargetInt;

                case DailyGoalKind.ReachStuntScore:
                    return r.StuntScore >= c.TargetInt;

                case DailyGoalKind.NoRespawn:
                    return r.Position >= 1 && r.Respawns == 0;

                case DailyGoalKind.BeatTargetTime:
                    return r.FinishTime > 0.01f && r.FinishTime <= c.TargetTime;

                case DailyGoalKind.WinWithFastRival:
                    return r.Position == 1;

                default:
                    return false;
            }
        }

        static int ResolveLevelForDate(int dateKey)
        {
            int levelCount = Levels.All.Length;
            if (levelCount <= 0) return 0;

            // Keep the level pinned for the whole day once picked, even if new levels unlock later.
            if (_pickDate == dateKey &&
                _pickLevel >= 0 &&
                _pickLevel < levelCount &&
                Levels.IsUnlocked(_pickLevel))
            {
                return _pickLevel;
            }

            int unlockedCount = RemoteFlags.UnlockAllLevels
                ? levelCount
                : Mathf.Clamp(Levels.HighestUnlocked + 1, 1, levelCount);

            int picked = (int)(Hash2(dateKey, 1u) % (uint)unlockedCount);

            // Never let a backwards clock overwrite a newer date's pinned pick.
            if (dateKey >= _pickDate)
            {
                _pickDate = dateKey;
                _pickLevel = picked;

                if (!IsPromoActive())
                {
                    PlayerPrefs.SetInt(KeyPickDate(), _pickDate);
                    PlayerPrefs.SetInt(KeyPickLevel(), _pickLevel);
                    PlayerPrefs.Save();
                }
            }

            return picked;
        }

        static DailyChallengeInfo BuildChallenge(int dateKey, int levelIndex, string playerId, int rewardPoints)
        {
            int clampedLevel = Mathf.Clamp(levelIndex, 0, Levels.All.Length - 1);
            LevelDef level = Levels.All[clampedLevel];
            LevelGoal levelGoal = LevelGoals.For(clampedLevel);

            DailyGoalKind goal = (DailyGoalKind)(Hash2(dateKey, 2u) % (uint)GoalKindCount);

            // Battle arenas do not spawn road coins or race lap timers.
            if (level.Battle && (goal == DailyGoalKind.CollectCoins || goal == DailyGoalKind.BeatTargetTime))
                goal = DailyGoalKind.WinWithFastRival;

            int targetInt = 0;
            float targetTime = 0f;
            string fastRivalId = "";
            float rivalSpeedBoost = 1f;
            string levelName = level != null && !string.IsNullOrEmpty(level.Name) ? level.Name : "Track";
            string cardText;

            switch (goal)
            {
                case DailyGoalKind.TopTwoNoPowerUps:
                    targetInt = 2;
                    cardText = string.Format(CultureInfo.InvariantCulture,
                        "Top 2 on {0} with no power-ups.", levelName);
                    break;

                case DailyGoalKind.CollectCoins:
                {
                    int minCoins = level.Laps <= 2 ? 6 : 8;
                    int maxCoins = level.Laps <= 2 ? 14 : 18;
                    int baseCoins = Mathf.Clamp(Mathf.RoundToInt(levelGoal.TargetTime / 9f), minCoins, maxCoins);
                    int jitter = CoinJitter[Hash2(dateKey, 3u) % (uint)CoinJitter.Length];
                    targetInt = Mathf.Clamp(baseCoins + jitter, minCoins, maxCoins);
                    cardText = string.Format(CultureInfo.InvariantCulture,
                        "Collect {0} coins on {1}.", targetInt, levelName);
                    break;
                }

                case DailyGoalKind.ReachStuntScore:
                {
                    float[] table = level.Vehicle == VehicleType.Tank ? TankStuntFactors : StuntFactors;
                    float factor = table[Hash2(dateKey, 3u) % (uint)table.Length];
                    int raw = Mathf.RoundToInt((levelGoal.TargetStunts * factor) / 100f) * 100;
                    targetInt = Mathf.Clamp(raw, 500, Mathf.Max(500, levelGoal.TargetStunts));
                    cardText = string.Format(CultureInfo.InvariantCulture,
                        "Score {0} stunt points on {1}.", targetInt, levelName);
                    break;
                }

                case DailyGoalKind.NoRespawn:
                    targetInt = 0;
                    cardText = string.Format(CultureInfo.InvariantCulture,
                        "Finish {0} without a respawn.", levelName);
                    break;

                case DailyGoalKind.BeatTargetTime:
                {
                    float factor = TimeFactors[Hash2(dateKey, 3u) % (uint)TimeFactors.Length];
                    targetTime = Mathf.Max(levelGoal.TargetTime, Mathf.Round(levelGoal.TargetTime * factor));
                    cardText = string.Format(CultureInfo.InvariantCulture,
                        "Beat {0} on {1}.", LevelGoals.FormatTargetTime(targetTime), levelName);
                    break;
                }

                default: // WinWithFastRival
                {
                    targetInt = 1;
                    rivalSpeedBoost = FastRivalSpeedMultiplier;
                    fastRivalId = PickFastRival(dateKey, playerId);
                    string rivalName = RivalProfiles.For(fastRivalId).DisplayName;
                    cardText = string.Format(CultureInfo.InvariantCulture,
                        "Beat fast {0} to 1st on {1}.", rivalName, levelName);
                    break;
                }
            }

            if (cardText.Length > MaxCardTextLength)
                cardText = cardText.Substring(0, MaxCardTextLength);

            return new DailyChallengeInfo(
                dateKey, clampedLevel, goal, targetInt, targetTime,
                fastRivalId, rivalSpeedBoost, rewardPoints, cardText);
        }

        static string PickFastRival(int dateKey, string playerId)
        {
            int count = RiderCatalog.All.Length;
            int idx = (int)(Hash2(dateKey, 4u) % (uint)count);
            if (string.Equals(RiderCatalog.All[idx].Id, playerId, StringComparison.OrdinalIgnoreCase))
                idx = (idx + 1) % count;
            return RiderCatalog.All[idx].Id;
        }

        static bool IsClaimedForDate(int dateKey)
        {
            // Any date at or earlier than the highest date ever claimed cannot pay again.
            return _maxClaimDate > 0 && dateKey <= _maxClaimDate;
        }

        static int ActiveStreakForDate(int dateKey)
        {
            if (_savedStreak <= 0 || _lastClaimDate <= 0) return 0;
            int diff = DaysBetween(_lastClaimDate, dateKey);
            if (diff == int.MinValue) return 0;
            if (diff <= 1) return _savedStreak;
            return 0;
        }

        static int RewardForDate(int dateKey, bool claimed)
        {
            if (claimed && dateKey == _lastClaimDate && _claimedReward >= BaseRewardPoints)
                return _claimedReward;
            if (claimed)
                return RewardForStreak(Mathf.Max(0, ActiveStreakForDate(dateKey) - 1));
            return RewardForStreak(ActiveStreakForDate(dateKey));
        }

        static int CurrentDateKey()
        {
            DateTime now = LocalNow();
            return now.Year * 10000 + now.Month * 100 + now.Day;
        }

        static bool TryParseDateKey(int key, out DateTime date)
        {
            date = default;
            if (key < 19700101 || key > 99991231) return false;
            int year = key / 10000;
            int month = (key / 100) % 100;
            int day = key % 100;
            if (month < 1 || month > 12) return false;
            int maxDay = DateTime.DaysInMonth(year, month);
            if (day < 1 || day > maxDay) return false;
            date = new DateTime(year, month, day);
            return true;
        }

        static int DaysBetween(int fromDateKey, int toDateKey)
        {
            DateTime a;
            DateTime b;
            if (!TryParseDateKey(fromDateKey, out a) || !TryParseDateKey(toDateKey, out b))
                return int.MinValue;
            return (b - a).Days;
        }

        /// <summary>Deterministic 32-bit integer mixer (platform-independent, no System.Random).</summary>
        static uint Hash(uint x)
        {
            unchecked
            {
                x += 0x9E3779B9u;
                x ^= x >> 16;
                x *= 0x85EBCA6Bu;
                x ^= x >> 13;
                x *= 0xC2B2AE35u;
                x ^= x >> 16;
                return x;
            }
        }

        static uint Hash2(int dateKey, uint salt)
        {
            unchecked
            {
                return Hash((uint)dateKey ^ Hash(salt));
            }
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _todayCached = false;

            DateTime dummy;
            int rawPickDate = PlayerPrefs.GetInt(KeyPickDate(), 0);
            _pickDate = TryParseDateKey(rawPickDate, out dummy) ? rawPickDate : 0;

            int rawPickLevel = PlayerPrefs.GetInt(KeyPickLevel(), -1);
            _pickLevel = (rawPickLevel >= 0 && rawPickLevel < Levels.All.Length) ? rawPickLevel : -1;

            int rawClaim = PlayerPrefs.GetInt(KeyLastClaimDate(), 0);
            _lastClaimDate = TryParseDateKey(rawClaim, out dummy) ? rawClaim : 0;

            int rawMax = PlayerPrefs.GetInt(KeyMaxClaimDate(), 0);
            _maxClaimDate = TryParseDateKey(rawMax, out dummy) ? rawMax : 0;
            if (_lastClaimDate > _maxClaimDate) _maxClaimDate = _lastClaimDate;

            _savedStreak = Mathf.Max(0, PlayerPrefs.GetInt(KeyStreak(), 0));
            if (_lastClaimDate == 0) _savedStreak = 0;

            int rawReward = PlayerPrefs.GetInt(KeyClaimedReward(), 0);
            _claimedReward = Mathf.Clamp(rawReward, 0, RewardForStreak(MaxStreakDays));
        }

        static string KeyPickDate() { return KeyPrefix + "daily_pick_date"; }
        static string KeyPickLevel() { return KeyPrefix + "daily_pick_level"; }
        static string KeyLastClaimDate() { return KeyPrefix + "daily_claim_date"; }
        static string KeyMaxClaimDate() { return KeyPrefix + "daily_max_date"; }
        static string KeyStreak() { return KeyPrefix + "daily_streak"; }
        static string KeyClaimedReward() { return KeyPrefix + "daily_claim_reward"; }

#if UNITY_EDITOR
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void SetTestKeyPrefix(string prefix)
        {
            _keyPrefix = string.IsNullOrEmpty(prefix) ? DefaultKeyPrefix : prefix;
            _loaded = false;
            _todayCached = false;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void SetTestNow(DateTime? localNow)
        {
            _testNow = localNow;
            _todayCached = false;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ReloadFromPrefs()
        {
            _loaded = false;
            _todayCached = false;
            EnsureLoaded();
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ClearCurrentPrefixKeys()
        {
            PlayerPrefs.DeleteKey(KeyPickDate());
            PlayerPrefs.DeleteKey(KeyPickLevel());
            PlayerPrefs.DeleteKey(KeyLastClaimDate());
            PlayerPrefs.DeleteKey(KeyMaxClaimDate());
            PlayerPrefs.DeleteKey(KeyStreak());
            PlayerPrefs.DeleteKey(KeyClaimedReward());
            PlayerPrefs.Save();
            _loaded = false;
            _todayCached = false;
        }
#endif
    }
}
