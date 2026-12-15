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

        CarController _car;
        Transform _fxRoot;
        ParticleSystem _puffPS;
        ParticleSystem _chunkPS;
        ParticleSystem _flakePS;
        ParticleSystem _glintPS;
        bool _systemsBuilt;
        LookTier _configuredTier = LookTier.Classic;

        readonly float[] _accumPuff = new float[4];
        readonly float[] _accumDetail = new float[4];
        readonly float[] _accumPuddleSplash = new float[4];
        readonly float[] _ungroundedTime = new float[4];
        readonly SkidStripState[] _skids = new SkidStripState[4];
        readonly WakeStripState[] _wakes = new WakeStripState[3]; // 0 = port chine, 1 = starboard chine, 2 = stern wash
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

        static readonly Vector3[] CarFallbackLocal =
        {
            new Vector3(-0.88f, 0f,  1.30f),
            new Vector3( 0.88f, 0f,  1.30f),
            new Vector3(-0.92f, 0f, -1.34f),
            new Vector3( 0.92f, 0f, -1.34f)
        };

        static readonly Vector3[] TankFallbackLocal =
        {
            new Vector3(-1.10f, 0f,  1.55f),
            new Vector3( 1.10f, 0f,  1.55f),
            new Vector3(-1.10f, 0f, -1.55f),
            new Vector3( 1.10f, 0f, -1.55f)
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
            SkidMarks.RegisterCar();
            WaterWakeMarks.RegisterBoat();
            if (_car != null)
                _car.OnRespawned += HandleRespawned;
        }

        void OnDisable()
        {
            if (_car != null)
                _car.OnRespawned -= HandleRespawned;
            ResetAllSkids();
            _airborneDuration = 0f;
            WaterWakeMarks.UnregisterBoat();
            SkidMarks.UnregisterCar();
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
            for (int i = 0; i < 4; i++)
            {
                _skids[i].Reset();
                _accumPuff[i] = 0f;
                _accumDetail[i] = 0f;
                _accumPuddleSplash[i] = 0f;
                _ungroundedTime[i] = 0f;
            }
            for (int w = 0; w < 3; w++)
                _wakes[w].Reset();
            _accumBowSprayL = 0f;
            _accumBowSprayR = 0f;
            _accumRoosterPuff = 0f;
            _accumRoosterDrop = 0f;
        }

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
            if (!_systemsBuilt) return;
            if (_puffPS != null) _puffPS.Clear();
            if (_chunkPS != null) _chunkPS.Clear();
            if (_flakePS != null) _flakePS.Clear();
            if (_glintPS != null) _glintPS.Clear();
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
            bool isWaterVehicle = _car.Vehicle.IsWater();

            if (isWaterVehicle)
            {
                UpdateWaterVehicleFX(dt, isBest, allowParticles, allowSkids, lodRateScale, liveBudget,
                    fwd, lat, groundSpeed, landedAfterAir);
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
            bool isSpeedboat = _car.Vehicle == VehicleType.Speedboat;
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

            Vector3 hullCenter = new Vector3(transform.position.x, waterY, transform.position.z);
            float hullHalfW = (isSpeedboat ? 0.82f : 0.72f) * scaleX;
            float sternBack = (isSpeedboat ? 2.05f : 1.78f) * scaleX;
            float bowFwd = (isSpeedboat ? 1.85f : 1.60f) * scaleX;

            Vector3 portStern = hullCenter - flatFwd * (sternBack * 0.78f) - flatRight * hullHalfW;
            Vector3 stbdStern = hullCenter - flatFwd * (sternBack * 0.78f) + flatRight * hullHalfW;
            Vector3 centerStern = hullCenter - flatFwd * sternBack;
            Vector3 portBow = hullCenter + flatFwd * bowFwd - flatRight * (hullHalfW * 0.82f);
            Vector3 stbdBow = hullCenter + flatFwd * bowFwd + flatRight * (hullHalfW * 0.82f);

            float wakeLife = isSpeedboat ? 4.2f : 3.4f;
            float sideWakeHalfW = (isSpeedboat ? 0.44f : 0.36f) * scaleX;
            float centerWakeHalfW = (isSpeedboat ? 0.78f : 0.62f) * scaleX;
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
            float bowIntensity = Mathf.Clamp01((groundSpeed - 2.2f) / (topSpeed * 0.72f)) * (isSpeedboat ? 1.25f : 0.92f);
            float portBoost = 1f + Mathf.Max(0f, -turnBias) * 0.75f;
            float stbdBoost = 1f + Mathf.Max(0f,  turnBias) * 0.75f;

            liveCount = EmitBowSpraySide(ref _accumBowSprayL, portBow, flatFwd, -flatRight,
                fwd, bowIntensity * portBoost, speedNorm, tierScale, isBest, isSpeedboat, scaleY, liveCount, liveBudget);
            liveCount = EmitBowSpraySide(ref _accumBowSprayR, stbdBow, flatFwd,  flatRight,
                fwd, bowIntensity * stbdBoost, speedNorm, tierScale, isBest, isSpeedboat, scaleY, liveCount, liveBudget);

            if (liveCount >= liveBudget) return;

            // ---- 4. Stern Rooster Tail (prominent on Speedboats, growing with speed!) ----
            liveCount = EmitSternRoosterTail(centerStern, flatFwd, flatRight,
                fwd, speedNorm, tierScale, isBest, isSpeedboat, scaleY, liveCount, liveBudget);
        }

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
            float jetStrength = isSpeedboat
                ? Mathf.Pow(Mathf.Clamp01((speedNorm - 0.08f) / 0.92f), 1.15f)
                : Mathf.Clamp01(speedNorm * 0.62f);
            if (jetStrength < 0.06f) return liveCount;

            float puffRate = (isSpeedboat ? 28f : 11f) * jetStrength * tierScale;
            float dropRate = (isSpeedboat ? 34f : 13f) * jetStrength * tierScale;
            Vector3 backDir = -flatFwd;
            Vector3 inherit = flatFwd * (forwardSpeed * 0.14f);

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
                if (!_skids[i].Active) continue;
                Vector3 n = wheelNormals[i].sqrMagnitude > 0.01f ? wheelNormals[i] : Vector3.up;
                Vector3 p = wheelGrounded[i] ? ComputeContactPatch(i, wheelPoints[i], n, scaleY) : _skids[i].LastPos;
                SkidMarks.EndStrip(ref _skids[i], wheelGrounded[i], p, n, halfW, true);
            }
        }

        Vector3 ComputeContactPatch(int wheelIndex, Vector3 physicsPoint, Vector3 normal, float scaleY)
        {
            Transform visualWheel = null;
            if (_car.Visual != null && _car.Visual.Wheels != null && wheelIndex < _car.Visual.Wheels.Length)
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
    }
}
