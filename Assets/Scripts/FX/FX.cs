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

        struct LandingEntry
        {
            public Transform Root;
            public ParticleSystem Ring;
            public ParticleSystem Puffs;
        }

        struct CrashEntry
        {
            public Transform Root;
            public ParticleSystem Sparks;
            public ParticleSystem Smoke;
            public ParticleSystem Debris;
        }

        static Transform _poolRoot;
        static readonly ParticleSystem[] _burstPool = new ParticleSystem[BurstPoolSize];
        static int _burstCursor;

        static readonly LandingEntry[] _landingPool = new LandingEntry[LandingPoolSize];
        static int _landingCursor;

        static readonly CrashEntry[] _crashPool = new CrashEntry[CrashPoolSize];
        static int _crashCursor;

        static readonly ParticleSystem.Burst[] _singleBurst = new ParticleSystem.Burst[1];

        static Mesh _quad;
        static Mesh _horizontalQuad;

        static AnimationCurve _curveLinearDown;
        static AnimationCurve _curveGrowFade;
        static AnimationCurve _curveGrowSoft;
        static AnimationCurve _curveExhaustGrow;
        static AnimationCurve _curveRingExpand;
        static AnimationCurve _curveSparkTaper;

        static Gradient _gradLinearFade;
        static Gradient _gradSoftFade;
        static Gradient _gradRingFade;
        static Gradient _gradSparkFade;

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

            if (IsClassic)
            {
                ConfigureClassicSystem(ps, color, startSize, startSpeed, lifetime, rate, loop, gravity);
                return ps;
            }

            ConfigureSoftSystem(ps, color, startSize, startSpeed, lifetime, rate, loop, gravity);
            return ps;
        }

        static void ConfigureClassicSystem(ParticleSystem ps, Color color, float startSize, float startSpeed,
                                           float lifetime, float rate, bool loop, float gravity)
        {
            var main = ps.main;
            main.loop = loop;
            main.duration = loop ? 2f : Mathf.Max(0.25f, lifetime);
            main.startLifetime = lifetime;
            main.startSpeed = startSpeed;
            main.startSize = startSize;
            main.startRotation3D = false;
            main.startRotation = 0f;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = 400;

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
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, _curveLinearDown);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(_gradLinearFade);

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = false;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = false;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MatFactory.Particle(color);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static void ConfigureSoftSystem(ParticleSystem ps, Color color, float startSize, float startSpeed,
                                        float lifetime, float rate, bool loop, float gravity)
        {
            float safeSize = Mathf.Max(0.02f, startSize);
            float safeLife = Mathf.Max(0.05f, lifetime);

            var main = ps.main;
            main.loop = loop;
            main.duration = loop ? 2f : Mathf.Max(0.25f, safeLife);
            main.startLifetime = new ParticleSystem.MinMaxCurve(safeLife * 0.78f, safeLife * 1.18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.65f, startSpeed * 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(safeSize * 1.05f, safeSize * 1.50f);
            main.startRotation3D = false;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = MakeColorVariation(color, 0.14f, 0.18f, 0.90f);
            main.gravityModifier = gravity <= 0f ? 0.35f : gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = IsBest ? 120 : 64;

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
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, _curveGrowFade);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = gravity < 0.5f;
            limitVel.drag = 1.8f;
            limitVel.multiplyDragByParticleSize = false;
            limitVel.multiplyDragByParticleVelocity = false;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.maxParticleSize = 0.15f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Fire-and-forget pooled burst that cleans itself up without per-call GameObjects.</summary>
        public static ParticleSystem Burst(Vector3 position, Color color, int count,
                                           float speed, float size, float lifetime, float gravity = 0f)
        {
            EnsureCurves();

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

            if (IsClassic)
            {
                ConfigureClassicSystem(ps, color, size, speed, safeLife, 0f, false, gravity);
                var mainC = ps.main;
                mainC.stopAction = ParticleSystemStopAction.None;
                mainC.duration = safeLife + 0.1f;

                var emC = ps.emission;
                emC.enabled = true;
                emC.rateOverTime = 0f;
                _singleBurst[0] = new ParticleSystem.Burst(0f, (short)Mathf.Min(safeCount, 400));
                emC.SetBursts(_singleBurst);
                ps.Play();
                return ps;
            }

            ConfigureSoftSystem(ps, color, size, speed, safeLife, 0f, false, gravity);
            bool best = IsBest;
            int tieredCount = best
                ? Mathf.Clamp(Mathf.RoundToInt(safeCount * 1.3f), 1, 48)
                : Mathf.Clamp(safeCount, 1, 28);

            var main = ps.main;
            main.stopAction = ParticleSystemStopAction.None;
            main.duration = safeLife * 1.25f + 0.1f;
            main.maxParticles = best ? 52 : 32;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)tieredCount);
            emission.SetBursts(_singleBurst);

            ps.Play();
            return ps;
        }

        static ParticleSystem AcquireBurstSlot()
        {
            for (int n = 0; n < _burstPool.Length; n++)
            {
                int idx = (_burstCursor + n) % _burstPool.Length;
                var candidate = _burstPool[idx];
                if (candidate == null)
                {
                    candidate = CreatePooledPS("FX_Burst_Pooled", EnsurePoolRoot());
                    _burstPool[idx] = candidate;
                    _burstCursor = (idx + 1) % _burstPool.Length;
                    return candidate;
                }
                if (!candidate.IsAlive(true))
                {
                    _burstCursor = (idx + 1) % _burstPool.Length;
                    return candidate;
                }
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
                Burst(position, dustColor, 18, 4f, 0.6f, 0.5f);
                return;
            }

            EnsureCurves();
            LandingEntry entry = AcquireLandingSlot();
            Vector3 safeNormal = normal.sqrMagnitude > 0.01f ? normal.normalized : Vector3.up;

            entry.Root.position = position + safeNormal * 0.07f;
            entry.Root.rotation = Quaternion.FromToRotation(Vector3.up, safeNormal);
            entry.Root.localScale = Vector3.one;

            entry.Ring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Puffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            bool best = IsBest;

            // Ground-hugging expanding ring.
            var ringMain = entry.Ring.main;
            Color ringCol = Palette.Lighter(dustColor, 0.12f);
            ringCol.a = 0.82f;
            ringMain.startColor = ringCol;
            ringMain.startSize = best ? 5.2f : 4.4f;
            ringMain.startLifetime = best ? 0.48f : 0.40f;

            var ringEm = entry.Ring.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, 1);
            ringEm.SetBursts(_singleBurst);

            // Outward-rolling soft dust puffs hugging the ground plane.
            var puffMain = entry.Puffs.main;
            puffMain.startColor = MakeColorVariation(dustColor, 0.16f, 0.16f, 0.70f);
            puffMain.startLifetime = new ParticleSystem.MinMaxCurve(0.50f, best ? 0.72f : 0.60f);
            puffMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, best ? 4.2f : 3.4f);
            puffMain.startSize = new ParticleSystem.MinMaxCurve(0.42f, best ? 0.78f : 0.66f);
            puffMain.maxParticles = best ? 24 : 14;

            var puffEm = entry.Puffs.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(best ? 20 : 12));
            puffEm.SetBursts(_singleBurst);

            entry.Ring.Play();
            entry.Puffs.Play();
        }

        static LandingEntry AcquireLandingSlot()
        {
            for (int n = 0; n < _landingPool.Length; n++)
            {
                int idx = (_landingCursor + n) % _landingPool.Length;
                if (_landingPool[idx].Root == null || _landingPool[idx].Ring == null || _landingPool[idx].Puffs == null)
                {
                    _landingPool[idx] = CreateLandingEntry();
                    _landingCursor = (idx + 1) % _landingPool.Length;
                    return _landingPool[idx];
                }
                if (!_landingPool[idx].Ring.IsAlive(true) && !_landingPool[idx].Puffs.IsAlive(true))
                {
                    _landingCursor = (idx + 1) % _landingPool.Length;
                    return _landingPool[idx];
                }
            }

            int recycle = _landingCursor;
            _landingCursor = (_landingCursor + 1) % _landingPool.Length;
            if (_landingPool[recycle].Root == null)
                _landingPool[recycle] = CreateLandingEntry();
            return _landingPool[recycle];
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
                Burst(position, sparkColor, 16, 5f, 0.5f, 0.4f);
                return;
            }

            EnsureCurves();
            CrashEntry entry = AcquireCrashSlot();
            float s = Mathf.Clamp(strength, 0.2f, 1f);
            bool best = IsBest;

            entry.Root.position = position;
            entry.Root.rotation = Quaternion.identity;
            entry.Root.localScale = Vector3.one;

            entry.Sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            entry.Debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // 1. Stretched arcing sparks.
            var spMain = entry.Sparks.main;
            spMain.startColor = new ParticleSystem.MinMaxGradient(Palette.Lighter(sparkColor, 0.55f), sparkColor);
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f + s * 2.5f, 7.5f + s * 4.5f);
            spMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f + s * 0.08f);
            spMain.maxParticles = best ? 30 : 18;
            int sparkCount = Mathf.RoundToInt(Mathf.Lerp(best ? 12f : 8f, best ? 26f : 16f, s));
            var spEm = entry.Sparks.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)sparkCount);
            spEm.SetBursts(_singleBurst);

            // 2. Small smoky debris puff.
            var smMain = entry.Smoke.main;
            smMain.startColor = MakeColorVariation(debrisColor, 0.18f, 0.16f, 0.65f);
            smMain.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.60f + s * 0.24f);
            smMain.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.0f + s * 1.2f);
            smMain.maxParticles = best ? 16 : 10;
            int smokeCount = Mathf.RoundToInt(Mathf.Lerp(best ? 7f : 5f, best ? 13f : 8f, s));
            var smEm = entry.Smoke.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)smokeCount);
            smEm.SetBursts(_singleBurst);

            // 3. Tumbling grit/debris bits.
            var dbMain = entry.Debris.main;
            dbMain.startColor = MakeColorVariation(Palette.Darker(debrisColor, 0.35f), 0.20f, 0.18f, 0.90f);
            dbMain.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 6.0f + s * 2.5f);
            dbMain.maxParticles = best ? 12 : 6;
            int debrisCount = Mathf.RoundToInt(Mathf.Lerp(best ? 5f : 3f, best ? 10f : 6f, s));
            var dbEm = entry.Debris.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)debrisCount);
            dbEm.SetBursts(_singleBurst);

            entry.Sparks.Play();
            entry.Smoke.Play();
            entry.Debris.Play();
        }

        static CrashEntry AcquireCrashSlot()
        {
            for (int n = 0; n < _crashPool.Length; n++)
            {
                int idx = (_crashCursor + n) % _crashPool.Length;
                if (_crashPool[idx].Root == null || _crashPool[idx].Sparks == null
                    || _crashPool[idx].Smoke == null || _crashPool[idx].Debris == null)
                {
                    _crashPool[idx] = CreateCrashEntry();
                    _crashCursor = (idx + 1) % _crashPool.Length;
                    return _crashPool[idx];
                }
                if (!_crashPool[idx].Sparks.IsAlive(true) && !_crashPool[idx].Smoke.IsAlive(true)
                    && !_crashPool[idx].Debris.IsAlive(true))
                {
                    _crashCursor = (idx + 1) % _crashPool.Length;
                    return _crashPool[idx];
                }
            }

            int recycle = _crashCursor;
            _crashCursor = (_crashCursor + 1) % _crashPool.Length;
            if (_crashPool[recycle].Root == null)
                _crashPool[recycle] = CreateCrashEntry();
            return _crashPool[recycle];
        }

        static CrashEntry CreateCrashEntry()
        {
            var rootGo = new GameObject("FX_Crash_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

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
                Debris = debrisPs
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

            if (IsClassic)
            {
                var psC = Create("FX_Confetti", null, Vector3.zero, a, 0.45f, 9f, 3.4f, 90f, true, 0.9f);
                psC.transform.position = position + Vector3.up * 9f;

                var mainC = psC.main;
                mainC.startColor = new ParticleSystem.MinMaxGradient(a, b);
                mainC.duration = duration;
                mainC.loop = false;
                mainC.stopAction = ParticleSystemStopAction.Destroy;

                var shapeC = psC.shape;
                shapeC.shapeType = ParticleSystemShapeType.Cone;
                shapeC.angle = 42f;
                shapeC.radius = 6f;

                var rendC = psC.GetComponent<ParticleSystemRenderer>();
                rendC.renderMode = ParticleSystemRenderMode.Mesh;
                rendC.mesh = QuadMesh();

                var rotC = psC.rotationOverLifetime;
                rotC.enabled = true;
                rotC.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

                psC.Play();
                Object.Destroy(psC.gameObject, duration + 6f);
                return psC;
            }

            bool best = IsBest;
            var ps = Create("FX_Confetti", null, Vector3.zero, a, 0.42f, 8.5f, 3.2f, best ? 95f : 65f, true, 0.85f);
            ps.transform.position = position + Vector3.up * 9f;

            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.62f);
            main.duration = duration;
            main.loop = false;
            main.maxParticles = best ? 320 : 200;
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

        /// <summary>Continuous exhaust puff attached behind a car.</summary>
        public static ParticleSystem Exhaust(Transform parent, Vector3 localPos)
        {
            EnsureCurves();

            if (IsClassic)
            {
                var psC = Create("FX_Exhaust", parent, localPos, new Color(0.85f, 0.85f, 0.9f, 0.6f),
                                 0.35f, 1.6f, 0.7f, 14f, true, -0.05f);
                psC.Play();
                return psC;
            }

            bool best = IsBest;
            var ps = CreatePooledPS("FX_Exhaust", parent);
            ps.transform.localPosition = localPos;

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.26f, best ? 0.52f : 0.44f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.24f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.68f, 0.68f, 0.72f, 0.13f),
                new Color(0.80f, 0.80f, 0.84f, 0.22f));
            main.gravityModifier = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = best ? 24 : 14;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = best ? 11f : 7f;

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
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, _curveExhaustGrow);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            colorOverLife.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.drag = 2.6f;
            limitVel.multiplyDragByParticleSize = false;
            limitVel.multiplyDragByParticleVelocity = false;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MatFactory.ParticleAlpha(FXTextures.SoftPuff);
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

            if (IsClassic)
            {
                var psC = Create("FX_Flames", parent, localPos, color, 0.9f, 7f, 0.45f, 70f, true, -0.4f);
                var shapeC = psC.shape;
                shapeC.shapeType = ParticleSystemShapeType.Cone;
                shapeC.angle = 12f;
                shapeC.radius = 0.25f;
                return psC;
            }

            bool best = IsBest;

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
            oMain.maxParticles = best ? 64 : 36;

            var oEm = outer.emission;
            oEm.enabled = true;
            oEm.rateOverTime = best ? 52f : 32f;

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

            if (IsClassic)
            {
                return Create("FX_Sparks", parent, localPos, color, 0.22f, 5f, 0.5f, 55f, true, 1.6f);
            }

            bool best = IsBest;
            var ps = CreatePooledPS("FX_Sparks", parent);
            ps.transform.localPosition = localPos;

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Lighter(color, 0.55f), color);
            main.gravityModifier = 3.0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = best ? 56 : 30;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = best ? 52f : 30f;

            // Shoot backward (-Z) at a low arc so drift sparks fall quickly to the road instead of floating up.
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.12f;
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

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak);
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.cameraVelocityScale = 0f;
            renderer.velocityScale = 0.08f;
            renderer.lengthScale = 2.2f;
            renderer.maxParticleSize = 0.12f;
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
