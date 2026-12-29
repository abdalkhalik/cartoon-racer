using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CartoonRacer
{
    /// <summary>
    /// Applies per-world lighting, skybox, fog, post-processing and sky reflections according to
    /// <see cref="LookSettings.Current"/>. Callable in both play mode and edit mode (e.g. from
    /// LookCapture). Reuses or destroys everything it creates so switching tiers or levels never
    /// leaks GameObjects, materials or VolumeProfiles.
    /// </summary>
    public static class WorldLook
    {
        const string SkyTemplatePath = "CRMats/CR_Sky";
        const string ProfileTemplatePath = "CRLook/CR_LookProfile";
        const string SkyShaderName = "CartoonRacer/GradientSky";
        public const float FarthestView = 600f; // metres
        const float PastTheHaze = 8f;        // a little more, so nothing goes while a trace of it is left
        const float ThickestFogEnd = 130f;   // metres; nearer only Croc Creek in its fog bank would come

        static readonly int PropTopColor = Shader.PropertyToID("_TopColor");
        static readonly int PropHorizonColor = Shader.PropertyToID("_HorizonColor");
        static readonly int PropBottomColor = Shader.PropertyToID("_BottomColor");
        static readonly int PropHorizonSharpness = Shader.PropertyToID("_HorizonSharpness");
        static readonly int PropSunDirection = Shader.PropertyToID("_SunDirection");
        static readonly int PropSunColor = Shader.PropertyToID("_SunColor");
        static readonly int PropSunSize = Shader.PropertyToID("_SunSize");
        static readonly int PropCloudColor = Shader.PropertyToID("_CloudColor");
        static readonly int PropCloudCover = Shader.PropertyToID("_CloudCover");
        static readonly int PropCloudScale = Shader.PropertyToID("_CloudScale");
        static readonly int PropCloudSpeed = Shader.PropertyToID("_CloudSpeed");
        static readonly int PropOvercast = Shader.PropertyToID("_Overcast");
        static readonly int PropLightningFlash = Shader.PropertyToID("_LightningFlash");
        static readonly int PropBelowDetail = Shader.PropertyToID("_BelowDetail");
        static readonly int PropBelowAccentColor = Shader.PropertyToID("_BelowAccentColor");
        static readonly int PropPhotoSky = Shader.PropertyToID("_PhotoSky");
        static readonly int PropRealSkyYaw = Shader.PropertyToID("_CRRealSkyYaw");
        static readonly int PropRealSkyGrade = Shader.PropertyToID("_CRSkyGrade");
        static readonly int PropGlobalSkyTop = Shader.PropertyToID("_CRSkyTopColor");
        static readonly int PropGlobalSkyHorizon = Shader.PropertyToID("_CRSkyHorizonColor");
        static readonly int PropGlobalGroundColor = Shader.PropertyToID("_CRGroundColor");

        struct WorldMood
        {
            public Color SkyTop;
            public float SkyTopBlend;
            public Color SkyHorizon;
            public float SkyHorizonBlend;
            public Color SkyBottom;
            public float SkyBottomBlend;
            public float HorizonSharpness;

            public float SunPitch;
            public float SunYaw;
            public Color SunColor;
            public Color SkySunColor;
            public float SunIntensity;
            public float SunSize;
            public float ShadowStrength;

            public Color CloudColor;
            public float CloudCover;
            public float CloudScale;
            public float CloudSpeed;
            public float BelowDetail;
            public Color BelowAccentColor;

            public Color AmbientSky;
            public Color AmbientEquator;
            public bool HasAmbientGround;
            public Color AmbientGround;
            public float AmbientScale;
            public float FogStart;
            public float FogEnd;

            public TonemappingMode Tonemapping;

            public float BloomThreshold;
            public float BloomIntensity;
            public float BloomScatter;
            public Color BloomTint;

            public float PostExposure;
            public float Contrast;
            public float Saturation;
            public Color ColorFilter;

            public float Temperature;
            public float Tint;

            public float VignetteIntensity;
            public float VignetteSmoothness;
            public Color VignetteColor;

            public bool UsePhotoSky;
            public float SkySunU;
            public Vector3 SkyGrade;
        }

        static TrackDefinition _lastDef;
        static bool _hasBaseMood;
        static WorldMood _baseMood;
        static Color _baseTopColor;
        static Color _baseHorizonColor;
        static Color _baseBottomColor;
        static Camera _lastCam;
        static Light _lastSun;
        static LookTier _lastTier = LookTier.Classic;
        static bool _realActive;
        static WaypointTrack _lastWaypoints;

        static bool _moodSetParsed;
        static bool _moodSetLogged;
        static string _moodSetSpec;

        static WeatherKind _appliedWeatherKind;
        static float _appliedLightShift;
        static float _appliedWeatherIntensity = -1f;
        static float _appliedWeatherWetness = -1f;
        static float _appliedLightningFlash = -1f;

        /// <summary>The active world's theme (defaults to SunnyMeadow before Apply runs).</summary>
        public static TrackTheme CurrentTheme
        {
            get { return _lastDef != null ? _lastDef.Theme : TrackTheme.SunnyMeadow; }
        }

        static Material _skyMat;
        static GameObject _volumeGo;
        static Volume _volume;
        static VolumeProfile _runtimeProfile;
        static Tonemapping _volTonemapping;
        static Bloom _volBloom;
        static ColorAdjustments _volColorAdj;
        static WhiteBalance _volWhiteBalance;
        static Vignette _volVignette;
        static GameObject _probeGo;
        static ReflectionProbe _probe;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _lastDef = null;
            _hasBaseMood = false;
            _lastCam = null;
            _lastSun = null;
            _lastTier = LookTier.Classic;
            _realActive = false;
            _lastWaypoints = null;
            _moodSetParsed = false;
            _moodSetLogged = false;
            _moodSetSpec = null;
            _appliedWeatherKind = WeatherKind.Clear;
            _appliedWeatherIntensity = -1f;
            _appliedWeatherWetness = -1f;
            _appliedLightningFlash = -1f;
            _skyMat = null;
            _volumeGo = null;
            _volume = null;
            _runtimeProfile = null;
            _volTonemapping = null;
            _volBloom = null;
            _volColorAdj = null;
            _volWhiteBalance = null;
            _volVignette = null;
            _probeGo = null;
            _probe = null;
        }

        /// <summary>
        /// Computes generous world bounds for the reflection probe from the built track or arena
        /// renderers, falling back to the track waypoints if no renderers are present.
        /// </summary>
        public static Bounds ComputeWorldBounds(Transform root, WaypointTrack waypoints = null)
        {
            _lastWaypoints = waypoints;
            bool hasBounds = false;
            Bounds bounds = default(Bounds);

            if (root != null)
            {
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r == null) continue;
                    if (!hasBounds)
                    {
                        bounds = r.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(r.bounds);
                    }
                }
            }

            if (!hasBounds && waypoints != null && waypoints.Count > 0)
            {
                bounds = new Bounds(waypoints.Point(0), Vector3.zero);
                for (int i = 1; i < waypoints.Count; i++)
                    bounds.Encapsulate(waypoints.Point(i));
                bounds.Expand(new Vector3(120f, 60f, 120f));
                hasBounds = true;
            }

            if (!hasBounds)
                bounds = new Bounds(Vector3.zero, new Vector3(400f, 120f, 400f));

            Vector3 size = bounds.size;
            size.x = Mathf.Max(size.x + 40f, 200f);
            size.y = Mathf.Max(size.y + 40f, 120f);
            size.z = Mathf.Max(size.z + 40f, 200f);
            bounds.size = size;
            return bounds;
        }

        public static void Apply(TrackDefinition def, Camera cam, Light sun, Bounds worldBounds)
        {
            if (def == null) return;

            if (!ReferenceEquals(def, _lastDef))
            {
                _lastDef = def;
                SkidMarks.Clear();
                WaterWakeMarks.Clear();
            }

            GraphicsLevel level = LookSettings.Level;
            LookTier tier = LookSettings.TierOf(level);
            _lastTier = tier;
            _lastCam = cam;
            _lastSun = sun;

            NoisePicture.Ensure();
            GraphicsQuality.Apply(level);

            bool realActive = RealLook.ActiveFor(def);
            _realActive = realActive;
            if (realActive)
                RealLook.EnsureSkyFor(def);

            WorldMood mood = realActive ? RealMood(def) : MoodFor(def);
            if (realActive)
                ApplyMoodSetOverrides(ref mood);
            _baseMood = mood;
            _baseTopColor = Color.Lerp(def.Sky, mood.SkyTop, mood.SkyTopBlend);
            _baseHorizonColor = Color.Lerp(Palette.Lighter(def.Sky, 0.25f), mood.SkyHorizon, mood.SkyHorizonBlend);
            _baseBottomColor = Color.Lerp(Palette.Darker(def.Ground, 0.25f), mood.SkyBottom, mood.SkyBottomBlend);
            _hasBaseMood = true;

            if (tier == LookTier.Classic)
            {
                // Light tier: gradient sky with soft clouds + mood lighting & fog, but zero
                // full-screen post-processing, zero reflection probe, zero ambient particles,
                // zero skid marks, and blob vehicle shadows instead of a full shadow map pass.
                DestroyRuntimeObjects();
                HeadLights.Disable();
                SkidMarks.Clear();
                WaterWakeMarks.Clear();

                EnsureSkyMaterial();
                ApplyMoodWithWeather(true);

                if (cam != null)
                {
                    cam.clearFlags = _skyMat != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                    GraphicsQuality.ApplyToCamera(cam, level);
                }

                Weather.PushShaderGlobals();
                if (Application.isPlaying)
                    WeatherFX.Sync(cam);
                return;
            }

            // ---- Sun, Skybox, Ambient, Fog & Post-Processing (blended with active weather) --
            EnsureSkyMaterial();
            ApplyVolume(mood, tier);
            ApplyMoodWithWeather(true);

            // ---- Camera --------------------------------------------------------------------
            if (cam != null)
            {
                cam.clearFlags = _skyMat != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                GraphicsQuality.ApplyToCamera(cam, level);
            }

            // ---- Reflection Probe ----------------------------------------------------------
            // Rendered once after sky, sun and fog are in place so glossy car paint and glass
            // reflect the world's sky gradient at negligible runtime cost.
            if (realActive && cam != null)
                RealLook.UpdatePuddles(cam.transform.position);
            HeadLights.Sync(def, realActive, tier);
            ApplyReflectionProbe(worldBounds);

            // ---- Ambient & Weather Particles -----------------------------------------------
            AmbientWorldFX.Apply(def.Theme, cam, tier);
            Weather.PushShaderGlobals();
            if (Application.isPlaying)
                WeatherFX.Sync(cam);
        }

        /// <summary>
        /// Goes from Medium to High or back in the world that is there: only the way it is drawn differs,
        /// so this is cheap enough for the middle of a race.
        /// </summary>
        public static void ApplyLevel()
        {
            GraphicsLevel level = LookSettings.Level;
            GraphicsQuality.Apply(level);
            GraphicsQuality.ApplyToCamera(_lastCam, level);
            LimitView();
            // The sun of the race, or the lamp of the garage while that is open.
            Light sun = RenderSettings.sun != null ? RenderSettings.sun : _lastSun;
            if (sun != null) sun.shadows = GraphicsQuality.SunShadows;
        }

        /// <summary>
        /// Worlds whose haze ends near and has the colour of the sky behind it: what lies past its end cannot be
        /// seen. In the others hills, towers and the dark rocks of the mine still stand out against the sky there.
        /// </summary>
        internal static bool HazeHidesAll(TrackTheme theme)
        {
            return theme == TrackTheme.Swamp || theme == TrackTheme.Forest;
        }

        /// <summary>
        /// Low and Medium do not draw what the haze hides completely (Croc Creek: a seventh of the time of a picture
        /// on a Mali-G76). The limit follows the weather. Also called when the menu gives the camera back.
        /// </summary>
        internal static void LimitView()
        {
            if (_lastCam == null) return;
            bool limit = _lastDef != null && HazeHidesAll(_lastDef.Theme) && LookSettings.Level <= GraphicsLevel.Medium;
            _lastCam.farClipPlane = limit
                ? Mathf.Min(FarthestView, RenderSettings.fogEndDistance + PastTheHaze)
                : FarthestView;
        }

        /// <summary>
        /// Updates live sun, skybox, ambient, fog and post-processing from <see cref="Weather"/>
        /// without rebuilding volumes or reflection probes. Zero per-frame allocations.
        /// </summary>
        public static void UpdateWeather()
        {
            if (!_hasBaseMood || _lastDef == null) return;
            ApplyMoodWithWeather(false);
        }

        static void ApplyMoodWithWeather(bool force)
        {
            WeatherKind wKind = Weather.Active ? Weather.Kind : WeatherKind.Clear;
            float wInt = Weather.Active ? Mathf.Clamp01(Weather.Intensity) : 0f;
            float wWet = Weather.Active && _lastTier != LookTier.Classic ? Mathf.Clamp01(Weather.Wetness) : 0f;
            float wFlash = Weather.Active && _lastTier != LookTier.Classic ? Mathf.Clamp01(Weather.LightningFlash) : 0f;

            if (!force
                && Mathf.Abs(_appliedLightShift - Weather.LightShift) < .0005f
                && wKind == _appliedWeatherKind
                && Mathf.Abs(wInt - _appliedWeatherIntensity) < 0.0005f
                && Mathf.Abs(wWet - _appliedWeatherWetness) < 0.0005f
                && Mathf.Abs(wFlash - _appliedLightningFlash) < 0.0005f)
            {
                return;
            }

            _appliedLightShift = Weather.LightShift;
            _appliedWeatherKind = wKind;
            _appliedWeatherIntensity = wInt;
            _appliedWeatherWetness = wWet;
            _appliedLightningFlash = wFlash;

            TrackDefinition def = _lastDef;
            WorldMood mood = _baseMood;
            Color topColor = _baseTopColor;
            Color horizonColor = _baseHorizonColor;
            Color bottomColor = _baseBottomColor;

            Color sunColor = mood.SunColor;
            Color skySunColor = mood.SkySunColor;
            float sunIntensity = mood.SunIntensity;
            float shadowStrength = mood.ShadowStrength;

            Color cloudColor = mood.CloudColor;
            float cloudCover = mood.CloudCover;
            float cloudSpeed = mood.CloudSpeed;
            float overcast = 0f;

            Color ambSky = mood.AmbientSky;
            Color ambEq = mood.AmbientEquator;
            float ambScale = mood.AmbientScale;
            float fogStart = mood.FogStart;
            float fogEnd = mood.FogEnd;

            float postExposure = mood.PostExposure;
            float contrast = mood.Contrast;
            float saturation = mood.Saturation;
            float temperature = mood.Temperature;

            bool isNightOrCave = def.NightFactory || def.Theme == TrackTheme.NeonCity
                              || def.Theme == TrackTheme.Mine
                              || (_realActive && def.Name == "Neon Moto GP");

            if (wInt > 0.001f)
            {
                switch (wKind)
                {
                    case WeatherKind.Rain:
                        bool realNightCityRain = _realActive && isNightOrCave;
                        Color rainTop = realNightCityRain
                            ? new Color(0.05f, 0.06f, 0.14f)
                            : (isNightOrCave ? new Color(0.03f, 0.05f, 0.13f) : new Color(0.24f, 0.34f, 0.47f));
                        Color rainHor = realNightCityRain
                            ? new Color(0.14f, 0.14f, 0.25f)
                            : (isNightOrCave ? new Color(0.10f, 0.14f, 0.26f) : new Color(0.52f, 0.60f, 0.69f));
                        Color rainCloud = realNightCityRain
                            ? new Color(0.16f, 0.16f, 0.28f)
                            : (isNightOrCave ? new Color(0.15f, 0.19f, 0.33f) : new Color(0.64f, 0.70f, 0.78f));

                        topColor = Color.Lerp(topColor, rainTop, wInt * (realNightCityRain ? 0.40f : 0.78f));
                        horizonColor = Color.Lerp(horizonColor, rainHor, wInt * (realNightCityRain ? 0.35f : 0.74f));
                        bottomColor = Color.Lerp(bottomColor, Palette.Darker(rainHor, 0.45f), wInt * 0.45f);
                        cloudColor = Color.Lerp(cloudColor, rainCloud, wInt * 0.80f);
                        cloudCover = Mathf.Lerp(cloudCover, Mathf.Max(cloudCover, 0.78f), wInt);
                        cloudSpeed *= Mathf.Lerp(1f, 1.75f, wInt);
                        overcast = wInt * 0.70f;

                        sunColor = Color.Lerp(sunColor, new Color(0.84f, 0.90f, 0.99f), wInt * 0.65f);
                        if (!(_realActive && isNightOrCave))
                            skySunColor = Color.Lerp(skySunColor, new Color(0.76f, 0.84f, 0.95f), wInt * 0.65f);
                        sunIntensity *= Mathf.Lerp(1f, isNightOrCave ? 0.84f : 0.66f, wInt);
                        shadowStrength *= Mathf.Lerp(1f, 0.60f, wInt);

                        ambSky = Color.Lerp(ambSky, realNightCityRain
                            ? new Color(0.32f, 0.36f, 0.60f)
                            : (isNightOrCave ? new Color(0.22f, 0.29f, 0.50f) : new Color(0.42f, 0.52f, 0.68f)),
                            wInt * (realNightCityRain ? 0.30f : 0.65f));
                        ambEq = Color.Lerp(ambEq, realNightCityRain
                            ? new Color(0.28f, 0.25f, 0.42f)
                            : (isNightOrCave ? new Color(0.18f, 0.22f, 0.36f) : new Color(0.52f, 0.58f, 0.66f)),
                            wInt * (realNightCityRain ? 0.30f : 0.65f));
                        ambScale *= Mathf.Lerp(1f, realNightCityRain ? 0.98f : 0.94f, wInt);

                        fogStart *= Mathf.Lerp(1f, realNightCityRain ? 0.86f : 0.46f, wInt);
                        fogEnd *= Mathf.Lerp(1f, realNightCityRain ? 0.88f : 0.50f, wInt);
                        postExposure -= wInt * (realNightCityRain ? 0.01f : (isNightOrCave ? 0.03f : 0.06f));
                        saturation -= wInt * 4f;
                        temperature -= wInt * 5f;
                        break;

                    case WeatherKind.Storm:
                        Color stormTop = isNightOrCave ? new Color(0.02f, 0.03f, 0.09f) : new Color(0.11f, 0.16f, 0.25f);
                        Color stormHor = isNightOrCave ? new Color(0.07f, 0.10f, 0.20f) : new Color(0.34f, 0.41f, 0.50f);
                        Color stormCloud = isNightOrCave ? new Color(0.10f, 0.13f, 0.24f) : new Color(0.38f, 0.44f, 0.54f);

                        topColor = Color.Lerp(topColor, stormTop, wInt * 0.88f);
                        horizonColor = Color.Lerp(horizonColor, stormHor, wInt * 0.84f);
                        bottomColor = Color.Lerp(bottomColor, Palette.Darker(stormHor, 0.55f), wInt * 0.55f);
                        cloudColor = Color.Lerp(cloudColor, stormCloud, wInt * 0.88f);
                        cloudCover = Mathf.Lerp(cloudCover, 0.92f, wInt);
                        cloudSpeed *= Mathf.Lerp(1f, 2.5f, wInt);
                        overcast = wInt * 0.92f;

                        sunColor = Color.Lerp(sunColor, new Color(0.76f, 0.84f, 0.96f), wInt * 0.78f);
                        if (!(_realActive && isNightOrCave))
                            skySunColor = Color.Lerp(skySunColor, new Color(0.66f, 0.74f, 0.88f), wInt * 0.80f);
                        sunIntensity = Mathf.Max(sunIntensity * Mathf.Lerp(1f, isNightOrCave ? 0.76f : 0.48f, wInt), isNightOrCave ? 0.58f : 0.72f);
                        shadowStrength *= Mathf.Lerp(1f, 0.46f, wInt);

                        ambSky = Color.Lerp(ambSky, new Color(0.32f, 0.40f, 0.55f), wInt * 0.75f);
                        ambEq = Color.Lerp(ambEq, new Color(0.38f, 0.44f, 0.52f), wInt * 0.75f);
                        ambScale = Mathf.Max(ambScale * Mathf.Lerp(1f, 0.86f, wInt), 0.55f);

                        fogStart *= Mathf.Lerp(1f, 0.36f, wInt);
                        fogEnd *= Mathf.Lerp(1f, 0.40f, wInt);
                        postExposure -= wInt * 0.10f;
                        contrast += wInt * 3f;
                        saturation -= wInt * 6f;
                        temperature -= wInt * 8f;
                        break;

                    case WeatherKind.Dust:
                        bool isMesa = def.Theme == TrackTheme.Mesa;
                        Color dustTop = isMesa ? new Color(0.62f, 0.40f, 0.28f) : new Color(0.66f, 0.54f, 0.36f);
                        Color dustHor = isMesa ? new Color(0.86f, 0.56f, 0.38f) : new Color(0.90f, 0.74f, 0.48f);
                        Color dustCloud = isMesa ? new Color(0.82f, 0.58f, 0.44f) : new Color(0.92f, 0.80f, 0.58f);

                        topColor = Color.Lerp(topColor, dustTop, wInt * 0.74f);
                        horizonColor = Color.Lerp(horizonColor, dustHor, wInt * 0.84f);
                        cloudColor = Color.Lerp(cloudColor, dustCloud, wInt * 0.70f);
                        cloudCover = Mathf.Lerp(cloudCover, Mathf.Max(cloudCover, 0.55f), wInt);
                        cloudSpeed *= Mathf.Lerp(1f, 2.1f, wInt);
                        overcast = wInt * 0.58f;

                        sunColor = Color.Lerp(sunColor, new Color(1.00f, 0.84f, 0.58f), wInt * 0.70f);
                        sunIntensity *= Mathf.Lerp(1f, 0.78f, wInt);
                        shadowStrength *= Mathf.Lerp(1f, 0.65f, wInt);

                        ambSky = Color.Lerp(ambSky, dustHor, wInt * 0.55f);
                        ambEq = Color.Lerp(ambEq, dustHor, wInt * 0.65f);
                        fogStart *= Mathf.Lerp(1f, 0.24f, wInt);
                        fogEnd *= Mathf.Lerp(1f, 0.30f, wInt);
                        temperature += wInt * 9f;
                        saturation -= wInt * 3f;
                        break;

                    case WeatherKind.Snow:
                        Color snowTop = new Color(0.46f, 0.59f, 0.76f);
                        Color snowHor = new Color(0.80f, 0.86f, 0.93f);
                        Color snowCloud = new Color(0.88f, 0.92f, 0.97f);

                        topColor = Color.Lerp(topColor, snowTop, wInt * 0.72f);
                        horizonColor = Color.Lerp(horizonColor, snowHor, wInt * 0.78f);
                        cloudColor = Color.Lerp(cloudColor, snowCloud, wInt * 0.75f);
                        cloudCover = Mathf.Lerp(cloudCover, Mathf.Max(cloudCover, 0.80f), wInt);
                        cloudSpeed *= Mathf.Lerp(1f, 1.55f, wInt);
                        overcast = wInt * 0.62f;

                        sunColor = Color.Lerp(sunColor, new Color(0.92f, 0.96f, 1.00f), wInt * 0.60f);
                        sunIntensity *= Mathf.Lerp(1f, 0.74f, wInt);
                        shadowStrength *= Mathf.Lerp(1f, 0.62f, wInt);

                        ambSky = Color.Lerp(ambSky, new Color(0.62f, 0.74f, 0.90f), wInt * 0.55f);
                        ambEq = Color.Lerp(ambEq, snowHor, wInt * 0.55f);
                        ambScale *= Mathf.Lerp(1f, 1.08f, wInt);

                        fogStart *= Mathf.Lerp(1f, 0.34f, wInt);
                        fogEnd *= Mathf.Lerp(1f, 0.38f, wInt);
                        temperature -= wInt * 5f;
                        saturation -= wInt * 3f;
                        break;

                    case WeatherKind.Fog:
                        bool isSwamp = def.Theme == TrackTheme.Swamp;
                        Color fogHor = isSwamp ? new Color(0.66f, 0.73f, 0.66f) : new Color(0.76f, 0.82f, 0.87f);
                        Color fogTop = isSwamp ? new Color(0.46f, 0.54f, 0.52f) : new Color(0.56f, 0.64f, 0.72f);

                        topColor = Color.Lerp(topColor, fogTop, wInt * 0.74f);
                        horizonColor = Color.Lerp(horizonColor, fogHor, wInt * 0.84f);
                        cloudCover = Mathf.Lerp(cloudCover, Mathf.Max(cloudCover, 0.74f), wInt);
                        overcast = wInt * 0.55f;

                        sunIntensity *= Mathf.Lerp(1f, 0.72f, wInt);
                        shadowStrength *= Mathf.Lerp(1f, 0.56f, wInt);
                        ambSky = Color.Lerp(ambSky, fogHor, wInt * 0.52f);
                        ambEq = Color.Lerp(ambEq, fogHor, wInt * 0.62f);

                        fogStart *= Mathf.Lerp(1f, 0.18f, wInt);
                        fogEnd *= Mathf.Lerp(1f, 0.25f, wInt);
                        saturation -= wInt * 5f;
                        break;
                }
            }

            // Blend from the authored mood every time, never from the previous
            // frame. Night keeps enough diffuse light to read the road and walls.
            float shift = Weather.Active ? Weather.LightShift : 0;
            if (shift > 0 && isNightOrCave)
            {
                sunIntensity *= 1 - .32f*shift;
                ambSky = Color.Lerp(ambSky,new Color(.26f,.37f,.68f),.44f*shift);
                sunColor = Color.Lerp(sunColor,new Color(.43f,.61f,1),.6f*shift);
                postExposure -= .22f*shift;
            }
            else if (shift > 0)
            {
                float dusk = Mathf.SmoothStep(0,1,shift*2);
                float night = Mathf.SmoothStep(0,1,(shift-.45f)/.55f);
                Color Sky(Color original,Color evening,Color moon) =>
                    Color.Lerp(Color.Lerp(original,evening,dusk),moon,night);
                topColor = Sky(topColor,new Color(.34f,.27f,.60f),new Color(.018f,.038f,.13f));
                horizonColor = Sky(horizonColor,new Color(1,.56f,.26f),new Color(.18f,.27f,.48f));
                bottomColor = Color.Lerp(bottomColor,horizonColor,.7f*shift);
                cloudColor = Sky(cloudColor,new Color(.96f,.59f,.47f),new Color(.19f,.24f,.4f));
                sunColor = Sky(sunColor,new Color(1,.76f,.53f),new Color(.56f,.71f,1));
                skySunColor = Sky(skySunColor,new Color(1,.65f,.31f),new Color(.49f,.62f,.9f));
                sunIntensity *= 1 - .50f*shift;
                ambSky = Sky(ambSky,new Color(.72f,.58f,.61f),new Color(.35f,.46f,.7f));
                ambEq = Sky(ambEq,new Color(.76f,.52f,.41f),new Color(.29f,.37f,.53f));
                overcast = Mathf.Lerp(overcast,1,Mathf.Min(1,shift*1.7f));
                postExposure -= shift*.21f;
                temperature += dusk*9f-night*19f;
            }

            // Soft non-strobing storm lightning lift (strictly 0 when reduced effects are on).
            if (wFlash > 0.001f)
            {
                sunIntensity += wFlash * 0.52f;
                sunColor = Color.Lerp(sunColor, new Color(0.86f, 0.92f, 1.00f), wFlash * 0.55f);
                ambSky = Color.Lerp(ambSky, new Color(0.62f, 0.74f, 0.96f), wFlash * 0.35f);
                horizonColor = Color.Lerp(horizonColor, new Color(0.68f, 0.76f, 0.92f), wFlash * 0.24f);
                postExposure += wFlash * 0.12f;
            }

            // ---- Sun -----------------------------------------------------------------------
            Quaternion sunRot = Quaternion.Euler(mood.SunPitch, mood.SunYaw, 0f);
            Vector3 toSun = -(sunRot * Vector3.forward);
            if (_lastSun != null)
            {
                _lastSun.transform.rotation = sunRot;
                _lastSun.color = sunColor;
                _lastSun.intensity = sunIntensity;
                _lastSun.shadows = GraphicsQuality.SunShadows;
                _lastSun.shadowStrength = _lastTier == LookTier.Classic ? 0f : shadowStrength;
                _lastSun.useColorTemperature = false;
                RenderSettings.sun = _lastSun;
            }

            // ---- Skybox --------------------------------------------------------------------
            if (_skyMat != null)
            {
                _skyMat.SetColor(PropTopColor, topColor);
                _skyMat.SetColor(PropHorizonColor, horizonColor);
                _skyMat.SetColor(PropBottomColor, bottomColor);
                _skyMat.SetFloat(PropHorizonSharpness, mood.HorizonSharpness);
                _skyMat.SetVector(PropSunDirection, new Vector4(toSun.x, toSun.y, toSun.z, 0f));
                _skyMat.SetColor(PropSunColor, skySunColor);
                _skyMat.SetFloat(PropSunSize, mood.SunSize);
                _skyMat.SetColor(PropCloudColor, cloudColor);
                _skyMat.SetFloat(PropCloudCover, cloudCover);
                _skyMat.SetFloat(PropCloudScale, mood.CloudScale);
                _skyMat.SetFloat(PropCloudSpeed, cloudSpeed);
                _skyMat.SetFloat(PropOvercast, overcast);
                _skyMat.SetFloat(PropLightningFlash, wFlash * 0.65f);
                _skyMat.SetFloat(PropBelowDetail, mood.BelowDetail);
                _skyMat.SetColor(PropBelowAccentColor, mood.BelowAccentColor);
                _skyMat.SetFloat(PropPhotoSky, (_realActive && mood.UsePhotoSky) ? 1f : 0f);
                RenderSettings.skybox = _skyMat;
            }

            if (_realActive)
            {
                // Align the photo sky's sun U with the directional light's compass direction.
                float photoSunU = mood.SkySunU > 0.001f ? mood.SkySunU : 0.595f;
                float sunAzimuthU = Mathf.Atan2(toSun.x, toSun.z) / (2f * Mathf.PI);
                Shader.SetGlobalFloat(PropRealSkyYaw, Mathf.Repeat(photoSunU - sunAzimuthU, 1f));
                Shader.SetGlobalVector(PropRealSkyGrade, new Vector4(mood.SkyGrade.x, mood.SkyGrade.y, mood.SkyGrade.z, 0f));
            }
            else
            {
                Shader.SetGlobalVector(PropRealSkyGrade, Vector4.zero);
            }

            // Share live sky gradient and world ground bounce colour with water, puddles & Crafted reflector fill.
            Shader.SetGlobalColor(PropGlobalSkyTop, new Color(topColor.r, topColor.g, topColor.b, 1f));
            Shader.SetGlobalColor(PropGlobalSkyHorizon, new Color(horizonColor.r, horizonColor.g, horizonColor.b, 1f));
            Color groundBounceCol = mood.HasAmbientGround
                ? Color.Lerp(def.Ground, mood.AmbientGround, 0.45f)
                : def.Ground;
            Shader.SetGlobalColor(PropGlobalGroundColor, new Color(groundBounceCol.r, groundBounceCol.g, groundBounceCol.b, 1f));

            // ---- Ambient & Fog -------------------------------------------------------------
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSky * ambScale;
            RenderSettings.ambientEquatorColor = ambEq * ambScale;
            if (mood.HasAmbientGround)
            {
                RenderSettings.ambientGroundColor = mood.AmbientGround * ambScale;
            }
            else
            {
                bool isGreenWorld = def.Theme == TrackTheme.SunnyMeadow || def.Theme == TrackTheme.Forest
                                 || def.Theme == TrackTheme.Farm || def.Theme == TrackTheme.Swamp;
                bool useBottomBounce = isGreenWorld || def.Vehicle.IsWater() || def.Vehicle == VehicleType.Plane;
                RenderSettings.ambientGroundColor = (useBottomBounce
                    ? Palette.Darker(bottomColor, 0.30f)
                    : Palette.Darker(def.Ground, 0.45f)) * ambScale;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = horizonColor;
            RenderSettings.fogStartDistance = Mathf.Max(14f, fogStart);
            // Even in the thickest weather a driver at full speed sees about four seconds of road.
            RenderSettings.fogEndDistance = Mathf.Max(ThickestFogEnd, RenderSettings.fogStartDistance + 40f, fogEnd);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            if (_lastCam != null)
                _lastCam.backgroundColor = horizonColor;
            LimitView();

            // ---- Live Post-Processing Tweaks (zero allocations) ----------------------------
            if (_volColorAdj != null)
            {
                _volColorAdj.postExposure.value = postExposure;
                _volColorAdj.contrast.value = contrast;
                _volColorAdj.saturation.value = saturation;
            }
            if (_volWhiteBalance != null)
            {
                _volWhiteBalance.temperature.value = temperature;
            }
        }

        /// <summary>Destroys all runtime objects owned by WorldLook and clears cached state.</summary>
        public static void Cleanup()
        {
            DestroyRuntimeObjects();
            HeadLights.Cleanup();
            WeatherFX.Cleanup();
            SkidMarks.Clear();
            WaterWakeMarks.Clear();
            FastFinish.Off();
            GraphicsQuality.Reset();
            Shader.SetGlobalColor(PropGlobalSkyTop, Color.clear);
            Shader.SetGlobalColor(PropGlobalSkyHorizon, Color.clear);
            Shader.SetGlobalColor(PropGlobalGroundColor, Color.clear);
            Shader.SetGlobalVector(PropRealSkyGrade, Vector4.zero);
            RenderSettings.skybox = null;
            _lastDef = null;
            LimitView();
            _lastCam = null;
            _lastSun = null;
            _realActive = false;
            _lastWaypoints = null;
            _hasBaseMood = false;
            _appliedWeatherIntensity = -1f;
        }

        static Material EnsureSkyMaterial()
        {
            if (_skyMat != null) return _skyMat;

            var template = Resources.Load<Material>(SkyTemplatePath);
            if (template != null)
            {
                _skyMat = new Material(template) { name = "CR_Sky_Runtime" };
                return _skyMat;
            }

            Shader shader = Shader.Find(SkyShaderName);
            if (shader != null)
            {
                _skyMat = new Material(shader) { name = "CR_Sky_Runtime" };
                return _skyMat;
            }

            Debug.LogWarning("[WorldLook] Missing CR_Sky template and GradientSky shader.");
            return null;
        }

        static void ApplyVolume(WorldMood mood, LookTier tier)
        {
            if (_volumeGo == null || _volume == null)
            {
                _volumeGo = new GameObject("CR_WorldLookVolume");
                _volumeGo.layer = 0;
                _volume = _volumeGo.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.weight = 1f;
                _volume.priority = 10f;
                // Re-register so priority 10 takes effect immediately even in edit mode without Update().
                VolumeManager.instance.Unregister(_volume);
                VolumeManager.instance.Register(_volume);
            }

            if (_runtimeProfile == null)
            {
                var template = Resources.Load<VolumeProfile>(ProfileTemplatePath);
                if (template != null)
                {
                    _runtimeProfile = CloneProfileDeep(template);
                }
                else
                {
                    _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                    _runtimeProfile.name = "CR_LookProfile_Runtime";
                }
            }

            _volume.sharedProfile = _runtimeProfile;
            _volume.enabled = true;

            bool highQuality = tier == LookTier.Best;

            _volTonemapping = GetOrAdd<Tonemapping>(_runtimeProfile);
            _volTonemapping.active = true;
            _volTonemapping.mode.overrideState = true;
            _volTonemapping.mode.value = mood.Tonemapping;

            _volBloom = GetOrAdd<Bloom>(_runtimeProfile);
            _volBloom.active = true;
            _volBloom.threshold.overrideState = true;
            _volBloom.threshold.value = mood.BloomThreshold;
            _volBloom.intensity.overrideState = true;
            _volBloom.intensity.value = mood.BloomIntensity;
            _volBloom.scatter.overrideState = true;
            _volBloom.scatter.value = mood.BloomScatter;
            _volBloom.tint.overrideState = true;
            _volBloom.tint.value = mood.BloomTint;
            _volBloom.clamp.overrideState = true;
            _volBloom.clamp.value = 60f; // one broken pixel must not turn the whole picture white
            _volBloom.highQualityFiltering.overrideState = true;
            _volBloom.highQualityFiltering.value = highQuality;
            _volBloom.downscale.overrideState = true;
            _volBloom.downscale.value = highQuality ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter;

            _volColorAdj = GetOrAdd<ColorAdjustments>(_runtimeProfile);
            _volColorAdj.active = true;
            _volColorAdj.postExposure.overrideState = true;
            _volColorAdj.postExposure.value = mood.PostExposure;
            _volColorAdj.contrast.overrideState = true;
            _volColorAdj.contrast.value = mood.Contrast;
            _volColorAdj.saturation.overrideState = true;
            _volColorAdj.saturation.value = mood.Saturation;
            _volColorAdj.colorFilter.overrideState = true;
            _volColorAdj.colorFilter.value = mood.ColorFilter;

            _volWhiteBalance = GetOrAdd<WhiteBalance>(_runtimeProfile);
            _volWhiteBalance.active = true;
            _volWhiteBalance.temperature.overrideState = true;
            _volWhiteBalance.temperature.value = mood.Temperature;
            _volWhiteBalance.tint.overrideState = true;
            _volWhiteBalance.tint.value = mood.Tint;

            _volVignette = GetOrAdd<Vignette>(_runtimeProfile);
            _volVignette.active = true;
            _volVignette.color.overrideState = true;
            _volVignette.color.value = mood.VignetteColor;
            _volVignette.intensity.overrideState = true;
            _volVignette.intensity.value = mood.VignetteIntensity;
            _volVignette.smoothness.overrideState = true;
            _volVignette.smoothness.value = mood.VignetteSmoothness;
            _volVignette.rounded.overrideState = true;
            _volVignette.rounded.value = false;
        }

        static void ApplyReflectionProbe(Bounds worldBounds)
        {
            if (!QualitySettings.realtimeReflectionProbes)
            {
                if (_probeGo != null)
                {
                    Build.SafeDestroy(_probeGo);
                    _probeGo = null;
                    _probe = null;
                }
                return;
            }

            if (_probeGo == null || _probe == null)
            {
                _probeGo = new GameObject("CR_WorldLookProbe");
                _probe = _probeGo.AddComponent<ReflectionProbe>();
            }

            Vector3 probePos = _realActive
                ? FindRealProbePos(_lastDef, worldBounds)
                : new Vector3(
                    worldBounds.center.x,
                    Mathf.Max(worldBounds.center.y, 8f),
                    worldBounds.center.z);
            _probeGo.transform.position = probePos;

            Vector3 size = worldBounds.size;
            size.x = Mathf.Max(size.x, 120f);
            size.y = Mathf.Max(size.y, 80f);
            size.z = Mathf.Max(size.z, 120f);

            _probe.mode = ReflectionProbeMode.Realtime;
            _probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            _probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            _probe.resolution = _realActive ? 256 : 128;
            _probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            _probe.cullingMask = ~0;
            _probe.boxProjection = false;
            _probe.center = worldBounds.center - probePos;
            _probe.size = size;
            _probe.nearClipPlane = 0.5f;
            _probe.farClipPlane = 500f;
            _probe.importance = 10;
            _probe.intensity = 1f;

            _probe.RenderProbe();
        }

        static Vector3 FindRealProbePos(TrackDefinition def, Bounds worldBounds)
        {
            Vector3 center = worldBounds.center;
            Vector3 best = new Vector3(center.x, 0f, center.z);
            float bestDistSq = float.MaxValue;

            WaypointTrack wp = _lastWaypoints;
            if (wp == null && GameDirector.Instance != null && GameDirector.Instance.Track != null)
                wp = GameDirector.Instance.Track.Waypoints;

            if (wp != null && wp.Count > 0)
            {
                for (int i = 0; i < wp.Count; i++)
                {
                    Vector3 p = wp.Point(i);
                    float dx = p.x - center.x;
                    float dz = p.z - center.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        best = p;
                    }
                }
                return new Vector3(best.x, best.y + 3f, best.z);
            }

            if (def != null && def.ControlPoints != null && def.ControlPoints.Length > 0)
            {
                Vector3[] pts = def.ControlPoints;
                int n = pts.Length;
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = pts[i];
                    Vector3 b = pts[(i + 1) % n];
                    float abX = b.x - a.x;
                    float abZ = b.z - a.z;
                    float lenSq = abX * abX + abZ * abZ;
                    float t = lenSq > 1e-4f
                        ? Mathf.Clamp01(((center.x - a.x) * abX + (center.z - a.z) * abZ) / lenSq)
                        : 0f;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    float dx = p.x - center.x;
                    float dz = p.z - center.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        best = p;
                    }
                }
                return new Vector3(best.x, best.y + 3f, best.z);
            }

            return new Vector3(center.x, 3f, center.z);
        }

        // =====================================================================================
        //  REAL-LOOK PER-WORLD & LEVEL-KIND MOOD TABLE (REAL.md sections 13 & 14)
        // =====================================================================================
        static WorldMood RealMood(TrackDefinition def)
        {
            if (def == null) return RealRiversideMood();
            if (def.Theme == TrackTheme.Riverside) return RealRiversideMood();

            // Both night races use the city lighting profile.
            if (def.NightFactory || def.Name == "Neon Moto GP")
                return RealNightCityMood();

            if (def.Vehicle.IsWater())
            {
                if (def.Name == "Thunder Bay" || def.Theme == TrackTheme.SunnyMeadow)
                {
                    // Stormy northern bay: lighter cold silver-blue sky band and +0.6 exposure (RealSky_Storm).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.28f, 0.35f, 0.44f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.62f, 0.70f, 0.78f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.11f, 0.19f, 0.27f), SkyBottomBlend = 0.92f,
                        HorizonSharpness = 2.6f,
                        SunPitch = 34.7f, SunYaw = 42f,
                        SunColor = new Color(0.92f, 0.95f, 1.00f),
                        SkySunColor = new Color(0.94f, 0.97f, 1.02f),
                        SunIntensity = 1.58f, SunSize = 0.060f, ShadowStrength = 0.64f,
                        CloudColor = new Color(0.72f, 0.78f, 0.85f), CloudCover = 0.72f, CloudScale = 2.4f, CloudSpeed = 0.032f,
                        AmbientSky = new Color(0.48f, 0.56f, 0.66f),
                        AmbientEquator = new Color(0.56f, 0.63f, 0.70f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.24f, 0.30f, 0.38f),
                        AmbientScale = 0.88f,
                        FogStart = 55f, FogEnd = 440f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.15f, BloomIntensity = 0.22f, BloomScatter = 0.60f, BloomTint = Color.white,
                        PostExposure = 0.80f, Contrast = 6f, Saturation = -4f, ColorFilter = Color.white,
                        Temperature = -5f, Tint = 0f,
                        VignetteIntensity = 0.13f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.04f, 0.07f, 0.12f),
                        UsePhotoSky = true, SkySunU = 0.469f, SkyGrade = new Vector3(0.14f, 0.92f, 22f / 90f)
                    };
                }

                if (def.Name == "Candy Bay")
                {
                    // Bright coastal confectionery bay: clearer brighter sky (+10-15%) & +0.12 exposure (RealSky_Clear).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.28f, 0.64f, 0.96f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.84f, 0.90f, 0.96f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.16f, 0.48f, 0.68f), SkyBottomBlend = 0.88f,
                        HorizonSharpness = 3.6f,
                        SunPitch = 43.0f, SunYaw = 36f,
                        SunColor = new Color(1.00f, 0.95f, 0.86f),
                        SkySunColor = new Color(1.14f, 1.10f, 1.00f),
                        SunIntensity = 2.20f, SunSize = 0.050f, ShadowStrength = 0.84f,
                        CloudColor = new Color(1.00f, 0.99f, 0.99f), CloudCover = 0.26f, CloudScale = 2.5f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.54f, 0.70f, 0.90f),
                        AmbientEquator = new Color(0.76f, 0.78f, 0.82f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.38f, 0.52f, 0.60f),
                        AmbientScale = 0.84f,
                        FogStart = 90f, FogEnd = 650f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.25f, BloomIntensity = 0.18f, BloomScatter = 0.56f, BloomTint = Color.white,
                        PostExposure = 0.36f, Contrast = 2f, Saturation = 2f, ColorFilter = Color.white,
                        Temperature = 2f, Tint = 0f,
                        VignetteIntensity = 0.09f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.08f, 0.12f, 0.16f),
                        UsePhotoSky = true, SkySunU = 0.600f, SkyGrade = new Vector3(0.02f, 0.48f, 11f / 90f)
                    };
                }

                // Choco Rapids & Sugar Sprint: warm afternoon water, brighter sky & +0.12 exposure (RealSky_Afternoon).
                return new WorldMood
                {
                    SkyTop = new Color(0.32f, 0.64f, 0.94f), SkyTopBlend = 1.0f,
                    SkyHorizon = new Color(0.97f, 0.93f, 0.86f), SkyHorizonBlend = 1.0f,
                    SkyBottom = new Color(0.24f, 0.44f, 0.60f), SkyBottomBlend = 0.88f,
                    HorizonSharpness = 3.8f,
                    SunPitch = 48.0f, SunYaw = 36f,
                    SunColor = new Color(1.00f, 0.93f, 0.80f),
                    SkySunColor = new Color(1.14f, 1.08f, 0.95f),
                    SunIntensity = 2.22f, SunSize = 0.052f, ShadowStrength = 0.84f,
                    CloudColor = new Color(1.00f, 0.98f, 0.96f), CloudCover = 0.24f, CloudScale = 2.5f, CloudSpeed = 0.020f,
                    AmbientSky = new Color(0.56f, 0.69f, 0.86f),
                    AmbientEquator = new Color(0.78f, 0.72f, 0.66f),
                    HasAmbientGround = true,
                    AmbientGround = new Color(0.42f, 0.48f, 0.54f),
                    AmbientScale = 0.84f,
                    FogStart = 90f, FogEnd = 650f,
                    Tonemapping = TonemappingMode.ACES,
                    BloomThreshold = 1.22f, BloomIntensity = 0.18f, BloomScatter = 0.58f, BloomTint = Color.white,
                    PostExposure = 0.34f, Contrast = 2f, Saturation = 2f, ColorFilter = Color.white,
                    Temperature = 3f, Tint = 0f,
                    VignetteIntensity = 0.10f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.10f, 0.10f, 0.12f),
                    UsePhotoSky = true, SkySunU = 0.595f, SkyGrade = new Vector3(0.06f, 0.65f, 13f / 90f)
                };
            }

            if (def.Vehicle == VehicleType.Plane)
            {
                if (def.Name == "Sky Factory" || def.Theme == TrackTheme.RobotFactory)
                {
                    // Sunset skyway above industrial haze: +0.2 exposure (RealSky_Sunset).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.24f, 0.34f, 0.54f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.760f, 0.583f, 0.453f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.28f, 0.30f, 0.30f), SkyBottomBlend = 0.92f,
                        HorizonSharpness = 3.2f,
                        SunPitch = 2.4f, SunYaw = -42f,
                        SunColor = new Color(1.00f, 0.68f, 0.40f),
                        SkySunColor = new Color(1.06f, 0.78f, 0.48f),
                        SunIntensity = 2.30f, SunSize = 0.058f, ShadowStrength = 0.84f,
                        CloudColor = new Color(0.96f, 0.84f, 0.74f), CloudCover = 0.38f, CloudScale = 2.6f, CloudSpeed = 0.020f,
                        BelowDetail = 0.72f, BelowAccentColor = new Color(0.20f, 0.34f, 0.46f),
                        AmbientSky = new Color(0.46f, 0.52f, 0.72f),
                        AmbientEquator = new Color(0.76f, 0.56f, 0.42f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.32f, 0.28f, 0.26f),
                        AmbientScale = 0.90f,
                        FogStart = 110f, FogEnd = 760f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.05f, BloomIntensity = 0.32f, BloomScatter = 0.66f, BloomTint = new Color(1.00f, 0.92f, 0.84f),
                        PostExposure = 0.54f, Contrast = 8f, Saturation = -2f, ColorFilter = Color.white,
                        Temperature = 6f, Tint = 0f,
                        VignetteIntensity = 0.13f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.10f, 0.06f, 0.06f),
                        UsePhotoSky = true, SkySunU = 0.605f, SkyGrade = new Vector3(0.10f, 0.70f, 15f / 90f)
                    };
                }

                // Sky Meadow: clearer brighter sky (+10-15%) and +0.14 exposure (RealSky_Clear).
                return new WorldMood
                {
                    SkyTop = new Color(0.26f, 0.62f, 0.96f), SkyTopBlend = 1.0f,
                    SkyHorizon = new Color(0.84f, 0.90f, 0.96f), SkyHorizonBlend = 1.0f,
                    SkyBottom = new Color(0.30f, 0.48f, 0.32f), SkyBottomBlend = 0.92f,
                    HorizonSharpness = 3.4f,
                    SunPitch = 43.0f, SunYaw = 42f,
                    SunColor = new Color(1.00f, 0.95f, 0.86f),
                    SkySunColor = new Color(1.14f, 1.10f, 1.00f),
                    SunIntensity = 2.30f, SunSize = 0.048f, ShadowStrength = 0.86f,
                    CloudColor = new Color(1.00f, 1.00f, 1.00f), CloudCover = 0.34f, CloudScale = 2.5f, CloudSpeed = 0.020f,
                    BelowDetail = 0.85f, BelowAccentColor = new Color(0.18f, 0.52f, 0.74f),
                    AmbientSky = new Color(0.52f, 0.70f, 0.94f),
                    AmbientEquator = new Color(0.72f, 0.80f, 0.88f),
                    HasAmbientGround = true,
                    AmbientGround = new Color(0.36f, 0.46f, 0.30f),
                    AmbientScale = 0.84f,
                    FogStart = 110f, FogEnd = 760f,
                    Tonemapping = TonemappingMode.ACES,
                    BloomThreshold = 1.25f, BloomIntensity = 0.16f, BloomScatter = 0.56f, BloomTint = Color.white,
                    PostExposure = 0.38f, Contrast = 5f, Saturation = -1f, ColorFilter = Color.white,
                    Temperature = 1f, Tint = 0f,
                    VignetteIntensity = 0.09f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.06f, 0.10f, 0.14f),
                    UsePhotoSky = true, SkySunU = 0.600f, SkyGrade = new Vector3(0.02f, 0.52f, 12f / 90f)
                };
            }

            switch (def.Theme)
            {
                case TrackTheme.SunnyMeadow:
                    // Sunny Meadow, Dirt Rally, Iron Valley: brighter clearer sky (+10-15%) & +0.14 exposure (RealSky_Clear).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.28f, 0.62f, 0.95f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.84f, 0.90f, 0.96f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.28f, 0.38f, 0.22f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.6f,
                        SunPitch = 43.0f, SunYaw = 38f,
                        SunColor = new Color(1.00f, 0.95f, 0.84f),
                        SkySunColor = new Color(1.14f, 1.10f, 0.98f),
                        SunIntensity = 2.35f, SunSize = 0.048f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 1.00f, 1.00f), CloudCover = 0.28f, CloudScale = 2.6f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.52f, 0.69f, 0.92f),
                        AmbientEquator = new Color(0.68f, 0.73f, 0.69f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.34f, 0.40f, 0.24f),
                        AmbientScale = 0.84f,
                        FogStart = 90f, FogEnd = 650f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.22f, BloomIntensity = 0.18f, BloomScatter = 0.56f, BloomTint = Color.white,
                        PostExposure = 0.42f, Contrast = 6f, Saturation = -1f, ColorFilter = Color.white,
                        Temperature = 2f, Tint = 0f,
                        VignetteIntensity = 0.10f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.06f, 0.09f, 0.10f),
                        UsePhotoSky = true, SkySunU = 0.600f, SkyGrade = new Vector3(0.02f, 0.52f, 11f / 90f)
                    };

                case TrackTheme.Farm:
                    // Harvest Fields: golden grain & warm luminous sky (RealSky_Afternoon).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.34f, 0.62f, 0.90f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.96f, 0.92f, 0.84f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.46f, 0.40f, 0.26f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.8f,
                        SunPitch = 48.0f, SunYaw = 54f,
                        SunColor = new Color(1.00f, 0.91f, 0.74f),
                        SkySunColor = new Color(1.12f, 1.04f, 0.88f),
                        SunIntensity = 2.36f, SunSize = 0.052f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 0.98f, 0.94f), CloudCover = 0.24f, CloudScale = 2.5f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.54f, 0.66f, 0.84f),
                        AmbientEquator = new Color(0.72f, 0.67f, 0.56f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.45f, 0.39f, 0.24f),
                        AmbientScale = 0.84f,
                        FogStart = 85f, FogEnd = 600f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.18f, BloomIntensity = 0.20f, BloomScatter = 0.60f, BloomTint = new Color(1.00f, 0.97f, 0.90f),
                        PostExposure = 0.38f, Contrast = 6f, Saturation = -2f, ColorFilter = Color.white,
                        Temperature = 5f, Tint = 0f,
                        VignetteIntensity = 0.11f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.10f, 0.08f, 0.05f),
                        UsePhotoSky = true, SkySunU = 0.595f, SkyGrade = new Vector3(0.10f, 0.78f, 14f / 90f)
                    };

                case TrackTheme.Forest:
                    // Pine Hollow: tall dark firs in forest mist, +0.35 exposure and warm sun patches (RealSky_Mist).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.48f, 0.58f, 0.64f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.80f, 0.82f, 0.80f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.22f, 0.28f, 0.20f), SkyBottomBlend = 0.88f,
                        HorizonSharpness = 2.8f,
                        SunPitch = 44.1f, SunYaw = 48f,
                        SunColor = new Color(1.00f, 0.93f, 0.78f),
                        SkySunColor = new Color(1.04f, 0.99f, 0.88f),
                        SunIntensity = 2.08f, SunSize = 0.056f, ShadowStrength = 0.80f,
                        CloudColor = new Color(0.90f, 0.92f, 0.90f), CloudCover = 0.42f, CloudScale = 2.6f, CloudSpeed = 0.016f,
                        AmbientSky = new Color(0.52f, 0.62f, 0.68f),
                        AmbientEquator = new Color(0.58f, 0.62f, 0.55f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.28f, 0.30f, 0.22f),
                        AmbientScale = 0.85f,
                        FogStart = 28f, FogEnd = 280f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.15f, BloomIntensity = 0.20f, BloomScatter = 0.62f, BloomTint = Color.white,
                        PostExposure = 0.61f, Contrast = 6f, Saturation = -3f, ColorFilter = Color.white,
                        Temperature = 2f, Tint = 0f,
                        VignetteIntensity = 0.13f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.05f, 0.08f, 0.06f),
                        UsePhotoSky = true, SkySunU = 0.618f, SkyGrade = new Vector3(0.24f, 1.0f, 22f / 90f)
                    };

                case TrackTheme.Swamp:
                    // Croc Creek: humid bayou mist, +0.35 exposure and warm sun patches (RealSky_Mist).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.48f, 0.56f, 0.54f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.80f, 0.82f, 0.80f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.20f, 0.24f, 0.18f), SkyBottomBlend = 0.88f,
                        HorizonSharpness = 2.6f,
                        SunPitch = 44.1f, SunYaw = -28f,
                        SunColor = new Color(0.98f, 0.94f, 0.78f),
                        SkySunColor = new Color(1.00f, 0.97f, 0.86f),
                        SunIntensity = 1.90f, SunSize = 0.060f, ShadowStrength = 0.76f,
                        CloudColor = new Color(0.85f, 0.88f, 0.83f), CloudCover = 0.52f, CloudScale = 2.8f, CloudSpeed = 0.014f,
                        AmbientSky = new Color(0.52f, 0.60f, 0.58f),
                        AmbientEquator = new Color(0.56f, 0.59f, 0.50f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.28f, 0.28f, 0.20f),
                        AmbientScale = 0.85f,
                        FogStart = 28f, FogEnd = 280f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.15f, BloomIntensity = 0.20f, BloomScatter = 0.62f, BloomTint = new Color(0.96f, 0.99f, 0.92f),
                        PostExposure = 0.59f, Contrast = 5f, Saturation = -5f, ColorFilter = Color.white,
                        Temperature = 3f, Tint = -1f,
                        VignetteIntensity = 0.14f, VignetteSmoothness = 0.46f, VignetteColor = new Color(0.05f, 0.08f, 0.05f),
                        UsePhotoSky = true, SkySunU = 0.618f, SkyGrade = new Vector3(0.28f, 1.0f, 25f / 90f)
                    };

                case TrackTheme.Dunes:
                    // Sun Dunes: warm sunlit desert haze, slightly clearer brighter sky (RealSky_Afternoon).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.34f, 0.62f, 0.90f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.96f, 0.91f, 0.83f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.70f, 0.58f, 0.38f), SkyBottomBlend = 0.75f,
                        HorizonSharpness = 4.0f,
                        SunPitch = 48.0f, SunYaw = 58f,
                        SunColor = new Color(1.00f, 0.92f, 0.75f),
                        SkySunColor = new Color(1.12f, 1.04f, 0.86f),
                        SunIntensity = 2.42f, SunSize = 0.054f, ShadowStrength = 0.90f,
                        CloudColor = new Color(0.99f, 0.96f, 0.90f), CloudCover = 0.16f, CloudScale = 2.4f, CloudSpeed = 0.016f,
                        AmbientSky = new Color(0.54f, 0.66f, 0.84f),
                        AmbientEquator = new Color(0.76f, 0.68f, 0.54f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.58f, 0.48f, 0.32f),
                        AmbientScale = 0.86f,
                        FogStart = 65f, FogEnd = 460f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.20f, BloomIntensity = 0.20f, BloomScatter = 0.58f, BloomTint = new Color(1.00f, 0.96f, 0.86f),
                        PostExposure = 0.32f, Contrast = 6f, Saturation = -3f, ColorFilter = Color.white,
                        Temperature = 5f, Tint = 0f,
                        VignetteIntensity = 0.11f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.14f, 0.10f, 0.04f),
                        UsePhotoSky = true, SkySunU = 0.595f, SkyGrade = new Vector3(0.14f, 0.95f, 16f / 90f)
                    };

                case TrackTheme.Beach:
                    // Palm Cove: crisp bright tropical coast, brighter azure sky (+10-15%) & +0.14 exposure (RealSky_Clear).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.24f, 0.62f, 0.96f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.84f, 0.90f, 0.96f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.18f, 0.50f, 0.64f), SkyBottomBlend = 0.75f,
                        HorizonSharpness = 3.8f,
                        SunPitch = 43.0f, SunYaw = 34f,
                        SunColor = new Color(1.00f, 0.96f, 0.88f),
                        SkySunColor = new Color(1.14f, 1.11f, 1.02f),
                        SunIntensity = 2.34f, SunSize = 0.046f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 1.00f, 1.00f), CloudCover = 0.24f, CloudScale = 2.4f, CloudSpeed = 0.022f,
                        AmbientSky = new Color(0.52f, 0.71f, 0.94f),
                        AmbientEquator = new Color(0.73f, 0.79f, 0.83f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.52f, 0.48f, 0.36f),
                        AmbientScale = 0.84f,
                        FogStart = 90f, FogEnd = 650f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.26f, BloomIntensity = 0.16f, BloomScatter = 0.54f, BloomTint = Color.white,
                        PostExposure = 0.36f, Contrast = 5f, Saturation = 1f, ColorFilter = Color.white,
                        Temperature = 1f, Tint = 0f,
                        VignetteIntensity = 0.09f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.05f, 0.10f, 0.14f),
                        UsePhotoSky = true, SkySunU = 0.600f, SkyGrade = new Vector3(0.02f, 0.46f, 10f / 90f)
                    };

                case TrackTheme.Mesa:
                    // Red Mesa: clear arid canyon sun, brighter clearer blue sky (RealSky_Clear).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.26f, 0.60f, 0.92f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.84f, 0.89f, 0.94f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.62f, 0.46f, 0.34f), SkyBottomBlend = 0.75f,
                        HorizonSharpness = 4.2f,
                        SunPitch = 43.0f, SunYaw = 64f,
                        SunColor = new Color(1.00f, 0.92f, 0.78f),
                        SkySunColor = new Color(1.12f, 1.04f, 0.90f),
                        SunIntensity = 2.38f, SunSize = 0.052f, ShadowStrength = 0.90f,
                        CloudColor = new Color(0.99f, 0.97f, 0.94f), CloudCover = 0.20f, CloudScale = 2.5f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.52f, 0.66f, 0.88f),
                        AmbientEquator = new Color(0.72f, 0.62f, 0.54f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.52f, 0.36f, 0.26f),
                        AmbientScale = 0.84f,
                        FogStart = 90f, FogEnd = 650f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.22f, BloomIntensity = 0.18f, BloomScatter = 0.56f, BloomTint = Color.white,
                        PostExposure = 0.36f, Contrast = 7f, Saturation = -1f, ColorFilter = Color.white,
                        Temperature = 3f, Tint = 0f,
                        VignetteIntensity = 0.11f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.10f, 0.08f, 0.08f),
                        UsePhotoSky = true, SkySunU = 0.600f, SkyGrade = new Vector3(0.06f, 0.62f, 12f / 90f)
                    };

                case TrackTheme.Volcano:
                    // Ember Ridge & Ash Battalion: warm sunset light on the ground, orange-lit haze,
                    // lifted warm-sunset ambient (~3x) with dark red-brown bounce from below (RealSky_Sunset).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.20f, 0.16f, 0.24f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.76f, 0.45f, 0.24f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.20f, 0.10f, 0.07f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.0f,
                        SunPitch = 8.5f, SunYaw = 46f,
                        SunColor = new Color(1.00f, 0.64f, 0.30f),
                        SkySunColor = new Color(1.00f, 0.68f, 0.34f),
                        SunIntensity = 2.95f, SunSize = 0.060f, ShadowStrength = 0.84f,
                        CloudColor = new Color(0.58f, 0.39f, 0.30f), CloudCover = 0.48f, CloudScale = 2.8f, CloudSpeed = 0.026f,
                        AmbientSky = new Color(0.48f, 0.42f, 0.46f),
                        AmbientEquator = new Color(0.86f, 0.50f, 0.30f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.46f, 0.18f, 0.10f),
                        AmbientScale = 1.05f,
                        FogStart = 48f, FogEnd = 360f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 0.94f, BloomIntensity = 0.50f, BloomScatter = 0.68f, BloomTint = new Color(1.00f, 0.82f, 0.62f),
                        PostExposure = 1.24f, Contrast = 8f, Saturation = 2f, ColorFilter = Color.white,
                        Temperature = 6f, Tint = 0f,
                        VignetteIntensity = 0.14f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.12f, 0.04f, 0.03f),
                        UsePhotoSky = true, SkySunU = 0.605f, SkyGrade = new Vector3(0.12f, 0.95f, 22f / 90f)
                    };

                case TrackTheme.Glacier:
                    // Frost Peak: bright alpine snow with warmer sun and softer, less saturated blue shadows (RealSky_Snow).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.24f, 0.50f, 0.84f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.789f, 0.815f, 0.833f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.60f, 0.70f, 0.82f), SkyBottomBlend = 0.75f,
                        HorizonSharpness = 3.8f,
                        SunPitch = 17.1f, SunYaw = 48f,
                        SunColor = new Color(1.00f, 0.92f, 0.78f),
                        SkySunColor = new Color(1.00f, 0.94f, 0.82f),
                        SunIntensity = 2.35f, SunSize = 0.048f, ShadowStrength = 0.90f,
                        CloudColor = new Color(0.95f, 0.97f, 1.00f), CloudCover = 0.26f, CloudScale = 2.6f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.56f, 0.67f, 0.84f),
                        AmbientEquator = new Color(0.68f, 0.74f, 0.82f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.54f, 0.60f, 0.68f),
                        AmbientScale = 0.95f,
                        FogStart = 90f, FogEnd = 650f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.32f, BloomIntensity = 0.16f, BloomScatter = 0.54f, BloomTint = new Color(0.94f, 0.97f, 1.00f),
                        PostExposure = 0.18f, Contrast = 6f, Saturation = 0f, ColorFilter = Color.white,
                        Temperature = 0f, Tint = 0f,
                        VignetteIntensity = 0.10f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.06f, 0.12f, 0.20f),
                        UsePhotoSky = true, SkySunU = 0.619f, SkyGrade = new Vector3(0.08f, 0.55f, 11f / 90f)
                    };

                case TrackTheme.Mine:
                    // Deep Delve: subterranean cavern readable on road & vehicle (~4x cool grey-blue ambient, +0.8 exposure).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.025f, 0.030f, 0.042f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.115f, 0.130f, 0.185f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.020f, 0.022f, 0.030f), SkyBottomBlend = 1.0f,
                        HorizonSharpness = 2.4f,
                        SunPitch = 52f, SunYaw = 32f,
                        SunColor = new Color(0.84f, 0.88f, 0.94f),
                        SkySunColor = new Color(0.20f, 0.22f, 0.28f),
                        SunIntensity = 0.95f, SunSize = 0.022f, ShadowStrength = 0.66f,
                        CloudColor = new Color(0.04f, 0.045f, 0.06f), CloudCover = 0.0f, CloudScale = 3.0f, CloudSpeed = 0.0f,
                        AmbientSky = new Color(0.38f, 0.43f, 0.54f),
                        AmbientEquator = new Color(0.36f, 0.39f, 0.50f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.24f, 0.24f, 0.30f),
                        AmbientScale = 1.05f,
                        FogStart = 28f, FogEnd = 210f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 0.92f, BloomIntensity = 0.62f, BloomScatter = 0.70f, BloomTint = Color.white,
                        PostExposure = 1.02f, Contrast = 8f, Saturation = 0f, ColorFilter = Color.white,
                        Temperature = -1f, Tint = 0f,
                        VignetteIntensity = 0.18f, VignetteSmoothness = 0.46f, VignetteColor = new Color(0.02f, 0.02f, 0.03f),
                        UsePhotoSky = false, SkySunU = 0.600f, SkyGrade = new Vector3(0.20f, 0.50f, 12f / 90f)
                    };

                case TrackTheme.RobotFactory:
                    // Robot Factory & Steel Yard: rainy grey day (not night) — bright overcast horizon patch,
                    // soft shadows, cool diffused daylight and +0.7 exposure (RealSky_Storm).
                    return new WorldMood
                    {
                        SkyTop = new Color(0.36f, 0.41f, 0.48f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.64f, 0.68f, 0.72f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.24f, 0.26f, 0.29f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 2.6f,
                        SunPitch = 34.7f, SunYaw = -42f,
                        SunColor = new Color(0.90f, 0.94f, 1.00f),
                        SkySunColor = new Color(0.94f, 0.96f, 1.00f),
                        SunIntensity = 1.55f, SunSize = 0.064f, ShadowStrength = 0.46f,
                        CloudColor = new Color(0.76f, 0.80f, 0.84f), CloudCover = 0.76f, CloudScale = 2.6f, CloudSpeed = 0.024f,
                        AmbientSky = new Color(0.54f, 0.60f, 0.68f),
                        AmbientEquator = new Color(0.58f, 0.62f, 0.66f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.30f, 0.31f, 0.33f),
                        AmbientScale = 0.92f,
                        FogStart = 58f, FogEnd = 440f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.08f, BloomIntensity = 0.28f, BloomScatter = 0.62f, BloomTint = new Color(0.96f, 0.98f, 1.00f),
                        PostExposure = 0.96f, Contrast = 6f, Saturation = -4f, ColorFilter = Color.white,
                        Temperature = -4f, Tint = 0f,
                        VignetteIntensity = 0.12f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.05f, 0.06f, 0.09f),
                        UsePhotoSky = true, SkySunU = 0.469f, SkyGrade = new Vector3(0.18f, 0.92f, 20f / 90f)
                    };

                case TrackTheme.NeonCity:
                    return RealNightCityMood();

                case TrackTheme.CandyCanyon:
                    // Food-photographer sunlit afternoon: lower contrast, warmer shadows, brighter sky & +0.14 exposure.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.34f, 0.66f, 0.95f), SkyTopBlend = 1.0f,
                        SkyHorizon = new Color(0.97f, 0.93f, 0.87f), SkyHorizonBlend = 1.0f,
                        SkyBottom = new Color(0.82f, 0.70f, 0.62f), SkyBottomBlend = 0.72f,
                        HorizonSharpness = 3.4f,
                        SunPitch = 48.0f, SunYaw = 38f,
                        SunColor = new Color(1.00f, 0.94f, 0.84f),
                        SkySunColor = new Color(1.14f, 1.09f, 0.98f),
                        SunIntensity = 2.06f, SunSize = 0.052f, ShadowStrength = 0.76f,
                        CloudColor = new Color(1.00f, 0.99f, 0.98f), CloudCover = 0.26f, CloudScale = 2.5f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.72f, 0.72f, 0.76f),
                        AmbientEquator = new Color(0.86f, 0.76f, 0.66f),
                        HasAmbientGround = true,
                        AmbientGround = new Color(0.68f, 0.54f, 0.44f),
                        AmbientScale = 0.88f,
                        FogStart = 90f, FogEnd = 650f,
                        Tonemapping = TonemappingMode.ACES,
                        BloomThreshold = 1.24f, BloomIntensity = 0.18f, BloomScatter = 0.58f, BloomTint = new Color(1.00f, 0.97f, 0.95f),
                        PostExposure = 0.36f, Contrast = 0f, Saturation = 3f, ColorFilter = Color.white,
                        Temperature = 4f, Tint = 0f,
                        VignetteIntensity = 0.08f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.12f, 0.09f, 0.10f),
                        UsePhotoSky = true, SkySunU = 0.595f, SkyGrade = new Vector3(0.06f, 0.62f, 13f / 90f)
                    };

                default:
                    return RealRiversideMood();
            }
        }

        static WorldMood RealNightCityMood()
        {
            // Rainy night city: ~3x violet-blue sky light, +0.7 exposure, deep indigo-violet city horizon
            // & distant fog so far wet asphalt and pavement stay dark rather than washing into flat lilac.
            return new WorldMood
            {
                SkyTop = new Color(0.06f, 0.07f, 0.17f), SkyTopBlend = 1.0f,
                SkyHorizon = new Color(0.155f, 0.140f, 0.265f), SkyHorizonBlend = 1.0f,
                SkyBottom = new Color(0.04f, 0.04f, 0.08f), SkyBottomBlend = 0.85f,
                HorizonSharpness = 3.0f,
                SunPitch = 38.0f, SunYaw = -45f,
                SunColor = new Color(0.64f, 0.76f, 1.00f),
                SkySunColor = Color.black,
                SunIntensity = 0.90f, SunSize = 0.022f, ShadowStrength = 0.60f,
                CloudColor = new Color(0.18f, 0.17f, 0.30f), CloudCover = 0.24f, CloudScale = 3.0f, CloudSpeed = 0.018f,
                AmbientSky = new Color(0.42f, 0.45f, 0.72f),
                AmbientEquator = new Color(0.44f, 0.37f, 0.60f),
                HasAmbientGround = true,
                AmbientGround = new Color(0.24f, 0.20f, 0.32f),
                AmbientScale = 1.05f,
                FogStart = 72f, FogEnd = 460f,
                Tonemapping = TonemappingMode.ACES,
                BloomThreshold = 0.88f, BloomIntensity = 0.68f, BloomScatter = 0.72f, BloomTint = Color.white,
                PostExposure = 0.98f, Contrast = 8f, Saturation = 3f, ColorFilter = Color.white,
                Temperature = -5f, Tint = 0f,
                VignetteIntensity = 0.15f, VignetteSmoothness = 0.46f, VignetteColor = new Color(0.02f, 0.02f, 0.06f),
                UsePhotoSky = true, SkySunU = 0.600f, SkyGrade = new Vector3(0.16f, 0.58f, 13f / 90f)
            };
        }

        // =====================================================================================
        //  DEV CLI MOOD TUNING: -moodSet "Field=Value,Field=Value" (only active with -autoshot)
        // =====================================================================================
        static void EnsureMoodSetParsed()
        {
            if (_moodSetParsed) return;
            _moodSetParsed = true;
            _moodSetSpec = null;

            string[] args = System.Environment.GetCommandLineArgs();
            if (args == null || args.Length == 0) return;

            bool hasAutoshot = false;
            string spec = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.IsNullOrEmpty(a)) continue;

                if (string.Equals(a, "-autoshot", System.StringComparison.OrdinalIgnoreCase)
                    || a.StartsWith("-autoshot=", System.StringComparison.OrdinalIgnoreCase))
                {
                    hasAutoshot = true;
                }
                else if (string.Equals(a, "-moodSet", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                        spec = args[++i];
                }
                else if (a.StartsWith("-moodSet=", System.StringComparison.OrdinalIgnoreCase))
                {
                    spec = a.Substring("-moodSet=".Length);
                }
            }

            if (hasAutoshot && !string.IsNullOrWhiteSpace(spec))
                _moodSetSpec = spec.Trim().Trim('"');
        }

        static void ApplyMoodSetOverrides(ref WorldMood mood)
        {
            EnsureMoodSetParsed();
            if (string.IsNullOrEmpty(_moodSetSpec)) return;

            string[] entries = _moodSetSpec.Split(new[] { ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries);
            System.Text.StringBuilder logSb = !_moodSetLogged ? new System.Text.StringBuilder(128) : null;

            for (int i = 0; i < entries.Length; i++)
            {
                string entry = entries[i].Trim();
                int eq = entry.IndexOf('=');
                if (eq <= 0 || eq >= entry.Length - 1) continue;

                string key = entry.Substring(0, eq).Trim();
                string val = entry.Substring(eq + 1).Trim();
                if (TrySetMoodField(ref mood, key, val))
                {
                    if (logSb != null)
                    {
                        if (logSb.Length > 0) logSb.Append(", ");
                        logSb.Append(key).Append('=').Append(val);
                    }
                }
                else if (!_moodSetLogged)
                {
                    Debug.LogWarning("[WorldLook] -moodSet ignored unknown or invalid pair: " + entry);
                }
            }

            if (!_moodSetLogged)
            {
                _moodSetLogged = true;
                if (logSb != null && logSb.Length > 0)
                    Debug.Log("[WorldLook] -moodSet applied: " + logSb.ToString());
            }
        }

        static bool TryParseInvariantFloat(string s, out float v)
        {
            return float.TryParse(s, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out v);
        }

        static bool TryParseSlashColor(string s, out Color c)
        {
            c = Color.white;
            string[] p = s.Split('/');
            if (p.Length != 3 && p.Length != 4) return false;
            float r, g, b, a = 1f;
            if (!TryParseInvariantFloat(p[0].Trim(), out r)
                || !TryParseInvariantFloat(p[1].Trim(), out g)
                || !TryParseInvariantFloat(p[2].Trim(), out b))
                return false;
            if (p.Length == 4 && !TryParseInvariantFloat(p[3].Trim(), out a))
                return false;
            c = new Color(r, g, b, a);
            return true;
        }

        static bool TryParseSlashVector3(string s, out Vector3 v)
        {
            v = Vector3.zero;
            string[] p = s.Split('/');
            if (p.Length != 3) return false;
            float x, y, z;
            if (!TryParseInvariantFloat(p[0].Trim(), out x)
                || !TryParseInvariantFloat(p[1].Trim(), out y)
                || !TryParseInvariantFloat(p[2].Trim(), out z))
                return false;
            v = new Vector3(x, y, z);
            return true;
        }

        static bool TryParseBool(string s, out bool b)
        {
            if (string.Equals(s, "1", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(s, "true", System.StringComparison.OrdinalIgnoreCase))
            {
                b = true;
                return true;
            }
            if (string.Equals(s, "0", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(s, "false", System.StringComparison.OrdinalIgnoreCase))
            {
                b = false;
                return true;
            }
            b = false;
            return false;
        }

        static bool TrySetMoodField(ref WorldMood m, string key, string val)
        {
            float f;
            Color c;
            Vector3 v3;
            bool b;

            switch (key.ToLowerInvariant())
            {
                case "skytop":            if (TryParseSlashColor(val, out c)) { m.SkyTop = c; return true; } return false;
                case "skytopblend":       if (TryParseInvariantFloat(val, out f)) { m.SkyTopBlend = f; return true; } return false;
                case "skyhorizon":        if (TryParseSlashColor(val, out c)) { m.SkyHorizon = c; return true; } return false;
                case "skyhorizonblend":   if (TryParseInvariantFloat(val, out f)) { m.SkyHorizonBlend = f; return true; } return false;
                case "skybottom":         if (TryParseSlashColor(val, out c)) { m.SkyBottom = c; return true; } return false;
                case "skybottomblend":    if (TryParseInvariantFloat(val, out f)) { m.SkyBottomBlend = f; return true; } return false;
                case "horizonsharpness":  if (TryParseInvariantFloat(val, out f)) { m.HorizonSharpness = f; return true; } return false;

                case "sunpitch":          if (TryParseInvariantFloat(val, out f)) { m.SunPitch = f; return true; } return false;
                case "sunyaw":            if (TryParseInvariantFloat(val, out f)) { m.SunYaw = f; return true; } return false;
                case "suncolor":          if (TryParseSlashColor(val, out c)) { m.SunColor = c; return true; } return false;
                case "skysuncolor":       if (TryParseSlashColor(val, out c)) { m.SkySunColor = c; return true; } return false;
                case "sunintensity":      if (TryParseInvariantFloat(val, out f)) { m.SunIntensity = f; return true; } return false;
                case "sunsize":           if (TryParseInvariantFloat(val, out f)) { m.SunSize = f; return true; } return false;
                case "shadowstrength":    if (TryParseInvariantFloat(val, out f)) { m.ShadowStrength = f; return true; } return false;

                case "cloudcolor":        if (TryParseSlashColor(val, out c)) { m.CloudColor = c; return true; } return false;
                case "cloudcover":        if (TryParseInvariantFloat(val, out f)) { m.CloudCover = f; return true; } return false;
                case "cloudscale":        if (TryParseInvariantFloat(val, out f)) { m.CloudScale = f; return true; } return false;
                case "cloudspeed":        if (TryParseInvariantFloat(val, out f)) { m.CloudSpeed = f; return true; } return false;
                case "belowdetail":       if (TryParseInvariantFloat(val, out f)) { m.BelowDetail = f; return true; } return false;
                case "belowaccentcolor":  if (TryParseSlashColor(val, out c)) { m.BelowAccentColor = c; return true; } return false;

                case "ambientsky":        if (TryParseSlashColor(val, out c)) { m.AmbientSky = c; return true; } return false;
                case "ambientequator":    if (TryParseSlashColor(val, out c)) { m.AmbientEquator = c; return true; } return false;
                case "hasambientground":  if (TryParseBool(val, out b)) { m.HasAmbientGround = b; return true; } return false;
                case "ambientground":     if (TryParseSlashColor(val, out c)) { m.AmbientGround = c; m.HasAmbientGround = true; return true; } return false;
                case "ambientscale":      if (TryParseInvariantFloat(val, out f)) { m.AmbientScale = f; return true; } return false;
                case "fogstart":          if (TryParseInvariantFloat(val, out f)) { m.FogStart = f; return true; } return false;
                case "fogend":            if (TryParseInvariantFloat(val, out f)) { m.FogEnd = f; return true; } return false;

                case "bloomthreshold":    if (TryParseInvariantFloat(val, out f)) { m.BloomThreshold = f; return true; } return false;
                case "bloomintensity":    if (TryParseInvariantFloat(val, out f)) { m.BloomIntensity = f; return true; } return false;
                case "bloomscatter":      if (TryParseInvariantFloat(val, out f)) { m.BloomScatter = f; return true; } return false;
                case "bloomtint":         if (TryParseSlashColor(val, out c)) { m.BloomTint = c; return true; } return false;

                case "postexposure":      if (TryParseInvariantFloat(val, out f)) { m.PostExposure = f; return true; } return false;
                case "contrast":          if (TryParseInvariantFloat(val, out f)) { m.Contrast = f; return true; } return false;
                case "saturation":        if (TryParseInvariantFloat(val, out f)) { m.Saturation = f; return true; } return false;
                case "colorfilter":       if (TryParseSlashColor(val, out c)) { m.ColorFilter = c; return true; } return false;

                case "temperature":       if (TryParseInvariantFloat(val, out f)) { m.Temperature = f; return true; } return false;
                case "tint":              if (TryParseInvariantFloat(val, out f)) { m.Tint = f; return true; } return false;

                case "vignetteintensity":  if (TryParseInvariantFloat(val, out f)) { m.VignetteIntensity = f; return true; } return false;
                case "vignettesmoothness": if (TryParseInvariantFloat(val, out f)) { m.VignetteSmoothness = f; return true; } return false;
                case "vignettecolor":      if (TryParseSlashColor(val, out c)) { m.VignetteColor = c; return true; } return false;

                case "usephotosky":       if (TryParseBool(val, out b)) { m.UsePhotoSky = b; return true; } return false;
                case "skysunu":           if (TryParseInvariantFloat(val, out f)) { m.SkySunU = f; return true; } return false;
                case "skygrade":          if (TryParseSlashVector3(val, out v3)) { m.SkyGrade = v3; return true; } return false;
                default:                  return false;
            }
        }

        static WorldMood RealRiversideMood()
        {
            return new WorldMood
            {
                SkyTop = new Color(0.32f, 0.54f, 0.78f), SkyTopBlend = 1.0f,
                SkyHorizon = new Color(0.87f, 0.83f, 0.74f), SkyHorizonBlend = 1.0f,
                SkyBottom = new Color(0.64f, 0.58f, 0.48f), SkyBottomBlend = 0.80f,
                HorizonSharpness = 4.2f,
                SunPitch = 38f, SunYaw = -32f,
                SunColor = new Color(1.00f, 0.90f, 0.74f),
                SkySunColor = new Color(1.00f, 0.92f, 0.76f),
                SunIntensity = 2.35f, SunSize = 0.054f, ShadowStrength = 0.94f,
                CloudColor = new Color(0.98f, 0.96f, 0.92f), CloudCover = 0.22f, CloudScale = 2.6f, CloudSpeed = 0.016f,
                AmbientSky = new Color(0.52f, 0.61f, 0.76f),
                AmbientEquator = new Color(0.68f, 0.61f, 0.52f),
                HasAmbientGround = true,
                AmbientGround = new Color(0.50f, 0.40f, 0.28f),
                AmbientScale = 0.86f,
                FogStart = 60f, FogEnd = 480f,
                Tonemapping = TonemappingMode.ACES,
                BloomThreshold = 1.15f, BloomIntensity = 0.22f, BloomScatter = 0.62f, BloomTint = Color.white,
                PostExposure = 0.35f, Contrast = 6f, Saturation = -6f, ColorFilter = Color.white,
                Temperature = 4f, Tint = 0f,
                VignetteIntensity = 0.16f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.10f, 0.09f, 0.07f),
                UsePhotoSky = true, SkySunU = 0.595f, SkyGrade = new Vector3(0.25f, 1.0f, 15f / 90f)
            };
        }

        static VolumeProfile CloneProfileDeep(VolumeProfile template)
        {
            var clone = Object.Instantiate(template);
            clone.name = "CR_LookProfile_Runtime";
            // Instantiate() shallow-copies the components list; clone each VolumeComponent so
            // runtime edits never mutate the template asset on disk.
            var clonedList = new List<VolumeComponent>(template.components.Count);
            for (int i = 0; i < template.components.Count; i++)
            {
                var item = template.components[i];
                if (item != null)
                    clonedList.Add(Object.Instantiate(item));
            }
            clone.components = clonedList;
            return clone;
        }

        static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T comp;
            if (!profile.TryGet(out comp) || comp == null)
                comp = profile.Add<T>(true);
            return comp;
        }

        static void DestroyRuntimeObjects()
        {
            AmbientWorldFX.Cleanup();
            if (_volumeGo != null)
            {
                Build.SafeDestroy(_volumeGo);
                _volumeGo = null;
                _volume = null;
            }

            if (_runtimeProfile != null)
            {
                if (_runtimeProfile.components != null)
                {
                    for (int i = 0; i < _runtimeProfile.components.Count; i++)
                    {
                        if (_runtimeProfile.components[i] != null)
                            Build.SafeDestroy(_runtimeProfile.components[i]);
                    }
                    _runtimeProfile.components.Clear();
                }
                Build.SafeDestroy(_runtimeProfile);
                _runtimeProfile = null;
            }
            _volTonemapping = null;
            _volBloom = null;
            _volColorAdj = null;
            _volWhiteBalance = null;
            _volVignette = null;

            if (_probeGo != null)
            {
                Build.SafeDestroy(_probeGo);
                _probeGo = null;
                _probe = null;
            }

            if (_skyMat != null)
            {
                Build.SafeDestroy(_skyMat);
                _skyMat = null;
            }
        }

        // =====================================================================================
        //  PER-LEVEL & PER-WORLD MOOD TABLE — crisp readability first; haze belongs in the distance.
        // =====================================================================================
        static WorldMood MoodFor(TrackDefinition def)
        {
            if (def == null) return MoodFor(TrackTheme.SunnyMeadow);
            if (def.NightFactory) return MoodFor(TrackTheme.NeonCity);

            if (def.Vehicle.IsWater())
            {
                if (def.Name == "Thunder Bay" || def.Theme == TrackTheme.SunnyMeadow)
                {
                    // Moody northern temperate coast: heavy overcast clouds, cool slate-blue sky,
                    // misty coastal horizon (no lightning flashes), silver break-in-the-clouds sun.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.14f, 0.22f, 0.34f), SkyTopBlend = 0.94f,
                        SkyHorizon = new Color(0.49f, 0.57f, 0.65f), SkyHorizonBlend = 0.92f,
                        SkyBottom = new Color(0.08f, 0.16f, 0.26f), SkyBottomBlend = 0.92f,
                        HorizonSharpness = 2.6f,
                        SunPitch = 28f, SunYaw = 42f,
                        SunColor = new Color(0.93f, 0.95f, 0.99f),
                        SkySunColor = new Color(0.84f, 0.89f, 0.96f),
                        SunIntensity = 1.24f, SunSize = 0.062f, ShadowStrength = 0.74f,
                        CloudColor = new Color(0.56f, 0.61f, 0.68f), CloudCover = 0.72f, CloudScale = 2.2f, CloudSpeed = 0.032f,
                        AmbientSky = new Color(0.40f, 0.48f, 0.60f), AmbientEquator = new Color(0.48f, 0.54f, 0.61f),
                        AmbientScale = 0.76f, FogStart = 135f, FogEnd = 560f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.15f, BloomIntensity = 0.24f, BloomScatter = 0.60f, BloomTint = new Color(0.90f, 0.94f, 1.00f),
                        PostExposure = 0.02f, Contrast = 12f, Saturation = 4f, ColorFilter = Color.white,
                        Temperature = -5f, Tint = 0f,
                        VignetteIntensity = 0.14f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.04f, 0.08f, 0.14f)
                    };
                }

                // Candy Bay, Choco Rapids & Sugar Sprint: bright clear coastal azure sky above candy shores,
                // creamy sunlit sea horizon, wide visibility to distant candy islands & cake headlands.
                WorldMood candyWater = MoodFor(TrackTheme.CandyCanyon);
                candyWater.SkyTop = new Color(0.18f, 0.60f, 0.96f);
                candyWater.SkyTopBlend = 0.92f;
                candyWater.SkyHorizon = new Color(0.84f, 0.92f, 0.97f);
                candyWater.SkyHorizonBlend = 0.90f;
                candyWater.SkyBottom = new Color(0.10f, 0.46f, 0.78f);
                candyWater.SkyBottomBlend = 0.88f;
                candyWater.SunPitch = 36f;
                candyWater.SunYaw = 36f;
                candyWater.SunIntensity = 1.40f;
                candyWater.CloudCover = 0.28f;
                candyWater.FogStart = 230f;
                candyWater.FogEnd = 820f;
                candyWater.PostExposure = -0.14f;
                candyWater.Saturation = 14f;
                return candyWater;
            }

            if (def.Vehicle == VehicleType.Plane)
            {
                if (def.Name == "Sky Factory" || def.Theme == TrackTheme.RobotFactory)
                {
                    // Bright crisp industrial skyway: vivid blue sky, bright white sunlit clouds,
                    // visible sunlit industrial valley & river/sea below, crisp contrast without glare.
                    WorldMood skyFact = MoodFor(TrackTheme.RobotFactory);
                    skyFact.SkyTop = new Color(0.14f, 0.48f, 0.90f);
                    skyFact.SkyTopBlend = 0.92f;
                    skyFact.SkyHorizon = new Color(0.72f, 0.86f, 0.97f);
                    skyFact.SkyHorizonBlend = 0.90f;
                    skyFact.SkyBottom = new Color(0.32f, 0.44f, 0.34f);
                    skyFact.SkyBottomBlend = 0.92f;
                    skyFact.BelowDetail = 0.72f;
                    skyFact.BelowAccentColor = new Color(0.16f, 0.50f, 0.76f);
                    skyFact.SunPitch = 34f;
                    skyFact.SunYaw = -42f;
                    skyFact.SunColor = new Color(1.00f, 0.95f, 0.86f);
                    skyFact.SkySunColor = new Color(1.00f, 0.97f, 0.88f);
                    skyFact.SunIntensity = 1.56f;
                    skyFact.CloudColor = new Color(0.99f, 0.99f, 1.00f);
                    skyFact.CloudCover = 0.42f;
                    skyFact.AmbientSky = new Color(0.42f, 0.65f, 0.98f);
                    skyFact.AmbientEquator = new Color(0.64f, 0.76f, 0.90f);
                    skyFact.AmbientScale = 0.68f;
                    skyFact.FogStart = 220f;
                    skyFact.FogEnd = 820f;
                    skyFact.Tonemapping = TonemappingMode.Neutral;
                    skyFact.BloomThreshold = 1.38f;
                    skyFact.BloomIntensity = 0.16f;
                    skyFact.PostExposure = 0.02f;
                    skyFact.Contrast = 12f;
                    skyFact.Saturation = 12f;
                    skyFact.ColorFilter = Color.white;
                    skyFact.Temperature = 1f;
                    return skyFact;
                }

                // Sky Meadow: bright vivid blue sky, white sunlit clouds, visible green meadow &
                // sparkling coastal sea below, warm key light and cool sky shadows without glare.
                WorldMood skyMeadow = MoodFor(TrackTheme.SunnyMeadow);
                skyMeadow.SkyTop = new Color(0.10f, 0.48f, 0.96f);
                skyMeadow.SkyTopBlend = 0.94f;
                skyMeadow.SkyHorizon = new Color(0.70f, 0.89f, 1.00f);
                skyMeadow.SkyHorizonBlend = 0.92f;
                skyMeadow.SkyBottom = new Color(0.22f, 0.54f, 0.32f);
                skyMeadow.SkyBottomBlend = 0.92f;
                skyMeadow.BelowDetail = 0.85f;
                skyMeadow.BelowAccentColor = new Color(0.10f, 0.54f, 0.86f);
                skyMeadow.SunPitch = 34f;
                skyMeadow.SunYaw = 42f;
                skyMeadow.SunColor = new Color(1.00f, 0.96f, 0.86f);
                skyMeadow.SkySunColor = new Color(1.00f, 0.97f, 0.88f);
                skyMeadow.SunIntensity = 1.58f;
                skyMeadow.CloudColor = new Color(1.00f, 1.00f, 1.00f);
                skyMeadow.CloudCover = 0.36f;
                skyMeadow.AmbientSky = new Color(0.42f, 0.68f, 1.00f);
                skyMeadow.AmbientEquator = new Color(0.68f, 0.82f, 0.96f);
                skyMeadow.AmbientScale = 0.70f;
                skyMeadow.FogStart = 240f;
                skyMeadow.FogEnd = 860f;
                skyMeadow.Tonemapping = TonemappingMode.Neutral;
                skyMeadow.BloomThreshold = 1.48f;
                skyMeadow.BloomIntensity = 0.10f;
                skyMeadow.PostExposure = 0.04f;
                skyMeadow.Contrast = 12f;
                skyMeadow.Saturation = 13f;
                skyMeadow.ColorFilter = Color.white;
                skyMeadow.Temperature = 1f;
                return skyMeadow;
            }

            return MoodFor(def.Theme);
        }

        static WorldMood MoodFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.SunnyMeadow:
                    // Bright, crisp sunny pastoral day: clear azure sky, warm sunlit key light,
                    // cool sky-blue shadows, punchy natural colours with Neutral tonemapping and no glare.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.14f, 0.52f, 0.95f), SkyTopBlend = 0.86f,
                        SkyHorizon = new Color(0.74f, 0.90f, 1.00f), SkyHorizonBlend = 0.82f,
                        SkyBottom = new Color(0.26f, 0.42f, 0.21f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.6f,
                        SunPitch = 37f, SunYaw = 38f,
                        SunColor = new Color(1.00f, 0.94f, 0.82f),
                        SkySunColor = new Color(1.00f, 0.95f, 0.82f),
                        SunIntensity = 1.62f, SunSize = 0.048f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 0.99f, 0.98f), CloudCover = 0.28f, CloudScale = 2.6f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.38f, 0.62f, 0.98f), AmbientEquator = new Color(0.62f, 0.75f, 0.88f),
                        AmbientScale = 0.72f, FogStart = 235f, FogEnd = 780f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.32f, BloomIntensity = 0.11f, BloomScatter = 0.52f, BloomTint = Color.white,
                        PostExposure = 0.06f, Contrast = 12f, Saturation = 4f, ColorFilter = Color.white,
                        Temperature = 2f, Tint = 0f,
                        VignetteIntensity = 0.08f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.08f, 0.12f, 0.16f)
                    };

                case TrackTheme.CandyCanyon:
                    // Bright pastel confectionery day: clear sky-blue zenith + warm peachy-cream horizon,
                    // warm key light and cool sky fill so vanilla & pastel frosting pop without glare.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.28f, 0.68f, 0.98f), SkyTopBlend = 0.86f,
                        SkyHorizon = new Color(1.00f, 0.88f, 0.84f), SkyHorizonBlend = 0.82f,
                        SkyBottom = new Color(0.92f, 0.80f, 0.72f), SkyBottomBlend = 0.58f,
                        HorizonSharpness = 3.2f,
                        SunPitch = 36f, SunYaw = 38f,
                        SunColor = new Color(1.00f, 0.95f, 0.86f),
                        SkySunColor = new Color(1.00f, 0.95f, 0.86f),
                        SunIntensity = 1.48f, SunSize = 0.050f, ShadowStrength = 0.86f,
                        CloudColor = new Color(1.00f, 0.97f, 0.97f), CloudCover = 0.32f, CloudScale = 2.4f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.42f, 0.66f, 0.98f), AmbientEquator = new Color(0.76f, 0.80f, 0.88f),
                        AmbientScale = 0.65f, FogStart = 225f, FogEnd = 780f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.38f, BloomIntensity = 0.10f, BloomScatter = 0.54f, BloomTint = new Color(1.00f, 0.96f, 0.98f),
                        PostExposure = -0.10f, Contrast = 12f, Saturation = 16f, ColorFilter = Color.white,
                        Temperature = 1f, Tint = 0f,
                        VignetteIntensity = 0.07f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.16f, 0.10f, 0.18f)
                    };

                case TrackTheme.RobotFactory:
                    // Crisp cool-steel industrial daylight: bright slate-blue upper sky, warm angled key
                    // carving factory roofs, cool sky shadows, vibrant orange/teal beacon accents.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.22f, 0.44f, 0.72f), SkyTopBlend = 0.82f,
                        SkyHorizon = new Color(0.74f, 0.82f, 0.90f), SkyHorizonBlend = 0.78f,
                        SkyBottom = new Color(0.24f, 0.28f, 0.34f), SkyBottomBlend = 0.62f,
                        HorizonSharpness = 3.0f,
                        SunPitch = 38f, SunYaw = -42f,
                        SunColor = new Color(1.00f, 0.95f, 0.86f),
                        SkySunColor = new Color(0.97f, 0.97f, 1.00f),
                        SunIntensity = 1.62f, SunSize = 0.056f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.90f, 0.93f, 0.97f), CloudCover = 0.44f, CloudScale = 2.7f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.38f, 0.56f, 0.88f), AmbientEquator = new Color(0.58f, 0.68f, 0.78f),
                        AmbientScale = 0.70f, FogStart = 200f, FogEnd = 720f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.14f, BloomIntensity = 0.28f, BloomScatter = 0.60f, BloomTint = new Color(0.96f, 0.98f, 1.00f),
                        PostExposure = 0.06f, Contrast = 14f, Saturation = 11f, ColorFilter = Color.white,
                        Temperature = -2f, Tint = 0f,
                        VignetteIntensity = 0.11f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.06f, 0.08f, 0.14f)
                    };

                case TrackTheme.Volcano:
                    // Dramatic volcanic island: smoky indigo-charcoal upper sky, smouldering ember horizon,
                    // readable cool-slate ambient so black basalt facets & edge tropical jungle pop cleanly,
                    // extended fog for the horizon volcano cone and rich bloom on glowing lava.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.13f, 0.11f, 0.19f), SkyTopBlend = 0.74f,
                        SkyHorizon = new Color(0.84f, 0.36f, 0.17f), SkyHorizonBlend = 0.76f,
                        SkyBottom = new Color(0.18f, 0.10f, 0.09f), SkyBottomBlend = 0.58f,
                        HorizonSharpness = 3.6f,
                        SunPitch = 28f, SunYaw = 46f,
                        SunColor = new Color(1.00f, 0.80f, 0.56f),
                        SkySunColor = new Color(1.00f, 0.60f, 0.24f),
                        SunIntensity = 1.62f, SunSize = 0.064f, ShadowStrength = 0.86f,
                        CloudColor = new Color(0.56f, 0.36f, 0.32f), CloudCover = 0.44f, CloudScale = 2.8f, CloudSpeed = 0.026f,
                        AmbientSky = new Color(0.38f, 0.42f, 0.62f), AmbientEquator = new Color(0.68f, 0.38f, 0.26f),
                        AmbientScale = 0.78f, FogStart = 180f, FogEnd = 680f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 0.88f, BloomIntensity = 0.58f, BloomScatter = 0.70f, BloomTint = new Color(1.00f, 0.84f, 0.66f),
                        PostExposure = 0.10f, Contrast = 15f, Saturation = 14f, ColorFilter = Color.white,
                        Temperature = 4f, Tint = 0f,
                        VignetteIntensity = 0.15f, VignetteSmoothness = 0.46f, VignetteColor = new Color(0.14f, 0.04f, 0.03f)
                    };

                case TrackTheme.Dunes:
                    // Sun-drenched Sahara gold erg: clear azure sky, pale golden-cream horizon, warm desert
                    // key light carving sharp dune crests, cool sky-blue shadow fill and glare-free contrast.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.14f, 0.52f, 0.94f), SkyTopBlend = 0.84f,
                        SkyHorizon = new Color(0.98f, 0.90f, 0.70f), SkyHorizonBlend = 0.78f,
                        SkyBottom = new Color(0.80f, 0.66f, 0.40f), SkyBottomBlend = 0.55f,
                        HorizonSharpness = 4.0f,
                        SunPitch = 26f, SunYaw = 58f,
                        SunColor = new Color(1.00f, 0.93f, 0.76f),
                        SkySunColor = new Color(1.00f, 0.90f, 0.64f),
                        SunIntensity = 1.76f, SunSize = 0.056f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 0.96f, 0.86f), CloudCover = 0.16f, CloudScale = 2.4f, CloudSpeed = 0.016f,
                        AmbientSky = new Color(0.40f, 0.66f, 1.00f), AmbientEquator = new Color(0.74f, 0.77f, 0.82f),
                        AmbientScale = 0.72f, FogStart = 240f, FogEnd = 800f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.28f, BloomIntensity = 0.14f, BloomScatter = 0.54f, BloomTint = new Color(1.00f, 0.96f, 0.84f),
                        PostExposure = 0.04f, Contrast = 14f, Saturation = 14f, ColorFilter = Color.white,
                        Temperature = 4f, Tint = 0f,
                        VignetteIntensity = 0.09f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.18f, 0.12f, 0.04f)
                    };

                case TrackTheme.Forest:
                    // Fresh sunlit pine hollow: warm angled key light, crisp cool sky shadows,
                    // rich natural evergreens and clear valley depth without glare.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.20f, 0.55f, 0.90f), SkyTopBlend = 0.84f,
                        SkyHorizon = new Color(0.76f, 0.89f, 0.90f), SkyHorizonBlend = 0.78f,
                        SkyBottom = new Color(0.18f, 0.30f, 0.20f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.4f,
                        SunPitch = 34f, SunYaw = 48f,
                        SunColor = new Color(1.00f, 0.93f, 0.80f),
                        SkySunColor = new Color(1.00f, 0.96f, 0.84f),
                        SunIntensity = 1.72f, SunSize = 0.052f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.97f, 0.99f, 0.97f), CloudCover = 0.26f, CloudScale = 2.6f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.38f, 0.60f, 0.94f), AmbientEquator = new Color(0.56f, 0.69f, 0.74f),
                        AmbientScale = 0.74f, FogStart = 200f, FogEnd = 700f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.28f, BloomIntensity = 0.13f, BloomScatter = 0.54f, BloomTint = Color.white,
                        PostExposure = 0.08f, Contrast = 14f, Saturation = 11f, ColorFilter = Color.white,
                        Temperature = 3f, Tint = 0f,
                        VignetteIntensity = 0.10f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.05f, 0.10f, 0.08f)
                    };

                case TrackTheme.Glacier:
                    // Crisp shaded alpine pass: warm alpine sun on snow tops, cool sky-blue hollows/shadows,
                    // bright Neutral tonemapping so snow reads luminous without blowing out flat white.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.14f, 0.48f, 0.94f), SkyTopBlend = 0.82f,
                        SkyHorizon = new Color(0.76f, 0.89f, 0.98f), SkyHorizonBlend = 0.80f,
                        SkyBottom = new Color(0.62f, 0.79f, 0.94f), SkyBottomBlend = 0.55f,
                        HorizonSharpness = 4.0f,
                        SunPitch = 32f, SunYaw = 48f,
                        SunColor = new Color(1.00f, 0.96f, 0.88f),
                        SkySunColor = new Color(1.00f, 0.98f, 0.92f),
                        SunIntensity = 1.48f, SunSize = 0.048f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.97f, 0.99f, 1.00f), CloudCover = 0.24f, CloudScale = 2.6f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.40f, 0.64f, 0.96f), AmbientEquator = new Color(0.62f, 0.77f, 0.92f),
                        AmbientScale = 0.56f, FogStart = 260f, FogEnd = 880f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.48f, BloomIntensity = 0.08f, BloomScatter = 0.50f, BloomTint = new Color(0.92f, 0.97f, 1.00f),
                        PostExposure = -0.10f, Contrast = 12f, Saturation = 12f, ColorFilter = Color.white,
                        Temperature = -1f, Tint = 0f,
                        VignetteIntensity = 0.07f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.08f, 0.16f, 0.28f)
                    };

                case TrackTheme.Beach:
                    // Bright tropical coast: rich golden sand, saturated turquoise sea, warm key sun
                    // and crisp cool cyan-blue shadow fill with Neutral glare control.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.08f, 0.54f, 0.96f), SkyTopBlend = 0.80f,
                        SkyHorizon = new Color(0.64f, 0.90f, 0.98f), SkyHorizonBlend = 0.74f,
                        SkyBottom = new Color(0.12f, 0.58f, 0.76f), SkyBottomBlend = 0.55f,
                        HorizonSharpness = 3.8f,
                        SunPitch = 40f, SunYaw = 34f,
                        SunColor = new Color(1.00f, 0.95f, 0.85f),
                        SkySunColor = new Color(1.00f, 0.96f, 0.86f),
                        SunIntensity = 1.52f, SunSize = 0.044f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.99f, 0.99f, 1.00f), CloudCover = 0.24f, CloudScale = 2.4f, CloudSpeed = 0.024f,
                        AmbientSky = new Color(0.38f, 0.65f, 0.98f), AmbientEquator = new Color(0.62f, 0.79f, 0.90f),
                        AmbientScale = 0.62f, FogStart = 270f, FogEnd = 880f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.46f, BloomIntensity = 0.09f, BloomScatter = 0.50f, BloomTint = Color.white,
                        PostExposure = -0.06f, Contrast = 11f, Saturation = 15f, ColorFilter = Color.white,
                        Temperature = 0f, Tint = 0f,
                        VignetteIntensity = 0.07f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.04f, 0.14f, 0.18f)
                    };

                case TrackTheme.Swamp:
                    // Humid misty olive-grey bayou: earthy muted greens (never neon), warm filtered
                    // sun breaking through overcast clouds, lighter mist so the island-and-water maze reads from the air.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.32f, 0.44f, 0.42f), SkyTopBlend = 0.82f,
                        SkyHorizon = new Color(0.66f, 0.74f, 0.66f), SkyHorizonBlend = 0.80f,
                        SkyBottom = new Color(0.18f, 0.23f, 0.16f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 2.8f,
                        SunPitch = 34f, SunYaw = -28f,
                        SunColor = new Color(0.98f, 0.95f, 0.82f),
                        SkySunColor = new Color(0.96f, 0.94f, 0.80f),
                        SunIntensity = 1.50f, SunSize = 0.062f, ShadowStrength = 0.84f,
                        CloudColor = new Color(0.80f, 0.84f, 0.76f), CloudCover = 0.50f, CloudScale = 2.8f, CloudSpeed = 0.014f,
                        AmbientSky = new Color(0.44f, 0.55f, 0.54f), AmbientEquator = new Color(0.55f, 0.61f, 0.52f),
                        AmbientScale = 0.70f, FogStart = 155f, FogEnd = 620f,
                        Tonemapping = TonemappingMode.None,
                        BloomThreshold = 1.18f, BloomIntensity = 0.15f, BloomScatter = 0.58f, BloomTint = new Color(0.96f, 0.99f, 0.90f),
                        PostExposure = 0.03f, Contrast = 13f, Saturation = 6f, ColorFilter = Color.white,
                        Temperature = 3f, Tint = -1f,
                        VignetteIntensity = 0.14f, VignetteSmoothness = 0.46f, VignetteColor = new Color(0.06f, 0.09f, 0.06f)
                    };

                case TrackTheme.NeonCity:
                    // Night: preserve true pink & cyan look (cool-white moon, navy ambient, neutral WB, strong bloom);
                    // extended fog range reveals the glowing outer skyline & 360-degree horizon.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.04f, 0.07f, 0.18f), SkyTopBlend = 0.68f,
                        SkyHorizon = new Color(0.14f, 0.17f, 0.34f), SkyHorizonBlend = 0.68f,
                        SkyBottom = new Color(0.05f, 0.06f, 0.12f), SkyBottomBlend = 0.55f,
                        HorizonSharpness = 3.2f,
                        SunPitch = 42f, SunYaw = -45f,
                        SunColor = new Color(0.90f, 0.94f, 1.00f),
                        SkySunColor = new Color(0.86f, 0.92f, 1.00f),
                        SunIntensity = 0.85f, SunSize = 0.036f, ShadowStrength = 0.80f,
                        CloudColor = new Color(0.22f, 0.26f, 0.44f), CloudCover = 0.26f, CloudScale = 3.0f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.26f, 0.33f, 0.56f), AmbientEquator = new Color(0.20f, 0.24f, 0.38f),
                        AmbientScale = 1.00f, FogStart = 135f, FogEnd = 560f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 0.80f, BloomIntensity = 0.95f, BloomScatter = 0.76f, BloomTint = Color.white,
                        PostExposure = 0.20f, Contrast = 14f, Saturation = 16f, ColorFilter = Color.white,
                        Temperature = 0f, Tint = 0f,
                        VignetteIntensity = 0.18f, VignetteSmoothness = 0.44f, VignetteColor = new Color(0.02f, 0.02f, 0.08f)
                    };

                case TrackTheme.Mine:
                    // Subterranean crystal cavern: dim but clearly readable rock strata & timberwork,
                    // cool shaft light, extended cavern fog & rich bloom on cyan, purple and amber crystals.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.04f, 0.05f, 0.11f), SkyTopBlend = 0.76f,
                        SkyHorizon = new Color(0.13f, 0.14f, 0.24f), SkyHorizonBlend = 0.74f,
                        SkyBottom = new Color(0.06f, 0.06f, 0.10f), SkyBottomBlend = 0.60f,
                        HorizonSharpness = 2.6f,
                        SunPitch = 48f, SunYaw = 32f,
                        SunColor = new Color(0.90f, 0.93f, 1.00f),
                        SkySunColor = new Color(0.72f, 0.78f, 0.92f),
                        SunIntensity = 0.90f, SunSize = 0.028f, ShadowStrength = 0.80f,
                        CloudColor = new Color(0.18f, 0.19f, 0.30f), CloudCover = 0.12f, CloudScale = 3.2f, CloudSpeed = 0.010f,
                        AmbientSky = new Color(0.24f, 0.29f, 0.46f), AmbientEquator = new Color(0.21f, 0.21f, 0.32f),
                        AmbientScale = 0.96f, FogStart = 120f, FogEnd = 490f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 0.82f, BloomIntensity = 0.92f, BloomScatter = 0.74f, BloomTint = Color.white,
                        PostExposure = 0.18f, Contrast = 15f, Saturation = 16f, ColorFilter = Color.white,
                        Temperature = 0f, Tint = 0f,
                        VignetteIntensity = 0.19f, VignetteSmoothness = 0.44f, VignetteColor = new Color(0.03f, 0.02f, 0.07f)
                    };

                case TrackTheme.Farm:
                    // Warm golden late-afternoon harvest countryside: warm key sun, cool blue shadow fill,
                    // crisp red barn contrast and Neutral tonemapping so colours pop without glare.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.20f, 0.55f, 0.92f), SkyTopBlend = 0.84f,
                        SkyHorizon = new Color(0.96f, 0.89f, 0.74f), SkyHorizonBlend = 0.80f,
                        SkyBottom = new Color(0.36f, 0.46f, 0.24f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.8f,
                        SunPitch = 29f, SunYaw = 54f,
                        SunColor = new Color(1.00f, 0.91f, 0.75f),
                        SkySunColor = new Color(1.00f, 0.90f, 0.70f),
                        SunIntensity = 1.72f, SunSize = 0.054f, ShadowStrength = 0.87f,
                        CloudColor = new Color(1.00f, 0.97f, 0.90f), CloudCover = 0.24f, CloudScale = 2.5f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.40f, 0.62f, 0.96f), AmbientEquator = new Color(0.68f, 0.72f, 0.78f),
                        AmbientScale = 0.74f, FogStart = 220f, FogEnd = 740f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.28f, BloomIntensity = 0.14f, BloomScatter = 0.54f, BloomTint = new Color(1.00f, 0.96f, 0.88f),
                        PostExposure = 0.05f, Contrast = 14f, Saturation = 10f, ColorFilter = Color.white,
                        Temperature = 3f, Tint = 0f,
                        VignetteIntensity = 0.09f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.12f, 0.10f, 0.06f)
                    };

                case TrackTheme.Mesa:
                    // Clear blue-teal upper sky, pale peach-gold horizon, warm key sun, cool violet-blue shadows.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.18f, 0.54f, 0.78f), SkyTopBlend = 0.94f,
                        SkyHorizon = new Color(0.98f, 0.86f, 0.68f), SkyHorizonBlend = 0.86f,
                        SkyBottom = new Color(0.76f, 0.64f, 0.48f), SkyBottomBlend = 0.65f,
                        HorizonSharpness = 4.6f,
                        SunPitch = 27f, SunYaw = 64f,
                        SunColor = new Color(1.00f, 0.92f, 0.78f),
                        SkySunColor = new Color(1.00f, 0.88f, 0.66f),
                        SunIntensity = 1.70f, SunSize = 0.058f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 0.96f, 0.90f), CloudCover = 0.24f, CloudScale = 2.5f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.46f, 0.56f, 0.94f), AmbientEquator = new Color(0.58f, 0.54f, 0.82f),
                        AmbientScale = 0.78f, FogStart = 265f, FogEnd = 860f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.30f, BloomIntensity = 0.16f, BloomScatter = 0.56f, BloomTint = Color.white,
                        PostExposure = 0.05f, Contrast = 14f, Saturation = 13f, ColorFilter = Color.white,
                        Temperature = 1f, Tint = 0f,
                        VignetteIntensity = 0.09f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.12f, 0.10f, 0.20f)
                    };

                case TrackTheme.Riverside:
                    // Warm golden afternoon over the Tigris: bright azure sky, warm key light, cool readable
                    // shadow fill and glare-free Neutral contrast.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.24f, 0.60f, 0.92f), SkyTopBlend = 0.88f,
                        SkyHorizon = new Color(0.92f, 0.89f, 0.80f), SkyHorizonBlend = 0.84f,
                        SkyBottom = new Color(0.72f, 0.67f, 0.56f), SkyBottomBlend = 0.60f,
                        HorizonSharpness = 4.2f,
                        SunPitch = 31f, SunYaw = -32f,
                        SunColor = new Color(1.00f, 0.93f, 0.79f),
                        SkySunColor = new Color(1.00f, 0.92f, 0.74f),
                        SunIntensity = 1.74f, SunSize = 0.054f, ShadowStrength = 0.86f,
                        CloudColor = new Color(1.00f, 0.99f, 0.96f), CloudCover = 0.22f, CloudScale = 2.6f, CloudSpeed = 0.016f,
                        AmbientSky = new Color(0.42f, 0.64f, 0.96f), AmbientEquator = new Color(0.66f, 0.70f, 0.78f),
                        AmbientScale = 0.75f, FogStart = 200f, FogEnd = 720f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.28f, BloomIntensity = 0.14f, BloomScatter = 0.54f, BloomTint = Color.white,
                        PostExposure = 0.06f, Contrast = 14f, Saturation = 13f, ColorFilter = Color.white,
                        Temperature = 2f, Tint = 0f,
                        VignetteIntensity = 0.08f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.10f, 0.12f, 0.18f)
                    };

                default:
                    return MoodFor(TrackTheme.SunnyMeadow);
            }
        }
    }
}
