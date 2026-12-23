using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Definition of one four-race cup.</summary>
    public sealed class CupDef
    {
        public readonly int Index;
        public readonly string Name;
        public readonly int StarsRequired;
        public readonly int[] LevelIndices;

        public CupDef(int index, string name, int starsRequired, int[] levelIndices)
        {
            Index = index;
            Name = name;
            StarsRequired = starsRequired;
            LevelIndices = levelIndices;
        }

        public int RaceCount { get { return LevelIndices != null ? LevelIndices.Length : 0; } }

        public int LevelAt(int raceIndex)
        {
            if (LevelIndices == null || raceIndex < 0 || raceIndex >= LevelIndices.Length) return -1;
            return LevelIndices[raceIndex];
        }
    }

    /// <summary>One racer's row in the active cup standings.</summary>
    public struct CupStanding
    {
        public string RacerId;
        public bool IsPlayer;
        public int Place;           // 1-based overall rank in the cup
        public int Points;
        public int BestSinglePlace; // 1..5, or 0 if no race finished yet
        public int LastPlace;       // 1..5 in the latest recorded race, or 0
        public int Race0Place;
        public int Race1Place;
        public int Race2Place;
        public int Race3Place;

        public int PlaceInRace(int raceIndex)
        {
            switch (raceIndex)
            {
                case 0: return Race0Place;
                case 1: return Race1Place;
                case 2: return Race2Place;
                case 3: return Race3Place;
                default: return 0;
            }
        }
    }

    /// <summary>Result returned by <see cref="Cups.Finish"/> at the end of a four-race cup.</summary>
    public readonly struct CupFinishResult
    {
        public readonly int CupIndex;
        public readonly int Place;
        public readonly int RewardPoints;
        public readonly bool IsNewTrophy;
        public readonly int PreviousBestPlace;
        public readonly int NewBestPlace;

        public CupFinishResult(int cupIndex, int place, int rewardPoints, bool isNewTrophy,
                               int previousBestPlace, int newBestPlace)
        {
            CupIndex = cupIndex;
            Place = place;
            RewardPoints = rewardPoints;
            IsNewTrophy = isNewTrophy;
            PreviousBestPlace = previousBestPlace;
            NewBestPlace = newBestPlace;
        }
    }

    /// <summary>
    /// Seven four-race cups covering all 28 campaign levels exactly once. Tracks live cup state
    /// across app restarts, breaks ties by best single place then last race, awards cup points
    /// into <see cref="Wallet"/> on <see cref="Finish"/>, and saves each cup's best overall place.
    /// Tank battle levels count as cup races using the arena's finishing order.
    /// </summary>
    public static class Cups
    {
        public const int CupCount = 7;
        public const int RacesPerCup = 4;

        const string DefaultKeyPrefix = "cr_";

#if UNITY_EDITOR
        static string _keyPrefix = DefaultKeyPrefix;
        static string KeyPrefix { get { return string.IsNullOrEmpty(_keyPrefix) ? DefaultKeyPrefix : _keyPrefix; } }
#else
        const string KeyPrefix = DefaultKeyPrefix;
#endif

        static readonly int[] RacePointsTable = { 10, 8, 6, 4, 2 };

        /// <summary>
        /// All seven cups in progression order. Every campaign level (0..27) is used once, and
        /// every cup mixes at least two vehicle families.
        /// </summary>
        public static readonly CupDef[] All =
        {
            // 0: Sunny Meadow (Car), Candy Canyon (Car), Dirt Rally (Bike), Sky Meadow (Plane)
            new CupDef(0, "Meadow Cup",     0, new[] {  0,  1,  2,  3 }),
            // 1: Robot Factory (Car), Candy Bay (Boat), Thunder Bay (Speedboat), Sunny Meadow GP (Car)
            new CupDef(1, "Harbour Cup",    6, new[] {  4,  5,  6,  7 }),
            // 2: Sky Factory (Plane), Neon Moto GP (Bike), Choco Rapids (Boat), Candy Canyon GP (Car)
            new CupDef(2, "Cascade Cup",   14, new[] {  8,  9, 10, 12 }),
            // 3: Sugar Sprint (Speedboat), Ember Ridge (Car), Pine Hollow (Car), Sun Dunes (Car)
            new CupDef(3, "Sunburst Cup",  24, new[] { 11, 14, 15, 16 }),
            // 4: Harvest Fields (Car), Palm Cove (Car), Frost Peak (Car), Croc Creek (Bike)
            new CupDef(4, "Evergreen Cup", 36, new[] { 17, 18, 19, 20 }),
            // 5: Red Mesa (Bike), Deep Delve (Car), Iron Valley (Tank), Steel Yard (Tank)
            new CupDef(5, "Ridge Cup",     48, new[] { 21, 22, 24, 25 }),
            // 6: Tigris Riverside (Car), Ash Battalion (Tank), Neon Downtown (Car), Robot Factory GP (Car)
            new CupDef(6, "Summit Cup",    60, new[] { 27, 26, 23, 13 })
        };

        struct RacerState
        {
            public string Id;
            public int Order;
            public int Points;
            public int P0;
            public int P1;
            public int P2;
            public int P3;

            public void SetPlace(int raceIndex, int place)
            {
                switch (raceIndex)
                {
                    case 0: P0 = place; break;
                    case 1: P1 = place; break;
                    case 2: P2 = place; break;
                    case 3: P3 = place; break;
                }
            }

            public int GetPlace(int raceIndex)
            {
                switch (raceIndex)
                {
                    case 0: return P0;
                    case 1: return P1;
                    case 2: return P2;
                    case 3: return P3;
                    default: return 0;
                }
            }

            public int ComputeBestSinglePlace(int completedRaces)
            {
                int best = int.MaxValue;
                int limit = Mathf.Clamp(completedRaces, 0, RacesPerCup);
                for (int r = 0; r < limit; r++)
                {
                    int p = GetPlace(r);
                    if (p > 0 && p < best) best = p;
                }
                return best == int.MaxValue ? 0 : best;
            }
        }

        static bool _loaded;
        static bool _active;
        static int _cupIndex = -1;
        static int _raceIndex;
        static string _playerId = "";
        static readonly List<RacerState> _racers = new List<RacerState>(8);
        static readonly int[] _bestPlaces = new int[CupCount];

        static bool _standingsDirty = true;
        static readonly List<CupStanding> _standingsBuffer = new List<CupStanding>(8);
        static readonly ReadOnlyCollection<CupStanding> _standingsReadOnly = _standingsBuffer.AsReadOnly();
        static readonly Comparison<CupStanding> StandingComparer = CompareStandings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _active = false;
            _cupIndex = -1;
            _raceIndex = 0;
            _playerId = "";
            _racers.Clear();
            _standingsBuffer.Clear();
            _standingsDirty = true;
#if UNITY_EDITOR
            _keyPrefix = DefaultKeyPrefix;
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

        /// <summary>Points awarded for a 1-based finishing position (10, 8, 6, 4, 2).</summary>
        public static int PointsForPlace(int place)
        {
            if (place < 1 || place > RacePointsTable.Length) return 0;
            return RacePointsTable[place - 1];
        }

        /// <summary>Cup finish reward points for a 1-based overall place (600, 350, 200, 80).</summary>
        public static int RewardForPlace(int place)
        {
            if (place <= 0) return 0;
            switch (place)
            {
                case 1: return 600;
                case 2: return 350;
                case 3: return 200;
                default: return 80;
            }
        }

        /// <summary>True when the player has earned enough campaign stars to enter this cup.</summary>
        public static bool IsOpen(int cupIndex)
        {
            return IsOpen(cupIndex, Stars.Total);
        }

        /// <summary>True when <paramref name="totalStars"/> meets the cup's star threshold.</summary>
        public static bool IsOpen(int cupIndex, int totalStars)
        {
            if (cupIndex < 0 || cupIndex >= All.Length) return false;
            return totalStars >= All[cupIndex].StarsRequired;
        }

        /// <summary>True while a cup is in progress (including after race 4 until Finish/Abandon).</summary>
        public static bool Active
        {
            get
            {
                EnsureLoaded();
                return _active;
            }
        }

        /// <summary>Index (0..6) of the active cup, or -1 when no cup is running.</summary>
        public static int ActiveCupIndex
        {
            get
            {
                EnsureLoaded();
                return _active ? _cupIndex : -1;
            }
        }

        /// <summary>Zero-based index of the next race (0..3), or 4 when finished, or -1 when inactive.</summary>
        public static int CurrentRaceIndex
        {
            get
            {
                EnsureLoaded();
                return _active ? _raceIndex : -1;
            }
        }

        /// <summary>The <see cref="Levels.All"/> index of the next race to run, or -1 if none.</summary>
        public static int CurrentLevelIndex
        {
            get
            {
                EnsureLoaded();
                if (!_active || _cupIndex < 0 || _cupIndex >= All.Length) return -1;
                if (_raceIndex < 0 || _raceIndex >= RacesPerCup) return -1;
                return All[_cupIndex].LevelAt(_raceIndex);
            }
        }

        /// <summary>True when all four races of the active cup have been recorded.</summary>
        public static bool IsFinished
        {
            get
            {
                EnsureLoaded();
                return _active && _raceIndex >= RacesPerCup;
            }
        }

        /// <summary>Player rider id stored for the active cup, or empty when inactive.</summary>
        public static string PlayerId
        {
            get
            {
                EnsureLoaded();
                return _active ? _playerId : "";
            }
        }

        /// <summary>
        /// Saved best overall finishing place for a cup (1..5), or 0 if never completed.
        /// Zero allocations per call.
        /// </summary>
        public static int BestPlace(int cupIndex)
        {
            if (cupIndex < 0 || cupIndex >= CupCount) return 0;
            EnsureLoaded();
            return _bestPlaces[cupIndex];
        }

        /// <summary>Starts the given cup for the currently selected rider.</summary>
        public static bool Start(int cupIndex)
        {
            return Start(cupIndex, RiderCatalog.Selected);
        }

        /// <summary>Starts the given cup if open and saves initial state to PlayerPrefs.</summary>
        public static bool Start(int cupIndex, string playerRiderId)
        {
            if (!IsOpen(cupIndex)) return false;

            EnsureLoaded();
            string resolvedPlayer = ResolvePlayerId(playerRiderId);

            _active = true;
            _cupIndex = cupIndex;
            _raceIndex = 0;
            _playerId = resolvedPlayer;
            _racers.Clear();

            // Seed the five roster riders in stable order so Standings() is populated from race 0.
            for (int i = 0; i < RiderCatalog.All.Length; i++)
            {
                _racers.Add(new RacerState
                {
                    Id = RiderCatalog.All[i].Id,
                    Order = i
                });
            }

            // Support a custom non-catalogue id if a test explicitly starts with one.
            if (FindRacerIndex(resolvedPlayer) < 0)
            {
                _racers.Add(new RacerState
                {
                    Id = resolvedPlayer,
                    Order = _racers.Count
                });
            }

            _standingsDirty = true;
            SaveActiveState();
            return true;
        }

        /// <summary>
        /// Records one completed cup race (or tank battle arena finish) using racer ids in
        /// finishing order (index 0 = 1st place). Saves updated cup progress immediately.
        /// </summary>
        public static bool RecordRace(IReadOnlyList<string> finishingOrder)
        {
            EnsureLoaded();
            if (!_active || _raceIndex < 0 || _raceIndex >= RacesPerCup) return false;
            if (finishingOrder == null || finishingOrder.Count == 0) return false;

            int recordedCount = 0;
            int raceSlot = _raceIndex;

            for (int i = 0; i < finishingOrder.Count; i++)
            {
                string rawId = finishingOrder[i];
                if (string.IsNullOrEmpty(rawId)) continue;
                string id = SanitizeId(rawId);
                if (string.IsNullOrEmpty(id)) continue;

                int idx = FindRacerIndex(id);
                if (idx < 0)
                {
                    idx = _racers.Count;
                    _racers.Add(new RacerState { Id = id, Order = idx });
                }

                // Ignore duplicate occurrences of the same racer within one race.
                RacerState state = _racers[idx];
                if (state.GetPlace(raceSlot) > 0) continue;

                recordedCount++;
                int place = recordedCount;
                state.SetPlace(raceSlot, place);
                state.Points += PointsForPlace(place);
                _racers[idx] = state;
            }

            if (recordedCount == 0) return false;

            _raceIndex++;
            _standingsDirty = true;
            SaveActiveState();
            return true;
        }

        /// <summary>
        /// Current cup standings sorted by total points (desc), then best single race place (asc),
        /// then most recent race place (asc). Reuses an internal buffer with zero allocations.
        /// </summary>
        public static IReadOnlyList<CupStanding> Standings()
        {
            EnsureLoaded();
            if (_standingsDirty) RebuildStandings();
            return _standingsReadOnly;
        }

        /// <summary>
        /// Finalises a finished cup: updates <see cref="BestPlace"/>, clears the active cup save,
        /// pays cup reward points into <see cref="Wallet"/>, and returns place, reward and whether
        /// the trophy is new.
        /// </summary>
        public static CupFinishResult Finish()
        {
            EnsureLoaded();
            if (!_active || _raceIndex < RacesPerCup || _cupIndex < 0 || _cupIndex >= All.Length)
                return new CupFinishResult(-1, 0, 0, false, 0, 0);

            if (_standingsDirty) RebuildStandings();

            int cupIndex = _cupIndex;
            int playerPlace = 0;
            for (int i = 0; i < _standingsBuffer.Count; i++)
            {
                if (_standingsBuffer[i].IsPlayer)
                {
                    playerPlace = _standingsBuffer[i].Place;
                    break;
                }
            }
            if (playerPlace <= 0 && _standingsBuffer.Count > 0)
                playerPlace = _standingsBuffer.Count;

            int reward = RewardForPlace(playerPlace);
            int prevBest = _bestPlaces[cupIndex];
            bool isNewTrophy = playerPlace >= 1 && playerPlace <= 3 && (prevBest == 0 || playerPlace < prevBest);
            int newBest = prevBest;
            if (playerPlace >= 1 && (prevBest == 0 || playerPlace < prevBest))
                newBest = playerPlace;

            // Clear active cup before paying so a repeat call can never pay twice.
            ClearActiveStateInMemory();

            if (!IsPromoActive())
            {
                if (newBest != prevBest)
                {
                    _bestPlaces[cupIndex] = newBest;
                    PlayerPrefs.SetInt(BestPlaceKey(cupIndex), newBest);
                }
                ClearActivePrefsNoSave();
                PlayerPrefs.Save();
                if (reward > 0) Wallet.Add(reward);
            }

            return new CupFinishResult(cupIndex, playerPlace, reward, isNewTrophy, prevBest, newBest);
        }

        /// <summary>Cancels the running cup and clears its saved state without paying a reward.</summary>
        public static void Abandon()
        {
            EnsureLoaded();
            ClearActiveStateInMemory();
            if (!IsPromoActive())
            {
                ClearActivePrefsNoSave();
                PlayerPrefs.Save();
            }
        }

        static void ClearActiveStateInMemory()
        {
            _active = false;
            _cupIndex = -1;
            _raceIndex = 0;
            _playerId = "";
            _racers.Clear();
            _standingsBuffer.Clear();
            _standingsDirty = false;
        }

        static void RebuildStandings()
        {
            _standingsDirty = false;
            _standingsBuffer.Clear();
            if (!_active) return;

            int lastRace = _raceIndex - 1;
            for (int i = 0; i < _racers.Count; i++)
            {
                RacerState r = _racers[i];
                int bestSingle = r.ComputeBestSinglePlace(_raceIndex);
                int lastPlace = lastRace >= 0 && lastRace < RacesPerCup ? r.GetPlace(lastRace) : 0;

                _standingsBuffer.Add(new CupStanding
                {
                    RacerId = r.Id,
                    IsPlayer = string.Equals(r.Id, _playerId, StringComparison.OrdinalIgnoreCase),
                    Place = 0,
                    Points = r.Points,
                    BestSinglePlace = bestSingle,
                    LastPlace = lastPlace,
                    Race0Place = r.P0,
                    Race1Place = r.P1,
                    Race2Place = r.P2,
                    Race3Place = r.P3
                });
            }

            _standingsBuffer.Sort(StandingComparer);

            for (int i = 0; i < _standingsBuffer.Count; i++)
            {
                CupStanding s = _standingsBuffer[i];
                s.Place = i + 1;
                _standingsBuffer[i] = s;
            }
        }

        static int CompareStandings(CupStanding a, CupStanding b)
        {
            // 1. Higher total points wins.
            int cmp = b.Points.CompareTo(a.Points);
            if (cmp != 0) return cmp;

            // 2. Better (lower) single race place wins; 0 (no result) ranks last.
            int aBest = a.BestSinglePlace > 0 ? a.BestSinglePlace : int.MaxValue;
            int bBest = b.BestSinglePlace > 0 ? b.BestSinglePlace : int.MaxValue;
            cmp = aBest.CompareTo(bBest);
            if (cmp != 0) return cmp;

            // 3. Better (lower) finish in the latest race wins; 0 ranks last.
            int aLast = a.LastPlace > 0 ? a.LastPlace : int.MaxValue;
            int bLast = b.LastPlace > 0 ? b.LastPlace : int.MaxValue;
            cmp = aLast.CompareTo(bLast);
            if (cmp != 0) return cmp;

            // 4. Deterministic fallback: roster order, then ordinal id.
            int aIdx = RiderCatalog.IndexOf(a.RacerId);
            int bIdx = RiderCatalog.IndexOf(b.RacerId);
            if (aIdx >= 0 && bIdx >= 0 && aIdx != bIdx) return aIdx.CompareTo(bIdx);
            return string.Compare(a.RacerId, b.RacerId, StringComparison.OrdinalIgnoreCase);
        }

        static int FindRacerIndex(string id)
        {
            for (int i = 0; i < _racers.Count; i++)
            {
                if (string.Equals(_racers[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        static string ResolvePlayerId(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return RiderCatalog.Selected;
            if (RiderCatalog.IsValid(raw)) return RiderCatalog.NormalizeId(raw);
            string clean = SanitizeId(raw);
            return string.IsNullOrEmpty(clean) ? RiderCatalog.Selected : clean;
        }

        static string SanitizeId(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            if (RiderCatalog.IsValid(raw)) return RiderCatalog.NormalizeId(raw);
            // Strip serialization delimiters if a custom id ever arrives.
            if (raw.IndexOf('|') < 0 && raw.IndexOf(';') < 0 && raw.IndexOf(',') < 0)
                return raw.Trim();
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c != '|' && c != ';' && c != ',') sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            for (int i = 0; i < CupCount; i++)
                _bestPlaces[i] = Mathf.Clamp(PlayerPrefs.GetInt(BestPlaceKey(i), 0), 0, 5);

            ClearActiveStateInMemory();

            if (PlayerPrefs.GetInt(KeyActive(), 0) == 0) return;

            int savedCup = PlayerPrefs.GetInt(KeyCupIdx(), -1);
            if (savedCup < 0 || savedCup >= All.Length) return;

            int savedRace = Mathf.Clamp(PlayerPrefs.GetInt(KeyRaceIdx(), 0), 0, RacesPerCup);
            string savedPlayer = ResolvePlayerId(PlayerPrefs.GetString(KeyPlayer(), ""));
            string rawData = PlayerPrefs.GetString(KeyData(), "");

            var loadedRacers = new List<RacerState>(8);
            if (!string.IsNullOrEmpty(rawData))
            {
                string[] entries = rawData.Split(';');
                int maxPoints = savedRace * RacePointsTable[0];
                for (int i = 0; i < entries.Length; i++)
                {
                    if (string.IsNullOrEmpty(entries[i])) continue;
                    string[] parts = entries[i].Split('|');
                    if (parts.Length < 3) continue;

                    string id = SanitizeId(parts[0]);
                    if (string.IsNullOrEmpty(id)) continue;

                    bool duplicate = false;
                    for (int d = 0; d < loadedRacers.Count; d++)
                    {
                        if (string.Equals(loadedRacers[d].Id, id, StringComparison.OrdinalIgnoreCase))
                        {
                            duplicate = true;
                            break;
                        }
                    }
                    if (duplicate) continue;

                    int pts;
                    if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out pts))
                        pts = 0;
                    pts = Mathf.Clamp(pts, 0, maxPoints);

                    string[] placeParts = parts[2].Split(',');
                    var rs = new RacerState
                    {
                        Id = id,
                        Order = loadedRacers.Count,
                        Points = pts
                    };
                    for (int r = 0; r < RacesPerCup && r < placeParts.Length; r++)
                    {
                        if (r >= savedRace) break;
                        int p;
                        if (int.TryParse(placeParts[r], NumberStyles.Integer, CultureInfo.InvariantCulture, out p))
                            rs.SetPlace(r, Mathf.Clamp(p, 0, 16));
                    }
                    loadedRacers.Add(rs);
                }
            }

            if (loadedRacers.Count == 0)
            {
                if (savedRace > 0) return; // Corrupt mid-cup save: fail closed to inactive.
                for (int i = 0; i < RiderCatalog.All.Length; i++)
                    loadedRacers.Add(new RacerState { Id = RiderCatalog.All[i].Id, Order = i });
            }

            _active = true;
            _cupIndex = savedCup;
            _raceIndex = savedRace;
            _playerId = savedPlayer;
            _racers.Clear();
            for (int i = 0; i < loadedRacers.Count; i++)
                _racers.Add(loadedRacers[i]);
            _standingsDirty = true;
        }

        static void SaveActiveState()
        {
            if (IsPromoActive()) return;

            var sb = new StringBuilder(160);
            for (int i = 0; i < _racers.Count; i++)
            {
                if (i > 0) sb.Append(';');
                RacerState r = _racers[i];
                sb.Append(r.Id);
                sb.Append('|');
                sb.Append(r.Points.ToString(CultureInfo.InvariantCulture));
                sb.Append('|');
                sb.Append(r.P0.ToString(CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(r.P1.ToString(CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(r.P2.ToString(CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(r.P3.ToString(CultureInfo.InvariantCulture));
            }

            PlayerPrefs.SetInt(KeyActive(), _active ? 1 : 0);
            PlayerPrefs.SetInt(KeyCupIdx(), _cupIndex);
            PlayerPrefs.SetInt(KeyRaceIdx(), _raceIndex);
            PlayerPrefs.SetString(KeyPlayer(), _playerId);
            PlayerPrefs.SetString(KeyData(), sb.ToString());
            PlayerPrefs.Save();
        }

        static void ClearActivePrefsNoSave()
        {
            PlayerPrefs.DeleteKey(KeyActive());
            PlayerPrefs.DeleteKey(KeyCupIdx());
            PlayerPrefs.DeleteKey(KeyRaceIdx());
            PlayerPrefs.DeleteKey(KeyPlayer());
            PlayerPrefs.DeleteKey(KeyData());
        }

        static string KeyActive() { return KeyPrefix + "cup_active"; }
        static string KeyCupIdx() { return KeyPrefix + "cup_idx"; }
        static string KeyRaceIdx() { return KeyPrefix + "cup_race"; }
        static string KeyPlayer() { return KeyPrefix + "cup_player"; }
        static string KeyData() { return KeyPrefix + "cup_data"; }
        static string BestPlaceKey(int cupIndex) { return KeyPrefix + "cup_best_" + cupIndex; }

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
            ClearActivePrefsNoSave();
            for (int i = 0; i < CupCount; i++)
                PlayerPrefs.DeleteKey(BestPlaceKey(i));
            PlayerPrefs.Save();
            _loaded = false;
        }
#endif
    }
}
