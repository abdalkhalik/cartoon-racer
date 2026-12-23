using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Target time and stunt score for one campaign level.</summary>
    public struct LevelGoal
    {
        public float TargetTime;
        public int TargetStunts;
    }

    /// <summary>
    /// Target time and stunt score for each of the 28 campaign levels.
    /// Default target times are computed from spline track length, laps, vehicle top speed,
    /// road surface speed, and one tunable factor per vehicle type in <see cref="VehicleTable"/>.
    /// </summary>
    public static class LevelGoals
    {
        /// <summary>One tunable row per vehicle type for computing default target times.</summary>
        public struct VehicleTimeTuning
        {
            public VehicleType Vehicle;
            public float TopSpeed;
            public float TimeFactor; // multiplier over ideal (trackLength * laps / speed)
        }

        /// <summary>
        /// Tunable time factor table (one factor per vehicle type).
        /// Raise TimeFactor to make a vehicle's time star more forgiving; lower it to tighten.
        /// </summary>
        public static readonly VehicleTimeTuning[] VehicleTable =
        {
            new VehicleTimeTuning { Vehicle = VehicleType.Car,       TopSpeed = 29f, TimeFactor = 1.32f },
            new VehicleTimeTuning { Vehicle = VehicleType.Bike,      TopSpeed = 30f, TimeFactor = 1.36f },
            new VehicleTimeTuning { Vehicle = VehicleType.Plane,     TopSpeed = 32f, TimeFactor = 1.28f },
            new VehicleTimeTuning { Vehicle = VehicleType.Boat,      TopSpeed = 26f, TimeFactor = 1.44f },
            new VehicleTimeTuning { Vehicle = VehicleType.Speedboat, TopSpeed = 38f, TimeFactor = 1.38f },
            new VehicleTimeTuning { Vehicle = VehicleType.Tank,      TopSpeed = 21f, TimeFactor = 1.32f },
        };

        const int MinStuntGoal = 1500;
        const int MaxStuntGoal = 6000;
        const int SplineStepsPerSegment = 22;

        static LevelGoal[] _cache;

        /// <summary>Returns the target time and stunt score for campaign level <paramref name="levelIndex"/>.</summary>
        public static LevelGoal For(int levelIndex)
        {
            EnsureCache();
            if (levelIndex < 0 || levelIndex >= _cache.Length)
                return new LevelGoal { TargetTime = 90f, TargetStunts = MinStuntGoal };
            return _cache[levelIndex];
        }

        /// <summary>Recomputes all cached goals (useful if tuning values are changed at runtime).</summary>
        public static void InvalidateCache()
        {
            _cache = null;
        }

        public static float TimeFactorFor(VehicleType vehicle)
        {
            for (int i = 0; i < VehicleTable.Length; i++)
                if (VehicleTable[i].Vehicle == vehicle) return VehicleTable[i].TimeFactor;
            return 1.35f;
        }

        public static float TopSpeedFor(VehicleType vehicle)
        {
            for (int i = 0; i < VehicleTable.Length; i++)
                if (VehicleTable[i].Vehicle == vehicle) return VehicleTable[i].TopSpeed;
            return 29f;
        }

        static void EnsureCache()
        {
            if (_cache != null && _cache.Length == Levels.All.Length) return;

            int count = Levels.All.Length;
            _cache = new LevelGoal[count];
            for (int i = 0; i < count; i++)
                _cache[i] = ComputeDefault(Levels.All[i]);
        }

        static LevelGoal ComputeDefault(LevelDef level)
        {
            if (level == null)
                return new LevelGoal { TargetTime = 90f, TargetStunts = MinStuntGoal };

            TrackDefinition def = level.MakeDef != null ? level.MakeDef() : null;
            float lapLength = ComputeTrackLength(def);
            float topSpeed = TopSpeedFor(level.Vehicle);
            float surfaceSpeed = def != null
                ? Mathf.Clamp(SurfaceProfile.For(def.Surface).TopSpeed, 0.80f, 1.05f)
                : 1f;
            float factor = TimeFactorFor(level.Vehicle);

            float idealTime = (lapLength * Mathf.Max(1, level.Laps)) / Mathf.Max(1f, topSpeed * surfaceSpeed);
            float targetTime = Mathf.Max(20f, Mathf.Round(idealTime * factor));

            // Stunt goal scales from 1500 up to 6000 with level difficulty.
            float diffT = Mathf.InverseLerp(0.15f, 1.00f, level.AISkill);
            if (level.Laps <= 2) diffT *= 0.85f;
            float rawStunt = Mathf.Lerp(MinStuntGoal, MaxStuntGoal, Mathf.Clamp01(diffT));
            int stuntGoal = Mathf.Clamp(Mathf.RoundToInt(rawStunt / 100f) * 100, MinStuntGoal, MaxStuntGoal);

            return new LevelGoal
            {
                TargetTime = targetTime,
                TargetStunts = stuntGoal
            };
        }

        static float ComputeTrackLength(TrackDefinition def)
        {
            if (def == null || def.ControlPoints == null || def.ControlPoints.Length < 3)
                return 900f;

            List<Vector3> samples = TrackBuilder.SampleClosedSpline(def.ControlPoints, SplineStepsPerSegment);
            int n = samples.Count;
            if (n < 2) return 900f;

            float total = 0f;
            for (int i = 0; i < n; i++)
                total += Vector3.Distance(samples[i], samples[(i + 1) % n]);

            return Mathf.Max(200f, total);
        }

        /// <summary>Formats a goal time compactly as MM:SS.</summary>
        public static string FormatTargetTime(float seconds)
        {
            if (seconds <= 0f || float.IsInfinity(seconds)) return "--:--";
            int totalSeconds = Mathf.RoundToInt(seconds);
            int mins = totalSeconds / 60;
            int secs = totalSeconds - mins * 60;
            return string.Format("{0:00}:{1:00}", mins, secs);
        }
    }
}
