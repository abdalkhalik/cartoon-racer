using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Pooled visual effects for Balanced and Best power-ups: sparkle pops, turbo speed lines &
    /// exhaust flashes, multi-layer explosions with fading scorch rings, flat ground shockwaves,
    /// ice shatters, giant grow pops & thuds, ghost afterimages, swirling teleport portals, and
    /// rocket/tornado/frost particle helpers. Zero per-frame allocations; camera fading always on.
    /// </summary>
    public static class PowerUpVFX
    {
        const int SparklePoolSize = 10;
        const int TurboPoolSize = 6;
        const int ExplosionPoolSize = 8;
        const int ShockwavePoolSize = 6;
        const int ShatterPoolSize = 8;
        const int GiantPoolSize = 8;
        const int AfterimagePoolSize = 18;
        const int AfterimageMaxMeshes = 6;
        const int PortalPoolSize = 8;

        static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int PropColor = Shader.PropertyToID("_Color");

        static PowerUpVFXRunner _runner;
        static MaterialPropertyBlock _mpb;
        static readonly ParticleSystem.Burst[] _singleBurst = new ParticleSystem.Burst[1];

        static AnimationCurve _curveQuickOut;
        static AnimationCurve _curvePuffGrow;
        static AnimationCurve _curveTaper;
        static Gradient _gradSoftFade;
        static Gradient _gradSparkleFade;
        static Gradient _gradFireball;
        static Gradient _gradRealFireball;
        static Gradient _gradSparkHot;

        // ---- pool structs -----------------------------------------------------------------

        struct SparkleEntry
        {
            public Transform Root;
            public ParticleSystem Stars;
            public ParticleSystem Puffs;
        }

        struct TurboEntry
        {
            public bool Active;
            public float Age;
            public float Duration;
            public CarController Car;
            public Transform Root;
            public Transform FlashQuad;
            public MeshRenderer FlashRend;
            public ParticleSystem SpeedLines;
            public ParticleSystem ExhaustBurst;
        }

        struct ExplosionEntry
        {
            public bool Active;
            public float Age;
            public float Scale;
            public bool HasScorch;
            public Vector3 Center;
            public Transform Root;
            public Transform FlashQuad;
            public MeshRenderer FlashRend;
            public Transform ScorchQuad;
            public MeshRenderer ScorchRend;
            public ParticleSystem Fireball;
            public ParticleSystem Smoke;
            public ParticleSystem Sparks;
        }

        struct ShockwaveEntry
        {
            public bool Active;
            public float Age;
            public float Duration;
            public float MaxRadius;
            public Vector3 Origin;
            public Transform Root;
            public Transform TorusRing;
            public MeshRenderer TorusRend;
            public Transform GroundRing;
            public MeshRenderer GroundRend;
            public Transform VerticalPulse;
            public MeshRenderer VerticalRend;
            public ParticleSystem DustRing;
            public ParticleSystem Sparks;
        }

        struct ShatterEntry
        {
            public Transform Root;
            public ParticleSystem Shards;
            public ParticleSystem SnowPuffs;
            public ParticleSystem Glints;
        }

        struct GiantEntry
        {
            public bool Active;
            public float Age;
            public float Duration;
            public float MaxScale;
            public Color RingColor;
            public Vector3 Origin;
            public Transform Root;
            public Transform RingQuad;
            public MeshRenderer RingRend;
            public ParticleSystem Puffs;
            public ParticleSystem Sparkles;
        }

        struct AfterimageEntry
        {
            public bool Active;
            public float Age;
            public float Duration;
            public Vector3 Center;
            public Color Tint;
            public Transform Root;
            public Transform[] Slots;
            public MeshFilter[] Filters;
            public MeshRenderer[] Renderers;
            public int UsedCount;
        }

        struct PortalEntry
        {
            public bool Active;
            public float Age;
            public float Duration;
            public Vector3 Center;
            public Color Tint;
            public Transform Root;
            public Transform Hoop;
            public MeshRenderer HoopRend;
            public Transform OuterDisc;
            public MeshRenderer OuterRend;
            public Transform InnerDisc;
            public MeshRenderer InnerRend;
            public ParticleSystem Sparkles;
        }

        static readonly SparkleEntry[] _sparklePool = new SparkleEntry[SparklePoolSize];
        static int _sparkleCursor;

        static readonly TurboEntry[] _turboPool = new TurboEntry[TurboPoolSize];
        static int _turboCursor;

        static readonly ExplosionEntry[] _explosionPool = new ExplosionEntry[ExplosionPoolSize];
        static int _explosionCursor;

        static readonly ShockwaveEntry[] _shockwavePool = new ShockwaveEntry[ShockwavePoolSize];
        static int _shockwaveCursor;

        static readonly ShatterEntry[] _shatterPool = new ShatterEntry[ShatterPoolSize];
        static int _shatterCursor;

        static readonly GiantEntry[] _giantPool = new GiantEntry[GiantPoolSize];
        static int _giantCursor;

        static readonly AfterimageEntry[] _afterimagePool = new AfterimageEntry[AfterimagePoolSize];
        static int _afterimageCursor;

        static readonly PortalEntry[] _portalPool = new PortalEntry[PortalPoolSize];
        static int _portalCursor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _runner = null;
            _mpb = null;
            for (int i = 0; i < _sparklePool.Length; i++) _sparklePool[i] = default(SparkleEntry);
            _sparkleCursor = 0;
            for (int i = 0; i < _turboPool.Length; i++) _turboPool[i] = default(TurboEntry);
            _turboCursor = 0;
            for (int i = 0; i < _explosionPool.Length; i++) _explosionPool[i] = default(ExplosionEntry);
            _explosionCursor = 0;
            for (int i = 0; i < _shockwavePool.Length; i++) _shockwavePool[i] = default(ShockwaveEntry);
            _shockwaveCursor = 0;
            for (int i = 0; i < _shatterPool.Length; i++) _shatterPool[i] = default(ShatterEntry);
            _shatterCursor = 0;
            for (int i = 0; i < _giantPool.Length; i++) _giantPool[i] = default(GiantEntry);
            _giantCursor = 0;
            for (int i = 0; i < _afterimagePool.Length; i++) _afterimagePool[i] = default(AfterimageEntry);
            _afterimageCursor = 0;
            for (int i = 0; i < _portalPool.Length; i++) _portalPool[i] = default(PortalEntry);
            _portalCursor = 0;
        }

        static bool IsBest { get { return LookSettings.Current == LookTier.Best; } }

        static Transform EnsurePoolRoot()
        {
            if (_runner == null)
            {
                var go = new GameObject("CR_PowerUpVFXPool");
                _runner = go.AddComponent<PowerUpVFXRunner>();
            }
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            EnsureCurves();
            return _runner.transform;
        }

        static void EnsureCurves()
        {
            if (_curveQuickOut != null) return;

            _curveQuickOut = new AnimationCurve(
                new Keyframe(0f, 0.35f, 3.2f, 3.2f),
                new Keyframe(0.28f, 1.15f, 0f, 0f),
                new Keyframe(1f, 0.05f, -1.6f, -1.6f));

            _curvePuffGrow = new AnimationCurve(
                new Keyframe(0f, 0.45f, 1.8f, 1.8f),
                new Keyframe(0.45f, 1.15f, 0.6f, 0.6f),
                new Keyframe(1f, 1.48f, 0.2f, 0.2f));

            _curveTaper = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.65f, 0.65f),
                new Keyframe(1f, 0.12f));

            _gradSoftFade = new Gradient();
            _gradSoftFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.90f, 0.12f),
                    new GradientAlphaKey(0.68f, 0.50f),
                    new GradientAlphaKey(0f, 1f)
                });

            _gradSparkleFade = new Gradient();
            _gradSparkleFade.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 0.6f),
                    new GradientColorKey(new Color(0.85f, 0.92f, 1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.10f),
                    new GradientAlphaKey(0.85f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });

            _gradFireball = new Gradient();
            _gradFireball.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.00f, 0.96f, 0.72f), 0f),
                    new GradientColorKey(new Color(1.00f, 0.56f, 0.14f), 0.35f),
                    new GradientColorKey(new Color(0.82f, 0.20f, 0.08f), 0.75f),
                    new GradientColorKey(new Color(0.28f, 0.14f, 0.12f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.85f, 0.42f),
                    new GradientAlphaKey(0.40f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                });

            // Real look: the fire burns out before its puffs drift apart, so no red balls are left over.
            _gradRealFireball = new Gradient();
            _gradRealFireball.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.00f, 0.96f, 0.76f), 0f),
                    new GradientColorKey(new Color(1.00f, 0.58f, 0.18f), 0.22f),
                    new GradientColorKey(new Color(0.86f, 0.30f, 0.08f), 0.50f),
                    new GradientColorKey(new Color(0.40f, 0.14f, 0.06f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.72f, 0.26f),
                    new GradientAlphaKey(0.16f, 0.52f),
                    new GradientAlphaKey(0f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });

            _gradSparkHot = new Gradient();
            _gradSparkHot.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.98f, 0.80f), 0f),
                    new GradientColorKey(new Color(1f, 0.72f, 0.24f), 0.45f),
                    new GradientColorKey(new Color(1f, 0.32f, 0.10f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.85f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
        }

        internal static void SetRendererColor(MeshRenderer mr, Color c)
        {
            if (mr == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _mpb.SetColor(PropBaseColor, c);
            _mpb.SetColor(PropColor, c);
            mr.SetPropertyBlock(_mpb);
        }

        internal static float CameraProximityFade(Vector3 worldPos, float zeroDist, float fullDist)
        {
            Camera cam = Camera.main;
            if (cam == null) return 1f;
            float dist = Vector3.Distance(cam.transform.position, worldPos);
            return Mathf.Clamp01((dist - zeroDist) / Mathf.Max(0.1f, fullDist - zeroDist));
        }

        // =====================================================================================
        //  1. SPARKLE POP (Item Box collect, Shield absorb, Freeze impact, Banana pop, Ghost pop)
        // =====================================================================================

        public static void BoxCollectPop(Vector3 pos, Color tint)
        {
            Color bright = Color.Lerp(tint, new Color(.54f,.88f,1f), .72f);
            PlaySparkleBurst(pos, bright, IsBest ? 14 : 9, 5f, .28f, .24f, false);
        }

        public static void ShieldAbsorbSpark(Vector3 pos)
        {
            PlaySparkleBurst(pos, Palette.Shield, IsBest ? 20 : 14, 7.5f, 0.52f, 0.42f, true);
        }

        public static void FreezeImpact(Vector3 pos)
        {
            PlaySparkleBurst(pos, new Color(0.62f, 0.95f, 1f), IsBest ? 26 : 18, 6.0f, 0.56f, 0.58f, true);
        }

        public static void BananaPop(Vector3 pos)
        {
            PlaySparkleBurst(pos, new Color(1f, 0.88f, 0.22f), IsBest ? 18 : 12, 5.2f, 0.46f, 0.48f, true);
        }

        public static void GhostActivatePop(Vector3 pos)
        {
            PlaySparkleBurst(pos, new Color(0.76f, 0.93f, 1f), IsBest ? 20 : 14, 5.5f, 0.52f, 0.50f, true);
        }

        static void PlaySparkleBurst(Vector3 pos, Color tint, int count, float speed, float size, float life, bool withPuff)
        {
            bool real = RealLook.Active;
            if (real)
            {
                // Real look: a short shower of small warm sparks instead of coloured stars.
                tint = Color.Lerp(tint, new Color(1f, 0.86f, 0.62f), 0.55f);
                size *= 0.62f; life *= 0.85f;
            }
            EnsurePoolRoot();
            int slot = AcquireSparkleSlot();
            SparkleEntry entry = _sparklePool[slot];

            entry.Root.position = pos;
            entry.Root.rotation = Quaternion.identity;

            entry.Stars.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sMain = entry.Stars.main;
            Color lightTint = Color.Lerp(tint, Color.white, 0.55f);
            lightTint.a = 0.95f;
            Color mainTint = new Color(tint.r, tint.g, tint.b, 0.90f);
            sMain.startColor = new ParticleSystem.MinMaxGradient(mainTint, lightTint);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            sMain.startSize = new ParticleSystem.MinMaxCurve(size * 0.65f, size * 1.25f);
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.72f, life);
            var sEm = entry.Stars.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)count);
            sEm.SetBursts(_singleBurst);
            entry.Stars.Play();

            entry.Puffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (withPuff)
            {
                var pMain = entry.Puffs.main;
                Color puffCol = Color.Lerp(tint, Color.white, 0.35f);
                puffCol.a = real ? 0.13f : 0.42f;
                if (real) puffCol = Color.Lerp(puffCol, new Color(0.8f, 0.8f, 0.8f, puffCol.a), 0.6f);
                pMain.startColor = puffCol;
                pMain.startSize = new ParticleSystem.MinMaxCurve(size * 0.9f, size * 1.6f);
                pMain.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.25f, speed * 0.55f);
                pMain.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.55f, life * 0.85f);
                var pEm = entry.Puffs.emission;
                _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 9 : 6));
                pEm.SetBursts(_singleBurst);
                DressPuffs(entry.Puffs, true);
                entry.Puffs.Play();
            }
        }

        static int AcquireSparkleSlot()
        {
            int empty = -1;
            for (int n = 0; n < _sparklePool.Length; n++)
            {
                int idx = (_sparkleCursor + n) % _sparklePool.Length;
                if (_sparklePool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_sparklePool[idx].Stars.IsAlive(true) && !_sparklePool[idx].Puffs.IsAlive(true))
                {
                    _sparkleCursor = (idx + 1) % _sparklePool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _sparklePool[empty] = CreateSparkleEntry();
                _sparkleCursor = (empty + 1) % _sparklePool.Length;
                return empty;
            }
            int rec = _sparkleCursor;
            _sparkleCursor = (_sparkleCursor + 1) % _sparklePool.Length;
            if (_sparklePool[rec].Root == null) _sparklePool[rec] = CreateSparkleEntry();
            return rec;
        }

        static SparkleEntry CreateSparkleEntry()
        {
            var rootGo = new GameObject("PU_Sparkle_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            var stars = CreatePS("Stars", rootGo.transform);
            var sMain = stars.main;
            sMain.loop = false;
            sMain.duration = 0.7f;
            sMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sMain.gravityModifier = 0.35f;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.playOnAwake = false;
            sMain.maxParticles = 32;
            var sEm = stars.emission;
            sEm.enabled = true;
            sEm.rateOverTime = 0f;
            var sShape = stars.shape;
            sShape.enabled = true;
            sShape.shapeType = ParticleSystemShapeType.Sphere;
            sShape.radius = 0.32f;
            var sSize = stars.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, _curveQuickOut);
            var sCol = stars.colorOverLifetime;
            sCol.enabled = true;
            sCol.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);
            var sRot = stars.rotationOverLifetime;
            sRot.enabled = true;
            sRot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var sDrag = stars.limitVelocityOverLifetime;
            sDrag.enabled = true;
            sDrag.drag = 2.6f;
            sDrag.multiplyDragByParticleSize = false;
            sDrag.multiplyDragByParticleVelocity = false;
            ConfigureParticleRenderer(stars, MatFactory.ParticleAdditive(FXTextures.Spark), 0.12f);

            var puffs = CreatePS("Puffs", rootGo.transform);
            var pMain = puffs.main;
            pMain.loop = false;
            pMain.duration = 0.6f;
            pMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pMain.gravityModifier = 0.1f;
            pMain.simulationSpace = ParticleSystemSimulationSpace.World;
            pMain.playOnAwake = false;
            pMain.maxParticles = 14;
            var pEm = puffs.emission;
            pEm.enabled = true;
            pEm.rateOverTime = 0f;
            var pShape = puffs.shape;
            pShape.enabled = true;
            pShape.shapeType = ParticleSystemShapeType.Sphere;
            pShape.radius = 0.35f;
            var pSize = puffs.sizeOverLifetime;
            pSize.enabled = true;
            pSize.size = new ParticleSystem.MinMaxCurve(1f, _curvePuffGrow);
            var pCol = puffs.colorOverLifetime;
            pCol.enabled = true;
            pCol.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);
            var pDrag = puffs.limitVelocityOverLifetime;
            pDrag.enabled = true;
            pDrag.drag = 3.2f;
            pDrag.multiplyDragByParticleSize = false;
            pDrag.multiplyDragByParticleVelocity = false;
            ConfigureParticleRenderer(puffs, MatFactory.ParticleAdditive(FXTextures.SoftPuff), 0.13f);

            return new SparkleEntry { Root = rootGo.transform, Stars = stars, Puffs = puffs };
        }

        // =====================================================================================
        //  2. TURBO — speed-line streak burst around the car + blue-white exhaust flash
        // =====================================================================================

        public static void TurboBurst(CarController car)
        {
            if (car == null) return;
            EnsurePoolRoot();

            int slot = AcquireTurboSlot();
            TurboEntry e = _turboPool[slot];
            e.Active = true;
            e.Age = 0f;
            e.Duration = 0.56f;
            e.Car = car;

            Transform ct = car.transform;
            e.Root.position = ct.position;
            e.Root.rotation = ct.rotation;
            e.Root.gameObject.SetActive(true);

            e.FlashQuad.gameObject.SetActive(true);
            e.FlashQuad.position = TurboPoint(car);
            e.FlashQuad.localScale = Vector3.one * 0.7f;
            SetRendererColor(e.FlashRend, new Color(0.75f, 0.96f, 1f, 0.85f));

            e.SpeedLines.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var slEm = e.SpeedLines.emission;
            slEm.rateOverTime = IsBest ? 38f : 24f;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 12 : 8));
            slEm.SetBursts(_singleBurst);
            e.SpeedLines.Play();

            e.ExhaustBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            e.ExhaustBurst.transform.localPosition = IsModern(car)
                ? e.Root.InverseTransformPoint(e.FlashQuad.position)
                : new Vector3(0f, 0.60f, -2.35f);
            var exEm = e.ExhaustBurst.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 20 : 14));
            exEm.SetBursts(_singleBurst);
            e.ExhaustBurst.Play();

            _turboPool[slot] = e;
        }

        static bool IsModern(CarController car)
        {
            return car.Visual != null && Machines.Info(car.Visual.Machine).IsModern;
        }

        /// <summary>Where the turbo flash leaves the vehicle: its own nozzle on the modern ones, the tail on the rest.</summary>
        static Vector3 TurboPoint(CarController car)
        {
            if (IsModern(car)) return car.Visual.EffectFrame.TransformPoint(car.Visual.BurstAt);
            Transform ct = car.transform;
            return ct.position - ct.forward * 2.35f + ct.up * 0.62f;
        }

        static int AcquireTurboSlot()
        {
            int empty = -1;
            for (int n = 0; n < _turboPool.Length; n++)
            {
                int idx = (_turboCursor + n) % _turboPool.Length;
                if (_turboPool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_turboPool[idx].Active)
                {
                    _turboCursor = (idx + 1) % _turboPool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _turboPool[empty] = CreateTurboEntry();
                _turboCursor = (empty + 1) % _turboPool.Length;
                return empty;
            }
            int rec = _turboCursor;
            _turboCursor = (_turboCursor + 1) % _turboPool.Length;
            if (_turboPool[rec].Root == null) _turboPool[rec] = CreateTurboEntry();
            return rec;
        }

        static TurboEntry CreateTurboEntry()
        {
            var rootGo = new GameObject("PU_Turbo_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            // Blue-white exhaust flash billboard (positioned at tailpipes each frame during first 0.22s).
            var flashGo = MakeFXMesh("ExhaustFlash", rootGo.transform, FX.QuadMesh(),
                MatFactory.TransparentSurface(FXTextures.SoftPuff, Color.white, true, true, 7, 1.8f, 3.6f));
            var flashRend = flashGo.GetComponent<MeshRenderer>();

            // Hollow ring of stretched cyan-white speed-line streaks streaming around the car.
            var lines = CreatePS("SpeedLines", rootGo.transform);
            lines.transform.localPosition = new Vector3(0f, 1.25f, 1.8f);
            lines.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var lMain = lines.main;
            lMain.loop = false;
            lMain.duration = 0.42f;
            lMain.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            lMain.startSpeed = new ParticleSystem.MinMaxCurve(18f, 28f);
            lMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.20f);
            lMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.55f, 0.92f, 1.00f, 0.72f),
                new Color(0.92f, 0.98f, 1.00f, 0.88f));
            lMain.gravityModifier = 0f;
            lMain.simulationSpace = ParticleSystemSimulationSpace.World;
            lMain.playOnAwake = false;
            lMain.maxParticles = 32;
            var lEm = lines.emission;
            lEm.enabled = true;
            lEm.rateOverTime = 28f;
            var lShape = lines.shape;
            lShape.enabled = true;
            lShape.shapeType = ParticleSystemShapeType.Cone;
            lShape.angle = 3f;
            lShape.radius = 1.85f;
            lShape.radiusThickness = 0.28f;
            var lCol = lines.colorOverLifetime;
            lCol.enabled = true;
            lCol.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);
            var lRend = lines.GetComponent<ParticleSystemRenderer>();
            lRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 6);
            lRend.renderMode = ParticleSystemRenderMode.Stretch;
            lRend.cameraVelocityScale = 0f;
            lRend.velocityScale = 0.06f;
            lRend.lengthScale = 4.6f;
            lRend.maxParticleSize = 0.09f;
            lRend.shadowCastingMode = ShadowCastingMode.Off;
            lRend.receiveShadows = false;

            // Blue-white exhaust ignition spark kick.
            var exBurst = CreatePS("ExhaustKick", rootGo.transform);
            exBurst.transform.localPosition = new Vector3(0f, 0.60f, -2.35f);
            exBurst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var eMain = exBurst.main;
            eMain.loop = false;
            eMain.duration = 0.35f;
            eMain.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            eMain.startSpeed = new ParticleSystem.MinMaxCurve(9f, 16f);
            eMain.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
            eMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.42f, 0.88f, 1.00f, 0.90f),
                new Color(0.95f, 0.99f, 1.00f, 0.96f));
            eMain.gravityModifier = 0f;
            eMain.simulationSpace = ParticleSystemSimulationSpace.World;
            eMain.playOnAwake = false;
            eMain.maxParticles = 24;
            var eEm = exBurst.emission;
            eEm.enabled = true;
            eEm.rateOverTime = 0f;
            var eShape = exBurst.shape;
            eShape.enabled = true;
            eShape.shapeType = ParticleSystemShapeType.Cone;
            eShape.angle = 20f;
            eShape.radius = 0.35f;
            var eSize = exBurst.sizeOverLifetime;
            eSize.enabled = true;
            eSize.size = new ParticleSystem.MinMaxCurve(1f, _curveTaper);
            var eCol = exBurst.colorOverLifetime;
            eCol.enabled = true;
            eCol.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);
            var eRend = exBurst.GetComponent<ParticleSystemRenderer>();
            eRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 6);
            eRend.renderMode = ParticleSystemRenderMode.Stretch;
            eRend.cameraVelocityScale = 0f;
            eRend.velocityScale = 0.05f;
            eRend.lengthScale = 2.6f;
            eRend.maxParticleSize = 0.11f;
            eRend.shadowCastingMode = ShadowCastingMode.Off;
            eRend.receiveShadows = false;

            rootGo.SetActive(false);
            return new TurboEntry
            {
                Root = rootGo.transform,
                FlashQuad = flashGo.transform,
                FlashRend = flashRend,
                SpeedLines = lines,
                ExhaustBurst = exBurst
            };
        }

        // =====================================================================================
        //  3. EXPLOSION (Rocket scale=1.0, Mine scale=1.45): flash, fireball, smoke, sparks, scorch
        // =====================================================================================

        public static void Explosion(Vector3 pos, float scale = 1f)
        {
            EnsurePoolRoot();
            int slot = AcquireExplosionSlot();
            ExplosionEntry e = _explosionPool[slot];
            float s = Mathf.Clamp(scale, 0.5f, 2.2f);

            e.Active = true;
            e.Age = 0f;
            e.Scale = s;
            e.Center = pos;
            e.Root.position = pos;
            e.Root.rotation = Quaternion.identity;
            e.Root.gameObject.SetActive(true);

            // 1. Core flash quad.
            e.FlashQuad.gameObject.SetActive(true);
            e.FlashQuad.position = pos;
            e.FlashQuad.localScale = Vector3.one * (1.2f * s);
            SetRendererColor(e.FlashRend, new Color(1f, 0.94f, 0.68f, 0.92f));

            // 2. Fireball puffs.
            e.Fireball.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var fbMain = e.Fireball.main;
            fbMain.startSpeed = new ParticleSystem.MinMaxCurve(3.2f * s, 7.2f * s);
            fbMain.startSize = new ParticleSystem.MinMaxCurve(1.0f * s, 2.0f * s);
            var fbEm = e.Fireball.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 16 : 11));
            fbEm.SetBursts(_singleBurst);
            var fbCol = e.Fireball.colorOverLifetime;
            fbCol.color = new ParticleSystem.MinMaxGradient(RealGroundPuffs ? _gradRealFireball : _gradFireball);
            DressPuffs(e.Fireball, true);
            e.Fireball.Play();

            // 3. Billowing smoke.
            e.Smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var smMain = e.Smoke.main;
            smMain.startSpeed = new ParticleSystem.MinMaxCurve(1.8f * s, 4.6f * s);
            smMain.startSize = new ParticleSystem.MinMaxCurve(1.1f * s, 2.2f * s);
            var smEm = e.Smoke.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 14 : 9));
            smEm.SetBursts(_singleBurst);
            DressPuffs(e.Smoke);
            e.Smoke.Play();

            // 4. Arcing hot sparks.
            e.Sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var spMain = e.Sparks.main;
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(6.5f * s, 14.5f * s);
            spMain.startSize = new ParticleSystem.MinMaxCurve(0.18f * s, 0.34f * s);
            var spEm = e.Sparks.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 26 : 16));
            spEm.SetBursts(_singleBurst);
            e.Sparks.Play();

            // 5. Ground scorch ring (fades over ~5s).
            RaycastHit hit;
            if (Physics.Raycast(pos + Vector3.up * 1.4f, Vector3.down, out hit, 7f, ~0, QueryTriggerInteraction.Ignore))
            {
                e.HasScorch = true;
                e.ScorchQuad.gameObject.SetActive(true);
                e.ScorchQuad.position = hit.point + hit.normal * 0.055f;
                e.ScorchQuad.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal)
                                      * Quaternion.Euler(0f, Random.value * 360f, 0f);
                float scorchSize = 4.6f * s;
                e.ScorchQuad.localScale = new Vector3(scorchSize, 1f, scorchSize);
                SetRendererColor(e.ScorchRend, new Color(1f, 1f, 1f, 0.88f));
            }
            else
            {
                e.HasScorch = false;
                e.ScorchQuad.gameObject.SetActive(false);
            }

            _explosionPool[slot] = e;
        }

        static int AcquireExplosionSlot()
        {
            int empty = -1;
            for (int n = 0; n < _explosionPool.Length; n++)
            {
                int idx = (_explosionCursor + n) % _explosionPool.Length;
                if (_explosionPool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_explosionPool[idx].Active)
                {
                    _explosionCursor = (idx + 1) % _explosionPool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _explosionPool[empty] = CreateExplosionEntry();
                _explosionCursor = (empty + 1) % _explosionPool.Length;
                return empty;
            }
            int rec = _explosionCursor;
            _explosionCursor = (_explosionCursor + 1) % _explosionPool.Length;
            if (_explosionPool[rec].Root == null) _explosionPool[rec] = CreateExplosionEntry();
            return rec;
        }

        static ExplosionEntry CreateExplosionEntry()
        {
            var rootGo = new GameObject("PU_Explosion_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            var flashGo = MakeFXMesh("Flash", rootGo.transform, FX.QuadMesh(),
                MatFactory.TransparentSurface(FXTextures.SoftPuff, Color.white, true, true, 8, 2.0f, 4.0f));
            var scorchGo = MakeFXMesh("Scorch", rootGo.transform, FX.HorizontalQuadMesh(),
                MatFactory.TransparentSurface(FXTextures.ScorchMark, Color.white, false, true, -9, 0.8f, 2.2f));

            // Fireball.
            var fb = CreatePS("Fireball", rootGo.transform);
            var fbMain = fb.main;
            fbMain.loop = false;
            fbMain.duration = 0.65f;
            fbMain.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
            fbMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fbMain.gravityModifier = -0.18f;
            fbMain.simulationSpace = ParticleSystemSimulationSpace.World;
            fbMain.playOnAwake = false;
            fbMain.maxParticles = 24;
            var fbEm = fb.emission;
            fbEm.enabled = true;
            fbEm.rateOverTime = 0f;
            var fbShape = fb.shape;
            fbShape.enabled = true;
            fbShape.shapeType = ParticleSystemShapeType.Sphere;
            fbShape.radius = 0.45f;
            var fbSize = fb.sizeOverLifetime;
            fbSize.enabled = true;
            fbSize.size = new ParticleSystem.MinMaxCurve(1f, _curveQuickOut);
            var fbCol = fb.colorOverLifetime;
            fbCol.enabled = true;
            fbCol.color = new ParticleSystem.MinMaxGradient(_gradFireball);
            var fbRot = fb.rotationOverLifetime;
            fbRot.enabled = true;
            fbRot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            var fbDrag = fb.limitVelocityOverLifetime;
            fbDrag.enabled = true;
            fbDrag.drag = 3.8f;
            fbDrag.multiplyDragByParticleSize = false;
            fbDrag.multiplyDragByParticleVelocity = false;
            ConfigureParticleRenderer(fb, MatFactory.ParticleAdditive(FXTextures.SoftPuff), 0.16f);

            // Smoke cloud.
            var sm = CreatePS("Smoke", rootGo.transform);
            var smMain = sm.main;
            smMain.loop = false;
            smMain.duration = 1.4f;
            smMain.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            smMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            smMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.22f, 0.21f, 0.23f, 0.62f),
                new Color(0.38f, 0.36f, 0.38f, 0.72f));
            smMain.gravityModifier = -0.22f;
            smMain.simulationSpace = ParticleSystemSimulationSpace.World;
            smMain.playOnAwake = false;
            smMain.maxParticles = 20;
            var smEm = sm.emission;
            smEm.enabled = true;
            smEm.rateOverTime = 0f;
            var smShape = sm.shape;
            smShape.enabled = true;
            smShape.shapeType = ParticleSystemShapeType.Sphere;
            smShape.radius = 0.55f;
            var smSize = sm.sizeOverLifetime;
            smSize.enabled = true;
            smSize.size = new ParticleSystem.MinMaxCurve(1f, _curvePuffGrow);
            var smCol = sm.colorOverLifetime;
            smCol.enabled = true;
            smCol.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);
            var smRot = sm.rotationOverLifetime;
            smRot.enabled = true;
            smRot.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);
            var smDrag = sm.limitVelocityOverLifetime;
            smDrag.enabled = true;
            smDrag.drag = 2.6f;
            smDrag.multiplyDragByParticleSize = false;
            smDrag.multiplyDragByParticleVelocity = false;
            ConfigureParticleRenderer(sm, MatFactory.ParticleAlpha(FXTextures.SoftPuff), 0.16f);

            // Arcing sparks.
            var sp = CreatePS("Sparks", rootGo.transform);
            var spMain = sp.main;
            spMain.loop = false;
            spMain.duration = 0.75f;
            spMain.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.65f);
            spMain.gravityModifier = 2.8f;
            spMain.simulationSpace = ParticleSystemSimulationSpace.World;
            spMain.playOnAwake = false;
            spMain.maxParticles = 32;
            var spEm = sp.emission;
            spEm.enabled = true;
            spEm.rateOverTime = 0f;
            var spShape = sp.shape;
            spShape.enabled = true;
            spShape.shapeType = ParticleSystemShapeType.Sphere;
            spShape.radius = 0.4f;
            var spSize = sp.sizeOverLifetime;
            spSize.enabled = true;
            spSize.size = new ParticleSystem.MinMaxCurve(1f, _curveTaper);
            var spCol = sp.colorOverLifetime;
            spCol.enabled = true;
            spCol.color = new ParticleSystem.MinMaxGradient(_gradSparkHot);
            var spRend = sp.GetComponent<ParticleSystemRenderer>();
            spRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 7);
            spRend.renderMode = ParticleSystemRenderMode.Stretch;
            spRend.cameraVelocityScale = 0f;
            spRend.velocityScale = 0.08f;
            spRend.lengthScale = 2.6f;
            spRend.maxParticleSize = 0.12f;
            spRend.shadowCastingMode = ShadowCastingMode.Off;
            spRend.receiveShadows = false;

            rootGo.SetActive(false);
            return new ExplosionEntry
            {
                Root = rootGo.transform,
                FlashQuad = flashGo.transform,
                FlashRend = flashGo.GetComponent<MeshRenderer>(),
                ScorchQuad = scorchGo.transform,
                ScorchRend = scorchGo.GetComponent<MeshRenderer>(),
                Fireball = fb,
                Smoke = sm,
                Sparks = sp
            };
        }

        // =====================================================================================
        //  4. SHOCKWAVE — flat expanding ground ring + short vertical light pulse + ground dust
        // =====================================================================================

        public static void Shockwave(Vector3 originPos, Vector3 fallbackNormal, float maxRadius)
        {
            EnsurePoolRoot();
            int slot = AcquireShockwaveSlot();
            ShockwaveEntry e = _shockwavePool[slot];

            Vector3 groundPos = originPos + Vector3.up * 0.14f;
            Vector3 normal = fallbackNormal.sqrMagnitude > 0.01f ? fallbackNormal.normalized : Vector3.up;
            RaycastHit hit;
            if (Physics.Raycast(originPos + Vector3.up * 1.4f, Vector3.down, out hit, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                groundPos = hit.point + hit.normal * 0.14f;
                normal = hit.normal;
            }

            e.Active = true;
            e.Age = 0f;
            e.Duration = WaveSeconds;
            e.MaxRadius = Mathf.Max(2f, maxRadius);
            e.Origin = groundPos;

            e.Root.position = groundPos;
            e.Root.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            e.Root.gameObject.SetActive(true);

            e.TorusRing.gameObject.SetActive(true);
            e.TorusRing.localScale = new Vector3(0.9f, 0.36f, 0.9f);
            e.GroundRing.gameObject.SetActive(true);
            e.GroundRing.localScale = new Vector3(1.8f, 1f, 1.8f);
            e.VerticalPulse.gameObject.SetActive(true);
            e.VerticalPulse.localScale = new Vector3(1.1f, 0.6f, 1.1f);

            e.DustRing.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float dense = RealGroundPuffs ? 0.42f * FX.RealThin : 1f;
            var dMain = e.DustRing.main;
            dMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.84f, 0.78f, 0.90f, 0.52f * dense),
                new Color(0.92f, 0.88f, 0.84f, 0.60f * dense));
            var dEm = e.DustRing.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 28 : 18));
            dEm.SetBursts(_singleBurst);
            DressPuffs(e.DustRing);
            SettleGroundPuffs(e.DustRing, 0.25f, 0.55f, 1.05f);
            e.DustRing.Play();

            e.Sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sEm = e.Sparks.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 24 : 16));
            sEm.SetBursts(_singleBurst);
            e.Sparks.Play();

            _shockwavePool[slot] = e;
        }

        static int AcquireShockwaveSlot()
        {
            int empty = -1;
            for (int n = 0; n < _shockwavePool.Length; n++)
            {
                int idx = (_shockwaveCursor + n) % _shockwavePool.Length;
                if (_shockwavePool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_shockwavePool[idx].Active)
                {
                    _shockwaveCursor = (idx + 1) % _shockwavePool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _shockwavePool[empty] = CreateShockwaveEntry();
                _shockwaveCursor = (empty + 1) % _shockwavePool.Length;
                return empty;
            }
            int rec = _shockwaveCursor;
            _shockwaveCursor = (_shockwaveCursor + 1) % _shockwavePool.Length;
            if (_shockwavePool[rec].Root == null) _shockwavePool[rec] = CreateShockwaveEntry();
            return rec;
        }

        static ShockwaveEntry CreateShockwaveEntry()
        {
            var rootGo = new GameObject("PU_Shockwave_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            var torusGo = MakeFXMesh("TorusRing", rootGo.transform, PowerUpMeshes.ShockwaveRing(),
                MatFactory.TransparentSurface(Texture2D.whiteTexture, Color.white, true, true, 6, 1.8f, 3.6f));
            torusGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);

            var groundGo = MakeFXMesh("GroundRibbon", rootGo.transform, FX.HorizontalQuadMesh(),
                MatFactory.TransparentSurface(FXTextures.SoftRing, Color.white, true, true, 4, 1.8f, 3.6f));
            groundGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            var pulseGo = MakeFXMesh("VerticalPulse", rootGo.transform, PowerUpMeshes.VerticalPulseCollar(),
                MatFactory.TransparentSurface(Texture2D.whiteTexture, Color.white, true, true, 5, 2.2f, 4.0f));
            pulseGo.transform.localPosition = Vector3.zero;

            // Outward-rolling ground dust ring.
            var dust = CreatePS("DustRing", rootGo.transform);
            var dMain = dust.main;
            dMain.loop = false;
            dMain.duration = 0.75f;
            dMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.72f);
            dMain.startSpeed = new ParticleSystem.MinMaxCurve(6.0f, 11.5f);
            dMain.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            dMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            dMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.84f, 0.78f, 0.90f, 0.52f),
                new Color(0.92f, 0.88f, 0.84f, 0.60f));
            dMain.gravityModifier = 0.25f;
            dMain.simulationSpace = ParticleSystemSimulationSpace.World;
            dMain.playOnAwake = false;
            dMain.maxParticles = 32;
            var dEm = dust.emission;
            dEm.enabled = true;
            dEm.rateOverTime = 0f;
            var dShape = dust.shape;
            dShape.enabled = true;
            dShape.shapeType = ParticleSystemShapeType.Circle;
            dShape.radius = 1.35f;
            dShape.radiusThickness = 0.20f;
            dShape.position = new Vector3(0f, 0.14f, 0f);
            dShape.rotation = new Vector3(90f, 0f, 0f);
            var dSize = dust.sizeOverLifetime;
            dSize.enabled = true;
            dSize.size = new ParticleSystem.MinMaxCurve(1f, _curvePuffGrow);
            var dCol = dust.colorOverLifetime;
            dCol.enabled = true;
            dCol.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);
            var dRot = dust.rotationOverLifetime;
            dRot.enabled = true;
            dRot.z = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
            var dDrag = dust.limitVelocityOverLifetime;
            dDrag.enabled = true;
            dDrag.drag = 2.8f;
            dDrag.multiplyDragByParticleSize = false;
            dDrag.multiplyDragByParticleVelocity = false;
            ConfigureParticleRenderer(dust, MatFactory.ParticleAlpha(FXTextures.SoftPuff), 0.14f);

            // Low violet ground streaks zipping outward along the ring.
            var sp = CreatePS("RingSparks", rootGo.transform);
            var spMain = sp.main;
            spMain.loop = false;
            spMain.duration = 0.50f;
            spMain.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.42f);
            spMain.startSpeed = new ParticleSystem.MinMaxCurve(14f, 22f);
            spMain.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            spMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.82f, 0.52f, 1.00f, 0.90f),
                new Color(0.96f, 0.85f, 1.00f, 0.95f));
            spMain.gravityModifier = 0f;
            spMain.simulationSpace = ParticleSystemSimulationSpace.World;
            spMain.playOnAwake = false;
            spMain.maxParticles = 28;
            var spEm = sp.emission;
            spEm.enabled = true;
            spEm.rateOverTime = 0f;
            var spShape = sp.shape;
            spShape.enabled = true;
            spShape.shapeType = ParticleSystemShapeType.Circle;
            spShape.radius = 1.2f;
            spShape.radiusThickness = 0.1f;
            spShape.position = new Vector3(0f, 0.25f, 0f);
            spShape.rotation = new Vector3(90f, 0f, 0f);
            var spSize = sp.sizeOverLifetime;
            spSize.enabled = true;
            spSize.size = new ParticleSystem.MinMaxCurve(1f, _curveTaper);
            var spCol = sp.colorOverLifetime;
            spCol.enabled = true;
            spCol.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);
            var spRend = sp.GetComponent<ParticleSystemRenderer>();
            spRend.sharedMaterial = MatFactory.ParticleAdditive(FXTextures.SparkStreak, Color.white, 6);
            spRend.renderMode = ParticleSystemRenderMode.Stretch;
            spRend.cameraVelocityScale = 0f;
            spRend.velocityScale = 0.06f;
            spRend.lengthScale = 2.8f;
            spRend.maxParticleSize = 0.10f;
            spRend.shadowCastingMode = ShadowCastingMode.Off;
            spRend.receiveShadows = false;

            rootGo.SetActive(false);
            return new ShockwaveEntry
            {
                Root = rootGo.transform,
                TorusRing = torusGo.transform,
                TorusRend = torusGo.GetComponent<MeshRenderer>(),
                GroundRing = groundGo.transform,
                GroundRend = groundGo.GetComponent<MeshRenderer>(),
                VerticalPulse = pulseGo.transform,
                VerticalRend = pulseGo.GetComponent<MeshRenderer>(),
                DustRing = dust,
                Sparks = sp
            };
        }

        // =====================================================================================
        //  5. ICE SHATTER — faceted tumbling crystal shards + snow puffs + frost sparkles
        // =====================================================================================

        public static void IceShatter(Vector3 pos)
        {
            EnsurePoolRoot();
            int slot = AcquireShatterSlot();
            ShatterEntry e = _shatterPool[slot];

            e.Root.position = pos;
            e.Root.rotation = Quaternion.identity;

            // Real look: more and smaller splinters of clear ice in the light of the place, and one thin cold mist
            // around them. Set before every burst, because the pool outlives a level.
            bool real = RealGroundPuffs;
            var shMain = e.Shards.main;
            shMain.startSize = real
                ? new ParticleSystem.MinMaxCurve(0.30f, 0.95f)
                : new ParticleSystem.MinMaxCurve(0.75f, 1.45f);
            shMain.startColor = real
                ? new ParticleSystem.MinMaxGradient(
                    AirTint() * new Color(0.58f, 0.80f, 0.90f, 0.40f), AirTint() * new Color(0.88f, 0.96f, 1.00f, 0.62f))
                : new ParticleSystem.MinMaxGradient(
                    new Color(0.55f, 0.90f, 1.00f, 0.88f), new Color(0.88f, 0.98f, 1.00f, 0.94f));
            var snMain = e.SnowPuffs.main;
            float thin = real ? FX.RealThin : 1f;
            snMain.startSize = real
                ? new ParticleSystem.MinMaxCurve(0.95f, 1.50f)
                : new ParticleSystem.MinMaxCurve(0.60f, 1.25f);
            snMain.startSpeed = real
                ? new ParticleSystem.MinMaxCurve(0.8f, 2.6f)
                : new ParticleSystem.MinMaxCurve(1.8f, 4.6f);
            snMain.startLifetime = real
                ? new ParticleSystem.MinMaxCurve(0.65f, 1.10f)
                : new ParticleSystem.MinMaxCurve(0.45f, 0.80f);
            snMain.gravityModifier = real ? 0.04f : 0.35f;
            snMain.startColor = real
                ? new ParticleSystem.MinMaxGradient(
                    new Color(0.86f, 0.93f, 0.98f, 0.18f * thin), new Color(0.96f, 0.98f, 1.00f, 0.27f * thin))
                : new ParticleSystem.MinMaxGradient(
                    new Color(0.84f, 0.96f, 1.00f, 0.62f), new Color(0.98f, 0.99f, 1.00f, 0.72f));

            e.Shards.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var shEm = e.Shards.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(real ? (IsBest ? 28 : 20) : (IsBest ? 24 : 16)));
            shEm.SetBursts(_singleBurst);
            e.Shards.Play();

            e.SnowPuffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var snEm = e.SnowPuffs.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(real ? (IsBest ? 11 : 8) : (IsBest ? 16 : 10)));
            snEm.SetBursts(_singleBurst);
            DressPuffs(e.SnowPuffs);
            e.SnowPuffs.Play();

            e.Glints.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var glEm = e.Glints.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 20 : 12));
            glEm.SetBursts(_singleBurst);
            e.Glints.Play();
        }

        static int AcquireShatterSlot()
        {
            int empty = -1;
            for (int n = 0; n < _shatterPool.Length; n++)
            {
                int idx = (_shatterCursor + n) % _shatterPool.Length;
                if (_shatterPool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_shatterPool[idx].Shards.IsAlive(true) && !_shatterPool[idx].SnowPuffs.IsAlive(true))
                {
                    _shatterCursor = (idx + 1) % _shatterPool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _shatterPool[empty] = CreateShatterEntry();
                _shatterCursor = (empty + 1) % _shatterPool.Length;
                return empty;
            }
            int rec = _shatterCursor;
            _shatterCursor = (_shatterCursor + 1) % _shatterPool.Length;
            if (_shatterPool[rec].Root == null) _shatterPool[rec] = CreateShatterEntry();
            return rec;
        }

        static ShatterEntry CreateShatterEntry()
        {
            var rootGo = new GameObject("PU_IceShatter_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            // 1. Tumbling faceted 3D ice shards.
            var shards = CreatePS("IceShards", rootGo.transform);
            var shMain = shards.main;
            shMain.loop = false;
            shMain.duration = 0.9f;
            shMain.startLifetime = new ParticleSystem.MinMaxCurve(0.50f, 0.85f);
            shMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
            shMain.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.45f);
            shMain.startRotation3D = true;
            shMain.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            shMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            shMain.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            shMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.55f, 0.90f, 1.00f, 0.88f),
                new Color(0.88f, 0.98f, 1.00f, 0.94f));
            shMain.gravityModifier = 2.6f;
            shMain.simulationSpace = ParticleSystemSimulationSpace.World;
            shMain.playOnAwake = false;
            shMain.maxParticles = 28;
            var shEm = shards.emission;
            shEm.enabled = true;
            shEm.rateOverTime = 0f;
            var shShape = shards.shape;
            shShape.enabled = true;
            shShape.shapeType = ParticleSystemShapeType.Box;
            shShape.scale = new Vector3(1.8f, 1.2f, 3.2f);
            var shSize = shards.sizeOverLifetime;
            shSize.enabled = true;
            shSize.size = new ParticleSystem.MinMaxCurve(1f, _curveTaper);
            var shRot = shards.rotationOverLifetime;
            shRot.enabled = true;
            shRot.separateAxes = true;
            shRot.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
            shRot.y = new ParticleSystem.MinMaxCurve(-8f, 8f);
            shRot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var shRend = shards.GetComponent<ParticleSystemRenderer>();
            shRend.sharedMaterial = MatFactory.TransparentSurface(Texture2D.whiteTexture, Color.white, false, false, 3, 1.4f, 3.0f);
            shRend.renderMode = ParticleSystemRenderMode.Mesh;
            shRend.mesh = PowerUpMeshes.IceShard();
            shRend.shadowCastingMode = ShadowCastingMode.Off;
            shRend.receiveShadows = false;

            // 2. Cold snow puffs.
            var snow = CreatePS("SnowPuffs", rootGo.transform);
            var snMain = snow.main;
            snMain.loop = false;
            snMain.duration = 0.85f;
            snMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.80f);
            snMain.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.6f);
            snMain.startSize = new ParticleSystem.MinMaxCurve(0.60f, 1.25f);
            snMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            snMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.84f, 0.96f, 1.00f, 0.62f),
                new Color(0.98f, 0.99f, 1.00f, 0.72f));
            snMain.gravityModifier = 0.35f;
            snMain.simulationSpace = ParticleSystemSimulationSpace.World;
            snMain.playOnAwake = false;
            snMain.maxParticles = 20;
            var snEm = snow.emission;
            snEm.enabled = true;
            snEm.rateOverTime = 0f;
            var snShape = snow.shape;
            snShape.enabled = true;
            snShape.shapeType = ParticleSystemShapeType.Box;
            snShape.scale = new Vector3(1.8f, 1.1f, 3.0f);
            var snSize = snow.sizeOverLifetime;
            snSize.enabled = true;
            snSize.size = new ParticleSystem.MinMaxCurve(1f, _curvePuffGrow);
            var snCol = snow.colorOverLifetime;
            snCol.enabled = true;
            snCol.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);
            var snDrag = snow.limitVelocityOverLifetime;
            snDrag.enabled = true;
            snDrag.drag = 2.8f;
            snDrag.multiplyDragByParticleSize = false;
            snDrag.multiplyDragByParticleVelocity = false;
            ConfigureParticleRenderer(snow, MatFactory.ParticleAlpha(FXTextures.SoftPuff), 0.14f);

            // 3. Crisp frost sparkles.
            var glints = CreatePS("FrostGlints", rootGo.transform);
            var glMain = glints.main;
            glMain.loop = false;
            glMain.duration = 0.65f;
            glMain.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            glMain.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            glMain.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.50f);
            glMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            glMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.65f, 0.96f, 1f, 0.95f),
                Color.white);
            glMain.gravityModifier = 0.4f;
            glMain.simulationSpace = ParticleSystemSimulationSpace.World;
            glMain.playOnAwake = false;
            glMain.maxParticles = 24;
            var glEm = glints.emission;
            glEm.enabled = true;
            glEm.rateOverTime = 0f;
            var glShape = glints.shape;
            glShape.enabled = true;
            glShape.shapeType = ParticleSystemShapeType.Sphere;
            glShape.radius = 1.2f;
            var glSize = glints.sizeOverLifetime;
            glSize.enabled = true;
            glSize.size = new ParticleSystem.MinMaxCurve(1f, _curveQuickOut);
            var glCol = glints.colorOverLifetime;
            glCol.enabled = true;
            glCol.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);
            ConfigureParticleRenderer(glints, MatFactory.ParticleAdditive(FXTextures.Spark), 0.11f);

            return new ShatterEntry { Root = rootGo.transform, Shards = shards, SnowPuffs = snow, Glints = glints };
        }

        // =====================================================================================
        //  6. GIANT — grow pop shockwave puff & landing thud dust rings
        // =====================================================================================

        /// <param name="realDust">Dust colour of the ground below the car; only the real look uses it.</param>
        public static void GiantGrowPop(Vector3 pos, Vector3 normal, Color realDust)
        {
            Color puffCol = new Color(0.84f, 0.94f, 0.72f, 0.65f);
            if (RealGroundPuffs) puffCol = new Color(realDust.r, realDust.g, realDust.b, 0.65f);
            PlayGiantRing(pos, normal, new Color(0.65f, 1.00f, 0.48f, 0.85f), puffCol, 8.2f, 0.48f, true);
        }

        public static void GiantThud(Vector3 pos, Vector3 normal, Color dustColor, float scale = 1f)
        {
            Color ringCol = Palette.Lighter(dustColor, 0.12f);
            ringCol.a = 0.78f;
            Color puffCol = new Color(dustColor.r, dustColor.g, dustColor.b, 0.68f);
            PlayGiantRing(pos, normal, ringCol, puffCol, 7.6f * Mathf.Clamp(scale, 0.6f, 1.5f), 0.46f, false);
        }

        static void PlayGiantRing(Vector3 pos, Vector3 normal, Color ringColor, Color puffColor,
                                  float maxScale, float duration, bool withSparkles)
        {
            EnsurePoolRoot();
            int slot = AcquireGiantSlot();
            GiantEntry e = _giantPool[slot];

            if (RealGroundPuffs)
            {
                ringColor.a *= 0.55f;
                puffColor.a *= 0.42f * FX.RealThin;
            }

            Vector3 safeNormal = normal.sqrMagnitude > 0.01f ? normal.normalized : Vector3.up;
            Vector3 groundPos = pos + safeNormal * 0.08f;
            RaycastHit hit;
            if (Physics.Raycast(pos + Vector3.up * 1.4f, Vector3.down, out hit, 5f, ~0, QueryTriggerInteraction.Ignore))
            {
                groundPos = hit.point + hit.normal * 0.08f;
                safeNormal = hit.normal;
            }

            e.Active = true;
            e.Age = 0f;
            e.Duration = duration;
            e.MaxScale = maxScale;
            e.RingColor = ringColor;
            e.Origin = groundPos;

            e.Root.position = groundPos;
            e.Root.rotation = Quaternion.FromToRotation(Vector3.up, safeNormal);
            e.Root.gameObject.SetActive(true);

            e.RingQuad.gameObject.SetActive(true);
            e.RingQuad.localScale = new Vector3(1.8f, 1f, 1.8f);
            SetRendererColor(e.RingRend, ringColor);

            e.Puffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pMain = e.Puffs.main;
            pMain.startColor = new ParticleSystem.MinMaxGradient(Palette.Darker(puffColor, 0.14f), Palette.Lighter(puffColor, 0.14f));
            pMain.startSpeed = new ParticleSystem.MinMaxCurve(3.6f, 6.8f);
            var pEm = e.Puffs.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 24 : 16));
            pEm.SetBursts(_singleBurst);
            DressPuffs(e.Puffs);
            SettleGroundPuffs(e.Puffs, 0.30f, 0.65f, 1.20f);
            e.Puffs.Play();

            e.Sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (withSparkles)
            {
                var sMain = e.Sparkles.main;
                sMain.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.60f, 1.00f, 0.45f, 0.92f),
                    new Color(1.00f, 0.96f, 0.65f, 0.95f));
                var sEm = e.Sparkles.emission;
                _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 20 : 12));
                sEm.SetBursts(_singleBurst);
                e.Sparkles.Play();
            }

            _giantPool[slot] = e;
        }

        static int AcquireGiantSlot()
        {
            int empty = -1;
            for (int n = 0; n < _giantPool.Length; n++)
            {
                int idx = (_giantCursor + n) % _giantPool.Length;
                if (_giantPool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_giantPool[idx].Active)
                {
                    _giantCursor = (idx + 1) % _giantPool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _giantPool[empty] = CreateGiantEntry();
                _giantCursor = (empty + 1) % _giantPool.Length;
                return empty;
            }
            int rec = _giantCursor;
            _giantCursor = (_giantCursor + 1) % _giantPool.Length;
            if (_giantPool[rec].Root == null) _giantPool[rec] = CreateGiantEntry();
            return rec;
        }

        static GiantEntry CreateGiantEntry()
        {
            var rootGo = new GameObject("PU_GiantRing_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            var ringGo = MakeFXMesh("Ring", rootGo.transform, FX.HorizontalQuadMesh(),
                MatFactory.TransparentSurface(FXTextures.SoftRing, Color.white, false, true, -2, 1.5f, 3.2f));

            var puffs = CreatePS("DustPuffs", rootGo.transform);
            var pMain = puffs.main;
            pMain.loop = false;
            pMain.duration = 0.80f;
            pMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.72f);
            pMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pMain.gravityModifier = 0.30f;
            pMain.simulationSpace = ParticleSystemSimulationSpace.World;
            pMain.playOnAwake = false;
            pMain.maxParticles = 28;
            var pEm = puffs.emission;
            pEm.enabled = true;
            pEm.rateOverTime = 0f;
            var pShape = puffs.shape;
            pShape.enabled = true;
            pShape.shapeType = ParticleSystemShapeType.Circle;
            pShape.radius = 1.45f;
            pShape.radiusThickness = 0.25f;
            pShape.position = new Vector3(0f, 0.14f, 0f);
            pShape.rotation = new Vector3(90f, 0f, 0f);
            var pSize = puffs.sizeOverLifetime;
            pSize.enabled = true;
            pSize.size = new ParticleSystem.MinMaxCurve(1f, _curvePuffGrow);
            var pCol = puffs.colorOverLifetime;
            pCol.enabled = true;
            pCol.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);
            var pRot = puffs.rotationOverLifetime;
            pRot.enabled = true;
            pRot.z = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
            var pDrag = puffs.limitVelocityOverLifetime;
            pDrag.enabled = true;
            pDrag.drag = 2.8f;
            pDrag.multiplyDragByParticleSize = false;
            pDrag.multiplyDragByParticleVelocity = false;
            ConfigureParticleRenderer(puffs, MatFactory.ParticleAlpha(FXTextures.SoftPuff), 0.15f);

            var sparkles = CreatePS("GrowSparkles", rootGo.transform);
            var sMain = sparkles.main;
            sMain.loop = false;
            sMain.duration = 0.65f;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.56f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8.2f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            sMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sMain.gravityModifier = 0.2f;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.playOnAwake = false;
            sMain.maxParticles = 24;
            var sEm = sparkles.emission;
            sEm.enabled = true;
            sEm.rateOverTime = 0f;
            var sShape = sparkles.shape;
            sShape.enabled = true;
            sShape.shapeType = ParticleSystemShapeType.Sphere;
            sShape.radius = 1.3f;
            sShape.position = new Vector3(0f, 1.2f, 0f);
            var sSize = sparkles.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, _curveQuickOut);
            var sCol = sparkles.colorOverLifetime;
            sCol.enabled = true;
            sCol.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);
            ConfigureParticleRenderer(sparkles, MatFactory.ParticleAdditive(FXTextures.Spark), 0.12f);

            rootGo.SetActive(false);
            return new GiantEntry
            {
                Root = rootGo.transform,
                RingQuad = ringGo.transform,
                RingRend = ringGo.GetComponent<MeshRenderer>(),
                Puffs = puffs,
                Sparkles = sparkles
            };
        }

        // =====================================================================================
        //  7. GHOST AFTERIMAGES — pooled faint translucent car silhouettes fading cleanly
        // =====================================================================================

        public static void SpawnGhostAfterimage(CarController car)
        {
            if (car == null || car.Visual == null || car.Visual.BodyRenderers == null) return;
            EnsurePoolRoot();

            int slot = AcquireAfterimageSlot();
            AfterimageEntry e = _afterimagePool[slot];

            int used = 0;
            MeshRenderer[] srcRenderers = car.Visual.BodyRenderers;
            for (int i = 0; i < srcRenderers.Length && used < AfterimageMaxMeshes; i++)
            {
                MeshRenderer src = srcRenderers[i];
                if (src == null || !src.gameObject.activeInHierarchy) continue;
                MeshFilter mf = src.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                Transform srcT = src.transform;
                Transform dstT = e.Slots[used];
                e.Filters[used].sharedMesh = mf.sharedMesh;
                dstT.SetPositionAndRotation(srcT.position, srcT.rotation);
                dstT.localScale = srcT.lossyScale;
                dstT.gameObject.SetActive(true);
                used++;
            }

            if (used == 0) return;

            for (int k = used; k < AfterimageMaxMeshes; k++)
                e.Slots[k].gameObject.SetActive(false);

            e.Active = true;
            e.Age = 0f;
            e.Duration = 0.34f;
            e.Center = car.transform.position + Vector3.up * 1.0f;
            e.Tint = Color.Lerp(car.BodyColor, new Color(0.72f, 0.95f, 1.00f), 0.65f);
            e.UsedCount = used;
            e.Root.gameObject.SetActive(true);

            float camFade = CameraProximityFade(e.Center, 2.8f, 4.4f);
            Color startCol = new Color(e.Tint.r, e.Tint.g, e.Tint.b, 0.22f * camFade);
            for (int k = 0; k < used; k++)
                SetRendererColor(e.Renderers[k], startCol);

            _afterimagePool[slot] = e;
        }

        static int AcquireAfterimageSlot()
        {
            int empty = -1;
            for (int n = 0; n < _afterimagePool.Length; n++)
            {
                int idx = (_afterimageCursor + n) % _afterimagePool.Length;
                if (_afterimagePool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_afterimagePool[idx].Active)
                {
                    _afterimageCursor = (idx + 1) % _afterimagePool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _afterimagePool[empty] = CreateAfterimageEntry();
                _afterimageCursor = (empty + 1) % _afterimagePool.Length;
                return empty;
            }
            int rec = _afterimageCursor;
            _afterimageCursor = (_afterimageCursor + 1) % _afterimagePool.Length;
            if (_afterimagePool[rec].Root == null) _afterimagePool[rec] = CreateAfterimageEntry();
            return rec;
        }

        static AfterimageEntry CreateAfterimageEntry()
        {
            var rootGo = new GameObject("PU_GhostAfterimage_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            Material ghostMat = MatFactory.TransparentSurface(Texture2D.whiteTexture, Color.white, true, false, 3, 2.2f, 4.2f);
            var slots = new Transform[AfterimageMaxMeshes];
            var filters = new MeshFilter[AfterimageMaxMeshes];
            var renderers = new MeshRenderer[AfterimageMaxMeshes];

            for (int k = 0; k < AfterimageMaxMeshes; k++)
            {
                var sub = new GameObject("Part" + k);
                sub.transform.SetParent(rootGo.transform, false);
                filters[k] = sub.AddComponent<MeshFilter>();
                var mr = sub.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ghostMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                renderers[k] = mr;
                slots[k] = sub.transform;
                sub.SetActive(false);
            }

            rootGo.SetActive(false);
            return new AfterimageEntry
            {
                Root = rootGo.transform,
                Slots = slots,
                Filters = filters,
                Renderers = renderers
            };
        }

        // =====================================================================================
        //  8. TELEPORT PORTAL — swirling portal disc at start and end with sparkle burst
        // =====================================================================================

        public static void TeleportPortal(Vector3 pos, Vector3 forward, bool isArrival)
        {
            EnsurePoolRoot();
            int slot = AcquirePortalSlot();
            PortalEntry e = _portalPool[slot];

            Vector3 flatFwd = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();

            e.Active = true;
            e.Age = 0f;
            e.Duration = 0.78f;
            e.Center = pos + Vector3.up * 0.55f;
            e.Tint = isArrival ? new Color(0.50f, 0.92f, 1.00f) : new Color(0.66f, 0.62f, 1.00f);

            e.Root.position = e.Center;
            e.Root.rotation = Quaternion.LookRotation(flatFwd, Vector3.up);
            e.Root.localScale = Vector3.one;
            e.Hoop.localScale = Vector3.one * 0.15f;
            e.OuterDisc.localScale = Vector3.one * (3.25f * 0.15f);
            e.InnerDisc.localScale = Vector3.one * (2.15f * 0.15f);
            e.Root.gameObject.SetActive(true);

            e.Sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sMain = e.Sparkles.main;
            sMain.startColor = new ParticleSystem.MinMaxGradient(e.Tint, Color.white);
            var sEm = e.Sparkles.emission;
            _singleBurst[0] = new ParticleSystem.Burst(0f, (short)(IsBest ? 28 : 18));
            sEm.SetBursts(_singleBurst);
            e.Sparkles.Play();

            _portalPool[slot] = e;
        }

        static int AcquirePortalSlot()
        {
            int empty = -1;
            for (int n = 0; n < _portalPool.Length; n++)
            {
                int idx = (_portalCursor + n) % _portalPool.Length;
                if (_portalPool[idx].Root == null)
                {
                    if (empty < 0) empty = idx;
                    continue;
                }
                if (!_portalPool[idx].Active)
                {
                    _portalCursor = (idx + 1) % _portalPool.Length;
                    return idx;
                }
            }
            if (empty >= 0) // all others are in use
            {
                _portalPool[empty] = CreatePortalEntry();
                _portalCursor = (empty + 1) % _portalPool.Length;
                return empty;
            }
            int rec = _portalCursor;
            _portalCursor = (_portalCursor + 1) % _portalPool.Length;
            if (_portalPool[rec].Root == null) _portalPool[rec] = CreatePortalEntry();
            return rec;
        }

        static PortalEntry CreatePortalEntry()
        {
            var rootGo = new GameObject("PU_TeleportPortal_Pooled");
            rootGo.transform.SetParent(EnsurePoolRoot(), false);

            var hoopGo = MakeFXMesh("Hoop", rootGo.transform, PowerUpMeshes.PortalRing(),
                MatFactory.TransparentSurface(Texture2D.whiteTexture, Color.white, true, true, 6, 2.0f, 3.8f));
            hoopGo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            var outerGo = MakeFXMesh("SwirlOuter", rootGo.transform, FX.QuadMesh(),
                MatFactory.TransparentSurface(FXTextures.PortalSwirl, Color.white, true, true, 5, 2.2f, 4.0f));
            outerGo.transform.localScale = Vector3.one * 3.25f;

            var innerGo = MakeFXMesh("SwirlInner", rootGo.transform, FX.QuadMesh(),
                MatFactory.TransparentSurface(FXTextures.PortalSwirl, Color.white, true, true, 6, 2.2f, 4.0f));
            innerGo.transform.localScale = Vector3.one * 2.15f;

            var sparkles = CreatePS("PortalSparkles", rootGo.transform);
            var sMain = sparkles.main;
            sMain.loop = false;
            sMain.duration = 0.70f;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 7.2f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            sMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sMain.gravityModifier = 0.1f;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.playOnAwake = false;
            sMain.maxParticles = 32;
            var sEm = sparkles.emission;
            sEm.enabled = true;
            sEm.rateOverTime = 0f;
            var sShape = sparkles.shape;
            sShape.enabled = true;
            sShape.shapeType = ParticleSystemShapeType.Circle;
            sShape.radius = 1.45f;
            sShape.radiusThickness = 0.30f;
            var sSize = sparkles.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, _curveQuickOut);
            var sCol = sparkles.colorOverLifetime;
            sCol.enabled = true;
            sCol.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);
            var sRot = sparkles.rotationOverLifetime;
            sRot.enabled = true;
            sRot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            ConfigureParticleRenderer(sparkles, MatFactory.ParticleAdditive(FXTextures.Spark), 0.12f);

            rootGo.SetActive(false);
            return new PortalEntry
            {
                Root = rootGo.transform,
                Hoop = hoopGo.transform,
                HoopRend = hoopGo.GetComponent<MeshRenderer>(),
                OuterDisc = outerGo.transform,
                OuterRend = outerGo.GetComponent<MeshRenderer>(),
                InnerDisc = innerGo.transform,
                InnerRend = innerGo.GetComponent<MeshRenderer>(),
                Sparkles = sparkles
            };
        }

        // =====================================================================================
        //  ATTACHED CONTINUOUS EMITTER HELPERS (Rocket smoke, Frost sparkles, Tornado base)
        // =====================================================================================

        public static ParticleSystem CreateRocketSmoke(Transform parent, Vector3 localPos)
        {
            EnsureCurves();
            bool best = IsBest;
            var ps = CreatePS("FX_RocketSmoke", parent);
            ps.transform.localPosition = localPos;

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.56f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.76f, 0.74f, 0.74f, 0.42f),
                new Color(0.90f, 0.88f, 0.86f, 0.52f));
            main.gravityModifier = -0.10f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = best ? 44 : 26;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = best ? 38f : 24f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.12f;
            shape.rotation = new Vector3(0f, 180f, 0f);

            if (RealGroundPuffs)
            {
                // One soft trail laid down by distance, not a row of dots.
                float thin = FX.RealThin;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.50f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.25f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.78f, 0.76f, 0.74f, 0.17f * thin),
                    new Color(0.92f, 0.90f, 0.88f, 0.25f * thin));
                main.maxParticles = best ? 72 : 48;
                em.rateOverTime = 0f;
                em.rateOverDistance = best ? 2.6f : 1.8f;
            }

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, _curvePuffGrow);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);

            ConfigureParticleRenderer(ps, MatFactory.ParticleAlpha(FXTextures.SoftPuff), 0.14f);
            DressPuffs(ps);
            return ps;
        }

        public static ParticleSystem CreateFrostSparkles(Transform parent)
        {
            EnsureCurves();
            bool best = IsBest;
            var ps = CreatePS("FX_FrostSparkles", parent);
            ps.transform.localPosition = new Vector3(0f, 0.15f, 0f);

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.65f, 0.96f, 1.00f, 0.90f),
                new Color(1.00f, 1.00f, 1.00f, 0.96f));
            main.gravityModifier = 0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = false;
            main.maxParticles = best ? 28 : 16;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = best ? 24f : 14f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.4f, 1.8f, 4.4f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, _curveQuickOut);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(_gradSparkleFade);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-3.5f, 3.5f);

            ConfigureParticleRenderer(ps, MatFactory.ParticleAdditive(FXTextures.Spark), 0.10f);
            return ps;
        }

        public static ParticleSystem CreateTornadoBaseDust(Transform parent)
        {
            EnsureCurves();
            bool best = IsBest;
            var ps = CreatePS("FX_TornadoDust", parent);
            ps.transform.localPosition = new Vector3(0f, 0.22f, 0f);

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.74f, 0.72f, 0.68f, 0.44f),
                new Color(0.86f, 0.85f, 0.82f, 0.54f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = false;
            main.maxParticles = best ? 36 : 22;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = best ? 32f : 20f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.35f;
            shape.radiusThickness = 0.45f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            if (RealGroundPuffs)
            {
                float thin = FX.RealThin;
                main.startSize = new ParticleSystem.MinMaxCurve(0.95f, 1.50f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.74f, 0.71f, 0.66f, 0.18f * thin),
                    new Color(0.86f, 0.84f, 0.80f, 0.27f * thin));
            }

            // Consistent Constant curves across all velocity axes prevent Unity curve-mode warnings.
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = 0f;
            vel.y = 1.6f;
            vel.z = 0f;
            vel.orbitalX = 0f;
            vel.orbitalY = 6.2f;
            vel.orbitalZ = 0f;
            vel.radial = 0.55f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, _curvePuffGrow);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);

            ConfigureParticleRenderer(ps, MatFactory.ParticleAlpha(FXTextures.SoftPuff), 0.14f);
            DressPuffs(ps);
            return ps;
        }

        public static ParticleSystem CreateTornadoDebris(Transform parent)
        {
            EnsureCurves();
            bool best = IsBest;
            var ps = CreatePS("FX_TornadoDebris", parent);
            ps.transform.localPosition = new Vector3(0f, 0.28f, 0f);

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.46f, 0.42f, 0.34f, 0.88f),
                new Color(0.62f, 0.58f, 0.44f, 0.92f));
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = false;
            main.maxParticles = best ? 28 : 16;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = best ? 24f : 14f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.25f;
            shape.radiusThickness = 0.55f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = 0f;
            vel.y = 3.1f;
            vel.z = 0f;
            vel.orbitalX = 0f;
            vel.orbitalY = 8.4f;
            vel.orbitalZ = 0f;
            vel.radial = 0.85f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, _curveTaper);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(_gradSoftFade);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-7f, 7f);

            ConfigureParticleRenderer(ps, MatFactory.ParticleAlpha(FXTextures.LeafFlake), 0.11f);
            return ps;
        }

        // =====================================================================================
        //  CENTRAL ZERO-ALLOCATION PER-FRAME TICK FOR ALL POOLED EFFECTS
        // =====================================================================================

        internal static void TickAll(float dt)
        {
            Camera cam = Camera.main;
            Quaternion camRot = cam != null ? cam.transform.rotation : Quaternion.identity;

            TickTurbos(dt, camRot);
            TickExplosions(dt, camRot);
            TickShockwaves(dt);
            TickGiants(dt);
            TickAfterimages(dt);
            TickPortals(dt);
        }

        static void TickTurbos(float dt, Quaternion camRot)
        {
            for (int i = 0; i < _turboPool.Length; i++)
            {
                if (!_turboPool[i].Active) continue;
                TurboEntry e = _turboPool[i];
                if (e.Root == null) { e.Active = false; _turboPool[i] = e; continue; }

                e.Age += dt;
                if (e.Car != null)
                {
                    Transform ct = e.Car.transform;
                    e.Root.position = ct.position;
                    e.Root.rotation = ct.rotation;
                    if (e.FlashQuad.gameObject.activeSelf)
                    {
                        e.FlashQuad.position = TurboPoint(e.Car);
                        e.FlashQuad.rotation = camRot;
                    }
                }

                float flashT = e.Age / 0.22f;
                if (flashT < 1f)
                {
                    float s = Mathf.Lerp(0.8f, 2.15f, 1f - (1f - flashT) * (1f - flashT));
                    e.FlashQuad.localScale = Vector3.one * s;
                    float camFade = CameraProximityFade(e.FlashQuad.position, 2.0f, 3.6f);
                    float a = (1f - flashT) * (1f - flashT) * 0.85f * camFade;
                    SetRendererColor(e.FlashRend, new Color(0.74f, 0.96f, 1f, a));
                }
                else if (e.FlashQuad.gameObject.activeSelf)
                {
                    e.FlashQuad.gameObject.SetActive(false);
                }

                if (e.Age >= e.Duration && !e.SpeedLines.IsAlive(true) && !e.ExhaustBurst.IsAlive(true))
                {
                    e.Active = false;
                    e.Car = null;
                    e.Root.gameObject.SetActive(false);
                }
                _turboPool[i] = e;
            }
        }

        static void TickExplosions(float dt, Quaternion camRot)
        {
            for (int i = 0; i < _explosionPool.Length; i++)
            {
                if (!_explosionPool[i].Active) continue;
                ExplosionEntry e = _explosionPool[i];
                if (e.Root == null) { e.Active = false; _explosionPool[i] = e; continue; }

                e.Age += dt;

                // Quick punchy core flash (0..0.18s).
                float flashT = e.Age / 0.18f;
                if (flashT < 1f)
                {
                    e.FlashQuad.rotation = camRot;
                    float s = Mathf.Lerp(1.0f, 3.0f, 1f - (1f - flashT) * (1f - flashT)) * e.Scale;
                    e.FlashQuad.localScale = Vector3.one * s;
                    float camFade = CameraProximityFade(e.Center, 2.4f, 4.4f);
                    float a = (1f - flashT) * (1f - flashT) * 0.90f * camFade;
                    SetRendererColor(e.FlashRend, new Color(1f, 0.92f, 0.60f, a));
                }
                else if (e.FlashQuad.gameObject.activeSelf)
                {
                    e.FlashQuad.gameObject.SetActive(false);
                }

                // Ground scorch ring: hold 2.2s, fade out smoothly over next 2.8s.
                const float scorchHold = 2.2f;
                const float scorchFade = 2.8f;
                const float scorchTotal = scorchHold + scorchFade;
                if (e.HasScorch)
                {
                    if (e.Age > scorchHold)
                    {
                        float f = Mathf.Clamp01((e.Age - scorchHold) / scorchFade);
                        float a = (1f - f * f) * 0.88f;
                        SetRendererColor(e.ScorchRend, new Color(1f, 1f, 1f, a));
                        if (f >= 1f)
                        {
                            e.HasScorch = false;
                            e.ScorchQuad.gameObject.SetActive(false);
                        }
                    }
                }

                bool particlesDone = !e.Fireball.IsAlive(true) && !e.Smoke.IsAlive(true) && !e.Sparks.IsAlive(true);
                if (particlesDone && (!e.HasScorch || e.Age >= scorchTotal))
                {
                    e.Active = false;
                    e.Root.gameObject.SetActive(false);
                }
                _explosionPool[i] = e;
            }
        }

        internal const float WaveSeconds = .5f;
        internal static float WaveRadius(float t, float max) =>
            Mathf.Lerp(.85f, max, 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 2.2f));

        static void TickShockwaves(float dt)
        {
            for (int i = 0; i < _shockwavePool.Length; i++)
            {
                if (!_shockwavePool[i].Active) continue;
                ShockwaveEntry e = _shockwavePool[i];
                if (e.Root == null) { e.Active = false; _shockwavePool[i] = e; continue; }

                e.Age += dt;
                float t = Mathf.Clamp01(e.Age / e.Duration);
                float radius = WaveRadius(t, e.MaxRadius);
                float fade = (1f - t) * (1f - t);

                if (t < 1f)
                {
                    // Flat expanding torus ring (fixed thin vertical height — never fills the screen).
                    e.TorusRing.localScale = new Vector3(radius, 0.36f * (1f - 0.4f * t), radius);
                    SetRendererColor(e.TorusRend, new Color(0.88f, 0.56f, 1.00f, 0.82f * fade));

                    // Ground-hugging soft ring ribbon.
                    float diam = radius * 2.08f;
                    e.GroundRing.localScale = new Vector3(diam, 1f, diam);
                    SetRendererColor(e.GroundRend, new Color(0.76f, 0.42f, 1.00f, 0.52f * fade));
                }
                else
                {
                    e.TorusRing.gameObject.SetActive(false);
                    e.GroundRing.gameObject.SetActive(false);
                }

                // Short vertical light pulse at the center (0..0.28s).
                float pt = e.Age / 0.28f;
                if (pt < 1f)
                {
                    float pEase = 1f - (1f - pt) * (1f - pt);
                    float pr = Mathf.Lerp(1.05f, 2.55f, pEase);
                    float ph = Mathf.Lerp(0.70f, 2.70f, pEase);
                    e.VerticalPulse.localScale = new Vector3(pr, ph, pr);
                    float camFade = CameraProximityFade(e.Origin + Vector3.up * 1.1f, 2.6f, 4.4f);
                    float pa = (1f - pt) * (1f - pt) * 0.46f * camFade;
                    SetRendererColor(e.VerticalRend, new Color(0.90f, 0.68f, 1.00f, pa));
                }
                else if (e.VerticalPulse.gameObject.activeSelf)
                {
                    e.VerticalPulse.gameObject.SetActive(false);
                }

                if (t >= 1f && pt >= 1f && !e.DustRing.IsAlive(true) && !e.Sparks.IsAlive(true))
                {
                    e.Active = false;
                    e.Root.gameObject.SetActive(false);
                }
                _shockwavePool[i] = e;
            }
        }

        static void TickGiants(float dt)
        {
            for (int i = 0; i < _giantPool.Length; i++)
            {
                if (!_giantPool[i].Active) continue;
                GiantEntry e = _giantPool[i];
                if (e.Root == null) { e.Active = false; _giantPool[i] = e; continue; }

                e.Age += dt;
                float t = Mathf.Clamp01(e.Age / e.Duration);
                if (t < 1f)
                {
                    float ease = 1f - (1f - t) * (1f - t);
                    float s = Mathf.Lerp(1.6f, e.MaxScale, ease);
                    e.RingQuad.localScale = new Vector3(s, 1f, s);
                    float camFade = CameraProximityFade(e.Origin, 1.5f, 3.2f);
                    float a = (1f - t) * (1f - t) * e.RingColor.a * camFade;
                    SetRendererColor(e.RingRend, new Color(e.RingColor.r, e.RingColor.g, e.RingColor.b, a));
                }
                else if (e.RingQuad.gameObject.activeSelf)
                {
                    e.RingQuad.gameObject.SetActive(false);
                }

                if (t >= 1f && !e.Puffs.IsAlive(true) && !e.Sparkles.IsAlive(true))
                {
                    e.Active = false;
                    e.Root.gameObject.SetActive(false);
                }
                _giantPool[i] = e;
            }
        }

        static void TickAfterimages(float dt)
        {
            for (int i = 0; i < _afterimagePool.Length; i++)
            {
                if (!_afterimagePool[i].Active) continue;
                AfterimageEntry e = _afterimagePool[i];
                if (e.Root == null) { e.Active = false; _afterimagePool[i] = e; continue; }

                e.Age += dt;
                float t = Mathf.Clamp01(e.Age / e.Duration);
                if (t >= 1f)
                {
                    e.Active = false;
                    e.Root.gameObject.SetActive(false);
                    _afterimagePool[i] = e;
                    continue;
                }

                float camFade = CameraProximityFade(e.Center, 2.8f, 4.4f);
                float a = (1f - t) * (1f - t) * 0.22f * camFade;
                Color col = new Color(e.Tint.r, e.Tint.g, e.Tint.b, a);
                for (int k = 0; k < e.UsedCount; k++)
                    SetRendererColor(e.Renderers[k], col);

                _afterimagePool[i] = e;
            }
        }

        static void TickPortals(float dt)
        {
            for (int i = 0; i < _portalPool.Length; i++)
            {
                if (!_portalPool[i].Active) continue;
                PortalEntry e = _portalPool[i];
                if (e.Root == null) { e.Active = false; _portalPool[i] = e; continue; }

                e.Age += dt;
                float t = Mathf.Clamp01(e.Age / e.Duration);
                if (t >= 1f && !e.Sparkles.IsAlive(true))
                {
                    e.Active = false;
                    e.Root.gameObject.SetActive(false);
                    _portalPool[i] = e;
                    continue;
                }

                // Brisk pop-open, hold, then shrink closed.
                float scale;
                float alphaEnv;
                if (t < 0.18f)
                {
                    float u = t / 0.18f;
                    scale = Mathf.Lerp(0.12f, 1.06f, 1f - (1f - u) * (1f - u));
                    alphaEnv = Mathf.Clamp01(u * 1.4f);
                }
                else if (t < 0.65f)
                {
                    scale = Mathf.Lerp(1.06f, 1.00f, (t - 0.18f) / 0.47f);
                    alphaEnv = 1f;
                }
                else
                {
                    float u = Mathf.Clamp01((t - 0.65f) / 0.35f);
                    scale = Mathf.Lerp(1.00f, 0.08f, u * u);
                    alphaEnv = 1f - u;
                }

                e.Hoop.localScale = Vector3.one * scale;
                e.OuterDisc.localScale = Vector3.one * (3.25f * scale);
                e.InnerDisc.localScale = Vector3.one * (2.15f * scale);
                e.OuterDisc.localRotation = Quaternion.Euler(0f, 0f, e.Age * 420f);
                e.InnerDisc.localRotation = Quaternion.Euler(0f, 0f, -e.Age * 290f);

                float camFade = CameraProximityFade(e.Center, 2.2f, 3.8f);
                float a = alphaEnv * camFade;
                SetRendererColor(e.HoopRend, new Color(e.Tint.r, e.Tint.g, e.Tint.b, 0.85f * a));
                SetRendererColor(e.OuterRend, new Color(e.Tint.r, e.Tint.g, e.Tint.b, 0.62f * a));
                SetRendererColor(e.InnerRend, new Color(0.92f, 0.96f, 1.00f, 0.50f * a));

                _portalPool[i] = e;
            }
        }

        // =====================================================================================
        //  SHARED BUILDER HELPERS
        // =====================================================================================

        static ParticleSystem CreatePS(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        /// <summary>
        /// Smoke, dust, snow and fire of a power-up: lumpy real puffs in the light of the place when the real look is
        /// on, otherwise the soft ball of 1.3. Called before every burst, because the pool outlives a level.
        /// </summary>
        static void DressPuffs(ParticleSystem ps, bool glowing = false)
        {
            bool real = RealLook.Active && LookSettings.Current != LookTier.Classic && FXTextures.HasRealPuffs;
            Material mat;
            if (real)
            {
                Color air = glowing ? Color.white : AirTint();
                mat = MatFactory.Puffs(air, glowing, glowing ? 5 : 0);
            }
            else mat = glowing ? MatFactory.ParticleAdditive(FXTextures.SoftPuff) : MatFactory.ParticleAlpha(FXTextures.SoftPuff);

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            if (rend.sharedMaterial == mat) return;
            rend.sharedMaterial = mat;
            if (real) FX.ConfigureRealPuffsSheet(ps, 0, 7);
            else
            {
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = false;
            }
        }

        /// <summary>
        /// Light of the place for things that are drawn without lighting; white unless the real look is on. Rounded,
        /// so that lightning does not make a new material for every flash.
        /// </summary>
        internal static Color AirTint()
        {
            if (!RealGroundPuffs) return Color.white;
            Color air = FX.RealAir();
            return new Color(Mathf.Round(air.r * 10f) * 0.1f, Mathf.Round(air.g * 10f) * 0.1f, Mathf.Round(air.b * 10f) * 0.1f, 1f);
        }

        static bool RealGroundPuffs
        {
            get { return RealLook.Active && LookSettings.Current != LookTier.Classic && FXTextures.HasRealPuffs; }
        }

        /// <summary>
        /// Dust that rolls outward along the ground. In the real look it floats just above the road and does not sink,
        /// so the road never cuts a straight edge through a puff, and its puffs are wide enough to join into one ring;
        /// otherwise it moves as in 1.3. Called before every burst, because the pool outlives a level.
        /// </summary>
        static void SettleGroundPuffs(ParticleSystem ps, float classicGravity, float minSize, float maxSize)
        {
            bool real = RealGroundPuffs;
            float wide = real ? 1.5f : 1f;
            var shape = ps.shape;
            shape.position = new Vector3(0f, real ? 0.68f : 0.14f, 0f);
            var main = ps.main;
            main.gravityModifier = real ? -0.05f : classicGravity;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize * wide, maxSize * wide);
        }

        static void ConfigureParticleRenderer(ParticleSystem ps, Material mat, float maxParticleSize)
        {
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.alignment = ParticleSystemRenderSpace.View;
            rend.maxParticleSize = maxParticleSize;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        static GameObject MakeFXMesh(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        /// <summary>Updates all active pooled power-up VFX once per frame without allocations.</summary>
        class PowerUpVFXRunner : MonoBehaviour
        {
            void Update()
            {
                TickAll(Time.deltaTime);
            }
        }
    }
}
