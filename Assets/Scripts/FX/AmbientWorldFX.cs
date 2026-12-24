using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// One small pooled camera-following ambient particle emitter for Balanced and Best tiers.
    /// Strict budget: at most 60 live particles total, strictly kept out of the near 4 m sphere
    /// around the camera, zero per-frame allocations, and themed uniquely for all 14 worlds.
    /// </summary>
    public class AmbientWorldFX : MonoBehaviour
    {
        const int BestMaxLive = 58;
        const int BalancedMaxLive = 38;
        const int RealRiversideDustCap = 60;
        const int SwallowCount = 12;
        const float MinCamDist = 4.0f;
        const float MinCamDistSq = MinCamDist * MinCamDist;
        const float MaxCamDistSq = 38f * 38f;
        const float SpawnNearDist = 5.4f;
        const float SpawnFarDist = 25.0f;

        // 2 thin bread-oven smoke columns far behind the old-Baghdad houses (clear of all roads).
        static readonly Vector3[] RealOvenOrigins =
        {
            new Vector3( 92f, 10.5f,  74f), // deep inside infield courtyard quarter, >115 m from every lane
            new Vector3(-58f, 10.5f, 266f)  // far behind northern old-town terrace houses
        };
        static readonly Vector3 SwallowFlockCenter = new Vector3(72f, 30.0f, -128f); // high over mid-Tigris

        struct SwallowBird
        {
            public Transform Root;
            public Transform WingL;
            public Transform WingR;
            public float RadiusX;
            public float RadiusZ;
            public float AngularSpeed;
            public float Angle;
            public float BaseAltOffset;
            public float WaveAmp;
            public float WaveFreq;
            public float Phase;
            public float FlapPhase;
        }

        struct ChannelSpec
        {
            public bool Enabled;
            public Texture2D Texture;
            public bool Additive;
            public bool Stretched;
            public bool UseSheet4x4;
            public float Gravity;
            public Color ColorA;
            public Color ColorB;
            public Color ColorC;
            public float SizeMin;
            public float SizeMax;
            public float LifeMin;
            public float LifeMax;
            public float RateBest;
            public float RateBalanced;
            public Vector3 VelMin;
            public Vector3 VelMax;
            public float HeightMin;
            public float HeightMax;
            public float SpinSpeed;
            public float NoiseStrength;
            public float NoiseFreq;
            public float MaxScreenSize;
        }

        static AmbientWorldFX _instance;
        static AnimationCurve _sizeBellCurve;
        static Gradient _fadeSoftGrad;
        static Gradient _fadeSparkleGrad;
        static AnimationCurve _ovenSmokeSizeCurve;
        static Gradient _ovenSmokeAlphaGrad;
        static Mesh _swallowBodyMesh;
        static Mesh _swallowWingLMesh;
        static Mesh _swallowWingRMesh;

        ParticleSystem _primary;
        ParticleSystem _secondary;
        Camera _camera;
        TrackTheme _theme;
        LookTier _tier;
        bool _realActive;
        bool _realRiverside;
        bool _configured;

        // World-anchored Riverside real-look extras (oven smoke columns + river swallows; null otherwise).
        GameObject _realWorldRoot;
        ParticleSystem _ovenSmokePS;
        float _ovenSmokeAccum;
        SwallowBird[] _swallows;
        float _swallowClock;

        ChannelSpec _primarySpec;
        ChannelSpec _secondarySpec;
        int _liveCap = BalancedMaxLive;
        float _accumPrimary;
        float _accumSecondary;

        readonly ParticleSystem.Particle[] _particleBuf = new ParticleSystem.Particle[64];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _sizeBellCurve = null;
            _fadeSoftGrad = null;
            _fadeSparkleGrad = null;
            _ovenSmokeSizeCurve = null;
            _ovenSmokeAlphaGrad = null;
            _swallowBodyMesh = null;
            _swallowWingLMesh = null;
            _swallowWingRMesh = null;
        }

        static void EnsureCurves()
        {
            if (_sizeBellCurve != null) return;

            _sizeBellCurve = new AnimationCurve(
                new Keyframe(0f, 0.35f, 2.2f, 2.2f),
                new Keyframe(0.22f, 1.0f, 0f, 0f),
                new Keyframe(0.80f, 1.0f, 0f, 0f),
                new Keyframe(1f, 0.30f, -2.0f, -2.0f));

            _fadeSoftGrad = new Gradient();
            _fadeSoftGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.0f, 0f),
                    new GradientAlphaKey(1.0f, 0.16f),
                    new GradientAlphaKey(0.92f, 0.78f),
                    new GradientAlphaKey(0.0f, 1f)
                });

            _fadeSparkleGrad = new Gradient();
            _fadeSparkleGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.0f, 0f),
                    new GradientAlphaKey(1.0f, 0.22f),
                    new GradientAlphaKey(0.65f, 0.50f),
                    new GradientAlphaKey(1.0f, 0.72f),
                    new GradientAlphaKey(0.0f, 1f)
                });
        }

        /// <summary>Configures or updates the pooled ambient emitter for the active world and graphics tier.</summary>
        public static void Apply(TrackTheme theme, Camera cam, LookTier tier)
        {
            if (tier == LookTier.Classic)
            {
                Cleanup();
                return;
            }

            if (_instance == null)
            {
                var go = new GameObject("CR_AmbientWorldFX");
                _instance = go.AddComponent<AmbientWorldFX>();
            }

            _instance.Configure(theme, cam, tier);
        }

        /// <summary>Destroys the pooled ambient emitter cleanly (called on Classic switch or WorldLook.Cleanup).</summary>
        public static void Cleanup()
        {
            if (_instance != null)
            {
                var go = _instance.gameObject;
                _instance = null;
                Build.SafeDestroy(go);
            }
        }

        void OnDestroy()
        {
            DestroyRealWorldExtras();
            if (_instance == this)
                _instance = null;
        }

        void EnsureSystems()
        {
            if (_primary != null && _secondary != null) return;
            EnsureCurves();
            _primary = CreateChannel("AmbientPrimary");
            _secondary = CreateChannel("AmbientSecondary");
        }

        ParticleSystem CreateChannel(string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = 3f;
            main.startSpeed = 0f;
            main.startSize = 0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = RealRiversideDustCap;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, _sizeBellCurve);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(_fadeSoftGrad);

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.maxParticleSize = 0.14f;

            return ps;
        }

        void Configure(TrackTheme theme, Camera cam, LookTier tier)
        {
            EnsureSystems();
            bool realActive = RealLook.Active;
            bool realRiverside = realActive && theme == TrackTheme.Riverside;
            bool changed = !_configured || _theme != theme || _tier != tier || _realActive != realActive || _realRiverside != realRiverside;
            _camera = cam;
            _theme = theme;
            _tier = tier;
            _realActive = realActive;
            _realRiverside = realRiverside;
            _configured = true;

            if (!changed) return;

            bool isBest = tier == LookTier.Best;
            _liveCap = realRiverside ? RealRiversideDustCap : (isBest ? BestMaxLive : BalancedMaxLive);
            _accumPrimary = 0f;
            _accumSecondary = 0f;

            if (realRiverside)
            {
                BuildRealRiversideDustSpec(out _primarySpec, out _secondarySpec);
                SetupRealWorldExtras();
            }
            else if (realActive)
            {
                DestroyRealWorldExtras();
                BuildRealThemeSpecs(theme, out _primarySpec, out _secondarySpec);
            }
            else
            {
                DestroyRealWorldExtras();
                BuildThemeSpecs(theme, out _primarySpec, out _secondarySpec);
            }

            int primCap = _secondarySpec.Enabled ? (_liveCap * 58) / 100 : _liveCap;
            int secCap = _secondarySpec.Enabled ? _liveCap - primCap : 0;

            ApplyChannelSpec(_primary, _primarySpec, primCap);
            ApplyChannelSpec(_secondary, _secondarySpec, secCap);

            Camera targetCam = _camera != null ? _camera : Camera.main;
            if (targetCam != null)
            {
                transform.position = targetCam.transform.position;
                Prewarm(targetCam);
            }
        }

        static void ApplyChannelSpec(ParticleSystem ps, ChannelSpec spec, int maxParticles)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!spec.Enabled || maxParticles <= 0)
            {
                ps.gameObject.SetActive(false);
                return;
            }

            ps.gameObject.SetActive(true);
            var main = ps.main;
            main.maxParticles = Mathf.Min(maxParticles, RealRiversideDustCap);
            main.startLifetime = (spec.LifeMin + spec.LifeMax) * 0.5f;
            main.gravityModifier = spec.Gravity;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            colOverLife.color = new ParticleSystem.MinMaxGradient(spec.Additive ? _fadeSparkleGrad : _fadeSoftGrad);

            var noise = ps.noise;
            noise.enabled = spec.NoiseStrength > 0.001f;
            noise.strength = spec.NoiseStrength;
            noise.frequency = spec.NoiseFreq;
            noise.scrollSpeed = 0.25f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var sheet = ps.textureSheetAnimation;
            if (spec.UseSheet4x4)
            {
                sheet.enabled = true;
                sheet.mode = ParticleSystemAnimationMode.Grid;
                sheet.numTilesX = 4;
                sheet.numTilesY = 4;
                sheet.animation = ParticleSystemAnimationType.WholeSheet;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 15.99f / 16f);
            }
            else
            {
                sheet.enabled = false;
            }

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            if (spec.UseSheet4x4)
            {
                rend.sharedMaterial = MatFactory.TransparentSurface(
                    spec.Texture, Color.white, false, false, -2, 2.6f, 5.8f);
            }
            else
            {
                rend.sharedMaterial = spec.Additive
                    ? MatFactory.ParticleAdditive(spec.Texture, Color.white, 2)
                    : MatFactory.ParticleAlpha(spec.Texture, Color.white, -1);
            }

            if (spec.Stretched)
            {
                rend.renderMode = ParticleSystemRenderMode.Stretch;
                rend.cameraVelocityScale = 0f;
                rend.velocityScale = 0.08f;
                rend.lengthScale = 2.6f;
            }
            else
            {
                rend.renderMode = ParticleSystemRenderMode.Billboard;
                rend.alignment = ParticleSystemRenderSpace.View;
            }
            rend.maxParticleSize = spec.MaxScreenSize;

            ps.Play();
        }

        void Prewarm(Camera cam)
        {
            Vector3 camPos = cam.transform.position;
            Vector3 camFwd = cam.transform.forward;
            Vector3 camRight = cam.transform.right;

            int warmPrimary = _secondarySpec.Enabled ? 10 : 18;
            if (_tier == LookTier.Balanced) warmPrimary = (warmPrimary * 2) / 3;

            for (int i = 0; i < warmPrimary; i++)
                EmitOne(_primary, _primarySpec, camPos, camFwd, camRight);

            if (_secondarySpec.Enabled)
            {
                int warmSec = _tier == LookTier.Best ? 8 : 5;
                for (int i = 0; i < warmSec; i++)
                    EmitOne(_secondary, _secondarySpec, camPos, camFwd, camRight);
            }

            if (!Application.isPlaying)
            {
                _primary.Simulate(0.35f, false, false);
                if (_secondarySpec.Enabled) _secondary.Simulate(0.35f, false, false);
            }
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;

            LookTier currentTier = LookSettings.Current;
            if (currentTier == LookTier.Classic)
            {
                if (_primary != null) _primary.Clear();
                if (_secondary != null) _secondary.Clear();
                if (_realWorldRoot != null)
                {
                    DestroyRealWorldExtras();
                    _realRiverside = false;
                }
                return;
            }

            if (!_configured || _primary == null) return;

            Camera cam = _camera != null ? _camera : Camera.main;
            if (cam == null) return;

            Vector3 camPos = cam.transform.position;
            transform.position = camPos;

            // Keep every live ambient particle strictly outside the near 4 m sphere around the camera.
            CullNearAndFar(_primary, camPos);
            if (_secondarySpec.Enabled && _secondary != null)
                CullNearAndFar(_secondary, camPos);

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;
            if (dt > 0.06f) dt = 0.06f;

            if (_realActive != RealLook.Active)
            {
                Configure(_theme, cam, currentTier);
            }
            else if (_realRiverside)
            {
                UpdateRealOvenSmoke(dt);
                UpdateRealSwallows(dt);
            }

            bool isBest = currentTier == LookTier.Best;
            int cap = _realRiverside ? RealRiversideDustCap : (isBest ? BestMaxLive : BalancedMaxLive);
            float weatherScale = 1f;
            if (Weather.ReducedEffects)
            {
                cap = Mathf.Min(cap, 18);
                weatherScale *= 0.35f;
            }
            if (Weather.Active && Weather.Intensity > 0.05f)
            {
                // Yield smoothly to WeatherFX during active rain, storm, snow, dust or fog so
                // particles never stack overdraw or clash visually (e.g. petals in a downpour).
                float wi = Weather.Intensity;
                if (Weather.Kind == WeatherKind.Fog)
                    weatherScale *= Mathf.Lerp(1f, 0.50f, wi);
                else if (Weather.Kind != WeatherKind.Clear)
                    weatherScale *= Mathf.Clamp01(1f - wi * 1.25f);
            }
            if (weatherScale <= 0.01f) return;

            int live = _primary.particleCount + (_secondarySpec.Enabled && _secondary != null ? _secondary.particleCount : 0);
            if (live >= cap) return;

            Vector3 camFwd = cam.transform.forward;
            Vector3 camRight = cam.transform.right;

            // Emit primary ambient channel
            if (_primarySpec.Enabled)
            {
                float rate = (isBest ? _primarySpec.RateBest : _primarySpec.RateBalanced) * weatherScale;
                _accumPrimary += rate * dt;
                int count = (int)_accumPrimary;
                if (count > 3) count = 3;
                if (count > 0)
                {
                    _accumPrimary -= count;
                    for (int i = 0; i < count && live < cap; i++)
                    {
                        EmitOne(_primary, _primarySpec, camPos, camFwd, camRight);
                        live++;
                    }
                }
            }

            // Emit secondary ambient channel (Swamp fireflies, Volcano embers)
            if (_secondarySpec.Enabled && _secondary != null && live < cap)
            {
                float rate = (isBest ? _secondarySpec.RateBest : _secondarySpec.RateBalanced) * weatherScale;
                _accumSecondary += rate * dt;
                int count = (int)_accumSecondary;
                if (count > 2) count = 2;
                if (count > 0)
                {
                    _accumSecondary -= count;
                    for (int i = 0; i < count && live < cap; i++)
                    {
                        EmitOne(_secondary, _secondarySpec, camPos, camFwd, camRight);
                        live++;
                    }
                }
            }
        }

        void CullNearAndFar(ParticleSystem ps, Vector3 camPos)
        {
            if (ps == null || ps.particleCount <= 0) return;
            int count = ps.GetParticles(_particleBuf);
            bool modified = false;
            for (int i = 0; i < count; i++)
            {
                Vector3 delta = _particleBuf[i].position - camPos;
                float sq = delta.sqrMagnitude;
                if (sq < MinCamDistSq || sq > MaxCamDistSq)
                {
                    _particleBuf[i].remainingLifetime = 0f;
                    modified = true;
                }
            }
            if (modified)
                ps.SetParticles(_particleBuf, count);
        }

        static void EmitOne(ParticleSystem ps, ChannelSpec spec, Vector3 camPos, Vector3 camFwd, Vector3 camRight)
        {
            // Spawn forward in the camera view shell [5.4m .. 25m], strictly clear of the 4m near sphere.
            Vector3 flatFwd = new Vector3(camFwd.x, 0f, camFwd.z);
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Vector3 flatRight = new Vector3(camRight.x, 0f, camRight.z);
            if (flatRight.sqrMagnitude < 1e-4f) flatRight = Vector3.right;
            flatRight.Normalize();

            float fwdDist = Random.Range(SpawnNearDist, SpawnFarDist);
            float lateralSpan = Mathf.Lerp(4.8f, 15.0f, (fwdDist - SpawnNearDist) / (SpawnFarDist - SpawnNearDist));
            float lateral = Random.Range(-lateralSpan, lateralSpan);
            float height = Random.Range(spec.HeightMin, spec.HeightMax);

            Vector3 spawnPos = camPos + flatFwd * fwdDist + flatRight * lateral + Vector3.up * height;
            if ((spawnPos - camPos).sqrMagnitude < (MinCamDist + 0.8f) * (MinCamDist + 0.8f))
                spawnPos = camPos + flatFwd * (SpawnNearDist + 1.2f) + Vector3.up * height;

            Vector3 vel = new Vector3(
                Random.Range(spec.VelMin.x, spec.VelMax.x),
                Random.Range(spec.VelMin.y, spec.VelMax.y),
                Random.Range(spec.VelMin.z, spec.VelMax.z));
            if (Weather.Active)
                vel += Weather.WindVector * 0.25f;

            float pick = Random.value;
            Color col = pick < 0.34f ? spec.ColorA : (pick < 0.68f ? spec.ColorB : spec.ColorC);

            var ep = new ParticleSystem.EmitParams();
            ep.position = spawnPos;
            ep.velocity = vel;
            ep.startSize = Random.Range(spec.SizeMin, spec.SizeMax);
            ep.startLifetime = Random.Range(spec.LifeMin, spec.LifeMax);
            ep.startColor = col;
            ep.rotation = spec.Stretched ? 0f : Random.Range(0f, 360f);
            ep.angularVelocity = spec.Stretched ? 0f : Random.Range(-spec.SpinSpeed, spec.SpinSpeed);

            ps.Emit(ep, 1);
        }

        // =====================================================================================
        //  PER-WORLD AMBIENT PARTICLE RECIPES (all 14 worlds)
        // =====================================================================================

        static void BuildThemeSpecs(TrackTheme theme, out ChannelSpec primary, out ChannelSpec secondary)
        {
            secondary = default(ChannelSpec);

            switch (theme)
            {
                case TrackTheme.SunnyMeadow:
                    // Falling petals
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.LeafFlake,
                        Additive = false,
                        ColorA = new Color(1.00f, 0.72f, 0.84f, 0.86f),
                        ColorB = new Color(1.00f, 0.96f, 0.86f, 0.84f),
                        ColorC = new Color(1.00f, 0.88f, 0.48f, 0.84f),
                        SizeMin = 0.14f, SizeMax = 0.24f,
                        LifeMin = 3.0f, LifeMax = 4.6f,
                        RateBest = 14f, RateBalanced = 9f,
                        VelMin = new Vector3(-0.9f, -1.5f, -0.6f),
                        VelMax = new Vector3( 1.2f, -0.8f,  0.8f),
                        HeightMin = -1.0f, HeightMax = 8.5f,
                        SpinSpeed = 140f, NoiseStrength = 0.55f, NoiseFreq = 0.45f,
                        MaxScreenSize = 0.08f
                    };
                    break;

                case TrackTheme.Forest:
                    // Drifting leaves
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.LeafFlake,
                        Additive = false,
                        ColorA = new Color(0.38f, 0.62f, 0.26f, 0.88f),
                        ColorB = new Color(0.76f, 0.54f, 0.20f, 0.88f),
                        ColorC = new Color(0.56f, 0.68f, 0.24f, 0.86f),
                        SizeMin = 0.18f, SizeMax = 0.30f,
                        LifeMin = 3.4f, LifeMax = 5.0f,
                        RateBest = 13f, RateBalanced = 8f,
                        VelMin = new Vector3(-1.0f, -1.3f, -0.7f),
                        VelMax = new Vector3( 1.0f, -0.6f,  0.7f),
                        HeightMin = -1.0f, HeightMax = 8.5f,
                        SpinSpeed = 150f, NoiseStrength = 0.65f, NoiseFreq = 0.40f,
                        MaxScreenSize = 0.09f
                    };
                    break;

                case TrackTheme.Farm:
                    // Pollen motes
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.Droplet,
                        Additive = false,
                        ColorA = new Color(1.00f, 0.90f, 0.52f, 0.62f),
                        ColorB = new Color(0.98f, 0.96f, 0.80f, 0.56f),
                        ColorC = new Color(0.96f, 0.82f, 0.42f, 0.58f),
                        SizeMin = 0.09f, SizeMax = 0.17f,
                        LifeMin = 3.0f, LifeMax = 4.8f,
                        RateBest = 14f, RateBalanced = 9f,
                        VelMin = new Vector3(-0.6f, -0.18f, -0.5f),
                        VelMax = new Vector3( 0.8f,  0.24f,  0.6f),
                        HeightMin = -2.2f, HeightMax = 5.2f,
                        SpinSpeed = 40f, NoiseStrength = 0.40f, NoiseFreq = 0.50f,
                        MaxScreenSize = 0.06f
                    };
                    break;

                case TrackTheme.Swamp:
                    // Mist wisps (primary) + Fireflies (secondary)
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.SoftPuff,
                        Additive = false,
                        ColorA = new Color(0.68f, 0.76f, 0.64f, 0.16f),
                        ColorB = new Color(0.60f, 0.68f, 0.58f, 0.14f),
                        ColorC = new Color(0.74f, 0.80f, 0.68f, 0.15f),
                        SizeMin = 1.6f, SizeMax = 2.8f,
                        LifeMin = 3.6f, LifeMax = 5.2f,
                        RateBest = 6f, RateBalanced = 4f,
                        VelMin = new Vector3(-0.5f, -0.05f, -0.4f),
                        VelMax = new Vector3( 0.6f,  0.12f,  0.4f),
                        HeightMin = -3.2f, HeightMax = 1.8f,
                        SpinSpeed = 16f, NoiseStrength = 0.25f, NoiseFreq = 0.25f,
                        MaxScreenSize = 0.18f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.Droplet,
                        Additive = true,
                        ColorA = new Color(0.78f, 1.00f, 0.28f, 0.90f),
                        ColorB = new Color(0.95f, 1.00f, 0.45f, 0.86f),
                        ColorC = new Color(0.58f, 0.96f, 0.32f, 0.84f),
                        SizeMin = 0.13f, SizeMax = 0.22f,
                        LifeMin = 2.2f, LifeMax = 3.6f,
                        RateBest = 8f, RateBalanced = 5f,
                        VelMin = new Vector3(-0.4f, -0.25f, -0.4f),
                        VelMax = new Vector3( 0.4f,  0.35f,  0.4f),
                        HeightMin = -2.6f, HeightMax = 3.2f,
                        SpinSpeed = 0f, NoiseStrength = 0.65f, NoiseFreq = 0.70f,
                        MaxScreenSize = 0.06f
                    };
                    break;

                case TrackTheme.Dunes:
                    // Blowing sand streaks
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.SparkStreak,
                        Additive = false,
                        Stretched = true,
                        ColorA = new Color(0.96f, 0.82f, 0.52f, 0.48f),
                        ColorB = new Color(0.92f, 0.74f, 0.42f, 0.44f),
                        ColorC = new Color(0.98f, 0.88f, 0.64f, 0.42f),
                        SizeMin = 0.12f, SizeMax = 0.20f,
                        LifeMin = 1.1f, LifeMax = 2.0f,
                        RateBest = 24f, RateBalanced = 16f,
                        VelMin = new Vector3( 6.5f, -0.9f, -1.2f),
                        VelMax = new Vector3(11.0f, -0.2f,  1.2f),
                        HeightMin = -3.0f, HeightMax = 2.8f,
                        SpinSpeed = 0f, NoiseStrength = 0.20f, NoiseFreq = 0.45f,
                        MaxScreenSize = 0.10f
                    };
                    break;

                case TrackTheme.Beach:
                    // Sea spray sparkle
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.Droplet,
                        Additive = true,
                        ColorA = new Color(0.88f, 0.98f, 1.00f, 0.68f),
                        ColorB = new Color(0.68f, 0.94f, 1.00f, 0.62f),
                        ColorC = new Color(1.00f, 0.98f, 0.92f, 0.64f),
                        SizeMin = 0.10f, SizeMax = 0.18f,
                        LifeMin = 1.8f, LifeMax = 3.0f,
                        RateBest = 16f, RateBalanced = 10f,
                        VelMin = new Vector3(-1.4f, -0.3f, -0.8f),
                        VelMax = new Vector3( 1.6f,  0.4f,  0.8f),
                        HeightMin = -2.4f, HeightMax = 4.6f,
                        SpinSpeed = 60f, NoiseStrength = 0.35f, NoiseFreq = 0.55f,
                        MaxScreenSize = 0.06f
                    };
                    break;

                case TrackTheme.Glacier:
                    // Light snowfall
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.SoftPuff,
                        Additive = false,
                        ColorA = new Color(0.95f, 0.98f, 1.00f, 0.84f),
                        ColorB = new Color(0.86f, 0.94f, 1.00f, 0.78f),
                        ColorC = new Color(0.98f, 0.99f, 1.00f, 0.80f),
                        SizeMin = 0.12f, SizeMax = 0.22f,
                        LifeMin = 2.8f, LifeMax = 4.4f,
                        RateBest = 16f, RateBalanced = 10f,
                        VelMin = new Vector3(-0.9f, -2.5f, -0.7f),
                        VelMax = new Vector3( 0.9f, -1.5f,  0.7f),
                        HeightMin = -0.8f, HeightMax = 9.0f,
                        SpinSpeed = 90f, NoiseStrength = 0.45f, NoiseFreq = 0.50f,
                        MaxScreenSize = 0.07f
                    };
                    break;

                case TrackTheme.Volcano:
                    // Ash flakes (primary) + Glowing rising embers (secondary)
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.LeafFlake,
                        Additive = false,
                        ColorA = new Color(0.24f, 0.22f, 0.24f, 0.70f),
                        ColorB = new Color(0.38f, 0.35f, 0.36f, 0.62f),
                        ColorC = new Color(0.18f, 0.17f, 0.19f, 0.66f),
                        SizeMin = 0.13f, SizeMax = 0.23f,
                        LifeMin = 2.6f, LifeMax = 4.2f,
                        RateBest = 10f, RateBalanced = 6f,
                        VelMin = new Vector3(-0.9f, -1.1f, -0.8f),
                        VelMax = new Vector3( 0.9f, -0.4f,  0.8f),
                        HeightMin = -1.2f, HeightMax = 7.5f,
                        SpinSpeed = 130f, NoiseStrength = 0.50f, NoiseFreq = 0.45f,
                        MaxScreenSize = 0.07f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.Droplet,
                        Additive = true,
                        ColorA = new Color(1.00f, 0.46f, 0.10f, 0.95f),
                        ColorB = new Color(1.00f, 0.78f, 0.22f, 0.92f),
                        ColorC = new Color(1.00f, 0.30f, 0.08f, 0.90f),
                        SizeMin = 0.11f, SizeMax = 0.20f,
                        LifeMin = 1.8f, LifeMax = 3.2f,
                        RateBest = 10f, RateBalanced = 6f,
                        VelMin = new Vector3(-0.6f, 0.6f, -0.6f),
                        VelMax = new Vector3( 0.8f, 1.8f,  0.6f),
                        HeightMin = -3.0f, HeightMax = 3.5f,
                        SpinSpeed = 0f, NoiseStrength = 0.60f, NoiseFreq = 0.65f,
                        MaxScreenSize = 0.06f
                    };
                    break;

                case TrackTheme.CandyCanyon:
                    // Sugar sparkles
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.Droplet,
                        Additive = true,
                        ColorA = new Color(1.00f, 0.70f, 0.88f, 0.82f),
                        ColorB = new Color(0.68f, 0.98f, 0.90f, 0.80f),
                        ColorC = new Color(1.00f, 0.94f, 0.68f, 0.82f),
                        SizeMin = 0.11f, SizeMax = 0.19f,
                        LifeMin = 2.0f, LifeMax = 3.4f,
                        RateBest = 16f, RateBalanced = 10f,
                        VelMin = new Vector3(-0.5f, -0.35f, -0.5f),
                        VelMax = new Vector3( 0.5f,  0.30f,  0.5f),
                        HeightMin = -2.0f, HeightMax = 5.8f,
                        SpinSpeed = 80f, NoiseStrength = 0.35f, NoiseFreq = 0.55f,
                        MaxScreenSize = 0.06f
                    };
                    break;

                case TrackTheme.RobotFactory:
                    // Steam wisps
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.SoftPuff,
                        Additive = false,
                        ColorA = new Color(0.88f, 0.92f, 0.96f, 0.22f),
                        ColorB = new Color(0.76f, 0.80f, 0.86f, 0.18f),
                        ColorC = new Color(0.92f, 0.94f, 0.98f, 0.20f),
                        SizeMin = 1.15f, SizeMax = 2.15f,
                        LifeMin = 2.6f, LifeMax = 4.2f,
                        RateBest = 11f, RateBalanced = 7f,
                        VelMin = new Vector3(-0.4f, 0.55f, -0.4f),
                        VelMax = new Vector3( 0.5f, 1.15f,  0.4f),
                        HeightMin = -3.2f, HeightMax = 2.4f,
                        SpinSpeed = 24f, NoiseStrength = 0.30f, NoiseFreq = 0.35f,
                        MaxScreenSize = 0.15f
                    };
                    break;

                case TrackTheme.NeonCity:
                    // Soft city dust motes catching neon night light
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.SoftPuff,
                        Additive = true,
                        ColorA = new Color(0.68f, 0.92f, 1.00f, 0.42f),
                        ColorB = new Color(1.00f, 0.56f, 0.88f, 0.38f),
                        ColorC = new Color(0.84f, 0.88f, 0.98f, 0.36f),
                        SizeMin = 0.11f, SizeMax = 0.20f,
                        LifeMin = 2.6f, LifeMax = 4.2f,
                        RateBest = 14f, RateBalanced = 9f,
                        VelMin = new Vector3(-0.4f, -0.20f, -0.4f),
                        VelMax = new Vector3( 0.4f,  0.22f,  0.4f),
                        HeightMin = -2.2f, HeightMax = 5.4f,
                        SpinSpeed = 45f, NoiseStrength = 0.30f, NoiseFreq = 0.45f,
                        MaxScreenSize = 0.06f
                    };
                    break;

                case TrackTheme.Mine:
                    // Glinting crystal dust
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.Droplet,
                        Additive = true,
                        ColorA = new Color(0.42f, 0.94f, 1.00f, 0.84f),
                        ColorB = new Color(0.80f, 0.50f, 1.00f, 0.82f),
                        ColorC = new Color(0.90f, 0.96f, 1.00f, 0.78f),
                        SizeMin = 0.10f, SizeMax = 0.19f,
                        LifeMin = 2.2f, LifeMax = 3.6f,
                        RateBest = 15f, RateBalanced = 10f,
                        VelMin = new Vector3(-0.35f, -0.18f, -0.35f),
                        VelMax = new Vector3( 0.35f,  0.22f,  0.35f),
                        HeightMin = -2.2f, HeightMax = 5.4f,
                        SpinSpeed = 50f, NoiseStrength = 0.32f, NoiseFreq = 0.50f,
                        MaxScreenSize = 0.06f
                    };
                    break;

                case TrackTheme.Mesa:
                case TrackTheme.Riverside:
                default:
                    // Dust motes in the sunbeams
                    bool isMesa = theme == TrackTheme.Mesa;
                    primary = new ChannelSpec
                    {
                        Enabled = true,
                        Texture = FXTextures.Droplet,
                        Additive = true,
                        ColorA = isMesa ? new Color(1.00f, 0.82f, 0.54f, 0.54f) : new Color(1.00f, 0.90f, 0.64f, 0.52f),
                        ColorB = isMesa ? new Color(0.98f, 0.72f, 0.44f, 0.48f) : new Color(0.98f, 0.94f, 0.78f, 0.48f),
                        ColorC = new Color(1.00f, 0.96f, 0.82f, 0.46f),
                        SizeMin = 0.10f, SizeMax = 0.18f,
                        LifeMin = 3.0f, LifeMax = 4.6f,
                        RateBest = 14f, RateBalanced = 9f,
                        VelMin = new Vector3(-0.35f, -0.14f, -0.35f),
                        VelMax = new Vector3( 0.45f,  0.16f,  0.35f),
                        HeightMin = -2.2f, HeightMax = 5.6f,
                        SpinSpeed = 30f, NoiseStrength = 0.28f, NoiseFreq = 0.40f,
                        MaxScreenSize = 0.06f
                    };
                    break;
            }
        }

        // =====================================================================================
        //  REAL-LOOK ALL-WORLD AMBIENCE (FILM-CAMERA ONLY: SOFT LIT PARTICLES, ZERO STARS/HEARTS)
        // =====================================================================================

        static void BuildRealThemeSpecs(TrackTheme theme, out ChannelSpec primary, out ChannelSpec secondary)
        {
            secondary = default(ChannelSpec);

            switch (theme)
            {
                case TrackTheme.SunnyMeadow:
                    // Sunlit floating pollen motes + a few tiny darting meadow insects.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet, Additive = false,
                        ColorA = new Color(0.95f, 0.92f, 0.78f, 0.44f),
                        ColorB = new Color(0.92f, 0.88f, 0.72f, 0.38f),
                        ColorC = new Color(0.97f, 0.95f, 0.84f, 0.34f),
                        SizeMin = 0.036f, SizeMax = 0.072f,
                        LifeMin = 3.4f, LifeMax = 5.2f,
                        RateBest = 12f, RateBalanced = 8f,
                        VelMin = new Vector3(-0.28f, -0.08f, -0.24f),
                        VelMax = new Vector3( 0.42f,  0.14f,  0.26f),
                        HeightMin = -1.8f, HeightMax = 5.2f,
                        SpinSpeed = 20f, NoiseStrength = 0.24f, NoiseFreq = 0.42f,
                        MaxScreenSize = 0.022f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet, Additive = false,
                        ColorA = new Color(0.18f, 0.16f, 0.12f, 0.62f),
                        ColorB = new Color(0.24f, 0.20f, 0.14f, 0.56f),
                        ColorC = new Color(0.14f, 0.13f, 0.10f, 0.58f),
                        SizeMin = 0.028f, SizeMax = 0.052f,
                        LifeMin = 2.0f, LifeMax = 3.4f,
                        RateBest = 4f, RateBalanced = 2.5f,
                        VelMin = new Vector3(-0.75f, -0.35f, -0.75f),
                        VelMax = new Vector3( 0.75f,  0.40f,  0.75f),
                        HeightMin = -1.6f, HeightMax = 2.8f,
                        SpinSpeed = 0f, NoiseStrength = 0.95f, NoiseFreq = 1.45f,
                        MaxScreenSize = 0.015f
                    };
                    break;

                case TrackTheme.Farm:
                    // Warm golden straw dust wisps + sparse tiny tumbling straw chaff slivers.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.84f, 0.74f, 0.54f, 0.09f),
                        ColorB = new Color(0.79f, 0.69f, 0.49f, 0.07f),
                        ColorC = new Color(0.88f, 0.79f, 0.60f, 0.08f),
                        SizeMin = 1.40f, SizeMax = 2.40f,
                        LifeMin = 3.2f, LifeMax = 5.0f,
                        RateBest = 7f, RateBalanced = 4.5f,
                        VelMin = new Vector3(0.35f, -0.05f, -0.25f),
                        VelMax = new Vector3(1.15f,  0.14f,  0.30f),
                        HeightMin = -2.0f, HeightMax = 2.4f,
                        SpinSpeed = 12f, NoiseStrength = 0.26f, NoiseFreq = 0.28f,
                        MaxScreenSize = 0.16f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealSliver,
                        ColorA = new Color(0.82f, 0.70f, 0.42f, 0.54f),
                        ColorB = new Color(0.76f, 0.62f, 0.35f, 0.48f),
                        ColorC = new Color(0.88f, 0.78f, 0.50f, 0.46f),
                        SizeMin = 0.065f, SizeMax = 0.125f,
                        LifeMin = 2.6f, LifeMax = 4.2f,
                        RateBest = 7f, RateBalanced = 4.5f,
                        VelMin = new Vector3(0.25f, -0.42f, -0.25f),
                        VelMax = new Vector3(1.20f, -0.10f,  0.35f),
                        HeightMin = -1.2f, HeightMax = 4.8f,
                        SpinSpeed = 110f, NoiseStrength = 0.35f, NoiseFreq = 0.55f,
                        MaxScreenSize = 0.030f
                    };
                    break;

                case TrackTheme.Forest:
                    // Low soft mist banks + sparse falling pine needles.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.78f, 0.83f, 0.82f, 0.085f),
                        ColorB = new Color(0.72f, 0.78f, 0.77f, 0.070f),
                        ColorC = new Color(0.82f, 0.86f, 0.85f, 0.065f),
                        SizeMin = 2.20f, SizeMax = 3.80f,
                        LifeMin = 4.4f, LifeMax = 6.6f,
                        RateBest = 6f, RateBalanced = 4f,
                        VelMin = new Vector3(-0.35f, -0.04f, -0.30f),
                        VelMax = new Vector3( 0.45f,  0.08f,  0.35f),
                        HeightMin = -2.2f, HeightMax = 1.6f,
                        SpinSpeed = 7f, NoiseStrength = 0.18f, NoiseFreq = 0.18f,
                        MaxScreenSize = 0.22f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealSliver,
                        ColorA = new Color(0.32f, 0.36f, 0.22f, 0.66f),
                        ColorB = new Color(0.42f, 0.33f, 0.20f, 0.62f),
                        ColorC = new Color(0.26f, 0.32f, 0.19f, 0.64f),
                        SizeMin = 0.075f, SizeMax = 0.140f,
                        LifeMin = 3.0f, LifeMax = 4.8f,
                        RateBest = 8f, RateBalanced = 5f,
                        VelMin = new Vector3(-0.30f, -0.95f, -0.30f),
                        VelMax = new Vector3( 0.35f, -0.45f,  0.30f),
                        HeightMin = 0.4f, HeightMax = 6.5f,
                        SpinSpeed = 95f, NoiseStrength = 0.26f, NoiseFreq = 0.50f,
                        MaxScreenSize = 0.028f
                    };
                    break;

                case TrackTheme.Swamp:
                    // Hovering midges over the swamp + low damp bayou mist.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet,
                        ColorA = new Color(0.16f, 0.15f, 0.11f, 0.64f),
                        ColorB = new Color(0.22f, 0.20f, 0.14f, 0.56f),
                        ColorC = new Color(0.13f, 0.13f, 0.10f, 0.60f),
                        SizeMin = 0.026f, SizeMax = 0.048f,
                        LifeMin = 2.4f, LifeMax = 4.0f,
                        RateBest = 14f, RateBalanced = 9f,
                        VelMin = new Vector3(-0.55f, -0.25f, -0.55f),
                        VelMax = new Vector3( 0.55f,  0.28f,  0.55f),
                        HeightMin = -1.8f, HeightMax = 2.6f,
                        SpinSpeed = 0f, NoiseStrength = 0.90f, NoiseFreq = 1.35f,
                        MaxScreenSize = 0.014f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.64f, 0.68f, 0.58f, 0.08f),
                        ColorB = new Color(0.58f, 0.63f, 0.53f, 0.065f),
                        ColorC = new Color(0.68f, 0.72f, 0.62f, 0.07f),
                        SizeMin = 2.20f, SizeMax = 3.60f,
                        LifeMin = 4.4f, LifeMax = 6.4f,
                        RateBest = 5f, RateBalanced = 3.2f,
                        VelMin = new Vector3(-0.25f, -0.02f, -0.25f),
                        VelMax = new Vector3( 0.30f,  0.08f,  0.25f),
                        HeightMin = -2.2f, HeightMax = 1.2f,
                        SpinSpeed = 6f, NoiseStrength = 0.18f, NoiseFreq = 0.20f,
                        MaxScreenSize = 0.22f
                    };
                    break;

                case TrackTheme.Dunes:
                    // Blown sand sheets skimming low over the dunes + fine wind-driven sand grains.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.84f, 0.73f, 0.51f, 0.10f),
                        ColorB = new Color(0.79f, 0.67f, 0.45f, 0.085f),
                        ColorC = new Color(0.88f, 0.78f, 0.57f, 0.09f),
                        SizeMin = 1.80f, SizeMax = 3.20f,
                        LifeMin = 2.0f, LifeMax = 3.2f,
                        RateBest = 10f, RateBalanced = 6.5f,
                        VelMin = new Vector3(3.6f, -0.06f, 0.6f),
                        VelMax = new Vector3(6.8f,  0.14f, 2.0f),
                        HeightMin = -2.2f, HeightMax = 1.1f,
                        SpinSpeed = 14f, NoiseStrength = 0.26f, NoiseFreq = 0.34f,
                        MaxScreenSize = 0.20f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet,
                        ColorA = new Color(0.86f, 0.76f, 0.54f, 0.46f),
                        ColorB = new Color(0.80f, 0.69f, 0.46f, 0.42f),
                        ColorC = new Color(0.90f, 0.81f, 0.60f, 0.40f),
                        SizeMin = 0.032f, SizeMax = 0.062f,
                        LifeMin = 1.4f, LifeMax = 2.4f,
                        RateBest = 10f, RateBalanced = 6f,
                        VelMin = new Vector3(4.2f, -0.15f, 0.8f),
                        VelMax = new Vector3(7.6f,  0.22f, 2.2f),
                        HeightMin = -2.0f, HeightMax = 2.2f,
                        SpinSpeed = 0f, NoiseStrength = 0.20f, NoiseFreq = 0.40f,
                        MaxScreenSize = 0.018f
                    };
                    break;

                case TrackTheme.Beach:
                    // Fine sunlit sea spray mist & coastal droplets.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.88f, 0.92f, 0.94f, 0.085f),
                        ColorB = new Color(0.84f, 0.89f, 0.92f, 0.070f),
                        ColorC = new Color(0.92f, 0.95f, 0.96f, 0.075f),
                        SizeMin = 1.60f, SizeMax = 2.90f,
                        LifeMin = 2.4f, LifeMax = 3.8f,
                        RateBest = 8f, RateBalanced = 5f,
                        VelMin = new Vector3(1.4f, -0.05f, -0.5f),
                        VelMax = new Vector3(3.2f,  0.22f,  0.6f),
                        HeightMin = -2.0f, HeightMax = 2.2f,
                        SpinSpeed = 12f, NoiseStrength = 0.25f, NoiseFreq = 0.30f,
                        MaxScreenSize = 0.18f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet,
                        ColorA = new Color(0.90f, 0.95f, 0.98f, 0.42f),
                        ColorB = new Color(0.86f, 0.92f, 0.96f, 0.36f),
                        ColorC = new Color(0.94f, 0.97f, 1.00f, 0.38f),
                        SizeMin = 0.036f, SizeMax = 0.072f,
                        LifeMin = 1.6f, LifeMax = 2.8f,
                        RateBest = 8f, RateBalanced = 5f,
                        VelMin = new Vector3(1.6f, -0.20f, -0.4f),
                        VelMax = new Vector3(3.4f,  0.30f,  0.6f),
                        HeightMin = -1.8f, HeightMax = 3.2f,
                        SpinSpeed = 0f, NoiseStrength = 0.22f, NoiseFreq = 0.42f,
                        MaxScreenSize = 0.020f
                    };
                    break;

                case TrackTheme.Volcano:
                    // Dark drifting volcanic ash flakes + subtle rising translucent heat shimmer haze.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.LeafFlake,
                        ColorA = new Color(0.24f, 0.22f, 0.22f, 0.58f),
                        ColorB = new Color(0.32f, 0.29f, 0.28f, 0.52f),
                        ColorC = new Color(0.18f, 0.17f, 0.18f, 0.56f),
                        SizeMin = 0.060f, SizeMax = 0.125f,
                        LifeMin = 3.0f, LifeMax = 5.0f,
                        RateBest = 12f, RateBalanced = 8f,
                        VelMin = new Vector3(-0.45f, -0.48f, -0.45f),
                        VelMax = new Vector3( 0.55f,  0.12f,  0.45f),
                        HeightMin = -1.2f, HeightMax = 5.8f,
                        SpinSpeed = 75f, NoiseStrength = 0.36f, NoiseFreq = 0.48f,
                        MaxScreenSize = 0.028f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.76f, 0.60f, 0.46f, 0.055f),
                        ColorB = new Color(0.68f, 0.54f, 0.44f, 0.045f),
                        ColorC = new Color(0.80f, 0.64f, 0.50f, 0.050f),
                        SizeMin = 1.60f, SizeMax = 2.80f,
                        LifeMin = 1.8f, LifeMax = 3.0f,
                        RateBest = 7f, RateBalanced = 4.5f,
                        VelMin = new Vector3(-0.25f, 1.35f, -0.25f),
                        VelMax = new Vector3( 0.25f, 2.40f,  0.25f),
                        HeightMin = -2.2f, HeightMax = 2.0f,
                        SpinSpeed = 16f, NoiseStrength = 0.55f, NoiseFreq = 0.85f,
                        MaxScreenSize = 0.18f
                    };
                    break;

                case TrackTheme.Glacier:
                    // Powder snow blown low off the snow banks + fine crisp spindrift crystals.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.90f, 0.94f, 0.98f, 0.10f),
                        ColorB = new Color(0.84f, 0.90f, 0.96f, 0.085f),
                        ColorC = new Color(0.94f, 0.97f, 1.00f, 0.09f),
                        SizeMin = 1.60f, SizeMax = 3.00f,
                        LifeMin = 2.0f, LifeMax = 3.4f,
                        RateBest = 9f, RateBalanced = 6f,
                        VelMin = new Vector3(2.8f, -0.15f, -0.6f),
                        VelMax = new Vector3(5.6f,  0.18f,  0.8f),
                        HeightMin = -2.2f, HeightMax = 1.4f,
                        SpinSpeed = 14f, NoiseStrength = 0.28f, NoiseFreq = 0.34f,
                        MaxScreenSize = 0.19f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet,
                        ColorA = new Color(0.94f, 0.97f, 1.00f, 0.58f),
                        ColorB = new Color(0.86f, 0.93f, 0.99f, 0.52f),
                        ColorC = new Color(0.98f, 0.99f, 1.00f, 0.54f),
                        SizeMin = 0.036f, SizeMax = 0.078f,
                        LifeMin = 2.0f, LifeMax = 3.4f,
                        RateBest = 11f, RateBalanced = 7f,
                        VelMin = new Vector3(2.2f, -0.45f, -0.5f),
                        VelMax = new Vector3(4.8f,  0.05f,  0.6f),
                        HeightMin = -1.6f, HeightMax = 4.6f,
                        SpinSpeed = 0f, NoiseStrength = 0.32f, NoiseFreq = 0.52f,
                        MaxScreenSize = 0.020f
                    };
                    break;

                case TrackTheme.NeonCity:
                    // Soft rising steam wisps drifting up from urban street grates in rainy night air.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.66f, 0.72f, 0.78f, 0.095f),
                        ColorB = new Color(0.74f, 0.70f, 0.66f, 0.080f),
                        ColorC = new Color(0.60f, 0.68f, 0.76f, 0.085f),
                        SizeMin = 1.50f, SizeMax = 2.80f,
                        LifeMin = 3.0f, LifeMax = 4.8f,
                        RateBest = 9f, RateBalanced = 6f,
                        VelMin = new Vector3(-0.30f, 0.85f, -0.30f),
                        VelMax = new Vector3( 0.45f, 1.75f,  0.35f),
                        HeightMin = -2.4f, HeightMax = 1.8f,
                        SpinSpeed = 12f, NoiseStrength = 0.30f, NoiseFreq = 0.32f,
                        MaxScreenSize = 0.19f
                    };
                    break;

                case TrackTheme.RobotFactory:
                    // Arcing welding sparks + thin industrial steam/haze wisps.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.SparkStreak, Additive = true, Stretched = true, Gravity = 1.35f,
                        ColorA = new Color(1.00f, 0.76f, 0.34f, 0.90f),
                        ColorB = new Color(1.00f, 0.56f, 0.18f, 0.85f),
                        ColorC = new Color(1.00f, 0.90f, 0.62f, 0.86f),
                        SizeMin = 0.045f, SizeMax = 0.095f,
                        LifeMin = 0.55f, LifeMax = 1.15f,
                        RateBest = 9f, RateBalanced = 5.5f,
                        VelMin = new Vector3(-1.8f, -1.2f, -1.8f),
                        VelMax = new Vector3( 1.8f,  1.6f,  1.8f),
                        HeightMin = 0.2f, HeightMax = 5.4f,
                        SpinSpeed = 0f, NoiseStrength = 0.18f, NoiseFreq = 0.65f,
                        MaxScreenSize = 0.032f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.68f, 0.71f, 0.74f, 0.075f),
                        ColorB = new Color(0.62f, 0.65f, 0.68f, 0.065f),
                        ColorC = new Color(0.74f, 0.76f, 0.78f, 0.070f),
                        SizeMin = 1.60f, SizeMax = 2.80f,
                        LifeMin = 3.2f, LifeMax = 4.8f,
                        RateBest = 5.5f, RateBalanced = 3.5f,
                        VelMin = new Vector3(-0.25f, 0.55f, -0.25f),
                        VelMax = new Vector3( 0.45f, 1.35f,  0.30f),
                        HeightMin = -2.0f, HeightMax = 2.6f,
                        SpinSpeed = 10f, NoiseStrength = 0.26f, NoiseFreq = 0.28f,
                        MaxScreenSize = 0.18f
                    };
                    break;

                case TrackTheme.Mine:
                    // Slow fine cavern stone dust falling from the ceiling + subtle subterranean dust haze.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet,
                        ColorA = new Color(0.72f, 0.73f, 0.76f, 0.44f),
                        ColorB = new Color(0.64f, 0.65f, 0.69f, 0.38f),
                        ColorC = new Color(0.78f, 0.78f, 0.80f, 0.36f),
                        SizeMin = 0.034f, SizeMax = 0.068f,
                        LifeMin = 3.2f, LifeMax = 5.2f,
                        RateBest = 12f, RateBalanced = 8f,
                        VelMin = new Vector3(-0.18f, -0.58f, -0.18f),
                        VelMax = new Vector3( 0.18f, -0.20f,  0.18f),
                        HeightMin = -1.2f, HeightMax = 6.2f,
                        SpinSpeed = 18f, NoiseStrength = 0.18f, NoiseFreq = 0.35f,
                        MaxScreenSize = 0.020f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.54f, 0.55f, 0.59f, 0.065f),
                        ColorB = new Color(0.48f, 0.49f, 0.54f, 0.055f),
                        ColorC = new Color(0.58f, 0.59f, 0.62f, 0.060f),
                        SizeMin = 1.60f, SizeMax = 2.80f,
                        LifeMin = 4.0f, LifeMax = 6.0f,
                        RateBest = 5f, RateBalanced = 3f,
                        VelMin = new Vector3(-0.18f, -0.26f, -0.18f),
                        VelMax = new Vector3( 0.18f, -0.06f,  0.18f),
                        HeightMin = -1.6f, HeightMax = 4.8f,
                        SpinSpeed = 8f, NoiseStrength = 0.16f, NoiseFreq = 0.22f,
                        MaxScreenSize = 0.17f
                    };
                    break;

                case TrackTheme.CandyCanyon:
                    // Delicate drifting powdered sugar motes in warm bakery sunlight + subtle sugar-dust wisps.
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet,
                        ColorA = new Color(0.96f, 0.93f, 0.88f, 0.46f),
                        ColorB = new Color(0.93f, 0.89f, 0.82f, 0.40f),
                        ColorC = new Color(0.98f, 0.96f, 0.92f, 0.42f),
                        SizeMin = 0.032f, SizeMax = 0.066f,
                        LifeMin = 3.2f, LifeMax = 5.0f,
                        RateBest = 12f, RateBalanced = 8f,
                        VelMin = new Vector3(-0.24f, -0.26f, -0.24f),
                        VelMax = new Vector3( 0.32f, -0.04f,  0.24f),
                        HeightMin = -1.4f, HeightMax = 5.6f,
                        SpinSpeed = 24f, NoiseStrength = 0.22f, NoiseFreq = 0.40f,
                        MaxScreenSize = 0.020f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.94f, 0.90f, 0.84f, 0.065f),
                        ColorB = new Color(0.90f, 0.85f, 0.78f, 0.055f),
                        ColorC = new Color(0.96f, 0.93f, 0.88f, 0.060f),
                        SizeMin = 1.50f, SizeMax = 2.60f,
                        LifeMin = 3.6f, LifeMax = 5.4f,
                        RateBest = 5f, RateBalanced = 3f,
                        VelMin = new Vector3(-0.25f, -0.08f, -0.22f),
                        VelMax = new Vector3( 0.35f,  0.08f,  0.25f),
                        HeightMin = -1.8f, HeightMax = 3.4f,
                        SpinSpeed = 9f, NoiseStrength = 0.20f, NoiseFreq = 0.26f,
                        MaxScreenSize = 0.16f
                    };
                    break;

                default: // Mesa
                    primary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.Droplet,
                        ColorA = new Color(0.86f, 0.65f, 0.48f, 0.44f),
                        ColorB = new Color(0.80f, 0.58f, 0.42f, 0.38f),
                        ColorC = new Color(0.90f, 0.74f, 0.56f, 0.36f),
                        SizeMin = 0.036f, SizeMax = 0.072f,
                        LifeMin = 3.2f, LifeMax = 4.8f,
                        RateBest = 11f, RateBalanced = 7.5f,
                        VelMin = new Vector3(0.15f, -0.08f, -0.22f),
                        VelMax = new Vector3(0.95f,  0.12f,  0.28f),
                        HeightMin = -1.8f, HeightMax = 5.0f,
                        SpinSpeed = 24f, NoiseStrength = 0.24f, NoiseFreq = 0.38f,
                        MaxScreenSize = 0.022f
                    };
                    secondary = new ChannelSpec
                    {
                        Enabled = true, Texture = FXTextures.RealDustSheet, UseSheet4x4 = true,
                        ColorA = new Color(0.78f, 0.55f, 0.40f, 0.070f),
                        ColorB = new Color(0.74f, 0.50f, 0.36f, 0.060f),
                        ColorC = new Color(0.82f, 0.60f, 0.44f, 0.065f),
                        SizeMin = 1.60f, SizeMax = 2.80f,
                        LifeMin = 3.0f, LifeMax = 4.6f,
                        RateBest = 5f, RateBalanced = 3.2f,
                        VelMin = new Vector3(0.45f, -0.05f, -0.25f),
                        VelMax = new Vector3(1.55f,  0.10f,  0.30f),
                        HeightMin = -2.0f, HeightMax = 1.6f,
                        SpinSpeed = 10f, NoiseStrength = 0.22f, NoiseFreq = 0.28f,
                        MaxScreenSize = 0.17f
                    };
                    break;
            }
        }

        // =====================================================================================
        //  REAL-LOOK RIVERSIDE AMBIENCE (FLOATING SUNLIGHT DUST, 2 BREAD-OVEN SMOKE COLUMNS,
        //  12 SWALLOWS CIRCLING HIGH OVER THE TIGRIS) — ONLY WHEN RealLook.Active
        // =====================================================================================

        static void BuildRealRiversideDustSpec(out ChannelSpec primary, out ChannelSpec secondary)
        {
            secondary = default(ChannelSpec);
            // Sparse, tiny floating dust motes catching warm Baghdad afternoon sunlight (cap 60).
            primary = new ChannelSpec
            {
                Enabled = true,
                Texture = FXTextures.Droplet,
                Additive = true,
                ColorA = new Color(1.00f, 0.92f, 0.72f, 0.44f),
                ColorB = new Color(0.98f, 0.88f, 0.66f, 0.38f),
                ColorC = new Color(1.00f, 0.96f, 0.84f, 0.34f),
                SizeMin = 0.042f, SizeMax = 0.088f,
                LifeMin = 3.6f, LifeMax = 5.4f,
                RateBest = 14f, RateBalanced = 12f,
                VelMin = new Vector3(-0.22f, -0.06f, -0.20f),
                VelMax = new Vector3( 0.32f,  0.10f,  0.22f),
                HeightMin = -2.0f, HeightMax = 6.2f,
                SpinSpeed = 24f, NoiseStrength = 0.20f, NoiseFreq = 0.35f,
                MaxScreenSize = 0.025f
            };
        }

        void SetupRealWorldExtras()
        {
            DestroyRealWorldExtras();
            if (FXShutdown.Quitting) return;

            EnsureRealAmbientAssets();
            _realWorldRoot = new GameObject("CR_RealRiversideAmbient");
            _realWorldRoot.transform.position = Vector3.zero;
            _ovenSmokeAccum = 0f;
            _swallowClock = 0f;

            // 1. Two thin bread-oven smoke columns rising far behind the houses.
            var smokeGo = new GameObject("BreadOvenSmoke");
            smokeGo.transform.SetParent(_realWorldRoot.transform, false);
            var ps = smokeGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 6f;
            main.startLifetime = 9.5f;
            main.startSpeed = 0f;
            main.startSize = 2.0f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = 44;

            var em = ps.emission;
            em.enabled = false;
            var sh = ps.shape;
            sh.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, _ovenSmokeSizeCurve);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(_ovenSmokeAlphaGrad);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.38f;
            noise.frequency = 0.16f;
            noise.scrollSpeed = 0.14f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 4;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 15.99f / 16f);

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = MatFactory.TransparentSurface(
                FXTextures.RealDustSheet, Color.white, false, false, -2, 4.0f, 10.0f);
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.alignment = ParticleSystemRenderSpace.View;
            rend.maxParticleSize = 0.14f;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;

            ps.Play();
            _ovenSmokePS = ps;

            // Prewarm both smoke columns vertically so they read cleanly on frame 1.
            for (int c = 0; c < RealOvenOrigins.Length; c++)
            {
                Vector3 origin = RealOvenOrigins[c];
                for (int k = 0; k < 9; k++)
                {
                    float ageFrac = (k + 0.5f) / 9f;
                    float life = 9.5f;
                    Vector3 vel = new Vector3(0.75f, 2.75f, 0.35f);
                    Vector3 pos = origin + vel * (ageFrac * life * 0.85f);
                    EmitOvenSmokePuff(pos, vel, life * (1f - ageFrac * 0.72f), Mathf.Lerp(1.6f, 4.6f, ageFrac));
                }
            }

            // 2. One distant flock of 12 swallows circling high over the Tigris river.
            Material mat = RealLook.Surface();
            var flockGo = new GameObject("RiverSwallows");
            flockGo.transform.SetParent(_realWorldRoot.transform, false);

            _swallows = new SwallowBird[SwallowCount];
            for (int i = 0; i < SwallowCount; i++)
            {
                var bGo = new GameObject("Swallow_" + i);
                bGo.transform.SetParent(flockGo.transform, false);
                float sc = Mathf.Lerp(1.15f, 1.55f, SceneryNoise.Hash(i, 7, 19));
                bGo.transform.localScale = Vector3.one * sc;

                var bmf = bGo.AddComponent<MeshFilter>();
                bmf.sharedMesh = _swallowBodyMesh;
                var bmr = bGo.AddComponent<MeshRenderer>();
                bmr.sharedMaterial = mat;
                bmr.shadowCastingMode = ShadowCastingMode.Off;
                bmr.receiveShadows = false;

                Transform wL = CreateSwallowWing(bGo.transform, "WingL", _swallowWingLMesh, mat, new Vector3(-0.04f, 0.01f, 0.02f));
                Transform wR = CreateSwallowWing(bGo.transform, "WingR", _swallowWingRMesh, mat, new Vector3( 0.04f, 0.01f, 0.02f));

                float h0 = SceneryNoise.Hash(i, 11, 31);
                float h1 = SceneryNoise.Hash(i, 23, 47);
                float h2 = SceneryNoise.Hash(i, 37, 61);
                float h3 = SceneryNoise.Hash(i, 53, 79);

                _swallows[i] = new SwallowBird
                {
                    Root = bGo.transform,
                    WingL = wL,
                    WingR = wR,
                    RadiusX = Mathf.Lerp(20f, 36f, h0),
                    RadiusZ = Mathf.Lerp(16f, 28f, h1),
                    AngularSpeed = Mathf.Lerp(0.24f, 0.36f, h2),
                    Angle = (i / (float)SwallowCount) * (Mathf.PI * 2f) + h3 * 0.5f,
                    BaseAltOffset = Mathf.Lerp(-3.5f, 5.5f, h3),
                    WaveAmp = Mathf.Lerp(1.2f, 3.0f, h1),
                    WaveFreq = Mathf.Lerp(0.45f, 0.85f, h2),
                    Phase = h0 * 6.283f,
                    FlapPhase = h1 * 6.283f
                };
            }

            UpdateRealSwallows(0.016f);
        }

        void DestroyRealWorldExtras()
        {
            _ovenSmokePS = null;
            _swallows = null;
            if (_realWorldRoot != null)
            {
                Build.SafeDestroy(_realWorldRoot);
                _realWorldRoot = null;
            }
        }

        void UpdateRealOvenSmoke(float dt)
        {
            if (_ovenSmokePS == null) return;
            // ~2.0 puffs/sec per oven column => thin, airy wisps well inside maxParticles = 44.
            _ovenSmokeAccum += 2.0f * dt;
            int emit = (int)_ovenSmokeAccum;
            if (emit <= 0) return;
            if (emit > 2) emit = 2;
            _ovenSmokeAccum -= emit;

            Vector3 wind = Weather.Active ? Weather.WindVector * 0.20f : Vector3.zero;
            for (int e = 0; e < emit; e++)
            {
                for (int c = 0; c < RealOvenOrigins.Length; c++)
                {
                    Vector3 origin = RealOvenOrigins[c] + new Vector3(
                        Random.Range(-0.35f, 0.35f),
                        Random.Range(0f, 0.35f),
                        Random.Range(-0.35f, 0.35f));
                    Vector3 vel = new Vector3(
                        0.72f + wind.x + Random.Range(-0.18f, 0.18f),
                        Random.Range(2.45f, 3.15f),
                        0.32f + wind.z + Random.Range(-0.18f, 0.18f));
                    EmitOvenSmokePuff(origin, vel, Random.Range(8.0f, 11.2f), Random.Range(1.5f, 2.2f));
                }
            }
        }

        void EmitOvenSmokePuff(Vector3 pos, Vector3 vel, float life, float startSize)
        {
            if (_ovenSmokePS == null) return;
            var ep = new ParticleSystem.EmitParams();
            ep.position = pos;
            ep.velocity = vel;
            ep.startSize = startSize;
            ep.startLifetime = life;
            ep.startColor = new Color(0.84f, 0.81f, 0.76f, Random.Range(0.09f, 0.14f));
            ep.rotation = Random.Range(-22f, 22f);
            ep.angularVelocity = Random.Range(-10f, 10f);
            _ovenSmokePS.Emit(ep, 1);
        }

        void UpdateRealSwallows(float dt)
        {
            if (_swallows == null) return;
            _swallowClock += dt;

            for (int i = 0; i < _swallows.Length; i++)
            {
                ref SwallowBird s = ref _swallows[i];
                if (s.Root == null) continue;

                s.Angle += s.AngularSpeed * dt;
                float ca = Mathf.Cos(s.Angle);
                float sa = Mathf.Sin(s.Angle);

                float x = SwallowFlockCenter.x + ca * s.RadiusX;
                float z = SwallowFlockCenter.z + sa * s.RadiusZ;
                float y = SwallowFlockCenter.y + s.BaseAltOffset
                        + Mathf.Sin(_swallowClock * s.WaveFreq + s.Phase) * s.WaveAmp;

                // Analytic tangent for exact smooth heading and natural circling bank angle.
                float vx = -sa * s.RadiusX * s.AngularSpeed;
                float vz =  ca * s.RadiusZ * s.AngularSpeed;
                float vy = Mathf.Cos(_swallowClock * s.WaveFreq + s.Phase) * s.WaveAmp * s.WaveFreq;

                Vector3 vel = new Vector3(vx, vy, vz);
                s.Root.position = new Vector3(x, y, z);
                if (vel.sqrMagnitude > 1e-4f)
                {
                    Quaternion look = Quaternion.LookRotation(vel.normalized, Vector3.up);
                    float bank = 28f + Mathf.Sin(_swallowClock * 0.7f + s.Phase) * 8f;
                    s.Root.rotation = look * Quaternion.Euler(0f, 0f, bank);
                }

                // Quick darting 10 Hz swallow wingbeats alternating with graceful crescent glides.
                bool glide = Mathf.Sin(_swallowClock * 2.4f + s.Phase) > 0.25f;
                float flapDeg;
                if (glide)
                {
                    flapDeg = 6f;
                }
                else
                {
                    s.FlapPhase += dt * 10.5f * Mathf.PI * 2f;
                    flapDeg = Mathf.Sin(s.FlapPhase) * 44f;
                }

                s.WingL.localRotation = Quaternion.Euler(0f, 0f,  flapDeg);
                s.WingR.localRotation = Quaternion.Euler(0f, 0f, -flapDeg);
            }
        }

        static Transform CreateSwallowWing(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        static void EnsureRealAmbientAssets()
        {
            if (_ovenSmokeSizeCurve == null)
            {
                _ovenSmokeSizeCurve = new AnimationCurve(
                    new Keyframe(0.0f, 0.72f, 0.6f, 0.6f),
                    new Keyframe(0.45f, 1.55f, 0.9f, 0.9f),
                    new Keyframe(1.0f, 2.75f, 0.5f, 0.5f));

                _ovenSmokeAlphaGrad = new Gradient();
                _ovenSmokeAlphaGrad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0.0f, 0.00f),
                        new GradientAlphaKey(0.95f, 0.14f),
                        new GradientAlphaKey(0.75f, 0.52f),
                        new GradientAlphaKey(0.0f, 1.00f)
                    });
            }

            if (_swallowBodyMesh != null) return;

            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                _swallowBodyMesh = BuildSwallowBodyMesh();
                _swallowWingLMesh = BuildSwallowWingMesh(-1f);
                _swallowWingRMesh = BuildSwallowWingMesh( 1f);
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        static Mesh BuildSwallowBodyMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.None;

            Color darkBack = new Color(0.14f, 0.16f, 0.22f);
            Color paleBelly = new Color(0.78f, 0.76f, 0.72f);

            // Sleek pointed torso + classic swallow forked tail.
            Vector3 nose = new Vector3(0f, 0.01f,  0.22f);
            Vector3 midT = new Vector3(0f, 0.05f,  0.02f);
            Vector3 midB = new Vector3(0f, -0.04f, 0.02f);
            Vector3 midL = new Vector3(-0.055f, 0f, 0.02f);
            Vector3 midR = new Vector3( 0.055f, 0f, 0.02f);
            Vector3 rear = new Vector3(0f, 0.00f, -0.16f);

            b.AddFlatTriangle(midL, nose, midT, darkBack, darkBack, darkBack);
            b.AddFlatTriangle(midT, nose, midR, darkBack, darkBack, darkBack);
            b.AddFlatTriangle(midB, nose, midL, paleBelly, darkBack, paleBelly);
            b.AddFlatTriangle(midR, nose, midB, paleBelly, darkBack, paleBelly);

            b.AddFlatTriangle(midT, rear, midL, darkBack, darkBack, darkBack);
            b.AddFlatTriangle(midR, rear, midT, darkBack, darkBack, darkBack);
            b.AddFlatTriangle(midL, rear, midB, paleBelly, darkBack, paleBelly);
            b.AddFlatTriangle(midB, rear, midR, paleBelly, darkBack, paleBelly);

            // Twin forked tail streamers.
            Vector3 forkL = new Vector3(-0.09f, 0.0f, -0.34f);
            Vector3 forkR = new Vector3( 0.09f, 0.0f, -0.34f);
            Vector3 tailBaseL = new Vector3(-0.02f, 0.0f, -0.14f);
            Vector3 tailBaseR = new Vector3( 0.02f, 0.0f, -0.14f);
            b.AddFlatTriangle(rear, forkL, tailBaseL, darkBack, darkBack, darkBack);
            b.AddFlatTriangle(tailBaseL, forkL, rear, darkBack, darkBack, darkBack);
            b.AddFlatTriangle(rear, tailBaseR, forkR, darkBack, darkBack, darkBack);
            b.AddFlatTriangle(forkR, tailBaseR, rear, darkBack, darkBack, darkBack);

            return b.ToMesh("RealSwallowBody");
        }

        static Mesh BuildSwallowWingMesh(float sideSign)
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.None;

            Color darkTop = new Color(0.14f, 0.16f, 0.22f);
            Color paleUnder = new Color(0.54f, 0.54f, 0.56f);

            Vector3 rLead  = new Vector3(0f, 0f,  0.07f);
            Vector3 rTrail = new Vector3(0f, 0f, -0.05f);
            Vector3 elbowL = new Vector3(sideSign * 0.22f, 0.02f,  0.03f);
            Vector3 elbowT = new Vector3(sideSign * 0.20f, 0.01f, -0.07f);
            Vector3 tip    = new Vector3(sideSign * 0.48f, -0.01f, -0.14f);

            if (sideSign > 0f)
            {
                b.AddFlatQuad(rTrail, rLead, elbowL, elbowT, darkTop, darkTop, darkTop, darkTop);
                b.AddFlatTriangle(elbowT, elbowL, tip, darkTop, darkTop, darkTop);
                b.AddFlatQuad(elbowT, elbowL, rLead, rTrail, paleUnder, paleUnder, paleUnder, paleUnder);
                b.AddFlatTriangle(tip, elbowL, elbowT, paleUnder, paleUnder, paleUnder);
            }
            else
            {
                b.AddFlatQuad(elbowT, elbowL, rLead, rTrail, darkTop, darkTop, darkTop, darkTop);
                b.AddFlatTriangle(tip, elbowL, elbowT, darkTop, darkTop, darkTop);
                b.AddFlatQuad(rTrail, rLead, elbowL, elbowT, paleUnder, paleUnder, paleUnder, paleUnder);
                b.AddFlatTriangle(elbowT, elbowL, tip, paleUnder, paleUnder, paleUnder);
            }

            return b.ToMesh(sideSign < 0f ? "RealSwallowWingL" : "RealSwallowWingR");
        }
    }
}
