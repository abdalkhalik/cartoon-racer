using System;
using System.Collections.Generic;
using CartoonRacer;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Batch-mode and menu verification suite for Upgrades, Cups, RivalProfiles and DailyChallenge.
    /// Runs real API calls under an isolated key prefix, snapshots and restores every PlayerPrefs
    /// key it touches, logs one line per check starting with FUNCHECK PASS or FUNCHECK FAIL, and
    /// exits with code 0/1 only when running in batch mode.
    /// </summary>
    public static class FunSystemsCheck
    {
        const string TestPrefix = "cr_funcheck_";
        const string PointsKey = "cr_points";
        const string UnlockedKey = "cr_unlocked";
        const string RiderKey = "cr_rider";
        const string StarsKeyPrefix = "cr_stars_";

        struct PrefSnapshot
        {
            public string Key;
            public bool IsString;
            public bool Existed;
            public int IntValue;
            public string StringValue;
        }

        static int _passed;
        static int _failed;

        [MenuItem("Tools/Cartoon Racer/Run Fun Systems Check")]
        public static void Run()
        {
            _passed = 0;
            _failed = 0;

            var backups = SnapshotRealPrefs();

            try
            {
                // Isolate new-system keys and ensure RemoteFlags does not interfere with unlock checks.
                Upgrades.SetTestKeyPrefix(TestPrefix);
                Cups.SetTestKeyPrefix(TestPrefix);
                RivalProfiles.SetTestKeyPrefix(TestPrefix);
                DailyChallenge.SetTestKeyPrefix(TestPrefix);
                DailyChallenge.SetTestNow(null);

                ClearAllTestPrefixKeys();
                PlayerPrefs.SetInt(RemoteFlags.CacheKey, 0);
                PlayerPrefs.Save();
                RemoteFlags.ReloadFromPrefs();

                RunCheck("upgrades_prices_and_buy", CheckUpgradesPricesAndBuy);
                RunCheck("upgrades_families_and_speedboat", CheckUpgradesFamilies);
                RunCheck("upgrades_effects_and_rivals", CheckUpgradesEffectsAndRivals);
                RunCheck("upgrades_names_and_descriptions", CheckUpgradesNames);
                RunCheck("upgrades_clamping_corrupt_prefs", CheckUpgradesClamping);

                RunCheck("cups_structure_all_28_once", CheckCupsStructure);
                RunCheck("cups_star_unlocks", CheckCupsStarUnlocks);
                RunCheck("cups_points_table", CheckCupsPointsTable);
                RunCheck("cups_full_playthrough_save_reload", CheckCupsFullPlaythrough);
                RunCheck("cups_tiebreakers", CheckCupsTiebreakers);
                RunCheck("cups_rewards_trophies_and_abandon", CheckCupsRewardsTrophiesAndAbandon);

                RunCheck("rivals_profiles_and_spread", CheckRivalsProfilesAndSpread);
                RunCheck("rivals_grid_fixed_order", CheckRivalsGridOrder);
                RunCheck("rivals_duels_and_persistence", CheckRivalsDuelsAndPersistence);

                RunCheck("ghost_only_on_its_own_route", CheckGhostRoute);

                RunCheck("daily_determinism_and_60_days", CheckDailyDeterminismAnd60Days);
                RunCheck("daily_same_day_pick_stability", CheckDailySameDayStability);
                RunCheck("daily_goals_reachable", CheckDailyGoalsReachable);
                RunCheck("daily_evaluate_all_six_goals", CheckDailyEvaluateAllSixGoals);
                RunCheck("daily_streak_and_rewards", CheckDailyStreakAndRewards);
                RunCheck("daily_backwards_clock", CheckDailyBackwardsClock);
                RunCheck("daily_time_until_next", CheckDailyTimeUntilNext);
            }
            finally
            {
                ClearAllTestPrefixKeys();
                Upgrades.SetTestKeyPrefix(null);
                Cups.SetTestKeyPrefix(null);
                RivalProfiles.SetTestKeyPrefix(null);
                DailyChallenge.SetTestKeyPrefix(null);
                DailyChallenge.SetTestNow(null);

                RestoreRealPrefs(backups);

                RemoteFlags.ReloadFromPrefs();
                Upgrades.ReloadFromPrefs();
                Cups.ReloadFromPrefs();
                RivalProfiles.ReloadFromPrefs();
                DailyChallenge.ReloadFromPrefs();
            }

            RunCheck("prefs_restored_cleanly", () => VerifyPrefsRestored(backups));

            if (Application.isBatchMode)
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        // ---- Runner & assertions --------------------------------------------------------
        static void RunCheck(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Debug.Log("FUNCHECK PASS " + name);
            }
            catch (Exception e)
            {
                _failed++;
                Debug.LogError("FUNCHECK FAIL " + name + ": " + e.Message);
            }
        }

        static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        static void AssertApprox(float actual, float expected, float eps, string label)
        {
            if (Mathf.Abs(actual - expected) > eps)
                throw new Exception(label + " expected " + expected + " got " + actual);
        }

        static void SetWalletPoints(int points)
        {
            PlayerPrefs.SetInt(PointsKey, Mathf.Max(0, points));
            PlayerPrefs.Save();
        }

        static void SetUnlockedHighest(int highestIndex)
        {
            PlayerPrefs.SetInt(UnlockedKey, Mathf.Clamp(highestIndex, 0, Levels.All.Length - 1));
            PlayerPrefs.Save();
        }

        static void SetTotalStars(int starCount)
        {
            int remaining = Mathf.Clamp(starCount, 0, Stars.MaxTotal);
            for (int i = 0; i < Levels.All.Length; i++)
            {
                int mask = 0;
                if (remaining >= 3) { mask = Stars.AllBits; remaining -= 3; }
                else if (remaining == 2) { mask = Stars.WinBit | Stars.TimeBit; remaining -= 2; }
                else if (remaining == 1) { mask = Stars.WinBit; remaining -= 1; }
                Stars.Set(i, mask);
            }
        }

        static void ClearAllTestPrefixKeys()
        {
            Upgrades.ClearCurrentPrefixKeys();
            Cups.ClearCurrentPrefixKeys();
            RivalProfiles.ClearCurrentPrefixKeys();
            DailyChallenge.ClearCurrentPrefixKeys();
        }

        static List<PrefSnapshot> SnapshotRealPrefs()
        {
            var list = new List<PrefSnapshot>(36);
            list.Add(CaptureInt(PointsKey));
            list.Add(CaptureInt(UnlockedKey));
            list.Add(CaptureString(RiderKey));
            list.Add(CaptureInt(RemoteFlags.CacheKey));
            for (int i = 0; i < Levels.All.Length; i++)
                list.Add(CaptureInt(StarsKeyPrefix + i));
            return list;
        }

        static PrefSnapshot CaptureInt(string key)
        {
            bool has = PlayerPrefs.HasKey(key);
            return new PrefSnapshot
            {
                Key = key,
                IsString = false,
                Existed = has,
                IntValue = has ? PlayerPrefs.GetInt(key, 0) : 0
            };
        }

        static PrefSnapshot CaptureString(string key)
        {
            bool has = PlayerPrefs.HasKey(key);
            return new PrefSnapshot
            {
                Key = key,
                IsString = true,
                Existed = has,
                StringValue = has ? PlayerPrefs.GetString(key, "") : ""
            };
        }

        static void RestoreRealPrefs(List<PrefSnapshot> backups)
        {
            for (int i = 0; i < backups.Count; i++)
            {
                PrefSnapshot s = backups[i];
                if (!s.Existed)
                {
                    PlayerPrefs.DeleteKey(s.Key);
                }
                else if (s.IsString)
                {
                    PlayerPrefs.SetString(s.Key, s.StringValue);
                }
                else
                {
                    PlayerPrefs.SetInt(s.Key, s.IntValue);
                }
            }
            PlayerPrefs.Save();
        }

        static void VerifyPrefsRestored(List<PrefSnapshot> backups)
        {
            for (int i = 0; i < backups.Count; i++)
            {
                PrefSnapshot s = backups[i];
                bool hasNow = PlayerPrefs.HasKey(s.Key);
                Assert(hasNow == s.Existed, "Key existence mismatch for " + s.Key);
                if (!s.Existed) continue;
                if (s.IsString)
                    Assert(PlayerPrefs.GetString(s.Key, "") == s.StringValue, "String value mismatch for " + s.Key);
                else
                    Assert(PlayerPrefs.GetInt(s.Key, 0) == s.IntValue, "Int value mismatch for " + s.Key);
            }
            Assert(!PlayerPrefs.HasKey(TestPrefix + "cup_active"), "Test cup key leaked");
            Assert(!PlayerPrefs.HasKey(TestPrefix + "upg_car_engine"), "Test upgrade key leaked");
            Assert(!PlayerPrefs.HasKey(TestPrefix + "daily_pick_date"), "Test daily key leaked");
        }

        // ---- 1. Upgrades checks ---------------------------------------------------------
        static void CheckUpgradesPricesAndBuy()
        {
            Upgrades.ClearCurrentPrefixKeys();
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Engine) == 0, "Expected step 0 initially");
            Assert(Upgrades.Price(VehicleFamily.Car, UpgradeKind.Engine) == 150, "Step 0 price must be 150");

            SetWalletPoints(149);
            Assert(!Upgrades.TryBuy(VehicleFamily.Car, UpgradeKind.Engine), "Must refuse purchase with 149 pts");
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Engine) == 0, "Level must stay 0");
            Assert(Wallet.Points == 149, "Wallet must remain 149");

            SetWalletPoints(1200);
            Assert(Upgrades.TryBuy(VehicleFamily.Car, UpgradeKind.Engine), "Step 1 buy should succeed");
            Assert(Wallet.Points == 1050, "Wallet should be 1050 after 150 purchase");
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Engine) == 1, "Expected step 1");
            Assert(Upgrades.Price(VehicleFamily.Car, UpgradeKind.Engine) == 350, "Step 1 price must be 350");

            Assert(Upgrades.TryBuy(VehicleFamily.Car, UpgradeKind.Engine), "Step 2 buy should succeed");
            Assert(Wallet.Points == 700, "Wallet should be 700 after 350 purchase");
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Engine) == 2, "Expected step 2");
            Assert(Upgrades.Price(VehicleFamily.Car, UpgradeKind.Engine) == 700, "Step 2 price must be 700");

            Assert(Upgrades.TryBuy(VehicleFamily.Car, UpgradeKind.Engine), "Step 3 buy should succeed");
            Assert(Wallet.Points == 0, "Wallet should be 0 after 700 purchase");
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Engine) == 3, "Expected step 3");
            Assert(Upgrades.Price(VehicleFamily.Car, UpgradeKind.Engine) == -1, "Max step price must be -1");

            SetWalletPoints(9999);
            Assert(!Upgrades.TryBuy(VehicleFamily.Car, UpgradeKind.Engine), "Must refuse purchase when full");
            Assert(Wallet.Points == 9999, "Wallet must stay unchanged when full");

            Upgrades.ReloadFromPrefs();
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Engine) == 3, "Step 3 must persist across reload");
        }

        static void CheckUpgradesFamilies()
        {
            Upgrades.ClearCurrentPrefixKeys();
            Assert(Upgrades.FamilyOf(VehicleType.Car) == VehicleFamily.Car, "Car family mismatch");
            Assert(Upgrades.FamilyOf(VehicleType.Bike) == VehicleFamily.Bike, "Bike family mismatch");
            Assert(Upgrades.FamilyOf(VehicleType.Boat) == VehicleFamily.Boat, "Boat family mismatch");
            Assert(Upgrades.FamilyOf(VehicleType.Speedboat) == VehicleFamily.Boat, "Speedboat must share Boat family");
            Assert(Upgrades.FamilyOf(VehicleType.Plane) == VehicleFamily.Plane, "Plane family mismatch");
            Assert(Upgrades.FamilyOf(VehicleType.Tank) == VehicleFamily.Tank, "Tank family mismatch");

            SetWalletPoints(500);
            Assert(Upgrades.TryBuy(VehicleType.Boat, UpgradeKind.Tyres), "Boat upgrade buy failed");
            Assert(Upgrades.Level(VehicleType.Speedboat, UpgradeKind.Tyres) == 1, "Speedboat must see Boat upgrade");
            Assert(Upgrades.Level(VehicleType.Car, UpgradeKind.Tyres) == 0, "Car must stay independent from Boat");
            Assert(Upgrades.Level(VehicleType.Bike, UpgradeKind.Tyres) == 0, "Bike must stay independent from Boat");
            Assert(Upgrades.Level(VehicleType.Plane, UpgradeKind.Tyres) == 0, "Plane must stay independent from Boat");
            Assert(Upgrades.Level(VehicleType.Tank, UpgradeKind.Tyres) == 0, "Tank must stay independent from Boat");
        }

        static void CheckUpgradesEffectsAndRivals()
        {
            Upgrades.ClearCurrentPrefixKeys();
            UpgradeEffects e0 = Upgrades.Effects(VehicleFamily.Bike);
            AssertApprox(e0.Power, 1f, 0.0001f, "Step 0 Power");
            AssertApprox(e0.TopSpeed, 1f, 0.0001f, "Step 0 TopSpeed");
            AssertApprox(e0.Grip, 1f, 0.0001f, "Step 0 Grip");
            AssertApprox(e0.Landing, 1f, 0.0001f, "Step 0 Landing");
            AssertApprox(e0.BoostGain, 1f, 0.0001f, "Step 0 BoostGain");
            AssertApprox(e0.Knock, 1f, 0.0001f, "Step 0 Knock");

            SetWalletPoints(10000);
            for (int k = 0; k < Upgrades.KindCount; k++)
            {
                for (int s = 0; s < Upgrades.MaxStep; s++)
                    Assert(Upgrades.TryBuy(VehicleFamily.Bike, (UpgradeKind)k), "Buy failed at kind " + k + " step " + s);
            }

            UpgradeEffects e3 = Upgrades.Effects(VehicleFamily.Bike);
            AssertApprox(e3.Power, 1.09f, 0.0001f, "Step 3 Power");
            AssertApprox(e3.TopSpeed, 1.036f, 0.0001f, "Step 3 TopSpeed");
            AssertApprox(e3.Grip, 1.075f, 0.0001f, "Step 3 Grip");
            AssertApprox(e3.Landing, 0.64f, 0.0001f, "Step 3 Landing");
            AssertApprox(e3.BoostGain, 1.12f, 0.0001f, "Step 3 BoostGain");
            AssertApprox(e3.Knock, 0.70f, 0.0001f, "Step 3 Knock");

            UpgradeEffects r0 = Upgrades.RivalEffects(0f);
            UpgradeEffects rMid = Upgrades.RivalEffects(0.5f);
            UpgradeEffects r1 = Upgrades.RivalEffects(1f);
            AssertApprox(r0.Power, 1f, 0.0001f, "RivalEffects(0) Power");
            AssertApprox(r1.Power, e3.Power, 0.0001f, "RivalEffects(1) Power");
            AssertApprox(r1.TopSpeed, e3.TopSpeed, 0.0001f, "RivalEffects(1) TopSpeed");
            AssertApprox(r1.Grip, e3.Grip, 0.0001f, "RivalEffects(1) Grip");
            AssertApprox(r1.Landing, e3.Landing, 0.0001f, "RivalEffects(1) Landing");
            AssertApprox(r1.BoostGain, e3.BoostGain, 0.0001f, "RivalEffects(1) BoostGain");
            AssertApprox(r1.Knock, e3.Knock, 0.0001f, "RivalEffects(1) Knock");
            Assert(rMid.Power > r0.Power && rMid.Power < r1.Power, "RivalEffects must scale with skill");
            Assert(rMid.Knock < r0.Knock && rMid.Knock > r1.Knock, "RivalEffects knock must decrease with skill");
        }

        static void CheckUpgradesNames()
        {
            Assert(Upgrades.Name(VehicleFamily.Boat, UpgradeKind.Tyres) == "Hull", "Boat Tyres must be named Hull");
            Assert(Upgrades.Name(VehicleFamily.Plane, UpgradeKind.Tyres) == "Wings", "Plane Tyres must be named Wings");
            Assert(Upgrades.Name(VehicleFamily.Car, UpgradeKind.Tyres) == "Tyres", "Car Tyres must be named Tyres");

            for (int f = 0; f < Upgrades.FamilyCount; f++)
            {
                for (int k = 0; k < Upgrades.KindCount; k++)
                {
                    string n = Upgrades.Name((VehicleFamily)f, (UpgradeKind)k);
                    string d = Upgrades.Description((VehicleFamily)f, (UpgradeKind)k);
                    Assert(!string.IsNullOrEmpty(n), "Empty upgrade name for " + f + "/" + k);
                    Assert(!string.IsNullOrEmpty(d), "Empty upgrade description for " + f + "/" + k);
                    Assert(d.IndexOf('\n') < 0, "Description must be one line for " + f + "/" + k);
                }
            }
        }

        static void CheckUpgradesClamping()
        {
            Upgrades.ClearCurrentPrefixKeys();
            PlayerPrefs.SetInt(TestPrefix + "upg_car_engine", 99);
            PlayerPrefs.SetInt(TestPrefix + "upg_car_body", -7);
            PlayerPrefs.Save();
            Upgrades.ReloadFromPrefs();
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Engine) == 3, "High corrupt step must clamp to 3");
            Assert(Upgrades.Level(VehicleFamily.Car, UpgradeKind.Body) == 0, "Negative corrupt step must clamp to 0");
        }

        // ---- 2. Cups checks -------------------------------------------------------------
        static void CheckCupsStructure()
        {
            Assert(Cups.All.Length == 7, "Must have 7 cups");
            int[] expectedStars = { 0, 6, 14, 24, 36, 48, 60 };
            int[] seen = new int[Levels.All.Length];

            for (int c = 0; c < Cups.All.Length; c++)
            {
                CupDef cup = Cups.All[c];
                Assert(cup != null, "Cup " + c + " is null");
                Assert(cup.Index == c, "Cup index mismatch at " + c);
                Assert(!string.IsNullOrEmpty(cup.Name) && cup.Name.Length <= 24, "Cup name invalid at " + c);
                Assert(cup.StarsRequired == expectedStars[c], "Cup " + c + " stars expected " + expectedStars[c]);
                Assert(cup.LevelIndices != null && cup.LevelIndices.Length == 4, "Cup " + c + " must have 4 levels");

                var families = new HashSet<VehicleFamily>();
                for (int r = 0; r < 4; r++)
                {
                    int lvl = cup.LevelIndices[r];
                    Assert(lvl >= 0 && lvl < Levels.All.Length, "Invalid level index " + lvl + " in cup " + c);
                    seen[lvl]++;
                    families.Add(Upgrades.FamilyOf(Levels.All[lvl].Vehicle));
                }
                Assert(families.Count >= 2, "Cup " + c + " (" + cup.Name + ") must mix at least 2 vehicle families");
            }

            for (int i = 0; i < seen.Length; i++)
                Assert(seen[i] == 1, "Level " + i + " (" + Levels.All[i].Name + ") used " + seen[i] + " times, expected 1");
        }

        static void CheckCupsStarUnlocks()
        {
            int[] thresholds = { 0, 6, 14, 24, 36, 48, 60 };
            for (int c = 0; c < thresholds.Length; c++)
            {
                int need = thresholds[c];
                if (need > 0)
                {
                    SetTotalStars(need - 1);
                    Assert(!Cups.IsOpen(c), "Cup " + c + " should be locked at " + (need - 1) + " stars");
                }
                SetTotalStars(need);
                Assert(Cups.IsOpen(c), "Cup " + c + " should open at " + need + " stars");
            }
        }

        static void CheckCupsPointsTable()
        {
            Assert(Cups.PointsForPlace(1) == 10, "1st must be 10 pts");
            Assert(Cups.PointsForPlace(2) == 8, "2nd must be 8 pts");
            Assert(Cups.PointsForPlace(3) == 6, "3rd must be 6 pts");
            Assert(Cups.PointsForPlace(4) == 4, "4th must be 4 pts");
            Assert(Cups.PointsForPlace(5) == 2, "5th must be 2 pts");
            Assert(Cups.PointsForPlace(6) == 0, "6th must be 0 pts");
        }

        static void CheckCupsFullPlaythrough()
        {
            Cups.ClearCurrentPrefixKeys();
            SetTotalStars(60);
            SetWalletPoints(0);

            // Play Cup 5 (Ridge Cup, includes tank levels 24 and 25) to verify tank races too.
            Assert(Cups.Start(5, "layla"), "Failed to start Cup 5");
            Assert(Cups.Active, "Cup must be active after Start");
            Assert(Cups.ActiveCupIndex == 5, "ActiveCupIndex must be 5");
            Assert(Cups.CurrentRaceIndex == 0, "CurrentRaceIndex must start at 0");
            Assert(Cups.CurrentLevelIndex == Cups.All[5].LevelIndices[0], "Race 0 level mismatch");
            Assert(!Cups.IsFinished, "Cup must not be finished at race 0");

            Assert(Cups.RecordRace(new[] { "layla", "sami", "nuri", "adam", "huda" }), "RecordRace 0 failed");
            Assert(Cups.RecordRace(new[] { "sami", "layla", "nuri", "huda", "adam" }), "RecordRace 1 failed");

            // Simulate app close and reopen between races 2 and 3.
            Cups.ReloadFromPrefs();
            Assert(Cups.Active, "Cup must remain active after reload");
            Assert(Cups.ActiveCupIndex == 5, "ActiveCupIndex must survive reload");
            Assert(Cups.CurrentRaceIndex == 2, "CurrentRaceIndex must be 2 after reload");
            Assert(Cups.CurrentLevelIndex == Cups.All[5].LevelIndices[2], "CurrentLevelIndex must be race 2 after reload");

            IReadOnlyList<CupStanding> mid = Cups.Standings();
            Assert(mid.Count == 5, "Expected 5 standings rows after reload");
            CupStanding midLayla = FindStanding(mid, "layla");
            CupStanding midSami = FindStanding(mid, "sami");
            Assert(midLayla.Points == 18 && midLayla.Race0Place == 1 && midLayla.Race1Place == 2, "Layla mid-cup state wrong");
            Assert(midSami.Points == 18 && midSami.Race0Place == 2 && midSami.Race1Place == 1, "Sami mid-cup state wrong");
            // Same points (18), same best single place (1), Sami won last race -> Sami leads!
            Assert(mid[0].RacerId == "sami" && mid[1].RacerId == "layla", "Mid-cup tiebreaker after reload wrong");

            Assert(Cups.RecordRace(new[] { "layla", "nuri", "sami", "adam", "huda" }), "RecordRace 2 (tank) failed");
            Assert(Cups.RecordRace(new[] { "layla", "adam", "nuri", "sami", "huda" }), "RecordRace 3 (tank) failed");

            Cups.ReloadFromPrefs();
            Assert(Cups.Active && Cups.IsFinished, "Finished cup state must survive reload");
            Assert(Cups.CurrentLevelIndex == -1, "Finished cup must report CurrentLevelIndex == -1");

            CupFinishResult res = Cups.Finish();
            Assert(res.CupIndex == 5, "Finish CupIndex mismatch");
            Assert(res.Place == 1, "Expected 1st place finish, got " + res.Place);
            Assert(res.RewardPoints == 600, "1st place cup reward must be 600");
            Assert(res.IsNewTrophy, "First gold trophy must report IsNewTrophy == true");
            Assert(Wallet.Points == 600, "Wallet must receive 600 cup reward points");
            Assert(Cups.BestPlace(5) == 1, "BestPlace(5) must be saved as 1");
            Assert(!Cups.Active && !Cups.IsFinished, "Cup must be inactive after Finish");

            Cups.ReloadFromPrefs();
            Assert(!Cups.Active, "Inactive cup state must persist after Finish");
            Assert(Cups.BestPlace(5) == 1, "BestPlace(5) must persist across reload");
        }

        static void CheckCupsTiebreakers()
        {
            Cups.ClearCurrentPrefixKeys();
            SetTotalStars(0);

            // Tiebreaker 1: best single place splits equal points, beating last race.
            Assert(Cups.Start(0, "layla"), "Start Cup 0 failed");
            Assert(Cups.RecordRace(new[] { "layla", "sami", "nuri", "adam", "huda" }), "TB1 race 0 failed");
            Assert(Cups.RecordRace(new[] { "nuri", "adam", "sami", "layla", "huda" }), "TB1 race 1 failed");
            // layla: 10+4=14 (best=1, last=4); sami: 8+6=14 (best=2, last=3) -> layla beats sami.
            IReadOnlyList<CupStanding> tb1 = Cups.Standings();
            CupStanding layla1 = FindStanding(tb1, "layla");
            CupStanding sami1 = FindStanding(tb1, "sami");
            Assert(layla1.Points == 14 && sami1.Points == 14, "TB1 expected 14 pts each");
            Assert(layla1.Place < sami1.Place, "Best single place (1 vs 2) must break tie before last race");

            // Tiebreaker 2: same points AND same best single place -> latest race breaks tie.
            Cups.Abandon();
            Assert(Cups.Start(0, "layla"), "Restart Cup 0 failed");
            Assert(Cups.RecordRace(new[] { "layla", "nuri", "sami", "adam", "huda" }), "TB2 race 0 failed");
            Assert(Cups.RecordRace(new[] { "sami", "nuri", "layla", "adam", "huda" }), "TB2 race 1 failed");
            // sami: 6+10=16 (best=1, last=1); layla: 10+6=16 (best=1, last=3); nuri: 8+8=16 (best=2, last=2)
            IReadOnlyList<CupStanding> tb2 = Cups.Standings();
            Assert(tb2[0].RacerId == "sami", "Expected sami 1st via last race tiebreaker, got " + tb2[0].RacerId);
            Assert(tb2[1].RacerId == "layla", "Expected layla 2nd via best single place, got " + tb2[1].RacerId);
            Assert(tb2[2].RacerId == "nuri", "Expected nuri 3rd (best single place 2), got " + tb2[2].RacerId);
            Cups.Abandon();
        }

        static void CheckCupsRewardsTrophiesAndAbandon()
        {
            Cups.ClearCurrentPrefixKeys();
            SetTotalStars(60);

            // 3rd place on Cup 1 -> 200 pts, new bronze trophy.
            SetWalletPoints(0);
            Assert(Cups.Start(1, "layla"), "Start Cup 1 (3rd) failed");
            for (int r = 0; r < 4; r++)
                Cups.RecordRace(new[] { "sami", "nuri", "layla", "adam", "huda" });
            CupFinishResult r3 = Cups.Finish();
            Assert(r3.Place == 3 && r3.RewardPoints == 200 && r3.IsNewTrophy, "3rd place reward/trophy wrong");
            Assert(Wallet.Points == 200 && Cups.BestPlace(1) == 3, "3rd place wallet/best wrong");

            // Upgrade to 2nd place on Cup 1 -> 350 pts, new silver trophy.
            SetWalletPoints(0);
            Assert(Cups.Start(1, "layla"), "Start Cup 1 (2nd) failed");
            for (int r = 0; r < 4; r++)
                Cups.RecordRace(new[] { "sami", "layla", "nuri", "adam", "huda" });
            CupFinishResult r2 = Cups.Finish();
            Assert(r2.Place == 2 && r2.RewardPoints == 350 && r2.IsNewTrophy, "2nd place upgrade reward/trophy wrong");
            Assert(Wallet.Points == 350 && Cups.BestPlace(1) == 2, "2nd place wallet/best wrong");

            // Repeat 2nd place -> 350 pts, NOT a new trophy.
            SetWalletPoints(0);
            Assert(Cups.Start(1, "layla"), "Start Cup 1 (repeat 2nd) failed");
            for (int r = 0; r < 4; r++)
                Cups.RecordRace(new[] { "sami", "layla", "nuri", "adam", "huda" });
            CupFinishResult r2Again = Cups.Finish();
            Assert(r2Again.Place == 2 && r2Again.RewardPoints == 350 && !r2Again.IsNewTrophy, "Repeat 2nd must not be new trophy");

            // 4th place on fresh Cup 2 -> 80 pts, no podium trophy, BestPlace saved as 4.
            SetWalletPoints(0);
            Assert(Cups.Start(2, "layla"), "Start Cup 2 (4th) failed");
            for (int r = 0; r < 4; r++)
                Cups.RecordRace(new[] { "sami", "nuri", "adam", "layla", "huda" });
            CupFinishResult r4 = Cups.Finish();
            Assert(r4.Place == 4 && r4.RewardPoints == 80 && !r4.IsNewTrophy, "4th place reward/trophy wrong");
            Assert(Wallet.Points == 80 && Cups.BestPlace(2) == 4, "4th place wallet/best wrong");

            // Abandon mid-cup clears state and survives reload.
            Assert(Cups.Start(0, "layla"), "Start Cup 0 for abandon failed");
            Cups.RecordRace(new[] { "layla", "sami", "nuri", "adam", "huda" });
            Cups.Abandon();
            Assert(!Cups.Active && Cups.CurrentLevelIndex == -1, "Abandon must deactivate cup");
            Cups.ReloadFromPrefs();
            Assert(!Cups.Active, "Abandoned cup must stay inactive after reload");
        }

        static CupStanding FindStanding(IReadOnlyList<CupStanding> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].RacerId, id, StringComparison.OrdinalIgnoreCase))
                    return list[i];
            }
            throw new Exception("Standing not found for " + id);
        }

        // ---- 3. RivalProfiles checks ----------------------------------------------------
        static void CheckRivalsProfilesAndSpread()
        {
            string[] expectedIds = { "layla", "sami", "nuri", "adam", "huda" };
            Assert(RivalProfiles.All.Count == expectedIds.Length, "Expected 5 rival profiles");

            var paintSet = new HashSet<int>();
            float[] minTrait = { 1f, 1f, 1f, 1f, 1f, 1f, 1f };
            float[] maxTrait = { 0f, 0f, 0f, 0f, 0f, 0f, 0f };

            for (int i = 0; i < expectedIds.Length; i++)
            {
                RivalProfile p = RivalProfiles.For(expectedIds[i]);
                Assert(p.Id == expectedIds[i], "Profile id mismatch for " + expectedIds[i]);
                Assert(p.PaintIndex >= 0 && p.PaintIndex < Palette.CarBody.Length, "Invalid paint index for " + p.Id);
                Assert(paintSet.Add(p.PaintIndex), "Duplicate paint index for " + p.Id);
                Assert(!string.IsNullOrEmpty(p.Habit) && p.Habit.Length <= RivalProfiles.MaxHabitLength,
                    "Habit length invalid for " + p.Id + " (" + (p.Habit != null ? p.Habit.Length : 0) + ")");

                float[] vals =
                {
                    p.Aggression, p.CornerMargin, p.DriftLove, p.BoostLate,
                    p.PowerUpPatience, p.Consistency, p.StartReaction
                };
                for (int t = 0; t < vals.Length; t++)
                {
                    Assert(vals[t] >= 0f && vals[t] <= 1f, "Trait " + t + " out of 0..1 for " + p.Id);
                    if (vals[t] < minTrait[t]) minTrait[t] = vals[t];
                    if (vals[t] > maxTrait[t]) maxTrait[t] = vals[t];
                }
            }

            for (int t = 0; t < minTrait.Length; t++)
                Assert(maxTrait[t] - minTrait[t] >= 0.40f, "Trait " + t + " spread too narrow: " + (maxTrait[t] - minTrait[t]));

            // Check signature leaders match the five on-track archetypes.
            Assert(RivalProfiles.For("layla").Aggression == maxTrait[0], "Layla should lead Aggression");
            Assert(RivalProfiles.For("nuri").CornerMargin == maxTrait[1], "Nuri should lead CornerMargin");
            Assert(RivalProfiles.For("sami").DriftLove == maxTrait[2], "Sami should lead DriftLove");
            Assert(RivalProfiles.For("huda").BoostLate == maxTrait[3], "Huda should lead BoostLate");
            Assert(RivalProfiles.For("huda").PowerUpPatience == maxTrait[4], "Huda should lead PowerUpPatience");
            Assert(RivalProfiles.For("nuri").Consistency == maxTrait[5], "Nuri should lead Consistency");
            Assert(RivalProfiles.For("adam").StartReaction == maxTrait[6], "Adam should lead StartReaction");
        }

        static void CheckRivalsGridOrder()
        {
            for (int p = 0; p < RiderCatalog.All.Length; p++)
            {
                string playerId = RiderCatalog.All[p].Id;
                IReadOnlyList<string> grid = RivalProfiles.Grid(playerId);
                Assert(grid.Count == 4, "Grid must return 4 rivals for " + playerId);

                var seen = new HashSet<string>();
                int expectedSlot = 0;
                for (int r = 0; r < RiderCatalog.All.Length; r++)
                {
                    if (r == p) continue;
                    string expectedId = RiderCatalog.All[r].Id;
                    Assert(grid[expectedSlot] == expectedId, "Grid order mismatch for player " + playerId);
                    Assert(grid[expectedSlot] != playerId, "Grid must not include player " + playerId);
                    Assert(seen.Add(grid[expectedSlot]), "Duplicate rival in grid for " + playerId);
                    expectedSlot++;
                }
            }
        }

        static void CheckRivalsDuelsAndPersistence()
        {
            RivalProfiles.ClearCurrentPrefixKeys();
            SetWalletPoints(100);

            for (int p = 0; p < RiderCatalog.All.Length; p++)
            {
                string playerId = RiderCatalog.All[p].Id;
                for (int lvl = 0; lvl < Levels.All.Length; lvl++)
                {
                    string d1 = RivalProfiles.DuelRival(lvl, playerId);
                    string d2 = RivalProfiles.DuelRival(lvl, playerId);
                    Assert(d1 == d2, "DuelRival must be fixed for level " + lvl);
                    Assert(!string.Equals(d1, playerId, StringComparison.OrdinalIgnoreCase),
                        "DuelRival must never equal player " + playerId);
                }
            }

            int paidWin = RivalProfiles.RecordDuel("sami", true);
            Assert(paidWin == 40, "Winning a duel must pay 40 points");
            Assert(Wallet.Points == 140, "Wallet should increase by 40 after duel win");
            Assert(RivalProfiles.DuelsWon("sami") == 1 && RivalProfiles.DuelsLost("sami") == 0, "Duel win count wrong");

            int paidLoss = RivalProfiles.RecordDuel("sami", false);
            Assert(paidLoss == 0, "Losing a duel must pay 0 points");
            Assert(Wallet.Points == 140, "Wallet must not change on duel loss");
            Assert(RivalProfiles.DuelsWon("sami") == 1 && RivalProfiles.DuelsLost("sami") == 1, "Duel loss count wrong");

            RivalProfiles.ReloadFromPrefs();
            Assert(RivalProfiles.DuelsWon("sami") == 1 && RivalProfiles.DuelsLost("sami") == 1,
                "Duel counts must persist across reload");
        }

        // ---- 4. DailyChallenge checks ---------------------------------------------------
        static WaypointTrack Loop(int count, float radius, Func<int, Vector3> bend)
        {
            var track = new GameObject("Route").AddComponent<WaypointTrack>();
            for (int i = 0; i < count; i++)
            {
                float a = i * 2f * Mathf.PI / count;
                track.Points.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius) + bend(i));
            }
            track.Rebuild();
            return track;
        }

        static void CheckGhostRoute()
        {
            WaypointTrack saved = Loop(240, 150f, i => Vector3.zero);
            var others = new Dictionary<string, WaypointTrack>
            {
                { "the same course", Loop(240, 150f, i => Vector3.zero) },
                { "rounded by another processor", Loop(240, 150f, i => new Vector3(0.002f * (i % 3 - 1), 0f, 0.002f)) },
                { "a new bend", Loop(240, 150f, i => i > 100 && i < 140 ? new Vector3(12f, 0f, 0f) : Vector3.zero) },
                { "a bridge", Loop(240, 150f, i => i > 60 && i < 90 ? new Vector3(0f, 6f, 0f) : Vector3.zero) },
                { "longer", Loop(240, 155f, i => Vector3.zero) },
                { "mirrored", Loop(240, 150f, i => new Vector3(0f, 0f, -2f * 150f * Mathf.Sin(i * 2f * Mathf.PI / 240))) },
            };
            try
            {
                var file = new System.IO.MemoryStream();
                GhostLap.WriteRoute(new System.IO.BinaryWriter(file), saved);
                int n = 0;
                foreach (KeyValuePair<string, WaypointTrack> other in others)
                {
                    file.Position = 0;
                    bool same = GhostLap.SameRoute(new System.IO.BinaryReader(file), other.Value);
                    if (same != n < 2) throw new Exception(other.Key + ": ghost " + (same ? "kept" : "dropped"));
                    if (file.Position != file.Length) throw new Exception("route not read to its end");
                    n++;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(saved.gameObject);
                foreach (WaypointTrack track in others.Values) UnityEngine.Object.DestroyImmediate(track.gameObject);
            }
        }

        static void CheckDailyDeterminismAnd60Days()
        {
            DailyChallenge.ClearCurrentPrefixKeys();
            SetUnlockedHighest(Levels.All.Length - 1);

            DateTime startDate = new DateTime(2026, 4, 1, 10, 0, 0);
            DailyChallenge.SetTestNow(startDate);
            DailyChallengeInfo first = DailyChallenge.Today;

            DailyChallenge.ReloadFromPrefs();
            DailyChallengeInfo second = DailyChallenge.Today;
            Assert(first.DateKey == second.DateKey &&
                   first.LevelIndex == second.LevelIndex &&
                   first.Goal == second.Goal &&
                   first.TargetInt == second.TargetInt &&
                   Mathf.Abs(first.TargetTime - second.TargetTime) < 0.001f &&
                   first.FastRivalId == second.FastRivalId &&
                   first.CardText == second.CardText,
                   "DailyChallenge must be identical for the same date");

            // Verify fresh device (no saved pick) gets the exact same challenge on the same date.
            DailyChallenge.ClearCurrentPrefixKeys();
            DailyChallengeInfo freshPhone = DailyChallenge.Today;
            Assert(first.LevelIndex == freshPhone.LevelIndex &&
                   first.Goal == freshPhone.Goal &&
                   first.TargetInt == freshPhone.TargetInt &&
                   first.CardText == freshPhone.CardText,
                   "Two phones on the same date must generate the same challenge");

            var levelsSeen = new HashSet<int>();
            var goalsSeen = new HashSet<DailyGoalKind>();
            var textsSeen = new HashSet<string>();

            for (int d = 0; d < 60; d++)
            {
                DailyChallenge.SetTestNow(startDate.AddDays(d));
                DailyChallengeInfo info = DailyChallenge.Today;
                Assert(!string.IsNullOrEmpty(info.CardText), "CardText empty on day " + d);
                Assert(info.CardText.Length <= DailyChallenge.MaxCardTextLength,
                    "CardText exceeds 60 chars (" + info.CardText.Length + "): " + info.CardText);
                levelsSeen.Add(info.LevelIndex);
                goalsSeen.Add(info.Goal);
                textsSeen.Add(info.CardText);
            }

            Assert(levelsSeen.Count >= 10, "Expected varied levels over 60 days, got " + levelsSeen.Count);
            Assert(goalsSeen.Count >= 5, "Expected varied goal kinds over 60 days, got " + goalsSeen.Count);
            Assert(textsSeen.Count >= 30, "Expected varied challenges over 60 days, got " + textsSeen.Count);
        }

        static void CheckDailySameDayStability()
        {
            DailyChallenge.ClearCurrentPrefixKeys();
            SetUnlockedHighest(2); // only levels 0, 1, 2 unlocked
            DailyChallenge.SetTestNow(new DateTime(2026, 7, 19, 9, 0, 0));

            DailyChallengeInfo morning = DailyChallenge.Today;
            Assert(morning.LevelIndex >= 0 && morning.LevelIndex <= 2,
                "Daily level must come from unlocked levels 0..2, got " + morning.LevelIndex);

            // Unlock many new levels later the same day and simulate app restart.
            SetUnlockedHighest(25);
            DailyChallenge.ReloadFromPrefs();
            DailyChallengeInfo evening = DailyChallenge.Today;

            Assert(evening.LevelIndex == morning.LevelIndex,
                "Daily level changed mid-day from " + morning.LevelIndex + " to " + evening.LevelIndex);
            Assert(evening.Goal == morning.Goal && evening.CardText == morning.CardText,
                "Daily challenge changed mid-day after unlocking new levels");
        }

        static void CheckDailyGoalsReachable()
        {
            DailyChallenge.ClearCurrentPrefixKeys();
            SetUnlockedHighest(Levels.All.Length - 1);
            DateTime startDate = new DateTime(2026, 1, 1, 12, 0, 0);

            for (int d = 0; d < 60; d++)
            {
                DailyChallenge.SetTestNow(startDate.AddDays(d));
                DailyChallengeInfo c = DailyChallenge.Today;
                Assert(c.LevelIndex >= 0 && c.LevelIndex < Levels.All.Length, "Invalid daily level index");
                LevelGoal lg = LevelGoals.For(c.LevelIndex);

                switch (c.Goal)
                {
                    case DailyGoalKind.TopTwoNoPowerUps:
                        Assert(c.TargetInt == 2, "TopTwoNoPowerUps TargetInt must be 2");
                        break;
                    case DailyGoalKind.CollectCoins:
                        Assert(c.TargetInt >= 6 && c.TargetInt <= 18,
                            "CollectCoins target out of reachable range: " + c.TargetInt);
                        break;
                    case DailyGoalKind.ReachStuntScore:
                        Assert(c.TargetInt >= 500 && c.TargetInt <= lg.TargetStunts,
                            "ReachStuntScore " + c.TargetInt + " exceeds LevelGoals " + lg.TargetStunts);
                        break;
                    case DailyGoalKind.NoRespawn:
                        Assert(c.TargetInt == 0, "NoRespawn TargetInt must be 0");
                        break;
                    case DailyGoalKind.BeatTargetTime:
                        Assert(c.TargetTime >= lg.TargetTime && c.TargetTime <= lg.TargetTime * 1.15f,
                            "BeatTargetTime " + c.TargetTime + " out of range vs LevelGoals " + lg.TargetTime);
                        break;
                    case DailyGoalKind.WinWithFastRival:
                        Assert(RivalProfiles.TryFind(c.FastRivalId, out _), "FastRivalId invalid: " + c.FastRivalId);
                        Assert(!string.Equals(c.FastRivalId, RiderCatalog.Selected, StringComparison.OrdinalIgnoreCase),
                            "FastRivalId must not equal selected player");
                        Assert(c.RivalSpeedBoost > 1f && c.RivalSpeedBoost <= 1.15f,
                            "RivalSpeedBoost out of range: " + c.RivalSpeedBoost);
                        break;
                }
            }
        }

        static void CheckDailyEvaluateAllSixGoals()
        {
            SetUnlockedHighest(Levels.All.Length - 1);
            var verified = new HashSet<DailyGoalKind>();
            DateTime cursor = new DateTime(2026, 2, 1, 14, 0, 0);

            for (int d = 0; d < 90 && verified.Count < 6; d++)
            {
                DailyChallenge.ClearCurrentPrefixKeys();
                DailyChallenge.SetTestNow(cursor.AddDays(d));
                DailyChallengeInfo c = DailyChallenge.Today;
                if (verified.Contains(c.Goal)) continue;

                SetWalletPoints(0);

                // Wrong level must fail.
                DailyResult wrongLvl = MakePassingResult(c);
                wrongLvl.LevelIndex = (c.LevelIndex + 1) % Levels.All.Length;
                DailyEvaluation wrongEval = DailyChallenge.Evaluate(in wrongLvl);
                Assert(!wrongEval.MatchesLevel && !wrongEval.GoalMet && !wrongEval.NewlyClaimed,
                    "Wrong level must not match for " + c.Goal);

                // Failing condition on right level must fail.
                DailyResult failing = MakeFailingResult(c);
                DailyEvaluation failEval = DailyChallenge.Evaluate(in failing);
                Assert(failEval.MatchesLevel && !failEval.GoalMet && !failEval.NewlyClaimed,
                    "Failing result must not pass for " + c.Goal);
                Assert(Wallet.Points == 0, "Wallet must stay 0 on failed daily");

                // Passing condition must succeed and pay 150.
                DailyResult passing = MakePassingResult(c);
                DailyEvaluation passEval = DailyChallenge.Evaluate(in passing);
                Assert(passEval.MatchesLevel && passEval.GoalMet && passEval.NewlyClaimed,
                    "Passing result must succeed for " + c.Goal);
                Assert(passEval.RewardPoints == 150 && Wallet.Points == 150,
                    "First-day daily reward must be 150 for " + c.Goal);

                verified.Add(c.Goal);
            }

            Assert(verified.Count == 6, "Did not encounter all 6 DailyGoalKind values, found " + verified.Count);
        }

        static void CheckDailyStreakAndRewards()
        {
            DailyChallenge.ClearCurrentPrefixKeys();
            SetUnlockedHighest(Levels.All.Length - 1);
            SetWalletPoints(0);

            // Cross a month/year boundary (2026-12-28 .. 2027-01-05) to test calendar math too.
            DateTime day0 = new DateTime(2026, 12, 28, 11, 0, 0);
            int[] expectedRewards = { 150, 175, 200, 225, 250, 275, 300, 325, 325 };
            int runningWallet = 0;

            for (int i = 0; i < expectedRewards.Length; i++)
            {
                DailyChallenge.SetTestNow(day0.AddDays(i));
                Assert(!DailyChallenge.Claimed, "Day " + i + " should start unclaimed");
                Assert(DailyChallenge.Streak == i, "Entering streak on day " + i + " expected " + i + " got " + DailyChallenge.Streak);

                DailyChallengeInfo info = DailyChallenge.Today;
                Assert(info.RewardPoints == expectedRewards[i],
                    "Card reward on day " + i + " expected " + expectedRewards[i] + " got " + info.RewardPoints);

                DailyResult pass = MakePassingResult(info);
                DailyEvaluation ev = DailyChallenge.Evaluate(in pass);
                Assert(ev.NewlyClaimed && ev.RewardPoints == expectedRewards[i],
                    "Paid reward on day " + i + " expected " + expectedRewards[i] + " got " + ev.RewardPoints);
                runningWallet += expectedRewards[i];
                Assert(Wallet.Points == runningWallet, "Wallet mismatch on streak day " + i);
                Assert(DailyChallenge.Claimed && DailyChallenge.Streak == i + 1, "Post-claim state wrong on day " + i);
            }

            // Skip one day -> streak resets to 0 and next reward resets to 150.
            DailyChallenge.SetTestNow(day0.AddDays(expectedRewards.Length + 1));
            Assert(!DailyChallenge.Claimed, "After skipped day should be unclaimed");
            Assert(DailyChallenge.Streak == 0, "Skipped day must reset streak to 0");
            DailyChallengeInfo afterSkip = DailyChallenge.Today;
            Assert(afterSkip.RewardPoints == 150, "Reward after streak break must reset to 150");
        }

        static void CheckDailyBackwardsClock()
        {
            DailyChallenge.ClearCurrentPrefixKeys();
            SetUnlockedHighest(Levels.All.Length - 1);
            SetWalletPoints(0);

            DateTime day10 = new DateTime(2026, 8, 10, 15, 0, 0);
            DailyChallenge.SetTestNow(day10);
            DailyResult pass10 = MakePassingResult(DailyChallenge.Today);
            DailyEvaluation e1 = DailyChallenge.Evaluate(in pass10);
            Assert(e1.NewlyClaimed && e1.RewardPoints == 150 && Wallet.Points == 150, "Initial claim must pay 150");

            // Same day repeat must not pay.
            DailyEvaluation eRepeat = DailyChallenge.Evaluate(in pass10);
            Assert(!eRepeat.NewlyClaimed && eRepeat.AlreadyClaimed && eRepeat.RewardPoints == 0 && Wallet.Points == 150,
                "Repeat claim on same day must not pay");

            // Move clock backwards 1 day -> must not pay!
            DailyChallenge.SetTestNow(day10.AddDays(-1));
            Assert(DailyChallenge.Claimed, "Backwards date must report Claimed == true");
            DailyResult pass9 = MakePassingResult(DailyChallenge.Today);
            DailyEvaluation eBack1 = DailyChallenge.Evaluate(in pass9);
            Assert(!eBack1.NewlyClaimed && eBack1.RewardPoints == 0 && Wallet.Points == 150,
                "Backwards clock (-1 day) must never pay");

            // Move clock backwards 30 days and reload from PlayerPrefs -> still must not pay!
            DailyChallenge.SetTestNow(day10.AddDays(-30));
            DailyChallenge.ReloadFromPrefs();
            DailyResult passOld = MakePassingResult(DailyChallenge.Today);
            DailyEvaluation eBack30 = DailyChallenge.Evaluate(in passOld);
            Assert(!eBack30.NewlyClaimed && eBack30.RewardPoints == 0 && Wallet.Points == 150,
                "Backwards clock (-30 days after reload) must never pay");

            // Return clock back to day 10 -> still must not pay twice!
            DailyChallenge.SetTestNow(day10);
            DailyEvaluation eReturn = DailyChallenge.Evaluate(in pass10);
            Assert(!eReturn.NewlyClaimed && eReturn.RewardPoints == 0 && Wallet.Points == 150,
                "Returning to already-claimed day must never pay twice");

            // Advance to day 11 -> legitimate next day pays with streak bonus (175).
            DailyChallenge.SetTestNow(day10.AddDays(1));
            Assert(!DailyChallenge.Claimed, "Day 11 must be unclaimed");
            DailyResult pass11 = MakePassingResult(DailyChallenge.Today);
            DailyEvaluation eNext = DailyChallenge.Evaluate(in pass11);
            Assert(eNext.NewlyClaimed && eNext.RewardPoints == 175 && Wallet.Points == 325,
                "Legitimate next day must pay 175");
        }

        static void CheckDailyTimeUntilNext()
        {
            DailyChallenge.SetTestNow(new DateTime(2026, 12, 23, 23, 30, 0));
            TimeSpan rem = DailyChallenge.TimeUntilNext;
            Assert(rem.TotalMinutes >= 29.9 && rem.TotalMinutes <= 30.1,
                "Expected ~30 min until midnight, got " + rem.TotalMinutes);
        }

        static DailyResult MakePassingResult(DailyChallengeInfo c)
        {
            return new DailyResult
            {
                LevelIndex = c.LevelIndex,
                Finished = true,
                Position = 1,
                FinishTime = c.TargetTime > 0f ? c.TargetTime - 1f : 45f,
                CoinsCollected = Mathf.Max(20, c.TargetInt + 2),
                StuntScore = Mathf.Max(6500, c.TargetInt + 500),
                PowerUpsUsed = 0,
                Respawns = 0
            };
        }

        static DailyResult MakeFailingResult(DailyChallengeInfo c)
        {
            DailyResult r = MakePassingResult(c);
            switch (c.Goal)
            {
                case DailyGoalKind.TopTwoNoPowerUps:
                    r.PowerUpsUsed = 1;
                    break;
                case DailyGoalKind.CollectCoins:
                    r.CoinsCollected = Mathf.Max(0, c.TargetInt - 1);
                    break;
                case DailyGoalKind.ReachStuntScore:
                    r.StuntScore = Mathf.Max(0, c.TargetInt - 100);
                    break;
                case DailyGoalKind.NoRespawn:
                    r.Respawns = 1;
                    break;
                case DailyGoalKind.BeatTargetTime:
                    r.FinishTime = c.TargetTime + 5f;
                    break;
                case DailyGoalKind.WinWithFastRival:
                    r.Position = 2;
                    break;
            }
            return r;
        }
    }
}
