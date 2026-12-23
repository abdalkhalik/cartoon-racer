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
        const float MinCamDist = 4.0f;
        const float MinCamDistSq = MinCamDist * MinCamDist;
        const float MaxCamDistSq = 38f * 38f;
        const float SpawnNearDist = 5.4f;
        const float SpawnFarDist = 25.0f;

        struct ChannelSpec
        {
            public bool Enabled;
            public Texture2D Texture;
            public bool Additive;
            public bool Stretched;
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

        ParticleSystem _primary;
        ParticleSystem _secondary;
        Camera _camera;
        TrackTheme _theme;
        LookTier _tier;
        bool _configured;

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
            main.maxParticles = BestMaxLive;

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
            bool changed = !_configured || _theme != theme || _tier != tier;
            _camera = cam;
            _theme = theme;
            _tier = tier;
            _configured = true;

            if (!changed) return;

            bool isBest = tier == LookTier.Best;
            _liveCap = isBest ? BestMaxLive : BalancedMaxLive;
            _accumPrimary = 0f;
            _accumSecondary = 0f;

            BuildThemeSpecs(theme, out _primarySpec, out _secondarySpec);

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
            main.maxParticles = Mathf.Min(maxParticles, BestMaxLive);
            main.startLifetime = (spec.LifeMin + spec.LifeMax) * 0.5f;
            main.gravityModifier = 0f;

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

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = spec.Additive
                ? MatFactory.ParticleAdditive(spec.Texture, Color.white, 2)
                : MatFactory.ParticleAlpha(spec.Texture, Color.white, -1);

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

            bool isBest = currentTier == LookTier.Best;
            int cap = isBest ? BestMaxLive : BalancedMaxLive;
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
    }
}
