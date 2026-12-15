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

        struct ClassicSnapshot
        {
            public AmbientMode AmbientMode;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public bool Fog;
            public FogMode FogMode;
            public Color FogColor;
            public float FogStart;
            public float FogEnd;
        }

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

            public Color AmbientSky;
            public Color AmbientEquator;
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
        }

        static TrackDefinition _lastDef;
        static bool _hasClassicSnapshot;

        /// <summary>The active world's theme (defaults to SunnyMeadow before Apply runs).</summary>
        public static TrackTheme CurrentTheme
        {
            get { return _lastDef != null ? _lastDef.Theme : TrackTheme.SunnyMeadow; }
        }
        static ClassicSnapshot _classicSnapshot;

        static Material _skyMat;
        static GameObject _volumeGo;
        static Volume _volume;
        static VolumeProfile _runtimeProfile;
        static GameObject _probeGo;
        static ReflectionProbe _probe;

        /// <summary>
        /// Computes generous world bounds for the reflection probe from the built track or arena
        /// renderers, falling back to the track waypoints if no renderers are present.
        /// </summary>
        public static Bounds ComputeWorldBounds(Transform root, WaypointTrack waypoints = null)
        {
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

            // Snapshot the ambient/fog that TrackDecorator or ArenaBuilder just set whenever a new
            // track or arena is built, so switching back to Classic restores it verbatim.
            if (!ReferenceEquals(def, _lastDef))
            {
                _lastDef = def;
                _classicSnapshot = CaptureRenderSettings();
                _hasClassicSnapshot = true;
                SkidMarks.Clear();
                WaterWakeMarks.Clear();
            }

            LookTier tier = LookSettings.Current;
            if (tier == LookTier.Classic)
            {
                SkidMarks.Clear();
                WaterWakeMarks.Clear();
                ApplyClassic(def, cam, sun);
                return;
            }

            WorldMood mood = MoodFor(def);

            // Derive sky colours from the track definition so every world stays on-palette.
            Color topColor = Color.Lerp(def.Sky, mood.SkyTop, mood.SkyTopBlend);
            Color horizonColor = Color.Lerp(Palette.Lighter(def.Sky, 0.25f), mood.SkyHorizon, mood.SkyHorizonBlend);
            Color bottomColor = Color.Lerp(Palette.Darker(def.Ground, 0.25f), mood.SkyBottom, mood.SkyBottomBlend);

            // ---- Sun -----------------------------------------------------------------------
            Quaternion sunRot = Quaternion.Euler(mood.SunPitch, mood.SunYaw, 0f);
            Vector3 toSun = -(sunRot * Vector3.forward);
            if (sun != null)
            {
                sun.transform.rotation = sunRot;
                sun.color = mood.SunColor;
                sun.intensity = mood.SunIntensity;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = mood.ShadowStrength;
                sun.useColorTemperature = false;
                RenderSettings.sun = sun;
            }

            // ---- Skybox --------------------------------------------------------------------
            Material skyMat = EnsureSkyMaterial();
            if (skyMat != null)
            {
                skyMat.SetColor(PropTopColor, topColor);
                skyMat.SetColor(PropHorizonColor, horizonColor);
                skyMat.SetColor(PropBottomColor, bottomColor);
                skyMat.SetFloat(PropHorizonSharpness, mood.HorizonSharpness);
                skyMat.SetVector(PropSunDirection, new Vector4(toSun.x, toSun.y, toSun.z, 0f));
                skyMat.SetColor(PropSunColor, mood.SkySunColor);
                skyMat.SetFloat(PropSunSize, mood.SunSize);
                skyMat.SetColor(PropCloudColor, mood.CloudColor);
                skyMat.SetFloat(PropCloudCover, mood.CloudCover);
                skyMat.SetFloat(PropCloudScale, mood.CloudScale);
                skyMat.SetFloat(PropCloudSpeed, mood.CloudSpeed);
                RenderSettings.skybox = skyMat;
            }

            // ---- Ambient & Fog -------------------------------------------------------------
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = mood.AmbientSky * mood.AmbientScale;
            RenderSettings.ambientEquatorColor = mood.AmbientEquator * mood.AmbientScale;
            bool isGreenWorld = def.Theme == TrackTheme.SunnyMeadow || def.Theme == TrackTheme.Forest
                             || def.Theme == TrackTheme.Farm || def.Theme == TrackTheme.Swamp;
            bool useBottomBounce = isGreenWorld || def.Vehicle.IsWater() || def.Vehicle == VehicleType.Plane;
            RenderSettings.ambientGroundColor = (useBottomBounce
                ? Palette.Darker(mood.SkyBottom, 0.30f)
                : Palette.Darker(def.Ground, 0.45f)) * mood.AmbientScale;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = horizonColor;
            RenderSettings.fogStartDistance = mood.FogStart;
            RenderSettings.fogEndDistance = mood.FogEnd;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            // ---- Post-processing Volume ----------------------------------------------------
            ApplyVolume(mood, tier);

            // ---- Camera --------------------------------------------------------------------
            if (cam != null)
            {
                cam.clearFlags = skyMat != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = horizonColor;
                var camData = cam.GetUniversalAdditionalCameraData();
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                camData.SetRenderer(tier == LookTier.Best ? 1 : 0);
            }

            // ---- Reflection Probe ----------------------------------------------------------
            // Rendered once after sky, sun and fog are in place so glossy car paint and glass
            // reflect the world's sky gradient at negligible runtime cost.
            ApplyReflectionProbe(worldBounds);

            // ---- Ambient World Particles ---------------------------------------------------
            AmbientWorldFX.Apply(def.Theme, cam, tier);
        }

        /// <summary>Destroys all runtime objects owned by WorldLook and clears cached state.</summary>
        public static void Cleanup()
        {
            DestroyRuntimeObjects();
            SkidMarks.Clear();
            WaterWakeMarks.Clear();
            RenderSettings.skybox = null;
            _lastDef = null;
            _hasClassicSnapshot = false;
        }

        static void ApplyClassic(TrackDefinition def, Camera cam, Light sun)
        {
            DestroyRuntimeObjects();
            RenderSettings.skybox = null;

            if (_hasClassicSnapshot)
                RestoreRenderSettings(_classicSnapshot);

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
                sun.color = new Color(1f, 0.97f, 0.88f);
                sun.intensity = 1.35f;
                sun.shadows = LightShadows.Hard;
                sun.shadowStrength = 1f;
                sun.useColorTemperature = false;
                RenderSettings.sun = sun;
            }

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = def.Sky;
                var camData = cam.GetUniversalAdditionalCameraData();
                camData.renderPostProcessing = false;
                camData.antialiasing = AntialiasingMode.None;
                camData.SetRenderer(0);
            }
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

            var tonemapping = GetOrAdd<Tonemapping>(_runtimeProfile);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = mood.Tonemapping;

            var bloom = GetOrAdd<Bloom>(_runtimeProfile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = mood.BloomThreshold;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = mood.BloomIntensity;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = mood.BloomScatter;
            bloom.tint.overrideState = true;
            bloom.tint.value = mood.BloomTint;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = highQuality;
            bloom.downscale.overrideState = true;
            bloom.downscale.value = highQuality ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter;

            var colorAdj = GetOrAdd<ColorAdjustments>(_runtimeProfile);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = mood.PostExposure;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = mood.Contrast;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = mood.Saturation;
            colorAdj.colorFilter.overrideState = true;
            colorAdj.colorFilter.value = mood.ColorFilter;

            var wb = GetOrAdd<WhiteBalance>(_runtimeProfile);
            wb.active = true;
            wb.temperature.overrideState = true;
            wb.temperature.value = mood.Temperature;
            wb.tint.overrideState = true;
            wb.tint.value = mood.Tint;

            var vignette = GetOrAdd<Vignette>(_runtimeProfile);
            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = mood.VignetteColor;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = mood.VignetteIntensity;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = mood.VignetteSmoothness;
            vignette.rounded.overrideState = true;
            vignette.rounded.value = false;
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

            Vector3 probePos = new Vector3(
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
            _probe.resolution = 128;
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

        static ClassicSnapshot CaptureRenderSettings()
        {
            return new ClassicSnapshot
            {
                AmbientMode = RenderSettings.ambientMode,
                AmbientSky = RenderSettings.ambientSkyColor,
                AmbientEquator = RenderSettings.ambientEquatorColor,
                AmbientGround = RenderSettings.ambientGroundColor,
                Fog = RenderSettings.fog,
                FogMode = RenderSettings.fogMode,
                FogColor = RenderSettings.fogColor,
                FogStart = RenderSettings.fogStartDistance,
                FogEnd = RenderSettings.fogEndDistance
            };
        }

        static void RestoreRenderSettings(ClassicSnapshot s)
        {
            RenderSettings.ambientMode = s.AmbientMode;
            RenderSettings.ambientSkyColor = s.AmbientSky;
            RenderSettings.ambientEquatorColor = s.AmbientEquator;
            RenderSettings.ambientGroundColor = s.AmbientGround;
            RenderSettings.fog = s.Fog;
            RenderSettings.fogMode = s.FogMode;
            RenderSettings.fogColor = s.FogColor;
            RenderSettings.fogStartDistance = s.FogStart;
            RenderSettings.fogEndDistance = s.FogEnd;
        }

        // =====================================================================================
        //  PER-LEVEL & PER-WORLD MOOD TABLE — crisp readability first; haze belongs in the distance.
        // =====================================================================================
        static WorldMood MoodFor(TrackDefinition def)
        {
            if (def == null) return MoodFor(TrackTheme.SunnyMeadow);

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
                    // High-altitude industrial skyway: crisp slate-blue sky above smoky steel city haze,
                    // restrained exposure & white point so cloud billows stay sculpted (~92-94% peak white)
                    // while glowing ring gates, airship beacons and thruster pads pop cleanly.
                    WorldMood skyFact = MoodFor(TrackTheme.RobotFactory);
                    skyFact.SkyTop = new Color(0.18f, 0.35f, 0.58f);
                    skyFact.SkyTopBlend = 0.90f;
                    skyFact.SkyHorizon = new Color(0.68f, 0.75f, 0.84f);
                    skyFact.SkyHorizonBlend = 0.88f;
                    skyFact.SkyBottom = new Color(0.28f, 0.33f, 0.40f);
                    skyFact.SkyBottomBlend = 0.85f;
                    skyFact.SunPitch = 32f;
                    skyFact.SunYaw = -42f;
                    skyFact.SunIntensity = 1.22f;
                    skyFact.CloudCover = 0.54f;
                    skyFact.AmbientSky = new Color(0.40f, 0.54f, 0.78f);
                    skyFact.AmbientEquator = new Color(0.52f, 0.60f, 0.70f);
                    skyFact.AmbientScale = 0.50f;
                    skyFact.FogStart = 155f;
                    skyFact.FogEnd = 640f;
                    skyFact.Tonemapping = TonemappingMode.Neutral;
                    skyFact.BloomThreshold = 1.34f;
                    skyFact.BloomIntensity = 0.26f;
                    skyFact.PostExposure = -0.30f;
                    skyFact.Contrast = 10f;
                    skyFact.ColorFilter = new Color(0.94f, 0.95f, 0.96f);
                    return skyFact;
                }

                // Sky Meadow: vivid azure high-altitude day with soft shaded clouds and restrained
                // exposure & white point so the billowing cloud lane peaks near 92-94% white (never clipped).
                WorldMood skyMeadow = MoodFor(TrackTheme.SunnyMeadow);
                skyMeadow.SkyTop = new Color(0.13f, 0.48f, 0.92f);
                skyMeadow.SkyTopBlend = 0.92f;
                skyMeadow.SkyHorizon = new Color(0.75f, 0.89f, 0.99f);
                skyMeadow.SkyHorizonBlend = 0.90f;
                skyMeadow.SkyBottom = new Color(0.56f, 0.74f, 0.86f);
                skyMeadow.SkyBottomBlend = 0.88f;
                skyMeadow.SunPitch = 30f;
                skyMeadow.SunYaw = 42f;
                skyMeadow.SunIntensity = 1.20f;
                skyMeadow.CloudCover = 0.34f;
                skyMeadow.AmbientSky = new Color(0.42f, 0.61f, 0.90f);
                skyMeadow.AmbientEquator = new Color(0.55f, 0.67f, 0.80f);
                skyMeadow.AmbientScale = 0.48f;
                skyMeadow.FogStart = 170f;
                skyMeadow.FogEnd = 680f;
                skyMeadow.Tonemapping = TonemappingMode.Neutral;
                skyMeadow.BloomThreshold = 1.44f;
                skyMeadow.BloomIntensity = 0.14f;
                skyMeadow.PostExposure = -0.32f;
                skyMeadow.Contrast = 8f;
                skyMeadow.Saturation = 10f;
                skyMeadow.ColorFilter = new Color(0.94f, 0.95f, 0.96f);
                return skyMeadow;
            }

            return MoodFor(def.Theme);
        }

        static WorldMood MoodFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.SunnyMeadow:
                    // Crisp sunny pastoral day: clear azure sky, natural lush greens (never neon),
                    // warm sunlit crests, cool sky-blue shadows and gentle distant horizon haze.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.18f, 0.54f, 0.92f), SkyTopBlend = 0.85f,
                        SkyHorizon = new Color(0.76f, 0.90f, 0.98f), SkyHorizonBlend = 0.80f,
                        SkyBottom = new Color(0.26f, 0.40f, 0.21f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.6f,
                        SunPitch = 37f, SunYaw = 38f,
                        SunColor = new Color(1.00f, 0.95f, 0.86f),
                        SkySunColor = new Color(1.00f, 0.95f, 0.82f),
                        SunIntensity = 1.50f, SunSize = 0.048f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.99f, 0.99f, 0.97f), CloudCover = 0.30f, CloudScale = 2.6f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.42f, 0.63f, 0.94f), AmbientEquator = new Color(0.62f, 0.74f, 0.86f),
                        AmbientScale = 0.68f, FogStart = 220f, FogEnd = 740f,
                        Tonemapping = TonemappingMode.None,
                        BloomThreshold = 1.24f, BloomIntensity = 0.14f, BloomScatter = 0.54f, BloomTint = Color.white,
                        PostExposure = -0.02f, Contrast = 10f, Saturation = -4f, ColorFilter = Color.white,
                        Temperature = 2f, Tint = 1f,
                        VignetteIntensity = 0.09f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.08f, 0.12f, 0.16f)
                    };

                case TrackTheme.CandyCanyon:
                    // Crisp pastel confectionery day: clear sky-blue zenith + warm peachy-cream horizon
                    // with restrained exposure so vanilla cream & pastel frosting stay saturated and never clip!
                    return new WorldMood
                    {
                        SkyTop = new Color(0.34f, 0.72f, 0.96f), SkyTopBlend = 0.85f,
                        SkyHorizon = new Color(1.00f, 0.87f, 0.83f), SkyHorizonBlend = 0.82f,
                        SkyBottom = new Color(0.92f, 0.80f, 0.72f), SkyBottomBlend = 0.58f,
                        HorizonSharpness = 3.2f,
                        SunPitch = 36f, SunYaw = 38f,
                        SunColor = new Color(1.00f, 0.97f, 0.91f),
                        SkySunColor = new Color(1.00f, 0.95f, 0.86f),
                        SunIntensity = 1.36f, SunSize = 0.050f, ShadowStrength = 0.86f,
                        CloudColor = new Color(1.00f, 0.96f, 0.96f), CloudCover = 0.34f, CloudScale = 2.4f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.46f, 0.68f, 0.96f), AmbientEquator = new Color(0.76f, 0.78f, 0.86f),
                        AmbientScale = 0.61f, FogStart = 215f, FogEnd = 740f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.32f, BloomIntensity = 0.12f, BloomScatter = 0.56f, BloomTint = new Color(1.00f, 0.96f, 0.98f),
                        PostExposure = -0.22f, Contrast = 10f, Saturation = 16f, ColorFilter = Color.white,
                        Temperature = 1f, Tint = 0f,
                        VignetteIntensity = 0.08f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.16f, 0.10f, 0.18f)
                    };

                case TrackTheme.RobotFactory:
                    // Crisp cool-steel industrial daylight: slate-blue upper sky, pale misty steel horizon,
                    // angled daylight carving factory saw-tooth roofs, vibrant orange/teal beacon accents.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.26f, 0.43f, 0.64f), SkyTopBlend = 0.80f,
                        SkyHorizon = new Color(0.72f, 0.79f, 0.86f), SkyHorizonBlend = 0.78f,
                        SkyBottom = new Color(0.24f, 0.28f, 0.34f), SkyBottomBlend = 0.62f,
                        HorizonSharpness = 3.0f,
                        SunPitch = 38f, SunYaw = -42f,
                        SunColor = new Color(1.00f, 0.96f, 0.90f),
                        SkySunColor = new Color(0.96f, 0.97f, 1.00f),
                        SunIntensity = 1.56f, SunSize = 0.056f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.86f, 0.90f, 0.95f), CloudCover = 0.48f, CloudScale = 2.7f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.42f, 0.56f, 0.82f), AmbientEquator = new Color(0.58f, 0.66f, 0.76f),
                        AmbientScale = 0.68f, FogStart = 185f, FogEnd = 680f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.04f, BloomIntensity = 0.34f, BloomScatter = 0.64f, BloomTint = new Color(0.96f, 0.98f, 1.00f),
                        PostExposure = 0.04f, Contrast = 14f, Saturation = 10f, ColorFilter = Color.white,
                        Temperature = -3f, Tint = 0f,
                        VignetteIntensity = 0.12f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.06f, 0.08f, 0.14f)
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
                    // Sun-drenched Sahara gold erg: clear azure sky, pale golden-cream horizon, low warm desert
                    // sun carving sharp dune crests, crisp sky-blue shadow fill and wide distant visibility.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.18f, 0.54f, 0.90f), SkyTopBlend = 0.82f,
                        SkyHorizon = new Color(0.98f, 0.89f, 0.68f), SkyHorizonBlend = 0.78f,
                        SkyBottom = new Color(0.80f, 0.66f, 0.40f), SkyBottomBlend = 0.55f,
                        HorizonSharpness = 4.0f,
                        SunPitch = 25f, SunYaw = 58f,
                        SunColor = new Color(1.00f, 0.94f, 0.78f),
                        SkySunColor = new Color(1.00f, 0.90f, 0.64f),
                        SunIntensity = 1.76f, SunSize = 0.058f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 0.96f, 0.86f), CloudCover = 0.18f, CloudScale = 2.4f, CloudSpeed = 0.016f,
                        AmbientSky = new Color(0.44f, 0.68f, 0.98f), AmbientEquator = new Color(0.74f, 0.76f, 0.80f),
                        AmbientScale = 0.72f, FogStart = 230f, FogEnd = 780f,
                        Tonemapping = TonemappingMode.None,
                        BloomThreshold = 1.18f, BloomIntensity = 0.18f, BloomScatter = 0.56f, BloomTint = new Color(1.00f, 0.96f, 0.84f),
                        PostExposure = 0.04f, Contrast = 15f, Saturation = 14f, ColorFilter = Color.white,
                        Temperature = 4f, Tint = 0f,
                        VignetteIntensity = 0.10f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.18f, 0.12f, 0.04f)
                    };

                case TrackTheme.Forest:
                    // Fresh morning pine hollow: warm angled sunlight, deep natural evergreen shadows,
                    // neutral white-balance tint and crisp misty-spruce valley depth.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.24f, 0.56f, 0.86f), SkyTopBlend = 0.82f,
                        SkyHorizon = new Color(0.76f, 0.88f, 0.88f), SkyHorizonBlend = 0.78f,
                        SkyBottom = new Color(0.18f, 0.30f, 0.20f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.4f,
                        SunPitch = 34f, SunYaw = 48f,
                        SunColor = new Color(1.00f, 0.94f, 0.82f),
                        SkySunColor = new Color(1.00f, 0.96f, 0.84f),
                        SunIntensity = 1.68f, SunSize = 0.052f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.96f, 0.98f, 0.96f), CloudCover = 0.28f, CloudScale = 2.6f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.42f, 0.62f, 0.90f), AmbientEquator = new Color(0.56f, 0.68f, 0.72f),
                        AmbientScale = 0.72f, FogStart = 185f, FogEnd = 660f,
                        Tonemapping = TonemappingMode.None,
                        BloomThreshold = 1.22f, BloomIntensity = 0.16f, BloomScatter = 0.56f, BloomTint = Color.white,
                        PostExposure = 0.04f, Contrast = 14f, Saturation = 9f, ColorFilter = Color.white,
                        Temperature = 3f, Tint = 0f,
                        VignetteIntensity = 0.12f, VignetteSmoothness = 0.48f, VignetteColor = new Color(0.05f, 0.10f, 0.08f)
                    };

                case TrackTheme.Glacier:
                    // Crisp shaded alpine pass: sunlit snow tops near #F2F6FA, soft sky-blue hollows/shadows
                    // near #BFD3E6, controlled exposure + Neutral tonemapping so snow never blows out flat white.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.16f, 0.48f, 0.90f), SkyTopBlend = 0.80f,
                        SkyHorizon = new Color(0.74f, 0.87f, 0.97f), SkyHorizonBlend = 0.78f,
                        SkyBottom = new Color(0.62f, 0.79f, 0.94f), SkyBottomBlend = 0.55f,
                        HorizonSharpness = 4.0f,
                        SunPitch = 30f, SunYaw = 48f,
                        SunColor = new Color(1.00f, 0.97f, 0.92f),
                        SkySunColor = new Color(1.00f, 0.98f, 0.94f),
                        SunIntensity = 1.36f, SunSize = 0.048f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.95f, 0.98f, 1.00f), CloudCover = 0.24f, CloudScale = 2.6f, CloudSpeed = 0.020f,
                        AmbientSky = new Color(0.46f, 0.65f, 0.90f), AmbientEquator = new Color(0.62f, 0.76f, 0.90f),
                        AmbientScale = 0.50f, FogStart = 250f, FogEnd = 860f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.48f, BloomIntensity = 0.09f, BloomScatter = 0.52f, BloomTint = new Color(0.92f, 0.97f, 1.00f),
                        PostExposure = -0.22f, Contrast = 10f, Saturation = 10f, ColorFilter = Color.white,
                        Temperature = -2f, Tint = 0f,
                        VignetteIntensity = 0.08f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.08f, 0.16f, 0.28f)
                    };

                case TrackTheme.Beach:
                    // Warm sunlit tropical coast: rich golden sand (#E9CF98-#D9B77A), wet shoreline sand,
                    // saturated turquoise sea, controlled exposure and neutral white balance so sand & white fences never clip.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.09f, 0.54f, 0.93f), SkyTopBlend = 0.78f,
                        SkyHorizon = new Color(0.62f, 0.89f, 0.96f), SkyHorizonBlend = 0.72f,
                        SkyBottom = new Color(0.12f, 0.58f, 0.76f), SkyBottomBlend = 0.55f,
                        HorizonSharpness = 3.8f,
                        SunPitch = 40f, SunYaw = 34f,
                        SunColor = new Color(1.00f, 0.96f, 0.88f),
                        SkySunColor = new Color(1.00f, 0.96f, 0.86f),
                        SunIntensity = 1.38f, SunSize = 0.044f, ShadowStrength = 0.88f,
                        CloudColor = new Color(0.98f, 0.99f, 1.00f), CloudCover = 0.24f, CloudScale = 2.4f, CloudSpeed = 0.024f,
                        AmbientSky = new Color(0.42f, 0.66f, 0.94f), AmbientEquator = new Color(0.62f, 0.78f, 0.88f),
                        AmbientScale = 0.56f, FogStart = 260f, FogEnd = 860f,
                        Tonemapping = TonemappingMode.Neutral,
                        BloomThreshold = 1.48f, BloomIntensity = 0.10f, BloomScatter = 0.52f, BloomTint = Color.white,
                        PostExposure = -0.18f, Contrast = 9f, Saturation = 14f, ColorFilter = Color.white,
                        Temperature = -1f, Tint = 0f,
                        VignetteIntensity = 0.08f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.04f, 0.14f, 0.18f)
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
                    // Warm golden late-afternoon harvest countryside: natural earthy greens & golden wheat
                    // (never neon!), crisp red barn contrast, soft blue shadow side and clear far horizon.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.24f, 0.56f, 0.88f), SkyTopBlend = 0.84f,
                        SkyHorizon = new Color(0.96f, 0.88f, 0.72f), SkyHorizonBlend = 0.80f,
                        SkyBottom = new Color(0.36f, 0.46f, 0.24f), SkyBottomBlend = 0.85f,
                        HorizonSharpness = 3.8f,
                        SunPitch = 28f, SunYaw = 54f,
                        SunColor = new Color(1.00f, 0.92f, 0.78f),
                        SkySunColor = new Color(1.00f, 0.90f, 0.70f),
                        SunIntensity = 1.68f, SunSize = 0.056f, ShadowStrength = 0.87f,
                        CloudColor = new Color(1.00f, 0.96f, 0.88f), CloudCover = 0.26f, CloudScale = 2.5f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.44f, 0.62f, 0.92f), AmbientEquator = new Color(0.68f, 0.70f, 0.74f),
                        AmbientScale = 0.74f, FogStart = 210f, FogEnd = 720f,
                        Tonemapping = TonemappingMode.None,
                        BloomThreshold = 1.22f, BloomIntensity = 0.17f, BloomScatter = 0.56f, BloomTint = new Color(1.00f, 0.96f, 0.88f),
                        PostExposure = 0.02f, Contrast = 14f, Saturation = 8f, ColorFilter = Color.white,
                        Temperature = 4f, Tint = 1f,
                        VignetteIntensity = 0.10f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.12f, 0.10f, 0.06f)
                    };

                case TrackTheme.Mesa:
                    // Clear blue-teal upper sky, pale peach-gold horizon, neutral grade, cool violet shadows, lighter far haze.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.20f, 0.54f, 0.72f), SkyTopBlend = 0.94f,
                        SkyHorizon = new Color(0.98f, 0.85f, 0.67f), SkyHorizonBlend = 0.86f,
                        SkyBottom = new Color(0.76f, 0.64f, 0.48f), SkyBottomBlend = 0.65f,
                        HorizonSharpness = 4.6f,
                        SunPitch = 26f, SunYaw = 64f,
                        SunColor = new Color(1.00f, 0.93f, 0.80f),
                        SkySunColor = new Color(1.00f, 0.88f, 0.66f),
                        SunIntensity = 1.65f, SunSize = 0.060f, ShadowStrength = 0.88f,
                        CloudColor = new Color(1.00f, 0.95f, 0.88f), CloudCover = 0.26f, CloudScale = 2.5f, CloudSpeed = 0.018f,
                        AmbientSky = new Color(0.50f, 0.56f, 0.90f), AmbientEquator = new Color(0.58f, 0.52f, 0.80f),
                        AmbientScale = 0.78f, FogStart = 260f, FogEnd = 860f,
                        Tonemapping = TonemappingMode.None,
                        BloomThreshold = 1.25f, BloomIntensity = 0.20f, BloomScatter = 0.58f, BloomTint = Color.white,
                        PostExposure = 0.02f, Contrast = 14f, Saturation = 12f, ColorFilter = Color.white,
                        Temperature = 0f, Tint = 0f,
                        VignetteIntensity = 0.10f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.12f, 0.10f, 0.20f)
                    };

                case TrackTheme.Riverside:
                    // Warm golden late afternoon over the Tigris: clear soft blue sky with light clouds,
                    // gentle pale-cream river haze, warm sun ahead-right with cool readable lane shadows, no orange wash.
                    return new WorldMood
                    {
                        SkyTop = new Color(0.30f, 0.62f, 0.88f), SkyTopBlend = 0.88f,
                        SkyHorizon = new Color(0.92f, 0.88f, 0.78f), SkyHorizonBlend = 0.84f,
                        SkyBottom = new Color(0.72f, 0.67f, 0.56f), SkyBottomBlend = 0.60f,
                        HorizonSharpness = 4.2f,
                        SunPitch = 30f, SunYaw = -32f,
                        SunColor = new Color(1.00f, 0.94f, 0.82f),
                        SkySunColor = new Color(1.00f, 0.92f, 0.74f),
                        SunIntensity = 1.72f, SunSize = 0.056f, ShadowStrength = 0.86f,
                        CloudColor = new Color(1.00f, 0.98f, 0.94f), CloudCover = 0.22f, CloudScale = 2.6f, CloudSpeed = 0.016f,
                        AmbientSky = new Color(0.48f, 0.65f, 0.92f), AmbientEquator = new Color(0.66f, 0.68f, 0.74f),
                        AmbientScale = 0.74f, FogStart = 185f, FogEnd = 680f,
                        Tonemapping = TonemappingMode.None,
                        BloomThreshold = 1.22f, BloomIntensity = 0.18f, BloomScatter = 0.56f, BloomTint = Color.white,
                        PostExposure = 0.04f, Contrast = 14f, Saturation = 12f, ColorFilter = Color.white,
                        Temperature = 2f, Tint = 0f,
                        VignetteIntensity = 0.09f, VignetteSmoothness = 0.50f, VignetteColor = new Color(0.10f, 0.12f, 0.18f)
                    };

                default:
                    return MoodFor(TrackTheme.SunnyMeadow);
            }
        }
    }
}
