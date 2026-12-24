using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Camera-following weather visuals and procedural rain ambience:
    /// - Rain &amp; Storm: single-mesh parallax streaks (strictly capped at 900 on Best/Rich, 350 on
    ///   Balanced), ground splashes near the camera, and water beads sliding down the screen edges
    ///   only (never the centre).
    /// - Snowfall: drifting flakes driven by <see cref="Weather.WindVector"/>.
    /// - Dust: rolling low sand/terracotta clouds near the road.
    /// - Fog: drifting translucent mist banks.
    /// - Audio: soft procedural rain loop (and subtle distant thunder) when <see cref="AudioManager"/>
    ///   is active.
    ///
    /// Zero per-frame allocations; completely disabled on <see cref="LookTier.Classic"/>.
    /// </summary>
    public class WeatherFX : MonoBehaviour
    {
        const int RichMaxStreaks = 900;
        const int BalancedMaxStreaks = 350;
        const int LightMaxStreaks = 160;
        const int MaxScreenDrops = 18;
        const int BalancedScreenDrops = 10;

        const float RainBoxWidth = 38f;
        const float RainBoxHeight = 18f;
        const float RainBoxDepth = 38f;
        const float RainNearCullSq = 2.6f * 2.6f;

        struct StreakSeed
        {
            public float X;
            public float Y;
            public float Z;
            public float Speed;
            public float Length;
            public float HalfWidth;
            public float Alpha;
        }

        struct ScreenDrop
        {
            public bool Active;
            public int Zone;       // 0 = left edge, 1 = right edge, 2 = top edge only
            public float NormX;
            public float NormY;
            public float SpeedY;
            public float Size;
            public float Age;
            public float Life;
            public float PauseTimer;
            public Image Img;
            public RectTransform Rt;
        }

        static WeatherFX _instance;

        Camera _camera;

        // Rain single-mesh renderer (1 draw call, zero per-frame allocations)
        GameObject _rainGo;
        Mesh _rainMesh;
        MeshRenderer _rainRenderer;
        Vector3[] _rainVerts;
        Vector2[] _rainUvs;
        Color32[] _rainColors;
        int[] _rainTris;
        StreakSeed[] _streakSeeds;
        Vector3 _rainScroll;
        int _lastRainActiveCount;

        // Pooled particle systems for splashes, snow, dust and fog banks
        ParticleSystem _splashPS;
        ParticleSystem _snowPS;
        ParticleSystem _dustPS;
        ParticleSystem _fogPS;
        float _accumSplash;
        bool _splashFlat;
        bool _splashOverWater;
        float _accumSnow;
        float _accumDust;
        float _accumFog;
        readonly ParticleSystem.Particle[] _cullBuf = new ParticleSystem.Particle[256];

        // Screen-edge rain drops overlay (strictly outside center viewport, behind HUD)
        GameObject _dropCanvasGo;
        RectTransform _dropRootRt;
        ScreenDrop[] _drops;
        Texture2D _dropTex;
        Sprite _dropSprite;
        float _dropSpawnAccum;

        // Procedural rain loop & distant thunder (uses AudioManager volume when present)
        AudioSource _rainAudio;
        AudioSource _thunderAudio;
        AudioClip _rainClip;
        AudioClip _thunderClip;

        static AnimationCurve _fadeBellCurve;
        static AnimationCurve _splashSizeCurve;
        static Gradient _softFadeGrad;
        static Gradient _splashAlphaGrad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _fadeBellCurve = null;
            _splashSizeCurve = null;
            _softFadeGrad = null;
            _splashAlphaGrad = null;
        }

        /// <summary>Ensures WeatherFX exists and matches the current weather &amp; look tier.</summary>
        public static void Sync(Camera cam = null)
        {
            if (FXShutdown.Quitting || !Application.isPlaying) return;

            if (!Weather.Active)
            {
                if (_instance != null) _instance.HideAll();
                return;
            }

            bool isLight = LookSettings.Current == LookTier.Classic;
            bool hasAnyVisual = Weather.Intensity > 0.005f
                             || Weather.RainAmount > 0.005f
                             || (!isLight && (Weather.Wetness > 0.05f || Weather.LightningFlash > 0.005f));
            if (!hasAnyVisual && _instance == null)
                return;

            if (_instance == null)
            {
                var go = new GameObject("CR_WeatherFX");
                _instance = go.AddComponent<WeatherFX>();
            }

            if (cam != null) _instance._camera = cam;
        }

        /// <summary>Tears down all weather FX objects cleanly.</summary>
        public static void Cleanup()
        {
            if (_instance != null)
            {
                var go = _instance.gameObject;
                _instance = null;
                Build.SafeDestroy(go);
            }
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            EnsureCurves();
            InitRainMesh();
            InitParticleSystems();
            InitScreenDrops();
            InitAudio();
            Weather.Lightning += HandleLightning;
        }

        void OnDestroy()
        {
            Weather.Lightning -= HandleLightning;
            if (_instance == this) _instance = null;

            if (_rainMesh != null)
            {
                Build.SafeDestroy(_rainMesh);
                _rainMesh = null;
            }
            if (_dropSprite != null)
            {
                Build.SafeDestroy(_dropSprite);
                _dropSprite = null;
            }
            if (_dropTex != null)
            {
                Build.SafeDestroy(_dropTex);
                _dropTex = null;
            }
            if (_rainClip != null)
            {
                Build.SafeDestroy(_rainClip);
                _rainClip = null;
            }
            if (_thunderClip != null)
            {
                Build.SafeDestroy(_thunderClip);
                _thunderClip = null;
            }
            if (_dropCanvasGo != null)
            {
                Build.SafeDestroy(_dropCanvasGo);
                _dropCanvasGo = null;
            }
        }

        static void EnsureCurves()
        {
            if (_fadeBellCurve != null) return;

            _fadeBellCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f, 1.5f, 1.5f),
                new Keyframe(0.25f, 1.0f, 0f, 0f),
                new Keyframe(0.80f, 1.08f, 0f, 0f),
                new Keyframe(1f, 0.65f, -1.2f, -1.2f));

            _splashSizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.25f, 3.2f, 3.2f),
                new Keyframe(0.45f, 1.0f, 0.6f, 0.6f),
                new Keyframe(1f, 1.25f, 0f, 0f));

            _softFadeGrad = new Gradient();
            _softFadeGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.18f),
                    new GradientAlphaKey(0.92f, 0.76f),
                    new GradientAlphaKey(0f, 1f)
                });

            _splashAlphaGrad = new Gradient();
            _splashAlphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0.65f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
        }

        void InitRainMesh()
        {
            _rainGo = new GameObject("WeatherRainStreaks");
            _rainGo.transform.SetParent(transform, false);

            int vertCount = RichMaxStreaks * 4;
            int idxCount = RichMaxStreaks * 6;
            _rainVerts = new Vector3[vertCount];
            _rainUvs = new Vector2[vertCount];
            _rainColors = new Color32[vertCount];
            _rainTris = new int[idxCount];
            _streakSeeds = new StreakSeed[RichMaxStreaks];

            for (int i = 0; i < RichMaxStreaks; i++)
            {
                _streakSeeds[i] = new StreakSeed
                {
                    X = Hash01(i, 11),
                    Y = Hash01(i, 23),
                    Z = Hash01(i, 37),
                    Speed = Mathf.Lerp(0.82f, 1.24f, Hash01(i, 53)),
                    Length = Mathf.Lerp(0.72f, 1.38f, Hash01(i, 71)),
                    HalfWidth = Mathf.Lerp(0.014f, 0.024f, Hash01(i, 89)),
                    Alpha = Mathf.Lerp(0.55f, 1.00f, Hash01(i, 107))
                };

                int v = i * 4;
                // FXTextures.SparkStreak is tapered along U (X) and soft across V (Y).
                _rainUvs[v + 0] = new Vector2(0f, 0f);
                _rainUvs[v + 1] = new Vector2(0f, 1f);
                _rainUvs[v + 2] = new Vector2(1f, 0f);
                _rainUvs[v + 3] = new Vector2(1f, 1f);

                int t = i * 6;
                _rainTris[t + 0] = v + 0;
                _rainTris[t + 1] = v + 2;
                _rainTris[t + 2] = v + 1;
                _rainTris[t + 3] = v + 1;
                _rainTris[t + 4] = v + 2;
                _rainTris[t + 5] = v + 3;
            }

            _rainMesh = new Mesh { name = "CR_WeatherRainStreaks_Mesh" };
            _rainMesh.MarkDynamic();
            _rainMesh.SetVertices(_rainVerts);
            _rainMesh.SetUVs(0, _rainUvs);
            _rainMesh.SetColors(_rainColors);
            _rainMesh.SetTriangles(_rainTris, 0, false);
            _rainMesh.bounds = new Bounds(Vector3.zero, new Vector3(12000f, 4000f, 12000f));

            var mf = _rainGo.AddComponent<MeshFilter>();
            mf.sharedMesh = _rainMesh;

            _rainRenderer = _rainGo.AddComponent<MeshRenderer>();
            _rainRenderer.sharedMaterial = MatFactory.TransparentSurface(
                FXTextures.SparkStreak, Color.white, false, true, 4, 2.2f, 4.6f);
            _rainRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _rainRenderer.receiveShadows = false;
            _rainRenderer.lightProbeUsage = LightProbeUsage.Off;
            _rainRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _rainRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _rainRenderer.enabled = false;
        }

        void InitParticleSystems()
        {
            _splashPS = CreateEmitter("WeatherRainSplashes",
                MatFactory.ParticleAlpha(FXTextures.SoftRing, Color.white, 1),
                0.65f, 72, 0.06f, _splashSizeCurve, _splashAlphaGrad, 0f, 0f);
            _splashFlat = false;

            _snowPS = CreateEmitter("WeatherSnow",
                MatFactory.ParticleAlpha(FXTextures.SoftPuff, Color.white, 2),
                0f, 220, 0.055f, _fadeBellCurve, _softFadeGrad, 0.85f, 0.35f);

            _dustPS = CreateEmitter("WeatherDustClouds",
                MatFactory.TransparentSurface(FXTextures.SoftPuff, Color.white, false, false, 1, 3.8f, 8.2f),
                0f, 56, 0.28f, _fadeBellCurve, _softFadeGrad, 0.45f, 0.22f);

            _fogPS = CreateEmitter("WeatherFogBanks",
                MatFactory.TransparentSurface(FXTextures.SoftPuff, Color.white, false, false, 0, 5.2f, 10.5f),
                0f, 36, 0.34f, _fadeBellCurve, _softFadeGrad, 0.22f, 0.16f);
        }

        ParticleSystem CreateEmitter(string childName, Material mat, float gravity, int maxParticles,
                                     float maxScreenSize, AnimationCurve sizeCurve, Gradient alphaGrad,
                                     float noiseStrength, float noiseFreq)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = 2.5f;
            main.startSpeed = 0f;
            main.startSize = 0.2f;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(alphaGrad);

            var noise = ps.noise;
            noise.enabled = noiseStrength > 0.001f;
            noise.strength = noiseStrength;
            noise.frequency = noiseFreq;
            noise.scrollSpeed = 0.25f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.alignment = ParticleSystemRenderSpace.View;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            rend.maxParticleSize = maxScreenSize;

            ps.Play();
            return ps;
        }

        void InitScreenDrops()
        {
            _dropTex = BuildDropTexture();
            _dropSprite = Sprite.Create(_dropTex, new Rect(0f, 0f, _dropTex.width, _dropTex.height),
                new Vector2(0.5f, 0.5f), _dropTex.width);
            _dropSprite.name = "CR_WeatherDropSprite";

            _dropCanvasGo = new GameObject("CR_WeatherDropsCanvas");
            _dropCanvasGo.transform.SetParent(transform, false);

            var canvas = _dropCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4; // strictly behind GameCanvas HUD (sortingOrder = 10)

            var scaler = _dropCanvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var rootGo = new GameObject("DropsRoot");
            rootGo.transform.SetParent(_dropCanvasGo.transform, false);
            _dropRootRt = rootGo.AddComponent<RectTransform>();
            _dropRootRt.anchorMin = Vector2.zero;
            _dropRootRt.anchorMax = Vector2.one;
            _dropRootRt.offsetMin = Vector2.zero;
            _dropRootRt.offsetMax = Vector2.zero;

            _drops = new ScreenDrop[MaxScreenDrops];
            for (int i = 0; i < MaxScreenDrops; i++)
            {
                var dGo = new GameObject("Drop" + i);
                dGo.transform.SetParent(_dropRootRt, false);
                var rt = dGo.AddComponent<RectTransform>();
                rt.pivot = new Vector2(0.5f, 0.5f);
                var img = dGo.AddComponent<Image>();
                img.sprite = _dropSprite;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0f);
                img.enabled = false;

                _drops[i] = new ScreenDrop
                {
                    Active = false,
                    Img = img,
                    Rt = rt
                };
            }
        }

        static Texture2D BuildDropTexture()
        {
            const int res = 32;
            var px = new Color32[res * res];
            float inv = 1f / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    // Slightly elongated teardrop profile.
                    float rx = nx * (1.0f + Mathf.Max(0f, ny) * 0.25f);
                    float dist = Mathf.Sqrt(rx * rx + ny * ny);

                    float body = 1f - SmoothStep(0.62f, 0.94f, dist);
                    float rim = SmoothStep(0.45f, 0.78f, dist) * body;
                    float hlDx = nx + 0.22f;
                    float hlDy = ny - 0.26f;
                    float highlight = 1f - SmoothStep(0.06f, 0.36f, Mathf.Sqrt(hlDx * hlDx + hlDy * hlDy));
                    float lowerGlow = (1f - SmoothStep(0.0f, 0.48f, Mathf.Sqrt(nx * nx + (ny + 0.42f) * (ny + 0.42f)))) * body;

                    float alpha = Mathf.Clamp01((body * 0.22f + rim * 0.48f + highlight * 0.65f + lowerGlow * 0.25f)
                                              * (1f - SmoothStep(0.86f, 0.99f, dist)));
                    float lum = Mathf.Clamp01(0.76f + 0.24f * highlight + 0.14f * lowerGlow);
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(lum * 238f), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(lum * 247f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(lum * 255f), 0, 255);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                    px[y * res + x] = new Color32(r, g, b, a);
                }
            }

            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                name = "CR_WeatherDropTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        void InitAudio()
        {
            // Only create procedural rain ambience when the project's AudioManager is active.
            if (AudioManager.Instance == null) return;

            _rainClip = BuildRainLoopClip();
            _rainAudio = gameObject.AddComponent<AudioSource>();
            _rainAudio.clip = _rainClip;
            _rainAudio.loop = true;
            _rainAudio.playOnAwake = false;
            _rainAudio.spatialBlend = 0f;
            _rainAudio.volume = 0f;

            _thunderClip = BuildThunderClip();
            _thunderAudio = gameObject.AddComponent<AudioSource>();
            _thunderAudio.playOnAwake = false;
            _thunderAudio.spatialBlend = 0f;
            _thunderAudio.volume = 0f;
        }

        static AudioClip BuildRainLoopClip()
        {
            const int sampleRate = 22050;
            const float duration = 2.4f;
            int count = Mathf.RoundToInt(sampleRate * duration);
            var raw = new float[count];
            var data = new float[count];

            // Deterministic pink/band-shaped soft rain bed (no harsh high hiss).
            uint seed = 0x51A7F3C9u;
            float lp1 = 0f;
            float lp2 = 0f;
            float hp = 0f;
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 8) * (1f / 8388608f)) - 1f;
                lp1 += 0.16f * (white - lp1);
                lp2 += 0.045f * (lp1 - lp2);
                float body = lp1 * 0.55f + lp2 * 0.45f;

                // Gentle high-pass removes DC rumble while keeping warm rain hiss.
                hp = 0.96f * (hp + body - prev);
                prev = body;

                // Occasional soft micro-patter droplets.
                float drop = (seed & 0xFFFu) < 9u ? white * 0.28f : 0f;
                raw[i] = Mathf.Clamp((hp * 1.45f + drop) * 0.55f, -0.95f, 0.95f);
            }

            // Equal-power crossfade across the loop boundary for a click-free seamless loop.
            int fadeLen = count / 10;
            for (int i = 0; i < count; i++)
            {
                if (i < fadeLen)
                {
                    float t = i / (float)fadeLen;
                    float a = Mathf.Sin(t * Mathf.PI * 0.5f);
                    float b = Mathf.Cos(t * Mathf.PI * 0.5f);
                    data[i] = raw[i] * a + raw[count - fadeLen + i] * b;
                }
                else
                {
                    data[i] = raw[i];
                }
            }

            var clip = AudioClip.Create("CR_RainLoop", count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildThunderClip()
        {
            const int sampleRate = 22050;
            const float duration = 2.2f;
            int count = Mathf.RoundToInt(sampleRate * duration);
            var data = new float[count];

            uint seed = 0x9E3779B9u;
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t01 = i / (float)count;
                float sec = i / (float)sampleRate;
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 8) * (1f / 8388608f)) - 1f;
                lp += 0.032f * (white - lp);

                float attack = Mathf.Clamp01(t01 * 9f);
                float decay = Mathf.Exp(-t01 * 2.6f);
                float roll = 0.65f + 0.35f * Mathf.Sin(sec * 7.5f + Mathf.Sin(sec * 2.3f) * 2.0f);
                float sub = Mathf.Sin(sec * Mathf.Lerp(78f, 38f, t01) * Mathf.PI * 2f) * 0.25f;
                data[i] = Mathf.Clamp((lp * 3.8f + sub) * attack * decay * roll * 0.65f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("CR_DistantThunder", count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void HandleLightning()
        {
            if (Weather.ReducedEffects || LookSettings.Current == LookTier.Classic) return;
            if (_thunderAudio == null || _thunderClip == null || AudioManager.Instance == null) return;
            float vol = Mathf.Clamp01(AudioManager.Instance.SfxVolume * 0.42f * Weather.Intensity);
            if (vol > 0.01f)
            {
                _thunderAudio.pitch = 0.88f + Hash01(Time.frameCount, 17) * 0.24f;
                _thunderAudio.PlayOneShot(_thunderClip, vol);
            }
        }

        void HideAll()
        {
            if (_rainRenderer != null) _rainRenderer.enabled = false;
            ClearRainVerts();

            if (_splashPS != null) _splashPS.Clear();
            if (_snowPS != null) _snowPS.Clear();
            if (_dustPS != null) _dustPS.Clear();
            if (_fogPS != null) _fogPS.Clear();

            if (_drops != null)
            {
                for (int i = 0; i < _drops.Length; i++)
                {
                    _drops[i].Active = false;
                    if (_drops[i].Img != null) _drops[i].Img.enabled = false;
                }
            }

            if (_rainAudio != null && _rainAudio.isPlaying)
                _rainAudio.Stop();
        }

        void ClearRainVerts()
        {
            if (_rainVerts == null || _lastRainActiveCount <= 0)
            {
                _lastRainActiveCount = 0;
                return;
            }
            for (int i = 0; i < _lastRainActiveCount; i++)
            {
                int v = i * 4;
                _rainVerts[v + 0] = Vector3.zero;
                _rainVerts[v + 1] = Vector3.zero;
                _rainVerts[v + 2] = Vector3.zero;
                _rainVerts[v + 3] = Vector3.zero;
            }
            _lastRainActiveCount = 0;
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;

            LookTier tier = LookSettings.Current;
            if (!Weather.Active)
            {
                HideAll();
                return;
            }

            Camera cam = _camera != null ? _camera : Camera.main;
            if (cam == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f)
            {
                UpdateRainAudio(0f, false);
                return;
            }
            if (dt > 0.06f) dt = 0.06f;

            bool isLight = tier == LookTier.Classic;
            bool isRich = tier == LookTier.Best;
            bool reduced = Weather.ReducedEffects;
            WeatherKind kind = Weather.Kind;
            float intensity = Weather.Intensity;
            float rainAmt = Weather.RainAmount;
            bool isStorm = kind == WeatherKind.Storm;

            Vector3 camPos = cam.transform.position;
            Vector3 camFwd = cam.transform.forward;
            Vector3 camRight = cam.transform.right;
            transform.position = camPos;

            UpdateRainStreaks(cam, camPos, camFwd, dt, rainAmt, isStorm, isRich, isLight, reduced);
            if (!isLight)
            {
                UpdateGroundSplashes(camPos, camFwd, camRight, dt, rainAmt, isStorm, isRich, reduced);
                UpdateScreenDrops(dt, rainAmt, isStorm, isRich, reduced);
            }
            else
            {
                if (_splashPS != null && _splashPS.particleCount > 0) _splashPS.Clear();
                ClearScreenDrops();
            }
            UpdateSnowfall(camPos, camFwd, camRight, dt, kind == WeatherKind.Snow ? intensity : 0f, isRich, isLight, reduced);
            UpdateDustClouds(camPos, camFwd, camRight, dt, kind == WeatherKind.Dust ? intensity : 0f, isRich, isLight, reduced);
            UpdateFogBanks(camPos, camFwd, camRight, dt, kind == WeatherKind.Fog ? intensity : 0f, isRich, isLight, reduced);
            UpdateRainAudio(rainAmt, isStorm);
        }

        void ClearScreenDrops()
        {
            if (_drops == null) return;
            for (int i = 0; i < _drops.Length; i++)
            {
                if (_drops[i].Active)
                {
                    _drops[i].Active = false;
                    if (_drops[i].Img != null) _drops[i].Img.enabled = false;
                }
            }
        }

        void UpdateRainStreaks(Camera cam, Vector3 camPos, Vector3 camFwd, float dt,
                               float rainAmt, bool isStorm, bool isRich, bool isLight, bool reduced)
        {
            if (_rainRenderer == null || _rainMesh == null) return;

            if (rainAmt < 0.02f)
            {
                if (_rainRenderer.enabled) _rainRenderer.enabled = false;
                ClearRainVerts();
                return;
            }

            int maxStreaks = isLight ? LightMaxStreaks : (isRich ? RichMaxStreaks : BalancedMaxStreaks);
            if (reduced) maxStreaks = maxStreaks / 2;

            int activeCount = Mathf.Clamp(Mathf.RoundToInt(maxStreaks * Mathf.Lerp(0.18f, 1.0f, rainAmt)), 0, maxStreaks);
            if (activeCount <= 0)
            {
                _rainRenderer.enabled = false;
                ClearRainVerts();
                return;
            }

            // Storm bends rain strongly with the wind vector.
            float fallSpeed = isStorm ? 28.5f : 22.5f;
            float windCarry = isStorm ? 1.15f : 0.42f;
            Vector3 wind = Weather.WindVector;
            Vector3 rainVel = new Vector3(wind.x * windCarry, -fallSpeed, wind.z * windCarry);
            Vector3 streakDir = rainVel.normalized;
            _rainScroll += rainVel * dt;

            // Keep scroll coordinates bounded so float precision never degrades over long sessions.
            _rainScroll.x = WrapFloat(_rainScroll.x, RainBoxWidth);
            _rainScroll.y = WrapFloat(_rainScroll.y, RainBoxHeight);
            _rainScroll.z = WrapFloat(_rainScroll.z, RainBoxDepth);

            Vector3 flatFwd = new Vector3(camFwd.x, 0f, camFwd.z);
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Vector3 boxCenter = camPos + flatFwd * 11.5f + Vector3.up * 2.5f;
            float halfW = RainBoxWidth * 0.5f;
            float halfH = RainBoxHeight * 0.5f;
            float halfD = RainBoxDepth * 0.5f;

            float flashLift = Weather.LightningFlash * 0.25f;
            byte baseR = (byte)Mathf.Clamp(Mathf.RoundToInt((isStorm ? 196f : 212f) + flashLift * 45f), 0, 255);
            byte baseG = (byte)Mathf.Clamp(Mathf.RoundToInt((isStorm ? 210f : 224f) + flashLift * 35f), 0, 255);
            byte baseB = (byte)Mathf.Clamp(Mathf.RoundToInt((isStorm ? 232f : 244f) + flashLift * 20f), 0, 255);
            float alphaMaster = Mathf.Lerp(0.16f, isStorm ? 0.40f : 0.32f, rainAmt) * (reduced ? 0.72f : 1.0f);
            float lenScale = isStorm ? 1.24f : 1.0f;

            // Convert world vertices into local space of _rainGo (which sits at camPos).
            for (int i = 0; i < activeCount; i++)
            {
                StreakSeed s = _streakSeeds[i];

                float wx = WrapCentered(s.X * RainBoxWidth + _rainScroll.x * s.Speed - boxCenter.x, RainBoxWidth) + boxCenter.x;
                float wy = WrapCentered(s.Y * RainBoxHeight + _rainScroll.y * s.Speed - boxCenter.y, RainBoxHeight) + boxCenter.y;
                float wz = WrapCentered(s.Z * RainBoxDepth + _rainScroll.z * s.Speed - boxCenter.z, RainBoxDepth) + boxCenter.z;

                float dx = wx - camPos.x;
                float dy = wy - camPos.y;
                float dz = wz - camPos.z;
                float distSq = dx * dx + dy * dy + dz * dz;

                int v = i * 4;
                if (distSq < RainNearCullSq)
                {
                    _rainVerts[v + 0] = Vector3.zero;
                    _rainVerts[v + 1] = Vector3.zero;
                    _rainVerts[v + 2] = Vector3.zero;
                    _rainVerts[v + 3] = Vector3.zero;
                    continue;
                }

                // Soft fade near box edges so streaks never pop in/out.
                float edgeX = 1f - Mathf.Clamp01((Mathf.Abs(wx - boxCenter.x) - (halfW - 3.5f)) / 3.5f);
                float edgeY = 1f - Mathf.Clamp01((Mathf.Abs(wy - boxCenter.y) - (halfH - 2.5f)) / 2.5f);
                float edgeZ = 1f - Mathf.Clamp01((Mathf.Abs(wz - boxCenter.z) - (halfD - 3.5f)) / 3.5f);
                float nearFade = Mathf.Clamp01((Mathf.Sqrt(distSq) - 2.6f) / 3.0f);
                float a01 = alphaMaster * s.Alpha * edgeX * edgeY * edgeZ * nearFade;
                byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(a01 * 255f), 0, 255);

                Vector3 toStreak = new Vector3(dx, dy, dz);
                Vector3 side = Vector3.Cross(toStreak, streakDir);
                float sideMagSq = side.sqrMagnitude;
                if (sideMagSq < 1e-6f)
                    side = cam.transform.right;
                else
                    side *= 1f / Mathf.Sqrt(sideMagSq);

                Vector3 halfSide = side * s.HalfWidth;
                Vector3 halfLen = streakDir * (s.Length * lenScale * 0.5f);

                // Local position relative to transform.position == camPos.
                Vector3 pTop = toStreak - halfLen;
                Vector3 pBot = toStreak + halfLen;

                _rainVerts[v + 0] = pTop - halfSide;
                _rainVerts[v + 1] = pTop + halfSide;
                _rainVerts[v + 2] = pBot - halfSide;
                _rainVerts[v + 3] = pBot + halfSide;

                Color32 c = new Color32(baseR, baseG, baseB, aByte);
                _rainColors[v + 0] = c;
                _rainColors[v + 1] = c;
                _rainColors[v + 2] = c;
                _rainColors[v + 3] = c;
            }

            // Collapse any previously active quads that are no longer needed this frame.
            for (int i = activeCount; i < _lastRainActiveCount; i++)
            {
                int v = i * 4;
                _rainVerts[v + 0] = Vector3.zero;
                _rainVerts[v + 1] = Vector3.zero;
                _rainVerts[v + 2] = Vector3.zero;
                _rainVerts[v + 3] = Vector3.zero;
            }
            _lastRainActiveCount = activeCount;

            _rainMesh.SetVertices(_rainVerts);
            _rainMesh.SetColors(_rainColors);
            _rainRenderer.enabled = true;
        }

        void UpdateGroundSplashes(Vector3 camPos, Vector3 camFwd, Vector3 camRight, float dt,
                                  float rainAmt, bool isStorm, bool isRich, bool reduced)
        {
            if (_splashPS == null || rainAmt < 0.05f) return;

            int cap = isRich ? 70 : 34;
            if (reduced) cap = cap / 2;
            if (_splashPS.particleCount >= cap) return;

            Vector3 flatFwd = new Vector3(camFwd.x, 0f, camFwd.z);
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Vector3 flatRight = new Vector3(camRight.x, 0f, camRight.z);
            if (flatRight.sqrMagnitude < 1e-4f) flatRight = Vector3.right;
            flatRight.Normalize();

            // Real look: rings of the rain drops lie flat on the road.
            bool flat = RealLook.Active;
            if (flat != _splashFlat)
            {
                _splashFlat = flat;
                var sr = _splashPS.GetComponent<ParticleSystemRenderer>();
                sr.renderMode = flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
                sr.alignment = flat ? ParticleSystemRenderSpace.World : ParticleSystemRenderSpace.View;
                var sm = _splashPS.main;
                sm.gravityModifier = flat ? 0f : 0.65f;
            }

            float rate = (isRich ? 68f : 32f) * rainAmt * (isStorm ? 1.25f : 1.0f) * (reduced ? 0.5f : 1.0f);
            _accumSplash += rate * dt;
            int toEmit = (int)_accumSplash;
            if (toEmit > 3) toEmit = 3; // cap to at most 3 ground raycasts per frame for mobile speed
            if (toEmit <= 0) return;
            _accumSplash -= toEmit;

            if (flat && Time.frameCount % 30 == 0 || flat && _splashOverWater == false && _splashPS.particleCount == 0)
            {
                var race = RaceManager.Instance;
                _splashOverWater = race != null && race.Track != null && race.Track.Definition != null
                                && race.Track.Definition.Vehicle.IsWater();
            }

            for (int i = 0; i < toEmit; i++)
            {
                float fwdDist = Random.Range(4.5f, 22.0f);
                float latSpan = Mathf.Lerp(4.2f, 12.5f, (fwdDist - 4.5f) / 17.5f);
                float lat = Random.Range(-latSpan, latSpan);
                Vector3 sampleTop = camPos + flatFwd * fwdDist + flatRight * lat + Vector3.up * 6.0f;

                RaycastHit hit;
                if (!Physics.Raycast(sampleTop, Vector3.down, out hit, 24f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.normal.y < 0.55f) continue;

                if (flat)
                {
                    // Not on cars, not on open water (the waves are above the collider) and not on steep ground.
                    if (hit.rigidbody != null || hit.normal.y < 0.95f || _splashOverWater) continue;
                    var ring = new ParticleSystem.EmitParams();
                    ring.position = hit.point + hit.normal * 0.03f;
                    ring.velocity = Vector3.zero;
                    ring.startSize = Random.Range(0.12f, 0.24f);
                    ring.startLifetime = Random.Range(0.22f, 0.36f);
                    Color rc = new Color(0.84f, 0.92f, 1.00f, 1f) * FX.RealAir();
                    rc.a = Mathf.Lerp(0.14f, 0.26f, rainAmt);
                    ring.startColor = rc;
                    ring.rotation = Random.Range(0f, 360f);
                    _splashPS.Emit(ring, 1);
                    continue;
                }

                var ep = new ParticleSystem.EmitParams();
                ep.position = hit.point + hit.normal * 0.05f;
                ep.velocity = hit.normal * Random.Range(0.35f, 0.90f);
                ep.startSize = Random.Range(0.16f, 0.30f);
                ep.startLifetime = Random.Range(0.16f, 0.28f);
                ep.startColor = new Color(0.84f, 0.92f, 1.00f, Mathf.Lerp(0.32f, 0.62f, rainAmt));
                ep.rotation = Random.Range(0f, 360f);
                _splashPS.Emit(ep, 1);
            }
        }

        void UpdateScreenDrops(float dt, float rainAmt, bool isStorm, bool isRich, bool reduced)
        {
            if (_drops == null || _dropRootRt == null) return;

            bool allowDrops = !reduced && rainAmt > 0.05f;
            int maxDrops = isRich ? MaxScreenDrops : BalancedScreenDrops;

            // Spawn new beads strictly along the outer screen borders.
            if (allowDrops)
            {
                float spawnRate = (isRich ? 5.2f : 2.8f) * rainAmt * (isStorm ? 1.35f : 1.0f);
                _dropSpawnAccum += spawnRate * dt;
                if (_dropSpawnAccum >= 1f)
                {
                    _dropSpawnAccum -= 1f;
                    for (int i = 0; i < maxDrops; i++)
                    {
                        if (_drops[i].Active) continue;
                        SpawnEdgeDrop(ref _drops[i], isStorm);
                        break;
                    }
                }
            }

            // Update existing beads and enforce strict centre exclusion.
            for (int i = 0; i < _drops.Length; i++)
            {
                ref ScreenDrop d = ref _drops[i];
                if (!d.Active) continue;

                if (reduced || i >= maxDrops)
                {
                    d.Active = false;
                    d.Img.enabled = false;
                    continue;
                }

                d.Age += dt;
                if (d.Age >= d.Life)
                {
                    d.Active = false;
                    d.Img.enabled = false;
                    continue;
                }

                // Drops cling briefly, then run down the edge before fading cleanly.
                float slideMask = d.Age > d.PauseTimer ? 1f : 0.12f;
                d.NormY -= d.SpeedY * slideMask * dt;

                // Top-edge drops stop and fade strictly before entering the central viewing area.
                if (d.Zone == 2 && d.NormY < 0.855f)
                {
                    d.Age = Mathf.Max(d.Age, d.Life * 0.82f);
                    d.NormY = 0.855f;
                }
                else if (d.NormY < 0.04f)
                {
                    d.Active = false;
                    d.Img.enabled = false;
                    continue;
                }

                float fadeIn = Mathf.Clamp01(d.Age / 0.18f);
                float fadeOut = Mathf.Clamp01((d.Life - d.Age) / 0.45f);
                float alpha = fadeIn * fadeOut * Mathf.Lerp(0.32f, 0.56f, rainAmt);

                float stretch = slideMask > 0.5f ? 1.28f : 1.0f;
                d.Rt.anchorMin = new Vector2(d.NormX, d.NormY);
                d.Rt.anchorMax = new Vector2(d.NormX, d.NormY);
                d.Rt.anchoredPosition = Vector2.zero;
                d.Rt.sizeDelta = new Vector2(d.Size, d.Size * stretch);
                d.Img.color = new Color(0.88f, 0.95f, 1.00f, alpha);
                if (!d.Img.enabled) d.Img.enabled = true;
            }
        }

        static void SpawnEdgeDrop(ref ScreenDrop d, bool isStorm)
        {
            // Strictly outer border strips ONLY — centre [0.12..0.88] x [0.00..0.85] is never touched.
            float pick = Random.value;
            if (pick < 0.42f)
            {
                d.Zone = 0; // Left edge
                d.NormX = Random.Range(0.016f, 0.102f);
                d.NormY = Random.Range(0.32f, 0.94f);
                d.SpeedY = Random.Range(0.06f, 0.15f) * (isStorm ? 1.3f : 1.0f);
                d.Life = Random.Range(1.6f, 3.0f);
            }
            else if (pick < 0.84f)
            {
                d.Zone = 1; // Right edge
                d.NormX = Random.Range(0.898f, 0.984f);
                d.NormY = Random.Range(0.32f, 0.94f);
                d.SpeedY = Random.Range(0.06f, 0.15f) * (isStorm ? 1.3f : 1.0f);
                d.Life = Random.Range(1.6f, 3.0f);
            }
            else
            {
                d.Zone = 2; // Top edge only (stays above y = 0.855)
                d.NormX = Random.Range(0.14f, 0.86f);
                d.NormY = Random.Range(0.92f, 0.982f);
                d.SpeedY = Random.Range(0.03f, 0.06f);
                d.Life = Random.Range(1.1f, 2.0f);
            }

            d.Active = true;
            d.Age = 0f;
            d.PauseTimer = Random.Range(0.25f, 0.75f);
            d.Size = Random.Range(15f, 28f);
        }

        void UpdateSnowfall(Vector3 camPos, Vector3 camFwd, Vector3 camRight, float dt,
                            float snowAmt, bool isRich, bool isLight, bool reduced)
        {
            if (_snowPS == null) return;
            CullNearAndFar(_snowPS, camPos, 3.5f * 3.5f, 44f * 44f);
            if (snowAmt < 0.02f) return;

            int cap = isLight ? 50 : (isRich ? 210 : 105);
            if (reduced) cap = cap / 2;
            int live = _snowPS.particleCount;
            if (live >= cap) return;

            Vector3 flatFwd = Flatten(camFwd, Vector3.forward);
            Vector3 flatRight = Flatten(camRight, Vector3.right);
            Vector3 wind = Weather.WindVector * 0.65f;

            float rate = (isLight ? 18f : (isRich ? 72f : 36f)) * snowAmt * (reduced ? 0.5f : 1.0f);
            _accumSnow += rate * dt;
            int count = (int)_accumSnow;
            if (count > 6) count = 6;
            if (count <= 0) return;
            _accumSnow -= count;

            for (int i = 0; i < count && live < cap; i++)
            {
                float fwdDist = Random.Range(4.8f, 32.0f);
                float latSpan = Mathf.Lerp(5.5f, 20.0f, (fwdDist - 4.8f) / 27.2f);
                Vector3 pos = camPos + flatFwd * fwdDist + flatRight * Random.Range(-latSpan, latSpan)
                            + Vector3.up * Random.Range(1.5f, 12.5f);

                var ep = new ParticleSystem.EmitParams();
                ep.position = pos;
                ep.velocity = wind + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(-4.0f, -2.2f), Random.Range(-0.9f, 0.9f));
                ep.startSize = Random.Range(0.11f, 0.24f);
                ep.startLifetime = Random.Range(2.4f, 4.0f);
                ep.startColor = new Color(0.95f, 0.98f, 1.00f, Mathf.Lerp(0.55f, 0.88f, snowAmt));
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = Random.Range(-90f, 90f);
                _snowPS.Emit(ep, 1);
                live++;
            }
        }

        void UpdateDustClouds(Vector3 camPos, Vector3 camFwd, Vector3 camRight, float dt,
                              float dustAmt, bool isRich, bool isLight, bool reduced)
        {
            if (_dustPS == null) return;
            CullNearAndFar(_dustPS, camPos, 4.5f * 4.5f, 52f * 52f);
            if (dustAmt < 0.02f) return;

            int cap = isLight ? 12 : (isRich ? 52 : 28);
            if (reduced) cap = cap / 2;
            int live = _dustPS.particleCount;
            if (live >= cap) return;

            Vector3 flatFwd = Flatten(camFwd, Vector3.forward);
            Vector3 flatRight = Flatten(camRight, Vector3.right);
            Vector3 wind = Weather.WindVector * 0.85f;
            bool isMesa = WorldLook.CurrentTheme == TrackTheme.Mesa;

            float rate = (isLight ? 4.5f : (isRich ? 18f : 10f)) * dustAmt * (reduced ? 0.55f : 1.0f);
            _accumDust += rate * dt;
            int count = (int)_accumDust;
            if (count > 2) count = 2;
            if (count <= 0) return;
            _accumDust -= count;

            for (int i = 0; i < count && live < cap; i++)
            {
                float fwdDist = Random.Range(8.5f, 36.0f);
                float latSpan = Mathf.Lerp(7.5f, 22.0f, (fwdDist - 8.5f) / 27.5f);
                Vector3 pos = camPos + flatFwd * fwdDist + flatRight * Random.Range(-latSpan, latSpan)
                            + Vector3.up * Random.Range(-2.6f, 2.2f);

                Color dustCol = isMesa
                    ? new Color(0.84f, 0.52f, 0.34f, Mathf.Lerp(0.11f, 0.22f, dustAmt))
                    : new Color(0.92f, 0.77f, 0.48f, Mathf.Lerp(0.12f, 0.23f, dustAmt));

                var ep = new ParticleSystem.EmitParams();
                ep.position = pos;
                ep.velocity = wind + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.2f, 0.35f), Random.Range(-0.8f, 0.8f));
                ep.startSize = Random.Range(2.8f, 5.4f);
                ep.startLifetime = Random.Range(2.4f, 3.8f);
                ep.startColor = dustCol;
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = Random.Range(-24f, 24f);
                _dustPS.Emit(ep, 1);
                live++;
            }
        }

        void UpdateFogBanks(Vector3 camPos, Vector3 camFwd, Vector3 camRight, float dt,
                            float fogAmt, bool isRich, bool isLight, bool reduced)
        {
            if (_fogPS == null) return;
            CullNearAndFar(_fogPS, camPos, 5.5f * 5.5f, 58f * 58f);
            if (fogAmt < 0.02f) return;

            int cap = isLight ? 10 : (isRich ? 34 : 18);
            if (reduced) cap = cap / 2;
            int live = _fogPS.particleCount;
            if (live >= cap) return;

            Vector3 flatFwd = Flatten(camFwd, Vector3.forward);
            Vector3 flatRight = Flatten(camRight, Vector3.right);
            Vector3 wind = Weather.WindVector * 0.45f;
            bool isSwamp = WorldLook.CurrentTheme == TrackTheme.Swamp;

            float rate = (isLight ? 3.0f : (isRich ? 9.5f : 5.5f)) * fogAmt * (reduced ? 0.55f : 1.0f);
            _accumFog += rate * dt;
            int count = (int)_accumFog;
            if (count > 2) count = 2;
            if (count <= 0) return;
            _accumFog -= count;

            for (int i = 0; i < count && live < cap; i++)
            {
                float fwdDist = Random.Range(10.0f, 42.0f);
                float latSpan = Mathf.Lerp(8.5f, 24.0f, (fwdDist - 10.0f) / 32.0f);
                Vector3 pos = camPos + flatFwd * fwdDist + flatRight * Random.Range(-latSpan, latSpan)
                            + Vector3.up * Random.Range(-2.5f, 3.2f);

                Color fogCol = isSwamp
                    ? new Color(0.74f, 0.80f, 0.72f, Mathf.Lerp(0.09f, 0.17f, fogAmt))
                    : new Color(0.84f, 0.88f, 0.92f, Mathf.Lerp(0.09f, 0.16f, fogAmt));

                var ep = new ParticleSystem.EmitParams();
                ep.position = pos;
                ep.velocity = wind + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.08f, 0.12f), Random.Range(-0.4f, 0.4f));
                ep.startSize = Random.Range(4.8f, 8.6f);
                ep.startLifetime = Random.Range(3.2f, 5.0f);
                ep.startColor = fogCol;
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = Random.Range(-10f, 10f);
                _fogPS.Emit(ep, 1);
                live++;
            }
        }

        void UpdateRainAudio(float rainAmt, bool isStorm)
        {
            if (_rainAudio == null || _rainClip == null) return;

            AudioManager am = AudioManager.Instance;
            float targetVol = (am != null && Time.timeScale > 0.01f && rainAmt > 0.01f)
                ? Mathf.Clamp01(rainAmt * am.SfxVolume * (isStorm ? 0.36f : 0.27f))
                : 0f;

            if (targetVol > 0.003f)
            {
                if (!_rainAudio.isPlaying) _rainAudio.Play();
                _rainAudio.volume = Mathf.MoveTowards(_rainAudio.volume, targetVol, Time.unscaledDeltaTime * 0.9f);
                _rainAudio.pitch = isStorm ? 0.94f : 1.02f;
            }
            else if (_rainAudio.isPlaying)
            {
                _rainAudio.volume = Mathf.MoveTowards(_rainAudio.volume, 0f, Time.unscaledDeltaTime * 1.4f);
                if (_rainAudio.volume <= 0.002f) _rainAudio.Stop();
            }
        }

        void CullNearAndFar(ParticleSystem ps, Vector3 camPos, float minSq, float maxSq)
        {
            if (ps == null || ps.particleCount <= 0) return;
            int count = ps.GetParticles(_cullBuf);
            bool modified = false;
            for (int i = 0; i < count; i++)
            {
                float sq = (_cullBuf[i].position - camPos).sqrMagnitude;
                if (sq < minSq || sq > maxSq)
                {
                    _cullBuf[i].remainingLifetime = 0f;
                    modified = true;
                }
            }
            if (modified) ps.SetParticles(_cullBuf, count);
        }

        static Vector3 Flatten(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-4f ? v.normalized : fallback;
        }

        static float WrapFloat(float v, float span)
        {
            return v - Mathf.Floor(v / span) * span;
        }

        static float WrapCentered(float v, float span)
        {
            float m = v - Mathf.Floor((v + span * 0.5f) / span) * span;
            return m;
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Hash01(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + 1013904223);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0x00FFFFFFu) / 16777216f;
        }
    }
}
