using System;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Weather regimes supported across the campaign.</summary>
    public enum WeatherKind
    {
        Clear = 0,
        Rain = 1,
        Storm = 2,
        Dust = 3,
        Snow = 4,
        Fog = 5
    }

    /// <summary>
    /// Deterministic, smooth per-level weather state: rainfall, storm gusts, dust storms,
    /// snowfall, fog banks, slowly drying road wetness, puddles, snow cover, wind vector,
    /// grip multipliers, and rare non-strobing lightning events.
    ///
    /// Lifecycle: call <see cref="Begin"/> when starting a level, <see cref="Tick"/> each frame
    /// or fixed step with normalized race progress (0..1), and <see cref="End"/> when leaving.
    /// Everything in physics queries (<see cref="GripFor"/>, <see cref="WindVector"/>) depends
    /// strictly on level index and race progress — zero UnityEngine.Random calls.
    /// </summary>
    public static class Weather
    {
        const string ReducedEffectsKey = "cr_reduced_effects";
        const float MinLightningSpacing = 6.2f;

        static readonly int PropWet = Shader.PropertyToID("_CRWet");
        static readonly int PropPuddle = Shader.PropertyToID("_CRPuddle");
        static readonly int PropRain = Shader.PropertyToID("_CRRain");
        static readonly int PropSnowCover = Shader.PropertyToID("_CRSnowCover");

        struct WeatherPlan
        {
            public WeatherKind Kind;
            public float StartProgress;
            public float PeakStart;
            public float PeakEnd;
            public float EndProgress;
            public float StartIntensity;
            public float PeakIntensity;
            public float EndIntensity;
            public float WindHeadingDeg;
            public float InitialWetness;
            public float InitialSnow;
        }

        // Fixed deterministic schedule across all 28 campaign levels (indices 0..27).
        // Exactly 12 of the 28 levels have weather; levels 0, 1 and 2 are always clear.
        static readonly WeatherPlan[] LevelPlans = BuildLevelPlans();

        static bool _reducedLoaded;
        static bool _reducedEffects;

        /// <summary>Non-persistent override for tests/tools (null = read saved PlayerPrefs value).</summary>
        public static bool? ReducedEffectsOverride;

        /// <summary>When enabled, lightning flashes and screen-edge rain drops are disabled and FX density is reduced.</summary>
        public static bool ReducedEffects
        {
            get
            {
                if (ReducedEffectsOverride.HasValue) return ReducedEffectsOverride.Value;
                if (!_reducedLoaded)
                {
                    _reducedLoaded = true;
                    _reducedEffects = PlayerPrefs.GetInt(ReducedEffectsKey, 0) != 0;
                }
                return _reducedEffects;
            }
            set
            {
                _reducedLoaded = true;
                _reducedEffects = value;
                PlayerPrefs.SetInt(ReducedEffectsKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (value) LightningFlash = 0f;
            }
        }

        /// <summary>Optional debug/preview override (null = use the level's deterministic schedule).</summary>
        public static WeatherKind? OverrideKind;

        /// <summary>Target intensity (0..1) used while <see cref="OverrideKind"/> is set.</summary>
        public static float OverrideIntensity = 1f;

        /// <summary>True between <see cref="Begin"/> and <see cref="End"/>.</summary>
        public static bool Active { get; private set; }

        /// <summary>Active campaign level index passed to <see cref="Begin"/>.</summary>
        public static int LevelIndex { get; private set; }

        /// <summary>Active visual/physical weather regime (Clear while intensity is near zero).</summary>
        public static WeatherKind Kind { get; private set; }

        /// <summary>Scheduled target weather regime for the current race progress.</summary>
        public static WeatherKind TargetKind { get; private set; }

        /// <summary>Current smoothed weather intensity in 0..1.</summary>
        public static float Intensity { get; private set; }

        /// <summary>Current surface wetness in 0..1. Rises in rain/storm and dries slowly when clear.</summary>
        public static float Wetness { get; private set; }

        /// <summary>Current puddle depth/coverage in 0..1.</summary>
        public static float Puddle { get; private set; }

        /// <summary>Active precipitation intensity in 0..1 (rain &amp; storm only; drives ripple rings and streaks).</summary>
        public static float RainAmount { get; private set; }

        /// <summary>Current snow cover accumulation in 0..1 on upward-facing surfaces.</summary>
        public static float SnowCover { get; private set; }

        /// <summary>Soft single-flash lightning envelope in 0..1 (decays smoothly, always 0 when reduced effects are on).</summary>
        public static float LightningFlash { get; private set; }

        /// <summary>World-space horizontal wind velocity (m/s) for boats, planes and weather particles.</summary>
        public static Vector3 WindVector { get; private set; }

        /// <summary>Raised at most once every 6+ seconds during an active storm when reduced effects are off.</summary>
        public static event Action Lightning;

        static WeatherPlan _activePlan;
        static float _lightningCooldown;
        static int _lightningCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active = false;
            LevelIndex = 0;
            Kind = WeatherKind.Clear;
            TargetKind = WeatherKind.Clear;
            Intensity = 0f;
            Wetness = 0f;
            Puddle = 0f;
            RainAmount = 0f;
            SnowCover = 0f;
            LightningFlash = 0f;
            WindVector = Vector3.zero;
            Lightning = null;
            OverrideKind = null;
            OverrideIntensity = 1f;
            ReducedEffectsOverride = null;
            _reducedLoaded = false;
            _reducedEffects = false;
            _activePlan = default(WeatherPlan);
            _lightningCooldown = MinLightningSpacing;
            _lightningCount = 0;
        }

        /// <summary>Starts the deterministic weather plan for the given campaign level index.</summary>
        public static void Begin(int levelIndex)
        {
            LightShift = 0;
            LevelIndex = levelIndex;
            Active = true;
            _activePlan = ResolvePlan(levelIndex);
            _lightningCount = 0;
            _lightningCooldown = 6.8f + Hash01(levelIndex, 0) * 3.5f;
            LightningFlash = 0f;

            WeatherKind startKind;
            float startIntensity;
            EvaluateSchedule(_activePlan, 0f, out startKind, out startIntensity);

            TargetKind = startKind;
            Kind = startIntensity > 0.01f ? startKind : WeatherKind.Clear;
            Intensity = startIntensity;

            if (OverrideKind.HasValue)
            {
                bool wetStart = startKind == WeatherKind.Rain || startKind == WeatherKind.Storm;
                Wetness = wetStart ? Mathf.Clamp01(0.45f + startIntensity * 0.55f) : 0f;
                Puddle = wetStart ? Mathf.Clamp01((Wetness - 0.20f) * 1.05f) : 0f;
                SnowCover = startKind == WeatherKind.Snow ? startIntensity : 0f;
            }
            else
            {
                Wetness = Mathf.Clamp01(_activePlan.InitialWetness);
                Puddle = _activePlan.Kind == WeatherKind.Rain || _activePlan.Kind == WeatherKind.Storm
                    ? Mathf.Clamp01((Wetness - 0.22f) * 0.95f)
                    : 0f;
                SnowCover = Mathf.Clamp01(_activePlan.InitialSnow);
            }

            RainAmount = (Kind == WeatherKind.Rain || Kind == WeatherKind.Storm) ? Intensity : 0f;
            WindVector = EvaluateWind(_activePlan, Kind, Intensity, 0f);

            PushShaderGlobals();
            WorldLook.UpdateWeather();
            if (Application.isPlaying)
                WeatherFX.Sync();
        }

        /// <summary>
        /// Advances weather transitions, drying wetness, wind gusts and storm lightning
        /// deterministically from <paramref name="raceProgress01"/> (0..1) and <paramref name="dt"/>.
        /// </summary>
        public static void Tick(float raceProgress01, float dt) => Tick(raceProgress01,dt,null);

        internal static float LightShift { get; private set; }

        internal static void TickWorld(TrackWorld world,float dt)
        {
            LightShift = world.Light;
            Tick(world.Progress,dt,world);
        }

        static void Tick(float raceProgress01, float dt,TrackWorld world)
        {
            if (!Active) return;

            float p = Mathf.Clamp01(raceProgress01);
            float step = Mathf.Clamp(dt, 0f, 0.25f);

            WeatherKind targetKind;
            float targetIntensity;
            EvaluateSchedule(_activePlan, p, out targetKind, out targetIntensity);
            if (!OverrideKind.HasValue && world != null)
                world.ShapeWeather(_activePlan.Kind,ref targetKind,ref targetIntensity);
            TargetKind = targetKind;

            // Smooth intensity & regime transitions without jarring jumps.
            if (targetKind == WeatherKind.Clear || targetIntensity <= 0.005f)
            {
                Intensity = Mathf.MoveTowards(Intensity, 0f, 0.34f * step);
                if (Intensity <= 0.005f)
                {
                    Intensity = 0f;
                    Kind = WeatherKind.Clear;
                }
            }
            else if (Kind == WeatherKind.Clear || Kind == targetKind)
            {
                Kind = targetKind;
                float blendRate = targetIntensity > Intensity ? 0.55f : 0.36f;
                Intensity = Mathf.MoveTowards(Intensity, targetIntensity, blendRate * step);
            }
            else
            {
                // Cross-fade through Clear if switching between two distinct weather regimes (e.g. via override).
                Intensity = Mathf.MoveTowards(Intensity, 0f, 0.65f * step);
                if (Intensity <= 0.01f)
                {
                    Intensity = 0f;
                    Kind = targetKind;
                }
            }

            RainAmount = (Kind == WeatherKind.Rain || Kind == WeatherKind.Storm) ? Intensity : 0f;

            // Wetness rises during rain/storm and dries slowly once skies clear.
            float targetWet = 0f;
            float wetRate = 0.028f; // slow drying (~35 s from soaked to dry)
            if (Kind == WeatherKind.Rain)
            {
                targetWet = Mathf.Clamp01(0.32f + Intensity * 0.68f);
                wetRate = targetWet > Wetness ? 0.14f : 0.032f;
            }
            else if (Kind == WeatherKind.Storm)
            {
                targetWet = Mathf.Clamp01(0.45f + Intensity * 0.55f);
                wetRate = targetWet > Wetness ? 0.22f : 0.032f;
            }
            else if (Kind == WeatherKind.Fog && _activePlan.InitialWetness > 0.01f)
            {
                targetWet = _activePlan.InitialWetness * Mathf.Clamp01(0.35f + Intensity * 0.65f);
                wetRate = 0.04f;
            }
            Wetness = Mathf.MoveTowards(Wetness, targetWet, wetRate * step);

            // Puddles fill in low spots once the surface is wet, and drain slowly after rain ends.
            float targetPuddle = 0f;
            float puddleRate = 0.034f;
            if (RainAmount > 0.08f && Wetness > 0.20f)
            {
                float stormBoost = Kind == WeatherKind.Storm ? 1.0f : 0.85f;
                targetPuddle = Mathf.Clamp01((Wetness - 0.18f) * 1.18f) * stormBoost;
                puddleRate = targetPuddle > Puddle ? 0.095f : 0.034f;
            }
            Puddle = Mathf.MoveTowards(Puddle, targetPuddle, puddleRate * step);

            // Snow cover accumulates gently during snowfall and melts slowly when clear.
            float targetSnow = 0f;
            float snowRate = 0.018f;
            if (Kind == WeatherKind.Snow)
            {
                targetSnow = OverrideKind.HasValue
                    ? Intensity
                    : Mathf.Clamp01(_activePlan.InitialSnow + Intensity * 0.72f);
                snowRate = targetSnow > SnowCover ? 0.085f : 0.018f;
            }
            SnowCover = Mathf.MoveTowards(SnowCover, targetSnow, snowRate * step);

            // Smooth deterministic wind vector for boats, planes and drifting particles.
            Vector3 targetWind = EvaluateWind(_activePlan, Kind, Intensity, p);
            float windLerp = step > 0f ? 1f - Mathf.Exp(-step * 2.2f) : 1f;
            WindVector = Vector3.Lerp(WindVector, targetWind, windLerp);

            // Rare soft single-flash lightning in storms (strictly >= 6 s apart, off when reduced effects are on).
            if (LightningFlash > 0f)
            {
                LightningFlash *= Mathf.Exp(-step * 4.8f);
                if (LightningFlash < 0.004f) LightningFlash = 0f;
            }

            bool allowLightning = Kind == WeatherKind.Storm
                               && Intensity >= 0.35f
                               && !ReducedEffects
                               && LookSettings.Current != LookTier.Classic;
            if (allowLightning)
            {
                _lightningCooldown -= step;
                if (_lightningCooldown <= 0f)
                {
                    _lightningCount++;
                    _lightningCooldown = MinLightningSpacing + Hash01(LevelIndex, _lightningCount) * 6.4f;
                    LightningFlash = 1f;
                    Action handler = Lightning;
                    if (handler != null) handler();
                }
            }
            else if (ReducedEffects)
            {
                LightningFlash = 0f;
            }

            PushShaderGlobals();
            WorldLook.UpdateWeather();
            if (Application.isPlaying)
                WeatherFX.Sync();
        }

        /// <summary>Resets all active weather state, clears shader globals, and tears down weather FX.</summary>
        public static void End()
        {
            LightShift = 0;
            Active = false;
            Kind = WeatherKind.Clear;
            TargetKind = WeatherKind.Clear;
            Intensity = 0f;
            Wetness = 0f;
            Puddle = 0f;
            RainAmount = 0f;
            SnowCover = 0f;
            LightningFlash = 0f;
            WindVector = Vector3.zero;
            _lightningCount = 0;
            _lightningCooldown = MinLightningSpacing;

            PushShaderGlobals();
            WorldLook.UpdateWeather();
            WeatherFX.Cleanup();
        }

        /// <summary>
        /// Grip multiplier applied by vehicle physics for the active weather and surface:
        /// rain on asphalt 0.80, storm 0.72, snow cover 0.65, dust 0.92; ice, boats and planes always 1.0.
        /// </summary>
        public static float GripFor(SurfaceType surface, VehicleType vehicle)
        {
            if (vehicle.IsWater() || vehicle == VehicleType.Plane)
                return 1.0f;

            if (surface == SurfaceType.Ice || surface == SurfaceType.Water || surface == SurfaceType.Cloud)
                return 1.0f;

            float mult = 1.0f;

            // Rain / wet surface grip: smoothly transitions from 1.0 (dry) to 0.80 (full rain) and 0.72 (full storm).
            if (Wetness > 0.001f || (Kind == WeatherKind.Storm && Intensity > 0.001f))
            {
                float wetGrip = Mathf.Lerp(1.0f, 0.80f, Mathf.Clamp01(Wetness));
                if (Kind == WeatherKind.Storm && Intensity > 0.001f)
                {
                    float stormWeight = Mathf.Clamp01(Intensity) * Mathf.Clamp01(Wetness * 0.65f + 0.35f);
                    wetGrip = Mathf.Lerp(wetGrip, 0.72f, stormWeight);
                }
                if (wetGrip < mult) mult = wetGrip;
            }

            // Snow cover grip: smoothly transitions to 0.65 at full cover.
            if (SnowCover > 0.001f)
            {
                float snowGrip = Mathf.Lerp(1.0f, 0.65f, Mathf.Clamp01(SnowCover));
                if (snowGrip < mult) mult = snowGrip;
            }

            // Dust haze / loose blown grit: smoothly transitions to 0.92 at full dust intensity.
            if (Kind == WeatherKind.Dust && Intensity > 0.001f)
            {
                float dustGrip = Mathf.Lerp(1.0f, 0.92f, Mathf.Clamp01(Intensity));
                if (dustGrip < mult) mult = dustGrip;
            }

            return mult;
        }

        /// <summary>Uploads _CRWet, _CRPuddle, _CRRain and _CRSnowCover globals (zeroed on Classic tier).</summary>
        public static void PushShaderGlobals()
        {
            bool visualActive = Active && LookSettings.Current != LookTier.Classic;
            Shader.SetGlobalFloat(PropWet, visualActive ? Wetness : 0f);
            Shader.SetGlobalFloat(PropPuddle, visualActive ? Puddle : 0f);
            Shader.SetGlobalFloat(PropRain, visualActive ? RainAmount : 0f);
            Shader.SetGlobalFloat(PropSnowCover, visualActive ? SnowCover : 0f);
        }

        /// <summary>Returns the scheduled peak weather kind for a campaign level (Clear if none).</summary>
        public static WeatherKind PlannedKindFor(int levelIndex)
        {
            return ResolvePlan(levelIndex).Kind;
        }

        /// <summary>Strongest scheduled weather of a campaign level (0 if it is always clear).</summary>
        internal static float PlannedPeakFor(int levelIndex)
        {
            WeatherPlan plan = ResolvePlan(levelIndex);
            return plan.Kind == WeatherKind.Clear ? 0f : plan.PeakIntensity;
        }

        /// <summary>True when a campaign level has scheduled non-clear weather.</summary>
        public static bool HasWeather(int levelIndex)
        {
            return ResolvePlan(levelIndex).Kind != WeatherKind.Clear;
        }

        /// <summary>Theme-based default weather kind used as a fallback outside the 28-level table.</summary>
        public static WeatherKind DefaultForTheme(TrackTheme theme, VehicleType vehicle)
        {
            if (vehicle == VehicleType.Plane) return WeatherKind.Clear;
            if (vehicle.IsWater()) return WeatherKind.Storm;

            switch (theme)
            {
                case TrackTheme.Dunes:
                case TrackTheme.Mesa:
                    return WeatherKind.Dust;
                case TrackTheme.Glacier:
                    return WeatherKind.Snow;
                case TrackTheme.Forest:
                case TrackTheme.NeonCity:
                case TrackTheme.Beach:
                    return WeatherKind.Rain;
                case TrackTheme.Swamp:
                    return WeatherKind.Fog;
                default:
                    return WeatherKind.Clear;
            }
        }

        static WeatherPlan ResolvePlan(int levelIndex)
        {
            if (levelIndex >= 0 && levelIndex < LevelPlans.Length)
                return LevelPlans[levelIndex];

            // Deterministic fallback if a custom index outside 0..27 is ever passed.
            if (levelIndex >= 0 && levelIndex < Levels.All.Length)
            {
                TrackDefinition def = Levels.All[levelIndex].MakeDef();
                WeatherKind fallbackKind = DefaultForTheme(def.Theme, def.Vehicle);
                if (fallbackKind != WeatherKind.Clear)
                    return MakeShower(fallbackKind, 0.35f, 0.45f, 0.78f, 0.90f, 0.85f, (levelIndex * 53f) % 360f);
            }
            return MakeClear((Mathf.Abs(levelIndex) * 47f) % 360f);
        }

        static void EvaluateSchedule(in WeatherPlan plan, float progress01, out WeatherKind kind, out float intensity)
        {
            if (OverrideKind.HasValue)
            {
                kind = OverrideKind.Value;
                intensity = kind == WeatherKind.Clear ? 0f : Mathf.Clamp01(OverrideIntensity);
                return;
            }

            if (plan.Kind == WeatherKind.Clear)
            {
                kind = WeatherKind.Clear;
                intensity = 0f;
                return;
            }

            float p = Mathf.Clamp01(progress01);
            float val;
            if (p <= plan.StartProgress)
            {
                val = plan.StartIntensity;
            }
            else if (p < plan.PeakStart)
            {
                float t = Smooth01((p - plan.StartProgress) / Mathf.Max(0.001f, plan.PeakStart - plan.StartProgress));
                val = Mathf.Lerp(plan.StartIntensity, plan.PeakIntensity, t);
            }
            else if (p <= plan.PeakEnd)
            {
                val = plan.PeakIntensity;
            }
            else if (p < plan.EndProgress)
            {
                float t = Smooth01((p - plan.PeakEnd) / Mathf.Max(0.001f, plan.EndProgress - plan.PeakEnd));
                val = Mathf.Lerp(plan.PeakIntensity, plan.EndIntensity, t);
            }
            else
            {
                val = plan.EndIntensity;
            }

            intensity = Mathf.Clamp01(val);
            kind = intensity > 0.005f ? plan.Kind : WeatherKind.Clear;
        }

        static Vector3 EvaluateWind(in WeatherPlan plan, WeatherKind kind, float intensity, float progress01)
        {
            float baseSpeed;
            switch (kind)
            {
                case WeatherKind.Storm: baseSpeed = Mathf.Lerp(2.5f, 12.5f, intensity); break;
                case WeatherKind.Dust:  baseSpeed = Mathf.Lerp(2.0f,  8.5f, intensity); break;
                case WeatherKind.Rain:  baseSpeed = Mathf.Lerp(1.4f,  4.8f, intensity); break;
                case WeatherKind.Snow:  baseSpeed = Mathf.Lerp(1.2f,  4.2f, intensity); break;
                case WeatherKind.Fog:   baseSpeed = Mathf.Lerp(0.6f,  1.6f, intensity); break;
                default:                baseSpeed = 0.9f; break;
            }

            // Deterministic gentle gusts along race progress.
            float phase = progress01 * 18.85f + LevelIndex * 1.37f;
            float gustSpeed = baseSpeed * (1.0f + 0.22f * Mathf.Sin(phase) + 0.10f * Mathf.Cos(phase * 2.13f));
            float headingRad = (plan.WindHeadingDeg + 14.0f * Mathf.Sin(phase * 0.55f)) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(headingRad) * gustSpeed, 0f, Mathf.Cos(headingRad) * gustSpeed);
        }

        static float Smooth01(float t)
        {
            float c = Mathf.Clamp01(t);
            return c * c * (3f - 2f * c);
        }

        static float Hash01(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0x00FFFFFFu) / 16777216f;
        }

        static WeatherPlan MakeClear(float windDeg)
        {
            return new WeatherPlan
            {
                Kind = WeatherKind.Clear,
                WindHeadingDeg = windDeg
            };
        }

        static WeatherPlan MakeShower(WeatherKind kind, float startP, float peakS, float peakE, float endP,
                                      float peakInt, float windDeg,
                                      float startInt = 0f, float endInt = 0f,
                                      float initWet = 0f, float initSnow = 0f)
        {
            return new WeatherPlan
            {
                Kind = kind,
                StartProgress = startP,
                PeakStart = peakS,
                PeakEnd = peakE,
                EndProgress = endP,
                StartIntensity = startInt,
                PeakIntensity = peakInt,
                EndIntensity = endInt,
                WindHeadingDeg = windDeg,
                InitialWetness = initWet,
                InitialSnow = initSnow
            };
        }

        static WeatherPlan[] BuildLevelPlans()
        {
            var plans = new WeatherPlan[28];

            // Default every level to Clear with a distinct gentle breeze heading.
            for (int i = 0; i < plans.Length; i++)
                plans[i] = MakeClear((i * 41f + 25f) % 360f);

            // Levels 0 (Sunny Meadow), 1 (Candy Canyon), 2 (Dirt Rally): NEVER get weather.
            // Levels 3 (Sky Meadow), 8 (Sky Factory): Plane levels stay bright and clear.
            // Level 22 (Deep Delve): Underground cavern stays dry and clear.

            // 1. #6 Thunder Bay (Speedboat, Sea): coastal storm building across the race.
            plans[6] = MakeShower(WeatherKind.Storm, 0.06f, 0.22f, 0.80f, 0.96f, 0.95f, 38f,
                                  startInt: 0.42f, endInt: 0.32f, initWet: 0.55f);

            // 2. #7 Sunny Meadow GP (Car, Meadow): clear lap 1, passing rain at ~40%, clears & dries at the end.
            plans[7] = MakeShower(WeatherKind.Rain, 0.36f, 0.46f, 0.72f, 0.84f, 0.85f, 220f);

            // 3. #9 Neon Moto GP (Bike, Factory): clear start, industrial rain mid-race, easing near finish.
            plans[9] = MakeShower(WeatherKind.Rain, 0.30f, 0.42f, 0.82f, 0.94f, 0.80f, 152f,
                                  startInt: 0f, endInt: 0.15f);

            // 4. #11 Sugar Sprint (Speedboat, Sea): clear lap 1, sudden ocean squall, clearing at the end.
            plans[11] = MakeShower(WeatherKind.Storm, 0.30f, 0.42f, 0.76f, 0.88f, 0.88f, 64f);

            // 5. #13 Robot Factory GP (Car, Factory): rolling industrial fog lifting in the final lap.
            plans[13] = MakeShower(WeatherKind.Fog, 0.12f, 0.26f, 0.70f, 0.86f, 0.80f, 112f,
                                   startInt: 0.24f, endInt: 0f);

            // 6. #15 Pine Hollow (Car, Forest): clear opening, steady forest rain, tapering near the line.
            plans[15] = MakeShower(WeatherKind.Rain, 0.26f, 0.38f, 0.80f, 0.92f, 0.88f, 294f,
                                   startInt: 0f, endInt: 0.10f);

            // 7. #16 Sun Dunes (Car, Dunes): clear start, rolling desert dust storm, settles at finish.
            plans[16] = MakeShower(WeatherKind.Dust, 0.24f, 0.36f, 0.78f, 0.90f, 0.90f, 76f);

            // 8. #18 Palm Cove (Car, Beach): sunny lap 1, warm tropical shower at 40%, dries out at the end.
            plans[18] = MakeShower(WeatherKind.Rain, 0.38f, 0.46f, 0.70f, 0.80f, 0.85f, 128f);

            // 9. #19 Frost Peak (Car, Glacier): light alpine flurries building to heavy snowfall.
            plans[19] = MakeShower(WeatherKind.Snow, 0.18f, 0.32f, 0.82f, 0.95f, 0.92f, 328f,
                                   startInt: 0.30f, endInt: 0.30f, initSnow: 0.35f);

            // 10. #20 Croc Creek (Bike, Swamp): damp bayou fog banks thickening through mid-race.
            plans[20] = MakeShower(WeatherKind.Fog, 0.16f, 0.28f, 0.80f, 0.94f, 0.86f, 196f,
                                   startInt: 0.34f, endInt: 0.24f, initWet: 0.30f);

            // 11. #21 Red Mesa (Bike, Mesa): clear lap 1, red canyon dust squall, clears for the finish.
            plans[21] = MakeShower(WeatherKind.Dust, 0.34f, 0.45f, 0.80f, 0.92f, 0.85f, 248f);

            // 12. #23 Neon Downtown (Car, NeonCity): night-time city rain with glossy wet neon streets.
            plans[23] = MakeShower(WeatherKind.Rain, 0.14f, 0.28f, 0.86f, 0.98f, 0.92f, 206f,
                                   startInt: 0.48f, endInt: 0.40f, initWet: 0.62f);

            return plans;
        }
    }
}
