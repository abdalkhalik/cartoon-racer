using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>Visual material kicked up by a wheel contact patch.</summary>
    public enum WheelMaterialKind
    {
        AsphaltSmoke,
        DirtDust,
        SandRoosterTail,
        SnowPowder,
        IceSpray,
        MudClumps,
        GrassBits,
        VolcanoAsh,
        SugarSparkle,
        GreyGrit,
        CrystalDust,
        WaterSpray
    }

    /// <summary>
    /// Per-wheel surface-aware ground effects and skid-mark driver attached alongside
    /// <see cref="CarStatusFX"/>. Uses four pooled world-space emitters per car with struct
    /// EmitParams (zero per-frame allocations), strict live-particle budgets (max 40 in Balanced,
    /// 96 in Best), and AI distance LOD beyond 60 m. Visual only — never touches physics.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class WheelFX : MonoBehaviour
    {
        const int BalancedMaxLive = 40;
        const int BestMaxLive = 96;
        const int BalancedAiFarMaxLive = 16;
        const int BestAiFarMaxLive = 36;

        const float AiLodDistSq = 60f * 60f;
        const float AiSkidCullDistSq = 85f * 85f;
        const float AiParticleCullDistSq = 135f * 135f;
        const float GroundLossGrace = 0.06f;
        const float BrakeMarkMinSpeed = 25f / 3.6f;

        // Real-look per-car live dust particle caps & parameters (many overlapping <= 2.2 m puffs).
        const int RealBalancedPlayerDustCap = 72;
        const int RealBalancedRivalDustCap = 28;
        const int RealBestPlayerDustCap = 128;
        const int RealBestRivalDustCap = 48;
        const float RealMaxPuffSize = 2.15f;
        const float RealNearCamCullSq = 3.0f * 3.0f;
        const float RealEdgeSandBand = 1.6f;
        const float RealKerbBreakBand = 0.30f;
        const float RealWetTrackLength = 25.0f;
        const float RealWetDrySeconds = 9.0f;
        const float RealMaxGravelPerSec = 6.0f;
        static readonly Color RealSandBaseColor = new Color(0.78f, 0.68f, 0.53f, 1f);

        internal static readonly List<WheelFX> ActiveInstances = new List<WheelFX>(12);
        static readonly ParticleSystem.Particle[] RealCullBuf = new ParticleSystem.Particle[144];
        static float _nearestRivalFixedTime = -1f;
        static WheelFX _nearestRival0;
        static WheelFX _nearestRival1;
        static float _lensSplashCooldown;

        CarController _car;
        Transform _fxRoot;
        IdleParticles _idle;
        ParticleSystem _puffPS;
        ParticleSystem _chunkPS;
        ParticleSystem _flakePS;
        ParticleSystem _glintPS;
        bool _systemsBuilt;
        LookTier _configuredTier = LookTier.Classic;

        // Real-look pooled emitters (created lazily only when RealLook.Active).
        ParticleSystem _realDustPS;            // RealPuffs tiles 0..7: dust, smoke, snow powder, low mist
        ParticleSystem _realGravelPS;          // 3..8 cm dark mud/gravel clumps in bouncing arcs
        ParticleSystem _realWaterSplashPS;     // RealPuffs tiles 8..11: standing upward water splashes
        ParticleSystem _realWaterDropBurstPS;  // RealPuffs tiles 12..15: loose drop bursts & snow flakes
        Transform _gravelBouncePlane;
        bool _realSystemsBuilt;
        LookTier _realConfiguredTier = LookTier.Classic;

        readonly float[] _accumPuff = new float[4];
        readonly float[] _accumDetail = new float[4];
        readonly float[] _accumPuddleSplash = new float[4];
        readonly float[] _ungroundedTime = new float[4];
        readonly SkidStripState[] _skids = new SkidStripState[4];
        readonly SkidStripState[] _skidsRib2 = new SkidStripState[4];
        readonly WakeStripState[] _wakes = new WakeStripState[3]; // 0 = port chine, 1 = starboard chine, 2 = stern wash

        // Real-look per-wheel state (zero per-frame allocations).
        readonly float[] _accumRealDust = new float[4];
        readonly float[] _accumRealSmoke = new float[4];
        readonly bool[] _wheelInRealPuddle = new bool[4];
        readonly float[] _wheelRealSplashCooldown = new float[4];
        readonly float[] _realWetDist = new float[4];
        readonly float[] _realWetTime = new float[4];
        readonly bool[] _wheelWasOnKerb = new bool[4];
        readonly Vector3[] _lastWheelPos = new Vector3[4];
        readonly bool[] _hasLastWheelPos = new bool[4];
        float _accumRealGravel;
        float _realLongDriftTimer;
        int _wpHint = -1;
        float _accumBowSprayL;
        float _accumBowSprayR;
        float _accumRoosterPuff;
        float _accumRoosterDrop;
        float _carAirTime;
        float _airborneDuration;
        float _puddleContactTimer;
        float _wetTrackTimer;
        float _wetTrackDuration = 1.45f;
        Color _puddleSplashColor = new Color(0.76f, 0.92f, 1f, 0.85f);
        Color32 _puddleTrackColor = new Color32(20, 28, 36, 175);
        bool _puddleIsIce;

        static AnimationCurve _puffSizeCurve;
        static AnimationCurve _chunkSizeCurve;
        static AnimationCurve _glintSizeCurve;
        static Gradient _puffAlphaGrad;
        static Gradient _chunkAlphaGrad;
        static Gradient _glintAlphaGrad;

        static AnimationCurve _realDustSizeCurve;
        static Gradient _realDustAlphaGrad;
        static AnimationCurve _realSplashFanSizeCurve;
        static Gradient _realSplashFanAlphaGrad;
        static AnimationCurve _realDropBurstSizeCurve;
        static Gradient _realDropBurstAlphaGrad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRealStatics()
        {
            ActiveInstances.Clear();
            _nearestRivalFixedTime = -1f;
            _nearestRival0 = null;
            _nearestRival1 = null;
            _lensSplashCooldown = 0f;
            _realDustSizeCurve = null;
            _realDustAlphaGrad = null;
            _realSplashFanSizeCurve = null;
            _realSplashFanAlphaGrad = null;
            _realDropBurstSizeCurve = null;
            _realDropBurstAlphaGrad = null;
            RealLensDrops.ResetStatics();
        }

        static readonly Vector3[] CarFallbackLocal =
        {
            new Vector3(-0.88f, 0f,  1.30f),
            new Vector3( 0.88f, 0f,  1.30f),
            new Vector3(-0.92f, 0f, -1.34f),
            new Vector3( 0.92f, 0f, -1.34f)
        };

        static readonly Vector3[] TankFallbackLocal =
        {
            new Vector3(-1.00f, 0f,  1.15f),
            new Vector3( 1.00f, 0f,  1.15f),
            new Vector3(-1.00f, 0f, -1.15f),
            new Vector3( 1.00f, 0f, -1.15f)
        };

        static readonly Vector3[] BikeFallbackLocal =
        {
            new Vector3(0f, 0f,  1.20f),
            new Vector3(0f, 0f, -1.10f),
            Vector3.zero,
            Vector3.zero
        };

        static readonly Vector3[] BoatFallbackLocal =
        {
            new Vector3(-0.55f, 0f,  1.95f),
            new Vector3( 0.55f, 0f,  1.95f),
            new Vector3(-0.62f, 0f, -1.75f),
            new Vector3( 0.62f, 0f, -1.75f)
        };

        void Awake()
        {
            _car = GetComponent<CarController>();
        }

        void OnEnable()
        {
            if (!ActiveInstances.Contains(this))
                ActiveInstances.Add(this);
            SkidMarks.RegisterCar();
            WaterWakeMarks.RegisterBoat();
            if (_car != null)
                _car.OnRespawned += HandleRespawned;
        }

        void OnDisable()
        {
            ActiveInstances.Remove(this);
            if (ReferenceEquals(_nearestRival0, this)) _nearestRival0 = null;
            if (ReferenceEquals(_nearestRival1, this)) _nearestRival1 = null;
            if (_car != null)
                _car.OnRespawned -= HandleRespawned;
            ResetAllSkids();
            _airborneDuration = 0f;
            WaterWakeMarks.UnregisterBoat();
            SkidMarks.UnregisterCar();
            if (ActiveInstances.Count == 0)
                RealLensDrops.Cleanup();
        }

        void OnDestroy()
        {
            if (_fxRoot != null)
            {
                Destroy(_fxRoot.gameObject);
                _fxRoot = null;
            }
        }

        void HandleRespawned()
        {
            ResetAllSkids();
            _airborneDuration = 0f;
        }

        /// <summary>Triggers per-wheel puddle splash and short wet tyre tracks on Balanced and Best tiers.</summary>
        public void NotifyPuddleContact(Color splashColor, Color32 trackColor, bool isIce)
        {
            if (LookSettings.Current == LookTier.Classic) return;
            bool freshEntry = _puddleContactTimer <= 0.001f;
            _puddleContactTimer = 0.14f;
            _wetTrackDuration = isIce ? 0.95f : 1.45f;
            _wetTrackTimer = _wetTrackDuration;
            _puddleSplashColor = splashColor;
            _puddleTrackColor = trackColor;
            _puddleIsIce = isIce;
            if (freshEntry)
            {
                for (int w = 0; w < 4; w++)
                    _accumPuddleSplash[w] = 1.6f;
            }
        }

        void ResetAllSkids()
        {
            _carAirTime = 0f;
            _puddleContactTimer = 0f;
            _wetTrackTimer = 0f;
            _accumRealGravel = 0f;
            _realLongDriftTimer = 0f;
            for (int i = 0; i < 4; i++)
            {
                _skids[i].Reset();
                _skidsRib2[i].Reset();
                _accumPuff[i] = 0f;
                _accumDetail[i] = 0f;
                _accumPuddleSplash[i] = 0f;
                _ungroundedTime[i] = 0f;
                _accumRealDust[i] = 0f;
                _accumRealSmoke[i] = 0f;
                _wheelInRealPuddle[i] = false;
                _wheelRealSplashCooldown[i] = 0f;
                _realWetDist[i] = 0f;
                _realWetTime[i] = 0f;
                _wheelWasOnKerb[i] = false;
                _hasLastWheelPos[i] = false;
            }
            for (int w = 0; w < 3; w++)
                _wakes[w].Reset();
            _accumBowSprayL = 0f;
            _accumBowSprayR = 0f;
            _accumRoosterPuff = 0f;
            _accumRoosterDrop = 0f;
        }

        /// <summary>Makes the water drops on the camera while the race loads, not at the first splash.</summary>
        internal static void PrepareLensDrops() => RealLensDrops.Prepare();

        static void EnsureCurves()
        {
            if (_puffSizeCurve != null) return;

            _puffSizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f, 1.4f, 1.4f),
                new Keyframe(0.45f, 1.05f, 0.45f, 0.45f),
                new Keyframe(1f, 1.22f, 0.15f, 0.15f));

            _chunkSizeCurve = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.75f, 0.85f),
                new Keyframe(1f, 0.45f));

            _glintSizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.35f, 3.0f, 3.0f),
                new Keyframe(0.35f, 1.15f, 0f, 0f),
                new Keyframe(1f, 0.0f, -2.0f, -2.0f));

            _puffAlphaGrad = new Gradient();
            _puffAlphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.0f, 0f),
                    new GradientAlphaKey(1.0f, 0.09f),
                    new GradientAlphaKey(0.82f, 0.44f),
                    new GradientAlphaKey(0.0f, 1f)
                });

            _chunkAlphaGrad = new Gradient();
            _chunkAlphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(1.0f, 0f),
                    new GradientAlphaKey(0.95f, 0.68f),
                    new GradientAlphaKey(0.0f, 1f)
                });

            _glintAlphaGrad = new Gradient();
            _glintAlphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.0f, 0f),
                    new GradientAlphaKey(1.0f, 0.14f),
                    new GradientAlphaKey(0.85f, 0.50f),
                    new GradientAlphaKey(0.0f, 1f)
                });
        }

        void EnsureEmitters(LookTier tier)
        {
            if (!_systemsBuilt || _fxRoot == null)
            {
                EnsureCurves();
                var rootGo = new GameObject("WheelFX_Pool");
                rootGo.transform.SetParent(transform, false);
                _fxRoot = rootGo.transform;
                _idle = rootGo.AddComponent<IdleParticles>();

                _puffPS = BuildEmitter("Puffs", MatFactory.ParticleAlpha(FXTextures.SoftPuff),
                    0.28f, 2.8f, _puffSizeCurve, _puffAlphaGrad, 40, 0.15f);
                _chunkPS = BuildEmitter("Chunks", MatFactory.ParticleAlpha(FXTextures.Droplet),
                    2.4f, 0.60f, _chunkSizeCurve, _chunkAlphaGrad, 32, 0.12f);
                _flakePS = BuildEmitter("Flakes", MatFactory.ParticleAlpha(FXTextures.LeafFlake),
                    1.6f, 1.60f, _chunkSizeCurve, _chunkAlphaGrad, 32, 0.12f);
                _glintPS = BuildEmitter("Glints", MatFactory.ParticleAdditive(FXTextures.Droplet),
                    2.0f, 1.20f, _glintSizeCurve, _glintAlphaGrad, 24, 0.10f);

                _systemsBuilt = true;
            }

            if (_configuredTier != tier)
            {
                _configuredTier = tier;
                bool best = tier == LookTier.Best;
                SetMaxParticles(_puffPS, best ? 72 : BalancedMaxLive);
                SetMaxParticles(_chunkPS, best ? 56 : BalancedMaxLive);
                SetMaxParticles(_flakePS, best ? 56 : BalancedMaxLive);
                SetMaxParticles(_glintPS, best ? 44 : 24);
            }
        }

        ParticleSystem BuildEmitter(string emitterName, Material mat, float gravity, float drag,
                                    AnimationCurve sizeCurve, Gradient alphaGrad, int maxCount, float maxScreenSize)
        {
            var go = new GameObject(emitterName);
            go.transform.SetParent(_fxRoot, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = 0.6f;
            main.startSpeed = 0f;
            main.startSize = 0.5f;
            main.startRotation3D = false;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = maxCount;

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

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = false;

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = drag > 0f;
            limitVel.drag = drag;
            limitVel.multiplyDragByParticleSize = false;
            limitVel.multiplyDragByParticleVelocity = false;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.maxParticleSize = maxScreenSize;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;

            ps.Play();
            _idle.Add(ps);
            return ps;
        }

        static void SetMaxParticles(ParticleSystem ps, int maxCount)
        {
            if (ps == null) return;
            var main = ps.main;
            main.maxParticles = maxCount;
        }

        void ClearLiveParticles()
        {
            if (_systemsBuilt)
            {
                if (_puffPS != null) _puffPS.Clear();
                if (_chunkPS != null) _chunkPS.Clear();
                if (_flakePS != null) _flakePS.Clear();
                if (_glintPS != null) _glintPS.Clear();
            }
            if (_realSystemsBuilt)
            {
                if (_realDustPS != null) _realDustPS.Clear();
                if (_realGravelPS != null) _realGravelPS.Clear();
                if (_realWaterSplashPS != null) _realWaterSplashPS.Clear();
                if (_realWaterDropBurstPS != null) _realWaterDropBurstPS.Clear();
            }
        }

        void FixedUpdate()
        {
            if (!RealLook.Active || _car == null) return;
            LookTier tier = LookSettings.Current;
            if (tier == LookTier.Classic) return;
            if (_car.Vehicle == VehicleType.Plane || _car.Vehicle.IsWater()) return;

            UpdateNearestRivalsForFixedStep();
            if (!_car.IsPlayer && !ReferenceEquals(this, _nearestRival0) && !ReferenceEquals(this, _nearestRival1))
                return;

            float fdt = Time.fixedDeltaTime;
            if (_car.IsPlayer && _lensSplashCooldown > 0f)
                _lensSplashCooldown = Mathf.Max(0f, _lensSplashCooldown - fdt);

            if (!_car.IsGrounded || _car.GroundedWheels <= 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    _wheelInRealPuddle[i] = false;
                    if (_wheelRealSplashCooldown[i] > 0f)
                        _wheelRealSplashCooldown[i] = Mathf.Max(0f, _wheelRealSplashCooldown[i] - fdt);
                }
                return;
            }

            Vector3 carVel = _car.Body != null ? _car.Body.linearVelocity : (transform.forward * _car.ForwardSpeed);
            float groundSpeed = Mathf.Sqrt(carVel.x * carVel.x + carVel.z * carVel.z);

            bool[] wheelGrounded = _car.WheelGrounded;
            Vector3[] wheelPoints = _car.WheelPoint;
            Vector3[] wheelNormals = _car.WheelNormal;
            int wheelCount = _car.Vehicle == VehicleType.Bike ? 2 : 4;
            bool isBest = tier == LookTier.Best;

            bool playerWaterHit = false;
            Vector3 playerWaterPos = transform.position;

            for (int i = 0; i < wheelCount; i++)
            {
                if (_wheelRealSplashCooldown[i] > 0f)
                    _wheelRealSplashCooldown[i] = Mathf.Max(0f, _wheelRealSplashCooldown[i] - fdt);

                if (!wheelGrounded[i])
                {
                    _wheelInRealPuddle[i] = false;
                    continue;
                }

                Vector3 wp = wheelPoints[i];
                int puddleIdx;
                float depth01;
                bool inPuddle = RealLook.PuddleAt(wp, out puddleIdx, out depth01);
                bool wasIn = _wheelInRealPuddle[i];
                _wheelInRealPuddle[i] = inPuddle;

                if (!inPuddle) continue;

                _realWetDist[i] = RealWetTrackLength;
                _realWetTime[i] = RealWetDrySeconds;

                if (_car.IsPlayer)
                {
                    playerWaterHit = true;
                    playerWaterPos = wp;
                }

                if (groundSpeed < 2.2f) continue;

                bool freshEntry = !wasIn;
                if (!freshEntry && _wheelRealSplashCooldown[i] > 0f) continue;

                EnsureRealEmitters(tier);
                Vector3 normal = wheelNormals[i].sqrMagnitude > 0.01f ? wheelNormals[i] : Vector3.up;
                float speed01 = Mathf.Clamp01((groundSpeed - 2.2f) / 22.0f);
                float strength = Mathf.Clamp01(Mathf.Lerp(0.30f, 1.0f, speed01) * Mathf.Lerp(0.65f, 1.0f, depth01));

                EmitRealPuddleSplash(i, wp, normal, carVel, groundSpeed, speed01, isBest, freshEntry);
                RealLook.SplashPuddle(puddleIdx, freshEntry ? strength : strength * 0.45f);

                var grime = CarGrime.Of(_car);
                if (grime != null)
                {
                    grime.AddWet(freshEntry ? (0.14f + strength * 0.22f) : (0.04f * strength));
                    TrackTheme pt = WorldLook.CurrentTheme;
                    if (pt != TrackTheme.Glacier && pt != TrackTheme.RobotFactory
                        && pt != TrackTheme.NeonCity && pt != TrackTheme.CandyCanyon)
                    {
                        grime.AddMud(freshEntry ? (0.012f + strength * 0.018f) : (0.003f * strength));
                    }
                }

                _wheelRealSplashCooldown[i] = freshEntry ? 0.20f : 0.28f;
            }

            // Best-tier lens water drops when the player passes within 2 m of water in front of the camera.
            if (_car.IsPlayer && isBest && !FinishReplay.ReducedEffects && groundSpeed > 4.5f && _lensSplashCooldown <= 0f)
            {
                if (!playerWaterHit)
                {
                    Vector3 basePos = transform.position;
                    Vector3 right = transform.right;
                    Vector3 fwd = transform.forward;
                    int pIdx;
                    float pDepth;
                    Vector3 probeL = basePos - right * 1.85f;
                    Vector3 probeR = basePos + right * 1.85f;
                    Vector3 probeF = basePos + fwd * 1.85f;
                    if (RealLook.PuddleAt(probeL, out pIdx, out pDepth))
                    {
                        playerWaterHit = true;
                        playerWaterPos = probeL;
                    }
                    else if (RealLook.PuddleAt(probeR, out pIdx, out pDepth))
                    {
                        playerWaterHit = true;
                        playerWaterPos = probeR;
                    }
                    else if (RealLook.PuddleAt(probeF, out pIdx, out pDepth))
                    {
                        playerWaterHit = true;
                        playerWaterPos = probeF;
                    }
                }

                if (playerWaterHit)
                {
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        Vector3 toWater = playerWaterPos - cam.transform.position;
                        if (Vector3.Dot(toWater, cam.transform.forward) > 0.5f)
                        {
                            int count = Random.Range(3, 7); // 3 to 6 tiny drops for 1.2 s
                            RealLensDrops.Splash(cam, count);
                            _lensSplashCooldown = 0.85f;
                        }
                    }
                }
            }
        }

        static void UpdateNearestRivalsForFixedStep()
        {
            if (_nearestRivalFixedTime == Time.fixedTime) return;
            _nearestRivalFixedTime = Time.fixedTime;
            _nearestRival0 = null;
            _nearestRival1 = null;

            Vector3 refPos = Vector3.zero;
            bool hasRef = false;
            Camera cam = Camera.main;
            if (cam != null)
            {
                refPos = cam.transform.position;
                hasRef = true;
            }
            for (int i = 0; i < ActiveInstances.Count; i++)
            {
                var inst = ActiveInstances[i];
                if (inst != null && inst._car != null && inst._car.IsPlayer)
                {
                    refPos = inst.transform.position;
                    hasRef = true;
                    break;
                }
            }
            if (!hasRef) return;

            float d0 = float.MaxValue;
            float d1 = float.MaxValue;
            for (int i = 0; i < ActiveInstances.Count; i++)
            {
                var inst = ActiveInstances[i];
                if (inst == null || inst._car == null || inst._car.IsPlayer) continue;
                float sq = (inst.transform.position - refPos).sqrMagnitude;
                if (sq < d0)
                {
                    d1 = d0;
                    _nearestRival1 = _nearestRival0;
                    d0 = sq;
                    _nearestRival0 = inst;
                }
                else if (sq < d1)
                {
                    d1 = sq;
                    _nearestRival1 = inst;
                }
            }
        }

        void LateUpdate()
        {
            if (_car == null) return;

            LookTier tier = LookSettings.Current;
            if (tier == LookTier.Classic)
            {
                if (_configuredTier != LookTier.Classic)
                {
                    _configuredTier = LookTier.Classic;
                    ClearLiveParticles();
                    ResetAllSkids();
                }
                return;
            }

            // Planes fly in the air and never leave wheel spray or tyre tracks.
            if (_car.Vehicle == VehicleType.Plane)
            {
                ResetAllSkids();
                return;
            }

            // Nothing is emitted when the car is in the air; allow brief grace so 1-frame seam bumps do not cut ribbons.
            if (!_car.IsGrounded || _car.GroundedWheels <= 0)
            {
                float airDt = Mathf.Min(Time.deltaTime, 0.06f);
                _carAirTime += airDt;
                _airborneDuration += airDt;
                if (_carAirTime > GroundLossGrace)
                    ResetAllSkids();
                return;
            }
            float landedAfterAir = _airborneDuration;
            _carAirTime = 0f;
            _airborneDuration = 0f;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;
            if (dt > 0.06f) dt = 0.06f;

            bool inPuddle = _puddleContactTimer > 0f;
            float wetFade = _wetTrackTimer > 0f && _wetTrackDuration > 0.01f
                ? Mathf.Clamp01(_wetTrackTimer / _wetTrackDuration)
                : 0f;
            if (_puddleContactTimer > 0f) _puddleContactTimer = Mathf.Max(0f, _puddleContactTimer - dt);
            if (_wetTrackTimer > 0f) _wetTrackTimer = Mathf.Max(0f, _wetTrackTimer - dt);

            bool isBest = tier == LookTier.Best;

            // AI distance LOD (> 60 m reduces emission; very distant AI pauses particles/skids).
            float lodRateScale = 1f;
            bool allowParticles = true;
            bool allowSkids = true;
            int liveBudget = isBest ? BestMaxLive : BalancedMaxLive;

            if (!_car.IsPlayer)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 toCam = transform.position - cam.transform.position;
                    float sqrDist = toCam.sqrMagnitude;
                    if (sqrDist > AiParticleCullDistSq)
                    {
                        allowParticles = false;
                        allowSkids = false;
                    }
                    else if (sqrDist > AiLodDistSq)
                    {
                        lodRateScale = 0.25f;
                        liveBudget = isBest ? BestAiFarMaxLive : BalancedAiFarMaxLive;
                        if (sqrDist > AiSkidCullDistSq)
                            allowSkids = false;
                    }
                }
            }

            if (!allowParticles && !allowSkids)
            {
                ResetAllSkids();
                return;
            }

            EnsureEmitters(tier);

            float fwd = _car.ForwardSpeed;
            float lat = _car.LateralSpeed;
            float groundSpeed = Mathf.Sqrt(fwd * fwd + lat * lat);
            bool isWaterVehicle = _car.Vehicle.IsWater() || _car.InFord;
            if (_car.LandAirboat)
            {
                // The hull leaves a wash in the ford and no tyre marks on land.
                if (!isWaterVehicle)
                {
                    for (int j=0; j<_wakes.Length; ++j) _wakes[j].Reset();
                    return;
                }
                EndAllGroundedSkids();
            }

            if (isWaterVehicle)
            {
                if (RealLook.Active)
                {
                    UpdateRealWaterVehicleFX(dt, tier, isBest, allowParticles, allowSkids, lodRateScale,
                        fwd, lat, groundSpeed, landedAfterAir);
                    return;
                }
                UpdateWaterVehicleFX(dt, isBest, allowParticles, allowSkids, lodRateScale, liveBudget,
                    fwd, lat, groundSpeed, landedAfterAir);
                return;
            }

            if (RealLook.Active)
            {
                UpdateRealLookWheelFX(dt, tier, isBest, allowParticles, allowSkids, lodRateScale, fwd, lat, groundSpeed);
                return;
            }

            if (groundSpeed < 1.5f)
            {
                EndAllGroundedSkids();
                return;
            }

            float topSpeed = Mathf.Max(8f, _car.TopSpeed);
            float speedNorm = Mathf.Clamp01((groundSpeed - 1.5f) / (topSpeed * 0.85f));
            bool brakingHard = _car.ControlsEnabled && !_car.Frozen
                            && _car.Input.Throttle < -0.65f && fwd > BrakeMarkMinSpeed;
            bool handbraking = _car.ControlsEnabled && !_car.Frozen
                            && _car.Input.Handbrake && fwd > BrakeMarkMinSpeed;

            float fallbackSlipDeg = Mathf.Atan2(Mathf.Abs(lat), Mathf.Max(Mathf.Abs(fwd), 2.0f)) * Mathf.Rad2Deg;
            float rawFrontSlip = Mathf.Abs(_car.SlipFrontDeg);
            float rawRearSlip = Mathf.Abs(_car.SlipRearDeg);
            float frontSlipDeg = rawFrontSlip > 0.01f ? rawFrontSlip : fallbackSlipDeg * 0.75f;
            float rearSlipDeg = rawRearSlip > 0.01f ? rawRearSlip : fallbackSlipDeg;
            float frontGripUse = _car.GripUseFront > 0.01f ? _car.GripUseFront : (brakingHard ? 0.90f : Mathf.Clamp01(frontSlipDeg / 18f));
            float rearGripUse = _car.GripUseRear > 0.01f ? _car.GripUseRear : (_car.IsDrifting || handbraking ? 0.95f : Mathf.Clamp01(rearSlipDeg / 16f));

            TrackTheme theme = WorldLook.CurrentTheme;
            SurfaceType roadSurface = _car.Surface.Type;
            bool[] wheelGrounded = _car.WheelGrounded;
            Vector3[] wheelPoints = _car.WheelPoint;
            Vector3[] wheelNormals = _car.WheelNormal;
            bool[] wheelOffRoad = _car.WheelOffRoad;

            int liveCount = _puffPS.particleCount + _chunkPS.particleCount
                          + _flakePS.particleCount + _glintPS.particleCount;

            float scaleX = Mathf.Max(0.5f, transform.lossyScale.x);
            float scaleY = Mathf.Max(0.5f, transform.lossyScale.y);
            float skidHalfWidth = SkidHalfWidthFor(_car.Vehicle) * scaleX;
            Vector3 carForward = transform.forward;
            Vector3 carRight = transform.right;

            int wheelCount = _car.Vehicle == VehicleType.Bike ? 2 : 4;
            int firstWheel = isWaterVehicle ? 2 : 0;

            for (int i = firstWheel; i < wheelCount; i++)
            {
                bool grounded = wheelGrounded[i];
                if (!grounded)
                {
                    _ungroundedTime[i] += dt;
                    if (_ungroundedTime[i] > GroundLossGrace)
                        _skids[i].Reset();
                    _accumPuff[i] = 0f;
                    _accumDetail[i] = 0f;
                    continue;
                }
                _ungroundedTime[i] = 0f;

                bool isFront = _car.Vehicle == VehicleType.Bike ? (i == 0) : (i < 2);
                Vector3 normal = wheelNormals[i];
                if (normal.sqrMagnitude < 0.01f) normal = Vector3.up;
                Vector3 contactPos = ComputeContactPatch(i, wheelPoints[i], normal, scaleY);

                WheelMaterialKind matKind = ResolveMaterial(roadSurface, wheelOffRoad[i], theme, isWaterVehicle);

                float slipDeg = isFront ? frontSlipDeg : rearSlipDeg;
                float gripUse = isFront ? frontGripUse : rearGripUse;
                bool isLoose = IsLooseSurface(matKind, roadSurface, wheelOffRoad[i]);

                // Strict slide gating so straight driving at speed never lays skid marks or asphalt smoke:
                // lateral slip > 9 deg with grip use > 0.85, drifting, hard braking/handbrake > 25 km/h, or launch spin.
                bool lateralSlide = slipDeg > 9.0f && gripUse > 0.85f;
                bool driftSlide = _car.IsDrifting && !isFront;
                bool handbrakeSlide = handbraking && !isFront;
                bool launchSpin = !isFront && _car.ControlsEnabled && !_car.Frozen
                               && _car.Input.Throttle > 0.85f && fwd > 0.8f && fwd < 7.5f && gripUse > 0.88f;

                float fromLateral = lateralSlide
                    ? Mathf.Lerp(0.18f, 1.0f, Mathf.Clamp01((slipDeg - 9.0f) / 14.0f))
                      * Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01((gripUse - 0.85f) / 0.15f))
                    : 0f;
                float fromDrift = driftSlide
                    ? Mathf.Lerp(0.45f, 0.95f, Mathf.Clamp01(slipDeg / 22.0f))
                    : 0f;
                float brakeMag = brakingHard ? Mathf.Clamp01((-_car.Input.Throttle - 0.65f) / 0.35f) : 0f;
                float fromBrake = brakingHard
                    ? Mathf.Lerp(0.40f, 0.90f, brakeMag) * (isFront ? 0.85f : 0.95f)
                    : 0f;
                float fromHandbrake = handbrakeSlide ? 0.92f : 0f;
                float fromLaunch = launchSpin
                    ? Mathf.Lerp(0.35f, 0.65f, Mathf.Clamp01((gripUse - 0.88f) / 0.12f))
                    : 0f;

                float slideStrength = Mathf.Max(
                    Mathf.Max(fromLateral, fromDrift),
                    Mathf.Max(Mathf.Max(fromBrake, fromHandbrake), fromLaunch));

                // ---- 1. Pooled Tyre Marks ------------------------------------------------------
                bool wetActive = wetFade > 0.02f;
                bool skidEligible = allowSkids && !isWaterVehicle
                                 && roadSurface != SurfaceType.Water
                                 && roadSurface != SurfaceType.Cloud
                                 && (!isFront || brakingHard || wetActive || (lateralSlide && slipDeg > 13.0f));

                float skidAlpha = 0f;
                float wetAlpha = 0f;
                if (skidEligible && groundSpeed > 1.8f)
                {
                    float speedGate = Mathf.Clamp01((groundSpeed - 1.8f) / 3.2f);
                    float slideAlpha = slideStrength > 0.01f
                        ? Mathf.Clamp01(slideStrength * 0.84f) * speedGate
                        : 0f;
                    // On loose surfaces (sand, dirt, snow, mud) leave a subtle continuous rut (~0.25) whenever rolling.
                    float rutAlpha = (isLoose && !isFront) ? (0.25f * speedGate) : 0f;
                    skidAlpha = Mathf.Max(rutAlpha, slideAlpha);
                    if (wetActive)
                        wetAlpha = (_puddleIsIce ? 0.34f : 0.62f) * wetFade * speedGate;
                }

                if (wetAlpha > skidAlpha && wetAlpha > 0.04f)
                {
                    byte wetByte = (byte)Mathf.Clamp(Mathf.RoundToInt(wetAlpha * _puddleTrackColor.a), 0, 210);
                    Color32 wetMark = new Color32(_puddleTrackColor.r, _puddleTrackColor.g, _puddleTrackColor.b, wetByte);
                    SkidMarks.AddSample(ref _skids[i], contactPos, normal, skidHalfWidth, wetMark);
                }
                else if (skidAlpha > 0.04f)
                {
                    Color32 markColor = GetSkidColor(matKind, theme, skidAlpha);
                    SkidMarks.AddSample(ref _skids[i], contactPos, normal, skidHalfWidth, markColor);
                }
                else
                {
                    SkidMarks.EndStrip(ref _skids[i], true, contactPos, normal, skidHalfWidth, false);
                }

                // ---- 2. Surface-Aware Wheel Spray & Plumes ------------------------------------
                if (!allowParticles || liveCount >= liveBudget) continue;

                float sideSign = WheelSideSign(_car.Vehicle, i);
                if (inPuddle)
                {
                    liveCount = EmitPuddleSplash(i, isBest, dt, contactPos, normal, carForward, carRight, sideSign,
                        fwd, groundSpeed, speedNorm, lodRateScale, scaleY, liveCount, liveBudget);
                    if (liveCount >= liveBudget) continue;
                }

                liveCount = EmitWheelSpray(i, matKind, theme, isFront, isBest, dt,
                    contactPos, normal, carForward, carRight, sideSign,
                    fwd, groundSpeed, speedNorm, slideStrength, lodRateScale, scaleY,
                    liveCount, liveBudget);
            }
        }

        void UpdateWaterVehicleFX(float dt, bool isBest, bool allowParticles, bool allowWakes,
                                  float lodRateScale, int liveBudget,
                                  float fwd, float lat, float groundSpeed, float landedAfterAir)
        {
            // The hydrofoil always counts as a fast boat. Up on its wings only thin struts cut the water:
            // no bow spray and narrow foam lines.
            bool foils = _car.Visual != null && _car.Visual.Foils;
            bool isSpeedboat = _car.Vehicle == VehicleType.Speedboat || foils;
            float hullIn = foils ? 1f - _car.Visual.FoilRise01 : 1f;
            float scaleX = Mathf.Max(0.5f, transform.lossyScale.x);
            float scaleY = Mathf.Max(0.5f, transform.lossyScale.y);
            float topSpeed = Mathf.Max(10f, _car.TopSpeed);
            float speedNorm = Mathf.Clamp01((groundSpeed - 1.0f) / (topSpeed * 0.85f));

            Vector3 carForward = transform.forward;
            Vector3 carRight = transform.right;
            Vector3 flatFwd = new Vector3(carForward.x, 0f, carForward.z);
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Vector3 flatRight = new Vector3(flatFwd.z, 0f, -flatFwd.x);

            // Compute reliable water surface Y from grounded hull contact points.
            float waterY = transform.position.y - 0.35f * scaleY;
            bool[] wg = _car.WheelGrounded;
            Vector3[] wp = _car.WheelPoint;
            float sumY = 0f;
            int gCount = 0;
            for (int wi = 0; wi < 4; wi++)
            {
                if (wg[wi])
                {
                    sumY += wp[wi].y;
                    gCount++;
                }
            }
            if (gCount > 0) waterY = sumY / gCount;
            if (_car.InFord) waterY += .13f;

            Vector3 hullCenter = new Vector3(transform.position.x, waterY, transform.position.z);
            float hullHalfW = (isSpeedboat ? 0.82f : 0.72f) * scaleX * Mathf.Lerp(0.62f, 1f, hullIn);
            float sternBack = (isSpeedboat ? 2.05f : 1.78f) * scaleX;
            float bowFwd = (isSpeedboat ? 1.85f : 1.60f) * scaleX;

            Vector3 portStern = hullCenter - flatFwd * (sternBack * 0.78f) - flatRight * hullHalfW;
            Vector3 stbdStern = hullCenter - flatFwd * (sternBack * 0.78f) + flatRight * hullHalfW;
            Vector3 centerStern = hullCenter - flatFwd * sternBack;
            Vector3 portBow = hullCenter + flatFwd * bowFwd - flatRight * (hullHalfW * 0.82f);
            Vector3 stbdBow = hullCenter + flatFwd * bowFwd + flatRight * (hullHalfW * 0.82f);

            float wakeLife = isSpeedboat ? 4.2f : 3.4f;
            float sideWakeHalfW = (isSpeedboat ? 0.44f : 0.36f) * scaleX * Mathf.Lerp(0.38f, 1f, hullIn);
            float centerWakeHalfW = (isSpeedboat ? 0.78f : 0.62f) * scaleX * Mathf.Lerp(0.55f, 1f, hullIn);
            float sideExpand = isSpeedboat ? 0.56f : 0.40f;
            float centerExpand = isSpeedboat ? 0.32f : 0.24f;

            // ---- 1. Pooled White Foam Wake Ribbons (fading over a few seconds) ----
            if (allowWakes && groundSpeed > 1.2f)
            {
                float wakeGate = Mathf.Clamp01((groundSpeed - 1.2f) / 4.2f);
                byte sideAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(95f, 228f, speedNorm) * wakeGate), 0, 235);
                byte centerAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(70f, 190f, speedNorm) * wakeGate), 0, 210);

                Color32 sideCol = new Color32(244, 250, 255, sideAlpha);
                Color32 centerCol = new Color32(236, 248, 255, centerAlpha);

                WaterWakeMarks.AddSample(ref _wakes[0], portStern, sideWakeHalfW, sideCol, wakeLife, sideExpand);
                WaterWakeMarks.AddSample(ref _wakes[1], stbdStern, sideWakeHalfW, sideCol, wakeLife, sideExpand);
                WaterWakeMarks.AddSample(ref _wakes[2], centerStern, centerWakeHalfW, centerCol, wakeLife * 0.85f, centerExpand);
            }
            else
            {
                WaterWakeMarks.EndStrip(ref _wakes[0], portStern, sideWakeHalfW, wakeLife, sideExpand);
                WaterWakeMarks.EndStrip(ref _wakes[1], stbdStern, sideWakeHalfW, wakeLife, sideExpand);
                WaterWakeMarks.EndStrip(ref _wakes[2], centerStern, centerWakeHalfW, wakeLife * 0.85f, centerExpand);
            }

            if (!allowParticles) return;

            int liveCount = _puffPS.particleCount + _chunkPS.particleCount
                          + _flakePS.particleCount + _glintPS.particleCount;

            // ---- 2. Jump Landing Splash Burst ----
            if (landedAfterAir >= 0.16f)
            {
                float impact = Mathf.Clamp01((landedAfterAir - 0.14f) / 0.55f);
                int burstBudget = Mathf.Max(liveBudget + 18, 48);
                liveCount = EmitBoatLandingSplash(hullCenter, flatFwd, flatRight, hullHalfW, bowFwd, sternBack,
                    fwd, impact, isBest, isSpeedboat, scaleY, liveCount, burstBudget);
            }

            if (groundSpeed < 2.2f || liveCount >= liveBudget) return;

            float tierScale = (isBest ? 1.55f : 1.0f) * lodRateScale;
            float turnBias = Mathf.Clamp(lat / 8.5f, -1f, 1f);

            // ---- 3. Bow Spray (port & starboard hull bow sheets + droplets) ----
            float bowIntensity = Mathf.Clamp01((groundSpeed - 2.2f) / (topSpeed * 0.72f)) * (isSpeedboat ? 1.25f : 0.92f) * hullIn;
            float portBoost = 1f + Mathf.Max(0f, -turnBias) * 0.75f;
            float stbdBoost = 1f + Mathf.Max(0f,  turnBias) * 0.75f;

            liveCount = EmitBowSpraySide(ref _accumBowSprayL, portBow, flatFwd, -flatRight,
                fwd, bowIntensity * portBoost, speedNorm, tierScale, isBest, isSpeedboat, scaleY, liveCount, liveBudget);
            liveCount = EmitBowSpraySide(ref _accumBowSprayR, stbdBow, flatFwd,  flatRight,
                fwd, bowIntensity * stbdBoost, speedNorm, tierScale, isBest, isSpeedboat, scaleY, liveCount, liveBudget);

            if (liveCount >= liveBudget) return;

            // ---- 4. Stern Rooster Tail (prominent on Speedboats, growing with speed!) ----
            liveCount = EmitSternRoosterTail(centerStern, flatFwd, flatRight,
                fwd, speedNorm, tierScale * Mathf.Lerp(FoilSpray, 1f, hullIn), isBest, isSpeedboat, scaleY, liveCount, liveBudget);
        }

        const float FoilSpray = 0.25f;   // what is left behind the stern while a hydrofoil flies on its wings

        int EmitBowSpraySide(ref float accum, Vector3 bowPos, Vector3 flatFwd, Vector3 outDir,
                             float forwardSpeed, float intensity, float speedNorm, float tierScale,
                             bool isBest, bool isSpeedboat, float scaleY, int liveCount, int liveBudget)
        {
            if (intensity < 0.08f || liveCount >= liveBudget) return liveCount;

            float rate = (isSpeedboat ? 18f : 12f) * intensity * tierScale;
            accum += rate * Mathf.Min(Time.deltaTime, 0.06f);
            int toEmit = (int)accum;
            if (toEmit > 3) toEmit = 3;
            if (toEmit <= 0) return liveCount;
            accum -= toEmit;

            Vector3 inherit = flatFwd * (forwardSpeed * 0.24f);
            for (int k = 0; k < toEmit && liveCount < liveBudget; k++)
            {
                // White arching water droplets fanning cleanly outward from the bow chine.
                var epDrop = new ParticleSystem.EmitParams();
                epDrop.position = bowPos + (outDir * Random.Range(0.05f, 0.22f) + Vector3.up * 0.14f) * scaleY;
                epDrop.velocity = inherit
                                + outDir * (Random.Range(2.4f, 4.6f) + speedNorm * (isSpeedboat ? 2.6f : 1.5f))
                                + Vector3.up * (Random.Range(1.2f, 2.5f) + speedNorm * (isSpeedboat ? 1.6f : 0.9f))
                                - flatFwd * Random.Range(0.8f, 2.2f);
                epDrop.startSize = Random.Range(0.16f, 0.28f) * scaleY;
                epDrop.startLifetime = Random.Range(0.32f, 0.54f);
                epDrop.startColor = Vary(new Color(0.92f, 0.98f, 1.00f, 0.90f), 0.03f);
                epDrop.rotation = Random.Range(0f, 360f);
                epDrop.angularVelocity = Random.Range(-220f, 220f);
                _chunkPS.Emit(epDrop, 1);
                liveCount++;

                // Soft billowy spray mist sheet hugging the bow wave.
                if (k == 0 && liveCount < liveBudget)
                {
                    var epPuff = new ParticleSystem.EmitParams();
                    epPuff.position = bowPos + (outDir * Random.Range(0.10f, 0.28f) + Vector3.up * 0.16f) * scaleY;
                    epPuff.velocity = inherit
                                    + outDir * (Random.Range(1.6f, 3.2f) + speedNorm * 1.4f)
                                    + Vector3.up * (Random.Range(0.6f, 1.4f) + speedNorm * 0.8f)
                                    - flatFwd * Random.Range(0.6f, 1.8f);
                    epPuff.startSize = Random.Range(0.42f, 0.68f) * (0.85f + speedNorm * 0.35f) * scaleY;
                    epPuff.startLifetime = Random.Range(0.38f, 0.62f);
                    epPuff.startColor = Vary(new Color(0.93f, 0.98f, 1.00f, Mathf.Lerp(0.40f, 0.72f, speedNorm)), 0.03f);
                    epPuff.rotation = Random.Range(0f, 360f);
                    epPuff.angularVelocity = Random.Range(-140f, 140f);
                    _puffPS.Emit(epPuff, 1);
                    liveCount++;
                }
            }

            return liveCount;
        }

        int EmitSternRoosterTail(Vector3 sternPos, Vector3 flatFwd, Vector3 flatRight,
                                 float forwardSpeed, float speedNorm, float tierScale,
                                 bool isBest, bool isSpeedboat, float scaleY, int liveCount, int liveBudget)
        {
            float dt = Mathf.Min(Time.deltaTime, 0.06f);
            // The speed power: every boat throws up the high tail of a speedboat, a good deal thicker than usual.
            bool boosted = _car.BoostTimer > 0f && tierScale > 0f;
            if (boosted)
            {
                isSpeedboat = true;
                speedNorm = Mathf.Max(speedNorm, 0.95f);
                tierScale *= 1.7f;
            }
            float jetStrength = isSpeedboat
                ? Mathf.Pow(Mathf.Clamp01((speedNorm - 0.08f) / 0.92f), 1.15f)
                : Mathf.Clamp01(speedNorm * 0.62f);
            if (jetStrength < 0.06f) return liveCount;

            float puffRate = (isSpeedboat ? 28f : 11f) * jetStrength * tierScale;
            float dropRate = (isSpeedboat ? 34f : 13f) * jetStrength * tierScale;
            Vector3 backDir = -flatFwd;
            // At full speed the usual spray is spread over 20 m behind the boat. The boosted tail stays with it.
            Vector3 inherit = flatFwd * (forwardSpeed * (boosted ? 0.80f : 0.14f));

            // Tall frothy spray plume arching up behind the stern!
            _accumRoosterPuff += puffRate * dt;
            int puffCount = (int)_accumRoosterPuff;
            if (puffCount > 3) puffCount = 3;
            if (puffCount > 0)
            {
                _accumRoosterPuff -= puffCount;
                for (int p = 0; p < puffCount && liveCount < liveBudget; p++)
                {
                    float backSpd = isSpeedboat
                        ? Mathf.Lerp(2.4f, 8.8f, jetStrength) * Random.Range(0.85f, 1.18f)
                        : Mathf.Lerp(1.4f, 3.6f, jetStrength) * Random.Range(0.82f, 1.15f);
                    float upSpd = isSpeedboat
                        ? Mathf.Lerp(1.4f, 6.2f, jetStrength) * Random.Range(0.84f, 1.16f)
                        : Mathf.Lerp(0.55f, 1.85f, jetStrength) * Random.Range(0.82f, 1.15f);
                    float latSpread = isSpeedboat ? 0.55f : 0.85f;

                    var ep = new ParticleSystem.EmitParams();
                    ep.position = sternPos + (backDir * Random.Range(0.05f, 0.35f)
                                            + flatRight * Random.Range(-0.18f, 0.18f)
                                            + Vector3.up * Random.Range(0.14f, 0.34f)) * scaleY;
                    ep.velocity = inherit + backDir * backSpd + Vector3.up * upSpd + flatRight * Random.Range(-latSpread, latSpread);
                    ep.startSize = (isSpeedboat ? Mathf.Lerp(0.46f, 0.92f, jetStrength) : Mathf.Lerp(0.38f, 0.62f, jetStrength))
                                 * Random.Range(0.84f, 1.16f) * scaleY;
                    ep.startLifetime = (isSpeedboat ? Mathf.Lerp(0.42f, 0.72f, jetStrength) : 0.48f) * Random.Range(0.85f, 1.15f);
                    ep.startColor = Vary(new Color(0.95f, 0.99f, 1.00f, Mathf.Lerp(0.52f, 0.86f, jetStrength)), 0.03f);
                    ep.rotation = Random.Range(0f, 360f);
                    ep.angularVelocity = Random.Range(-150f, 150f);
                    _puffPS.Emit(ep, 1);
                    liveCount++;
                }
            }

            // Crisp sunlit water droplets & glints soaring at the crest of the rooster tail.
            _accumRoosterDrop += dropRate * dt;
            int dropCount = (int)_accumRoosterDrop;
            if (dropCount > 3) dropCount = 3;
            if (dropCount > 0)
            {
                _accumRoosterDrop -= dropCount;
                for (int d = 0; d < dropCount && liveCount < liveBudget; d++)
                {
                    float backSpd = isSpeedboat
                        ? Mathf.Lerp(3.2f, 10.2f, jetStrength) * Random.Range(0.85f, 1.20f)
                        : Mathf.Lerp(1.8f, 4.4f, jetStrength) * Random.Range(0.85f, 1.15f);
                    float upSpd = isSpeedboat
                        ? Mathf.Lerp(2.2f, 7.6f, jetStrength) * Random.Range(0.86f, 1.18f)
                        : Mathf.Lerp(1.1f, 2.8f, jetStrength) * Random.Range(0.85f, 1.15f);
                    float latSpread = isSpeedboat ? 0.85f : 1.05f;

                    bool sparkle = isSpeedboat && isBest && jetStrength > 0.45f && (d == 0) && Random.value < 0.42f;
                    ParticleSystem targetPs = sparkle ? _glintPS : _chunkPS;

                    var ep = new ParticleSystem.EmitParams();
                    ep.position = sternPos + (backDir * Random.Range(0.05f, 0.30f)
                                            + flatRight * Random.Range(-0.16f, 0.16f)
                                            + Vector3.up * 0.22f) * scaleY;
                    ep.velocity = inherit + backDir * backSpd + Vector3.up * upSpd + flatRight * Random.Range(-latSpread, latSpread);
                    ep.startSize = (sparkle ? Random.Range(0.18f, 0.28f) : Random.Range(0.18f, 0.32f)) * scaleY;
                    ep.startLifetime = sparkle ? Random.Range(0.28f, 0.46f) : Random.Range(0.40f, 0.68f);
                    ep.startColor = sparkle
                        ? new Color(1.00f, 1.00f, 1.00f, 0.92f)
                        : Vary(new Color(0.90f, 0.97f, 1.00f, 0.92f), 0.03f);
                    ep.rotation = Random.Range(0f, 360f);
                    ep.angularVelocity = Random.Range(-280f, 280f);
                    targetPs.Emit(ep, 1);
                    liveCount++;
                }
            }

            return liveCount;
        }

        int EmitBoatLandingSplash(Vector3 hullCenter, Vector3 flatFwd, Vector3 flatRight,
                                  float hullHalfW, float bowFwd, float sternBack,
                                  float forwardSpeed, float impact, bool isBest, bool isSpeedboat,
                                  float scaleY, int liveCount, int burstBudget)
        {
            int puffTotal = Mathf.RoundToInt(Mathf.Lerp(7f, isBest ? 16f : 11f, impact));
            int dropTotal = Mathf.RoundToInt(Mathf.Lerp(10f, isBest ? 24f : 16f, impact));
            Vector3 inherit = flatFwd * (forwardSpeed * 0.20f);
            float scaleBoost = (isSpeedboat ? 1.20f : 1.00f) * Mathf.Lerp(0.85f, 1.45f, impact);

            // Ring of billowy white foam clouds bursting outward around the entire hull perimeter.
            for (int p = 0; p < puffTotal && liveCount < burstBudget; p++)
            {
                float ang = (p / (float)puffTotal) * (Mathf.PI * 2f) + Random.Range(-0.18f, 0.18f);
                Vector3 radDir = flatRight * Mathf.Cos(ang) + flatFwd * Mathf.Sin(ang);
                float rx = Mathf.Cos(ang) * hullHalfW * 1.15f;
                float rz = Mathf.Sin(ang) * ((bowFwd + sternBack) * 0.42f);
                Vector3 pos = hullCenter + flatRight * rx + flatFwd * rz + Vector3.up * (0.18f * scaleY);

                var ep = new ParticleSystem.EmitParams();
                ep.position = pos;
                ep.velocity = inherit
                            + radDir * (Random.Range(2.4f, 5.2f) * scaleBoost)
                            + Vector3.up * (Random.Range(1.8f, 4.2f) * scaleBoost);
                ep.startSize = Random.Range(0.55f, 0.98f) * scaleBoost * scaleY;
                ep.startLifetime = Random.Range(0.48f, 0.85f);
                ep.startColor = Vary(new Color(0.95f, 0.99f, 1.00f, 0.88f), 0.03f);
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = Random.Range(-180f, 180f);
                _puffPS.Emit(ep, 1);
                liveCount++;
            }

            // Crown of high-arcing splash droplets + bright glints bursting skyward on splashdown.
            for (int d = 0; d < dropTotal && liveCount < burstBudget; d++)
            {
                float ang = (d / (float)dropTotal) * (Mathf.PI * 2f) + Random.Range(-0.15f, 0.15f);
                Vector3 radDir = flatRight * Mathf.Cos(ang) + flatFwd * Mathf.Sin(ang);
                float rx = Mathf.Cos(ang) * hullHalfW * 1.05f;
                float rz = Mathf.Sin(ang) * ((bowFwd + sternBack) * 0.40f);
                Vector3 pos = hullCenter + flatRight * rx + flatFwd * rz + Vector3.up * (0.22f * scaleY);

                bool glint = (d % 4) == 0 && isBest;
                ParticleSystem targetPs = glint ? _glintPS : _chunkPS;

                var ep = new ParticleSystem.EmitParams();
                ep.position = pos;
                ep.velocity = inherit
                            + radDir * (Random.Range(2.8f, 6.4f) * scaleBoost)
                            + Vector3.up * (Random.Range(3.2f, 6.8f) * scaleBoost);
                ep.startSize = Random.Range(0.18f, 0.34f) * scaleY;
                ep.startLifetime = Random.Range(0.45f, 0.78f);
                ep.startColor = Vary(new Color(0.92f, 0.98f, 1.00f, 0.94f), 0.03f);
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = Random.Range(-300f, 300f);
                targetPs.Emit(ep, 1);
                liveCount++;
            }

            return liveCount;
        }

        void EndAllGroundedSkids()
        {
            if (_car == null) return;
            bool[] wheelGrounded = _car.WheelGrounded;
            Vector3[] wheelPoints = _car.WheelPoint;
            Vector3[] wheelNormals = _car.WheelNormal;
            float scaleX = Mathf.Max(0.5f, transform.lossyScale.x);
            float scaleY = Mathf.Max(0.5f, transform.lossyScale.y);
            float halfW = SkidHalfWidthFor(_car.Vehicle) * scaleX;

            for (int i = 0; i < 4; i++)
            {
                Vector3 n = wheelNormals[i].sqrMagnitude > 0.01f ? wheelNormals[i] : Vector3.up;
                Vector3 p = wheelGrounded[i] ? ComputeContactPatch(i, wheelPoints[i], n, scaleY) : _skids[i].LastPos;
                if (_skids[i].Active)
                    SkidMarks.EndStrip(ref _skids[i], wheelGrounded[i], p, n, halfW, true);
                if (_skidsRib2[i].Active)
                    SkidMarks.EndStrip(ref _skidsRib2[i], wheelGrounded[i], p, n, halfW, true);
            }
        }

        Vector3 ComputeContactPatch(int wheelIndex, Vector3 physicsPoint, Vector3 normal, float scaleY)
        {
            // The rollers of a tank are pairs on one axle in the middle: its marks belong under the two tracks.
            Transform visualWheel = null;
            if (_car.Vehicle != VehicleType.Tank && _car.Visual != null && _car.Visual.Wheels != null
                && wheelIndex < _car.Visual.Wheels.Length)
                visualWheel = _car.Visual.Wheels[wheelIndex];

            Vector3 anchor;
            if (visualWheel != null)
            {
                anchor = visualWheel.position;
            }
            else
            {
                Vector3[] table = FallbackTableFor(_car.Vehicle);
                Vector3 localPt = table[wheelIndex];
                localPt.y = CarVisualBuilder.WheelRadius;
                anchor = transform.TransformPoint(localPt);
            }

            // Project the interpolated visual wheel onto the physics contact plane so effects move
            // smoothly at display framerate while sitting squarely on slopes and bumps.
            float distToPlane = Vector3.Dot(anchor - physicsPoint, normal);
            float maxOffset = CarVisualBuilder.WheelRadius * scaleY * 2.4f;
            if (distToPlane > -0.4f && distToPlane < maxOffset)
                return anchor - normal * distToPlane;

            return anchor - normal * (CarVisualBuilder.WheelRadius * scaleY);
        }

        static Vector3[] FallbackTableFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Tank: return TankFallbackLocal;
                case VehicleType.Bike: return BikeFallbackLocal;
                case VehicleType.Boat:
                case VehicleType.Speedboat: return BoatFallbackLocal;
                default: return CarFallbackLocal;
            }
        }

        static float SkidHalfWidthFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return 0.13f;
                case VehicleType.Tank: return 0.34f;
                default: return 0.21f;
            }
        }

        static float WheelSideSign(VehicleType vehicle, int index)
        {
            if (vehicle == VehicleType.Bike) return Random.value > 0.5f ? 1f : -1f;
            return (index & 1) == 0 ? -1f : 1f;
        }

        int EmitPuddleSplash(int wheelIndex, bool isBest, float dt,
                             Vector3 contactPos, Vector3 normal,
                             Vector3 carForward, Vector3 carRight, float sideSign,
                             float forwardSpeed, float groundSpeed, float speedNorm,
                             float lodScale, float scaleY, int liveCount, int liveBudget)
        {
            if (groundSpeed < 2.0f) return liveCount;

            float speedFactor = Mathf.Clamp01((groundSpeed - 1.5f) / 14f);
            float rate = (isBest ? 24f : 15f) * (0.45f + speedFactor * 0.85f) * lodScale;
            _accumPuddleSplash[wheelIndex] += rate * dt;
            int toEmit = (int)_accumPuddleSplash[wheelIndex];
            if (toEmit > 3) toEmit = 3;
            if (toEmit <= 0) return liveCount;
            _accumPuddleSplash[wheelIndex] -= toEmit;

            Vector3 backDir = Vector3.ProjectOnPlane(-carForward, normal);
            if (backDir.sqrMagnitude < 1e-4f) backDir = -carForward;
            backDir.Normalize();
            Vector3 outDir = Vector3.ProjectOnPlane(carRight * sideSign, normal);
            if (outDir.sqrMagnitude < 1e-4f) outDir = carRight * sideSign;
            outDir.Normalize();
            Vector3 inheritVel = carForward * (forwardSpeed * 0.14f);

            for (int k = 0; k < toEmit && liveCount < liveBudget; k++)
            {
                // 1. Arcing liquid droplets (or ice shards/glints on Glacier)
                ParticleSystem dropPs = _puddleIsIce && (k & 1) == 1 ? _glintPS : _chunkPS;
                Color dropCol = Vary(_puddleSplashColor, 0.06f);
                dropCol.a = Mathf.Clamp(_puddleSplashColor.a, 0.55f, 0.96f);

                var epDrop = new ParticleSystem.EmitParams();
                epDrop.position = contactPos + (outDir * Random.Range(0.05f, 0.22f) + normal * 0.08f) * scaleY;
                epDrop.velocity = inheritVel
                                + outDir * Random.Range(1.8f, 3.8f)
                                + normal * (Random.Range(1.5f, 3.0f) + speedNorm * 1.1f)
                                + backDir * Random.Range(0.7f, 2.2f);
                epDrop.startSize = Random.Range(0.14f, 0.25f) * scaleY;
                epDrop.startLifetime = Random.Range(0.30f, 0.52f);
                epDrop.startColor = dropCol;
                epDrop.rotation = Random.Range(0f, 360f);
                epDrop.angularVelocity = Random.Range(-260f, 260f);
                dropPs.Emit(epDrop, 1);
                liveCount++;

                // 2. Low spray mist hugging the wheel arch
                if (k == 0 && liveCount < liveBudget)
                {
                    Color sprayCol = Palette.Lighter(_puddleSplashColor, 0.18f);
                    sprayCol.a = Mathf.Clamp(_puddleSplashColor.a * 0.62f, 0.28f, 0.65f);

                    var epSpray = new ParticleSystem.EmitParams();
                    epSpray.position = contactPos + (outDir * Random.Range(0.04f, 0.18f) + backDir * 0.12f + normal * 0.09f) * scaleY;
                    epSpray.velocity = inheritVel
                                     + outDir * Random.Range(1.0f, 2.4f)
                                     + normal * Random.Range(0.45f, 0.95f)
                                     + backDir * Random.Range(0.9f, 2.1f);
                    epSpray.startSize = Random.Range(0.36f, 0.58f) * scaleY;
                    epSpray.startLifetime = Random.Range(0.36f, 0.56f);
                    epSpray.startColor = sprayCol;
                    epSpray.rotation = Random.Range(0f, 360f);
                    epSpray.angularVelocity = Random.Range(-140f, 140f);
                    _puffPS.Emit(epSpray, 1);
                    liveCount++;
                }
            }

            return liveCount;
        }

        int EmitWheelSpray(int wheelIndex, WheelMaterialKind kind, TrackTheme theme,
                           bool isFront, bool isBest, float dt,
                           Vector3 contactPos, Vector3 normal,
                           Vector3 carForward, Vector3 carRight, float sideSign,
                           float forwardSpeed, float groundSpeed, float speedNorm, float slipIntensity,
                           float lodScale, float scaleY, int liveCount, int liveBudget)
        {
            float axleWeight = isFront ? 0.52f : 1.0f;
            float intensity;

            if (kind == WheelMaterialKind.AsphaltSmoke)
            {
                // Asphalt only gives tyre smoke when truly sliding, drifting or braking hard.
                if (slipIntensity < 0.15f || groundSpeed < 4.2f) return liveCount;
                float smokeFactor = Mathf.Clamp01((slipIntensity - 0.12f) / 0.72f);
                if (isFront) smokeFactor *= slipIntensity > 0.55f ? 0.55f : 0f;
                intensity = smokeFactor * Mathf.Clamp01((groundSpeed - 3.5f) / 8f);
            }
            else if (kind == WheelMaterialKind.IceSpray)
            {
                float baseIce = speedNorm * 0.24f;
                intensity = Mathf.Clamp01(baseIce + slipIntensity * 0.85f) * axleWeight;
            }
            else
            {
                // Loose surfaces spray with speed and grow strongly with slip.
                float speedGate = Mathf.Clamp01((groundSpeed - 2.0f) / 5.5f);
                float baseLoose = speedNorm * 0.36f;
                intensity = Mathf.Clamp01(baseLoose + slipIntensity * 0.82f) * speedGate * axleWeight;
            }

            if (intensity < 0.05f) return liveCount;

            float tierRateMult = (isBest ? 1.65f : 1.0f) * lodScale;
            float puffRate = 0f;
            float detailRate = 0f;
            ParticleSystem detailPs = null;

            switch (kind)
            {
                case WheelMaterialKind.AsphaltSmoke:
                    puffRate = 12f * intensity * tierRateMult;
                    break;
                case WheelMaterialKind.DirtDust:
                    puffRate = 11f * intensity * tierRateMult;
                    detailRate = 6f * intensity * tierRateMult;
                    detailPs = _chunkPS;
                    break;
                case WheelMaterialKind.SandRoosterTail:
                    puffRate = 11f * intensity * tierRateMult;
                    detailRate = 10f * intensity * tierRateMult;
                    detailPs = _chunkPS;
                    break;
                case WheelMaterialKind.SnowPowder:
                    puffRate = 12f * intensity * tierRateMult;
                    detailRate = 8f * intensity * tierRateMult;
                    detailPs = _flakePS;
                    break;
                case WheelMaterialKind.IceSpray:
                    puffRate = 7f * intensity * tierRateMult;
                    detailRate = 7f * intensity * tierRateMult;
                    detailPs = _glintPS;
                    break;
                case WheelMaterialKind.MudClumps:
                    puffRate = 7f * intensity * tierRateMult;
                    detailRate = 11f * intensity * tierRateMult;
                    detailPs = _chunkPS;
                    break;
                case WheelMaterialKind.GrassBits:
                    puffRate = 6f * intensity * tierRateMult;
                    detailRate = 11f * intensity * tierRateMult;
                    detailPs = _flakePS;
                    break;
                case WheelMaterialKind.VolcanoAsh:
                    puffRate = 10f * intensity * tierRateMult;
                    detailRate = 7f * intensity * tierRateMult;
                    detailPs = slipIntensity > 0.58f && Random.value < 0.35f ? _glintPS : _flakePS;
                    break;
                case WheelMaterialKind.SugarSparkle:
                    puffRate = 8f * intensity * tierRateMult;
                    detailRate = 10f * intensity * tierRateMult;
                    detailPs = _glintPS;
                    break;
                case WheelMaterialKind.GreyGrit:
                    puffRate = 9f * intensity * tierRateMult;
                    detailRate = 7f * intensity * tierRateMult;
                    detailPs = _chunkPS;
                    break;
                case WheelMaterialKind.CrystalDust:
                    puffRate = 8f * intensity * tierRateMult;
                    detailRate = 10f * intensity * tierRateMult;
                    detailPs = _glintPS;
                    break;
                case WheelMaterialKind.WaterSpray:
                    puffRate = 10f * intensity * tierRateMult;
                    detailRate = 11f * intensity * tierRateMult;
                    detailPs = _chunkPS;
                    break;
            }

            Vector3 backDir = Vector3.ProjectOnPlane(-carForward, normal);
            if (backDir.sqrMagnitude < 1e-4f) backDir = -carForward;
            backDir.Normalize();
            Vector3 outDir = Vector3.ProjectOnPlane(carRight * sideSign, normal);
            if (outDir.sqrMagnitude < 1e-4f) outDir = carRight * sideSign;
            outDir.Normalize();

            // ---- Emit soft dust/smoke puffs ----------------------------------------------------
            _accumPuff[wheelIndex] += puffRate * dt;
            int puffToEmit = (int)_accumPuff[wheelIndex];
            if (puffToEmit > 2) puffToEmit = 2;
            if (puffToEmit > 0)
            {
                _accumPuff[wheelIndex] -= puffToEmit;
                for (int p = 0; p < puffToEmit && liveCount < liveBudget; p++)
                {
                    EmitPuff(kind, theme, isBest, contactPos, normal, carForward, backDir, outDir,
                        forwardSpeed, speedNorm, slipIntensity, scaleY);
                    liveCount++;
                }
            }

            // ---- Emit chunks / flakes / sparkles -----------------------------------------------
            if (detailPs != null && detailRate > 0f && liveCount < liveBudget)
            {
                _accumDetail[wheelIndex] += detailRate * dt;
                int detailToEmit = (int)_accumDetail[wheelIndex];
                if (detailToEmit > 2) detailToEmit = 2;
                if (detailToEmit > 0)
                {
                    _accumDetail[wheelIndex] -= detailToEmit;
                    for (int d = 0; d < detailToEmit && liveCount < liveBudget; d++)
                    {
                        EmitDetail(detailPs, kind, theme, isBest, contactPos, normal, carForward, backDir, outDir,
                            forwardSpeed, speedNorm, slipIntensity, scaleY);
                        liveCount++;
                    }
                }
            }

            return liveCount;
        }

        void EmitPuff(WheelMaterialKind kind, TrackTheme theme, bool isBest,
                      Vector3 contactPos, Vector3 normal, Vector3 carForward, Vector3 backDir, Vector3 outDir,
                      float forwardSpeed, float speedNorm, float slipIntensity, float scaleY)
        {
            bool isRooster = kind == WheelMaterialKind.SandRoosterTail;
            Vector3 jitter = outDir * Random.Range(-0.14f, 0.20f)
                           + backDir * Random.Range(0.05f, 0.28f)
                           + normal * Random.Range(0.05f, 0.14f);

            // Inherit only a small slice of car velocity so ground dust trails low behind out of the camera's path.
            Vector3 inheritVel = carForward * (forwardSpeed * 0.08f);
            float backSpeed = (0.9f + speedNorm * 1.4f + slipIntensity * 1.6f) * (isRooster ? 1.25f : 1.0f);
            float upSpeed = isRooster
                ? (0.75f + speedNorm * 0.90f + slipIntensity * 0.85f)
                : (0.35f + speedNorm * 0.45f + slipIntensity * 0.55f);
            float outSpeed = 0.65f + slipIntensity * 1.5f + Random.Range(-0.20f, 0.65f);

            Vector3 vel = inheritVel + backDir * backSpeed + normal * upSpeed + outDir * outSpeed;

            Color col = GetPuffColor(kind, theme, slipIntensity);
            float baseSize = GetPuffSize(kind) * (0.78f + speedNorm * 0.25f + slipIntensity * 0.30f) * scaleY;
            float life = (isBest ? 0.68f : 0.56f) * Random.Range(0.86f, 1.15f)
                       * (kind == WheelMaterialKind.AsphaltSmoke ? 1.15f : 1.0f);
            life = Mathf.Clamp(life, 0.50f, 1.05f);

            var ep = new ParticleSystem.EmitParams();
            ep.position = contactPos + jitter * scaleY;
            ep.velocity = vel;
            ep.startSize = baseSize * Random.Range(0.84f, 1.18f);
            ep.startLifetime = life;
            ep.startColor = col;
            ep.rotation = Random.Range(0f, 360f);
            ep.angularVelocity = Random.Range(-130f, 130f);

            _puffPS.Emit(ep, 1);
        }

        void EmitDetail(ParticleSystem ps, WheelMaterialKind kind, TrackTheme theme, bool isBest,
                        Vector3 contactPos, Vector3 normal, Vector3 carForward, Vector3 backDir, Vector3 outDir,
                        float forwardSpeed, float speedNorm, float slipIntensity, float scaleY)
        {
            bool isSparkle = ps == _glintPS;
            bool isRooster = kind == WheelMaterialKind.SandRoosterTail || kind == WheelMaterialKind.WaterSpray;
            float arcBoost = isRooster ? 1.40f : (kind == WheelMaterialKind.MudClumps ? 1.15f : 1.0f);

            Vector3 inheritVel = carForward * (forwardSpeed * 0.08f);
            float backSpeed = isSparkle
                ? Random.Range(0.7f, 2.0f) + slipIntensity * 1.2f
                : (1.6f + speedNorm * 2.4f + slipIntensity * 1.8f) * arcBoost * Random.Range(0.75f, 1.20f);
            float upSpeed = isSparkle
                ? (Random.Range(0.8f, 1.8f) + slipIntensity * 0.9f)
                : (1.3f + speedNorm * 1.4f + slipIntensity * 1.1f) * arcBoost * Random.Range(0.75f, 1.15f);
            float outSpeed = Random.Range(0.4f, 2.0f) + slipIntensity * 1.4f;

            Vector3 jitter = outDir * Random.Range(-0.14f, 0.18f)
                           + backDir * Random.Range(0.05f, 0.24f)
                           + normal * Random.Range(0.05f, 0.14f);

            Color col = GetDetailColor(kind, theme, isSparkle);
            float baseSize = GetDetailSize(kind, isSparkle) * (0.85f + speedNorm * 0.20f + slipIntensity * 0.20f) * scaleY;
            float life = isSparkle
                ? Mathf.Clamp((isBest ? 0.36f : 0.30f) * Random.Range(0.78f, 1.18f), 0.22f, 0.45f)
                : Mathf.Clamp((isBest ? 0.52f : 0.44f) * Random.Range(0.82f, 1.15f), 0.36f, 0.62f);

            var ep = new ParticleSystem.EmitParams();
            ep.position = contactPos + jitter * scaleY;
            ep.velocity = inheritVel + backDir * backSpeed + normal * upSpeed + outDir * outSpeed;
            ep.startSize = baseSize * Random.Range(0.78f, 1.22f);
            ep.startLifetime = life;
            ep.startColor = col;
            ep.rotation = Random.Range(0f, 360f);
            ep.angularVelocity = Random.Range(-280f, 280f);

            ps.Emit(ep, 1);
        }

        static bool IsLooseSurface(WheelMaterialKind kind, SurfaceType roadSurface, bool isOffRoad)
        {
            if (!isOffRoad && (roadSurface == SurfaceType.Asphalt || roadSurface == SurfaceType.Ice || roadSurface == SurfaceType.Metal))
                return false;
            switch (kind)
            {
                case WheelMaterialKind.SandRoosterTail:
                case WheelMaterialKind.DirtDust:
                case WheelMaterialKind.SnowPowder:
                case WheelMaterialKind.MudClumps:
                case WheelMaterialKind.GrassBits:
                case WheelMaterialKind.VolcanoAsh:
                    return true;
                default:
                    return roadSurface == SurfaceType.Sand
                        || roadSurface == SurfaceType.Dirt
                        || roadSurface == SurfaceType.Snow
                        || roadSurface == SurfaceType.Mud;
            }
        }

        /// <summary>Maps road surface, per-wheel off-road status and world theme to a wheel material.</summary>
        public static WheelMaterialKind ResolveMaterial(SurfaceType surface, bool isOffRoad,
                                                        TrackTheme theme, bool isWaterVehicle)
        {
            if (isWaterVehicle || surface == SurfaceType.Water)
                return WheelMaterialKind.WaterSpray;

            if (surface == SurfaceType.Cloud)
                return WheelMaterialKind.SnowPowder;

            // Off-road wheels kick up the world's natural terrain regardless of road surface.
            if (isOffRoad)
            {
                switch (theme)
                {
                    case TrackTheme.SunnyMeadow:
                    case TrackTheme.Forest:
                    case TrackTheme.Riverside:
                        return WheelMaterialKind.GrassBits;
                    case TrackTheme.Dunes:
                    case TrackTheme.Beach:
                        return WheelMaterialKind.SandRoosterTail;
                    case TrackTheme.Glacier:
                        return WheelMaterialKind.SnowPowder;
                    case TrackTheme.Swamp:
                    case TrackTheme.Farm:
                        return WheelMaterialKind.MudClumps;
                    case TrackTheme.Volcano:
                        return WheelMaterialKind.VolcanoAsh;
                    case TrackTheme.CandyCanyon:
                        return WheelMaterialKind.SugarSparkle;
                    case TrackTheme.RobotFactory:
                    case TrackTheme.NeonCity:
                        return WheelMaterialKind.GreyGrit;
                    case TrackTheme.Mine:
                        return WheelMaterialKind.CrystalDust;
                    default:
                        return WheelMaterialKind.DirtDust;
                }
            }

            // On-road: surface type comes first, refined by world theme for dirt/rock/gravel/metal.
            switch (surface)
            {
                case SurfaceType.Asphalt:
                    return WheelMaterialKind.AsphaltSmoke;
                case SurfaceType.Sand:
                    return WheelMaterialKind.SandRoosterTail;
                case SurfaceType.Snow:
                    return WheelMaterialKind.SnowPowder;
                case SurfaceType.Ice:
                    return theme == TrackTheme.Glacier
                        ? WheelMaterialKind.SnowPowder
                        : WheelMaterialKind.IceSpray;
                case SurfaceType.Mud:
                    return WheelMaterialKind.MudClumps;
                case SurfaceType.Grass:
                    return WheelMaterialKind.GrassBits;
                case SurfaceType.Metal:
                    return WheelMaterialKind.GreyGrit;
                default:
                    // Dirt, Gravel, Rock — follow the world theme when it defines a signature material.
                    switch (theme)
                    {
                        case TrackTheme.Volcano:      return WheelMaterialKind.VolcanoAsh;
                        case TrackTheme.CandyCanyon:  return WheelMaterialKind.SugarSparkle;
                        case TrackTheme.Mine:         return WheelMaterialKind.CrystalDust;
                        case TrackTheme.Swamp:
                        case TrackTheme.Farm:         return WheelMaterialKind.MudClumps;
                        case TrackTheme.RobotFactory:
                        case TrackTheme.NeonCity:     return WheelMaterialKind.GreyGrit;
                        case TrackTheme.Glacier:      return WheelMaterialKind.SnowPowder;
                        case TrackTheme.Dunes:
                        case TrackTheme.Beach:        return WheelMaterialKind.SandRoosterTail;
                        default:                      return WheelMaterialKind.DirtDust;
                    }
            }
        }

        /// <summary>Surface-matched dust colour used by landing rings and impact dust.</summary>
        public static Color GetLandingDustColor(CarController car)
        {
            if (RealLook.Active)
            {
                TrackTheme realTheme = WorldLook.CurrentTheme;
                SurfaceType surf = car != null ? car.Surface.Type : SurfaceType.Asphalt;
                bool off = car != null && car.IsOffRoad;
                float rainWet = Weather.Active ? Mathf.Max(Weather.RainAmount, Weather.Wetness) : 0f;
                RealGroundStyle style = ResolveRealGround(realTheme, surf, off, rainWet);
                Color rc = style.DustColor;
                rc.a = 0.68f;
                return rc;
            }
            if (car == null) return new Color(0.84f, 0.78f, 0.66f, 0.85f);
            TrackTheme theme = WorldLook.CurrentTheme;
            WheelMaterialKind kind = ResolveMaterial(car.Surface.Type, car.IsOffRoad, theme, car.Vehicle.IsWater());
            Color c = GetPuffColor(kind, theme, 0.65f);
            c.a = 0.82f;
            return c;
        }

        static Color Vary(Color c, float amount)
        {
            float delta = Random.Range(-amount, amount);
            return new Color(
                Mathf.Clamp01(c.r + delta),
                Mathf.Clamp01(c.g + delta),
                Mathf.Clamp01(c.b + delta),
                c.a);
        }

        static Color GetPuffColor(WheelMaterialKind kind, TrackTheme theme, float slipIntensity)
        {
            float alpha;
            switch (kind)
            {
                case WheelMaterialKind.AsphaltSmoke:
                    alpha = Mathf.Lerp(0.24f, 0.48f, slipIntensity);
                    return Vary(new Color(0.78f, 0.80f, 0.84f, alpha), 0.06f);

                case WheelMaterialKind.DirtDust:
                    alpha = Mathf.Lerp(0.38f, 0.64f, slipIntensity);
                    return theme == TrackTheme.Mesa
                        ? Vary(new Color(0.76f, 0.50f, 0.34f, alpha), 0.06f)
                        : Vary(new Color(0.74f, 0.59f, 0.39f, alpha), 0.06f);

                case WheelMaterialKind.SandRoosterTail:
                    alpha = Mathf.Lerp(0.40f, 0.66f, slipIntensity);
                    return theme == TrackTheme.Beach
                        ? Vary(new Color(0.94f, 0.85f, 0.60f, alpha), 0.05f)
                        : Vary(new Color(0.92f, 0.77f, 0.45f, alpha), 0.05f);

                case WheelMaterialKind.SnowPowder:
                    alpha = Mathf.Lerp(0.50f, 0.80f, slipIntensity);
                    return Vary(new Color(0.90f, 0.95f, 1.00f, alpha), 0.04f);

                case WheelMaterialKind.IceSpray:
                    alpha = Mathf.Lerp(0.35f, 0.62f, slipIntensity);
                    return Vary(new Color(0.84f, 0.94f, 1.00f, alpha), 0.04f);

                case WheelMaterialKind.MudClumps:
                    alpha = Mathf.Lerp(0.48f, 0.76f, slipIntensity);
                    return theme == TrackTheme.Swamp
                        ? Vary(new Color(0.32f, 0.28f, 0.18f, alpha), 0.05f)
                        : Vary(new Color(0.38f, 0.26f, 0.16f, alpha), 0.05f);

                case WheelMaterialKind.GrassBits:
                    alpha = Mathf.Lerp(0.36f, 0.62f, slipIntensity);
                    return Vary(new Color(0.54f, 0.52f, 0.34f, alpha), 0.05f);

                case WheelMaterialKind.VolcanoAsh:
                    alpha = Mathf.Lerp(0.50f, 0.78f, slipIntensity);
                    return Vary(new Color(0.28f, 0.25f, 0.26f, alpha), 0.06f);

                case WheelMaterialKind.SugarSparkle:
                    alpha = Mathf.Lerp(0.42f, 0.70f, slipIntensity);
                    return Vary(new Color(0.98f, 0.88f, 0.94f, alpha), 0.04f);

                case WheelMaterialKind.GreyGrit:
                    alpha = Mathf.Lerp(0.40f, 0.68f, slipIntensity);
                    return theme == TrackTheme.NeonCity
                        ? Vary(new Color(0.58f, 0.63f, 0.74f, alpha), 0.05f)
                        : Vary(new Color(0.68f, 0.70f, 0.74f, alpha), 0.05f);

                case WheelMaterialKind.CrystalDust:
                    alpha = Mathf.Lerp(0.42f, 0.70f, slipIntensity);
                    return Vary(new Color(0.46f, 0.52f, 0.66f, alpha), 0.06f);

                default: // WaterSpray
                    alpha = Mathf.Lerp(0.42f, 0.74f, slipIntensity);
                    return Vary(new Color(0.86f, 0.95f, 1.00f, alpha), 0.04f);
            }
        }

        static Color GetDetailColor(WheelMaterialKind kind, TrackTheme theme, bool isSparkle)
        {
            switch (kind)
            {
                case WheelMaterialKind.DirtDust:
                    return theme == TrackTheme.Mesa
                        ? Vary(new Color(0.58f, 0.34f, 0.20f, 0.90f), 0.06f)
                        : Vary(new Color(0.52f, 0.38f, 0.22f, 0.90f), 0.06f);

                case WheelMaterialKind.SandRoosterTail:
                    return theme == TrackTheme.Beach
                        ? Vary(new Color(0.92f, 0.80f, 0.50f, 0.92f), 0.06f)
                        : Vary(new Color(0.88f, 0.70f, 0.34f, 0.92f), 0.06f);

                case WheelMaterialKind.SnowPowder:
                    return Vary(new Color(0.95f, 0.98f, 1.00f, 0.92f), 0.03f);

                case WheelMaterialKind.IceSpray:
                    return Vary(new Color(0.82f, 0.96f, 1.00f, 0.90f), 0.05f);

                case WheelMaterialKind.MudClumps:
                    return theme == TrackTheme.Swamp
                        ? Vary(new Color(0.24f, 0.20f, 0.11f, 0.95f), 0.05f)
                        : Vary(new Color(0.30f, 0.19f, 0.10f, 0.95f), 0.05f);

                case WheelMaterialKind.GrassBits:
                    return theme == TrackTheme.Forest
                        ? Vary(new Color(0.24f, 0.50f, 0.20f, 0.94f), 0.06f)
                        : Vary(new Color(0.36f, 0.70f, 0.24f, 0.94f), 0.07f);

                case WheelMaterialKind.VolcanoAsh:
                    if (isSparkle)
                        return Vary(new Color(1.00f, 0.56f, 0.18f, 0.95f), 0.08f);
                    return Vary(new Color(0.20f, 0.18f, 0.19f, 0.90f), 0.05f);

                case WheelMaterialKind.SugarSparkle:
                    return Random.value > 0.5f
                        ? Vary(new Color(1.00f, 0.74f, 0.90f, 0.95f), 0.06f)
                        : Vary(new Color(0.76f, 0.98f, 0.92f, 0.95f), 0.06f);

                case WheelMaterialKind.GreyGrit:
                    return Vary(new Color(0.56f, 0.58f, 0.62f, 0.90f), 0.06f);

                case WheelMaterialKind.CrystalDust:
                    return Random.value > 0.45f
                        ? Vary(new Color(0.45f, 0.92f, 1.00f, 0.95f), 0.06f)
                        : Vary(new Color(0.76f, 0.52f, 1.00f, 0.95f), 0.06f);

                default: // WaterSpray
                    return Vary(new Color(0.88f, 0.97f, 1.00f, 0.88f), 0.04f);
            }
        }

        static float GetPuffSize(WheelMaterialKind kind)
        {
            switch (kind)
            {
                case WheelMaterialKind.AsphaltSmoke:    return 0.48f;
                case WheelMaterialKind.SandRoosterTail: return 0.56f;
                case WheelMaterialKind.SnowPowder:      return 0.52f;
                case WheelMaterialKind.VolcanoAsh:      return 0.50f;
                case WheelMaterialKind.MudClumps:       return 0.44f;
                case WheelMaterialKind.GrassBits:       return 0.40f;
                case WheelMaterialKind.WaterSpray:      return 0.50f;
                default:                                return 0.48f;
            }
        }

        static float GetDetailSize(WheelMaterialKind kind, bool isSparkle)
        {
            if (isSparkle) return 0.18f;
            switch (kind)
            {
                case WheelMaterialKind.MudClumps:       return 0.24f;
                case WheelMaterialKind.GrassBits:       return 0.25f;
                case WheelMaterialKind.SandRoosterTail: return 0.20f;
                case WheelMaterialKind.SnowPowder:      return 0.19f;
                case WheelMaterialKind.VolcanoAsh:      return 0.20f;
                case WheelMaterialKind.WaterSpray:      return 0.20f;
                default:                                return 0.18f;
            }
        }

        static Color32 GetSkidColor(WheelMaterialKind kind, TrackTheme theme, float alpha)
        {
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 210);
            switch (kind)
            {
                case WheelMaterialKind.AsphaltSmoke:
                    return new Color32(22, 22, 26, a);
                case WheelMaterialKind.DirtDust:
                    return theme == TrackTheme.Mesa
                        ? new Color32(92, 52, 34, a)
                        : new Color32(78, 56, 34, a);
                case WheelMaterialKind.SandRoosterTail:
                    return theme == TrackTheme.Beach
                        ? new Color32(158, 128, 76, a)
                        : new Color32(138, 102, 52, a);
                case WheelMaterialKind.SnowPowder:
                    return new Color32(142, 168, 200, (byte)(a * 0.85f));
                case WheelMaterialKind.IceSpray:
                    return new Color32(205, 232, 248, (byte)(a * 0.55f));
                case WheelMaterialKind.MudClumps:
                    return theme == TrackTheme.Swamp
                        ? new Color32(42, 34, 20, a)
                        : new Color32(48, 32, 18, a);
                case WheelMaterialKind.GrassBits:
                    return new Color32(66, 72, 36, a);
                case WheelMaterialKind.VolcanoAsh:
                    return new Color32(28, 24, 26, a);
                case WheelMaterialKind.SugarSparkle:
                    return new Color32(158, 114, 124, (byte)(a * 0.80f));
                case WheelMaterialKind.GreyGrit:
                    return new Color32(40, 42, 50, a);
                case WheelMaterialKind.CrystalDust:
                    return new Color32(46, 44, 62, a);
                default:
                    return new Color32(30, 30, 34, a);
            }
        }

        // =====================================================================================
        //  REAL-LOOK DUST, GRAVEL, WATER SPLASHES, SNOW, TYRE SMOKE & FURROW MARKS
        //  Uses FXTextures.RealPuffs (tiles 0..7 dust/mist, 8..11 splashes, 12..15 drop bursts).
        //  Runs strictly when RealLook.Active is true; Classic & non-real worlds stay untouched.
        // =====================================================================================

        static void EnsureRealCurves()
        {
            if (_realDustSizeCurve != null) return;

            // Grows ~2.15x over life (0.46 -> 1.00) so startSize equals peak size (<= 2.2 m).
            _realDustSizeCurve = new AnimationCurve(
                new Keyframe(0.00f, 0.46f, 1.15f, 1.15f),
                new Keyframe(0.42f, 0.80f, 0.58f, 0.58f),
                new Keyframe(1.00f, 1.00f, 0.14f, 0.14f));

            _realDustAlphaGrad = new Gradient();
            _realDustAlphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.00f, 0.00f),
                    new GradientAlphaKey(1.00f, 0.14f),
                    new GradientAlphaKey(0.76f, 0.48f),
                    new GradientAlphaKey(0.22f, 0.80f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });

            _realSplashFanSizeCurve = new AnimationCurve(
                new Keyframe(0.00f, 0.45f, 2.4f, 2.4f),
                new Keyframe(0.35f, 0.96f, 0.7f, 0.7f),
                new Keyframe(1.00f, 1.12f, 0.1f, 0.1f));

            _realSplashFanAlphaGrad = new Gradient();
            _realSplashFanAlphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.00f, 0.00f),
                    new GradientAlphaKey(0.95f, 0.10f),
                    new GradientAlphaKey(0.72f, 0.52f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });

            _realDropBurstSizeCurve = new AnimationCurve(
                new Keyframe(0.00f, 0.62f, 1.4f, 1.4f),
                new Keyframe(0.55f, 1.00f, 0.3f, 0.3f),
                new Keyframe(1.00f, 1.08f, 0.0f, 0.0f));

            _realDropBurstAlphaGrad = new Gradient();
            _realDropBurstAlphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.00f, 0.00f),
                    new GradientAlphaKey(1.00f, 0.10f),
                    new GradientAlphaKey(0.75f, 0.56f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });
        }

        void EnsureRealEmitters(LookTier tier)
        {
            EnsureEmitters(tier);
            if (!_realSystemsBuilt || _realDustPS == null)
            {
                EnsureRealCurves();

                // 1. Dust, smoke, snow powder & low water mist: RealPuffs tiles 0..7.
                Material dustMat = MatFactory.Puffs(Color.white);

                _realDustPS = BuildEmitter("RealDust", dustMat, 0f, 1.85f,
                    _realDustSizeCurve, _realDustAlphaGrad, RealBestPlayerDustCap, 0.20f);
                var dMain = _realDustPS.main;
                dMain.startLifetime = 1.6f;

                FX.ConfigureRealPuffsSheet(_realDustPS, 0, 7);

                var dForce = _realDustPS.forceOverLifetime;
                dForce.enabled = true;
                dForce.space = ParticleSystemSimulationSpace.World;
                dForce.x = 0.45f;
                dForce.y = 0.06f;
                dForce.z = 0.22f;

                // 2. Mud clumps & gravel grit (3..8 cm) thrown up in arcs that bounce once.
                var planeGo = new GameObject("RealGravelBouncePlane");
                planeGo.transform.SetParent(_fxRoot, false);
                planeGo.transform.rotation = Quaternion.identity;
                _gravelBouncePlane = planeGo.transform;

                Material gravelMat = MatFactory.TransparentSurface(
                    FXTextures.Droplet, Color.white, false, false, 1, 1.5f, 3.0f);

                _realGravelPS = BuildEmitter("RealGravel", gravelMat, 2.35f, 0.22f,
                    _chunkSizeCurve, _chunkAlphaGrad, 24, 0.04f);
                var gRend = _realGravelPS.GetComponent<ParticleSystemRenderer>();
                gRend.renderMode = ParticleSystemRenderMode.Stretch;
                gRend.cameraVelocityScale = 0f;
                gRend.velocityScale = 0.022f;
                gRend.lengthScale = 1.45f;

                var gColl = _realGravelPS.collision;
                gColl.enabled = true;
                gColl.type = ParticleSystemCollisionType.Planes;
                gColl.AddPlane(_gravelBouncePlane);
                gColl.bounce = new ParticleSystem.MinMaxCurve(0.42f);
                gColl.dampen = new ParticleSystem.MinMaxCurve(0.36f);
                gColl.lifetimeLoss = new ParticleSystem.MinMaxCurve(0.62f);
                gColl.radiusScale = 0.15f;

                // 3. Standing upward water splashes (RealPuffs row 2 = tiles 8..11, foot 6% above tile bottom).
                Material splashMat = MatFactory.Puffs(Color.white, false, 2);

                _realWaterSplashPS = BuildEmitter("RealWaterSplashes", splashMat, 1.45f, 0.65f,
                    _realSplashFanSizeCurve, _realSplashFanAlphaGrad, 56, 0.24f);
                FX.ConfigureRealPuffsSheet(_realWaterSplashPS, 8, 11);
                var splashRend = _realWaterSplashPS.GetComponent<ParticleSystemRenderer>();
                splashRend.renderMode = ParticleSystemRenderMode.Billboard;
                splashRend.alignment = ParticleSystemRenderSpace.View;
                // Shift quad upward by 0.44 * size so the splash foot (6% above tile bottom) sits at particle pos.
                splashRend.pivot = new Vector3(0f, 0.44f, 0f);

                // 4. Loose drop bursts & flying snow flakes (RealPuffs row 3 = tiles 12..15).
                Material burstMat = MatFactory.Puffs(Color.white, false, 3);

                _realWaterDropBurstPS = BuildEmitter("RealDropBursts", burstMat, 1.55f, 0.45f,
                    _realDropBurstSizeCurve, _realDropBurstAlphaGrad, 64, 0.18f);
                FX.ConfigureRealPuffsSheet(_realWaterDropBurstPS, 12, 15);
                var burstRend = _realWaterDropBurstPS.GetComponent<ParticleSystemRenderer>();
                burstRend.renderMode = ParticleSystemRenderMode.Billboard;
                burstRend.alignment = ParticleSystemRenderSpace.View;

                _realSystemsBuilt = true;
                _realConfiguredTier = LookTier.Classic;
            }

            if (_realConfiguredTier != tier)
            {
                _realConfiguredTier = tier;
                bool best = tier == LookTier.Best;
                int dustCap = _car != null && _car.IsPlayer
                    ? (best ? RealBestPlayerDustCap : RealBalancedPlayerDustCap)
                    : (best ? RealBestRivalDustCap : RealBalancedRivalDustCap);
                SetMaxParticles(_realDustPS, dustCap);
                SetMaxParticles(_realGravelPS, best ? 24 : 14);
                SetMaxParticles(_realWaterSplashPS, best ? 56 : 32);
                SetMaxParticles(_realWaterDropBurstPS, best ? 64 : 36);
            }
        }

        /// <summary>Life of a spray card that must be gone before its lower edge reaches the road.</summary>
        static float LifeAbove(float upSpeed, float lift, float gravity, float wanted)
        {
            float g = 9.81f * gravity;
            float t = (upSpeed + Mathf.Sqrt(Mathf.Max(0f, upSpeed * upSpeed + 2f * g * Mathf.Max(0.02f, lift)))) / g;
            return Mathf.Max(0.12f, Mathf.Min(wanted, t));
        }

        // Phones have no depth fading, so a card that sinks into the sea is cut off in a straight line and looks like a
        // box. Each kind of water card therefore stays above the surface for as long as it can be seen.

        /// <summary>Splash card: its foot stands on the particle, so it is gone when the particle comes back down.</summary>
        void EmitSplashOnWater(ParticleSystem.EmitParams ep)
        {
            const float lift = 0.05f;
            ep.position += Vector3.up * lift;
            ep.startLifetime = LifeAbove(ep.velocity.y, lift, 1.45f, ep.startLifetime);
            _realWaterSplashPS.Emit(ep, 1);
        }

        /// <summary>Drop burst: a card around the particle, so it starts half a card up and ends half a card up.</summary>
        void EmitDropsOnWater(ParticleSystem.EmitParams ep, float height)
        {
            float half = ep.startSize * 0.40f;
            float raise = Mathf.Max(0f, half + 0.06f - height);
            ep.position += Vector3.up * raise;
            ep.startLifetime = LifeAbove(ep.velocity.y, height + raise - half, 1.55f, ep.startLifetime);
            _realWaterDropBurstPS.Emit(ep, 1);
        }

        /// <summary>Mist: grows while it drifts, so it starts high enough for its full size.</summary>
        void EmitMistOnWater(ParticleSystem.EmitParams ep, float height)
        {
            ep.position += Vector3.up * Mathf.Max(0f, ep.startSize * 0.38f - height);
            _realDustPS.Emit(ep, 1);
        }

        static void CullNearCamera(ParticleSystem ps)
        {
            if (ps == null || ps.particleCount <= 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 camPos = cam.transform.position;
            int count = ps.GetParticles(RealCullBuf);
            bool modified = false;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = RealCullBuf[i].position - camPos;
                if (d.x * d.x + d.y * d.y + d.z * d.z < RealNearCamCullSq)
                {
                    RealCullBuf[i].remainingLifetime = 0f;
                    modified = true;
                }
            }
            if (modified)
                ps.SetParticles(RealCullBuf, count);
        }

        // ---- Real-Look Boats & Speedboats: RealPuffs standing splashes (8..11), drop bursts (12..15), mist (0..7) ----
        void UpdateRealWaterVehicleFX(float dt, LookTier tier, bool isBest, bool allowParticles, bool allowWakes,
                                      float lodRateScale, float fwd, float lat, float groundSpeed, float landedAfterAir)
        {
            EnsureRealEmitters(tier);

            // The hydrofoil always counts as a fast boat. Up on its wings only thin struts cut the water:
            // no bow spray and narrow foam lines.
            bool foils = _car.Visual != null && _car.Visual.Foils;
            bool isSpeedboat = _car.Vehicle == VehicleType.Speedboat || foils;
            float hullIn = foils ? 1f - _car.Visual.FoilRise01 : 1f;
            float scaleX = Mathf.Max(0.5f, transform.lossyScale.x);
            float scaleY = Mathf.Clamp(transform.lossyScale.y, 0.6f, 1.25f);
            float topSpeed = Mathf.Max(10f, _car.TopSpeed);
            float speedNorm = Mathf.Clamp01((groundSpeed - 1.0f) / (topSpeed * 0.85f));

            Vector3 carForward = transform.forward;
            Vector3 flatFwd = new Vector3(carForward.x, 0f, carForward.z);
            if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Vector3 flatRight = new Vector3(flatFwd.z, 0f, -flatFwd.x);

            float waterY = transform.position.y - 0.35f * scaleY;
            bool[] wg = _car.WheelGrounded;
            Vector3[] wp = _car.WheelPoint;
            float sumY = 0f;
            int gCount = 0;
            for (int wi = 0; wi < 4; wi++)
            {
                if (wg[wi]) { sumY += wp[wi].y; gCount++; }
            }
            if (gCount > 0) waterY = sumY / gCount;
            if (_car.InFord) waterY += .13f;

            Vector3 hullCenter = new Vector3(transform.position.x, waterY, transform.position.z);
            float hullHalfW = (isSpeedboat ? 0.82f : 0.72f) * scaleX * Mathf.Lerp(0.62f, 1f, hullIn);
            float sternBack = (isSpeedboat ? 2.05f : 1.78f) * scaleX;
            float bowFwd = (isSpeedboat ? 1.85f : 1.60f) * scaleX;

            Vector3 portStern = hullCenter - flatFwd * (sternBack * 0.78f) - flatRight * hullHalfW;
            Vector3 stbdStern = hullCenter - flatFwd * (sternBack * 0.78f) + flatRight * hullHalfW;
            Vector3 centerStern = hullCenter - flatFwd * sternBack;
            Vector3 portBow = hullCenter + flatFwd * (bowFwd * 0.72f) - flatRight * (hullHalfW * 0.86f);
            Vector3 stbdBow = hullCenter + flatFwd * (bowFwd * 0.72f) + flatRight * (hullHalfW * 0.86f);

            float wakeLife = isSpeedboat ? 4.2f : 3.4f;
            float sideWakeHalfW = (isSpeedboat ? 0.44f : 0.36f) * scaleX * Mathf.Lerp(0.38f, 1f, hullIn);
            float centerWakeHalfW = (isSpeedboat ? 0.78f : 0.62f) * scaleX * Mathf.Lerp(0.55f, 1f, hullIn);
            float sideExpand = isSpeedboat ? 0.56f : 0.40f;
            float centerExpand = isSpeedboat ? 0.32f : 0.24f;

            // 1. Pooled foam wake ribbons (unchanged water surface wake).
            if (allowWakes && groundSpeed > 1.2f)
            {
                float wakeGate = Mathf.Clamp01((groundSpeed - 1.2f) / 4.2f);
                byte sideAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(95f, 228f, speedNorm) * wakeGate), 0, 235);
                byte centerAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(70f, 190f, speedNorm) * wakeGate), 0, 210);

                Color32 sideCol = new Color32(244, 250, 255, sideAlpha);
                Color32 centerCol = new Color32(236, 248, 255, centerAlpha);

                WaterWakeMarks.AddSample(ref _wakes[0], portStern, sideWakeHalfW, sideCol, wakeLife, sideExpand);
                WaterWakeMarks.AddSample(ref _wakes[1], stbdStern, sideWakeHalfW, sideCol, wakeLife, sideExpand);
                WaterWakeMarks.AddSample(ref _wakes[2], centerStern, centerWakeHalfW, centerCol, wakeLife * 0.85f, centerExpand);
            }
            else
            {
                WaterWakeMarks.EndStrip(ref _wakes[0], portStern, sideWakeHalfW, wakeLife, sideExpand);
                WaterWakeMarks.EndStrip(ref _wakes[1], stbdStern, sideWakeHalfW, wakeLife, sideExpand);
                WaterWakeMarks.EndStrip(ref _wakes[2], centerStern, centerWakeHalfW, wakeLife * 0.85f, centerExpand);
            }

            if (!allowParticles) return;

            CullNearCamera(_realDustPS);

            Color sunCol = ResolveRealSunColor();
            Color waterTint = new Color(
                Mathf.Clamp01(0.92f * Mathf.Lerp(1f, sunCol.r, 0.28f)),
                Mathf.Clamp01(0.96f * Mathf.Lerp(1f, sunCol.g, 0.28f)),
                1.00f, 1f) * FX.RealAir();
            var race = RaceManager.Instance;
            if (race != null && race.Track != null && race.Track.Definition != null && race.Track.Definition.Name == "Choco Rapids")
                waterTint = new Color(waterTint.r * 0.50f, waterTint.g * 0.31f, waterTint.b * 0.19f, 1f); // milk chocolate
            waterTint.a = 1f;

            // 2. Big splash when landing from a wave/ramp jump.
            if (landedAfterAir >= 0.16f)
            {
                float impact = Mathf.Clamp01((landedAfterAir - 0.14f) / 0.55f);
                EmitRealBoatLandingSplash(hullCenter, flatFwd, flatRight, hullHalfW, bowFwd, sternBack,
                    fwd, impact, isBest, isSpeedboat, waterTint, scaleY);
            }

            if (groundSpeed < 2.0f) return;

            // Few enough splashes that boat and driver stay in view.
            float tierScale = (isBest ? 0.75f : 0.55f) * lodRateScale;
            float turnBias = Mathf.Clamp(lat / 7.5f, -1f, 1f);
            float bowIntensity = Mathf.Clamp01((groundSpeed - 2.0f) / (topSpeed * 0.72f)) * (isSpeedboat ? 1.25f : 0.95f) * hullIn;

            // 3. Two standing side splash sheets beside the bow, larger on the loaded outside hull in turns.
            float portTurn = Mathf.Max(0f, -turnBias);
            float stbdTurn = Mathf.Max(0f,  turnBias);
            EmitRealBoatSideSheet(ref _accumBowSprayL, portBow, flatFwd, -flatRight,
                fwd, bowIntensity * (1f + portTurn * 0.85f), speedNorm, 1f + portTurn * 0.35f,
                tierScale, isSpeedboat, waterTint, scaleY, dt);
            EmitRealBoatSideSheet(ref _accumBowSprayR, stbdBow, flatFwd,  flatRight,
                fwd, bowIntensity * (1f + stbdTurn * 0.85f), speedNorm, 1f + stbdTurn * 0.35f,
                tierScale, isSpeedboat, waterTint, scaleY, dt);

            // 4. Standing splashes + loose drop bursts + low 0.10 mist behind the stern.
            EmitRealBoatSternSplash(centerStern, flatFwd, flatRight, fwd, speedNorm,
                tierScale * Mathf.Lerp(FoilSpray, 1f, hullIn), isSpeedboat, waterTint, scaleY, dt);
        }

        void EmitRealBoatSideSheet(ref float accum, Vector3 bowPos, Vector3 flatFwd, Vector3 outDir,
                                   float forwardSpeed, float intensity, float speedNorm, float turnSizeBoost,
                                   float tierScale, bool isSpeedboat, Color waterTint, float scaleY, float dt)
        {
            if (intensity < 0.08f || _realWaterSplashPS == null) return;

            float rate = (isSpeedboat ? 26f : 20f) * intensity * tierScale;
            accum += rate * dt;
            int count = (int)accum;
            if (count > 3) count = 3;
            if (count <= 0) return;
            accum -= count;

            // Water thrown up by the bow travels with the boat, so the sheet hugs the hull.
            Vector3 inherit = flatFwd * (forwardSpeed * 0.58f);
            for (int k = 0; k < count; k++)
            {
                // Water splash fan (tiles 8..11), size 0.5..1.5 m, life 0.28..0.5 s, thrown outwards.
                float splashSize = Mathf.Clamp(
                    Mathf.Lerp(0.50f, isSpeedboat ? 1.20f : 1.00f, speedNorm) * turnSizeBoost * Random.Range(0.75f, 1.25f) * scaleY,
                    0.45f, 1.90f);
                var epSplash = new ParticleSystem.EmitParams();
                epSplash.position = bowPos + (outDir * Random.Range(0.05f, 0.24f) - flatFwd * Random.Range(0f, 0.45f)) * scaleY;
                epSplash.velocity = inherit
                                  + outDir * (Random.Range(2.2f, 4.4f) + speedNorm * (isSpeedboat ? 2.4f : 1.4f))
                                  + Vector3.up * (Random.Range(1.0f, 2.2f) + speedNorm * (isSpeedboat ? 1.4f : 0.8f))
                                  - flatFwd * Random.Range(0.7f, 1.8f);
                epSplash.startSize = splashSize;
                epSplash.startLifetime = Random.Range(0.28f, 0.50f);
                Color sCol = Vary(waterTint, 0.03f);
                sCol.a = Mathf.Lerp(0.30f, 0.44f, speedNorm);
                epSplash.startColor = sCol;
                epSplash.rotation = Random.Range(-30f, 30f);
                epSplash.angularVelocity = Random.Range(-12f, 12f);
                EmitSplashOnWater(epSplash);

                // Loose burst of drops (tiles 12..15) thrown outside the splash sheet.
                if (_realWaterDropBurstPS != null)
                {
                    var epDrop = new ParticleSystem.EmitParams();
                    epDrop.position = bowPos + (outDir * Random.Range(0.18f, 0.42f) + Vector3.up * 0.25f) * scaleY;
                    epDrop.velocity = inherit
                                    + outDir * (Random.Range(3.0f, 5.8f) + speedNorm * 2.2f)
                                    + Vector3.up * (Random.Range(1.6f, 3.2f) + speedNorm * 1.4f)
                                    - flatFwd * Random.Range(0.6f, 1.6f);
                    epDrop.startSize = Mathf.Lerp(0.40f, 0.80f, speedNorm) * Random.Range(0.75f, 1.20f) * scaleY;
                    epDrop.startLifetime = Random.Range(0.30f, 0.52f);
                    Color dCol = Vary(waterTint, 0.03f);
                    dCol.a = Mathf.Lerp(0.34f, 0.48f, speedNorm);
                    epDrop.startColor = dCol;
                    epDrop.rotation = Random.Range(0f, 360f);
                    epDrop.angularVelocity = Random.Range(-45f, 45f);
                    EmitDropsOnWater(epDrop, 0.25f * scaleY);
                }

                // Low soft mist from tiles 0..7 at alpha ~0.10.
                if (k == 0 && _realDustPS != null && Random.value < 0.60f)
                {
                    var epMist = new ParticleSystem.EmitParams();
                    epMist.position = bowPos + (outDir * Random.Range(0.25f, 0.65f) + Vector3.up * 0.16f) * scaleY;
                    epMist.velocity = inherit + outDir * Random.Range(1.2f, 2.6f) + Vector3.up * Random.Range(0.25f, 0.65f);
                    epMist.startSize = Mathf.Clamp(Mathf.Lerp(1.05f, 1.85f, speedNorm) * scaleY, 0.85f, RealMaxPuffSize);
                    epMist.startLifetime = Random.Range(0.75f, 1.35f);
                    epMist.startColor = new Color(waterTint.r, waterTint.g, waterTint.b, Random.Range(0.08f, 0.12f));
                    epMist.rotation = Random.Range(0f, 360f);
                    epMist.angularVelocity = Random.Range(-16f, 16f);
                    EmitMistOnWater(epMist, 0.16f * scaleY);
                }
            }
        }

        void EmitRealBoatSternSplash(Vector3 sternPos, Vector3 flatFwd, Vector3 flatRight,
                                     float forwardSpeed, float speedNorm, float tierScale,
                                     bool isSpeedboat, Color waterTint, float scaleY, float dt)
        {
            // The speed power: a high, thick tail that stays with the boat.
            bool boosted = _car.BoostTimer > 0f && tierScale > 0f;
            if (boosted)
            {
                isSpeedboat = true;
                speedNorm = 1f;
                tierScale *= 2.2f;
            }
            float more = boosted ? 1.45f : 1f;
            float jetStrength = isSpeedboat
                ? Mathf.Pow(Mathf.Clamp01((speedNorm - 0.06f) / 0.94f), 1.1f)
                : Mathf.Clamp01(speedNorm * 0.72f);
            if (jetStrength < 0.06f) return;

            Vector3 backDir = -flatFwd;
            Vector3 inherit = flatFwd * (forwardSpeed * (boosted ? 0.80f : 0.42f));

            // Splashes behind the stern (tiles 8..11).
            float splashRate = (isSpeedboat ? 24f : 15f) * jetStrength * tierScale;
            _accumRoosterPuff += splashRate * dt;
            int sCount = (int)_accumRoosterPuff;
            if (sCount > 2) sCount = 2;
            if (sCount > 0 && _realWaterSplashPS != null)
            {
                _accumRoosterPuff -= sCount;
                for (int i = 0; i < sCount; i++)
                {
                    float backSpd = isSpeedboat ? Mathf.Lerp(2.2f, 7.2f, jetStrength) : Mathf.Lerp(1.2f, 3.2f, jetStrength);
                    float upSpd = (isSpeedboat ? Mathf.Lerp(1.0f, 2.6f, jetStrength) : Mathf.Lerp(0.5f, 1.4f, jetStrength)) * more;

                    var ep = new ParticleSystem.EmitParams();
                    ep.position = sternPos + (backDir * Random.Range(0.05f, 0.40f) + flatRight * Random.Range(-0.32f, 0.32f)) * scaleY;
                    ep.velocity = inherit + backDir * (backSpd * Random.Range(0.85f, 1.15f))
                                + Vector3.up * (upSpd * Random.Range(0.85f, 1.15f))
                                + flatRight * Random.Range(-0.85f, 0.85f);
                    ep.startSize = Mathf.Clamp(
                        Mathf.Lerp(0.55f, isSpeedboat ? 1.15f : 0.90f, jetStrength) * Random.Range(0.75f, 1.25f) * scaleY * more,
                        0.45f, 1.70f * more);
                    ep.startLifetime = Random.Range(0.30f, 0.54f);
                    Color c = Vary(waterTint, 0.03f);
                    c.a = Mathf.Lerp(0.30f, 0.44f, jetStrength) * more;
                    ep.startColor = c;
                    ep.rotation = Random.Range(-28f, 28f);
                    ep.angularVelocity = Random.Range(-12f, 12f);
                    EmitSplashOnWater(ep);
                }
            }

            // Loose drop bursts (tiles 12..15) + low mist (tiles 0..7, alpha 0.10).
            float dropRate = (isSpeedboat ? 18f : 10f) * jetStrength * tierScale;
            _accumRoosterDrop += dropRate * dt;
            int dCount = (int)_accumRoosterDrop;
            if (dCount > 2) dCount = 2;
            if (dCount > 0)
            {
                _accumRoosterDrop -= dCount;
                for (int d = 0; d < dCount; d++)
                {
                    if (_realWaterDropBurstPS != null)
                    {
                        float backSpd = isSpeedboat ? Mathf.Lerp(3.0f, 8.8f, jetStrength) : Mathf.Lerp(1.6f, 4.0f, jetStrength);
                        float upSpd = (isSpeedboat ? Mathf.Lerp(1.5f, 3.4f, jetStrength) : Mathf.Lerp(0.9f, 2.0f, jetStrength)) * more;

                        var epD = new ParticleSystem.EmitParams();
                        epD.position = sternPos + (backDir * Random.Range(0.10f, 0.45f) + flatRight * Random.Range(-0.28f, 0.28f) + Vector3.up * 0.22f) * scaleY;
                        epD.velocity = inherit + backDir * (backSpd * Random.Range(0.85f, 1.15f))
                                     + Vector3.up * (upSpd * Random.Range(0.85f, 1.15f))
                                     + flatRight * Random.Range(-1.1f, 1.1f);
                        epD.startSize = Mathf.Lerp(0.42f, 0.88f, jetStrength) * Random.Range(0.75f, 1.20f) * scaleY;
                        epD.startLifetime = Random.Range(0.32f, 0.56f);
                        Color dc = Vary(waterTint, 0.03f);
                        dc.a = Mathf.Lerp(0.40f, 0.55f, jetStrength) * more;
                        epD.startColor = dc;
                        epD.rotation = Random.Range(0f, 360f);
                        epD.angularVelocity = Random.Range(-50f, 50f);
                        EmitDropsOnWater(epD, 0.22f * scaleY);
                    }

                    if (d == 0 && _realDustPS != null && Random.value < 0.65f)
                    {
                        var epM = new ParticleSystem.EmitParams();
                        epM.position = sternPos + (backDir * Random.Range(0.35f, 0.90f) + flatRight * Random.Range(-0.45f, 0.45f) + Vector3.up * 0.22f) * scaleY;
                        epM.velocity = inherit + backDir * Random.Range(0.8f, 2.2f) + Vector3.up * Random.Range(0.25f, 0.70f);
                        epM.startSize = Mathf.Clamp(Mathf.Lerp(1.15f, 2.05f, jetStrength) * scaleY, 0.90f, RealMaxPuffSize);
                        epM.startLifetime = Random.Range(0.85f, 1.45f);
                        epM.startColor = new Color(waterTint.r, waterTint.g, waterTint.b, Random.Range(0.08f, 0.12f));
                        epM.rotation = Random.Range(0f, 360f);
                        epM.angularVelocity = Random.Range(-16f, 16f);
                        EmitMistOnWater(epM, 0.22f * scaleY);
                    }
                }
            }
        }

        void EmitRealBoatLandingSplash(Vector3 hullCenter, Vector3 flatFwd, Vector3 flatRight,
                                       float hullHalfW, float bowFwd, float sternBack,
                                       float forwardSpeed, float impact, bool isBest, bool isSpeedboat,
                                       Color waterTint, float scaleY)
        {
            Vector3 inherit = flatFwd * (forwardSpeed * 0.18f);
            float scaleBoost = (isSpeedboat ? 1.15f : 1.00f) * Mathf.Lerp(0.85f, 1.35f, impact);
            int splashTotal = Mathf.RoundToInt(Mathf.Lerp(8f, isBest ? 14f : 10f, impact));
            int dropTotal = Mathf.RoundToInt(Mathf.Lerp(10f, isBest ? 18f : 12f, impact));

            if (_realWaterSplashPS != null)
            {
                for (int i = 0; i < splashTotal; i++)
                {
                    float ang = (i / (float)splashTotal) * (Mathf.PI * 2f) + Random.Range(-0.18f, 0.18f);
                    Vector3 radDir = flatRight * Mathf.Cos(ang) + flatFwd * Mathf.Sin(ang);
                    Vector3 pos = hullCenter
                                + flatRight * (Mathf.Cos(ang) * hullHalfW * 1.15f)
                                + flatFwd * (Mathf.Sin(ang) * ((bowFwd + sternBack) * 0.42f));

                    var ep = new ParticleSystem.EmitParams();
                    ep.position = pos;
                    ep.velocity = inherit + radDir * (Random.Range(2.4f, 5.2f) * scaleBoost)
                                + Vector3.up * (Random.Range(1.8f, 3.8f) * scaleBoost);
                    ep.startSize = Mathf.Clamp(Random.Range(1.45f, 2.35f) * scaleBoost * scaleY, 1.10f, 2.40f);
                    ep.startLifetime = Random.Range(0.45f, 0.70f);
                    Color c = Vary(waterTint, 0.03f);
                    c.a = Mathf.Lerp(0.62f, 0.84f, impact);
                    ep.startColor = c;
                    ep.rotation = Random.Range(-22f, 22f);
                    ep.angularVelocity = Random.Range(-14f, 14f);
                    EmitSplashOnWater(ep);
                }
            }

            if (_realWaterDropBurstPS != null)
            {
                for (int d = 0; d < dropTotal; d++)
                {
                    float ang = (d / (float)dropTotal) * (Mathf.PI * 2f) + Random.Range(-0.15f, 0.15f);
                    Vector3 radDir = flatRight * Mathf.Cos(ang) + flatFwd * Mathf.Sin(ang);
                    Vector3 pos = hullCenter
                                + flatRight * (Mathf.Cos(ang) * hullHalfW * 1.05f)
                                + flatFwd * (Mathf.Sin(ang) * ((bowFwd + sternBack) * 0.40f))
                                + Vector3.up * 0.25f;

                    var ep = new ParticleSystem.EmitParams();
                    ep.position = pos;
                    ep.velocity = inherit + radDir * (Random.Range(3.0f, 6.2f) * scaleBoost)
                                + Vector3.up * (Random.Range(3.0f, 5.8f) * scaleBoost);
                    ep.startSize = Random.Range(0.65f, 1.35f) * scaleY;
                    ep.startLifetime = Random.Range(0.42f, 0.72f);
                    Color c = Vary(waterTint, 0.03f);
                    c.a = 0.82f;
                    ep.startColor = c;
                    ep.rotation = Random.Range(0f, 360f);
                    ep.angularVelocity = Random.Range(-60f, 60f);
                    EmitDropsOnWater(ep, 0.25f);
                }
            }

            if (_realDustPS != null)
            {
                int mistTotal = isBest ? 6 : 4;
                for (int m = 0; m < mistTotal; m++)
                {
                    float ang = (m / (float)mistTotal) * (Mathf.PI * 2f);
                    Vector3 radDir = flatRight * Mathf.Cos(ang) + flatFwd * Mathf.Sin(ang);
                    var ep = new ParticleSystem.EmitParams();
                    ep.position = hullCenter + radDir * (hullHalfW * 1.25f) + Vector3.up * 0.25f;
                    ep.velocity = inherit + radDir * Random.Range(1.6f, 3.2f) + Vector3.up * Random.Range(0.4f, 1.0f);
                    ep.startSize = Mathf.Clamp(Random.Range(1.40f, 2.10f) * scaleY, 1.0f, RealMaxPuffSize);
                    ep.startLifetime = Random.Range(0.85f, 1.45f);
                    ep.startColor = new Color(waterTint.r, waterTint.g, waterTint.b, Random.Range(0.09f, 0.13f));
                    ep.rotation = Random.Range(0f, 360f);
                    ep.angularVelocity = Random.Range(-18f, 18f);
                    EmitMistOnWater(ep, 0.25f);
                }
            }
        }

        static Color ResolveRealSunColor()
        {
            Light sun = RenderSettings.sun;
            if (sun != null) return sun.color;
            return new Color(1.00f, 0.93f, 0.79f, 1f);
        }

        float ComputeDistanceFromRoadEdge(Vector3 worldPos)
        {
            WaypointTrack track = _car != null ? _car.TrackRef : null;
            if (track == null && RaceManager.Instance != null && RaceManager.Instance.Track != null)
                track = RaceManager.Instance.Track.Waypoints;
            if (track == null || track.Count < 4) return 4.0f;

            _wpHint = track.NearestIndex(worldPos, _wpHint, 20);
            if ((track.Point(_wpHint) - worldPos).sqrMagnitude > 900f)
                _wpHint = track.NearestIndex(worldPos);   // far rivals have no wheel effects, and meanwhile they drove on
            Vector3 c0 = track.Point(_wpHint);
            Vector3 c1 = track.Point(_wpHint + 1);
            Vector3 seg = c1 - c0;
            seg.y = 0f;
            float segLenSq = seg.sqrMagnitude;
            Vector3 closest = c0;
            Vector3 right = track.Right(_wpHint);
            if (segLenSq > 1e-4f)
            {
                Vector3 toP = worldPos - c0;
                toP.y = 0f;
                float t = Mathf.Clamp01(Vector3.Dot(toP, seg) / segLenSq);
                closest = Vector3.Lerp(c0, c1, t);
                right = Vector3.Lerp(right, track.Right(_wpHint + 1), t);
                right.y = 0f;
                if (right.sqrMagnitude > 1e-4f) right.Normalize();
            }

            float lateral = Mathf.Abs(Vector3.Dot(worldPos - closest, right));
            return (track.Width * 0.5f) - lateral;
        }

        struct RealGroundStyle
        {
            public Color DustColor;
            public Color GritColor;
            public Color32 DrySkidRgb;
            public Color32 WetSkidRgb;
            public float DustRateScale;
            public float AlphaScale;
            public bool AllowTyreSmoke;
            public bool IsRainSpray;
            public bool IsSnow;
            public bool IsMud;
            public bool IsLooseFurrow;
        }

        /// <summary>
        /// Tyre marks are drawn without lighting and their numbers count as linear light. So the colour is converted and
        /// dimmed with the daylight, or rubber shines like chalk on a dark road. Furrows in dry sand, earth and snow
        /// catch the sun and stay a little lighter than the ground.
        /// </summary>
        static Color32 RealMarkColor(Color32 rgb, byte alpha, RealGroundStyle ground)
        {
            bool dryFurrow = ground.IsLooseFurrow && !ground.IsMud && !ground.IsRainSpray;
            Color c = ((Color)rgb).linear * FX.RealAir() * (dryFurrow ? 1.5f : 1f);
            return new Color32((byte)(Mathf.Clamp01(c.r) * 255f + 0.5f), (byte)(Mathf.Clamp01(c.g) * 255f + 0.5f),
                (byte)(Mathf.Clamp01(c.b) * 255f + 0.5f), alpha);
        }

        static RealGroundStyle ResolveRealGround(TrackTheme theme, SurfaceType surf, bool offRoad, float rainWet01)
        {
            if (theme == TrackTheme.Riverside)
            {
                return new RealGroundStyle
                {
                    DustColor = RealSandBaseColor,
                    GritColor = new Color(0.36f, 0.31f, 0.24f, 0.94f),
                    DrySkidRgb = offRoad ? new Color32(166, 142, 102, 120) : new Color32(18, 17, 16, 175),
                    WetSkidRgb = new Color32(22, 20, 18, 155),
                    DustRateScale = 1.0f,
                    AlphaScale = 1.0f,
                    AllowTyreSmoke = !offRoad,
                    IsRainSpray = false,
                    IsSnow = false,
                    IsMud = false,
                    IsLooseFurrow = offRoad
                };
            }

            // Rain on paved/wet roads or rainy NeonCity/Factory/Meadow/Forest/Beach -> crisp water spray, never grey balls!
            bool rainActive = rainWet01 > 0.16f || (theme == TrackTheme.NeonCity && surf != SurfaceType.Snow && surf != SurfaceType.Ice);
            bool pavedSurface = surf == SurfaceType.Asphalt || surf == SurfaceType.Metal || surf == SurfaceType.Rock;
            if (rainActive && (!offRoad || theme == TrackTheme.NeonCity || theme == TrackTheme.RobotFactory)
                && theme != TrackTheme.Glacier && theme != TrackTheme.Swamp)
            {
                bool looseWet = surf == SurfaceType.Dirt || surf == SurfaceType.Sand || surf == SurfaceType.Gravel || surf == SurfaceType.Grass;
                return new RealGroundStyle
                {
                    DustColor = new Color(0.84f, 0.89f, 0.94f, 1f),
                    GritColor = looseWet ? new Color(0.32f, 0.25f, 0.18f, 0.92f) : new Color(0.76f, 0.82f, 0.88f, 0.84f),
                    DrySkidRgb = looseWet ? new Color32(112, 92, 64, 125) : new Color32(18, 19, 22, 165),
                    WetSkidRgb = looseWet ? new Color32(96, 78, 54, 130) : new Color32(16, 18, 21, 145),
                    DustRateScale = 0.95f,
                    AlphaScale = 0.72f,
                    AllowTyreSmoke = false,
                    IsRainSpray = true,
                    IsSnow = false,
                    IsMud = looseWet,
                    IsLooseFurrow = looseWet
                };
            }

            if (theme == TrackTheme.Glacier || surf == SurfaceType.Snow || surf == SurfaceType.Ice)
            {
                return new RealGroundStyle
                {
                    DustColor = new Color(0.95f, 0.97f, 1.00f, 1f),
                    GritColor = new Color(0.88f, 0.93f, 0.98f, 0.90f),
                    DrySkidRgb = new Color32(174, 192, 210, 120),
                    WetSkidRgb = new Color32(146, 168, 192, 120),
                    DustRateScale = 1.25f,
                    AlphaScale = 1.05f,
                    AllowTyreSmoke = false,
                    IsRainSpray = false,
                    IsSnow = true,
                    IsMud = false,
                    IsLooseFurrow = true
                };
            }

            switch (theme)
            {
                case TrackTheme.Swamp:
                    return new RealGroundStyle
                    {
                        DustColor = new Color(0.36f, 0.32f, 0.22f, 1f),
                        GritColor = new Color(0.22f, 0.19f, 0.12f, 0.95f),
                        DrySkidRgb = new Color32(84, 72, 48, 135),
                        WetSkidRgb = new Color32(68, 58, 38, 140),
                        DustRateScale = 0.95f,
                        AlphaScale = 0.95f,
                        AllowTyreSmoke = false,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = true,
                        IsLooseFurrow = true
                    };
                case TrackTheme.Farm:
                    return new RealGroundStyle
                    {
                        DustColor = offRoad ? new Color(0.50f, 0.40f, 0.28f, 1f) : new Color(0.64f, 0.53f, 0.38f, 1f),
                        GritColor = new Color(0.30f, 0.22f, 0.14f, 0.94f),
                        // Lighter earth/grass furrow instead of dark black lines.
                        DrySkidRgb = new Color32(140, 114, 78, 120),
                        WetSkidRgb = new Color32(98, 78, 52, 130),
                        DustRateScale = 1.05f,
                        AlphaScale = 0.96f,
                        AllowTyreSmoke = !offRoad && pavedSurface,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = offRoad || rainWet01 > 0.14f,
                        IsLooseFurrow = true
                    };
                case TrackTheme.SunnyMeadow:
                case TrackTheme.Forest:
                    {
                        bool isDirtSurface = offRoad || surf == SurfaceType.Dirt || surf == SurfaceType.Gravel || surf == SurfaceType.Grass;
                        return new RealGroundStyle
                        {
                            DustColor = offRoad
                                ? new Color(0.50f, 0.44f, 0.30f, 1f)
                                : (isDirtSurface ? new Color(0.64f, 0.53f, 0.38f, 1f) : new Color(0.58f, 0.50f, 0.38f, 1f)),
                            GritColor = offRoad ? new Color(0.28f, 0.30f, 0.19f, 0.92f) : new Color(0.34f, 0.28f, 0.21f, 0.94f),
                            // Dirt Rally, Iron Valley, Pine Hollow & off-road leave lighter earth furrows, NOT black lines!
                            DrySkidRgb = isDirtSurface ? new Color32(146, 118, 82, 122) : new Color32(22, 21, 20, 175),
                            WetSkidRgb = isDirtSurface ? new Color32(104, 84, 58, 128) : new Color32(24, 22, 20, 155),
                            DustRateScale = isDirtSurface ? 1.05f : 0.72f,
                            AlphaScale = isDirtSurface ? 0.92f : 0.85f,
                            AllowTyreSmoke = !isDirtSurface && pavedSurface,
                            IsRainSpray = false,
                            IsSnow = false,
                            IsMud = rainWet01 > 0.16f && isDirtSurface,
                            IsLooseFurrow = isDirtSurface
                        };
                    }
                case TrackTheme.Dunes:
                    return new RealGroundStyle
                    {
                        DustColor = new Color(0.84f, 0.74f, 0.52f, 1f),
                        GritColor = new Color(0.60f, 0.49f, 0.32f, 0.94f),
                        // Lighter sunlit sand furrow, never black lines.
                        DrySkidRgb = new Color32(182, 154, 104, 118),
                        WetSkidRgb = new Color32(142, 118, 78, 122),
                        DustRateScale = 1.22f,
                        AlphaScale = 1.02f,
                        AllowTyreSmoke = false,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = false,
                        IsLooseFurrow = true
                    };
                case TrackTheme.Beach:
                    return new RealGroundStyle
                    {
                        DustColor = new Color(0.82f, 0.77f, 0.62f, 1f),
                        GritColor = new Color(0.58f, 0.53f, 0.40f, 0.92f),
                        // Pale coastal sand furrow, never black lines.
                        DrySkidRgb = new Color32(188, 174, 134, 115),
                        WetSkidRgb = new Color32(146, 134, 102, 122),
                        DustRateScale = 1.12f,
                        AlphaScale = 0.96f,
                        AllowTyreSmoke = !offRoad && pavedSurface,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = false,
                        IsLooseFurrow = true
                    };
                case TrackTheme.Mesa:
                    return new RealGroundStyle
                    {
                        DustColor = new Color(0.74f, 0.50f, 0.36f, 1f),
                        GritColor = new Color(0.48f, 0.29f, 0.20f, 0.94f),
                        // Lighter terracotta-tan gravel furrow, not dark black lines.
                        DrySkidRgb = new Color32(168, 118, 84, 122),
                        WetSkidRgb = new Color32(128, 86, 60, 128),
                        DustRateScale = 1.15f,
                        AlphaScale = 0.98f,
                        AllowTyreSmoke = !offRoad && pavedSurface,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = false,
                        IsLooseFurrow = true
                    };
                case TrackTheme.Volcano:
                    return new RealGroundStyle
                    {
                        DustColor = new Color(0.38f, 0.36f, 0.37f, 1f),
                        GritColor = new Color(0.20f, 0.18f, 0.19f, 0.95f),
                        DrySkidRgb = new Color32(36, 33, 34, 165),
                        WetSkidRgb = new Color32(26, 24, 25, 150),
                        DustRateScale = 1.10f,
                        AlphaScale = 0.96f,
                        AllowTyreSmoke = !offRoad && surf == SurfaceType.Asphalt,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = false,
                        IsLooseFurrow = false
                    };
                case TrackTheme.Mine:
                    return new RealGroundStyle
                    {
                        DustColor = new Color(0.50f, 0.51f, 0.55f, 1f),
                        GritColor = new Color(0.32f, 0.33f, 0.37f, 0.94f),
                        DrySkidRgb = new Color32(72, 73, 80, 140),
                        WetSkidRgb = new Color32(52, 54, 60, 135),
                        DustRateScale = 0.98f,
                        AlphaScale = 0.92f,
                        AllowTyreSmoke = false,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = false,
                        IsLooseFurrow = false
                    };
                case TrackTheme.CandyCanyon:
                    return new RealGroundStyle
                    {
                        DustColor = offRoad ? new Color(0.46f, 0.30f, 0.19f, 1f) : new Color(0.88f, 0.80f, 0.68f, 1f),
                        GritColor = offRoad ? new Color(0.28f, 0.16f, 0.09f, 0.92f) : new Color(0.66f, 0.52f, 0.36f, 0.92f),
                        DrySkidRgb = offRoad ? new Color32(118, 78, 48, 120) : new Color32(186, 154, 114, 112),
                        WetSkidRgb = new Color32(96, 62, 38, 125),
                        DustRateScale = 0.95f,
                        AlphaScale = 0.90f,
                        AllowTyreSmoke = false,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = false,
                        IsLooseFurrow = true
                    };
                default: // RobotFactory, dry NeonCity
                    return new RealGroundStyle
                    {
                        DustColor = new Color(0.48f, 0.49f, 0.52f, 1f),
                        GritColor = new Color(0.28f, 0.29f, 0.32f, 0.94f),
                        DrySkidRgb = new Color32(22, 22, 26, 175),
                        WetSkidRgb = new Color32(16, 18, 22, 150),
                        DustRateScale = 0.62f,
                        AlphaScale = 0.78f,
                        AllowTyreSmoke = true,
                        IsRainSpray = false,
                        IsSnow = false,
                        IsMud = false,
                        IsLooseFurrow = false
                    };
            }
        }

        void UpdateRealLookWheelFX(float dt, LookTier tier, bool isBest, bool allowParticles,
                                   bool allowSkids, float lodRateScale,
                                   float fwd, float lat, float groundSpeed)
        {
            EnsureRealEmitters(tier);
            CullNearCamera(_realDustPS);

            TrackTheme theme = WorldLook.CurrentTheme;
            float rainWet01 = Weather.Active ? Mathf.Clamp01(Mathf.Max(Weather.RainAmount, Weather.Wetness)) : 0f;

            // Sync gentle breeze into the dust force module without allocations.
            var dForce = _realDustPS.forceOverLifetime;
            Vector3 wind = Weather.Active ? Weather.WindVector * 0.22f : Vector3.zero;
            dForce.x = 0.42f + wind.x;
            dForce.y = 0.05f;
            dForce.z = 0.20f + wind.z;

            if (groundSpeed < 0.75f)
            {
                _realLongDriftTimer = Mathf.Max(0f, _realLongDriftTimer - dt * 3f);
                for (int i = 0; i < 4; i++)
                {
                    if (_realWetTime[i] > 0f) _realWetTime[i] = Mathf.Max(0f, _realWetTime[i] - dt);
                    _hasLastWheelPos[i] = false;
                }
                EndAllGroundedSkids();
                return;
            }

            bool brakingHard = _car.ControlsEnabled && !_car.Frozen
                            && _car.Input.Throttle < -0.65f && fwd > BrakeMarkMinSpeed;
            bool handbraking = _car.ControlsEnabled && !_car.Frozen
                            && _car.Input.Handbrake && fwd > BrakeMarkMinSpeed;

            float fallbackSlipDeg = Mathf.Atan2(Mathf.Abs(lat), Mathf.Max(Mathf.Abs(fwd), 2.0f)) * Mathf.Rad2Deg;
            float rawFrontSlip = Mathf.Abs(_car.SlipFrontDeg);
            float rawRearSlip = Mathf.Abs(_car.SlipRearDeg);
            float frontSlipDeg = rawFrontSlip > 0.01f ? rawFrontSlip : fallbackSlipDeg * 0.75f;
            float rearSlipDeg = rawRearSlip > 0.01f ? rawRearSlip : fallbackSlipDeg;
            float frontGripUse = _car.GripUseFront > 0.01f ? _car.GripUseFront : (brakingHard ? 0.90f : Mathf.Clamp01(frontSlipDeg / 18f));
            float rearGripUse = _car.GripUseRear > 0.01f ? _car.GripUseRear : (_car.IsDrifting || handbraking ? 0.95f : Mathf.Clamp01(rearSlipDeg / 16f));

            bool isLongDrifting = (_car.IsDrifting || (rearSlipDeg > 12f && rearGripUse > 0.86f)) && groundSpeed > 6.5f && !_car.IsOffRoad;
            if (isLongDrifting) _realLongDriftTimer = Mathf.Min(4.0f, _realLongDriftTimer + dt);
            else _realLongDriftTimer = Mathf.Max(0f, _realLongDriftTimer - dt * 2.5f);

            int dustCap = _car.IsPlayer
                ? (isBest ? RealBestPlayerDustCap : RealBalancedPlayerDustCap)
                : (isBest ? RealBestRivalDustCap : RealBalancedRivalDustCap);
            int dustLive = _realDustPS.particleCount;

            bool[] wheelGrounded = _car.WheelGrounded;
            Vector3[] wheelPoints = _car.WheelPoint;
            Vector3[] wheelNormals = _car.WheelNormal;
            bool[] wheelOffRoad = _car.WheelOffRoad;

            bool isTank = _car.Vehicle == VehicleType.Tank;
            float scaleX = Mathf.Max(0.5f, transform.lossyScale.x);
            float scaleY = Mathf.Clamp(transform.lossyScale.y, 0.6f, isTank ? 1.05f : 1.15f);
            Vector3 carForward = transform.forward;
            Vector3 carRight = transform.right;
            Vector3 carVel = _car.Body != null ? _car.Body.linearVelocity : (carForward * fwd + carRight * lat);
            Color sunCol = ResolveRealSunColor();
            Color sunMul = Color.Lerp(Color.white, sunCol, theme == TrackTheme.Riverside ? 0.90f : 0.55f) * FX.RealAir();

            int wheelCount = _car.Vehicle == VehicleType.Bike ? 2 : 4;
            bool useDualRibs = _car.IsPlayer;
            if (!useDualRibs && Camera.main != null)
                useDualRibs = (transform.position - Camera.main.transform.position).sqrMagnitude <= 40f * 40f;

            // Keep gravel bounce plane aligned to the road height under the car.
            if (_gravelBouncePlane != null)
            {
                float avgY = transform.position.y - 0.35f;
                int gCount = 0;
                float sumY = 0f;
                for (int wi = 0; wi < wheelCount; wi++)
                {
                    if (wheelGrounded[wi]) { sumY += wheelPoints[wi].y; gCount++; }
                }
                if (gCount > 0) avgY = sumY / gCount;
                _gravelBouncePlane.position = new Vector3(transform.position.x, avgY + 0.02f, transform.position.z);
                _gravelBouncePlane.rotation = Quaternion.identity;
            }

            // Car-wide gravel/clump cap: strictly <= 6 clumps per second from drifting/muddy/dirt wheels.
            bool anyDriftingWheel = (_car.IsDrifting || handbraking || (rearSlipDeg > 11f && rearGripUse > 0.85f)
                || theme == TrackTheme.Swamp || _car.Surface.Type == SurfaceType.Dirt || _car.Surface.Type == SurfaceType.Gravel)
                && groundSpeed > 3.5f;
            int gravelBurstAvailable = 0;
            if (allowParticles && anyDriftingWheel && _realGravelPS != null)
            {
                float driftIntensity = Mathf.Clamp01(Mathf.Max(rearSlipDeg / 20f, _car.IsDrifting ? 0.65f : 0.25f));
                float gravelRate = Mathf.Min(RealMaxGravelPerSec, Mathf.Lerp(2.2f, RealMaxGravelPerSec, driftIntensity) * lodRateScale);
                _accumRealGravel = Mathf.Min(_accumRealGravel + gravelRate * dt, 2.0f);
                gravelBurstAvailable = (int)_accumRealGravel;
                _accumRealGravel -= gravelBurstAvailable;
            }
            else
            {
                _accumRealGravel = 0f;
            }

            float grimeDustAccum = 0f;
            float grimeMudAccum = 0f;

            for (int i = 0; i < wheelCount; i++)
            {
                if (_realWetTime[i] > 0f) _realWetTime[i] = Mathf.Max(0f, _realWetTime[i] - dt);

                if (!wheelGrounded[i])
                {
                    _ungroundedTime[i] += dt;
                    if (_ungroundedTime[i] > GroundLossGrace)
                    {
                        _skids[i].Reset();
                        _skidsRib2[i].Reset();
                    }
                    _accumRealDust[i] = 0f;
                    _accumRealSmoke[i] = 0f;
                    _hasLastWheelPos[i] = false;
                    continue;
                }
                _ungroundedTime[i] = 0f;

                bool isFront = _car.Vehicle == VehicleType.Bike ? (i == 0) : (i < 2);
                Vector3 normal = wheelNormals[i].sqrMagnitude > 0.01f ? wheelNormals[i] : Vector3.up;
                Vector3 contactPos = ComputeContactPatch(i, wheelPoints[i], normal, scaleY);

                // Advance wet tyre distance budget (25 m) and drying timer (9 s).
                if (_hasLastWheelPos[i])
                {
                    float stepDist = Vector3.Distance(contactPos, _lastWheelPos[i]);
                    if (stepDist < 4.5f && _realWetDist[i] > 0f)
                        _realWetDist[i] = Mathf.Max(0f, _realWetDist[i] - stepDist);
                }
                _lastWheelPos[i] = contactPos;
                _hasLastWheelPos[i] = true;

                float distFromEdge = ComputeDistanceFromRoadEdge(contactPos);
                bool offRoad = wheelOffRoad[i];
                bool nearEdgeSand = offRoad || distFromEdge <= RealEdgeSandBand;
                float edgeSand01 = offRoad ? 1.0f : Mathf.Clamp01(1f - distFromEdge / RealEdgeSandBand);

                RealGroundStyle groundStyle = ResolveRealGround(theme, _car.Surface.Type, offRoad, rainWet01);
                Color worldDustTint = new Color(
                    Mathf.Clamp01(groundStyle.DustColor.r * sunMul.r),
                    Mathf.Clamp01(groundStyle.DustColor.g * sunMul.g),
                    Mathf.Clamp01(groundStyle.DustColor.b * sunMul.b),
                    1f);

                float slipDeg = isFront ? frontSlipDeg : rearSlipDeg;
                float gripUse = isFront ? frontGripUse : rearGripUse;
                bool lateralSlide = slipDeg > 9.0f && gripUse > 0.85f;
                bool driftSlide = _car.IsDrifting && !isFront;
                bool handbrakeSlide = handbraking && !isFront;
                bool launchSpin = !isFront && _car.ControlsEnabled && !_car.Frozen
                               && _car.Input.Throttle > 0.85f && fwd > 0.8f && fwd < 7.5f && gripUse > 0.88f;

                float fromLateral = lateralSlide
                    ? Mathf.Lerp(0.18f, 1.0f, Mathf.Clamp01((slipDeg - 9.0f) / 14.0f))
                      * Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01((gripUse - 0.85f) / 0.15f))
                    : 0f;
                float fromDrift = driftSlide ? Mathf.Lerp(0.45f, 0.95f, Mathf.Clamp01(slipDeg / 22.0f)) : 0f;
                float brakeMag = brakingHard ? Mathf.Clamp01((-_car.Input.Throttle - 0.65f) / 0.35f) : 0f;
                float fromBrake = brakingHard ? Mathf.Lerp(0.40f, 0.90f, brakeMag) * (isFront ? 0.85f : 0.95f) : 0f;
                float fromHandbrake = handbrakeSlide ? 0.92f : 0f;
                float fromLaunch = launchSpin ? Mathf.Lerp(0.35f, 0.65f, Mathf.Clamp01((gripUse - 0.88f) / 0.12f)) : 0f;
                float slideStrength = Mathf.Max(
                    Mathf.Max(fromLateral, fromDrift),
                    Mathf.Max(Mathf.Max(fromBrake, fromHandbrake), fromLaunch));

                Vector3 sideAxis = Vector3.ProjectOnPlane(carRight, normal);
                if (sideAxis.sqrMagnitude < 1e-4f) sideAxis = carRight;
                sideAxis.Normalize();

                // ---- 1. Real Tyre Marks: fine dark rubber on asphalt, lighter furrows on dirt/sand/snow ----
                bool onKerb = (!groundStyle.IsLooseFurrow && offRoad) || distFromEdge < RealKerbBreakBand || normal.y < 0.965f;
                bool kerbCrossed = onKerb != _wheelWasOnKerb[i];
                _wheelWasOnKerb[i] = onKerb;

                float wetStrength = (_realWetDist[i] > 0.01f && _realWetTime[i] > 0.01f)
                    ? Mathf.Clamp01(_realWetDist[i] / RealWetTrackLength) * Mathf.Clamp01(_realWetTime[i] / RealWetDrySeconds)
                    : (groundStyle.IsRainSpray ? 0.42f : 0f);

                float tankWidthMul = isTank ? 1.55f : 1.0f;
                float ribHalfW = (groundStyle.IsLooseFurrow ? 0.064f : 0.046f) * scaleX * tankWidthMul;
                float ribOffset = (groundStyle.IsLooseFurrow ? 0.068f : 0.052f) * scaleX * tankWidthMul;
                float singleThinHalfW = (groundStyle.IsLooseFurrow ? 0.128f : 0.096f) * scaleX * tankWidthMul;

                if (!allowSkids || onKerb || kerbCrossed || groundSpeed < 1.6f || RealHazardMeshes.OverPool(contactPos))
                {
                    if (_skids[i].Active)
                        SkidMarks.EndStrip(ref _skids[i], true, contactPos - sideAxis * ribOffset, normal, ribHalfW, true);
                    if (_skidsRib2[i].Active)
                        SkidMarks.EndStrip(ref _skidsRib2[i], true, contactPos + sideAxis * ribOffset, normal, ribHalfW, true);
                }
                else
                {
                    float speedGate = Mathf.Clamp01((groundSpeed - 1.6f) / 3.0f);
                    float slideDryAlpha = (!isFront || brakingHard || (lateralSlide && slipDeg > 13f)) && slideStrength > 0.04f
                        ? Mathf.Clamp01(slideStrength * 0.88f) * speedGate
                        : 0f;
                    // On dirt, sand, gravel and snow leave gentle continuous lighter furrows behind rear wheels.
                    float furrowAlpha = (groundStyle.IsLooseFurrow && !isFront) ? (0.34f * speedGate) : 0f;
                    float dryAlpha = Mathf.Max(slideDryAlpha, furrowAlpha);
                    float wetAlpha = wetStrength > 0.02f ? (0.58f * wetStrength * speedGate) : 0f;

                    bool emitWet = wetAlpha > dryAlpha && wetAlpha > 0.03f;
                    bool emitDry = !emitWet && dryAlpha > 0.04f;

                    if (emitWet || emitDry)
                    {
                        Color32 markCol;
                        if (emitWet)
                        {
                            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(wetAlpha * groundStyle.WetSkidRgb.a), 0, 175);
                            markCol = RealMarkColor(groundStyle.WetSkidRgb, a, groundStyle);
                        }
                        else
                        {
                            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(dryAlpha * groundStyle.DrySkidRgb.a), 0, 185);
                            markCol = RealMarkColor(groundStyle.DrySkidRgb, a, groundStyle);
                        }

                        if (useDualRibs && (!emitWet || _car.IsPlayer))
                        {
                            SkidMarks.AddSample(ref _skids[i], contactPos - sideAxis * ribOffset, normal, ribHalfW, markCol);
                            SkidMarks.AddSample(ref _skidsRib2[i], contactPos + sideAxis * ribOffset, normal, ribHalfW, markCol);
                        }
                        else
                        {
                            SkidMarks.AddSample(ref _skids[i], contactPos, normal, singleThinHalfW, markCol);
                            if (_skidsRib2[i].Active)
                                SkidMarks.EndStrip(ref _skidsRib2[i], true, contactPos + sideAxis * ribOffset, normal, ribHalfW, true);
                        }
                    }
                    else
                    {
                        if (_skids[i].Active)
                            SkidMarks.EndStrip(ref _skids[i], true, contactPos - sideAxis * ribOffset, normal, ribHalfW, false);
                        if (_skidsRib2[i].Active)
                            SkidMarks.EndStrip(ref _skidsRib2[i], true, contactPos + sideAxis * ribOffset, normal, ribHalfW, false);
                    }
                }

                if (!allowParticles) continue;

                Vector3 backDir = Vector3.ProjectOnPlane(-carForward, normal);
                if (backDir.sqrMagnitude < 1e-4f) backDir = -carForward;
                backDir.Normalize();
                float sideSign = WheelSideSign(_car.Vehicle, i);
                Vector3 outDir = sideAxis * sideSign;

                // ---- 2. Real Ground Dust / Snow Powder / Rain Water Spray ----
                // Keep tank emission strictly on the rear tracks so nothing rises in front of the chase camera.
                bool emitDustWheel = isTank
                    ? !isFront
                    : (!isFront || offRoad || edgeSand01 > 0.45f || brakingHard || groundStyle.IsRainSpray);

                if (emitDustWheel && !_wheelInRealPuddle[i])
                {
                    float axleWeight = isFront ? (offRoad ? 0.50f : 0.35f) : 1.0f;
                    float walkToCruise = Mathf.Clamp01((groundSpeed - 0.8f) / 14.0f);
                    float boost = slideStrength * 1.40f + (brakingHard ? 0.80f : 0f) + edgeSand01 * 1.15f + (offRoad ? 0.65f : 0f);
                    float wetDamp = groundStyle.IsRainSpray ? 1.0f : Mathf.Lerp(1.0f, 0.25f, wetStrength);
                    float dustIntensity = Mathf.Clamp01((0.18f + walkToCruise * 0.55f + boost * 0.62f) * wetDamp);

                    if (groundStyle.IsRainSpray)
                    {
                        // Wet roads in rain: small splashes (tiles 8..11) + drop bursts (12..15) + low mist (0..7 at 0.10).
                        if (!isFront && groundSpeed > 4.2f)
                        {
                            float sprayRate = (_car.IsPlayer ? (isBest ? 12f : 7.5f) : 4.5f) * (0.35f + walkToCruise * 0.85f) * lodRateScale;
                            _accumRealDust[i] += sprayRate * dt;
                            int sEmit = (int)_accumRealDust[i];
                            if (sEmit > 2) sEmit = 2;
                            if (sEmit > 0)
                            {
                                _accumRealDust[i] -= sEmit;
                                for (int k = 0; k < sEmit; k++)
                                    EmitRealWetRoadSpray(contactPos, normal, carVel, backDir, outDir, walkToCruise, sunCol, scaleY, dustLive < dustCap);
                            }
                        }
                    }
                    else if (dustLive < dustCap)
                    {
                        // Overlapping medium-sized puffs (tiles 0..7) <= 2.2 m.
                        float baseRate = _car.IsPlayer
                            ? (isBest ? 14.5f : 9.2f)
                            : (isBest ? 6.2f : 4.0f);
                        if (isTank) baseRate *= 0.85f;
                        float rate = baseRate * groundStyle.DustRateScale * (0.28f + walkToCruise * 0.78f + boost * 0.90f) * axleWeight * wetDamp * lodRateScale;

                        _accumRealDust[i] += rate * dt;
                        int toEmit = (int)_accumRealDust[i];
                        if (toEmit > 3) toEmit = 3;
                        if (toEmit > 0)
                        {
                            _accumRealDust[i] -= toEmit;
                            for (int k = 0; k < toEmit && dustLive < dustCap; k++)
                            {
                                EmitRealDustParticle(contactPos, normal, carVel, backDir, outDir,
                                    dustIntensity, edgeSand01, slideStrength, worldDustTint, groundStyle.AlphaScale,
                                    groundStyle.IsSnow, isTank, scaleY);
                                dustLive++;
                            }
                        }

                        // Snow worlds: crisp snow flakes from row 3 (tiles 12..15) alongside white powder.
                        if (groundStyle.IsSnow && !isFront && groundSpeed > 3.5f && _realWaterDropBurstPS != null
                            && Random.value < (isBest ? 0.55f : 0.34f) * lodRateScale)
                        {
                            EmitRealSnowFlakeBurst(contactPos, normal, carVel, backDir, outDir, walkToCruise, scaleY);
                        }
                    }

                    // Gentle nudge to CarGrime only during off-road/drift (CarGrime enforces the slow 2-lap world caps).
                    if (!isFront && !groundStyle.IsRainSpray && (offRoad || slideStrength > 0.35f))
                        grimeDustAccum += (0.0006f + (offRoad ? 0.0008f : 0f)) * dt;
                    if (!isFront && groundStyle.IsMud && (offRoad || slideStrength > 0.25f))
                        grimeMudAccum += (0.0010f + slideStrength * 0.0012f) * dt;
                }

                // ---- 3. Small dark mud/gravel clumps (3..8 cm) thrown up in arcs (<= 6/s total, 1 bounce) ----
                if (!isFront && !groundStyle.IsSnow && !groundStyle.IsRainSpray && gravelBurstAvailable > 0
                    && (_car.IsDrifting || handbraking || slideStrength > 0.38f || groundStyle.IsMud || groundStyle.IsLooseFurrow))
                {
                    EmitRealGravelStone(contactPos, normal, carVel, backDir, outDir, groundStyle.GritColor, groundStyle.IsMud, scaleY);
                    gravelBurstAvailable--;
                }

                // ---- 4. Tyre smoke only in long drifts on clean dry road/stone: whiter and thinner ----
                if (!isFront && groundStyle.AllowTyreSmoke && _realLongDriftTimer > 0.65f && !nearEdgeSand && !_wheelInRealPuddle[i] && wetStrength < 0.08f && dustLive < dustCap)
                {
                    float smokeStrength = Mathf.Clamp01((_realLongDriftTimer - 0.65f) / 0.90f) * Mathf.Clamp01(slideStrength);
                    float smokeRate = (_car.IsPlayer ? (isBest ? 8.5f : 5.2f) : 3.0f) * smokeStrength * lodRateScale;
                    _accumRealSmoke[i] += smokeRate * dt;
                    int sEmit = (int)_accumRealSmoke[i];
                    if (sEmit > 2) sEmit = 2;
                    if (sEmit > 0)
                    {
                        _accumRealSmoke[i] -= sEmit;
                        for (int k = 0; k < sEmit && dustLive < dustCap; k++)
                        {
                            EmitRealTyreSmoke(contactPos, normal, carVel, backDir, outDir, smokeStrength, sunCol, scaleY);
                            dustLive++;
                        }
                    }
                }
            }

            if (grimeDustAccum > 0f || grimeMudAccum > 0f)
            {
                var grime = CarGrime.Of(_car);
                if (grime != null)
                {
                    if (grimeDustAccum > 0f) grime.AddDust(grimeDustAccum);
                    if (grimeMudAccum > 0f) grime.AddMud(grimeMudAccum);
                }
            }
        }

        void EmitRealDustParticle(Vector3 contactPos, Vector3 normal, Vector3 carVel,
                                  Vector3 backDir, Vector3 outDir,
                                  float dustIntensity, float edgeSand01, float slideStrength,
                                  Color dustTint, float alphaScale, bool isSnow, bool isTank, float scaleY)
        {
            // Alpha peak 0.10..0.28 (snow powder ~0.20), size grows ~2.1x over life and stays strictly <= 2.2 m.
            float rawAlpha = isSnow
                ? Mathf.Lerp(0.14f, 0.22f, dustIntensity)
                : Mathf.Lerp(0.10f, 0.24f, Mathf.Clamp01(dustIntensity * 0.72f + edgeSand01 * 0.25f + slideStrength * 0.25f));
            float alpha = Mathf.Clamp(rawAlpha * alphaScale, 0.08f, 0.27f);
            Color col = Vary(dustTint, 0.03f);
            col.a = alpha;

            float backOff = isTank ? Random.Range(0.45f, 0.95f) : Random.Range(0.18f, 0.52f);
            Vector3 spawnPos = contactPos
                             + backDir * backOff * scaleY
                             + outDir * Random.Range(-0.12f, 0.24f) * scaleY
                             + normal * Random.Range(0.08f, isTank ? 0.14f : 0.20f) * scaleY;

            // Keep dust low and trailing behind wheels so it never walls off the chase camera.
            Vector3 vel = carVel * (isTank ? 0.16f : 0.22f)
                        + backDir * Random.Range(0.45f, 1.35f)
                        + outDir * (Random.Range(0.12f, 0.85f) + slideStrength * 0.80f)
                        + normal * Random.Range(0.08f, isTank ? 0.22f : 0.34f);

            float maxPeak = isTank ? 1.85f : RealMaxPuffSize;
            float peakSize = Mathf.Clamp(
                Mathf.Lerp(1.05f, maxPeak, dustIntensity) * Random.Range(0.86f, 1.06f) * scaleY,
                0.70f, RealMaxPuffSize);

            var ep = new ParticleSystem.EmitParams();
            ep.position = spawnPos;
            ep.velocity = vel;
            ep.startSize = peakSize;
            ep.startLifetime = Random.Range(1.05f, 1.85f);
            ep.startColor = col;
            ep.rotation = Random.Range(0f, 360f);
            ep.angularVelocity = Random.Range(-18f, 18f);
            _realDustPS.Emit(ep, 1);
        }

        void EmitRealSnowFlakeBurst(Vector3 contactPos, Vector3 normal, Vector3 carVel,
                                    Vector3 backDir, Vector3 outDir, float speed01, float scaleY)
        {
            var ep = new ParticleSystem.EmitParams();
            ep.position = contactPos + (backDir * Random.Range(0.15f, 0.40f) + outDir * Random.Range(-0.10f, 0.22f) + normal * 0.10f) * scaleY;
            ep.velocity = carVel * 0.22f
                        + backDir * Random.Range(1.4f, 3.8f) * Mathf.Lerp(0.6f, 1.2f, speed01)
                        + outDir * Random.Range(0.2f, 1.4f)
                        + normal * Random.Range(0.9f, 2.2f);
            ep.startSize = Random.Range(0.32f, 0.68f) * scaleY;
            ep.startLifetime = Random.Range(0.34f, 0.62f);
            ep.startColor = new Color(0.96f, 0.98f, 1.00f, Random.Range(0.64f, 0.86f)) * FX.RealAir();
            ep.rotation = Random.Range(0f, 360f);
            ep.angularVelocity = Random.Range(-55f, 55f);
            _realWaterDropBurstPS.Emit(ep, 1);
        }

        void EmitRealWetRoadSpray(Vector3 contactPos, Vector3 normal, Vector3 carVel,
                                  Vector3 backDir, Vector3 outDir, float speed01,
                                  Color sunCol, float scaleY, bool allowMist)
        {
            Color waterCol = new Color(
                Mathf.Clamp01(0.88f * Mathf.Lerp(1f, sunCol.r, 0.25f)),
                Mathf.Clamp01(0.93f * Mathf.Lerp(1f, sunCol.g, 0.25f)),
                0.98f, 1f);

            waterCol *= FX.RealAir();
            waterCol.a = 1f;

            // Small standing splash behind the wet tyre (tiles 8..11), gone before it falls back onto the road.
            if (_realWaterSplashPS != null && Random.value < 0.40f)
            {
                float upS = Random.Range(0.55f, 1.15f);
                var epS = new ParticleSystem.EmitParams();
                epS.position = contactPos + (backDir * Random.Range(0.10f, 0.26f) + outDir * Random.Range(0.02f, 0.14f)) * scaleY + normal * 0.05f;
                epS.velocity = carVel * 0.24f
                             + backDir * Random.Range(1.2f, 3.2f) * Mathf.Lerp(0.6f, 1.25f, speed01)
                             + outDir * Random.Range(0.35f, 1.10f)
                             + normal * upS;
                epS.startSize = Mathf.Lerp(0.32f, 0.62f, speed01) * Random.Range(0.85f, 1.15f) * scaleY;
                epS.startLifetime = LifeAbove(upS, 0.05f, 1.45f, Random.Range(0.22f, 0.36f));
                epS.startColor = new Color(waterCol.r, waterCol.g, waterCol.b, Mathf.Lerp(0.18f, 0.30f, speed01));
                epS.rotation = Random.Range(-18f, 18f);
                epS.angularVelocity = Random.Range(-12f, 12f);
                _realWaterSplashPS.Emit(epS, 1);
            }

            // A few loose drops (tiles 12..15).
            if (_realWaterDropBurstPS != null && Random.value < 0.35f)
            {
                float upD = Random.Range(0.95f, 1.95f) * Mathf.Lerp(0.6f, 1.2f, speed01);
                float sizeD = Mathf.Lerp(0.26f, 0.48f, speed01) * Random.Range(0.80f, 1.18f) * scaleY;
                var epD = new ParticleSystem.EmitParams();
                epD.position = contactPos + (backDir * Random.Range(0.12f, 0.30f) + outDir * Random.Range(-0.06f, 0.18f)) * scaleY + normal * (sizeD * 0.5f + 0.04f);
                epD.velocity = carVel * 0.26f
                             + backDir * Random.Range(1.8f, 4.4f) * Mathf.Lerp(0.6f, 1.25f, speed01)
                             + outDir * Random.Range(0.35f, 1.55f)
                             + normal * upD;
                epD.startSize = sizeD;
                epD.startLifetime = LifeAbove(upD, 0.04f, 1.55f, Random.Range(0.26f, 0.44f));
                epD.startColor = new Color(waterCol.r, waterCol.g, waterCol.b, Mathf.Lerp(0.20f, 0.34f, speed01));
                epD.rotation = Random.Range(0f, 360f);
                epD.angularVelocity = Random.Range(-45f, 45f);
                _realWaterDropBurstPS.Emit(epD, 1);
            }

            // The spray itself: low soft mist trailing the wheel (tiles 0..7).
            if (allowMist && _realDustPS != null)
            {
                float sizeM = Mathf.Clamp(Mathf.Lerp(0.55f, 1.10f, speed01) * scaleY, 0.50f, RealMaxPuffSize);
                var epM = new ParticleSystem.EmitParams();
                epM.position = contactPos + backDir * (Random.Range(0.24f, 0.58f) * scaleY) + normal * (sizeM * 0.30f);
                epM.velocity = carVel * 0.24f + backDir * Random.Range(0.8f, 1.8f) + outDir * Random.Range(0.10f, 0.55f) + normal * Random.Range(0.12f, 0.32f);
                epM.startSize = sizeM;
                epM.startLifetime = Random.Range(0.50f, 0.90f);
                epM.startColor = new Color(waterCol.r, waterCol.g, waterCol.b, Random.Range(0.12f, 0.20f));
                epM.rotation = Random.Range(0f, 360f);
                epM.angularVelocity = Random.Range(-15f, 15f);
                _realDustPS.Emit(epM, 1);
            }
        }

        void EmitRealTyreSmoke(Vector3 contactPos, Vector3 normal, Vector3 carVel,
                               Vector3 backDir, Vector3 outDir, float smokeStrength,
                               Color sunCol, float scaleY)
        {
            // Whiter and thinner than street dust, only during long drifts on clean stone/asphalt.
            Color col = new Color(
                Mathf.Clamp01(0.92f * Mathf.Lerp(1f, sunCol.r, 0.45f)),
                Mathf.Clamp01(0.91f * Mathf.Lerp(1f, sunCol.g, 0.45f)),
                Mathf.Clamp01(0.90f * Mathf.Lerp(1f, sunCol.b, 0.45f)),
                Mathf.Lerp(0.10f, 0.18f, smokeStrength)) * FX.RealAir();

            var ep = new ParticleSystem.EmitParams();
            ep.position = contactPos + (backDir * Random.Range(0.12f, 0.35f) + normal * Random.Range(0.10f, 0.18f)) * scaleY;
            ep.velocity = carVel * 0.22f
                        + backDir * Random.Range(0.35f, 0.95f)
                        + outDir * Random.Range(0.25f, 1.05f)
                        + normal * Random.Range(0.20f, 0.46f);
            ep.startSize = Mathf.Clamp(Mathf.Lerp(1.05f, 1.75f, smokeStrength) * Random.Range(0.88f, 1.12f) * scaleY, 0.80f, RealMaxPuffSize);
            ep.startLifetime = Random.Range(0.95f, 1.55f);
            ep.startColor = col;
            ep.rotation = Random.Range(0f, 360f);
            ep.angularVelocity = Random.Range(-18f, 18f);
            _realDustPS.Emit(ep, 1);
        }

        void EmitRealGravelStone(Vector3 contactPos, Vector3 normal, Vector3 carVel,
                                 Vector3 backDir, Vector3 outDir, Color gritColor, bool isMudClump, float scaleY)
        {
            if (_realGravelPS == null) return;
            Color col = Vary(gritColor, 0.05f);

            var ep = new ParticleSystem.EmitParams();
            ep.position = contactPos + (backDir * 0.14f + outDir * Random.Range(-0.10f, 0.18f) + normal * 0.07f) * scaleY;
            ep.velocity = carVel * 0.15f
                        + backDir * Random.Range(2.0f, 6.8f)
                        + outDir * Random.Range(-0.75f, 1.75f)
                        + normal * Random.Range(1.55f, 3.15f);
            // Strictly 3 to 8 cm small dark mud/gravel clumps.
            ep.startSize = isMudClump ? Random.Range(0.042f, 0.080f) : Random.Range(0.030f, 0.068f);
            ep.startLifetime = Random.Range(0.45f, 0.72f);
            ep.startColor = col;
            _realGravelPS.Emit(ep, 1);
        }

        void EmitRealPuddleSplash(int wheelIndex, Vector3 contactPos, Vector3 normal,
                                  Vector3 carVel, float groundSpeed, float speed01,
                                  bool isBest, bool freshEntry)
        {
            if (_realWaterSplashPS == null || _realWaterDropBurstPS == null) return;

            float scaleY = Mathf.Clamp(transform.lossyScale.y, 0.6f, 1.15f);
            Vector3 carFwd = transform.forward;
            Vector3 carRight = transform.right;

            Vector3 backDir = Vector3.ProjectOnPlane(-carFwd, normal);
            if (backDir.sqrMagnitude < 1e-4f) backDir = -carFwd;
            backDir.Normalize();
            Vector3 sideAxis = Vector3.ProjectOnPlane(carRight, normal);
            if (sideAxis.sqrMagnitude < 1e-4f) sideAxis = carRight;
            sideAxis.Normalize();

            Color sunCol = ResolveRealSunColor();
            Color waterCol = new Color(
                Mathf.Clamp01(0.92f * Mathf.Lerp(1f, sunCol.r, 0.30f)),
                Mathf.Clamp01(0.96f * Mathf.Lerp(1f, sunCol.g, 0.30f)),
                1.00f, 1f) * FX.RealAir();
            float speedScale = Mathf.Lerp(0.55f, 1.40f, speed01);

            // 1. Standing splash fans (tiles 8..11) to BOTH sides of the wheel, opening & falling under gravity.
            int sheetCount = freshEntry
                ? (speed01 > 0.55f ? 6 : 4)
                : (_car.IsPlayer ? 2 : 1);

            for (int s = 0; s < sheetCount; s++)
            {
                float sideSign = (s & 1) == 0 ? -1f : 1f;
                Vector3 outSide = sideAxis * sideSign;

                var ep = new ParticleSystem.EmitParams();
                ep.position = contactPos + (outSide * Random.Range(0.10f, 0.24f) + backDir * Random.Range(-0.08f, 0.16f)) * scaleY;
                ep.velocity = carVel * 0.24f
                            + outSide * (Random.Range(1.6f, 3.4f) * speedScale)
                            + normal * (Random.Range(1.2f, 2.6f) * speedScale)
                            + backDir * (Random.Range(0.2f, 1.2f) * speedScale);
                ep.startSize = Mathf.Lerp(0.55f, 1.25f, speed01) * Random.Range(0.86f, 1.14f) * scaleY;
                ep.startLifetime = Random.Range(0.35f, 0.60f);
                ep.startColor = new Color(waterCol.r, waterCol.g, waterCol.b, Mathf.Lerp(0.48f, 0.74f, speed01));
                ep.rotation = sideSign * Random.Range(6f, 22f);
                ep.angularVelocity = Random.Range(-14f, 14f);
                _realWaterSplashPS.Emit(ep, 1);
            }

            // 2. Loose bursts of drops (tiles 12..15) sprayed outward to both sides.
            int burstCount = freshEntry
                ? (_car.IsPlayer ? (isBest ? 10 : 7) : 5)
                : (_car.IsPlayer ? 3 : 2);
            Vector3 inheritVel = carVel * 0.28f;
            for (int d = 0; d < burstCount; d++)
            {
                float sideSign = (d & 1) == 0 ? -1f : 1f;
                Vector3 outSide = sideAxis * sideSign;

                var ep = new ParticleSystem.EmitParams();
                ep.position = contactPos + (outSide * Random.Range(0.08f, 0.26f) + backDir * Random.Range(-0.10f, 0.18f) + normal * 0.08f) * scaleY;
                ep.velocity = inheritVel
                            + outSide * (Random.Range(2.0f, 4.6f) * speedScale)
                            + normal * (Random.Range(1.6f, 3.8f) * speedScale)
                            + backDir * (Random.Range(0.2f, 1.8f) * speedScale);
                ep.startSize = Mathf.Lerp(0.42f, 0.92f, speed01) * Random.Range(0.78f, 1.22f) * scaleY;
                ep.startLifetime = Mathf.Lerp(0.32f, 0.56f, speed01) * Random.Range(0.85f, 1.15f);
                ep.startColor = Vary(new Color(waterCol.r, waterCol.g, waterCol.b, Random.Range(0.62f, 0.86f)), 0.03f);
                ep.rotation = Random.Range(0f, 360f);
                ep.angularVelocity = Random.Range(-50f, 50f);
                _realWaterDropBurstPS.Emit(ep, 1);
            }

            // 3. Fine water mist (tiles 0..7, alpha ~0.10) hanging briefly over the splash.
            if (_realDustPS != null)
            {
                int mistCount = freshEntry ? (isBest ? 4 : 3) : 1;
                for (int m = 0; m < mistCount; m++)
                {
                    float sideSign = (m & 1) == 0 ? -1f : 1f;
                    var ep = new ParticleSystem.EmitParams();
                    ep.position = contactPos + (sideAxis * (sideSign * Random.Range(0.10f, 0.40f)) + normal * Random.Range(0.12f, 0.30f)) * scaleY;
                    ep.velocity = carVel * 0.22f
                                + sideAxis * (sideSign * Random.Range(0.6f, 1.9f) * speedScale)
                                + normal * Random.Range(0.28f, 0.85f);
                    ep.startSize = Mathf.Clamp(Mathf.Lerp(0.85f, 1.55f, speed01) * Random.Range(0.85f, 1.15f) * scaleY, 0.70f, RealMaxPuffSize);
                    ep.startLifetime = Random.Range(0.55f, 0.95f);
                    ep.startColor = new Color(waterCol.r, waterCol.g, waterCol.b, Random.Range(0.08f, 0.12f));
                    ep.rotation = Random.Range(0f, 360f);
                    ep.angularVelocity = Random.Range(-16f, 16f);
                    _realDustPS.Emit(ep, 1);
                }
            }
        }

        /// <summary>
        /// Best-tier camera lens splash drops rendered as tiny pooled screen-space quads in a
        /// single dynamic mesh (zero UI overhead, zero per-frame allocations).
        /// </summary>
        sealed class RealLensDrops : MonoBehaviour
        {
            const int MaxDrops = 12;
            const float DropLife = 1.2f;

            struct Drop
            {
                public bool Active;
                public float Age;
                public float NormX;
                public float NormY;
                public float SizeFrac;
                public float SlideSpeed;
            }

            static RealLensDrops _instance;

            Camera _cam;
            Mesh _mesh;
            MeshRenderer _renderer;
            readonly Drop[] _drops = new Drop[MaxDrops];
            readonly Vector3[] _verts = new Vector3[MaxDrops * 4];
            readonly Vector2[] _uvs = new Vector2[MaxDrops * 4];
            readonly Color32[] _cols = new Color32[MaxDrops * 4];
            readonly int[] _tris = new int[MaxDrops * 6];
            int _cursor;

            internal static void ResetStatics()
            {
                _instance = null;
            }

            internal static void Cleanup()
            {
                if (_instance != null)
                {
                    var go = _instance.gameObject;
                    _instance = null;
                    Build.SafeDestroy(go);
                }
            }

            internal static void Prepare()
            {
                if (_instance != null || !RealLook.Active || LookSettings.Current != LookTier.Best) return;
                _instance = new GameObject("CR_RealLensDrops").AddComponent<RealLensDrops>();
            }

            internal static void Splash(Camera cam, int count)
            {
                if (FXShutdown.Quitting || !Application.isPlaying || cam == null) return;
                if (!RealLook.Active || LookSettings.Current != LookTier.Best || FinishReplay.ReducedEffects) return;

                Prepare();
                _instance._cam = cam;
                _instance.AddDrops(count);
            }

            void Awake()
            {
                for (int i = 0; i < MaxDrops; i++)
                {
                    int v = i * 4;
                    _uvs[v + 0] = new Vector2(0f, 0f);
                    _uvs[v + 1] = new Vector2(1f, 0f);
                    _uvs[v + 2] = new Vector2(0f, 1f);
                    _uvs[v + 3] = new Vector2(1f, 1f);

                    int t = i * 6;
                    _tris[t + 0] = v + 0;
                    _tris[t + 1] = v + 2;
                    _tris[t + 2] = v + 1;
                    _tris[t + 3] = v + 1;
                    _tris[t + 4] = v + 2;
                    _tris[t + 5] = v + 3;
                }

                _mesh = new Mesh { name = "CR_RealLensDrops_Mesh" };
                _mesh.MarkDynamic();
                _mesh.SetVertices(_verts);
                _mesh.SetUVs(0, _uvs);
                _mesh.SetColors(_cols);
                _mesh.SetTriangles(_tris, 0, false);
                _mesh.bounds = new Bounds(Vector3.forward, Vector3.one * 4f);

                var mf = gameObject.AddComponent<MeshFilter>();
                mf.sharedMesh = _mesh;

                Material mat = MatFactory.TransparentSurface(
                    FXTextures.RealLensDrop, Color.white, false, true, 40, 0.0f, 0.01f);

                _renderer = gameObject.AddComponent<MeshRenderer>();
                _renderer.sharedMaterial = mat;
                _renderer.shadowCastingMode = ShadowCastingMode.Off;
                _renderer.receiveShadows = false;
                _renderer.lightProbeUsage = LightProbeUsage.Off;
                _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _renderer.enabled = false;
            }

            void OnDestroy()
            {
                if (_instance == this) _instance = null;
                if (_mesh != null)
                {
                    Build.SafeDestroy(_mesh);
                    _mesh = null;
                }
            }

            void AddDrops(int count)
            {
                int clamped = Mathf.Clamp(count, 3, 6);
                for (int k = 0; k < clamped; k++)
                {
                    int idx = _cursor;
                    _cursor = (_cursor + 1) % MaxDrops;
                    _drops[idx] = new Drop
                    {
                        Active = true,
                        Age = 0f,
                        NormX = Random.Range(-0.82f, 0.82f),
                        NormY = Random.Range(-0.55f, 0.78f),
                        SizeFrac = Random.Range(0.014f, 0.026f),
                        SlideSpeed = Random.Range(0.035f, 0.085f)
                    };
                }
            }

            void LateUpdate()
            {
                if (_mesh == null || _renderer == null) return;

                if (!RealLook.Active || LookSettings.Current != LookTier.Best || FinishReplay.ReducedEffects)
                {
                    ClearAll();
                    return;
                }

                Camera cam = _cam != null ? _cam : Camera.main;
                if (cam == null)
                {
                    if (_renderer.enabled) _renderer.enabled = false;
                    return;
                }

                float dt = Mathf.Min(Time.deltaTime, 0.06f);
                transform.position = cam.transform.position;
                transform.rotation = cam.transform.rotation;

                float planeZ = Mathf.Max(0.32f, cam.nearClipPlane + 0.22f);
                float halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * planeZ;
                float halfW = halfH * cam.aspect;

                bool anyAlive = false;
                for (int i = 0; i < MaxDrops; i++)
                {
                    int v = i * 4;
                    if (!_drops[i].Active)
                    {
                        _verts[v + 0] = _verts[v + 1] = _verts[v + 2] = _verts[v + 3] = Vector3.zero;
                        continue;
                    }

                    _drops[i].Age += dt;
                    if (_drops[i].Age >= DropLife)
                    {
                        _drops[i].Active = false;
                        _verts[v + 0] = _verts[v + 1] = _verts[v + 2] = _verts[v + 3] = Vector3.zero;
                        continue;
                    }

                    anyAlive = true;
                    float age = _drops[i].Age;
                    float slideGate = age > 0.16f ? 1f : 0.15f;
                    _drops[i].NormY -= _drops[i].SlideSpeed * slideGate * dt;

                    float fadeIn = Mathf.Clamp01(age / 0.06f);
                    float fadeOut = Mathf.Clamp01((DropLife - age) / 0.48f);
                    byte alpha = (byte)Mathf.Clamp(Mathf.RoundToInt(fadeIn * fadeOut * 195f), 0, 210);

                    float cx = _drops[i].NormX * halfW;
                    float cy = _drops[i].NormY * halfH;
                    float r = _drops[i].SizeFrac * halfH;
                    float ry = r * (slideGate > 0.5f ? 1.24f : 1.04f);

                    _verts[v + 0] = new Vector3(cx - r, cy - ry, planeZ);
                    _verts[v + 1] = new Vector3(cx + r, cy - ry, planeZ);
                    _verts[v + 2] = new Vector3(cx - r, cy + ry, planeZ);
                    _verts[v + 3] = new Vector3(cx + r, cy + ry, planeZ);

                    var c = new Color32(236, 245, 255, alpha);
                    _cols[v + 0] = c;
                    _cols[v + 1] = c;
                    _cols[v + 2] = c;
                    _cols[v + 3] = c;
                }

                if (!anyAlive)
                {
                    if (_renderer.enabled) _renderer.enabled = false;
                    return;
                }

                _mesh.SetVertices(_verts);
                _mesh.SetColors(_cols);
                if (!_renderer.enabled) _renderer.enabled = true;
            }

            void ClearAll()
            {
                for (int i = 0; i < MaxDrops; i++) _drops[i].Active = false;
                if (_renderer != null && _renderer.enabled) _renderer.enabled = false;
            }
        }
    }
}
