using UnityEngine;

namespace CartoonRacer
{
    /// <summary>One frame of driving intent. Filled in by the player or by the AI.</summary>
    [System.Serializable]
    public struct CarInput
    {
        public float Throttle;   // -1 (reverse/brake) .. 1 (accelerate)
        public float Steer;      // -1 (left) .. 1 (right)
        public bool TankPivot;  // steer by differential track speed, independent of travel direction
        public bool TankTurnAround; // opposite tracks at full speed when facing backwards
        public bool Handbrake;   // drift
        public bool UsePower;    // fire the held power-up
        public bool Fire;        // tanks only: fire the main gun
        public bool RollLeft;    // planes: barrel roll left (one-shot)
        public bool RollRight;   // planes: barrel roll right (one-shot)
        public bool Loop;        // planes: loop-the-loop (one-shot)
        public bool Boost;       // fire stunt boost (one-shot)
        public float Lean;       // -1 push forward .. 1 pull back (bike, boats)
        public bool UseLean;     // true = Lean decides pitch, not gas and brake
        public bool HasAim;      // tanks: the player aims the turret
        public float AimYaw;     // tanks: world yaw direction in degrees

        public void Clear()
        {
            Throttle = 0f;
            Steer = 0f;
            TankPivot = false;
            TankTurnAround = false;
            Handbrake = false;
            UsePower = false;
            Fire = false;
            RollLeft = false;
            RollRight = false;
            Loop = false;
            Boost = false;
            Lean = 0f;
            UseLean = false;
            HasAim = false;
            AimYaw = 0f;
        }
    }

    /// <summary>
    /// Arcade car physics. Deliberately not a WheelCollider simulation: four raycast springs keep
    /// the car floating at ride height, forward force drives it, sideways velocity is scrubbed off
    /// to fake grip, and the handbrake lowers that grip to drift.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public partial class CarController : MonoBehaviour
    {
        [Header("Identity")]
        public string DisplayName = "Racer";
        public Color BodyColor = Color.red;
        public bool IsPlayer;
        public VehicleType Vehicle = VehicleType.Car;
        public MachineId Machine;       // which vehicle of the family; selects handling, looks and sounds

        [Header("Drive")]
        public float TopSpeed = 29f;
        public float EnginePower = 26f;
        public float ReversePower = 10f;
        public float BrakePower = 30f;
        public float TurnSpeed = 118f;
        public float DriftTurnBonus = 62f;
        public float Grip = 11f;
        public float DriftGrip = 2.4f;
        public float DownForce = 16f;
        public float RollingDrag = 1.6f;

        [Header("Suspension")]
        public float RideHeight = 0.9f;
        public float SuspensionTravel = 0.4f;
        public float SpringStrength = 130f;
        public float SpringDamper = 12f;

        [Header("Feel")]
        public float DriftChargeRate = 0.45f;
        public float SeparationForce = 18f;
        public float SpinStrength = 2.2f;

        [Header("Tyre model")]
        public float TyreMaxSteerDeg = 32f;
        public float TyreSteerFalloff = 21f;
        public float TyreSteerRate = 6.5f;
        public float TyreB = 12f;
        public float TyreC = 1.45f;
        public float TyrePeakSlipAsphaltDeg = 7f;
        public float TyrePeakSlipLooseDeg = 12f;
        public float TyreGripScale = 0.90f;
        public float TyreLongGripRatio = 1.50f;
        public float TyreLoadSensitivity = 0.25f;
        public float TyreRelaxLength = 0.75f;
        public float TyreRearGripBias = 1.03f;
        public float TyreDriveFront = 0.35f;
        // Handbrake response is steep between 0.45 and 0.60, so change these in small steps.
        public float TyreHandbrakeGrip = 0.55f;
        public float TyreHandbrakeLock = 0.30f;
        public float TyreDriftTargetDeg = 31f;
        public float TyreDriftHoldGain = 18f;
        public float TyreDriftYawDamping = 6.0f;
        public float TyreCasterAlign = 0.88f;
        public float TyreAngularDamping = 0.6f;
        public float TyreRollPitchDamping = 5.5f;
        public float TyreSpringStrength = 58f;
        public float TyreSpringDamper = 10.5f;
        public float TyreComHeight = 0.08f;
        public float TyreRollTransferHeight = 1.25f;
        public float TyrePitchTransferHeight = 0.70f;
        public float TyreAntiRoll = 22f;
        public float TyreAntiRollHard = 95f;
        public float TyreRollAssist = 30f;
        public float TyreLateralStability = 0.65f;
        public float TyreAirMaxSteerDeg = 10f;
        public float TyreAirSpinRateRad = 5.5f;
        public float TyreAirFlipRateRad = 5.2f;
        public float TyreTouchdownAbsorbDeg = 12f;
        public float TyreTouchdownAbsorbSec = 0.26f;
        public float TyreTouchdownAbsorbRate = 18f;
        public float TyreAirProbeDist = 20f;
        public float TyreLowGripTcThreshold = 0.65f;
        public float TyreLowGripTcPeakSlip = 1.06f;
        public float TyreLowGripTcCornerSlip = 0.62f;
        public float TyreLowGripDriveBoost = 1.20f;
        public float TyreLowGripVisualSpin = 6.0f;

        /// <summary>Set at spawn; planes use it to stay near the course.</summary>
        public WaypointTrack TrackRef;
        int _wpHint = -1;
        public LayerMask GroundMask = ~0;

        // ---- runtime state -------------------------------------------------------------
        public CarInput Input;
        internal PursuitRun Patrol;
        internal int PatrolSlot;
        internal float PatrolPace=1;
        public bool ControlsEnabled = true;
        public CarVisual Visual;
        public Rigidbody Body { get; private set; }
        public bool IsGrounded { get; private set; }
        public int GroundedWheels { get; private set; }
        public bool IsDrifting { get; private set; }
        public float DriftCharge { get; private set; }        // 0..1, feeds the boost meter
        public float ForwardSpeed { get; private set; }
        public float LateralSpeed { get; private set; }
        public float SpeedKmh { get { return Body != null ? Body.linearVelocity.magnitude * 3.6f : 0f; } }
        public float SpeedFactor { get { return Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / Mathf.Max(1f, TopSpeed)); } }
        public float AirTime { get; private set; }
        public float LeanDeg { get; private set; }
        public float PitchDeg { get; private set; }
        public bool IsTumbling { get; private set; }
        public float TumbleTime { get; private set; }
        public bool IsPlaning { get; private set; }
        public float StallAmount { get; private set; }
        public float WaterContact { get; private set; }
        public float FrontCompression { get; private set; }
        public float RearCompression { get; private set; }

        // ---- tyre model debug telemetry (read-only) ------------------------------------
        public float SlipFrontDeg { get; private set; }
        public float SlipRearDeg { get; private set; }
        public float GripUseFront { get; private set; }
        public float GripUseRear { get; private set; }
        public float[] WheelLoadN { get { return _wheelLoadN; } }
        public bool[] WheelGrounded { get { return _wheelGrounded; } }
        public Vector3[] WheelPoint { get { return _wheelPoint; } }
        public Vector3[] WheelNormal { get { return _wheelNormal; } }
        public bool[] WheelOffRoad { get { return _wheelOffRoad; } }
        public float[] WheelCompression { get { return _wheelCompression01; } }
        public Vector3 GroundNormal { get { return _groundNormal; } }
        public Vector3 AccelLocal { get { return _accelLocal; } }
        public float Bump { get { return _bump; } }
        public float YawRate { get { return _yawRate; } }
        public float LandImpact { get { return _landImpact; } }
        public Vector3 HitLocal { get { return _hitLocal; } }
        public float BendAheadDeg { get { return _bendAheadDeg; } }
        public bool HasBendAhead { get { return _hasBendAhead; } }
        public float AssistStrength { get { return IsPlayer ? PhysicsSettings.PlayerAssist : 1f; } }
        bool UseTyreModel { get { return Vehicle == VehicleType.Car && !LandAirboat && PhysicsSettings.UseTyreModel; } }
        public bool OwnsDynamics
        {
            get
            {
                switch (Vehicle)
                {
                    case VehicleType.Bike: return BikeOwnsDynamics;
                    case VehicleType.Boat:
                    case VehicleType.Speedboat: return WaterOwnsDynamics;
                    case VehicleType.Plane: return FlightOwnsDynamics;
                    default: return false;
                }
            }
        }
        bool OwnsSuspension
        {
            get
            {
                if (Vehicle.IsWater()) return WaterOwnsSuspension();
                if (Vehicle == VehicleType.Plane) return FlightOwnsSuspension();
                return false;
            }
        }
        bool OwnsUprighting
        {
            get
            {
                switch (Vehicle)
                {
                    case VehicleType.Bike: return BikeOwnsUprighting();
                    case VehicleType.Boat:
                    case VehicleType.Speedboat: return WaterOwnsUprighting();
                    case VehicleType.Plane: return FlightOwnsUprighting();
                    default: return false;
                }
            }
        }

        // ---- status effects (driven by power-ups and obstacles) -------------------------
        public float BoostTimer;
        public float BoostMultiplier = 1.75f;
        public float FreezeTimer;
        public float SlowTimer;
        public float SlowMultiplier = 0.45f;
        public float SpinTimer;
        public float SlipperyTimer;
        public float ShieldTimer;
        public float GiantTimer;
        public float MagnetTimer;
        public float GhostTimer;

        /// <summary>The road this level is made of. Set by GameDirector right after spawn.</summary>
        public SurfaceProfile Surface = SurfaceProfile.For(SurfaceType.Asphalt);

        /// <summary>Upgrade multipliers applied to physics; defaults to neutral for audits and un-upgraded rides.</summary>
        public UpgradeEffects UpgradeEffects = UpgradeEffects.Neutral;
        public bool ShieldActive { get { return ShieldTimer > 0f; } }
        public bool Frozen { get { return FreezeTimer > 0f; } }

        // ---- events for FX / audio ------------------------------------------------------
        public System.Action OnLanded;
        public System.Action<float> OnCrash;      // argument: impact strength 0..1
        public System.Action OnDriftSparks;
        public System.Action OnRespawned;
        public System.Action OnShieldAbsorb;

        Vector3[] _springPoints;
        Vector3 _groundNormal = Vector3.up;
        float _bobPhase;
        float _carContactTimer;
        float _spinDirection = 1f;
        bool _offRoad;
        float _offRoadSpeed = 1f;
        float _offRoadDrag;
        float _landSquash;
        float _stretch;
        float _flipTimer;
        float _lastAirTime;
        Vector3 _lastVelocity;
        Vector3 _respawnPos;
        Quaternion _respawnRot;
        float _respawnCooldown;
        RiderState _riderState;
        float _riderSteer;
        float _landImpact;
        Vector3 _hitLocal;
        bool _celebrate;
        bool _dejected;

        // Visual-only real-look telemetry (active only when RealLook.Active; never affects physics).
        Vector3 _accelLocal;
        Vector3 _rawAccelLocal;
        Vector3 _accelPrevVel;
        Vector3 _visualPrevPos;
        float _accelPrevFixedTime;
        bool _accelInit;
        float _prevAvgComp;
        float _bump;
        float _yawRate;
        float _bendAheadDeg;
        bool _hasBendAhead;
        int _bendWpHint = -1;

        // Preallocated per-wheel contact buffers for the tyre model (0,1 = front, 2,3 = rear).
        readonly bool[] _wheelGrounded = new bool[4];
        readonly Vector3[] _wheelPoint = new Vector3[4];
        readonly Vector3[] _wheelNormal = new Vector3[4];
        readonly bool[] _wheelOffRoad = new bool[4];
        readonly float[] _wheelLoadN = new float[4];
        readonly float[] _wheelGrip = new float[4];
        readonly float[] _wheelCompression = new float[4];
        readonly float[] _wheelCompression01 = new float[4];
        readonly float[] _wheelSlipAlpha = new float[4];
        readonly RaycastHit[] _tyreAirHits = new RaycastHit[4];
        float _steerDelta;
        float _steerMemory;
        float _flickTimer;
        float _flickDir;
        float _wheelbase = 2.64f;
        float _classicAngularDamping = 3.5f;
        bool _slipDrifting;
        bool _tyreWasGrounded = true;
        float _tyreAirTime;
        float _tyreTouchdownTimer;
        bool _tyreAirStunt;
        float _tyreWheelSpinBonus;
        bool _overlayChecked;

        void Awake()
        {
            Init();
        }

        /// <summary>Initialises physics references and spring geometry. Safe to call more than once.</summary>
        public void Init()
        {
            if (Body != null) return;

            Body = GetComponent<Rigidbody>();
            // NOTE: mass is owned by ConfigureVehicle, not here. Awake runs synchronously inside
            // AddComponent<CarController>(), i.e. AFTER CarFactory has set the per-vehicle mass —
            // assigning it here silently made every vehicle in the game weigh the same.
            Body.linearDamping = 0.15f;
            _classicAngularDamping = 3.5f;
            Body.angularDamping = _classicAngularDamping;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.centerOfMass = new Vector3(0f, 0.35f, 0f);

            BuildSprings();

            _respawnPos = transform.position;
            _respawnRot = transform.rotation;
            _bobPhase = Random.value * 6f;
        }

        void BuildSprings()
        {
            if (Vehicle.IsWater())
            {
                Vector3[] waterSprings = BuildWaterSprings();
                if (waterSprings != null)
                {
                    _springPoints = waterSprings;
                    return;
                }
            }

            if (Vehicle == VehicleType.Tank)
            {
                // Wide flat track base — a tank should feel planted and slow to pitch.
                _springPoints = new[]
                {
                    new Vector3(-1.10f, RideHeight,  1.55f),
                    new Vector3( 1.10f, RideHeight,  1.55f),
                    new Vector3(-1.10f, RideHeight, -1.55f),
                    new Vector3( 1.10f, RideHeight, -1.55f)
                };
                return;
            }

            if (Vehicle == VehicleType.Bike)
            {
                _springPoints = BuildBikeSprings();
                return;
            }
            _springPoints = new[]
            {
                new Vector3(-0.85f, RideHeight, 1.30f),
                new Vector3( 0.85f, RideHeight, 1.30f),
                new Vector3(-0.88f, RideHeight, -1.34f),
                new Vector3( 0.88f, RideHeight, -1.34f)
            };
            float frontZ = 0.5f * (_springPoints[0].z + _springPoints[1].z);
            float rearZ = 0.5f * (_springPoints[2].z + _springPoints[3].z);
            _wheelbase = Mathf.Max(0.5f, Mathf.Abs(frontZ - rearZ));
        }

        /// <summary>Retunes the whole controller for the level's vehicle. Call right after spawn.</summary>
        public void ConfigureVehicle(VehicleType vehicle)
        {
            Vehicle = vehicle;
            switch (vehicle)
            {
                case VehicleType.Plane:
                    ConfigureFlight();
                    break;

                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    ConfigureWater(vehicle);
                    break;

                case VehicleType.Bike:
                    ConfigureBike();
                    break;

                case VehicleType.Tank:
                    // Forty tonnes of stubbornness: slow to wind up, unstoppable once rolling,
                    // and it pivots on its tracks instead of steering like a car.
                    RideHeight = 0.95f;
                    SuspensionTravel = 0.5f;
                    SpringStrength = 160f;
                    SpringDamper = 15f;
                    DownForce = 24f;
                    Grip = 14f;               // tracks do not slide
                    DriftGrip = 9f;
                    TurnSpeed = 62f;
                    TopSpeed = 21f;
                    EnginePower = 20f;
                    RollingDrag = 2.6f;
                    BrakePower = 26f;
                    ReversePower = 9f;
                    DriftTurnBonus = 0f;      // no drifting a tank
                    break;
            }

            // Mass lives here, not in Awake: Awake runs inside AddComponent, before the factory's
            // per-vehicle values would otherwise be applied.
            if (Body != null) Body.mass = MassFor(vehicle);
            BuildSprings();
        }

        public static float MassFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike: return 420f;
                case VehicleType.Plane: return 700f;
                case VehicleType.Boat: return 1050f;
                case VehicleType.Speedboat: return 780f;
                case VehicleType.Tank: return 2600f;   // shoves everything it touches
                default: return 950f;
            }
        }

        internal bool MagnetDraft;
        internal float SquashedUntil, ShakenUntil, IcyUntil;

        void FixedUpdate()
        {
            if (Body.isKinematic) return;
            var original = Surface;
            if (IcyUntil > Time.time) Surface = SurfaceProfile.For(SurfaceType.Ice);
            Step(Time.fixedDeltaTime);
            Surface = original;
        }

        /// <summary>Advances vehicle physics by one fixed step. Exposed for headless editor audits.</summary>
        public void Step(float dt)
        {
            var surface = Surface;
            if (Machine == MachineId.Snowmobile && (Surface.Type == SurfaceType.Ice || Surface.Type == SurfaceType.Snow))
                Surface = SurfaceProfile.For(SurfaceType.Dirt);
            DriveStep(dt);
            Surface = surface;
        }

        void DriveStep(float dt)
        {
            if (!_overlayChecked && IsPlayer)
            {
                _overlayChecked = true;
                if ((Application.isEditor || Debug.isDebugBuild) && GetComponent<TyreDebugOverlay>() == null)
                    gameObject.AddComponent<TyreDebugOverlay>();
            }

            bool ownsDynamics = OwnsDynamics;
            if (!ownsDynamics)
            {
                float targetAngularDamping = UseTyreModel ? 0f : _classicAngularDamping;
                if (Body.angularDamping != targetAngularDamping)
                    Body.angularDamping = targetAngularDamping;
            }

            TickTimers(dt);

            Vector3 vel = Body.linearVelocity;
            ForwardSpeed = Vector3.Dot(vel, transform.forward);
            LateralSpeed = Vector3.Dot(vel, transform.right);
            StepFleet(dt);

            if (!OwnsSuspension)
                ApplySuspension(dt);
            ApplyWeightTransfer(dt);
            if (LandAirboat)
            {
                StepLandHull(dt);
                ApplySelfLeveling(dt);
            }
            else if (ownsDynamics)
            {
                StepOwnDynamics(dt);
            }
            else
            {
                ApplyDrive(dt);
                if (UseTyreModel)
                {
                    ApplyTyreForces(dt);
                }
                else
                {
                    ApplySteering(dt);
                    ApplyGripAndDrag(dt);
                }
                ApplySelfLeveling(dt);
                if (UseTyreModel) ApplyTyreAngularDamping();
                if (Vehicle == VehicleType.Plane) StepFlight(dt);
                else if (Vehicle == VehicleType.Bike) StepBike(dt);
                else if (Vehicle.IsWater()) StepWater(dt);
            }
            if (Weather.Active && ControlsEnabled && !Frozen)
            {
                if (Vehicle == VehicleType.Plane && !IsInManoeuvre)
                    Body.AddForce(Weather.WindVector * (Machine == MachineId.SportJet ? .22f : .35f), ForceMode.Acceleration);
                else if (Vehicle.IsWater())
                    Body.AddForce(Weather.WindVector * (Machine == MachineId.Hydrofoil ? .23f : .18f), ForceMode.Acceleration);
            }
            RecoverSlide(dt);
            CheckFlipped(dt);

            _lastVelocity = Body.linearVelocity;
            ClearOneShotInputs();
        }

        void StepOwnDynamics(float dt)
        {
            switch (Vehicle)
            {
                case VehicleType.Bike: StepBikeDynamics(dt); break;
                case VehicleType.Boat:
                case VehicleType.Speedboat: StepWaterDynamics(dt); break;
                case VehicleType.Plane: StepFlightDynamics(dt); break;
            }
        }

        void ClearOneShotInputs()
        {
            Input.RollLeft = false;
            Input.RollRight = false;
            Input.Loop = false;
            Input.Boost = false;
        }

        /// <summary>
        /// Sets the rider's post-race mood from finishing position:
        /// 1..3 celebrate, 4..5 dejected, 0 (or anything else) clears both.
        /// </summary>
        public void SetFinishMood(int position)
        {
            _celebrate = position >= 1 && position <= 3;
            _dejected = position >= 4 && position <= 5;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (IsPlayer && dt > 0) SurfaceResponse(dt);
            float bankSteer;
            float bankRollDeg;
            float bankVertVel = 0f;
            if (Vehicle == VehicleType.Plane)
                GetFlightBank(out bankSteer, out bankVertVel, out bankRollDeg);
            else if (Vehicle.IsWater())
                GetWaterBank(out bankSteer, out bankRollDeg);
            else if (Vehicle == VehicleType.Bike)
                GetBikeBank(out bankSteer, out bankRollDeg);
            else if (UseTyreModel)
            {
                // Tyre cars lean and pitch physically on their springs — skip cosmetic roll bank.
                bankSteer = 0f;
                bankRollDeg = 0f;
            }
            else
            {
                bankSteer = Input.Steer * SpeedFactor;
                bankRollDeg = 8f;    // cars lean a little too
            }

            // Matches the cosmetic bank shown by Visual.ApplyBank, right positive per spec.
            if (!OwnsDynamics)
            {
                if (UseTyreModel)
                {
                    float upDot = Vector3.Dot(transform.up, Vector3.up);
                    float rightDot = Vector3.Dot(transform.right, Vector3.up);
                    float physRollDeg = (upDot * upDot + rightDot * rightDot > 1e-6f)
                        ? -Mathf.Atan2(rightDot, upDot) * Mathf.Rad2Deg
                        : 0f;
                    LeanDeg = Mathf.Lerp(LeanDeg, physRollDeg, 12f * dt);
                    float physPitchDeg = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                    PitchDeg = Mathf.Lerp(PitchDeg, physPitchDeg, 12f * dt);
                }
                else
                {
                    LeanDeg = Mathf.Lerp(LeanDeg, bankSteer * bankRollDeg, 5f * dt);
                }
            }

            float rawSteer = ControlsEnabled && !Frozen ? Mathf.Clamp(Input.Steer, -1f, 1f) : 0f;
            float rawThrottle = ControlsEnabled && !Frozen ? Mathf.Clamp(Input.Throttle, -1f, 1f) : 0f;
            _riderSteer = Mathf.Lerp(_riderSteer, rawSteer, 10f * dt);

            if (_landImpact > 0f || _hitLocal.sqrMagnitude > 0f)
            {
                float decay = Mathf.Exp(-7.5f * dt);
                _landImpact *= decay;
                if (_landImpact < 0.001f) _landImpact = 0f;
                _hitLocal *= decay;
                if (_hitLocal.sqrMagnitude < 1e-6f) _hitLocal = Vector3.zero;
            }

            if (RealLook.Active)
                UpdateRealTelemetry(dt);
            else if (_accelInit)
                ClearRealTelemetry();

            _riderState.Vehicle = Vehicle;
            _riderState.Steer = _riderSteer;
            _riderState.Throttle = rawThrottle;
            _riderState.SpeedFactor = SpeedFactor;
            _riderState.LeanDeg = LeanDeg;
            _riderState.PitchDeg = PitchDeg;
            _riderState.Airborne = !IsGrounded;
            _riderState.AirTime = AirTime;
            _riderState.LandImpact = _landImpact;
            _riderState.HitLocal = _hitLocal;
            _riderState.Drifting = IsDrifting;
            _riderState.Boosting = BoostTimer > 0f;
            _riderState.Tumbling = IsTumbling;
            _riderState.TumbleTime = TumbleTime;
            _riderState.Celebrate = _celebrate;
            _riderState.Dejected = _dejected;
            _riderState.AccelLocal = _accelLocal;
            _riderState.Bump = _bump;
            _riderState.YawRate = _yawRate;

            if (Visual != null)
            {
                float wheelSteer = Vehicle == VehicleType.Bike && BikeOwnsDynamics
                    ? Mathf.Clamp(BarAngleDeg / 26f, -1f, 1f)
                    : (UseTyreModel
                        ? Mathf.Clamp(_steerDelta / Mathf.Max(0.01f, TyreMaxSteerDeg * Mathf.Deg2Rad), -1f, 1f)
                        : (IsDrifting ? Input.Steer * 1.6f : Input.Steer));
                float visualWheelSpeed = UseTyreModel ? ForwardSpeed + _tyreWheelSpinBonus : ForwardSpeed;
                Visual.UpdateWheels(visualWheelSpeed, wheelSteer, dt);
                _stretch = Mathf.Lerp(_stretch, Mathf.Clamp01(Input.Throttle) * SpeedFactor, 5f * dt);
                _landSquash = Mathf.Lerp(_landSquash, 0f, 6f * dt);
                Visual.ApplySquash(_stretch, _landSquash, dt);
                Visual.WobbleAntenna(SpeedFactor, dt);
                Visual.SetBrakeLights(Input.Throttle < -0.05f || Input.Handbrake);
                Visual.ApplyBank(bankSteer, bankVertVel, bankRollDeg, dt);
                if (Visual.Root)
                {
                    if (_riverSpin > 0)
                        Visual.Root.localRotation *= Quaternion.Euler(0, 360 * Mathf.SmoothStep(0, 1, 1 - _riverSpin / .95f), 0);
                    if (ShakenUntil > Time.time) Visual.Root.localRotation *= Quaternion.Euler(0, 0, 14 * Mathf.Sin(38 * Time.time));
                    if (SquashedUntil > Time.time)
                    {
                        float left = SquashedUntil - Time.time;
                        float compression = Mathf.SmoothStep(0,1,(1.2f-left)/.14f) * Mathf.SmoothStep(0,1,left/.39f);
                        Visual.Root.localScale = Vector3.Scale(Visual.BaseScale, new Vector3(
                            1 + .15f * compression, 1 - .58f * compression, 1 + .16f * compression));
                    }
                }
                Visual.UpdateDriver(in _riderState, dt);
            }
        }

        void ClearRealTelemetry()
        {
            _accelInit = false;
            _accelLocal = Vector3.zero;
            _rawAccelLocal = Vector3.zero;
            _prevAvgComp = 0f;
            _bump = 0f;
            _yawRate = 0f;
            _bendAheadDeg = 0f;
            _hasBendAhead = false;
            _bendWpHint = -1;
        }

        void UpdateRealTelemetry(float dt)
        {
            float safeDt = dt > 0f ? Mathf.Min(dt, 0.05f) : 0f;
            Vector3 pos = transform.position;

            if (_accelInit && (pos - _visualPrevPos).sqrMagnitude > 25f)
            {
                ClearRealTelemetry();
                if (Visual != null) Visual.ResetBodyMotion();
            }
            _visualPrevPos = pos;

            if (Body != null)
            {
                float fixedNow = Time.fixedTime;
                Vector3 velNow = Body.linearVelocity;
                if (!_accelInit)
                {
                    _accelInit = true;
                    _accelPrevVel = velNow;
                    _accelPrevFixedTime = fixedNow;
                    _rawAccelLocal = Vector3.zero;
                    _accelLocal = Vector3.zero;
                }
                else
                {
                    float fixedDt = fixedNow - _accelPrevFixedTime;
                    if (fixedDt > 0.0001f)
                    {
                        if (fixedDt < 0.25f)
                        {
                            Vector3 worldAccel = (velNow - _accelPrevVel) / fixedDt;
                            Vector3 localA = transform.InverseTransformDirection(worldAccel);
                            localA.x = Mathf.Clamp(localA.x, -14f, 14f);
                            localA.y = Mathf.Clamp(localA.y, -14f, 14f);
                            localA.z = Mathf.Clamp(localA.z, -14f, 14f);
                            _rawAccelLocal = localA;
                        }
                        else
                        {
                            _rawAccelLocal = Vector3.zero;
                        }
                        _accelPrevVel = velNow;
                        _accelPrevFixedTime = fixedNow;
                    }
                }

                if (safeDt > 0f)
                {
                    // 12 Hz first-order low-pass filter (2 * pi * 12 = 75.39822 rad/s)
                    float lpAlpha = 1f - Mathf.Exp(-75.39822f * safeDt);
                    _accelLocal = Vector3.Lerp(_accelLocal, _rawAccelLocal, lpAlpha);
                }
                _accelLocal.x = Mathf.Clamp(_accelLocal.x, -14f, 14f);
                _accelLocal.y = Mathf.Clamp(_accelLocal.y, -14f, 14f);
                _accelLocal.z = Mathf.Clamp(_accelLocal.z, -14f, 14f);

                _yawRate = Vector3.Dot(Body.angularVelocity, transform.up);
            }
            else
            {
                _accelLocal = Vector3.zero;
                _rawAccelLocal = Vector3.zero;
                _yawRate = 0f;
            }

            // Vertical shock (0..1) from suspension jump, vertical acceleration and landings
            float avgComp = 0.25f * (_wheelCompression01[0] + _wheelCompression01[1]
                                   + _wheelCompression01[2] + _wheelCompression01[3]);
            float compJump = safeDt > 0.0001f ? Mathf.Max(0f, (avgComp - _prevAvgComp) / safeDt) * 0.22f : 0f;
            _prevAvgComp = avgComp;
            float vertShock = Mathf.Clamp01(Mathf.Abs(_rawAccelLocal.y) / 14f);
            float bumpTarget = Mathf.Clamp01(Mathf.Max(Mathf.Max(vertShock, compJump), _landImpact));
            if (bumpTarget > _bump)
                _bump = bumpTarget;
            else if (safeDt > 0f)
                _bump = Mathf.Lerp(_bump, 0f, 1f - Mathf.Exp(-10f * safeDt));
            if (_bump < 0.001f) _bump = 0f;

            // Smoothed upcoming track bend so the driver looks into corners before turning in
            WaypointTrack wp = TrackRef;
            if (wp == null && RaceManager.Instance != null && RaceManager.Instance.Track != null)
                wp = RaceManager.Instance.Track.Waypoints;

            if (wp != null && wp.Count >= 12)
            {
                int idx = wp.NearestIndex(pos, _bendWpHint, 24);
                if (_bendWpHint >= 0 && (wp.Point(idx) - pos).sqrMagnitude > 900f)
                    idx = wp.NearestIndex(pos, -1, 0);
                _bendWpHint = idx;

                Vector3 carFwd = transform.forward;
                carFwd.y = 0f;
                Vector3 wpFwdNow = wp.Forward(idx);
                wpFwdNow.y = 0f;

                if (carFwd.sqrMagnitude > 0.001f && wpFwdNow.sqrMagnitude > 0.001f)
                {
                    carFwd.Normalize();
                    wpFwdNow.Normalize();
                    if (Vector3.Dot(carFwd, wpFwdNow) > 0.35f)
                    {
                        int lookSteps = Mathf.RoundToInt(Mathf.Lerp(4f, 11f, SpeedFactor));
                        int midSteps = Mathf.Max(2, lookSteps / 2);
                        Vector3 fwdMid = wp.Forward(idx + midSteps);
                        Vector3 fwdFar = wp.Forward(idx + lookSteps);
                        fwdMid.y = 0f;
                        fwdFar.y = 0f;

                        Vector3 blendAhead = fwdMid * 0.45f + fwdFar * 0.55f;
                        float targetBend = 0f;
                        if (blendAhead.sqrMagnitude > 0.001f)
                        {
                            float signedDeg = Vector3.SignedAngle(carFwd, blendAhead.normalized, Vector3.up);
                            float moveGate = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 4f);
                            targetBend = Mathf.Clamp(signedDeg * 0.85f * moveGate, -32f, 32f);
                        }
                        _bendAheadDeg = safeDt > 0f
                            ? Mathf.Lerp(_bendAheadDeg, targetBend, 1f - Mathf.Exp(-6f * safeDt))
                            : targetBend;
                        _hasBendAhead = true;
                        return;
                    }
                }
            }

            _hasBendAhead = false;
            if (safeDt > 0f)
                _bendAheadDeg = Mathf.Lerp(_bendAheadDeg, 0f, 1f - Mathf.Exp(-6f * safeDt));
        }

        void TickTimers(float dt)
        {
            if (BoostTimer > 0f) BoostTimer -= dt;
            if (FreezeTimer > 0f) FreezeTimer -= dt;
            if (SlowTimer > 0f) SlowTimer -= dt;
            if (SpinTimer > 0f) SpinTimer -= dt;
            if (SlipperyTimer > 0f) SlipperyTimer -= dt;
            if (ShieldTimer > 0f) ShieldTimer -= dt;
            if (GiantTimer > 0f) GiantTimer -= dt;
            if (MagnetTimer > 0f) MagnetTimer -= dt;
            if (GhostTimer > 0f)
            {
                GhostTimer -= dt;
                if (GhostTimer <= 0f) SetGhosted(false);
            }
            if (_respawnCooldown > 0f) _respawnCooldown -= dt;
            if (_carContactTimer > 0f) _carContactTimer -= dt;
        }

        // ---- ghost --------------------------------------------------------------------
        public bool IsGhost { get { return GhostTimer > 0f; } }

        /// <summary>Phase through rivals and traps for a few seconds. Walls stay solid.</summary>
        public void ApplyGhost(float seconds)
        {
            GhostTimer = seconds;
            SetGhosted(true);
        }

        Collider[] _ownColliders;

        void SetGhosted(bool on)
        {
            if (_ownColliders == null) _ownColliders = GetComponentsInChildren<Collider>();

            var racers = PowerUpUser.ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                var other = racers[i] != null ? racers[i].Car : null;
                if (other == null || other == this) continue;
                var theirs = other.GetComponentsInChildren<Collider>();
                for (int a = 0; a < _ownColliders.Length; a++)
                {
                    if (_ownColliders[a] == null || _ownColliders[a].isTrigger) continue;
                    for (int b = 0; b < theirs.Length; b++)
                    {
                        if (theirs[b] == null || theirs[b].isTrigger) continue;
                        Physics.IgnoreCollision(_ownColliders[a], theirs[b], on);
                    }
                }
            }

            if (Visual != null) Visual.SetGhosted(on, BodyColor);
        }

        // -------------------------------------------------------------------------------
        void ApplySuspension(float dt)
        {
            int grounded = 0;
            if (Vehicle == VehicleType.Plane) ResetFlightHoverDist();

            // Boats ride a gentle swell; planes add the player's climb/dive offset.
            float targetRide = RideHeight;
            if (Vehicle.IsWater())
                targetRide += WaterRideHeightOffset();
            else if (Vehicle == VehicleType.Plane)
                targetRide += FlightRideHeightOffset();
            else if (Surface.Rumble > 0f)
                // Road texture: rock and gravel hammer the suspension, ice is glass.
                targetRide += Mathf.Sin(Time.time * Surface.RumbleRate + _bobPhase) *
                              Surface.Rumble * (0.35f + SpeedFactor);

            bool useTyre = UseTyreModel;
            float springRide = useTyre ? targetRide + 0.05f : targetRide;
            float springK = useTyre ? TyreSpringStrength : SpringStrength;
            float damperC = useTyre ? TyreSpringDamper : SpringDamper;
            float maxDist = springRide + SuspensionTravel;
            // Giant power-up: the springs grow with the vehicle, otherwise the grown body sinks
            // half a metre and its wheels cut into the road.
            _springScale = Vehicle != VehicleType.Plane && !Vehicle.IsWater() && transform.localScale.y > 1.001f
                ? transform.localScale.y : 1f;
            if (_springScale > 1f)
            {
                springRide *= _springScale;
                maxDist *= _springScale;
            }
            float weatherGrip = Mathf.Max(0.15f, Weather.GripFor(Surface.Type, Vehicle));
            float upgradeGrip = UpgradeEffects.Grip > 0f ? UpgradeEffects.Grip : 1f;

            Vector3 normalSum = Vector3.zero;

            for (int i = 0; i < _springPoints.Length; i++)
            {
                if (i < 4)
                {
                    _wheelGrounded[i] = false;
                    _wheelOffRoad[i] = false;
                    _wheelLoadN[i] = 0f;
                    _wheelGrip[i] = 1f;
                    _wheelCompression[i] = 0f;
                    _wheelCompression01[i] = 0f;
                }

                Vector3 world = transform.TransformPoint(_springPoints[i]);
                RaycastHit hit;
                if (!Physics.Raycast(world, -transform.up, out hit, maxDist, GroundMask, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.rigidbody == Body) continue;
                // When a car lands banked against a rail, a tilted suspension probe can
                // strike its vertical face. It must not support weight or drive a wheel.
                if (!Vehicle.IsWater() && Vehicle != VehicleType.Plane && hit.normal.y < .45f) continue;

                grounded++;
                normalSum += hit.normal;
                if (Vehicle == VehicleType.Plane)
                    RecordFlightHoverDist(hit.distance);

                OffRoadSurface offRoad = null;
                if (grounded == 1 && Vehicle != VehicleType.Plane)
                {
                    // Sample the surface once per step: grass and dirt cost speed and grip.
                    hit.collider.TryGetComponent(out offRoad);
                    _offRoad = offRoad != null;
                    _offRoadSpeed = _offRoad ? offRoad.SpeedMultiplier : 1f;
                    _offRoadDrag = _offRoad ? offRoad.ExtraDrag : 0f;
                }
                else if (useTyre && i < 4)
                {
                    // Under the tyre model each wheel reads its own patch, so dropping two tyres
                    // onto the grass pulls the car asymmetrically just like real shoulders do.
                    hit.collider.TryGetComponent(out offRoad);
                }

                float compression = (springRide - hit.distance) / springRide;
                Vector3 pointVel = Body.GetPointVelocity(world);
                float upVel = Vector3.Dot(pointVel, transform.up);
                float force = (compression * springK) - (upVel * damperC);
                if (force < 0f) force = 0f;
                if (_wheelieRide > 0f) force *= 1f - _wheelieRide;   // the rear tyre carries a wheelie, see ApplyWheelieRide
                Body.AddForceAtPosition(transform.up * force, SpringPushPoint(world), ForceMode.Acceleration);

                if (i < 4)
                {
                    _wheelGrounded[i] = true;
                    _wheelPoint[i] = hit.point;
                    _wheelNormal[i] = hit.normal;
                    bool wheelOffRoad = offRoad != null;
                    if (!wheelOffRoad && grounded > 1 && !useTyre && Vehicle != VehicleType.Plane)
                    {
                        OffRoadSurface visualOffRoad;
                        wheelOffRoad = hit.collider.TryGetComponent(out visualOffRoad);
                    }
                    _wheelOffRoad[i] = wheelOffRoad;
                    _wheelLoadN[i] = force * Body.mass;
                    _wheelCompression[i] = compression;
                    _wheelCompression01[i] = Mathf.Clamp01(compression);
                    float offRoadGrip = offRoad != null ? offRoad.Grip : 1f;
                    _wheelGrip[i] = Surface.Grip * SurfaceGripBias() * offRoadGrip * weatherGrip * upgradeGrip;
                }
            }

            if (useTyre) ApplyAntiRollBars();

            UpdateSpringCompressionVisuals(dt);

            // Track the surface slope so drive forces follow hills instead of ploughing into them.
            _groundNormal = grounded > 0
                ? Vector3.Slerp(_groundNormal, normalSum.normalized, 8f * dt)
                : Vector3.Slerp(_groundNormal, Vector3.up, 2f * dt);

            GroundedWheels = grounded;
            SetGroundContact(grounded > 0, dt);
        }

        float _springScale = 1f;

        /// <summary>
        /// Where a spring pushes on the body. ForceMode.Acceleration ignores the body's inertia, so
        /// the longer levers of a grown vehicle turn it scale-squared times too hard: a giant tank
        /// shook itself faster on every step until it was thrown up into the sky. Dividing the lever
        /// by the square of the scale turns it exactly as firmly as at normal size.
        /// </summary>
        Vector3 SpringPushPoint(Vector3 world)
        {
            if (_springScale <= 1f) return world;
            Vector3 com = Body.worldCenterOfMass;
            return com + (world - com) / (_springScale * _springScale);
        }

        void UpdateSpringCompressionVisuals(float dt)
        {
            float frontSum = 0f;
            int frontCount = 0;
            float rearSum = 0f;
            int rearCount = 0;
            int count = Mathf.Min(_springPoints.Length, 4);
            for (int i = 0; i < count; i++)
            {
                float c = _wheelCompression01[i];
                if (_springPoints[i].z > 0.25f)
                {
                    frontSum += c;
                    frontCount++;
                }
                else if (_springPoints[i].z < -0.25f)
                {
                    rearSum += c;
                    rearCount++;
                }
            }

            float targetFront = frontCount > 0 ? frontSum / frontCount : 0f;
            float targetRear = rearCount > 0 ? rearSum / rearCount : 0f;
            float blend = Mathf.Clamp01(12f * dt);
            FrontCompression = Mathf.Lerp(FrontCompression, targetFront, blend);
            RearCompression = Mathf.Lerp(RearCompression, targetRear, blend);
        }

        /// <summary>
        /// Updates grounded state, air time and touchdown events. Shared by raycast suspension
        /// and custom dynamics partials that skip the ray springs.
        /// </summary>
        void SetGroundContact(bool grounded, float dt)
        {
            bool wasGrounded = IsGrounded;
            IsGrounded = grounded;
            if (!grounded)
            {
                _offRoad = false;
                _offRoadSpeed = 1f;
                _offRoadDrag = 0f;
                AirTime += dt;
            }
            else
            {
                if (!wasGrounded && AirTime > 0.25f)
                {
                    float landScale = UpgradeEffects.Landing > 0f ? UpgradeEffects.Landing : 1f;
                    _landSquash = Mathf.Clamp01(AirTime * 0.9f * landScale);
                    _landImpact = _landSquash;
                    if (OnLanded != null) OnLanded();
                }
                _lastAirTime = AirTime;
                AirTime = 0f;
            }
        }

        /// <summary>
        /// Anti-roll bars link the left and right springs of each axle: when one side compresses
        /// more than the other, an equal and opposite vertical acceleration pushes the more-compressed
        /// side up and the less-compressed side down, stiffening roll without hardening vertical bumps.
        /// </summary>
        void ApplyAntiRollBars()
        {
            if (_springPoints == null || _springPoints.Length < 4 || TyreAntiRoll <= 0f) return;

            ApplyAntiRollAxle(0, 1);
            ApplyAntiRollAxle(2, 3);
        }

        void ApplyAntiRollAxle(int left, int right)
        {
            bool gL = _wheelGrounded[left];
            bool gR = _wheelGrounded[right];
            if (!gL && !gR) return;

            // Keep resisting roll even when the inside wheel lifts in a kerb or side knock.
            float cL = gL ? _wheelCompression[left] : -0.15f;
            float cR = gR ? _wheelCompression[right] : -0.15f;
            float diff = cL - cR;
            float absDiff = Mathf.Abs(diff);
            if (absDiff < 1e-5f) return;

            // Soft bar in the 0..5 deg cornering lean range; ramps stiffly beyond it.
            const float softWindow = 0.16f;
            float excess = Mathf.Max(0f, absDiff - softWindow);
            float antiRoll = Mathf.Sign(diff) * (Mathf.Min(absDiff, softWindow) * TyreAntiRoll + excess * TyreAntiRollHard);

            Vector3 up = transform.up;
            Vector3 leftWorld = transform.TransformPoint(_springPoints[left]);
            Vector3 rightWorld = transform.TransformPoint(_springPoints[right]);
            if (gL) Body.AddForceAtPosition(up * antiRoll, SpringPushPoint(leftWorld), ForceMode.Acceleration);
            if (gR) Body.AddForceAtPosition(-up * antiRoll, SpringPushPoint(rightWorld), ForceMode.Acceleration);
        }

        void ApplyDrive(float dt)
        {
            float throttle = ControlsEnabled && !Frozen ? Input.Throttle : 0f;

            // Planes cruise on their own; the throttle input steers altitude instead.
            if (Vehicle == VehicleType.Plane)
                throttle = StepFlightClimbAndEnergy(throttle, dt);

            float speedCap = TopSpeed * SpeedMultiplier();

            if (IsGrounded)
            {
                if (!UseTyreModel)
                {
                    // Drive along the slope, not into it — hills and ramp lips stop eating momentum.
                    Vector3 driveDir = Vector3.ProjectOnPlane(transform.forward, _groundNormal);
                    driveDir = driveDir.sqrMagnitude > 0.001f ? driveDir.normalized : transform.forward;

                    if (throttle > 0.01f)
                    {
                        if (ForwardSpeed < speedCap)
                            Body.AddForce(driveDir * (throttle * EnginePower * PowerMultiplier()), ForceMode.Acceleration);
                    }
                    else if (throttle < -0.01f)
                    {
                        if (ForwardSpeed > 0.5f)
                            Body.AddForce(-driveDir * (BrakePower * -throttle), ForceMode.Acceleration);
                        else if (ForwardSpeed > -speedCap * 0.45f)
                            Body.AddForce(driveDir * (throttle * ReversePower), ForceMode.Acceleration);
                    }
                }

                // Downforce grows with speed: nimble when you are crawling, planted when flying.
                Body.AddForce(-_groundNormal * (DownForce * (0.55f + 0.85f * SpeedFactor)),
                    ForceMode.Acceleration);

                // Soft speed limiter so boosts feel snappy but never run away.
                if (ForwardSpeed > speedCap)
                {
                    float over = ForwardSpeed - speedCap;
                    Body.AddForce(-transform.forward * (over * 3f), ForceMode.Acceleration);
                }
            }
            else
            {
                // A whisker of air control keeps jumps feeling playful rather than punishing.
                Body.AddForce(transform.forward * (throttle * 3f), ForceMode.Acceleration);

                // A plane that loses the course under it glides instead of dropping like a car;
                // the out-of-bounds warden brings it home.
                if (Vehicle == VehicleType.Plane)
                    ApplyFlightGlide();
            }
        }

        void ApplySteering(float dt)
        {
            bool canSteer = ControlsEnabled && !Frozen;
            float steer = canSteer ? ImpactSteer(Input.Steer) : 0f;

            IsDrifting = canSteer && Input.Handbrake && IsGrounded &&
                         Mathf.Abs(ForwardSpeed) > 6f && Mathf.Abs(steer) > 0.15f;

            // Planes roll into a turn before the nose comes round, and roll back out of it.
            if (Vehicle == VehicleType.Plane)
                UpdateFlightBank(steer, dt);

            if (IsDrifting)
            {
                DriftCharge = Mathf.Clamp01(DriftCharge + DriftChargeRate * dt);
                if (OnDriftSparks != null) OnDriftSparks();
            }

            // Steering softens with speed so the car is precise in corners, not twitchy on straights.
            float turn = (TurnSpeed + (IsDrifting ? DriftTurnBonus : 0f)) * (1f - 0.28f * SpeedFactor);
            float direction = ForwardSpeed < -0.5f ? -1f : 1f;

            // Each vehicle turns differently: cars snap, planes commit to wide banked arcs,
            // boats answer the rudder late and only once water is flowing past it.
            float authority;
            float response;
            switch (Vehicle)
            {
                case VehicleType.Plane:
                    GetFlightSteeringAuthority(out authority, out response);
                    break;
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    GetWaterSteeringAuthority(out authority, out response);
                    break;
                case VehicleType.Bike:
                    GetBikeSteeringAuthority(out authority, out response);
                    break;
                case VehicleType.Tank:
                    // Tracks let it turn almost on the spot, but the mass answers slowly.
                    authority = Mathf.Clamp01(0.45f + Mathf.Abs(ForwardSpeed) / 6f);
                    response = 3.0f;
                    break;
                default:
                    authority = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 5f);
                    response = 12f;
                    break;
            }

            Vector3 av = Body.angularVelocity;
            if (IsGrounded)
            {
                float targetYaw = steer * turn * authority * direction * Mathf.Deg2Rad;

                // A spin-out fades out instead of pinning the car in an endless pirouette.
                if (SpinTimer > 0f)
                    targetYaw += _spinDirection * SpinStrength * Mathf.Clamp01(SpinTimer / 0.8f);

                // Counter-rotating tracks keep their yaw authority at zero speed. Limit angular
                // acceleration so the hull still has to clear a corner before turning.
                if (Vehicle == VehicleType.Tank && Input.TankPivot && canSteer && SpinTimer <= 0f)
                {
                    float yawLimit = Input.TankTurnAround ? 150f : 95f;
                    float acceleration = Input.TankTurnAround ? 580f : 360f;
                    av.y = Mathf.MoveTowards(av.y, steer * yawLimit * Mathf.Deg2Rad, acceleration * Mathf.Deg2Rad * dt);
                }
                else
                    av.y = Mathf.Lerp(av.y, targetYaw, response * (1 - .94f * Slide) * dt);
            }
            else
            {
                av.y = Mathf.Lerp(av.y, steer * 1.4f, 2f * dt);
                av.x = Mathf.Lerp(av.x, 0f, 2f * dt);
                av.z = Mathf.Lerp(av.z, 0f, 2f * dt);
            }
            Body.angularVelocity = av;
        }

        /// <summary>
        /// Shifts the centre of mass with throttle and steering, so the body squats under power,
        /// dives under braking and loads the outside in a corner. It costs almost nothing and it
        /// is most of what makes a hover-spring vehicle read as having real weight.
        /// </summary>
        void ApplyWeightTransfer(float dt)
        {
            if (Vehicle == VehicleType.Plane) return;

            if (UseTyreModel)
            {
                // Low, fixed CoM resists impact rollovers; corner lean, dive and squat come
                // directly from the tyre forces in ApplyTyreForces acting on the four springs.
                Vector3 lowCom = new Vector3(0f, TyreComHeight, 0f);
                if ((Body.centerOfMass - lowCom).sqrMagnitude > 1e-6f)
                    Body.centerOfMass = lowCom;
                return;
            }

            float throttle = ControlsEnabled && !Frozen ? Input.Throttle : 0f;
            float braking = throttle < 0f ? -throttle : 0f;

            // Back under power, forward under brakes, outward through the corner.
            float targetZ = throttle * 0.16f - braking * 0.10f;
            float targetX = Mathf.Clamp(-Input.Steer, -1f, 1f) * 0.10f * Mathf.Clamp01(SpeedFactor);
            float targetY = 0.35f - braking * 0.06f;

            _comOffset = Vector3.Lerp(_comOffset, new Vector3(targetX, targetY, targetZ), 6f * dt);
            Body.centerOfMass = _comOffset;
        }
        Vector3 _comOffset = new Vector3(0f, 0.35f, 0f);

        void ApplyGripAndDrag(float dt)
        {
            if (!IsGrounded) return;

            // The road surface is the first thing that touches grip: ice lets go, mud grabs.
            float weatherGrip = Mathf.Max(0.15f, Weather.GripFor(Surface.Type, Vehicle));
            float upgradeGrip = UpgradeEffects.Grip > 0f ? UpgradeEffects.Grip : 1f;
            float grip = (IsDrifting ? DriftGrip * Surface.DriftEase : Grip * Surface.Grip)
                         * SurfaceGripBias() * weatherGrip * upgradeGrip;

            // Scrubbing sideways velocity is what makes the car feel like it has tyres — but it
            // also cancels the impulse that pushes two touching cars apart, which glued rivals
            // together mid-pack. While in contact with another car, let them slide free.
            // During a tracked pivot the outer end of the hull needs to skid
            // sideways as the rail pushes back. Preserve that separation impulse.
            if (_carContactTimer > 0f || (Vehicle == VehicleType.Tank && Input.TankPivot))
                grip = Mathf.Min(grip, 1.2f);
            grip *= 1 - _gripLoss * Slide;
            if (SlipperyTimer > 0f) grip = Mathf.Min(grip, 3f);
            Vector3 local = transform.InverseTransformDirection(Body.linearVelocity);
            local.x = Mathf.Lerp(local.x, 0f, Mathf.Clamp01(grip * dt));

            // Hulls shove water sideways through a turn and pay for it in speed.
            if (Vehicle.IsWater())
                ApplyWaterTurnDrag(ref local, dt);

            bool coasting = Mathf.Abs(Input.Throttle) < 0.01f || Frozen;
            if (coasting) local.z = Mathf.MoveTowards(local.z, 0f, RollingDrag * Surface.Drag * dt);
            // Loose ground scrubs speed even under power — sand and mud never let you run free.
            else if (Surface.Drag > 1f)
                local.z = Mathf.MoveTowards(local.z, 0f, (Surface.Drag - 1f) * 1.6f * dt);
            if (_offRoadDrag > 0f) local.z = Mathf.MoveTowards(local.z, 0f, _offRoadDrag * dt);
            if (Frozen) local.z = Mathf.MoveTowards(local.z, 0f, 14f * dt);

            Body.linearVelocity = transform.TransformDirection(local);
        }

        /// <summary>
        /// Peak lateral slip angle (degrees) per surface: crisp 7 deg peak on asphalt,
        /// looser 12 deg peak on dirt, sand and off-road shoulders.
        /// </summary>
        float PeakSlipDegFor(SurfaceType type, bool offRoad)
        {
            if (offRoad) return TyrePeakSlipLooseDeg;
            switch (type)
            {
                case SurfaceType.Asphalt: return TyrePeakSlipAsphaltDeg;
                case SurfaceType.Metal: return TyrePeakSlipAsphaltDeg + 0.5f;
                case SurfaceType.Rock: return Mathf.Lerp(TyrePeakSlipAsphaltDeg, TyrePeakSlipLooseDeg, 0.3f);
                case SurfaceType.Ice: return Mathf.Lerp(TyrePeakSlipAsphaltDeg, TyrePeakSlipLooseDeg, 0.4f);
                case SurfaceType.Grass: return Mathf.Lerp(TyrePeakSlipAsphaltDeg, TyrePeakSlipLooseDeg, 0.7f);
                case SurfaceType.Gravel:
                case SurfaceType.Snow: return Mathf.Lerp(TyrePeakSlipAsphaltDeg, TyrePeakSlipLooseDeg, 0.9f);
                case SurfaceType.Dirt:
                case SurfaceType.Sand:
                case SurfaceType.Mud: return TyrePeakSlipLooseDeg;
                default: return TyrePeakSlipAsphaltDeg;
            }
        }

        /// <summary>Rounded Pacejka curve normalised so peak = 1.0 at s = 1.0, gentle post-peak fall-off.</summary>
        static float PacejkaNorm(float s, float c)
        {
            float cc = Mathf.Clamp(c, 1.05f, 1.85f);
            float bNorm = Mathf.Tan(Mathf.PI * 0.5f / cc);
            return Mathf.Sin(cc * Mathf.Atan(bNorm * s));
        }

        /// <summary>
        /// Inverts the rising branch of PacejkaNorm for longitudinal demand ratio (|FxDemand| / FmaxLong)
        /// and continues smoothly past the peak for wheelspin / lockup combined-slip interaction.
        /// </summary>
        static float DemandToNormSlip(float absRatio, float c)
        {
            if (absRatio <= 0.0001f) return 0f;
            float cc = Mathf.Clamp(c, 1.05f, 1.85f);
            float bNorm = Mathf.Max(0.01f, Mathf.Tan(Mathf.PI * 0.5f / cc));
            if (absRatio < 0.985f)
                return Mathf.Tan(Mathf.Asin(absRatio) / cc) / bNorm;

            float peakEdge = Mathf.Tan(Mathf.Asin(0.985f) / cc) / bNorm;
            return peakEdge + (absRatio - 0.985f) * 2.2f;
        }

        /// <summary>
        /// Per-wheel tyre handling for cars when <see cref="PhysicsSettings.UseTyreModel"/> is on.
        /// Combined slip with surface-dependent peak slip angle, load sensitivity, relaxation length
        /// and dynamic weight transfer naturally create braking tuck-in, FWD exit understeer,
        /// RWD exit rotation and catchable drifts.
        /// </summary>
        void ApplyTyreForces(float dt)
        {
            bool canSteer = ControlsEnabled && !Frozen;
            float steer = canSteer ? ImpactSteer(Input.Steer) : 0f;
            float throttle = canSteer ? Input.Throttle : 0f;
            bool handbrake = canSteer && Input.Handbrake;

            float speed = Body.linearVelocity.magnitude;
            float beta = speed > 1.5f ? Mathf.Atan2(LateralSpeed, Mathf.Max(Mathf.Abs(ForwardSpeed), 2f)) : 0f;
            float yawRate = Vector3.Dot(Body.angularVelocity, transform.up);
            float assist = Mathf.Clamp01(AssistStrength) * (1 - .96f * Slide);

            // Detect a quick steering flick to break rear traction into a drift without handbrake.
            _steerMemory = Mathf.Lerp(_steerMemory, steer, 1f - Mathf.Exp(-3.5f * dt));
            if (canSteer && IsGrounded && ForwardSpeed > 12f && Mathf.Abs(steer) > 0.6f && Mathf.Abs(steer - _steerMemory) > 1.05f)
            {
                _flickTimer = 0.35f;
                _flickDir = Mathf.Sign(steer);
            }
            if (_flickTimer > 0f) _flickTimer = Mathf.Max(0f, _flickTimer - dt);

            // Front wheel angle tapers with speed for turn-in precision, but unlocks full lock when
            // countersteering so 25..40 deg slides remain genuinely catchable at any speed.
            float maxSteerRad = TyreMaxSteerDeg * Mathf.Deg2Rad;
            float counterMaxRad = maxSteerRad * 1.18f;
            float falloff = Mathf.Max(1f, TyreSteerFalloff);
            float speedRatio = Mathf.Abs(ForwardSpeed) / falloff;
            float turnCapRad = maxSteerRad / (1f + speedRatio * speedRatio);
            float counterBlend = (ForwardSpeed > 2f && beta * steer > 0f)
                ? Mathf.Clamp01((Mathf.Abs(beta) - 0.08f) / 0.24f)
                : 0f;
            float allowedRad = Mathf.Lerp(turnCapRad, counterMaxRad, counterBlend);
            float targetDelta = steer * allowedRad;

            float frontAxleAngle = ForwardSpeed > 2.5f
                ? Mathf.Clamp(Mathf.Atan2(LateralSpeed + yawRate * 1.30f, Mathf.Max(ForwardSpeed, 2f)), -counterMaxRad, counterMaxRad)
                : 0f;

            if (handbrake && assist > 0f && ForwardSpeed > 5f)
            {
                // Under assist, feather virtual countersteer once the tail reaches drift angle so
                // holding the button settles smoothly at 25..40 deg instead of spinning out.
                float targetMagRad = TyreDriftTargetDeg * Mathf.Deg2Rad;
                float startRad = targetMagRad * 0.62f;
                float csBlend = assist * Mathf.Clamp01((Mathf.Abs(beta) - startRad) / Mathf.Max(0.15f, targetMagRad * 0.55f));
                if (steer * beta <= 0f)
                    targetDelta = Mathf.Lerp(targetDelta, frontAxleAngle * 0.92f, csBlend);
            }
            else if (!handbrake && ForwardSpeed > 2.5f)
            {
                // Natural caster self-aligning when steering is released lets the rear tyres pull
                // the car straight in roughly half a second without oscillation.
                float handsOff = Mathf.Clamp01(1f - Mathf.Abs(steer) / 0.12f);
                if (handsOff > 0f && Mathf.Abs(frontAxleAngle) > 0.01f)
                    targetDelta = Mathf.Lerp(targetDelta, frontAxleAngle * TyreCasterAlign, handsOff);
            }

            _steerDelta = Mathf.MoveTowards(_steerDelta, targetDelta, TyreSteerRate * dt);

            if (!IsGrounded)
            {
                _tyreAirTime += dt;
                _tyreWasGrounded = false;
                _tyreWheelSpinBonus = Mathf.MoveTowards(_tyreWheelSpinBonus, 0f, 18f * dt);

                float airDecay = Mathf.Exp(-10f * dt);
                for (int i = 0; i < 4; i++) _wheelSlipAlpha[i] *= airDecay;

                SlipFrontDeg = 0f;
                SlipRearDeg = 0f;
                GripUseFront = 0f;
                GripUseRear = 0f;
                IsDrifting = false;
                _slipDrifting = false;

                // Players can deliberately spin (handbrake + steer) or flip (handbrake + throttle)
                // in the air for stunts; normal jumps and all rivals align gently to flight direction.
                bool wantsSpin = IsPlayer && canSteer && handbrake && Mathf.Abs(steer) > 0.25f;
                bool wantsFlip = IsPlayer && canSteer && handbrake && Mathf.Abs(throttle) > 0.35f;
                _tyreAirStunt = wantsSpin || wantsFlip;

                if (_tyreAirStunt)
                {
                    Vector3 rightFlat = new Vector3(transform.right.x, 0f, transform.right.z);
                    if (rightFlat.sqrMagnitude < 1e-4f)
                    {
                        Vector3 fFlat = new Vector3(transform.forward.x, 0f, transform.forward.z);
                        if (fFlat.sqrMagnitude < 1e-4f) fFlat = Vector3.forward;
                        rightFlat = Vector3.Cross(Vector3.up, fFlat.normalized);
                    }
                    rightFlat.Normalize();

                    Vector3 av = Body.angularVelocity;
                    float curYaw = Vector3.Dot(av, Vector3.up);
                    float curPitch = Vector3.Dot(av, rightFlat);
                    float curRoll = Vector3.Dot(av, transform.forward);

                    float newYaw = Mathf.Lerp(curYaw, wantsSpin ? steer * TyreAirSpinRateRad : 0f, Mathf.Clamp01(6f * dt));
                    float newPitch = Mathf.Lerp(curPitch, wantsFlip ? -throttle * TyreAirFlipRateRad : 0f, Mathf.Clamp01(6f * dt));
                    float newRoll = Mathf.Lerp(curRoll, 0f, Mathf.Clamp01(4f * dt));
                    Body.angularVelocity = Vector3.up * newYaw + rightFlat * newPitch + transform.forward * newRoll;
                }
                else
                {
                    ApplyTyreAirAlignment(dt, canSteer ? steer : 0f);
                }
                return;
            }

            _tyreAirStunt = false;
            if (!_tyreWasGrounded)
            {
                if (_tyreAirTime >= 0.08f)
                {
                    _tyreTouchdownTimer = TyreTouchdownAbsorbSec;
                    if (!handbrake && SpinTimer <= 0f && Mathf.Abs(beta) <= TyreTouchdownAbsorbDeg * Mathf.Deg2Rad)
                    {
                        for (int i = 0; i < 4; i++) _wheelSlipAlpha[i] = 0f;
                        _slipDrifting = false;
                    }
                }
                _tyreWasGrounded = true;
                _tyreAirTime = 0f;
            }

            float touchdownAbsorb = 0f;
            if (_tyreTouchdownTimer > 0f)
            {
                _tyreTouchdownTimer = Mathf.Max(0f, _tyreTouchdownTimer - dt);
                float absBetaDeg = Mathf.Abs(beta) * Mathf.Rad2Deg;
                if (!handbrake && SpinTimer <= 0f && ForwardSpeed > 2.5f && absBetaDeg <= TyreTouchdownAbsorbDeg + 3f)
                    touchdownAbsorb = Mathf.Clamp01((TyreTouchdownAbsorbDeg + 3f - absBetaDeg) / 3f);
            }

            float speedCap = TopSpeed * SpeedMultiplier();
            float mass = Body.mass;
            Vector3 com = Body.worldCenterOfMass;

            // Precompute axle share sums across grounded wheels so drive and brake forces
            // re-normalise cleanly when a wheel lifts over a curb or crest.
            float frontShare = Mathf.Clamp01(TyreDriveFront);
            float weatherGripNow = Mathf.Max(0.15f, Weather.GripFor(Surface.Type, Vehicle));
            float upgradeGripNow = UpgradeEffects.Grip > 0f ? UpgradeEffects.Grip : 1f;
            float baseSurfaceGrip = Surface.Grip * SurfaceGripBias() * weatherGripNow * upgradeGripNow
                                  * ImpactGrip;
            float carLowGripT = Mathf.Clamp01((TyreLowGripTcThreshold - baseSurfaceGrip) / 0.20f);
            if (!Frozen && throttle > 0.01f && !handbrake && carLowGripT > 0f)
                frontShare = Mathf.Lerp(frontShare, Mathf.Clamp(frontShare, 0.32f, 0.62f), carLowGripT);
            float frontDriveHalf = frontShare * 0.5f;
            float rearDriveHalf = (1f - frontShare) * 0.5f;
            float driveWeightSum = 0f;
            float brakeWeightSum = 0f;
            int groundedWheelCount = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!_wheelGrounded[i]) continue;
                groundedWheelCount++;
                bool isFront = i < 2;
                driveWeightSum += isFront ? frontDriveHalf : rearDriveHalf;
                brakeWeightSum += isFront ? 0.30f : 0.20f;
            }

            float totalDriveForce = 0f;
            float totalBrakeForce = 0f;
            if (Frozen)
            {
                totalBrakeForce = BrakePower * mass;
            }
            else if (throttle > 0.01f)
            {
                if (ForwardSpeed < speedCap)
                    totalDriveForce = throttle * EnginePower * PowerMultiplier() * mass;
            }
            else if (throttle < -0.01f)
            {
                if (ForwardSpeed > 0.5f)
                    totalBrakeForce = BrakePower * -throttle * mass;
                else if (ForwardSpeed > -speedCap * 0.45f)
                    totalDriveForce = throttle * ReversePower * mass;
            }

            Vector3 frontHeading = Quaternion.AngleAxis(_steerDelta * Mathf.Rad2Deg, transform.up) * transform.forward;
            float fz0 = Mathf.Max(1f, mass * 4.65f);
            float airWheelDecay = Mathf.Exp(-10f * dt);

            float frontSlipSum = 0f;
            int frontCount = 0;
            float rearSlipSum = 0f;
            float rearAbsSlipSum = 0f;
            int rearCount = 0;
            float gripUseFront = 0f;
            float gripUseRear = 0f;
            float totalLocalFx = 0f;
            float totalLocalFy = 0f;
            float totalMuLatFz = 0f;
            float maxSpinExcess = 0f;

            for (int i = 0; i < 4; i++)
            {
                if (!_wheelGrounded[i])
                {
                    _wheelSlipAlpha[i] *= airWheelDecay;
                    continue;
                }

                bool isFront = i < 2;
                Vector3 point = _wheelPoint[i];
                Vector3 normal = _wheelNormal[i];
                float fz = _wheelLoadN[i];

                Vector3 heading = isFront ? frontHeading : transform.forward;
                Vector3 wheelFwd = Vector3.ProjectOnPlane(heading, normal);
                if (wheelFwd.sqrMagnitude < 1e-6f) wheelFwd = heading;
                wheelFwd.Normalize();

                Vector3 wheelSide = Vector3.Cross(normal, wheelFwd);
                if (wheelSide.sqrMagnitude < 1e-6f) wheelSide = transform.right;
                wheelSide.Normalize();

                Vector3 contactVel = Body.GetPointVelocity(point);
                float vx = Vector3.Dot(contactVel, wheelFwd);
                float vy = Vector3.Dot(contactVel, wheelSide);
                float rawAlpha = TyreModel.SlipAngle(vx, vy, 2f);

                // First-order relaxation length gives steering a short, natural build-up.
                float effSpeed = Mathf.Max(Mathf.Abs(vx), 4f);
                float relaxTau = Mathf.Max(0.005f, TyreRelaxLength / effSpeed);
                float relaxBlend = 1f - Mathf.Exp(-dt / relaxTau);
                _wheelSlipAlpha[i] = Mathf.Lerp(_wheelSlipAlpha[i], rawAlpha, relaxBlend);
                float alpha = _wheelSlipAlpha[i] * (1f - 0.65f * touchdownAbsorb);

                // Load sensitivity: friction coefficient drops slightly as vertical load rises.
                float loadRatio = Mathf.Clamp(fz / fz0, 0.20f, 3.50f);
                float loadSens = Mathf.Pow(loadRatio, -TyreLoadSensitivity);
                float axleBias = isFront ? (2f - TyreRearGripBias) : TyreRearGripBias;

                float muBase = _wheelGrip[i] * TyreGripScale * loadSens * axleBias;
                muBase *= WheelImpactGrip(i);
                if (!isFront && handbrake) muBase *= TyreHandbrakeGrip;
                else if (!isFront && _flickTimer > 0f && steer * _flickDir > 0.2f) muBase *= 0.86f;

                // Cap lateral grip briefly during car-on-car contact so rivals separate cleanly.
                float muLat = _carContactTimer > 0f ? Mathf.Min(muBase, 0.55f) : muBase;
                float muLong = muBase * TyreLongGripRatio;

                float fMaxLat = muLat * fz;
                float fMaxLong = muLong * fz;

                float fxDemand = 0f;
                if (handbrake && !isFront)
                {
                    float vxDir = Mathf.Abs(vx) > 0.1f ? Mathf.Sign(vx) : vx / 0.1f;
                    fxDemand = -vxDir * fMaxLong * TyreHandbrakeLock;
                }
                else if (totalBrakeForce > 0f && brakeWeightSum > 1e-4f)
                {
                    float share = (isFront ? 0.30f : 0.20f) / brakeWeightSum;
                    float vxDir = Mathf.Abs(vx) > 0.1f ? Mathf.Sign(vx) : vx / 0.1f;
                    fxDemand = -vxDir * totalBrakeForce * share;
                }
                else if (totalDriveForce != 0f && driveWeightSum > 1e-4f)
                {
                    float share = (isFront ? frontDriveHalf : rearDriveHalf) / driveWeightSum;
                    fxDemand = totalDriveForce * share;

                    // Gentle spin-prevention TC only if the rear is already slipping hard unintentionally;
                    // leaves straight launches, normal corners and intentional drifts unrestricted.
                    if (assist > 0f && !isFront && !handbrake && !_slipDrifting)
                    {
                        float excessRearSlip = Mathf.Abs(alpha) - 13f * Mathf.Deg2Rad;
                        if (excessRearSlip > 0f)
                            fxDemand *= 1f - assist * 0.45f * Mathf.Clamp01(excessRearSlip / (15f * Mathf.Deg2Rad));
                    }
                }

                float peakSlipRad = Mathf.Max(2f, PeakSlipDegFor(Surface.Type, _wheelOffRoad[i])) * Mathf.Deg2Rad;
                float fx = 0f;
                float fy = 0f;
                float usage = 0f;

                if (fMaxLat > 1e-3f && fMaxLong > 1e-3f)
                {
                    float effWheelGrip = _wheelGrip[i] * WheelImpactGrip(i);
                    float tcBlend = Mathf.Clamp01((TyreLowGripTcThreshold - effWheelGrip) / 0.20f);
                    bool lowGripDrive = tcBlend > 0f && totalDriveForce > 0f && fxDemand > 0f && !handbrake;
                    float effMaxLong = lowGripDrive
                        ? fMaxLong * Mathf.Lerp(1f, TyreLowGripDriveBoost, tcBlend)
                        : fMaxLong;

                    float sy = Mathf.Clamp(alpha / peakSlipRad, -12f, 12f);
                    float ratio = Mathf.Min(Mathf.Abs(fxDemand) / effMaxLong, 6f);
                    float rawSx = DemandToNormSlip(ratio, TyreC);
                    float sxMag = rawSx;

                    // Low-grip traction control (ice / snow / slippery puddles, never dry asphalt):
                    // cuts excess drive slip back to the peak so driven wheels do not eat the
                    // friction circle, while keeping visible wheel spin and ice/snow spray.
                    if (lowGripDrive)
                    {
                        float latReserve = Mathf.Clamp01(Mathf.Abs(sy) * 0.60f);
                        float tcMaxSx = Mathf.Lerp(TyreLowGripTcPeakSlip, TyreLowGripTcCornerSlip, latReserve);
                        if (sxMag > tcMaxSx)
                        {
                            sxMag = Mathf.Lerp(rawSx, tcMaxSx, tcBlend);
                            float excess = (rawSx - sxMag) * tcBlend;
                            if (excess > maxSpinExcess) maxSpinExcess = excess;
                        }
                    }

                    float sx = sxMag * (fxDemand >= 0f ? 1f : -1f);
                    float sComb = Mathf.Sqrt(sx * sx + sy * sy);
                    if (sComb > 1e-5f)
                    {
                        float fNorm = PacejkaNorm(sComb, TyreC);
                        fx = (sx / sComb) * fNorm * effMaxLong;
                        fy = -(sy / sComb) * fNorm * fMaxLat;
                        usage = sComb >= 1f ? 1f : Mathf.Clamp01(fNorm);
                    }
                }

                // Never push harder than it takes to cancel sideways velocity in one physics step.
                if (groundedWheelCount > 0 && dt > 1e-6f)
                {
                    float cap = TyreLateralStability * (mass / groundedWheelCount) * Mathf.Abs(vy) / dt;
                    fy = Mathf.Clamp(fy, -cap, cap);
                }

                // Project application point to CoM height along the road normal (not tilted body up)
                // so lateral forces generate pure yaw without positive-feedback overturning torque.
                Vector3 force = wheelFwd * fx + wheelSide * fy;
                Vector3 applyPoint = point + normal * Vector3.Dot(com - point, normal);
                Body.AddForceAtPosition(force, applyPoint, ForceMode.Force);

                totalLocalFx += Vector3.Dot(force, transform.forward);
                totalLocalFy += Vector3.Dot(force, transform.right);
                totalMuLatFz += fMaxLat;

                if (isFront)
                {
                    frontSlipSum += alpha;
                    frontCount++;
                    if (usage > gripUseFront) gripUseFront = usage;
                }
                else
                {
                    rearSlipSum += alpha;
                    rearAbsSlipSum += Mathf.Abs(alpha);
                    rearCount++;
                    if (usage > gripUseRear) gripUseRear = usage;
                }
            }

            // Bounded roll and pitch weight-transfer torques produce real 3..5 deg cornering lean,
            // braking dive (loading the front for turn-in) and acceleration squat (FWD push / RWD rotate),
            // fading cleanly to zero past 14 deg so they never assist rollovers.
            if (groundedWheelCount >= 2)
            {
                float upDotW = Vector3.Dot(transform.up, Vector3.up);
                float rightDotW = Vector3.Dot(transform.right, Vector3.up);
                float absRollDeg = (upDotW * upDotW + rightDotW * rightDotW > 1e-6f)
                    ? Mathf.Abs(Mathf.Atan2(rightDotW, upDotW)) * Mathf.Rad2Deg
                    : 0f;
                float absPitchDeg = Mathf.Abs(Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f))) * Mathf.Rad2Deg;
                float tiltFade = Mathf.Clamp01(1f - (Mathf.Max(absRollDeg, absPitchDeg) - 8f) / 6f);
                if (tiltFade > 0f)
                {
                    float rollTorque = totalLocalFy * TyreRollTransferHeight * tiltFade;
                    float pitchTorque = -totalLocalFx * TyrePitchTransferHeight * tiltFade;
                    Body.AddTorque(transform.forward * rollTorque + transform.right * pitchTorque, ForceMode.Force);
                }
            }

            SlipFrontDeg = frontCount > 0 ? (frontSlipSum / frontCount) * Mathf.Rad2Deg : 0f;
            SlipRearDeg = rearCount > 0 ? (rearSlipSum / rearCount) * Mathf.Rad2Deg : 0f;
            GripUseFront = gripUseFront;
            GripUseRear = gripUseRear;
            float targetSpinBonus = Mathf.Clamp01(maxSpinExcess / 2.5f) * TyreLowGripVisualSpin;
            _tyreWheelSpinBonus = Mathf.Lerp(_tyreWheelSpinBonus, targetSpinBonus, 1f - Mathf.Exp(-12f * dt));

            float rearAbsSlipRad = rearCount > 0 ? rearAbsSlipSum / rearCount : 0f;
            float absBeta = Mathf.Abs(beta);
            bool handbrakeDrift = canSteer && Input.Handbrake && IsGrounded &&
                                  Mathf.Abs(ForwardSpeed) > 6f && Mathf.Abs(steer) > 0.15f;
            if (!canSteer || !IsGrounded || speed < 6f)
            {
                _slipDrifting = false;
            }
            else if (_slipDrifting)
            {
                if (rearAbsSlipRad < 8f * Mathf.Deg2Rad && absBeta < 9f * Mathf.Deg2Rad)
                    _slipDrifting = false;
            }
            else if (speed > 8f && (rearAbsSlipRad > 12f * Mathf.Deg2Rad || absBeta > 14f * Mathf.Deg2Rad))
            {
                _slipDrifting = true;
            }
            if (touchdownAbsorb > 0.5f)
                _slipDrifting = false;

            bool slipDrift = _slipDrifting;
            IsDrifting = handbrakeDrift || slipDrift;

            if (IsDrifting)
            {
                DriftCharge = Mathf.Clamp01(DriftCharge + DriftChargeRate * dt);
                if (OnDriftSparks != null) OnDriftSparks();
            }

            // Keep today's forward-axis rolling, surface and off-road drag terms.
            Vector3 local = transform.InverseTransformDirection(Body.linearVelocity);
            bool coasting = Mathf.Abs(throttle) < 0.01f || Frozen;
            if (coasting) local.z = Mathf.MoveTowards(local.z, 0f, RollingDrag * Surface.Drag * dt);
            // Loose ground scrubs speed even under power — sand and mud never let you run free.
            else if (Surface.Drag > 1f)
                local.z = Mathf.MoveTowards(local.z, 0f, (Surface.Drag - 1f) * 1.6f * dt);
            if (_offRoadDrag > 0f) local.z = Mathf.MoveTowards(local.z, 0f, _offRoadDrag * dt);
            if (Frozen) local.z = Mathf.MoveTowards(local.z, 0f, 14f * dt);

            bool lowSpeedRest = speed < 1.5f && Mathf.Abs(throttle) < 0.05f;
            if (lowSpeedRest)
                local.x = Mathf.Lerp(local.x, 0f, Mathf.Clamp01(6f * dt));
            else if (touchdownAbsorb > 0.01f)
            {
                // Absorb up to 12 deg of landing heading error cleanly into forward travel without a slide.
                float planarSq = local.x * local.x + local.z * local.z;
                if (planarSq > 4f && Mathf.Abs(local.x) > 0.02f)
                {
                    float keep = Mathf.Exp(-TyreTouchdownAbsorbRate * touchdownAbsorb * (1 - ImpactLoad) * dt);
                    float newX = local.x * keep;
                    float newZ = Mathf.Sign(local.z) * Mathf.Sqrt(Mathf.Max(0f, planarSq - newX * newX));
                    local.x = newX;
                    local.z = newZ;
                }
            }

            Body.linearVelocity = transform.TransformDirection(local);

            if (lowSpeedRest && SpinTimer <= 0f)
            {
                // Settle yaw at rest so the car does not creep or wobble on slopes.
                Vector3 av = Body.angularVelocity;
                float yaw = Vector3.Dot(av, transform.up);
                av -= transform.up * (yaw * Mathf.Clamp01(6f * dt));
                Body.angularVelocity = av;
            }

            if (SpinTimer > 0f)
            {
                // Spin-out hazard acts as a yaw acceleration so it overrides tyre grip cleanly.
                float spinAccel = _spinDirection * SpinStrength * Mathf.Clamp01(SpinTimer / 0.8f) * 6f;
                Body.AddTorque(transform.up * spinAccel, ForceMode.Acceleration);
            }
            else if (speed > 4f && assist > 0f)
            {
                // Grip-clamped reference yaw rate keeps assist aligned with real surface traction.
                float maxPhysYaw = (totalMuLatFz / Mathf.Max(1f, mass)) / Mathf.Max(speed, 2f);
                float wKin = ForwardSpeed * Mathf.Tan(_steerDelta) / _wheelbase;
                float wRef = Mathf.Clamp(wKin, -maxPhysYaw, maxPhysYaw);

                bool holdingHandbrakeDrift = handbrake && Mathf.Abs(steer) > 0.15f && ForwardSpeed > 5f;
                bool throttleHoldDrift = !handbrake && _slipDrifting && throttle > 0.35f && (steer * beta <= 0.05f);

                if (holdingHandbrakeDrift)
                {
                    float targetMag = Mathf.Lerp(TyreDriftTargetDeg * 0.72f, TyreDriftTargetDeg, Mathf.Abs(steer)) * Mathf.Deg2Rad;
                    float betaTarget = -Mathf.Sign(steer) * targetMag;
                    float betaErr = beta - betaTarget;
                    float wDriftRef = Mathf.Sign(steer) * Mathf.Min(Mathf.Abs(wKin), maxPhysYaw * 0.85f);
                    float yawAccel = assist * (betaErr * TyreDriftHoldGain - (yawRate - wDriftRef) * TyreDriftYawDamping);
                    Body.AddTorque(transform.up * yawAccel, ForceMode.Acceleration);
                }
                else if (throttleHoldDrift)
                {
                    float maxSlideRad = 36f * Mathf.Deg2Rad;
                    float excess = Mathf.Max(0f, absBeta - maxSlideRad);
                    float catchAccel = excess > 0f ? Mathf.Sign(beta) * excess * (TyreDriftHoldGain * 1.3f) : 0f;
                    float yawAccel = assist * (catchAccel - (yawRate - wRef) * (TyreDriftYawDamping * 0.45f));
                    Body.AddTorque(transform.up * yawAccel, ForceMode.Acceleration);
                }
                else
                {
                    float deadzone = Mathf.Abs(steer) > 0.15f ? 0.10f : 0.01f;
                    float excessBeta = Mathf.Max(0f, absBeta - deadzone);
                    float straightenAccel = excessBeta > 0f ? Mathf.Sign(beta) * excessBeta * TyreDriftHoldGain : 0f;
                    float yawAccel = assist * (straightenAccel - (yawRate - wRef) * TyreDriftYawDamping);
                    Body.AddTorque(transform.up * yawAccel, ForceMode.Acceleration);
                }
            }
        }

        /// <summary>
        /// Planes and boats actively right themselves: a knock used to leave a plane flying
        /// rolled-sideways or nose-up forever. The physics body stays level (keeping only its
        /// heading); all visible banking comes from the cosmetic visual layer.
        /// </summary>
        void ApplySelfLeveling(float dt)
        {
            if (Vehicle == VehicleType.Car)
            {
                if (UseTyreModel) ApplyTyreRollStabiliser();
                return;
            }

            // Planes level hard, boats sway; two-wheelers stay firmly upright — their lean
            // is cosmetic (ApplyBank) so the physics body never actually tips over.
            float strength;
            switch (Vehicle)
            {
                case VehicleType.Plane: strength = FlightSelfLevelStrength(); break;
                case VehicleType.Bike: strength = BikeSelfLevelStrength(); break;
                case VehicleType.Boat:
                case VehicleType.Speedboat: strength = WaterSelfLevelStrength(); break;
                case VehicleType.Tank: strength = 6f; break;
                default: strength = 2.5f; break;
            }
            Quaternion level = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Body.MoveRotation(Quaternion.Slerp(Body.rotation, level, strength * dt));

            Vector3 av = Body.angularVelocity;
            av.x = Mathf.Lerp(av.x, 0f, strength * dt);
            av.z = Mathf.Lerp(av.z, 0f, strength * dt);
            Body.angularVelocity = av;
        }

        /// <summary>
        /// Replaces Rigidbody.angularDamping under the tyre model so yaw stays loose enough for
        /// slides while roll and pitch damp kerb and contact impulses firmly.
        /// </summary>
        void ApplyTyreAngularDamping()
        {
            if (!IsGrounded && _tyreAirStunt) return;

            Vector3 av = Body.angularVelocity;
            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;

            float upDot = Vector3.Dot(up, Vector3.up);
            float rightDot = Vector3.Dot(right, Vector3.up);
            float absRollDeg = (upDot * upDot + rightDot * rightDot > 1e-6f)
                ? Mathf.Abs(Mathf.Atan2(rightDot, upDot)) * Mathf.Rad2Deg
                : 0f;
            float rollDamp = TyreRollPitchDamping + (absRollDeg > 12f ? 4.0f : 0f);

            if (IsGrounded)
                Body.AddTorque(-up * (Vector3.Dot(av, up) * TyreAngularDamping), ForceMode.Acceleration);
            Body.AddTorque(-fwd * (Vector3.Dot(av, fwd) * rollDamp), ForceMode.Acceleration);
            Body.AddTorque(-right * (Vector3.Dot(av, right) * TyreRollPitchDamping), ForceMode.Acceleration);
        }

        /// <summary>
        /// Critically damped mid-air nose alignment for tyre-model cars: turns the nose gently
        /// toward the horizontal direction of flight before touchdown, capped to +/-10 deg for
        /// plain steering input so jumps never land sideways.
        /// </summary>
        void ApplyTyreAirAlignment(float dt, float steer)
        {
            Vector3 airAv = Body.angularVelocity;
            airAv.x = Mathf.Lerp(airAv.x, 0f, Mathf.Clamp01(3.5f * dt));
            airAv.z = Mathf.Lerp(airAv.z, 0f, Mathf.Clamp01(3.5f * dt));

            Vector3 horizVel = new Vector3(Body.linearVelocity.x, 0f, Body.linearVelocity.z);
            float horizSpeed = horizVel.magnitude;

            if (horizSpeed > 3.5f && SpinTimer <= 0f)
            {
                Vector3 fwdFlat = new Vector3(transform.forward.x, 0f, transform.forward.z);
                if (fwdFlat.sqrMagnitude < 1e-4f) fwdFlat = Vector3.forward;
                fwdFlat.Normalize();
                Vector3 rightFlat = Vector3.Cross(Vector3.up, fwdFlat);

                float errToFlight = Mathf.Atan2(Vector3.Dot(horizVel, rightFlat), Vector3.Dot(horizVel, fwdFlat));
                float steerOffsetRad = steer * (TyreAirMaxSteerDeg * Mathf.Deg2Rad);
                float targetErr = errToFlight + steerOffsetRad;
                if (targetErr > Mathf.PI) targetErr -= 2f * Mathf.PI;
                else if (targetErr < -Mathf.PI) targetErr += 2f * Mathf.PI;

                bool hasGround = ProbeTyreGroundBelow(out float heightBelow);
                float estLand = 0.75f;
                if (hasGround)
                {
                    float h = Mathf.Max(0f, heightBelow - RideHeight * 0.7f);
                    float vy = Body.linearVelocity.y;
                    float g = Mathf.Max(1f, -Physics.gravity.y);
                    float disc = vy * vy + 2f * g * h;
                    estLand = (vy + Mathf.Sqrt(Mathf.Max(0f, disc))) / g;
                }

                float settleT = Mathf.Clamp(estLand * 0.72f, 0.14f, 0.90f);
                float omega = Mathf.Clamp(4.2f / settleT, 4.5f, 14.0f);
                float yawAccel = Mathf.Clamp(omega * omega * targetErr - 2f * omega * airAv.y, -35f, 35f);
                airAv.y = Mathf.Clamp(airAv.y + yawAccel * dt, -5.5f, 5.5f);
            }
            else if (SpinTimer <= 0f)
            {
                airAv.y = Mathf.Lerp(airAv.y, 0f, Mathf.Clamp01(4f * dt));
            }

            Body.angularVelocity = airAv;
        }

        bool ProbeTyreGroundBelow(out float heightAboveGround)
        {
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            int hits = Physics.RaycastNonAlloc(
                origin, Vector3.down, _tyreAirHits, TyreAirProbeDist,
                GroundMask, QueryTriggerInteraction.Ignore);

            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit h = _tyreAirHits[i];
                if (h.collider == null || h.rigidbody == Body) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    found = true;
                }
            }

            heightAboveGround = found ? Mathf.Max(0f, bestDist - 0.5f) : TyreAirProbeDist;
            return found;
        }

        /// <summary>
        /// Progressive roll guard for the tyre model: leaves 0..10 deg cornering lean untouched,
        /// then caps outward roll velocity and applies progressive righting torque so knocks,
        /// kerbs and rival taps cannot tip the car past 60 degrees.
        /// </summary>
        void ApplyTyreRollStabiliser()
        {
            if (!IsGrounded && _tyreAirStunt) return;
            float upDot = Vector3.Dot(transform.up, Vector3.up);
            // A nose-first landing can pitch through vertical without much roll.
            // Above 40 degrees, brake only the angular component increasing tilt.
            // Keep the normal steering axis and intentional aerial tricks free.
            if (upDot < 0.7660444f)
            {
                Vector3 uprightAxis = Vector3.Cross(transform.up, Vector3.up).normalized;
                float rate = Vector3.Dot(Body.angularVelocity, uprightAxis);
                float correction = Mathf.Clamp((0.7660444f - upDot) * 6f, 0f, 3.5f);
                if (rate < correction)
                    Body.angularVelocity += uprightAxis * (correction - rate);
            }
            float rightDot = Vector3.Dot(transform.right, Vector3.up);
            if (upDot * upDot + rightDot * rightDot <= 1e-6f) return;

            float roll = Mathf.Atan2(rightDot, upDot);
            float absRoll = Mathf.Abs(roll);
            float assist = Mathf.Clamp01(AssistStrength);
            float thresholdRad = Mathf.Lerp(18f, 10f, assist) * Mathf.Deg2Rad;
            float excess = absRoll - thresholdRad;
            if (excess <= 0f) return;

            Vector3 fwd = transform.forward;
            Vector3 av = Body.angularVelocity;
            float rollRate = Vector3.Dot(av, fwd);

            // Cap only outward roll rate (moving further from upright); recovery runs freely.
            float limitAngleRad = 46f * Mathf.Deg2Rad;
            float guardT = Mathf.Clamp01(excess / Mathf.Max(0.05f, limitAngleRad - thresholdRad));
            float maxOutwardRate = Mathf.Lerp(1.6f, 0f, guardT);
            if (roll * rollRate > 0f && Mathf.Abs(rollRate) > maxOutwardRate)
            {
                float clamped = Mathf.Sign(rollRate) * maxOutwardRate;
                av += fwd * (clamped - rollRate);
                Body.angularVelocity = av;
            }

            float groundScale = GroundedWheels >= 1 ? 1f : 0.75f;
            float rightingAccel = -Mathf.Sign(roll) * (excess * TyreRollAssist + excess * excess * 110f) * groundScale;
            Body.AddTorque(fwd * rightingAccel, ForceMode.Acceleration);
        }

        void CheckFlipped(float dt)
        {
            if (OwnsUprighting)
            {
                _flipTimer = 0f;
            }
            else if (Vector3.Dot(transform.up, Vector3.up) < 0.15f && Body.linearVelocity.magnitude < 4f)
            {
                _flipTimer += dt;
                if (_flipTimer > 2.2f) Rescue("inverted");
            }
            else
            {
                _flipTimer = 0f;
            }

            if (transform.position.y < -25f) Rescue("fall");
        }

        // -------------------------------------------------------------------------------
        float SpeedMultiplier()
        {
            float m = _offRoadSpeed * Surface.TopSpeed * (UpgradeEffects.TopSpeed > 0f ? UpgradeEffects.TopSpeed : 1f);

            if (Patrol!=null) m*=PatrolPace;
            if (Vehicle == VehicleType.Plane) m = ApplyFlightSpeedMultiplier(m);
            if (BoostTimer > 0f) m *= BoostMultiplier;
            if (SlowTimer > 0f) m *= SlowMultiplier;
            if (GiantTimer > 0f) m *= 1.15f;
            if (MagnetDraft && MagnetTimer > 0) m *= 1.12f;
            if (DraftSeconds > 0) m *= 1.12f;
            if (Machine == MachineId.Snowmobile && Surface.Type == SurfaceType.Asphalt) m *= .92f;
            if (LandAirboat) m *= Mathf.Lerp(.9f,1f,WaterContact);
            else if (SkimmingLand) m *= .9f;
            return m;
        }

        /// <summary>True while at least one wheel is on grass, dirt or the outer ground.</summary>
        public bool IsOffRoad { get { return _offRoad; } }

        float PowerMultiplier()
        {
            float m = Surface.Power * (UpgradeEffects.Power > 0f ? UpgradeEffects.Power : 1f);   // loose ground robs drive before anything else
            if (BoostTimer > 0f) m *= 2.4f;
            if (DraftSeconds > 0) m *= 1.12f;
            if (SlowTimer > 0f) m *= 0.5f;
            if (_impactLeft > 0) m *= 1 - _driveLoss * ImpactLoad;
            return m;
        }

        /// <summary>
        /// How much a given vehicle cares about the surface underneath. Bikes are the most
        /// sensitive (two contact patches), boats and planes are not on it at all.
        /// </summary>
        float SurfaceGripBias()
        {
            switch (Vehicle)
            {
                case VehicleType.Bike: return BikeSurfaceGripBias();
                case VehicleType.Plane: return 1f;
                case VehicleType.Boat:
                case VehicleType.Speedboat: return 1f;
                default: return 1f;
            }
        }

        // -------------------------------------------------------------------------------
        public void SetSafePoint(Vector3 pos, Quaternion rot)
        {
            _respawnPos = pos;
            _respawnRot = rot;
        }

        /// <summary>
        /// Puts the vehicle somewhere else at once. The body must be told too: with only the transform moved,
        /// its smoothed motion carried the old place back in the next frame, and a rescue had no effect.
        /// </summary>
        void PlaceAt(Vector3 pos, Quaternion rot)
        {
            transform.SetPositionAndRotation(pos, rot);
            Body.position = pos;
            Body.rotation = rot;
            _wpHint = TrackRef != null ? TrackRef.NearestIndex(pos) : -1;   // boats and planes look for their lane near this
            if (Visual != null) Visual.ResetBodyMotion();   // a hydrofoil starts on its hull again
        }

        /// <summary>
        /// Stops the body and takes back the pushes of this physics step that are still waiting: they belong to
        /// the old place (a flipped car queues a strong turn) and would throw the vehicle about in the new one.
        /// </summary>
        void StopBody()
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.AddForce(-Body.GetAccumulatedForce(), ForceMode.Force);
            Body.AddTorque(-Body.GetAccumulatedTorque(), ForceMode.Force);
        }

        /// <summary>The waypoint this vehicle is at now (<see cref="RacerProgress.PlaceOn"/>).</summary>
        int PlaceOn(WaypointTrack road)
        {
            var progress = GetComponent<RacerProgress>();
            return progress != null ? progress.PlaceOn(road) : road.NearestIndex(transform.position);
        }

        public void RespawnAtLastSafePoint() => Rescue("manual");

        internal string LastRescueReason { get; private set; }

        internal void Rescue(string reason)
        {
            if (_respawnCooldown > 0f) return;
            LastRescueReason = reason;
            if (AutoShot.Active || Debug.isDebugBuild)
                Debug.Log($"RESCUE {reason} {Vehicle} at={transform.position} speed={SpeedKmh:F1} grounded={IsGrounded}");
            _respawnCooldown = 1.5f;
            StopBody();

            Vector3 position = _respawnPos;
            Quaternion rotation = _respawnRot;

            // Prefer a spot slightly up the racing line from where we are now. Dropping back onto a
            // fixed safe point can land the car straight back into whatever pinned it, which turns
            // the rescue into an endless loop.
            var manager = RaceManager.Instance;
            if (manager != null && manager.Track != null && manager.Track.Waypoints != null)
            {
                var track = manager.Track.Waypoints;
                int ahead = PlaceOn(track) + 3;
                position = track.Point(ahead);
                rotation = Quaternion.LookRotation(track.Forward(ahead), Vector3.up);
            }

            // Jitter sideways so two cars rescued from the same pile-up do not land on each other.
            Vector3 lateral = rotation * Vector3.right * Random.Range(-3f, 3f);
            PlaceAt(position + lateral + Vector3.up * 1.2f, rotation);
            _flipTimer = 0f;
            _carContactTimer = 0f;
            _steerDelta = 0f;
            _steerMemory = 0f;
            _flickTimer = 0f;
            _flickDir = 0f;
            for (int i = 0; i < 4; i++) _wheelSlipAlpha[i] = 0f;
            _slipDrifting = false;
            _tyreWasGrounded = true;
            _tyreAirTime = 0f;
            _tyreTouchdownTimer = 0f;
            _tyreAirStunt = false;
            _tyreWheelSpinBonus = 0f;
            _landImpact = 0f;
            _hitLocal = Vector3.zero;
            if (panels) panels.Restore();
            FrontCompression = 0f;
            RearCompression = 0f;
            _filmTime = _slideTime = _impactLeft = IcyUntil = 0;
            ResetVehicleState();
            if (panels) panels.Restore();
            if (OnRespawned != null) OnRespawned();
        }

        /// <summary>
        /// Makes sure the car is not spawned inside scenery. Generated tracks can put a mesh where
        /// a grid slot is, and a car that starts intersecting a collider is stuck for good — the
        /// solver pushes against it forever. Tries a few nearby spots and takes the first clear one.
        /// </summary>
        public void ResolveSpawnOverlap()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;

            if (IsClearAt(transform.position, box)) return;

            // Straight up first, then progressively wider nudges around the slot.
            Vector3[] offsets =
            {
                Vector3.up * 0.8f,
                Vector3.up * 1.6f,
                transform.right * 3f + Vector3.up * 0.5f,
                -transform.right * 3f + Vector3.up * 0.5f,
                -transform.forward * 4f + Vector3.up * 0.5f,
                transform.forward * 4f + Vector3.up * 0.5f,
                -transform.forward * 8f + Vector3.up * 1f
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 candidate = transform.position + offsets[i];
                if (!IsClearAt(candidate, box)) continue;
                PlaceAt(candidate, transform.rotation);
                SetSafePoint(candidate, transform.rotation);
                return;
            }

            // Nothing clear nearby — lift clear of whatever it is rather than stay wedged.
            PlaceAt(transform.position + Vector3.up * 2.5f, transform.rotation);
        }

        bool IsClearAt(Vector3 position, BoxCollider box)
        {
            Vector3 center = position + transform.rotation * Vector3.Scale(box.center, transform.lossyScale);
            Vector3 half = Vector3.Scale(box.size, transform.lossyScale) * 0.5f;

            var hits = Physics.OverlapBox(center, half, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                if (hits[i].transform == transform || hits[i].transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            StopBody();
            PlaceAt(pos, rot);
            _steerDelta = 0f;
            _steerMemory = 0f;
            _flickTimer = 0f;
            _flickDir = 0f;
            for (int i = 0; i < 4; i++) _wheelSlipAlpha[i] = 0f;
            _slipDrifting = false;
            _tyreWasGrounded = true;
            _tyreAirTime = 0f;
            _tyreTouchdownTimer = 0f;
            _tyreAirStunt = false;
            _tyreWheelSpinBonus = 0f;
            _landImpact = 0f;
            _hitLocal = Vector3.zero;
            FrontCompression = 0f;
            RearCompression = 0f;
            _filmTime = _slideTime = _impactLeft = IcyUntil = 0;
            ResetVehicleState();
        }

        void ResetVehicleState()
        {
            ResetFleet();
            if (Vehicle == VehicleType.Bike) ResetBikeState();
            else if (Vehicle.IsWater()) ResetWaterState();
            else if (Vehicle == VehicleType.Plane) ResetFlightState();
        }

        /// <summary>Consumes the drift charge as a short boost. Returns true if a boost fired.</summary>
        public bool ReleaseDriftBoost()
        {
            if (DriftCharge < 0.35f) return false;
            AddBoost(0.6f + DriftCharge * 0.9f);
            DriftCharge = 0f;
            return true;
        }

        public void AddBoost(float seconds)
        {
            BoostTimer = Mathf.Max(BoostTimer, seconds);
        }

        public void ApplyKnock(Vector3 direction, float force, bool spin = false)
        {
            if (ShieldActive) return;
            float knockScale = UpgradeEffects.Knock > 0f ? UpgradeEffects.Knock : 1f;
            float effForce = force * knockScale;
            direction.y = Mathf.Max(direction.y, 0.25f);
            Vector3 normDir = direction.normalized;
            Vector3 push = normDir * effForce;
            // A light vehicle is pushed further, not thrown higher: hits must not lift it over the walls.
            if (knockScale > 1f) push.y = normDir.y * force;
            Body.AddForce(push, ForceMode.VelocityChange);
            if (spin) SpinTimer = 1.1f;
            float strength = Mathf.Clamp01(effForce / 14f);
            RecordHitLocal(normDir, strength);
            Crumple(normDir,strength);
            if (OnCrash != null) OnCrash(strength);
        }

        public void ApplySlow(float seconds, float multiplier = 0.45f)
        {
            if (ShieldActive) return;
            SlowTimer = Mathf.Max(SlowTimer, seconds);
            SlowMultiplier = multiplier;
        }

        public void ApplyFreeze(float seconds)
        {
            if (ShieldActive) return;
            FreezeTimer = Mathf.Max(FreezeTimer, seconds);
        }

        public void ApplySpin(float seconds)
        {
            if (ShieldActive) return;
            if (SpinTimer <= 0f) _spinDirection = Random.value > 0.5f ? 1f : -1f;
            SpinTimer = Mathf.Max(SpinTimer, seconds);
        }

        /// <summary>Low-grip surface: the car slithers rather than spinning on the spot.</summary>
        public void ApplySlippery(float seconds)
        {
            SlipperyTimer = Mathf.Max(SlipperyTimer, seconds);
        }

        /// <summary>Absorbs one hit if a shield is up. Returns true when the hit was blocked.</summary>
        public bool ConsumeShield()
        {
            if (!ShieldActive) return false;
            ShieldTimer = 0f;
            if (OnShieldAbsorb != null) OnShieldAbsorb();
            return true;
        }

        void RecordHitLocal(Vector3 worldPushDir, float strength)
        {
            if (worldPushDir.sqrMagnitude < 1e-6f || strength <= 0f) return;
            Vector3 localHit = transform.InverseTransformDirection(worldPushDir.normalized) * Mathf.Clamp01(strength);
            if (localHit.sqrMagnitude >= _hitLocal.sqrMagnitude * 0.25f)
                _hitLocal = localHit;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (Machine == MachineId.MonsterTruck && collision.rigidbody)
                RollOver(collision.rigidbody.GetComponent<CarController>());
            // Water obstacles use their own buoyant response. If a late spawn
            // missed initial registration, its survey collider must not pin a hull.
            if (Vehicle.IsWater() && collision.collider.TryGetComponent<MovingObstacle>(out var floating)
                && floating.IsFloatingWaterObstacle)
            {
                if (collision.contactCount > 0) Physics.IgnoreCollision(collision.collider, collision.GetContact(0).thisCollider);
                return;
            }
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 6f && OnCrash != null) OnCrash(Mathf.Clamp01(impact / 22f));

            if (impact > 2f)
            {
                Vector3 pushDir;
                float hitSpeed;
                if (collision.contactCount > 0)
                {
                    pushDir = collision.GetContact(0).normal;
                    hitSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, pushDir));
                    if (hitSpeed>7 && Mathf.Abs(pushDir.y)<.78f)
                        Crumple(pushDir,Mathf.Clamp01(hitSpeed/20f),collision.GetContact(0).point);
                    if (IsPlayer && impact > 6 && Mathf.Abs(pushDir.y) < .78f)
                        PanelStrike(collision.GetContact(0), impact, hitSpeed);
                }
                else
                {
                    pushDir = collision.relativeVelocity / impact;
                    hitSpeed = impact;
                }
                float hitStrength = Mathf.Clamp01(hitSpeed / 18f);
                if (hitStrength > 0.05f)
                    RecordHitLocal(pushDir, hitStrength);
            }

            // Car-on-car contact throws sparks so a bump reads as a bump.
            var otherCar = collision.rigidbody != null ? collision.rigidbody.GetComponent<CarController>() : null;
            if (IsPlayer && otherCar!=null) otherCar.Patrol?.Contact(this,otherCar,collision);
            if (otherCar != null && impact > 3f && collision.contactCount > 0)
            {
                Vector3 hitPoint = collision.GetContact(0).point;
                if (LookSettings.Current == LookTier.Classic)
                    FX.Burst(hitPoint, new Color(1f, 0.85f, 0.35f), 14, 5f, 0.4f, 0.35f);
                else
                    FX.Crash(hitPoint, Mathf.Clamp01(impact / 18f), new Color(1f, 0.85f, 0.35f));
                AudioManager.Play(SfxId.Bump, transform.position, 0.5f);
            }

            HandleCarContact(collision);

            if (Vehicle == VehicleType.Bike) OnBikeCollision(collision);
            else if (Vehicle.IsWater()) OnWaterCollision(collision);
            else if (Vehicle == VehicleType.Plane) OnFlightCollision(collision);
        }

        void OnCollisionStay(Collision collision)
        {
            HandleCarContact(collision);
        }

        /// <summary>
        /// Keeps cars from welding themselves together. Two arcade cars leaning on each other have
        /// almost no relative speed, so the solver never separates them on its own — this relaxes
        /// the grip for a moment and nudges them apart sideways.
        /// </summary>
        void HandleCarContact(Collision collision)
        {
            if (collision.rigidbody == null) return;
            var other = collision.rigidbody.GetComponent<CarController>();
            if (other == null) return;

            _carContactTimer = 0.4f;

            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = transform.right;
            away.Normalize();

            // Only push while they are actually pressed together and going nowhere.
            float closing = Vector3.Dot(Body.linearVelocity - collision.rigidbody.linearVelocity, away);
            if (closing > 0.5f) return;

            float urgency = Mathf.Clamp01(1f - Body.linearVelocity.magnitude / 8f);
            Body.AddForce(away * (SeparationForce * urgency), ForceMode.Acceleration);
        }
    }
}
