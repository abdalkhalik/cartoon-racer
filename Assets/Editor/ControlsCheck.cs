using System;
using System.Collections.Generic;
using System.Globalization;
using CartoonRacer;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Headless batch-mode and menu verification suite for the controls pipeline:
    /// ControlMap formulas, ControlSettings memory round-trip, TiltSteer formula, bike lean on
    /// ground and in the air, boat wave jumps with lean, and tank manual aim plus kept shots.
    /// Prints one CONTROLSCHECK PASS/FAIL line per check with measured values and exits 1 on failure.
    /// </summary>
    public static class ControlsCheck
    {
        const float FixedDt = 0.02f;

        static int _passed;
        static int _failed;

        [MenuItem("Tools/Cartoon Racer/Run Controls Check")]
        public static void Run()
        {
            _passed = 0;
            _failed = 0;

            SimulationMode prevSim = Physics.simulationMode;
            float? prevAssist = PhysicsSettings.AssistOverride;
            bool prevMemoryOnly = ControlSettings.MemoryOnly;
            float? prevWaterClock = WaterSurface.ManualClock;

            Physics.simulationMode = SimulationMode.Script;
            ControlSettings.MemoryOnly = true;

            try
            {
                RunCheck("controlmap_steer", CheckControlMapSteer);
                RunCheck("controlmap_lean", CheckControlMapLean);
                RunCheck("controlmap_climb", CheckControlMapClimb);
                RunCheck("controlmap_pedals", CheckControlMapPedals);
                RunCheck("controlmap_tank", CheckControlMapTank);
                RunCheck("controlmap_merge", CheckControlMapMerge);
                RunCheck("settings_memory_roundtrip", CheckSettingsRoundTrip);
                RunCheck("tilt_formula", CheckTiltFormula);
                RunCheck("bike_ground_lean", CheckBikeGroundLean);
                RunCheck("bike_air_lean", CheckBikeAirLean);
                RunCheck("boat_water_jumps", CheckBoatWaterJumps);
                RunCheck("tank_aim_and_kept_shot", CheckTankAimAndKeptShot);
                RunCheck("tank_aim_let_go", CheckTankAimLetGo);
                RunCheck("bike_lands_nose_up", CheckBikeLandsNoseUp);
                RunCheck("rescue_is_calm", CheckRescueIsCalm);
            }
            finally
            {
                Haptics.ResetCountersForTest();
                ControlSettings.MemoryOnly = prevMemoryOnly;
                ControlSettings.ResetLoadedFlagForTest();
                PhysicsSettings.AssistOverride = prevAssist;
                WaterSurface.ClearTrackField();
                WaterWakeMarks.ClearWakeField();
                WaterSurface.ManualClock = prevWaterClock;
                Physics.simulationMode = prevSim;
            }

            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "CONTROLSCHECK SUMMARY passed={0} failed={1}", _passed, _failed));

            if (Application.isBatchMode)
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        static void RunCheck(string name, Func<string> body)
        {
            try
            {
                string detail = body();
                _passed++;
                Debug.Log("CONTROLSCHECK PASS " + name + " | " + detail);
            }
            catch (Exception e)
            {
                _failed++;
                Debug.LogError("CONTROLSCHECK FAIL " + name + " | " + e.Message + "\n" + e.StackTrace);
            }
        }

        static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        static void AssertApprox(float actual, float expected, float eps, string label)
        {
            if (Mathf.Abs(actual - expected) > eps)
            {
                throw new Exception(string.Format(CultureInfo.InvariantCulture,
                    "{0} expected {1:F4} got {2:F4}", label, expected, actual));
            }
        }

        // ---- 1. ControlMap checks -------------------------------------------------------
        static string CheckControlMapSteer()
        {
            float s0 = ControlMap.Steer(0f, 0.5f);
            float sDead = ControlMap.Steer(0.04f, 0.5f);
            float sSmall = ControlMap.Steer(0.20f, 0.5f);
            float sHalf = ControlMap.Steer(0.50f, 0.5f);
            float sFull = ControlMap.Steer(1.00f, 0.5f);
            float sFullSoft = ControlMap.Steer(1.00f, 0.0f);
            float sFullSharp = ControlMap.Steer(1.00f, 1.0f);

            AssertApprox(s0, 0f, 1e-5f, "steer(0)");
            AssertApprox(sDead, 0f, 1e-5f, "steer(0.04)");
            Assert(sSmall > 0f && sSmall < sHalf, "steer small must lie between 0 and half");
            Assert(sHalf > 0.30f && sHalf < 0.50f, "steer half out of expected curve range");
            AssertApprox(sFull, 1f, 1e-5f, "steer(1, 0.5)");
            AssertApprox(sFullSoft, 0.92f, 1e-4f, "steer(1, 0)");
            AssertApprox(sFullSharp, 1f, 1e-5f, "steer(1, 1)");
            Assert(ControlMap.Steer(0.5f, 1f) > ControlMap.Steer(0.5f, 0f), "sharp steering must exceed soft");

            float[] xs = { 0f, 0.04f, 0.20f, 0.50f, 1.00f };
            float[] ss = { 0f, 0.5f, 1f };
            for (int si = 0; si < ss.Length; si++)
            {
                for (int xi = 0; xi < xs.Length; xi++)
                {
                    float pos = ControlMap.Steer(xs[xi], ss[si]);
                    float neg = ControlMap.Steer(-xs[xi], ss[si]);
                    AssertApprox(neg, -pos, 1e-6f, "steer symmetry");
                }
            }

            return string.Format(CultureInfo.InvariantCulture,
                "0={0:F3} small={1:F3} half={2:F3} full={3:F3} softFull={4:F3}",
                s0, sSmall, sHalf, sFull, sFullSoft);
        }

        static string CheckControlMapLean()
        {
            float l0 = ControlMap.Lean(0f);
            float lDead = ControlMap.Lean(-0.33f);
            float lSmall = ControlMap.Lean(-0.45f);
            float lHalf = ControlMap.Lean(-0.63f);
            float lFull = ControlMap.Lean(-1.00f);

            AssertApprox(l0, 0f, 1e-5f, "lean(0)");
            AssertApprox(lDead, 0f, 1e-5f, "lean(-0.33)");
            Assert(lSmall > 0f && lSmall < lHalf, "lean small must lie between 0 and half");
            AssertApprox(lHalf, 0.5f, 1e-4f, "lean(-0.63)");
            AssertApprox(lFull, 1f, 1e-5f, "lean(-1)");
            AssertApprox(ControlMap.Lean(-0.92f), 1f, 1e-5f, "lean(-0.92)");

            float[] ys = { 0f, 0.33f, 0.45f, 0.63f, 0.92f, 1f };
            for (int i = 0; i < ys.Length; i++)
                AssertApprox(ControlMap.Lean(ys[i]), -ControlMap.Lean(-ys[i]), 1e-6f, "lean symmetry");

            return string.Format(CultureInfo.InvariantCulture,
                "0={0:F3} small={1:F3} half={2:F3} full={3:F3}",
                l0, lSmall, lHalf, lFull);
        }

        static string CheckControlMapClimb()
        {
            float c0 = ControlMap.Climb(0f, false);
            float cDead = ControlMap.Climb(0.09f, false);
            float cSmall = ControlMap.Climb(0.25f, false);
            float cHalf = ControlMap.Climb(0.55f, false);
            float cFull = ControlMap.Climb(1.00f, false);

            AssertApprox(c0, 0f, 1e-5f, "climb(0)");
            AssertApprox(cDead, 0f, 1e-5f, "climb(0.09)");
            Assert(cSmall > 0f && cSmall < cHalf, "climb small must lie between 0 and half");
            AssertApprox(cHalf, 0.4125f, 1e-4f, "climb(0.55)");
            AssertApprox(cFull, 1f, 1e-5f, "climb(1)");

            float[] ys = { 0f, 0.09f, 0.25f, 0.55f, 1f };
            for (int i = 0; i < ys.Length; i++)
            {
                float push = ControlMap.Climb(ys[i], false);
                float pushNeg = ControlMap.Climb(-ys[i], false);
                float pull = ControlMap.Climb(ys[i], true);
                AssertApprox(pushNeg, -push, 1e-6f, "climb symmetry");
                AssertApprox(pull, -push, 1e-6f, "climb PullToClimb inversion");
            }

            return string.Format(CultureInfo.InvariantCulture,
                "0={0:F3} small={1:F3} half={2:F3} full={3:F3}",
                c0, cSmall, cHalf, cFull);
        }

        static string CheckControlMapPedals()
        {
            AssertApprox(ControlMap.Pedals(false, false, false), 0f, 1e-5f, "pedals(0,0,0)");
            AssertApprox(ControlMap.Pedals(true, false, false), 1f, 1e-5f, "pedals(1,0,0)");
            AssertApprox(ControlMap.Pedals(false, true, false), 1f, 1e-5f, "pedals(0,1,0)");
            AssertApprox(ControlMap.Pedals(true, true, false), 1f, 1e-5f, "pedals(1,1,0)");
            AssertApprox(ControlMap.Pedals(false, false, true), -1f, 1e-5f, "pedals(0,0,1)");
            AssertApprox(ControlMap.Pedals(true, false, true), -1f, 1e-5f, "pedals(1,0,1)");
            AssertApprox(ControlMap.Pedals(false, true, true), -1f, 1e-5f, "pedals(0,1,1)");
            AssertApprox(ControlMap.Pedals(true, true, true), -1f, 1e-5f, "pedals(1,1,1)");
            return "all 8 states exact";
        }

        static string CheckControlMapTank()
        {
            bool rev = false;
            float t0, s0, tSmall, sSmall, tHalf, sHalf, tFull, sFull;

            ControlMap.Tank(Vector2.zero, 0f, ref rev, out t0, out s0);
            Assert(!rev && t0 == 0f && s0 == 0f, "tank(0) must be zero");

            ControlMap.Tank(new Vector2(0f, 0.13f), 0f, ref rev, out t0, out s0);
            Assert(!rev && t0 == 0f && s0 == 0f, "tank inside deadzone must be zero");

            ControlMap.Tank(new Vector2(0f, 0.30f), 0f, ref rev, out tSmall, out sSmall);
            ControlMap.Tank(new Vector2(0f, 0.57f), 0f, ref rev, out tHalf, out sHalf);
            ControlMap.Tank(new Vector2(0f, 1.00f), 0f, ref rev, out tFull, out sFull);
            Assert(tSmall > 0f && tSmall < tHalf && tHalf < tFull, "tank forward throttle must increase");
            AssertApprox(tFull, 1f, 1e-5f, "tank full forward throttle");
            AssertApprox(sFull, 0f, 1e-5f, "tank straight forward steer");

            // Forward symmetry (45 deg right vs 45 deg left)
            bool revR = false, revL = false;
            float tr, sr, tl, sl;
            ControlMap.Tank(new Vector2(0.7f, 0.7f), 5f, ref revR, out tr, out sr);
            ControlMap.Tank(new Vector2(-0.7f, 0.7f), 5f, ref revL, out tl, out sl);
            Assert(!revR && !revL, "45 deg must stay forward");
            AssertApprox(tr, tl, 1e-5f, "tank forward throttle symmetry");
            AssertApprox(sr, -sl, 1e-5f, "tank forward steer symmetry");
            Assert(sr > 0.7f, "tank 45 deg right must steer right");

            // Reverse hysteresis: enters > 118, holds at 112, exits < 106
            bool hyst = false;
            float th, sh;
            Vector2 v125 = new Vector2(Mathf.Sin(125f * Mathf.Deg2Rad), Mathf.Cos(125f * Mathf.Deg2Rad));
            Vector2 v112 = new Vector2(Mathf.Sin(112f * Mathf.Deg2Rad), Mathf.Cos(112f * Mathf.Deg2Rad));
            Vector2 v100 = new Vector2(Mathf.Sin(100f * Mathf.Deg2Rad), Mathf.Cos(100f * Mathf.Deg2Rad));

            ControlMap.Tank(v125, 0f, ref hyst, out th, out sh);
            Assert(hyst && th < -0.9f, "125 deg must enter reverse");

            ControlMap.Tank(v112, 0f, ref hyst, out th, out sh);
            Assert(hyst && th < -0.9f, "112 deg must stay in reverse");

            ControlMap.Tank(v100, 0f, ref hyst, out th, out sh);
            Assert(!hyst && th > 0.35f, "100 deg must exit reverse");

            // Backward steer scaling: 35% when speed > -0.6, 100% when rolling back faster than 0.6 m/s
            bool revSlow = true, revFast = true, revFastLeft = true;
            float tSlow, sSlow, tFast, sFast, tFastL, sFastL;
            Vector2 vBackR = new Vector2(Mathf.Sin(150f * Mathf.Deg2Rad), Mathf.Cos(150f * Mathf.Deg2Rad));
            Vector2 vBackL = new Vector2(-vBackR.x, vBackR.y);
            ControlMap.Tank(vBackR, -0.2f, ref revSlow, out tSlow, out sSlow);
            ControlMap.Tank(vBackR, -1.5f, ref revFast, out tFast, out sFast);
            ControlMap.Tank(vBackL, -1.5f, ref revFastLeft, out tFastL, out sFastL);
            AssertApprox(sSlow, sFast * 0.35f, 1e-4f, "reverse slow steer must be 35%");
            AssertApprox(tFast, tFastL, 1e-5f, "reverse throttle symmetry");
            AssertApprox(sFast, -sFastL, 1e-5f, "reverse steer symmetry");

            return string.Format(CultureInfo.InvariantCulture,
                "fwd=({0:F2},{1:F2},{2:F2}) diagSteer={3:F2} revSteerSlow={4:F2} revSteerFast={5:F2}",
                tSmall, tHalf, tFull, sr, sSlow, sFast);
        }

        static string CheckControlMapMerge()
        {
            var a = new DriverIntent
            {
                Steer = 0.3f,
                Throttle = 1f,
                Lean = -0.2f,
                UseLean = false,
                Handbrake = false,
                Boost = true
            };
            var b = new DriverIntent
            {
                Steer = -0.7f,
                Throttle = -0.5f,
                Lean = 0.8f,
                UseLean = true,
                Handbrake = true,
                UsePower = true,
                HasAim = true,
                AimAngle = 45f
            };

            ControlMap.Merge(ref a, in b);
            AssertApprox(a.Steer, -0.7f, 1e-5f, "merge steer strongest");
            AssertApprox(a.Throttle, -0.5f, 1e-5f, "merge brake wins over gas");
            AssertApprox(a.Lean, 0.8f, 1e-5f, "merge lean strongest");
            Assert(a.UseLean && a.Handbrake && a.Boost && a.UsePower && a.HasAim, "merge buttons OR");
            AssertApprox(a.AimAngle, 45f, 1e-5f, "merge aim angle");

            // Non-braking throttle picks highest
            var c = new DriverIntent { Throttle = 0.2f };
            var d = new DriverIntent { Throttle = 0.9f };
            ControlMap.Merge(ref c, in d);
            AssertApprox(c.Throttle, 0.9f, 1e-5f, "merge gas highest wins");

            return string.Format(CultureInfo.InvariantCulture,
                "steer={0:F2} throttle={1:F2} lean={2:F2} gasMax={3:F2}",
                a.Steer, a.Throttle, a.Lean, c.Throttle);
        }

        // ---- 2. Settings round-trip in memory -------------------------------------------
        static string CheckSettingsRoundTrip()
        {
            ControlSettings.MemoryOnly = true;
            ControlSettings.ResetLoadedFlagForTest();

            Assert(ControlSettings.Scheme == ControlScheme.Stick, "default Scheme must be Stick");
            Assert(ControlSettings.AutoGas, "default AutoGas must be true");
            Assert(!ControlSettings.LeftHanded, "default LeftHanded must be false");
            Assert(ControlSettings.Vibration, "default Vibration must be true");
            Assert(!ControlSettings.PullToClimb, "default PullToClimb must be false");
            AssertApprox(ControlSettings.ButtonSize, 0.5f, 1e-5f, "default ButtonSize");
            AssertApprox(ControlSettings.Steering, 0.5f, 1e-5f, "default Steering");
            AssertApprox(ControlSettings.ButtonScale, 1.0f, 1e-5f, "default ButtonScale");
            Assert(!ControlSettings.HasOwnLayout, "default HasOwnLayout must be false");

            int changeEvents = 0;
            Action onChanged = () => changeEvents++;
            ControlSettings.Changed += onChanged;
            try
            {
                // Setting same value must not raise Changed.
                ControlSettings.Scheme = ControlScheme.Stick;
                ControlSettings.AutoGas = true;
                ControlSettings.ButtonSize = 0.5f;
                Assert(changeEvents == 0, "no-op setters must not fire Changed, got " + changeEvents);

                // ButtonScale two linear segments: 0 -> 0.80, 0.5 -> 1.00, 1 -> 1.25.
                ControlSettings.ButtonSize = 0f;
                AssertApprox(ControlSettings.ButtonScale, 0.80f, 1e-4f, "ButtonScale(0)");
                ControlSettings.ButtonSize = 0.25f;
                AssertApprox(ControlSettings.ButtonScale, 0.90f, 1e-4f, "ButtonScale(0.25)");
                ControlSettings.ButtonSize = 0.5f;
                AssertApprox(ControlSettings.ButtonScale, 1.00f, 1e-4f, "ButtonScale(0.5)");
                ControlSettings.ButtonSize = 0.75f;
                AssertApprox(ControlSettings.ButtonScale, 1.125f, 1e-4f, "ButtonScale(0.75)");
                ControlSettings.ButtonSize = 1f;
                AssertApprox(ControlSettings.ButtonScale, 1.25f, 1e-4f, "ButtonScale(1)");
                Assert(changeEvents == 5, "expected 5 Changed calls, got " + changeEvents);

                // Layout serialize & parse round-trip.
                ControlSettings.SetOffset("Main", new Vector2(12f, -8f));
                ControlSettings.SetOffset("Brake", new Vector2(0f, 30f));
                Assert(ControlSettings.HasOwnLayout, "HasOwnLayout must be true after SetOffset");
                string encoded = ControlSettings.SerializeLayout();
                ControlSettings.ResetLayout();
                Assert(!ControlSettings.HasOwnLayout, "HasOwnLayout must be false after ResetLayout");
                Assert(ControlSettings.GetOffset("Main") == Vector2.zero, "offset must reset to zero");

                ControlSettings.ParseLayout(encoded);
                Assert(ControlSettings.HasOwnLayout, "HasOwnLayout must be true after ParseLayout");
                AssertApprox(ControlSettings.GetOffset("Main").x, 12f, 0.05f, "Main.x roundtrip");
                AssertApprox(ControlSettings.GetOffset("Main").y, -8f, 0.05f, "Main.y roundtrip");
                AssertApprox(ControlSettings.GetOffset("Brake").x, 0f, 0.05f, "Brake.x roundtrip");
                AssertApprox(ControlSettings.GetOffset("Brake").y, 30f, 0.05f, "Brake.y roundtrip");

                // -ctl command-line parser round-trip.
                ControlSettings.ApplyCtlWords("tilt,manual,left,nobuzz,pull,size=0.8,steer=0.3");
                Assert(ControlSettings.Scheme == ControlScheme.Tilt, "-ctl tilt failed");
                Assert(!ControlSettings.AutoGas, "-ctl manual failed");
                Assert(ControlSettings.LeftHanded, "-ctl left failed");
                Assert(!ControlSettings.Vibration, "-ctl nobuzz failed");
                Assert(ControlSettings.PullToClimb, "-ctl pull failed");
                AssertApprox(ControlSettings.ButtonSize, 0.8f, 1e-4f, "-ctl size=0.8");
                AssertApprox(ControlSettings.Steering, 0.3f, 1e-4f, "-ctl steer=0.3");

                // Haptics respects Vibration flag.
                Haptics.ResetCountersForTest();
                Haptics.Tick();
                Haptics.Thump(0.5f);
                Haptics.Hum(true, 0.35f);
                Assert(Haptics.TickCount == 0 && Haptics.ThumpCount == 0 && !Haptics.HumOn,
                    "Haptics must do nothing when Vibration is false");

                ControlSettings.ApplyCtlWords("buttons,auto,right,buzz,push");
                Assert(ControlSettings.Scheme == ControlScheme.Buttons, "-ctl buttons failed");
                Assert(ControlSettings.AutoGas && !ControlSettings.LeftHanded && ControlSettings.Vibration && !ControlSettings.PullToClimb,
                    "-ctl second set failed");

                Haptics.Tick();
                Haptics.Thump(0.6f);
                Haptics.Hum(true, 0.35f);
                Assert(Haptics.TickCount == 1 && Haptics.ThumpCount == 1 && Haptics.HumOn,
                    "Haptics counters must advance when Vibration is true");
                Haptics.Stop();
                Assert(!Haptics.HumOn, "Haptics.Stop must clear HumOn");

                // ResetAll returns every choice and layout to standard.
                ControlSettings.ResetAll();
                Assert(ControlSettings.Scheme == ControlScheme.Stick && ControlSettings.AutoGas
                    && !ControlSettings.LeftHanded && ControlSettings.Vibration && !ControlSettings.PullToClimb
                    && !ControlSettings.HasOwnLayout, "ResetAll did not restore defaults");
                AssertApprox(ControlSettings.ButtonSize, 0.5f, 1e-5f, "ResetAll ButtonSize");
                AssertApprox(ControlSettings.Steering, 0.5f, 1e-5f, "ResetAll Steering");

                return "layout=\"" + encoded + "\" events=" + changeEvents;
            }
            finally
            {
                ControlSettings.Changed -= onChanged;
            }
        }

        // ---- 3. Tilt formula ------------------------------------------------------------
        static string CheckTiltFormula()
        {
            Vector3 level = new Vector3(0f, -1f, 0f);
            Vector3 flatTable = new Vector3(0f, 0f, -1f);
            Vector3 dead = AccelForTiltDeg(2.0f);
            Vector3 small = AccelForTiltDeg(8.0f);
            Vector3 half = AccelForTiltDeg(16.25f);
            Vector3 fullMid = AccelForTiltDeg(30.0f);
            Vector3 fullSharp = AccelForTiltDeg(18.0f);
            Vector3 fullSoft = AccelForTiltDeg(42.0f);

            float tLevel = TiltSteer.FromAcceleration(level, 0.5f);
            float tFlat = TiltSteer.FromAcceleration(flatTable, 0.5f);
            float tDead = TiltSteer.FromAcceleration(dead, 0.5f);
            float tSmall = TiltSteer.FromAcceleration(small, 0.5f);
            float tHalf = TiltSteer.FromAcceleration(half, 0.5f);
            float tFullMid = TiltSteer.FromAcceleration(fullMid, 0.5f);
            float tFullSharp = TiltSteer.FromAcceleration(fullSharp, 1.0f);
            float tFullSoft = TiltSteer.FromAcceleration(fullSoft, 0.0f);

            AssertApprox(tLevel, 0f, 1e-5f, "tilt level");
            AssertApprox(tFlat, 0f, 1e-5f, "tilt flat");
            AssertApprox(tDead, 0f, 1e-5f, "tilt deadzone 2 deg");
            Assert(tSmall > 0f && tSmall < tHalf && tHalf < tFullMid, "tilt must grow with angle");
            AssertApprox(tFullMid, 1f, 1e-4f, "tilt full at 30 deg (steer 0.5)");
            AssertApprox(tFullSharp, 1f, 1e-4f, "tilt full at 18 deg (steer 1.0)");
            AssertApprox(tFullSoft, 1f, 1e-4f, "tilt full at 42 deg (steer 0.0)");
            Assert(TiltSteer.FromAcceleration(small, 1f) > TiltSteer.FromAcceleration(small, 0f),
                "higher Steering must give sharper tilt");

            // Left/right symmetry
            float[] degs = { 2f, 8f, 16.25f, 30f, 45f };
            for (int i = 0; i < degs.Length; i++)
            {
                float r = TiltSteer.FromAcceleration(AccelForTiltDeg(degs[i]), 0.5f);
                float l = TiltSteer.FromAcceleration(AccelForTiltDeg(-degs[i]), 0.5f);
                AssertApprox(l, -r, 1e-6f, "tilt symmetry at " + degs[i]);
            }

            return string.Format(CultureInfo.InvariantCulture,
                "level={0:F2} dead={1:F2} 8deg={2:F3} 16.25deg={3:F3} 30deg={4:F3}",
                tLevel, tDead, tSmall, tHalf, tFullMid);
        }

        static Vector3 AccelForTiltDeg(float rightDownDeg)
        {
            float rad = rightDownDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad), -Mathf.Cos(rad), 0f);
        }

        // ---- 4. Bike on flat ground at 12 and 24 m/s -----------------------------------
        static string CheckBikeGroundLean()
        {
            PhysicsSettings.AssistOverride = 0.7f;
            var parts = new System.Text.StringBuilder();
            foreach (float speed in new[] { 6f, 12f, 24f })
            {
                float end, max, axleMin, axleMax, air, flat;
                RunBikeGroundCase(speed, 1f, out end, out max, out axleMin, out axleMax, out air);
                string got = string.Format(CultureInfo.InvariantCulture,
                    "{0:F0} m/s: end={1:F1} max={2:F1} axle={3:F2}..{4:F2} air={5:F2}s", speed, end, max, axleMin, axleMax, air);
                Assert(end > 16f && end < 23f && max < 25f, "wheelie is not steady at " + got);
                Assert(axleMin > 0.52f && axleMax < 0.68f, "rear tyre leaves the road at " + got);
                Assert(air < 0.05f, "wheelie counts as flying at " + got);
                RunBikeGroundCase(speed, -1f, out end, out flat, out axleMin, out axleMax, out air);
                Assert(flat < 2f, string.Format(CultureInfo.InvariantCulture, "{0:F0} m/s Lean -1 rose to {1:F2} deg", speed, flat));
                parts.Append(parts.Length > 0 ? " | " : "").Append(got);
            }
            return parts.ToString();
        }

        /// <summary>Awake does not run in edit mode, so the car is started by hand as in the other audits.</summary>
        static CarController Ready(GameObject go, VehicleType vehicle)
        {
            var fx = go.GetComponent<CarStatusFX>();
            if (fx != null) UnityEngine.Object.DestroyImmediate(fx);
            var car = go.GetComponent<CarController>();
            car.Init();
            car.ConfigureVehicle(vehicle);
            car.IsPlayer = true;
            car.SetSafePoint(go.transform.position, go.transform.rotation);
            car.Input.Clear();
            return car;
        }

        static void RunBikeGroundCase(float startSpeed, float lean, out float endPitchDeg, out float maxPitchDeg,
            out float axleMin, out float axleMax, out float airSeconds)
        {
            var root = new GameObject("ControlsCheck_BikeGround");
            try
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Road";
                floor.transform.SetParent(root.transform, false);
                floor.transform.position = new Vector3(0f, -0.5f, 120f);
                floor.transform.localScale = new Vector3(40f, 1f, 300f);

                var bikeGo = CarFactory.Spawn(0, "CheckBike", true, AIPersonality.Speedy,
                    new Pose(new Vector3(0f, 0.25f, 0f), Quaternion.identity), root.transform, VehicleType.Bike);
                var car = Ready(bikeGo, VehicleType.Bike);
                car.ControlsEnabled = true;
                car.Surface = SurfaceProfile.For(SurfaceType.Asphalt);
                car.UpgradeEffects = UpgradeEffects.Neutral;
                Physics.SyncTransforms();

                // Settle suspension cleanly onto the road before starting the 2 s pull.
                car.Input = new CarInput { Throttle = 0f, UseLean = true, Lean = 0f };
                for (int i = 0; i < 15; i++)
                {
                    car.Step(FixedDt);
                    Physics.Simulate(FixedDt);
                }

                Vector3 pos = car.transform.position;
                car.transform.SetPositionAndRotation(new Vector3(0f, pos.y, 0f), Quaternion.identity);
                car.Body.position = new Vector3(0f, pos.y, 0f);
                car.Body.rotation = Quaternion.identity;
                car.Body.linearVelocity = Vector3.forward * startSpeed;
                car.Body.angularVelocity = Vector3.zero;
                Physics.SyncTransforms();

                maxPitchDeg = 0f;
                axleMin = 99f;
                axleMax = -99f;
                airSeconds = 0f;
                int steps = Mathf.RoundToInt(2.5f / FixedDt);
                for (int i = 0; i < steps; i++)
                {
                    car.Input = new CarInput
                    {
                        Throttle = 1f,
                        Steer = 0f,
                        UseLean = true,
                        Lean = lean
                    };
                    car.Step(FixedDt);
                    Physics.Simulate(FixedDt);
                    if (car.PitchDeg > maxPitchDeg) maxPitchDeg = car.PitchDeg;
                    if (!car.IsGrounded) airSeconds += FixedDt;
                    float axle = car.transform.TransformPoint(new Vector3(0f, 0.62f, -1.18f)).y;
                    if (i > 5) { axleMin = Mathf.Min(axleMin, axle); axleMax = Mathf.Max(axleMax, axle); }
                }
                endPitchDeg = car.PitchDeg;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ---- 5. Bike in the air ---------------------------------------------------------
        static string CheckBikeAirLean()
        {
            PhysicsSettings.AssistOverride = 0.7f;
            float pitchZero = RunBikeAirCase(0f);
            float pitchPull = RunBikeAirCase(1f);

            Assert(Mathf.Abs(pitchZero) < 45f,
                string.Format(CultureInfo.InvariantCulture, "Lean 0 + Slide flipped: {0:F1} deg", pitchZero));
            Assert(pitchPull > 300f,
                string.Format(CultureInfo.InvariantCulture, "Lean +1 + Slide did not flip: {0:F1} deg", pitchPull));

            return string.Format(CultureInfo.InvariantCulture,
                "lean0_rot={0:F1}deg lean+1_rot={1:F1}deg", pitchZero, pitchPull);
        }

        static float RunBikeAirCase(float lean)
        {
            var root = new GameObject("ControlsCheck_BikeAir");
            try
            {
                var bikeGo = CarFactory.Spawn(0, "CheckBikeAir", true, AIPersonality.Speedy,
                    new Pose(new Vector3(0f, 40f, 0f), Quaternion.identity), root.transform, VehicleType.Bike);
                var car = Ready(bikeGo, VehicleType.Bike);
                car.ControlsEnabled = true;
                car.Surface = SurfaceProfile.For(SurfaceType.Asphalt);
                car.UpgradeEffects = UpgradeEffects.Neutral;
                car.Body.linearVelocity = new Vector3(0f, 12f, 20f);
                Physics.SyncTransforms();

                float totalPitchDeg = 0f;
                int steps = Mathf.RoundToInt(1.5f / FixedDt);
                for (int i = 0; i < steps; i++)
                {
                    car.Input = new CarInput
                    {
                        Throttle = 1f,
                        Handbrake = true,
                        UseLean = true,
                        Lean = lean
                    };
                    car.Step(FixedDt);
                    Physics.Simulate(FixedDt);
                    // Nose-up backflip is negative angularVelocity around transform.right.
                    totalPitchDeg += -Vector3.Dot(car.Body.angularVelocity, car.transform.right) * Mathf.Rad2Deg * FixedDt;
                }
                return totalPitchDeg;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ---- 6. Boats on their own bays, steered by the computer, thumb pulled, loose and pushed ----
        static string CheckBoatWaterJumps()
        {
            PhysicsSettings.AssistOverride = 0.7f;
            var parts = new System.Text.StringBuilder();
            foreach (int level in new[] { 5, 6 })
            {
                BoatRun loose = RunBoatLevel(level, 0f), pull = RunBoatLevel(level, 1f), push = RunBoatLevel(level, -1f);
                string got = Levels.All[level].Name + ": pull " + pull + ", loose " + loose + ", push " + push;
                Assert(pull.Jumps >= 8 && pull.Jumps > loose.Jumps + 4, "pulling back does not jump. " + got);
                Assert(pull.Air > loose.Air * 1.3f, "pulling back gives too little air. " + got);
                Assert(push.Air <= loose.Air + 0.05f, "pushing forward does not hold the boat down. " + got);
                Assert(pull.MaxRise < 1.4f, "jumps are too high for the walls. " + got);
                Assert(pull.Respawns == 0 && push.Respawns == 0, "boat had to be put back. " + got);
                Assert(pull.Waypoints > loose.Waypoints * 0.93f, "jumping costs too much speed. " + got);
                parts.Append(parts.Length > 0 ? " | " : "").Append(got);
            }
            return parts.ToString();
        }

        struct BoatRun
        {
            public int Jumps, Respawns, Waypoints;
            public float Air, MaxRise;
            public override string ToString()
            {
                return string.Format(CultureInfo.InvariantCulture, "n={0} air={1:F1}s rise={2:F2}m wp={3}", Jumps, Air, MaxRise, Waypoints);
            }
        }

        static BoatRun RunBoatLevel(int level, float lean)
        {
            var run = new BoatRun();
            var root = new GameObject("ControlsCheck_Boat");
            var randomBefore = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(12345 + level);
                LevelDef info = Levels.All[level];
                TrackDefinition def = info.MakeDef();
                def.Laps = info.Laps;
                BuiltTrack track = TrackBuilder.Generate(def, root.transform);
                Pose start = track.StartGrid[0];
                var boatGo = CarFactory.Spawn(0, "CheckBoat", true, AIPersonality.Speedy, start, root.transform, def.Vehicle);
                var car = Ready(boatGo, def.Vehicle);
                Assert(car.GetComponent<PlayerCarController>() != null, "test boat must count as the player's");
                car.ControlsEnabled = true;
                car.TrackRef = track.Waypoints;
                car.Surface = SurfaceProfile.For(def.Surface);
                car.UpgradeEffects = UpgradeEffects.Neutral;
                var driver = boatGo.AddComponent<AICarController>();
                driver.Init(7);
                driver.ApplyPersonality(AIPersonality.Speedy);
                driver.Bind(track.Waypoints, null);
                driver.MistakeChance = 0f;
                int respawns = 0;
                car.OnRespawned += () => respawns++;
                Physics.SyncTransforms();

                int count = track.Waypoints.Count, wp = track.Waypoints.NearestIndex(start.position);
                float air = 0f, takeOffY = 0f, rise = 0f;
                int steps = Mathf.RoundToInt(35f / FixedDt);
                for (int i = 0; i < steps; i++)
                {
                    driver.Tick(FixedDt);
                    CarInput input = car.Input;
                    input.UseLean = true;
                    input.Lean = lean;
                    input.Handbrake = false;
                    car.Input = input;
                    car.Step(FixedDt);
                    Physics.Simulate(FixedDt);

                    float y = car.transform.position.y;
                    if (car.WaterContact <= 0.04f)
                    {
                        if (air <= 0f) { takeOffY = y; rise = 0f; }
                        air += FixedDt;
                        run.Air += FixedDt;
                        rise = Mathf.Max(rise, y - takeOffY);
                    }
                    else if (air > 0f)
                    {
                        if (air >= 0.24f) { run.Jumps++; run.MaxRise = Mathf.Max(run.MaxRise, rise); }
                        air = 0f;
                    }

                    int now = track.Waypoints.NearestIndex(car.transform.position, wp, 20);
                    int step = now - wp;
                    if (step < -count / 2) step += count;
                    if (step > count / 2) step -= count;
                    run.Waypoints += step;
                    wp = now;
                }
                run.Respawns = respawns;
                return run;
            }
            finally
            {
                UnityEngine.Random.state = randomBefore;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ---- 7. Tank aim + kept shot ----------------------------------------------------
        static string CheckTankAimAndKeptShot()
        {
            var root = new GameObject("ControlsCheck_Tank");
            var spawnedShells = new List<TankShell>();
            try
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Road";
                floor.transform.SetParent(root.transform, false);
                floor.transform.position = new Vector3(0f, -0.5f, 0f);
                floor.transform.localScale = new Vector3(40f, 1f, 40f);

                var tankGo = CarFactory.Spawn(0, "CheckTank", true, AIPersonality.Speedy,
                    new Pose(new Vector3(0f, 0.2f, 0f), Quaternion.identity), root.transform, VehicleType.Tank);
                var car = Ready(tankGo, VehicleType.Tank);
                var gun = tankGo.GetComponent<TankGun>();
                Assert(gun != null && car.Visual != null && car.Visual.Turret != null,
                    "Tank missing TankGun or Visual.Turret");

                car.ControlsEnabled = true;
                Physics.SyncTransforms();

                // Aim 90 deg right (+X) and step until turret aligns.
                car.Input = new CarInput { HasAim = true, AimYaw = 90f, Fire = false };
                for (int i = 0; i < 30; i++)
                    gun.Step(FixedDt);

                float turretErrDeg = Vector3.Angle(car.Visual.Turret.forward, Vector3.right);
                Assert(turretErrDeg < 2.0f,
                    string.Format(CultureInfo.InvariantCulture, "turret did not align to 90 deg right: err={0:F2}", turretErrDeg));

                // Fire one shot and verify the shell flies right (+X).
                car.Input = new CarInput { HasAim = true, AimYaw = 90f, Fire = true };
                gun.Step(FixedDt);
                car.Input.Fire = false;

                TankShell firstShell = FindLatestShell(spawnedShells);
                Assert(firstShell != null, "first aimed shot did not spawn a TankShell");
                float shellErrDeg = Vector3.Angle(firstShell.transform.forward, Vector3.right);
                Assert(shellErrDeg < 3.0f,
                    string.Format(CultureInfo.InvariantCulture, "shell did not fly 90 deg right: err={0:F2}", shellErrDeg));

                // Wait until 0.20 s before reload completes (Reload = 1.6 s -> step 1.40 s = 70 steps).
                int waitSteps = Mathf.RoundToInt((gun.Reload - 0.20f) / FixedDt);
                for (int i = 0; i < waitSteps; i++)
                    gun.Step(FixedDt);
                Assert(!gun.Ready, "gun should still be reloading 0.2 s before ready");

                // Ask for a shot for a single step, then release.
                car.Input = new CarInput { HasAim = true, AimYaw = 90f, Fire = true };
                gun.Step(FixedDt);
                car.Input.Fire = false;
                Assert(FindLatestShell(spawnedShells) == null, "shot fired before reload finished");

                // Step 0.30 s with Fire=false; kept shot must fire automatically when loaded.
                TankShell keptShell = null;
                for (int i = 0; i < 15; i++)
                {
                    gun.Step(FixedDt);
                    if (keptShell == null) keptShell = FindLatestShell(spawnedShells);
                }

                Assert(keptShell != null, "kept shot requested 0.2 s before ready was not fired");
                float keptErrDeg = Vector3.Angle(keptShell.transform.forward, Vector3.right);
                Assert(keptErrDeg < 3.0f,
                    string.Format(CultureInfo.InvariantCulture, "kept shot flew wrong way: err={0:F2}", keptErrDeg));

                return string.Format(CultureInfo.InvariantCulture,
                    "turretErr={0:F2}deg shellErr={1:F2}deg keptShotErr={2:F2}deg",
                    turretErrDeg, shellErrDeg, keptErrDeg);
            }
            finally
            {
                for (int i = 0; i < spawnedShells.Count; i++)
                    if (spawnedShells[i] != null) UnityEngine.Object.DestroyImmediate(spawnedShells[i].gameObject);

                // Sweep any leftover shells in case an exception happened mid-check.
                TankShell[] leftover = UnityEngine.Object.FindObjectsByType<TankShell>(FindObjectsInactive.Exclude);
                for (int i = 0; i < leftover.Length; i++)
                    if (leftover[i] != null) UnityEngine.Object.DestroyImmediate(leftover[i].gameObject);

                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>Aim behind, press fire just before the gun is loaded, let go of the aim but not of the button.</summary>
        static string CheckTankAimLetGo()
        {
            var root = new GameObject("ControlsCheck_TankLetGo");
            var shells = new List<TankShell>();
            try
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.SetParent(root.transform, false);
                floor.transform.position = new Vector3(0f, -0.5f, 0f);
                floor.transform.localScale = new Vector3(40f, 1f, 40f);
                var tankGo = CarFactory.Spawn(0, "CheckTank", true, AIPersonality.Speedy,
                    new Pose(new Vector3(0f, 0.2f, 0f), Quaternion.identity), root.transform, VehicleType.Tank);
                var car = Ready(tankGo, VehicleType.Tank);
                var gun = tankGo.GetComponent<TankGun>();
                car.ControlsEnabled = true;
                Physics.SyncTransforms();

                car.Input = new CarInput { HasAim = true, AimYaw = 0f, Fire = true };
                for (int i = 0; i < 10; i++) gun.Step(FixedDt);
                Assert(FindLatestShell(shells) != null, "the first shot did not leave");

                car.Input = new CarInput { HasAim = true, AimYaw = 0f };
                while (gun.ReloadFraction < 0.95f) gun.Step(FixedDt);
                car.Input = new CarInput { HasAim = true, AimYaw = 180f, Fire = true };
                gun.Step(FixedDt);
                Assert(!gun.Ready && FindLatestShell(shells) == null, "the gun was loaded too early for this test");

                car.Input = new CarInput { Fire = true };
                TankShell shell = null;
                int steps = 0;
                while (shell == null && steps++ < 100)
                {
                    gun.Step(FixedDt);
                    shell = FindLatestShell(shells);
                }
                Assert(shell != null, "the shot was lost");
                float off = Vector3.Angle(shell.transform.forward, Vector3.back);
                Assert(off < 6f, string.Format(CultureInfo.InvariantCulture, "the shot left {0:F0} deg off, {1:F2} s later", off, steps * FixedDt));
                return string.Format(CultureInfo.InvariantCulture, "left {0:F1} deg off, {1:F2} s later", off, steps * FixedDt);
            }
            finally
            {
                TankShell[] leftover = UnityEngine.Object.FindObjectsByType<TankShell>(FindObjectsInactive.Exclude);
                for (int i = 0; i < leftover.Length; i++)
                    if (leftover[i] != null) UnityEngine.Object.DestroyImmediate(leftover[i].gameObject);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ---- A jump that ends with the front wheel up -----------------------------------
        static string CheckBikeLandsNoseUp()
        {
            PhysicsSettings.AssistOverride = 0.7f;
            var parts = new System.Text.StringBuilder();
            foreach (float noseUp in new[] { 0f, 10f, 20f })
            {
                float hop, air, end;
                RunBikeLandingCase(noseUp, out hop, out air, out end);
                string got = string.Format(CultureInfo.InvariantCulture,
                    "{0:F0} deg up: tyre back up {1:F2} m, {2:F2} s in the air, ends at {3:F0} deg", noseUp, hop, air, end);
                Assert(hop < 0.20f && air < 0.25f, "the bike hops after landing: " + got);
                parts.Append(parts.Length > 0 ? " | " : "").Append(got);
            }
            return parts.ToString();
        }

        static void RunBikeLandingCase(float noseUpDeg, out float hop, out float air, out float endPitch)
        {
            var root = new GameObject("ControlsCheck_BikeLanding");
            try
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.SetParent(root.transform, false);
                floor.transform.position = new Vector3(0f, -0.5f, 120f);
                floor.transform.localScale = new Vector3(40f, 1f, 300f);
                var rot = Quaternion.Euler(-noseUpDeg, 0f, 0f);
                var bikeGo = CarFactory.Spawn(0, "CheckBike", true, AIPersonality.Speedy,
                    new Pose(new Vector3(0f, 3f, 0f), rot), root.transform, VehicleType.Bike);
                var car = Ready(bikeGo, VehicleType.Bike);
                car.ControlsEnabled = true;
                car.Surface = SurfaceProfile.For(SurfaceType.Asphalt);
                car.UpgradeEffects = UpgradeEffects.Neutral;
                car.Body.linearVelocity = new Vector3(0f, 0f, 22f);
                Physics.SyncTransforms();

                var axlePlace = new Vector3(0f, 0.62f, -1.18f);
                hop = 0f;
                air = 0f;
                int touched = -1;
                for (int i = 0; i < 150; i++)
                {
                    car.Input = new CarInput { Throttle = 1f, UseLean = true, Lean = noseUpDeg > 0f ? 1f : 0f };
                    car.Step(FixedDt);
                    Physics.Simulate(FixedDt);
                    if (touched < 0 && car.IsGrounded) touched = i;
                    if (touched < 0 || i < touched + 6) continue;
                    hop = Mathf.Max(hop, car.transform.TransformPoint(axlePlace).y - 0.62f);
                    if (!car.IsGrounded) air += FixedDt;
                }
                Assert(touched > 0, "the bike never came down");
                endPitch = car.PitchDeg;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        // ---- A rescue must not throw the vehicle about -----------------------------------
        static string CheckRescueIsCalm()
        {
            var parts = new System.Text.StringBuilder();
            foreach (var vehicle in new[] { VehicleType.Car, VehicleType.Tank })
            {
                var root = new GameObject("ControlsCheck_Rescue");
                try
                {
                    var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    floor.transform.SetParent(root.transform, false);
                    floor.transform.position = new Vector3(0f, -0.5f, 0f);
                    floor.transform.localScale = new Vector3(80f, 1f, 80f);
                    var go = CarFactory.Spawn(0, "CheckRescue", true, AIPersonality.Speedy,
                        new Pose(new Vector3(0f, 0.2f, 20f), Quaternion.identity), root.transform, vehicle);
                    var car = Ready(go, vehicle);
                    car.ControlsEnabled = true;
                    car.Surface = SurfaceProfile.For(SurfaceType.Asphalt);
                    bool rescued = false;
                    car.OnRespawned += () => rescued = true;
                    Physics.SyncTransforms();

                    // Under the world: that counts as lost at once. All pushes of this step are already waiting.
                    car.Body.AddTorque(Vector3.forward * 600f, ForceMode.Acceleration);
                    car.Body.AddForce(Vector3.right * 400f, ForceMode.Acceleration);
                    var lost = new Vector3(0f, -30f, 0f);
                    car.transform.position = lost;
                    car.Body.position = lost;
                    car.Step(FixedDt);
                    Assert(rescued, vehicle + " was not rescued");
                    Physics.Simulate(FixedDt);
                    float turn = car.Body.angularVelocity.magnitude * Mathf.Rad2Deg;
                    float speed = car.Body.linearVelocity.magnitude;
                    string got = string.Format(CultureInfo.InvariantCulture, "{0} {1:F0} deg/s {2:F2} m/s", vehicle, turn, speed);
                    Assert(turn < 5f && speed < 0.8f, "thrown about after the rescue: " + got);
                    Assert(car.transform.position.y > 0f, vehicle + " is still under the world");
                    parts.Append(parts.Length > 0 ? " | " : "").Append(got);
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            return parts.ToString();
        }

        static TankShell FindLatestShell(List<TankShell> seen)
        {
            TankShell[] all = UnityEngine.Object.FindObjectsByType<TankShell>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                TankShell s = all[i];
                if (s == null || seen.Contains(s)) continue;
                seen.Add(s);
                return s;
            }
            return null;
        }
    }
}
