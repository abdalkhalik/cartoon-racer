using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Particle helpers. Every effect is configured in code so the project needs no prefabs:
    /// exhaust puffs, boost flames, drift sparks, landing rings, crash sparks/debris, pooled bursts
    /// and finish-line confetti. Classic tier preserves the original untextured look; Balanced and
    /// Best use cached procedural textures, alpha-blended dust/smoke and pooled emitters.
    /// </summary>
    public static class FX
    {
        const int BurstPoolSize = 24;
        const int LandingPoolSize = 8;
        const int CrashPoolSize = 10;
        const int RealCoinPoolSize = 12;
        const int RealSparkRingPoolSize = 10;

        struct LandingEntry
        {
            public Transform Root;
            public ParticleSystem Ring;
            public ParticleSystem Puffs;
            public bool IsReal;
        }

        struct CrashEntry
        {
            public Transform Root;
            public ParticleSystem Sparks;
            public ParticleSystem Smoke;
            public ParticleSystem Debris;
            public Transform BouncePlane;
            public bool IsReal;
        }

        struct RealCoinEntry
        {
            public Transform Root;
            public ParticleSystem Glints;
            public ParticleSystem Flash;
        }

        struct RealSparkRingEntry
        {
            public Transform Root;
            public ParticleSystem Sparks;
            public ParticleSystem Ring;
        }

        static Transform _poolRoot;
        static readonly ParticleSystem[] _burstPool = new ParticleSystem[BurstPoolSize];
        static int _burstCursor;

        static readonly LandingEntry[] _landingPool = new LandingEntry[LandingPoolSize];
        static int _landingCursor;

        static readonly CrashEntry[] _crashPool = new CrashEntry[CrashPoolSize];
        static int _crashCursor;

        static readonly RealCoinEntry[] _realCoinPool = new RealCoinEntry[RealCoinPoolSize];
        static int _realCoinCursor;

        static readonly RealSparkRingEntry[] _realSparkRingPool = new RealSparkRingEntry[RealSparkRingPoolSize];
        static int _realSparkRingCursor;

        static readonly ParticleSystem.Burst[] _singleBurst = new ParticleSystem.Burst[1];

        static Mesh _quad;
        static Mesh _horizontalQuad;

        static AnimationCurve _curveLinearDown;
        static AnimationCurve _curveGrowFade;
        static AnimationCurve _curveGrowSoft;
        static AnimationCurve _curveExhaustGrow;
        static AnimationCurve _curveRingExpand;
        static AnimationCurve _curveSparkTaper;
        static AnimationCurve _curveRealPuffGrow;
        static AnimationCurve _curveRealFlashExpand;

        static Gradient _gradLinearFade;
        static Gradient _gradSoftFade;
        static Gradient _gradRingFade;
        static Gradient _gradSparkFade;
        static Gradient _gradRealPuffSoft;
        static Gradient _gradRealJetBlue;
        static Gradient _gradRealJetWarm;
        static Gradient _gradRealCoinGlint;
        static Gradient _gradRealFlash;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _poolRoot = null;
            for (int i = 0; i < _burstPool.Length; i++) _burstPool[i] = null;
            _burstCursor = 0;
            for (int i = 0; i < _landingPool.Length; i++) _landingPool[i] = default(LandingEntry);
            _landingCursor = 0;
            for (int i = 0; i < _crashPool.Length; i++) _crashPool[i] = default(CrashEntry);
            _crashCursor = 0;
            for (int i = 0; i < _realCoinPool.Length; i++) _realCoinPool[i] = default(RealCoinEntry);
            _realCoinCursor = 0;
            for (int i = 0; i < _realSparkRingPool.Length; i++) _realSparkRingPool[i] = default(RealSparkRingEntry);
            _realSparkRingCursor = 0;
            _quad = null;
            _horizontalQuad = null;
        }

        /// <summary>Destroys the shared particle quads while the graphics device is still alive.</summary>
        internal static void ReleaseSharedMeshes()
        {
            if (_quad != null) Object.DestroyImmediate(_quad);
            if (_horizontalQuad != null) Object.DestroyImmediate(_horizontalQuad);
            _quad = null;
            _horizontalQuad = null;
        }

        static bool IsClassic { get { return LookSettings.Current == LookTier.Classic; } }
        static bool IsBest { get { return LookSettings.Current == LookTier.Best; } }

        static void EnsureCurves()
        {
            if (_curveLinearDown != null) return;

            _curveLinearDown = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0f));

            _curveGrowFade = new AnimationCurve(
                new Keyframe(0f, 0.55f, 2.2f, 2.2f),
                new Keyframe(0.36f, 1.25f, 0f, 0f),
                new Keyframe(1f, 0.35f, -1.4f, -1.4f));

            _curveGrowSoft = new AnimationCurve(
                new Keyframe(0f, 0.50f, 1.4f, 1.4f),
                new Keyframe(0.50f, 1.15f, 0.6f, 0.6f),
                new Keyframe(1f, 1.50f, 0.3f, 0.3f));

            _curveExhaustGrow = new AnimationCurve(
                new Keyframe(0f, 0.75f, 0.9f, 0.9f),
                new Keyframe(0.55f, 1.08f, 0.35f, 0.35f),
                new Keyframe(1f, 1.22f, 0.10f, 0.10f));

            _curveRingExpand = new AnimationCurve(
                new Keyframe(0f, 0.28f, 2.4f, 2.4f),
                new Keyframe(0.45f, 0.78f, 0.7f, 0.7f),
                new Keyframe(1f, 1.00f, 0.15f, 0.15f));

            _curveSparkTaper = new AnimationCurve(
                new Keyframe(0f, 1.00f),
                new Keyframe(0.65f, 0.70f),
                new Keyframe(1f, 0.18f));

            // 2.0x steady expansion over life so startSize equals peak size (trivial <= 2.2 m cap).
            _curveRealPuffGrow = new AnimationCurve(
                new Keyframe(0.00f, 0.48f, 1.15f, 1.15f),
                new Keyframe(0.45f, 0.84f, 0.55f, 0.55f),
                new Keyframe(1.00f, 1.00f, 0.15f, 0.15f));

            _curveRealFlashExpand = new AnimationCurve(
                new Keyframe(0.00f, 0.35f, 3.4f, 3.4f),
                new Keyframe(0.45f, 0.90f, 0.6f, 0.6f),
                new Keyframe(1.00f, 1.00f, 0.0f, 0.0f));

            _gradLinearFade = new Gradient();
            _gradLinearFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });

            _gradSoftFade = new Gradient();
            _gradSoftFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.09f),
                    new GradientAlphaKey(0.88f, 0.42f),
                    new GradientAlphaKey(0f, 1f)
                });

            _gradRingFade = new Gradient();
            _gradRingFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.0f, 0f),
                    new GradientAlphaKey(0.70f, 0.10f),
                    new GradientAlphaKey(0.42f, 0.45f),
                    new GradientAlphaKey(0.0f, 1f)
                });

            _gradSparkFade = new Gradient();
            _gradSparkFade.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1f, 0.90f, 0.55f), 0.45f),
                    new GradientColorKey(new Color(1f, 0.45f, 0.15f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.90f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });

            _gradRealPuffSoft = new Gradient();
            _gradRealPuffSoft.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.00f, 0.00f),
                    new GradientAlphaKey(1.00f, 0.14f),
                    new GradientAlphaKey(0.78f, 0.48f),
                    new GradientAlphaKey(0.24f, 0.80f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });

            _gradRealJetBlue = new Gradient();
            _gradRealJetBlue.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.88f, 0.96f, 1.00f), 0.00f),
                    new GradientColorKey(new Color(0.46f, 0.82f, 1.00f), 0.34f),
                    new GradientColorKey(new Color(1.00f, 0.54f, 0.16f), 0.72f),
                    new GradientColorKey(new Color(0.90f, 0.26f, 0.05f), 1.00f)
                },
                new[]
                {
                    new GradientAlphaKey(0.96f, 0.00f),
                    new GradientAlphaKey(0.86f, 0.52f),
                    new GradientAlphaKey(0.48f, 0.82f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });

            _gradRealJetWarm = new Gradient();
            _gradRealJetWarm.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.00f, 0.96f, 0.80f), 0.00f),
                    new GradientColorKey(new Color(1.00f, 0.62f, 0.18f), 0.42f),
                    new GradientColorKey(new Color(0.92f, 0.28f, 0.08f), 0.80f),
                    new GradientColorKey(new Color(0.55f, 0.12f, 0.04f), 1.00f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0.00f),
                    new GradientAlphaKey(0.82f, 0.52f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });

            _gradRealCoinGlint = new Gradient();
            _gradRealCoinGlint.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.00f, 0.98f, 0.82f), 0.00f),
                    new GradientColorKey(new Color(1.00f, 0.84f, 0.26f), 0.40f),
                    new GradientColorKey(new Color(0.92f, 0.62f, 0.10f), 1.00f)
                },
                new[]
                {
                    new GradientAlphaKey(0.00f, 0.00f),
                    new GradientAlphaKey(1.00f, 0.10f),
                    new GradientAlphaKey(0.80f, 0.62f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });

            _gradRealFlash = new Gradient();
            _gradRealFlash.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.00f, 0.96f, 0.78f), 0.00f),
                    new GradientColorKey(new Color(1.00f, 0.82f, 0.30f), 1.00f)
                },
                new[]
                {
                    new GradientAlphaKey(0.68f, 0.00f),
                    new GradientAlphaKey(0.36f, 0.38f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });
        }

        /// <summary>
        /// Configures a 4x4 static-tile texture sheet selecting a random frame in
        /// [<paramref name="minTile"/>, <paramref name="maxTile"/>] from <see cref="FXTextures.RealPuffs"/>.
        /// Disables the module cleanly if the atlas fell back to 1x1 <see cref="FXTextures.SoftPuff"/>.
        /// </summary>
        internal static void ConfigureRealPuffsSheet(ParticleSystem ps, int minTile, int maxTile)
        {
            if (ps == null) return;
            var sheet = ps.textureSheetAnimation;
            if (!FXTextures.HasRealPuffs)
            {
                sheet.enabled = false;
                return;
            }
            int loTile = Mathf.Clamp(minTile, 0, 15);
            int hiTile = Mathf.Clamp(maxTile, loTile, 15);
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 4;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.cycleCount = 1;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve((loTile + 0.02f) / 16f, (hiTile + 0.98f) / 16f);
        }

        static Transform EnsurePoolRoot()
        {
            if (_poolRoot == null)
            {
                var go = new GameObject("CR_FXPool");
                _poolRoot = go.transform;
            }
            return _poolRoot;
        }

        static ParticleSystem.MinMaxGradient MakeColorVariation(Color c, float darken, float lighten, float defaultAlpha)
        {
            float alpha = c.a < 0.99f ? Mathf.Clamp(c.a, 0.20f, 1f) : defaultAlpha;
            Color baseRgb = new Color(c.r, c.g, c.b, alpha);
            Color dark = Palette.Darker(baseRgb, darken);
            Color light = Palette.Lighter(baseRgb, lighten);
            dark.a = alpha;
            light.a = alpha;
            return new ParticleSystem.MinMaxGradient(dark, light);
        }

        /// <summary>
        /// Like <see cref="MakeColorVariation"/>, but keeps an alpha below 0.20, which the thin clouds of the real
        /// look need.
        /// </summary>
        static ParticleSystem.MinMaxGradient MakeThinVariation(Color c, float vary, float alpha)
        {
            return MakeColorVariation(new Color(c.r, c.g, c.b, 1f), vary, vary, alpha);
        }

        /// <summary>Creates a configured, non-playing particle system attached to a parent.</summary>
        public static ParticleSystem Create(string name, Transform parent, Vector3 localPos, Color color,
                                            float startSize, float startSpeed, float lifetime,
                                            float rate, bool loop, float gravity = 0f)
        {
            EnsureCurves();

            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ConfigureSoftSystem(ps, color, startSize, startSpeed, lifetime, rate, loop, gravity);
            return ps;
        }

        static void ConfigureSoftSystem(ParticleSystem ps, Color color, float startSize, float startSpeed,
                                        float lifetime, float rate, bool loop, float gravity)
        {
            float safeSize = Mathf.Max(0.02f, startSize);
            float safeLife = Mathf.Max(0.05f, lifetime);
            bool light = IsClassic;
            bool real = !light && RealLook.Active;

            var main = ps.main;
            main.loop = loop;
            main.duration = loop ? 2f : Mathf.Max(0.25f, safeLife);
            main.startLifetime = new ParticleSystem.MinMaxCurve(safeLife * 0.78f, safeLife * 1.18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.65f, startSpeed * 1.25f);
            if (real)
            {
                float loSz = Mathf.Clamp(safeSize * 1.15f, 0.32f, 1.75f);
                float hiSz = Mathf.Clamp(safeSize * 1.75f, loSz + 0.08f, 2.18f);
                main.startSize = new ParticleSystem.MinMaxCurve(loSz, hiSz);
                float realAlpha = Mathf.Clamp(color.a < 0.99f ? color.a * 0.36f : 0.22f, 0.10f, 0.28f);
                main.startColor = MakeColorVariation(new Color(color.r, color.g, color.b, realAlpha), 0.12f, 0.14f, realAlpha);
            }
            else
            {
                main.startSize = new ParticleSystem.MinMaxCurve(safeSize * 1.05f, safeSize * 1.50f);
                main.startColor = MakeColorVariation(color, 0.14f, 0.18f, 0.90f);
            }
            main.startRotation3D = false;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity <= 0f ? (real ? 0.18f : 0.35f) : (real ? gravity * 0.4f : gravity);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = light ? 28 : (IsBest ? 120 : 64);

            var emission = ps.emission;
            emission.enabled = rate > 0f;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            shape.rotation = Vector3.zero;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, real ? _curveRealPuffGrow : _curveGrowFade);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(real ? _gradRealPuffSoft : _gradSoftFade);

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = real
                ? new ParticleSystem.MinMaxCurve(-0.55f, 0.55f)
                : new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = gravity < 0.5f;
            limitVel.drag = real ? 2.2f : 1.8f;
            limitVel.multiplyDragByParticleSize = false;
            limitVel.multiplyDragByParticleVelocity = false;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (real)
            {
                ConfigureRealPuffsSheet(ps, 0, 7);
                renderer.sharedMaterial = MatFactory.Puffs(Color.white);
                renderer.maxParticleSize = 0.20f;
            }
            else
            {
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = false;
                renderer.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
                renderer.maxParticleSize = 0.15f;
            }
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Fire-and-forget pooled burst that cleans itself up without per-call GameObjects.</summary>
        public static ParticleSystem Burst(Vector3 position, Color color, int count,
                                           float speed, float size, float lifetime, float gravity = 0f)
        {
            EnsureCurves();

            if (!IsClassic && RealLook.Active)
            {
                // Coin pick-up: 6 to 9 small gold glint streaks (0.10..0.25 m) and one soft short flash, no balls.
                if (count <= 18 && size <= 0.42f && color.r > 0.88f && color.g > 0.68f && color.b < 0.38f)
                    return PlayRealCoinBurst(position, color);

                // Bright power-up / item box / boost bursts: fine sparks + light shock ring, no round balls.
                float cMax = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
                float cMin = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
                if (cMax > 0.88f && (cMax - cMin) > 0.38f && gravity <= 0.25f)
                    return PlayRealSparkRingBurst(position, color, count, speed, lifetime);
            }

            ParticleSystem ps = AcquireBurstSlot();
            Transform root = EnsurePoolRoot();
            if (ps.transform.parent != root)
                ps.transform.SetParent(root, false);
            ps.transform.position = position;
            ps.transform.rotation = Quaternion.identity;
            ps.transform.localScale = Vector3.one;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            int safeCount = Mathf.Max(1, count);
            float safeLife = Mathf.Max(0.05f, lifetime);

            ConfigureSoftSystem(ps, color, size, speed, safeLife, 0f, false, gravity);
            bool light = IsClassic;
            bool best = IsBest;
            int tieredCount = light
                ? Mathf.Clamp(Mathf.RoundToInt(safeCount * 0.55f), 1, 14)
                : (best
                    ? Mathf.Clamp(Mathf.RoundToInt(safeCount * 1.3f), 1, 48)
                    : Mathf.Clamp(safeCount, 1, 28));

            var main = ps.main;
            main.stopAction = ParticleSystemStopAction.None;
            main.duration = safeLife * 1.25f + 0.1f;
            main.maxParticles = light ? 18 : (best ? 52 : 32);

            if (!light && RealLook.Active)
            {
                // Real look: one soft cloud that hangs together in the light of the place, not many small balls.
                tieredCount = Mathf.Max(3, Mathf.RoundToInt(tieredCount * 0.6f));
                float lo = Mathf.Clamp(size * 1.9f, 0.55f, 1.50f);
                main.startSize = new ParticleSystem.MinMaxCurve(lo, Mathf.Clamp(size * 2.8f, lo + 0.20f, 2.18f));
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.25f, speed * 0.75f);

                // Dust is nearly grey, whatever colour the thing was painted.
                float grey = color.r * 0.30f + color.g * 0.59f + color.b * 0.11f;
                float vivid = Mathf.Max(color.r, Mathf.Max(color.g, color.b)) - Mathf.Min(color.r, Mathf.Min(color.g, color.b));
                Color cloud = Color.Lerp(color, new Color(grey, grey, grey), Mathf.Clamp01((vivid - 0.25f) * 1.5f));
                float density = Mathf.Clamp(color.a < 0.99f ? color.a * 0.44f : 0.25f, 0.12f, 0.32f);
                main.startColor = MakeThinVariation(InRealAir(cloud), 0.10f, density * RealThin);
            }

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)tieredCount);
            emission.SetBursts(_singleBurst);

            ps.Play();
            return ps;
        }

        static ParticleSystem PlayRealCoinBurst(Vector3 position, Color goldColor)
        {
            RealCoinEntry entry = AcquireRealCoinSlot();
            entry.Root.position = position;
            entry.Root.rotation = Quaternion.identity;

            entry.Glints.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            int glintCount = Random.Range(6, 10); // strictly 6 to 9 small gold glints
            var gMain = entry.Glints.main;
            gMain.startColor = new ParticleSystem.MinMaxGradient(
                Color.Lerp(goldColor, Color.white, 0.45f), goldColor);
            var gEm = entry.Glints.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)glintCount);
            gEm.SetBursts(_singleBurst);

            var fMain = entry.Flash.main;
            Color flashCol = Color.Lerp(goldColor, Color.white, 0.55f);
            flashCol.a = 0.62f;
            fMain.startColor = flashCol;
            var fEm = entry.Flash.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, 1);
            fEm.SetBursts(_singleBurst);

            entry.Glints.Play();
            entry.Flash.Play();
            return entry.Glints;
        }

        static RealCoinEntry AcquireRealCoinSlot()
        {
            int empty = -1;
            for (int n = 0; n < _realCoinPool.Length; n++)
            {
                int idx = (_realCoinCursor + n) % _realCoinPool.Length;
                if (_realCoinPool[idx].Root == null || _realCoinPool[idx].Glints == null || _realCoinPool[idx].Flash == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_realCoinPool[idx].Glints.IsAlive(true) && !_realCoinPool[idx].Flash.IsAlive(true))
                {
                    _realCoinCursor = (idx + 1) % _realCoinPool.Length;
                    return _realCoinPool[idx];
                }
            }
            if (empty >= 0) // all others are in use
            {
                _realCoinPool[empty] = CreateRealCoinEntry();
                _realCoinCursor = (empty + 1) % _realCoinPool.Length;
                return _realCoinPool[empty];
            }
            int rec = _realCoinCursor;
            _realCoinCursor = (_realCoinCursor + 1) % _realCoinPool.Length;
            if (_realCoinPool[rec].Root == null) _realCoinPool[rec] = CreateRealCoinEntry();
            return _realCoinPool[rec];
        }

        static RealCoinEntry CreateRealCoinEntry()
        {
            var rootGo = new GameObject("FX_RealCoin_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            // 6..9 small gold stretched glints (0.10..0.25 m streaks).
            var glints = CreatePooledPS("Glints", rootGo.transform);
            var gMain = glints.main;
            gMain.loop = false;
            gMain.duration = 0.36f;
            gMain.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
            gMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            gMain.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.11f);
            gMain.gravityModifier = 0.85f;
            gMain.simulationSpace = ParticleSystemSimulationSpace.World;
            gMain.playOnAwake = false;
            gMain.maxParticles = 12;

            var gEm = glints.emission;
            gEm.enabled = true;
            gEm.rateOverTime = 0f;

            var gShape = glints.shape;
            gShape.enabled = true;
            gShape.shapeType = ParticleSystemShapeType.Sphere;
            gShape.radius = 0.16f;

            var gSize = glints.sizeOverLifetime;
            gSize.enabled = true;
            gSize.size = new ParticleSystem.MinMaxCurve(1f, _curveSparkTaper);

            var gCol = glints.colorOverLifetime;
            gCol.enabled = true;
            gCol.color = new ParticleSystem.MinMaxGradient(_gradRealCoinGlint);

            var gDrag = glints.limitVelocityOverLifetime;
            gDrag.enabled = true;
            gDrag.drag = 3.2f;
            gDrag.multiplyDragByParticleSize = false;
            gDrag.multiplyDragByParticleVelocity = false;

            var gRend = glints.GetComponent<ParticleSystemRenderer>();
            gRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 6);
            gRend.renderMode = ParticleSystemRenderMode.Stretch;
            gRend.cameraVelocityScale = 0f;
            gRend.velocityScale = 0.032f;
            gRend.lengthScale = 1.65f;
            gRend.maxParticleSize = 0.06f;
            gRend.shadowCastingMode = ShadowCastingMode.Off;
            gRend.receiveShadows = false;

            // One soft short expanding glint ring flash (no round ball).
            var flash = CreatePooledPS("Flash", rootGo.transform);
            var fMain = flash.main;
            fMain.loop = false;
            fMain.duration = 0.22f;
            fMain.startLifetime = 0.16f;
            fMain.startSpeed = 0f;
            fMain.startSize = 0.72f;
            fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fMain.simulationSpace = ParticleSystemSimulationSpace.World;
            fMain.playOnAwake = false;
            fMain.maxParticles = 2;

            var fEm = flash.emission;
            fEm.enabled = true;
            fEm.rateOverTime = 0f;

            var fShape = flash.shape;
            fShape.enabled = false;

            var fSize = flash.sizeOverLifetime;
            fSize.enabled = true;
            fSize.size = new ParticleSystem.MinMaxCurve(1f, _curveRealFlashExpand);

            var fCol = flash.colorOverLifetime;
            fCol.enabled = true;
            fCol.color = new ParticleSystem.MinMaxGradient(_gradRealFlash);

            var fRend = flash.GetComponent<ParticleSystemRenderer>();
            fRend.sharedMaterial = MatFactory.TransparentSurface(FXTextures.SoftRing, Color.white, true, true, 5, 1.6f, 3.2f);
            fRend.renderMode = ParticleSystemRenderMode.Billboard;
            fRend.alignment = ParticleSystemRenderSpace.View;
            fRend.maxParticleSize = 0.08f;
            fRend.shadowCastingMode = ShadowCastingMode.Off;
            fRend.receiveShadows = false;

            return new RealCoinEntry { Root = rootGo.transform, Glints = glints, Flash = flash };
        }

        static ParticleSystem PlayRealSparkRingBurst(Vector3 position, Color tint, int count, float speed, float lifetime)
        {
            RealSparkRingEntry entry = AcquireRealSparkRingSlot();
            entry.Root.position = position;
            entry.Root.rotation = Quaternion.identity;

            entry.Sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Ring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            int sparkCount = Mathf.Clamp(Mathf.RoundToInt(count * (IsBest ? 0.85f : 0.60f)), 8, IsBest ? 20 : 14);
            float safeLife = Mathf.Clamp(lifetime, 0.18f, 0.48f);

            var spMain = entry.Sparks.main;
            spMain.startLifetime = new ParticleSystem.MinMaxCurve(safeLife * 0.55f, safeLife);
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(Mathf.Max(2.8f, speed * 0.55f), Mathf.Max(5.8f, speed * 1.15f));
            spMain.startColor = new ParticleSystem.MinMaxGradient(
                Color.Lerp(tint, Color.white, 0.62f), tint);
            var spEm = entry.Sparks.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)sparkCount);
            spEm.SetBursts(_singleBurst);

            var rMain = entry.Ring.main;
            Color ringCol = Color.Lerp(tint, Color.white, 0.30f);
            ringCol.a = 0.50f;
            rMain.startColor = ringCol;
            rMain.startSize = IsBest ? 2.5f : 2.1f;
            rMain.startLifetime = 0.28f;
            var rEm = entry.Ring.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, 1);
            rEm.SetBursts(_singleBurst);

            entry.Sparks.Play();
            entry.Ring.Play();
            return entry.Sparks;
        }

        static RealSparkRingEntry AcquireRealSparkRingSlot()
        {
            int empty = -1;
            for (int n = 0; n < _realSparkRingPool.Length; n++)
            {
                int idx = (_realSparkRingCursor + n) % _realSparkRingPool.Length;
                if (_realSparkRingPool[idx].Root == null || _realSparkRingPool[idx].Sparks == null || _realSparkRingPool[idx].Ring == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_realSparkRingPool[idx].Sparks.IsAlive(true) && !_realSparkRingPool[idx].Ring.IsAlive(true))
                {
                    _realSparkRingCursor = (idx + 1) % _realSparkRingPool.Length;
                    return _realSparkRingPool[idx];
                }
            }
            if (empty >= 0) // all others are in use
            {
                _realSparkRingPool[empty] = CreateRealSparkRingEntry();
                _realSparkRingCursor = (empty + 1) % _realSparkRingPool.Length;
                return _realSparkRingPool[empty];
            }
            int rec = _realSparkRingCursor;
            _realSparkRingCursor = (_realSparkRingCursor + 1) % _realSparkRingPool.Length;
            if (_realSparkRingPool[rec].Root == null) _realSparkRingPool[rec] = CreateRealSparkRingEntry();
            return _realSparkRingPool[rec];
        }

        static RealSparkRingEntry CreateRealSparkRingEntry()
        {
            var rootGo = new GameObject("FX_RealSparkRing_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            var sparks = CreatePooledPS("FineSparks", rootGo.transform);
            var spMain = sparks.main;
            spMain.loop = false;
            spMain.duration = 0.50f;
            spMain.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.42f);
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            spMain.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.115f);
            spMain.gravityModifier = 1.95f;
            spMain.simulationSpace = ParticleSystemSimulationSpace.World;
            spMain.playOnAwake = false;
            spMain.maxParticles = 24;

            var spEm = sparks.emission;
            spEm.enabled = true;
            spEm.rateOverTime = 0f;

            var spShape = sparks.shape;
            spShape.enabled = true;
            spShape.shapeType = ParticleSystemShapeType.Sphere;
            spShape.radius = 0.24f;

            var spSize = sparks.sizeOverLifetime;
            spSize.enabled = true;
            spSize.size = new ParticleSystem.MinMaxCurve(1f, _curveSparkTaper);

            var spCol = sparks.colorOverLifetime;
            spCol.enabled = true;
            spCol.color = new ParticleSystem.MinMaxGradient(_gradLinearFade);

            var spRend = sparks.GetComponent<ParticleSystemRenderer>();
            spRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 6);
            spRend.renderMode = ParticleSystemRenderMode.Stretch;
            spRend.cameraVelocityScale = 0f;
            spRend.velocityScale = 0.042f;
            spRend.lengthScale = 2.0f;
            spRend.maxParticleSize = 0.07f;
            spRend.shadowCastingMode = ShadowCastingMode.Off;
            spRend.receiveShadows = false;

            var ring = CreatePooledPS("ShockRing", rootGo.transform);
            var rMain = ring.main;
            rMain.loop = false;
            rMain.duration = 0.36f;
            rMain.startSpeed = 0f;
            rMain.startLifetime = 0.28f;
            rMain.startSize = 2.4f;
            rMain.startRotation3D = true;
            rMain.startRotationX = 0f;
            rMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            rMain.startRotationZ = 0f;
            rMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            rMain.playOnAwake = false;
            rMain.maxParticles = 2;

            var rEm = ring.emission;
            rEm.enabled = true;
            rEm.rateOverTime = 0f;

            var rShape = ring.shape;
            rShape.enabled = false;

            var rSize = ring.sizeOverLifetime;
            rSize.enabled = true;
            rSize.size = new ParticleSystem.MinMaxCurve(1f, _curveRingExpand);

            var rCol = ring.colorOverLifetime;
            rCol.enabled = true;
            rCol.color = new ParticleSystem.MinMaxGradient(_gradRingFade);

            var rRend = ring.GetComponent<ParticleSystemRenderer>();
            rRend.sharedMaterial = MatFactory.TransparentSurface(FXTextures.SoftRing, Color.white, true, true, 4, 2.0f, 3.8f);
            rRend.renderMode = ParticleSystemRenderMode.Mesh;
            rRend.mesh = HorizontalQuadMesh();
            rRend.alignment = ParticleSystemRenderSpace.Local;
            rRend.shadowCastingMode = ShadowCastingMode.Off;
            rRend.receiveShadows = false;

            return new RealSparkRingEntry { Root = rootGo.transform, Sparks = sparks, Ring = ring };
        }

        static ParticleSystem AcquireBurstSlot()
        {
            int empty = -1;
            for (int n = 0; n < _burstPool.Length; n++)
            {
                int idx = (_burstCursor + n) % _burstPool.Length;
                var candidate = _burstPool[idx];
                if (candidate == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!candidate.IsAlive(true))
                {
                    _burstCursor = (idx + 1) % _burstPool.Length;
                    return candidate;
                }
            }
            if (empty >= 0) // all others are in use
            {
                ParticleSystem made = CreatePooledPS("FX_Burst_Pooled", EnsurePoolRoot());
                _burstPool[empty] = made;
                _burstCursor = (empty + 1) % _burstPool.Length;
                return made;
            }

            int recycle = _burstCursor;
            _burstCursor = (_burstCursor + 1) % _burstPool.Length;
            if (_burstPool[recycle] == null)
                _burstPool[recycle] = CreatePooledPS("FX_Burst_Pooled", EnsurePoolRoot());
            return _burstPool[recycle];
        }

        /// <summary>Ground-hugging landing dust ring plus outward-rolling dust puffs (pooled).</summary>
        public static void LandingRing(Vector3 position, Vector3 normal, Color dustColor)
        {
            if (IsClassic)
            {
                Burst(position, dustColor, 10, 3.6f, 0.55f, 0.45f);
                return;
            }

            EnsureCurves();
            int slot = AcquireLandingSlotIndex();
            LandingEntry entry = _landingPool[slot];
            bool real = RealLook.Active;
            if (entry.IsReal != real)
            {
                ConfigureLandingVisualMode(ref entry, real);
                _landingPool[slot] = entry;
            }

            Vector3 safeNormal = normal.sqrMagnitude > 0.01f ? normal.normalized : Vector3.up;

            entry.Root.position = position + safeNormal * 0.07f;
            entry.Root.rotation = Quaternion.FromToRotation(Vector3.up, safeNormal);
            entry.Root.localScale = Vector3.one;

            entry.Ring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Puffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            bool best = IsBest;

            float thin = 1f;
            if (real)
            {
                dustColor = InRealAir(dustColor);
                thin = RealThin;
            }

            // Ground-hugging expanding ring.
            var ringMain = entry.Ring.main;
            Color ringCol = Palette.Lighter(dustColor, 0.12f);
            ringCol.a = real ? 0.36f * thin : 0.82f;
            ringMain.startColor = ringCol;
            ringMain.startSize = real ? (best ? 4.2f : 3.6f) : (best ? 5.2f : 4.4f);
            ringMain.startLifetime = best ? 0.48f : 0.40f;

            var ringEm = entry.Ring.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, 1);
            ringEm.SetBursts(_singleBurst);

            // Outward-rolling soft dust puffs hugging the ground plane.
            var puffMain = entry.Puffs.main;
            if (real)
            {
                puffMain.startColor = MakeThinVariation(dustColor, 0.12f, 0.20f * thin);
                puffMain.startLifetime = new ParticleSystem.MinMaxCurve(0.60f, best ? 0.95f : 0.78f);
                puffMain.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, best ? 3.8f : 3.0f);
                puffMain.startSize = new ParticleSystem.MinMaxCurve(0.95f, best ? 1.85f : 1.55f);
                puffMain.maxParticles = best ? 28 : 18;
            }
            else
            {
                puffMain.startColor = MakeColorVariation(dustColor, 0.16f, 0.16f, 0.70f);
                puffMain.startLifetime = new ParticleSystem.MinMaxCurve(0.50f, best ? 0.72f : 0.60f);
                puffMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, best ? 4.2f : 3.4f);
                puffMain.startSize = new ParticleSystem.MinMaxCurve(0.42f, best ? 0.78f : 0.66f);
                puffMain.maxParticles = best ? 24 : 14;
            }

            var puffEm = entry.Puffs.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(real ? (best ? 22 : 14) : (best ? 20 : 12)));
            puffEm.SetBursts(_singleBurst);

            entry.Ring.Play();
            entry.Puffs.Play();
        }

        static void ConfigureLandingVisualMode(ref LandingEntry entry, bool real)
        {
            entry.IsReal = real;
            var pSize = entry.Puffs.sizeOverLifetime;
            pSize.size = new ParticleSystem.MinMaxCurve(1f, real ? _curveRealPuffGrow : _curveGrowFade);
            var pCol = entry.Puffs.colorOverLifetime;
            pCol.color = new ParticleSystem.MinMaxGradient(real ? _gradRealPuffSoft : _gradSoftFade);
            var pRot = entry.Puffs.rotationOverLifetime;
            pRot.z = real ? new ParticleSystem.MinMaxCurve(-0.55f, 0.55f) : new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            // Real dust floats just above the road and does not sink, so the road never cuts a straight edge through it.
            var pShape = entry.Puffs.shape;
            pShape.position = new Vector3(0f, real ? 0.55f : 0.10f, 0f);
            var pMain = entry.Puffs.main;
            pMain.gravityModifier = real ? -0.04f : 0.35f;
            var pRend = entry.Puffs.GetComponent<ParticleSystemRenderer>();
            if (real)
            {
                ConfigureRealPuffsSheet(entry.Puffs, 0, 7);
                pRend.sharedMaterial = MatFactory.Puffs(Color.white);
                pRend.maxParticleSize = 0.20f;
            }
            else
            {
                var sh = entry.Puffs.textureSheetAnimation;
                sh.enabled = false;
                pRend.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
                pRend.maxParticleSize = 0.15f;
            }
            var rRend = entry.Ring.GetComponent<ParticleSystemRenderer>();
            rRend.sharedMaterial = real
                ? MatFactory.TransparentSurface(FXTextures.SoftRing, Color.white, false, true, -2, 2.5f, 4.5f)
                : MatFactory.ParticleAlpha(FXTextures.SoftRing, Color.white, -2);
        }

        static int AcquireLandingSlotIndex()
        {
            int empty = -1;
            for (int n = 0; n < _landingPool.Length; n++)
            {
                int idx = (_landingCursor + n) % _landingPool.Length;
                if (_landingPool[idx].Root == null || _landingPool[idx].Ring == null || _landingPool[idx].Puffs == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_landingPool[idx].Ring.IsAlive(true) && !_landingPool[idx].Puffs.IsAlive(true))
                {
                    _landingCursor = (idx + 1) % _landingPool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _landingPool[empty] = CreateLandingEntry();
                _landingCursor = (empty + 1) % _landingPool.Length;
                return empty;
            }

            int recycle = _landingCursor;
            _landingCursor = (_landingCursor + 1) % _landingPool.Length;
            if (_landingPool[recycle].Root == null)
                _landingPool[recycle] = CreateLandingEntry();
            return recycle;
        }

        static LandingEntry CreateLandingEntry()
        {
            var rootGo = new GameObject("FX_LandingRing_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            // 1. Flat expanding shockwave ring mesh aligned to ground normal.
            var ringPs = CreatePooledPS("Ring", rootGo.transform);
            var rMain = ringPs.main;
            rMain.loop = false;
            rMain.duration = 0.55f;
            rMain.startSpeed = 0f;
            rMain.startLifetime = 0.42f;
            rMain.startSize = 4.6f;
            rMain.startRotation3D = true;
            rMain.startRotationX = 0f;
            rMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            rMain.startRotationZ = 0f;
            rMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            rMain.playOnAwake = false;
            rMain.maxParticles = 2;

            var rEm = ringPs.emission;
            rEm.enabled = true;
            rEm.rateOverTime = 0f;

            var rShape = ringPs.shape;
            rShape.enabled = false;

            var rSize = ringPs.sizeOverLifetime;
            rSize.enabled = true;
            rSize.size = new ParticleSystem.MinMaxCurve(1f, _curveRingExpand);

            var rCol = ringPs.colorOverLifetime;
            rCol.enabled = true;
            rCol.color = new ParticleSystem.MinMaxGradient(_gradRingFade);

            var rRend = ringPs.GetComponent<ParticleSystemRenderer>();
            rRend.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftRing, Color.white, -2);
            rRend.renderMode = ParticleSystemRenderMode.Mesh;
            rRend.mesh = HorizontalQuadMesh();
            rRend.alignment = ParticleSystemRenderSpace.Local;
            rRend.shadowCastingMode = ShadowCastingMode.Off;
            rRend.receiveShadows = false;

            // 2. Outward-rolling dust puff ring in the ground plane.
            var puffPs = CreatePooledPS("DustRing", rootGo.transform);
            var pMain = puffPs.main;
            pMain.loop = false;
            pMain.duration = 0.75f;
            pMain.startLifetime = new ParticleSystem.MinMaxCurve(0.50f, 0.68f);
            pMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.0f);
            pMain.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.76f);
            pMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pMain.gravityModifier = 0.35f;
            pMain.simulationSpace = ParticleSystemSimulationSpace.World;
            pMain.playOnAwake = false;
            pMain.maxParticles = 24;

            var pEm = puffPs.emission;
            pEm.enabled = true;
            pEm.rateOverTime = 0f;

            var pShape = puffPs.shape;
            pShape.enabled = true;
            pShape.shapeType = ParticleSystemShapeType.Circle;
            pShape.radius = 0.85f;
            pShape.radiusThickness = 0.25f;
            pShape.position = new Vector3(0f, 0.10f, 0f);
            pShape.rotation = new Vector3(90f, 0f, 0f);

            var pSize = puffPs.sizeOverLifetime;
            pSize.enabled = true;
            pSize.size = new ParticleSystem.MinMaxCurve(1f, _curveGrowFade);

            var pCol = puffPs.colorOverLifetime;
            pCol.enabled = true;
            pCol.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);

            var pRot = puffPs.rotationOverLifetime;
            pRot.enabled = true;
            pRot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

            var pDrag = puffPs.limitVelocityOverLifetime;
            pDrag.enabled = true;
            pDrag.drag = 3.0f;
            pDrag.multiplyDragByParticleSize = false;
            pDrag.multiplyDragByParticleVelocity = false;

            var pRend = puffPs.GetComponent<ParticleSystemRenderer>();
            pRend.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
            pRend.renderMode = ParticleSystemRenderMode.Billboard;
            pRend.maxParticleSize = 0.15f;
            pRend.shadowCastingMode = ShadowCastingMode.Off;
            pRend.receiveShadows = false;

            return new LandingEntry
            {
                Root = rootGo.transform,
                Ring = ringPs,
                Puffs = puffPs
            };
        }

        /// <summary>Pooled crash impact: stretched arcing sparks plus a small smoke/debris puff.</summary>
        public static void Crash(Vector3 position, float strength, Color sparkColor)
        {
            Crash(position, strength, sparkColor, new Color(0.55f, 0.52f, 0.48f, 0.78f));
        }

        /// <summary>Pooled crash impact with explicit debris puff tint.</summary>
        public static void Crash(Vector3 position, float strength, Color sparkColor, Color debrisColor)
        {
            if (IsClassic)
            {
                Burst(position, sparkColor, 10, 5f, 0.42f, 0.35f);
                return;
            }

            EnsureCurves();
            int slot = AcquireCrashSlotIndex();
            CrashEntry entry = _crashPool[slot];
            bool real = RealLook.Active;
            if (entry.IsReal != real)
            {
                ConfigureCrashVisualMode(ref entry, real);
                _crashPool[slot] = entry;
            }

            float s = Mathf.Clamp(strength, 0.2f, 1f);
            bool best = IsBest;

            entry.Root.position = position;
            entry.Root.rotation = Quaternion.identity;
            entry.Root.localScale = Vector3.one;

            entry.Sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // 1. Stretched arcing sparks (thin, bright, bouncing in real look).
            var spMain = entry.Sparks.main;
            spMain.startColor = new ParticleSystem.MinMaxGradient(Palette.Lighter(sparkColor, 0.65f), sparkColor);
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f + s * 2.5f, 7.5f + s * 4.5f);
            spMain.startSize = real
                ? new ParticleSystem.MinMaxCurve(0.05f, 0.095f + s * 0.03f)
                : new ParticleSystem.MinMaxCurve(0.14f, 0.24f + s * 0.08f);
            spMain.maxParticles = best ? 30 : 18;
            int sparkCount = Mathf.RoundToInt(Mathf.Lerp(best ? 12f : 8f, best ? 26f : 16f, s));
            var spEm = entry.Sparks.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)sparkCount);
            spEm.SetBursts(_singleBurst);

            // 2. Small smoky debris puff (RealPuffs tiles 0..7 in real look).
            var smMain = entry.Smoke.main;
            if (real)
            {
                // Dust and smoke are grey, whatever colour the car is painted.
                Color air = RealAir();
                float lum = debrisColor.r * 0.30f + debrisColor.g * 0.59f + debrisColor.b * 0.11f;
                Color smCol = Color.Lerp(new Color(0.76f, 0.74f, 0.70f), new Color(lum, lum, lum), 0.25f) * air;
                smMain.startColor = MakeThinVariation(smCol, 0.14f, 0.27f * RealThin);
                smMain.startSize = new ParticleSystem.MinMaxCurve(0.70f, 1.25f + s * 0.45f);
                smMain.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f + s * 1.1f);
            }
            else
            {
                smMain.startColor = MakeColorVariation(debrisColor, 0.18f, 0.16f, 0.65f);
                smMain.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.60f + s * 0.24f);
                smMain.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.0f + s * 1.2f);
            }
            smMain.maxParticles = best ? 16 : 10;
            int smokeCount = Mathf.RoundToInt(Mathf.Lerp(best ? 7f : 5f, best ? 13f : 8f, s));
            var smEm = entry.Smoke.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)smokeCount);
            smEm.SetBursts(_singleBurst);

            // 3. Tumbling grit/debris bits (3..8 cm clumps in real look).
            var dbMain = entry.Debris.main;
            dbMain.startColor = MakeColorVariation(Palette.Darker(debrisColor, 0.35f), 0.20f, 0.18f, 0.90f);
            dbMain.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 6.0f + s * 2.5f);
            dbMain.startSize = real
                ? new ParticleSystem.MinMaxCurve(0.035f, 0.080f)
                : new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            dbMain.maxParticles = best ? 12 : 6;
            int debrisCount = Mathf.RoundToInt(Mathf.Lerp(best ? 5f : 3f, best ? 10f : 6f, s));
            var dbEm = entry.Debris.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)debrisCount);
            dbEm.SetBursts(_singleBurst);

            entry.Sparks.Play();
            entry.Smoke.Play();
            entry.Debris.Play();
        }

        static void ConfigureCrashVisualMode(ref CrashEntry entry, bool real)
        {
            entry.IsReal = real;
            var spMain = entry.Sparks.main;
            spMain.gravityModifier = real ? 3.2f : 2.6f;
            var spColl = entry.Sparks.collision;
            spColl.enabled = real && entry.BouncePlane != null;
            var spRend = entry.Sparks.GetComponent<ParticleSystemRenderer>();
            spRend.velocityScale = real ? 0.045f : 0.08f;
            spRend.lengthScale = real ? 1.85f : 2.4f;
            spRend.maxParticleSize = real ? 0.07f : 0.12f;

            var smSize = entry.Smoke.sizeOverLifetime;
            smSize.size = new ParticleSystem.MinMaxCurve(1f, real ? _curveRealPuffGrow : _curveGrowFade);
            var smCol = entry.Smoke.colorOverLifetime;
            smCol.color = new ParticleSystem.MinMaxGradient(real ? _gradRealPuffSoft : _gradSoftFade);
            var smRot = entry.Smoke.rotationOverLifetime;
            smRot.z = real ? new ParticleSystem.MinMaxCurve(-0.55f, 0.55f) : new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
            var smRend = entry.Smoke.GetComponent<ParticleSystemRenderer>();
            if (real)
            {
                ConfigureRealPuffsSheet(entry.Smoke, 0, 7);
                smRend.sharedMaterial = MatFactory.Puffs(Color.white);
                smRend.maxParticleSize = 0.18f;
            }
            else
            {
                var sh = entry.Smoke.textureSheetAnimation;
                sh.enabled = false;
                smRend.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
                smRend.maxParticleSize = 0.15f;
            }
        }

        static int AcquireCrashSlotIndex()
        {
            int empty = -1;
            for (int n = 0; n < _crashPool.Length; n++)
            {
                int idx = (_crashCursor + n) % _crashPool.Length;
                if (_crashPool[idx].Root == null || _crashPool[idx].Sparks == null
                    || _crashPool[idx].Smoke == null || _crashPool[idx].Debris == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_crashPool[idx].Sparks.IsAlive(true) && !_crashPool[idx].Smoke.IsAlive(true)
                    && !_crashPool[idx].Debris.IsAlive(true))
                {
                    _crashCursor = (idx + 1) % _crashPool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _crashPool[empty] = CreateCrashEntry();
                _crashCursor = (empty + 1) % _crashPool.Length;
                return empty;
            }

            int recycle = _crashCursor;
            _crashCursor = (_crashCursor + 1) % _crashPool.Length;
            if (_crashPool[recycle].Root == null)
                _crashPool[recycle] = CreateCrashEntry();
            return recycle;
        }

        static CrashEntry CreateCrashEntry()
        {
            var rootGo = new GameObject("FX_Crash_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            var bounceGo = new GameObject("SparkBouncePlane");
            bounceGo.transform.SetParent(rootGo.transform, false);
            bounceGo.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            bounceGo.transform.localRotation = Quaternion.identity;

            // 1. Stretched sparks.
            var sparksPs = CreatePooledPS("Sparks", rootGo.transform);
            var spMain = sparksPs.main;
            spMain.loop = false;
            spMain.duration = 0.50f;
            spMain.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.40f);
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.0f);
            spMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            spMain.gravityModifier = 2.6f;
            spMain.simulationSpace = ParticleSystemSimulationSpace.World;
            spMain.playOnAwake = false;
            spMain.maxParticles = 30;

            var spColl = sparksPs.collision;
            spColl.enabled = false;
            spColl.type = ParticleSystemCollisionType.Planes;
            spColl.AddPlane(bounceGo.transform);
            spColl.bounce = new ParticleSystem.MinMaxCurve(0.45f, 0.65f);
            spColl.dampen = new ParticleSystem.MinMaxCurve(0.25f);
            spColl.lifetimeLoss = new ParticleSystem.MinMaxCurve(0.25f);
            spColl.radiusScale = 0.1f;

            var spEm = sparksPs.emission;
            spEm.enabled = true;
            spEm.rateOverTime = 0f;

            var spShape = sparksPs.shape;
            spShape.enabled = true;
            spShape.shapeType = ParticleSystemShapeType.Sphere;
            spShape.radius = 0.25f;

            var spSize = sparksPs.sizeOverLifetime;
            spSize.enabled = true;
            spSize.size = new ParticleSystem.MinMaxCurve(1f, _curveSparkTaper);

            var spCol = sparksPs.colorOverLifetime;
            spCol.enabled = true;
            spCol.color = new ParticleSystem.MinMaxGradient(_gradSparkFade);

            var spRend = sparksPs.GetComponent<ParticleSystemRenderer>();
            spRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak);
            spRend.renderMode = ParticleSystemRenderMode.Stretch;
            spRend.cameraVelocityScale = 0f;
            spRend.velocityScale = 0.08f;
            spRend.lengthScale = 2.4f;
            spRend.maxParticleSize = 0.12f;
            spRend.shadowCastingMode = ShadowCastingMode.Off;
            spRend.receiveShadows = false;

            // 2. Small debris smoke puff.
            var smokePs = CreatePooledPS("Smoke", rootGo.transform);
            var smMain = smokePs.main;
            smMain.loop = false;
            smMain.duration = 0.60f;
            smMain.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.52f);
            smMain.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            smMain.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.72f);
            smMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            smMain.gravityModifier = 0.25f;
            smMain.simulationSpace = ParticleSystemSimulationSpace.World;
            smMain.playOnAwake = false;
            smMain.maxParticles = 16;

            var smEm = smokePs.emission;
            smEm.enabled = true;
            smEm.rateOverTime = 0f;

            var smShape = smokePs.shape;
            smShape.enabled = true;
            smShape.shapeType = ParticleSystemShapeType.Sphere;
            smShape.radius = 0.28f;

            var smSize = smokePs.sizeOverLifetime;
            smSize.enabled = true;
            smSize.size = new ParticleSystem.MinMaxCurve(1f, _curveGrowFade);

            var smCol = smokePs.colorOverLifetime;
            smCol.enabled = true;
            smCol.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);

            var smRot = smokePs.rotationOverLifetime;
            smRot.enabled = true;
            smRot.z = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);

            var smDrag = smokePs.limitVelocityOverLifetime;
            smDrag.enabled = true;
            smDrag.drag = 2.6f;
            smDrag.multiplyDragByParticleSize = false;
            smDrag.multiplyDragByParticleVelocity = false;

            var smRend = smokePs.GetComponent<ParticleSystemRenderer>();
            smRend.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
            smRend.renderMode = ParticleSystemRenderMode.Billboard;
            smRend.maxParticleSize = 0.15f;
            smRend.shadowCastingMode = ShadowCastingMode.Off;
            smRend.receiveShadows = false;

            // 3. Small flying debris droplets/chips.
            var debrisPs = CreatePooledPS("Debris", rootGo.transform);
            var dbMain = debrisPs.main;
            dbMain.loop = false;
            dbMain.duration = 0.55f;
            dbMain.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.45f);
            dbMain.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.0f);
            dbMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            dbMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            dbMain.gravityModifier = 2.8f;
            dbMain.simulationSpace = ParticleSystemSimulationSpace.World;
            dbMain.playOnAwake = false;
            dbMain.maxParticles = 12;

            var dbEm = debrisPs.emission;
            dbEm.enabled = true;
            dbEm.rateOverTime = 0f;

            var dbShape = debrisPs.shape;
            dbShape.enabled = true;
            dbShape.shapeType = ParticleSystemShapeType.Sphere;
            dbShape.radius = 0.22f;

            var dbSize = debrisPs.sizeOverLifetime;
            dbSize.enabled = true;
            dbSize.size = new ParticleSystem.MinMaxCurve(1f, _curveSparkTaper);

            var dbCol = debrisPs.colorOverLifetime;
            dbCol.enabled = true;
            dbCol.color = new ParticleSystem.MinMaxGradient(_gradLinearFade);

            var dbRot = debrisPs.rotationOverLifetime;
            dbRot.enabled = true;
            dbRot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var dbRend = debrisPs.GetComponent<ParticleSystemRenderer>();
            dbRend.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.Droplet);
            dbRend.renderMode = ParticleSystemRenderMode.Billboard;
            dbRend.maxParticleSize = 0.12f;
            dbRend.shadowCastingMode = ShadowCastingMode.Off;
            dbRend.receiveShadows = false;

            return new CrashEntry
            {
                Root = rootGo.transform,
                Sparks = sparksPs,
                Smoke = smokePs,
                Debris = debrisPs,
                BouncePlane = bounceGo.transform,
                IsReal = false
            };
        }

        static ParticleSystem CreatePooledPS(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        /// <summary>Two-tone confetti shower used on the podium.</summary>
        public static ParticleSystem Confetti(Vector3 position, Color a, Color b, float duration = 6f)
        {
            EnsureCurves();

            bool light = IsClassic;
            bool best = IsBest;
            var ps = Create("FX_Confetti", null, Vector3.zero, a, 0.42f, 8.5f, 3.2f, light ? 40f : (best ? 95f : 65f), true, 0.85f);
            ps.transform.position = position + Vector3.up * 9f;

            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.62f);
            main.duration = duration;
            main.loop = false;
            main.maxParticles = light ? 110 : (best ? 320 : 200);
            main.stopAction = ParticleSystemStopAction.Destroy;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 42f;
            shape.radius = 6f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = false;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.drag = 0.65f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.LeafFlake, Color.white, 0, true);
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = QuadMesh();

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = true;
            rotation.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
            rotation.y = new ParticleSystem.MinMaxCurve(-5f, 5f);
            rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            ps.Play();
            Object.Destroy(ps.gameObject, duration + 6f);
            return ps;
        }

        static int _airFrame = -1;
        static Color _air = Color.white;

        /// <summary>
        /// How bright the air is right now (white in daylight, dark blue-grey in the night city). Spray, dust and
        /// smoke are drawn without lighting, so the real look multiplies their colour by this.
        /// </summary>
        public static Color RealAir()
        {
            if (_airFrame == Time.frameCount) return _air;
            _airFrame = Time.frameCount;
            Light sun = RenderSettings.sun;
            Color s = sun != null ? sun.color * (sun.intensity * 0.42f) : new Color(0.7f, 0.7f, 0.7f);
            Color a = RenderSettings.ambientSkyColor * 0.55f;
            // Spray, dust and smoke take the brightness of the air and only a little of its colour.
            Color c = s + a;
            float g = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
            c = Color.Lerp(new Color(g, g, g), c, 0.38f);
            _air = new Color(Mathf.Clamp(c.r, 0.12f, 1f), Mathf.Clamp(c.g, 0.12f, 1f), Mathf.Clamp(c.b, 0.12f, 1f), 1f);
            return _air;
        }

        /// <summary>Colour of loose smoke, dust and snow in the light of the place. Real look only.</summary>
        public static Color InRealAir(Color c)
        {
            Color a = RealAir();
            return new Color(c.r * a.r, c.g * a.g, c.b * a.b, c.a);
        }

        /// <summary>
        /// How dense loose smoke may be here. Over the dark, sunlit ground of the volcano the same cloud would stand
        /// out as hard bright balls, so there it is thinner. Real look only.
        /// </summary>
        public static float RealThin
        {
            get { return WorldLook.CurrentTheme == TrackTheme.Volcano ? 0.45f : 1f; }
        }

        /// <summary>Continuous exhaust puff attached behind a car.</summary>
        public static ParticleSystem Exhaust(Transform parent, Vector3 localPos)
        {
            EnsureCurves();

            bool light = IsClassic;
            bool best = IsBest;
            bool real = !light && RealLook.Active;
            var ps = CreatePooledPS("FX_Exhaust", parent);
            ps.transform.localPosition = localPos;

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.26f, light ? 0.38f : (best ? 0.52f : 0.44f));
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
            main.startSize = real
                ? new ParticleSystem.MinMaxCurve(0.28f, 0.46f)
                : new ParticleSystem.MinMaxCurve(0.15f, 0.24f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Color exhaustAir = real ? RealAir() : Color.white;
            main.startColor = real
                ? new ParticleSystem.MinMaxGradient(
                    new Color(0.76f, 0.75f, 0.72f, 0.08f) * exhaustAir,
                    new Color(0.84f, 0.83f, 0.80f, 0.14f) * exhaustAir)
                : new ParticleSystem.MinMaxGradient(
                    new Color(0.68f, 0.68f, 0.72f, 0.13f),
                    new Color(0.80f, 0.80f, 0.84f, 0.22f));
            main.gravityModifier = real ? -0.06f : 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = light ? 8 : (best ? 24 : 14);

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = light ? 4f : (best ? 11f : 7f);

            // Aim exhaust puffs backward (-Z) and slightly downward so they stay low near the tailpipe.
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(8f, 180f, 0f);

            var inherit = ps.inheritVelocity;
            inherit.enabled = true;
            inherit.mode = ParticleSystemInheritVelocityMode.Initial;
            inherit.curveMultiplier = 0.10f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, real ? _curveRealPuffGrow : _curveExhaustGrow);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(real ? _gradRealPuffSoft : _gradSoftFade);

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = real
                ? new ParticleSystem.MinMaxCurve(-0.5f, 0.5f)
                : new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.drag = 2.6f;
            limitVel.multiplyDragByParticleSize = false;
            limitVel.multiplyDragByParticleVelocity = false;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (real)
            {
                ConfigureRealPuffsSheet(ps, 0, 7);
                renderer.sharedMaterial = MatFactory.Puffs(Color.white);
            }
            else
            {
                renderer.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
            }
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.maxParticleSize = 0.12f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return ps;
        }

        /// <summary>Boost flame cone attached behind a car; call Play/Stop to toggle it.</summary>
        public static ParticleSystem Flames(Transform parent, Vector3 localPos, Color color)
        {
            EnsureCurves();

            bool light = IsClassic;
            bool best = IsBest;

            // Real look: slim blue-white exhaust jet flame with orange tip (stretched SparkStreak, 0.5..1.2 m)
            // plus thin heat-haze-like smoke from RealPuffs tiles 0..7. Zero round blue balls.
            if (!light && RealLook.Active)
            {
                bool warmRocket = color.r > color.b + 0.20f;
                var jet = CreatePooledPS("FX_Flames", parent);
                jet.transform.localPosition = localPos;

                var jMain = jet.main;
                jMain.loop = true;
                jMain.duration = 2f;
                jMain.startLifetime = new ParticleSystem.MinMaxCurve(0.065f, 0.115f);
                jMain.startSpeed = new ParticleSystem.MinMaxCurve(9.5f, 14.5f);
                jMain.startSize = new ParticleSystem.MinMaxCurve(0.13f, 0.22f);
                jMain.startColor = Color.white;
                jMain.gravityModifier = 0f;
                jMain.simulationSpace = ParticleSystemSimulationSpace.World;
                jMain.playOnAwake = false;
                jMain.maxParticles = best ? 44 : 26;

                var jEm = jet.emission;
                jEm.enabled = true;
                jEm.rateOverTime = best ? 48f : 28f;

                var jShape = jet.shape;
                jShape.enabled = true;
                jShape.shapeType = ParticleSystemShapeType.Cone;
                jShape.angle = 3.5f;
                jShape.radius = 0.045f;

                var jInherit = jet.inheritVelocity;
                jInherit.enabled = true;
                jInherit.mode = ParticleSystemInheritVelocityMode.Initial;
                jInherit.curveMultiplier = 0.25f;

                if (warmRocket)
                {
                    // The rocket flies faster than its fire: kept at the nozzle, the streaks join into one tongue.
                    jMain.simulationSpace = ParticleSystemSimulationSpace.Local;
                    jMain.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.34f);
                    jEm.rateOverTime = best ? 150f : 90f;
                    jInherit.enabled = false;
                }

                var jSize = jet.sizeOverLifetime;
                jSize.enabled = true;
                jSize.size = new ParticleSystem.MinMaxCurve(1f, _curveSparkTaper);

                var jCol = jet.colorOverLifetime;
                jCol.enabled = true;
                jCol.color = new ParticleSystem.MinMaxGradient(warmRocket ? _gradRealJetWarm : _gradRealJetBlue);

                var jRend = jet.GetComponent<ParticleSystemRenderer>();
                jRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 6);
                jRend.renderMode = ParticleSystemRenderMode.Stretch;
                jRend.cameraVelocityScale = 0f;
                jRend.velocityScale = 0.055f;
                jRend.lengthScale = 2.6f;
                jRend.maxParticleSize = 0.12f;
                jRend.shadowCastingMode = ShadowCastingMode.Off;
                jRend.receiveShadows = false;

                // The rocket lays its own trail of smoke.
                if (warmRocket) return jet;

                // Thin heat-haze exhaust smoke trailing the jet (RealPuffs tiles 0..7, alpha 0.08..0.13).
                var haze = CreatePooledPS("FX_Flames_HeatHaze", jet.transform);
                haze.transform.localPosition = new Vector3(0f, 0f, 0.22f);
                haze.transform.localRotation = Quaternion.identity;

                var hMain = haze.main;
                hMain.loop = true;
                hMain.duration = 2f;
                hMain.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
                hMain.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 5.2f);
                hMain.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
                hMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                hMain.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.84f, 0.84f, 0.86f, 0.08f),
                    new Color(0.92f, 0.90f, 0.88f, 0.13f));
                hMain.gravityModifier = -0.10f;
                hMain.simulationSpace = ParticleSystemSimulationSpace.World;
                hMain.playOnAwake = false;
                hMain.maxParticles = best ? 24 : 14;

                var hEm = haze.emission;
                hEm.enabled = true;
                hEm.rateOverTime = best ? 22f : 13f;

                var hShape = haze.shape;
                hShape.enabled = true;
                hShape.shapeType = ParticleSystemShapeType.Cone;
                hShape.angle = 8f;
                hShape.radius = 0.06f;

                var hInherit = haze.inheritVelocity;
                hInherit.enabled = true;
                hInherit.mode = ParticleSystemInheritVelocityMode.Initial;
                hInherit.curveMultiplier = 0.15f;

                var hSize = haze.sizeOverLifetime;
                hSize.enabled = true;
                hSize.size = new ParticleSystem.MinMaxCurve(1f, _curveRealPuffGrow);

                var hCol = haze.colorOverLifetime;
                hCol.enabled = true;
                hCol.color = new ParticleSystem.MinMaxGradient(_gradRealPuffSoft);

                var hRot = haze.rotationOverLifetime;
                hRot.enabled = true;
                hRot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

                var hDrag = haze.limitVelocityOverLifetime;
                hDrag.enabled = true;
                hDrag.drag = 3.2f;
                hDrag.multiplyDragByParticleSize = false;
                hDrag.multiplyDragByParticleVelocity = false;

                ConfigureRealPuffsSheet(haze, 0, 7);
                var hRend = haze.GetComponent<ParticleSystemRenderer>();
                hRend.sharedMaterial = MatFactory.Puffs(Color.white, false, 1);
                hRend.renderMode = ParticleSystemRenderMode.Billboard;
                hRend.alignment = ParticleSystemRenderSpace.View;
                hRend.maxParticleSize = 0.14f;
                hRend.shadowCastingMode = ShadowCastingMode.Off;
                hRend.receiveShadows = false;

                return jet;
            }

            // Outer soft additive glow plume.
            var outer = CreatePooledPS("FX_Flames", parent);
            outer.transform.localPosition = localPos;

            var oMain = outer.main;
            oMain.loop = true;
            oMain.duration = 2f;
            oMain.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            oMain.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 8.8f);
            oMain.startSize = new ParticleSystem.MinMaxCurve(0.48f, 0.82f);
            oMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Color outerStart = new Color(color.r, color.g, color.b, 0.72f);
            Color outerWarm = Palette.Lighter(outerStart, 0.20f);
            outerWarm.a = 0.78f;
            oMain.startColor = new ParticleSystem.MinMaxGradient(outerStart, outerWarm);
            oMain.gravityModifier = 0.12f;
            oMain.simulationSpace = ParticleSystemSimulationSpace.World;
            oMain.playOnAwake = false;
            oMain.maxParticles = light ? 18 : (best ? 64 : 36);

            var oEm = outer.emission;
            oEm.enabled = true;
            oEm.rateOverTime = light ? 20f : (best ? 52f : 32f);

            var oShape = outer.shape;
            oShape.enabled = true;
            oShape.shapeType = ParticleSystemShapeType.Cone;
            oShape.angle = 10f;
            oShape.radius = 0.16f;

            var oInherit = outer.inheritVelocity;
            oInherit.enabled = true;
            oInherit.mode = ParticleSystemInheritVelocityMode.Initial;
            oInherit.curveMultiplier = 0.12f;

            var oSize = outer.sizeOverLifetime;
            oSize.enabled = true;
            oSize.size = new ParticleSystem.MinMaxCurve(1f, _curveGrowFade);

            var oGrad = new Gradient();
            oGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Palette.Darker(color, 0.25f), 0.75f),
                    new GradientColorKey(Palette.Darker(color, 0.50f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0.65f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            var oCol = outer.colorOverLifetime;
            oCol.enabled = true;
            oCol.color = new ParticleSystem.MinMaxGradient(oGrad);

            var oRot = outer.rotationOverLifetime;
            oRot.enabled = true;
            oRot.z = new ParticleSystem.MinMaxCurve(-3.0f, 3.0f);

            var oRend = outer.GetComponent<ParticleSystemRenderer>();
            oRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SoftPuff);
            oRend.renderMode = ParticleSystemRenderMode.Billboard;
            oRend.maxParticleSize = 0.15f;
            oRend.shadowCastingMode = ShadowCastingMode.Off;
            oRend.receiveShadows = false;

            // Light tier keeps a single soft round boost plume (skips the extra inner core emitter).
            if (light) return outer;

            // Inner white-hot stretched core (child PS automatically plays/stops with parent).
            var core = CreatePooledPS("FX_Flames_Core", outer.transform);
            core.transform.localPosition = Vector3.zero;
            core.transform.localRotation = Quaternion.identity;

            var cMain = core.main;
            cMain.loop = true;
            cMain.duration = 2f;
            cMain.startLifetime = new ParticleSystem.MinMaxCurve(0.11f, 0.19f);
            cMain.startSpeed = new ParticleSystem.MinMaxCurve(8.5f, 12.5f);
            cMain.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.46f);
            Color hotWhite = Color.Lerp(color, Color.white, 0.80f);
            hotWhite.a = 0.96f;
            cMain.startColor = hotWhite;
            cMain.gravityModifier = 0f;
            cMain.simulationSpace = ParticleSystemSimulationSpace.World;
            cMain.playOnAwake = false;
            cMain.maxParticles = best ? 48 : 28;

            var cEm = core.emission;
            cEm.enabled = true;
            cEm.rateOverTime = best ? 46f : 26f;

            var cShape = core.shape;
            cShape.enabled = true;
            cShape.shapeType = ParticleSystemShapeType.Cone;
            cShape.angle = 4f;
            cShape.radius = 0.07f;

            var cInherit = core.inheritVelocity;
            cInherit.enabled = true;
            cInherit.mode = ParticleSystemInheritVelocityMode.Initial;
            cInherit.curveMultiplier = 0.15f;

            var cSize = core.sizeOverLifetime;
            cSize.enabled = true;
            cSize.size = new ParticleSystem.MinMaxCurve(1f, _curveSparkTaper);

            var cCol = core.colorOverLifetime;
            cCol.enabled = true;
            cCol.color = new ParticleSystem.MinMaxGradient(_gradLinearFade);

            var cRend = core.GetComponent<ParticleSystemRenderer>();
            cRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 6);
            cRend.renderMode = ParticleSystemRenderMode.Stretch;
            cRend.cameraVelocityScale = 0f;
            cRend.velocityScale = 0.05f;
            cRend.lengthScale = 2.0f;
            cRend.maxParticleSize = 0.12f;
            cRend.shadowCastingMode = ShadowCastingMode.Off;
            cRend.receiveShadows = false;

            return outer;
        }

        /// <summary>Drift sparks behind the rear wheels: stretched additive streaks with gravity.</summary>
        public static ParticleSystem Sparks(Transform parent, Vector3 localPos, Color color)
        {
            EnsureCurves();

            bool light = IsClassic;
            bool best = IsBest;
            bool real = !light && RealLook.Active;
            var ps = CreatePooledPS("FX_Sparks", parent);
            ps.transform.localPosition = localPos;

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = real
                ? new ParticleSystem.MinMaxCurve(0.20f, 0.42f)
                : new ParticleSystem.MinMaxCurve(0.16f, light ? 0.30f : 0.38f);
            main.startSpeed = real
                ? new ParticleSystem.MinMaxCurve(4.2f, 8.2f)
                : new ParticleSystem.MinMaxCurve(3.5f, 7.0f);
            main.startSize = real
                ? new ParticleSystem.MinMaxCurve(0.045f, 0.095f)
                : new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Lighter(color, real ? 0.70f : 0.55f), color);
            main.gravityModifier = real ? 3.2f : 3.0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = light ? 16 : (best ? 56 : 30);

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = light ? 16f : (best ? 52f : 30f);

            // Shoot backward (-Z) at a low arc so drift sparks fall quickly to the road instead of floating up.
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = real ? 14f : 18f;
            shape.radius = real ? 0.08f : 0.12f;
            shape.rotation = new Vector3(-14f, 180f, 0f);

            var inherit = ps.inheritVelocity;
            inherit.enabled = true;
            inherit.mode = ParticleSystemInheritVelocityMode.Initial;
            inherit.curveMultiplier = 0.12f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, _curveSparkTaper);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(_gradSparkFade);

            if (real)
            {
                // Local ground bounce plane so sparks skip along the road without physics raycasts.
                var bounceGo = new GameObject("SparkBouncePlane");
                bounceGo.transform.SetParent(ps.transform, false);
                bounceGo.transform.localPosition = new Vector3(0f, -localPos.y + 0.02f, 0f);
                bounceGo.transform.localRotation = Quaternion.identity;

                var coll = ps.collision;
                coll.enabled = true;
                coll.type = ParticleSystemCollisionType.Planes;
                coll.AddPlane(bounceGo.transform);
                coll.bounce = new ParticleSystem.MinMaxCurve(0.45f, 0.65f);
                coll.dampen = new ParticleSystem.MinMaxCurve(0.22f);
                coll.lifetimeLoss = new ParticleSystem.MinMaxCurve(0.28f);
                coll.radiusScale = 0.1f;
            }

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak);
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.cameraVelocityScale = 0f;
            renderer.velocityScale = real ? 0.045f : 0.08f;
            renderer.lengthScale = real ? 1.85f : 2.2f;
            renderer.maxParticleSize = real ? 0.07f : 0.12f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return ps;
        }

        internal static Mesh QuadMesh()
        {
            if (_quad != null) return _quad;
            _quad = new Mesh { name = "FX_Quad" };
            _quad.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f), new Vector3(0.5f,  0.5f, 0f)
            };
            _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            _quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            _quad.RecalculateNormals();
            return _quad;
        }

        internal static Mesh HorizontalQuadMesh()
        {
            if (_horizontalQuad != null) return _horizontalQuad;
            _horizontalQuad = new Mesh { name = "FX_HorizontalQuad" };
            _horizontalQuad.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f, -0.5f),
                new Vector3( 0.5f, 0f,  0.5f)
            };
            _horizontalQuad.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            _horizontalQuad.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f)
            };
            _horizontalQuad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            return _horizontalQuad;
        }
    }
}
