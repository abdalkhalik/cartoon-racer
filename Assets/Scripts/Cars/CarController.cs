using UnityEngine;

namespace CartoonRacer
{
    /// <summary>One frame of driving intent. Filled in by the player or by the AI.</summary>
    [System.Serializable]
    public struct CarInput
    {
        public float Throttle;   // -1 (reverse/brake) .. 1 (accelerate)
        public float Steer;      // -1 (left) .. 1 (right)
        public bool Handbrake;   // drift
        public bool UsePower;    // fire the held power-up
        public bool Fire;        // tanks only: fire the main gun

        public void Clear()
        {
            Throttle = 0f;
            Steer = 0f;
            Handbrake = false;
            UsePower = false;
            Fire = false;
        }
    }

    /// <summary>
    /// Arcade car physics. Deliberately not a WheelCollider simulation: four raycast springs keep
    /// the car floating at ride height, forward force drives it, sideways velocity is scrubbed off
    /// to fake grip, and the handbrake lowers that grip to drift.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        [Header("Identity")]
        public string DisplayName = "Racer";
        public Color BodyColor = Color.red;
        public bool IsPlayer;
        public VehicleType Vehicle = VehicleType.Car;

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
        public float FlightClimbRate = 3.5f;
        public float FlightMaxClimb = 3.2f;

        [Header("Tyre model")]
        public float TyreMaxSteerDeg = 30f;
        public float TyreSteerFalloff = 14f;
        public float TyreSteerRate = 4f;
        public float TyreB = 12f;
        public float TyreC = 1.45f;
        public float TyreGripScale = 1.5f;
        public float TyreDriveFront = 0.35f;
        // Handbrake response is steep between 0.55 and 0.65, so change these in small steps.
        public float TyreHandbrakeGrip = 0.60f;
        public float TyreHandbrakeLock = 0.30f;
        public float TyreAngularDamping = 0.6f;
        public float TyreRollPitchDamping = 3.5f;
        public float TyreAntiRoll = 60f;
        public float TyreRollAssist = 14f;
        public float TyreLateralStability = 0.5f;

        /// <summary>Set at spawn; planes use it to stay near the course.</summary>
        public WaypointTrack TrackRef;
        int _wpHint = -1;
        public LayerMask GroundMask = ~0;

        // ---- runtime state -------------------------------------------------------------
        public CarInput Input;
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
        /// <summary>How far a plane is rolled into its turn, -1..1. Drives the visual bank.</summary>
        public float BankFraction { get { return _bankFraction; } }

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
        public Vector3 GroundNormal { get { return _groundNormal; } }
        public float AssistStrength { get { return IsPlayer ? PhysicsSettings.PlayerAssist : 1f; } }
        bool UseTyreModel { get { return Vehicle == VehicleType.Car && PhysicsSettings.UseTyreModel; } }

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
        float _flightOffset;
        float _climbRate;      // metres/sec of climb, with inertia
        float _airEnergy;      // -1 climbing hard .. +1 diving hard
        float _bankFraction;   // -1..1, how far the plane is rolled into its turn
        float _carContactTimer;
        float _minHoverDist = 99f;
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

        // Preallocated per-wheel contact buffers for the tyre model (0,1 = front, 2,3 = rear).
        readonly bool[] _wheelGrounded = new bool[4];
        readonly Vector3[] _wheelPoint = new Vector3[4];
        readonly Vector3[] _wheelNormal = new Vector3[4];
        readonly bool[] _wheelOffRoad = new bool[4];
        readonly float[] _wheelLoadN = new float[4];
        readonly float[] _wheelGrip = new float[4];
        readonly float[] _wheelCompression = new float[4];
        float _steerDelta;
        float _wheelbase = 2.64f;
        float _classicAngularDamping = 3.5f;
        bool _slipDrifting;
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
            if (Vehicle == VehicleType.Speedboat)
            {
                // Long narrow planing hull: weight on the transom so the bow lifts under power.
                _springPoints = new[]
                {
                    new Vector3(-0.55f, RideHeight,  1.95f),
                    new Vector3( 0.55f, RideHeight,  1.95f),
                    new Vector3(-0.58f, RideHeight, -1.75f),
                    new Vector3( 0.58f, RideHeight, -1.75f)
                };
                return;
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
                // Two-wheelers ride on a narrow diamond: front/rear carry the weight, small
                // side outriggers stop physics roll (the lean is done cosmetically in the visual).
                _springPoints = new[]
                {
                    new Vector3( 0.00f, RideHeight,  1.20f),
                    new Vector3( 0.00f, RideHeight, -1.10f),
                    new Vector3(-0.42f, RideHeight,  0.05f),
                    new Vector3( 0.42f, RideHeight,  0.05f)
                };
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
                    // Floats well above the course on soft springs; slidey, no downforce.
                    RideHeight = 4.6f;
                    SuspensionTravel = 2.6f;
                    SpringStrength = 55f;
                    SpringDamper = 9f;
                    DownForce = 0f;
                    Grip = 2.8f;
                    DriftGrip = 1.8f;
                    TurnSpeed = 72f;   // wide, committed arcs — a plane, not a car
                    TopSpeed = 32f;
                    EnginePower = 24f;
                    RollingDrag = 0.7f;
                    break;

                case VehicleType.Boat:
                    // Heavy in the water: winds up slowly, slides wide, leans into the swell.
                    RideHeight = 1.15f;
                    SuspensionTravel = 0.9f;
                    SpringStrength = 85f;
                    SpringDamper = 8f;
                    DownForce = 5f;
                    Grip = 2.6f;
                    DriftGrip = 1.4f;
                    TurnSpeed = 84f;
                    TopSpeed = 26f;
                    EnginePower = 18f;
                    RollingDrag = 2.4f;
                    break;

                case VehicleType.Bike:
                    // Motorbike: quick, twitchy, a touch slidey — rewards late braking.
                    RideHeight = 0.85f;
                    SuspensionTravel = 0.45f;
                    SpringStrength = 130f;
                    SpringDamper = 11f;
                    DownForce = 14f;
                    Grip = 9f;
                    DriftGrip = 2.4f;
                    TurnSpeed = 128f;
                    TopSpeed = 30f;
                    EnginePower = 26f;
                    RollingDrag = 1.4f;
                    break;

                case VehicleType.Speedboat:
                    // Planing race hull: the fastest thing on water. Rides high and light, carries
                    // huge speed down the straights, and washes wide unless you lift for the turn.
                    RideHeight = 1.05f;
                    SuspensionTravel = 0.8f;
                    SpringStrength = 105f;
                    SpringDamper = 7.5f;
                    DownForce = 7f;
                    Grip = 3.4f;
                    DriftGrip = 1.6f;
                    TurnSpeed = 96f;
                    TopSpeed = 38f;
                    EnginePower = 30f;
                    RollingDrag = 1.5f;
                    BrakePower = 17f;         // no brakes on water — you coast it off
                    ReversePower = 7f;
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

        void FixedUpdate()
        {
            Step(Time.fixedDeltaTime);
        }

        /// <summary>Advances vehicle physics by one fixed step. Exposed for headless editor audits.</summary>
        public void Step(float dt)
        {
            if (!_overlayChecked && IsPlayer)
            {
                _overlayChecked = true;
                if ((Application.isEditor || Debug.isDebugBuild) && GetComponent<TyreDebugOverlay>() == null)
                    gameObject.AddComponent<TyreDebugOverlay>();
            }

            float targetAngularDamping = UseTyreModel ? 0f : _classicAngularDamping;
            if (Body.angularDamping != targetAngularDamping)
                Body.angularDamping = targetAngularDamping;

            TickTimers(dt);

            Vector3 vel = Body.linearVelocity;
            ForwardSpeed = Vector3.Dot(vel, transform.forward);
            LateralSpeed = Vector3.Dot(vel, transform.right);

            ApplySuspension(dt);
            ApplyWeightTransfer(dt);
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
            if (Vehicle == VehicleType.Plane) ApplyFlightCentering();
            CheckFlipped(dt);

            _lastVelocity = Body.linearVelocity;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Visual != null)
            {
                float wheelSteer = UseTyreModel
                    ? Mathf.Clamp(_steerDelta / Mathf.Max(0.01f, TyreMaxSteerDeg * Mathf.Deg2Rad), -1f, 1f)
                    : (IsDrifting ? Input.Steer * 1.6f : Input.Steer);
                Visual.UpdateWheels(ForwardSpeed, wheelSteer, dt);
                _stretch = Mathf.Lerp(_stretch, Mathf.Clamp01(Input.Throttle) * SpeedFactor, 5f * dt);
                _landSquash = Mathf.Lerp(_landSquash, 0f, 6f * dt);
                Visual.ApplySquash(_stretch, _landSquash, dt);
                Visual.WobbleAntenna(SpeedFactor, dt);
                Visual.SetBrakeLights(Input.Throttle < -0.05f || Input.Handbrake);

                if (Vehicle == VehicleType.Plane)
                    // Bank follows the real roll state, so the wings match what the plane does.
                    Visual.ApplyBank(_bankFraction, Body.linearVelocity.y, 34f, dt);
                else if (Vehicle == VehicleType.Boat)
                    Visual.ApplyBank(Input.Steer, 0f, 12f, dt);
                else if (Vehicle == VehicleType.Bike)
                    Visual.ApplyBank(Input.Steer * SpeedFactor, 0f, 30f, dt);   // hangs off in corners
                else if (Vehicle == VehicleType.Speedboat)
                    Visual.ApplyBank(Input.Steer * SpeedFactor, 0f, 22f, dt);   // heels hard into the turn
                else
                    Visual.ApplyBank(Input.Steer * SpeedFactor, 0f, 8f, dt);    // cars lean a little too

                Visual.UpdateDriver(Input.Steer, SpeedFactor, dt);
            }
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
            _minHoverDist = 99f;

            // Boats ride a gentle swell; planes add the player's climb/dive offset.
            float targetRide = RideHeight;
            if (Vehicle == VehicleType.Boat)
                // Wallows at rest, lifts and settles as it gets up on the plane.
                targetRide += Mathf.Sin(Time.time * 1.6f + _bobPhase) * (0.30f - 0.16f * SpeedFactor)
                            + SpeedFactor * 0.18f;
            else if (Vehicle == VehicleType.Speedboat)
                // Barely bobs at rest; climbs onto the plane as the speed comes up.
                targetRide += Mathf.Sin(Time.time * 2.4f + _bobPhase) * 0.12f + SpeedFactor * 0.35f;
            else if (Vehicle == VehicleType.Plane)
                targetRide += _flightOffset;
            else if (Surface.Rumble > 0f)
                // Road texture: rock and gravel hammer the suspension, ice is glass.
                targetRide += Mathf.Sin(Time.time * Surface.RumbleRate + _bobPhase) *
                              Surface.Rumble * (0.35f + SpeedFactor);

            float maxDist = targetRide + SuspensionTravel;

            Vector3 normalSum = Vector3.zero;
            bool useTyre = UseTyreModel;

            for (int i = 0; i < _springPoints.Length; i++)
            {
                if (i < 4)
                {
                    _wheelGrounded[i] = false;
                    _wheelOffRoad[i] = false;
                    _wheelLoadN[i] = 0f;
                    _wheelGrip[i] = 1f;
                    _wheelCompression[i] = 0f;
                }

                Vector3 world = transform.TransformPoint(_springPoints[i]);
                RaycastHit hit;
                if (!Physics.Raycast(world, -transform.up, out hit, maxDist, GroundMask, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.rigidbody == Body) continue;

                grounded++;
                normalSum += hit.normal;
                if (Vehicle == VehicleType.Plane && hit.distance < _minHoverDist)
                    _minHoverDist = hit.distance;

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

                float compression = (targetRide - hit.distance) / targetRide;
                Vector3 pointVel = Body.GetPointVelocity(world);
                float upVel = Vector3.Dot(pointVel, transform.up);
                float force = (compression * SpringStrength) - (upVel * SpringDamper);
                if (force < 0f) force = 0f;
                Body.AddForceAtPosition(transform.up * force, world, ForceMode.Acceleration);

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
                    float offRoadGrip = offRoad != null ? offRoad.Grip : 1f;
                    _wheelGrip[i] = Surface.Grip * SurfaceGripBias() * offRoadGrip;
                }
            }

            if (useTyre) ApplyAntiRollBars();

            // Track the surface slope so drive forces follow hills instead of ploughing into them.
            _groundNormal = grounded > 0
                ? Vector3.Slerp(_groundNormal, normalSum.normalized, 8f * dt)
                : Vector3.Slerp(_groundNormal, Vector3.up, 2f * dt);

            GroundedWheels = grounded;
            bool wasGrounded = IsGrounded;
            IsGrounded = grounded > 0;
            if (grounded == 0) { _offRoad = false; _offRoadSpeed = 1f; _offRoadDrag = 0f; }

            if (!IsGrounded)
            {
                AirTime += dt;
            }
            else
            {
                if (!wasGrounded && AirTime > 0.25f)
                {
                    _landSquash = Mathf.Clamp01(AirTime * 0.9f);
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
            if (!_wheelGrounded[left] || !_wheelGrounded[right]) return;

            float antiRoll = (_wheelCompression[left] - _wheelCompression[right]) * TyreAntiRoll;
            if (Mathf.Abs(antiRoll) < 1e-5f) return;

            Vector3 up = transform.up;
            Vector3 leftWorld = transform.TransformPoint(_springPoints[left]);
            Vector3 rightWorld = transform.TransformPoint(_springPoints[right]);
            Body.AddForceAtPosition(up * antiRoll, leftWorld, ForceMode.Acceleration);
            Body.AddForceAtPosition(-up * antiRoll, rightWorld, ForceMode.Acceleration);
        }

        void ApplyDrive(float dt)
        {
            float throttle = ControlsEnabled && !Frozen ? Input.Throttle : 0f;

            // Planes cruise on their own; the throttle input steers altitude instead.
            if (Vehicle == VehicleType.Plane)
            {
                // Climb rate has inertia: the nose takes a moment to come up and a moment to
                // settle, instead of the altitude snapping to the button like a lift.
                float wantClimb = Mathf.Abs(throttle) > 0.05f ? throttle * FlightClimbRate : 0f;
                _climbRate = Mathf.MoveTowards(_climbRate, wantClimb, FlightClimbRate * 2.2f * dt);

                if (Mathf.Abs(wantClimb) < 0.001f)
                {
                    // Hands off: ease back to cruise height rather than holding the last altitude.
                    _climbRate = Mathf.MoveTowards(_climbRate, -_flightOffset * 1.4f, FlightClimbRate * 1.6f * dt);
                }

                // Max climb stays below the course walls — cresting them perched planes on the
                // wall's top edge, stuck until something knocked them off.
                _flightOffset = Mathf.Clamp(_flightOffset + _climbRate * dt, -1.6f, FlightMaxClimb);
                if ((_flightOffset <= -1.6f && _climbRate < 0f) ||
                    (_flightOffset >= FlightMaxClimb && _climbRate > 0f)) _climbRate = 0f;

                // Energy trade — the heart of flying: haul the nose up and you bleed airspeed,
                // push it down and you convert height back into speed.
                _airEnergy = Mathf.Clamp(-_climbRate / Mathf.Max(0.01f, FlightClimbRate), -1f, 1f);

                // DRIFT doubles as an air brake in the sky.
                throttle = ControlsEnabled && !Frozen ? (Input.Handbrake ? 0.25f : 0.9f) : 0f;
            }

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
                    Body.AddForce(Vector3.up * 7.5f, ForceMode.Acceleration);
            }
        }

        void ApplySteering(float dt)
        {
            bool canSteer = ControlsEnabled && !Frozen;
            float steer = canSteer ? Input.Steer : 0f;

            IsDrifting = canSteer && Input.Handbrake && IsGrounded &&
                         Mathf.Abs(ForwardSpeed) > 6f && Mathf.Abs(steer) > 0.15f;

            // Planes roll into a turn before the nose comes round, and roll back out of it.
            if (Vehicle == VehicleType.Plane)
                _bankFraction = Mathf.MoveTowards(_bankFraction, steer, 1.9f * dt);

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
                    // A plane does not yaw flat like a car: it rolls, and the roll drags the
                    // nose round. Bank builds and washes out gradually, so turns have to be
                    // committed to and flown out of — and a fast plane turns harder than a slow one.
                    authority = 0.55f + 0.65f * Mathf.Abs(_bankFraction) * (0.5f + 0.5f * SpeedFactor);
                    response = 2.4f;
                    break;
                case VehicleType.Boat:
                    // A rudder only bites when water is moving past it, and a boat's own prop
                    // wash supplies most of that — so steering goes vague the moment you coast.
                    authority = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 9f)
                                * (0.45f + 0.55f * Mathf.Clamp01(Input.Throttle));
                    response = 4.5f;
                    break;
                case VehicleType.Bike:
                    // Flickable: full lock arrives almost instantly once rolling.
                    authority = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 4f);
                    response = 14f;
                    break;
                case VehicleType.Speedboat:
                    // Needs water flowing past the rudder, but bites harder than the tug once it has it.
                    authority = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 12f);
                    response = 5.5f;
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

                av.y = Mathf.Lerp(av.y, targetYaw, response * dt);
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
            float grip = (IsDrifting ? DriftGrip * Surface.DriftEase : Grip * Surface.Grip)
                         * SurfaceGripBias();

            // Scrubbing sideways velocity is what makes the car feel like it has tyres — but it
            // also cancels the impulse that pushes two touching cars apart, which glued rivals
            // together mid-pack. While in contact with another car, let them slide free.
            if (_carContactTimer > 0f) grip = Mathf.Min(grip, 1.2f);
            if (SlipperyTimer > 0f) grip = Mathf.Min(grip, 3f);
            Vector3 local = transform.InverseTransformDirection(Body.linearVelocity);
            local.x = Mathf.Lerp(local.x, 0f, Mathf.Clamp01(grip * dt));

            // Hulls shove water sideways through a turn and pay for it in speed.
            if (Vehicle.IsWater())
            {
                float bite = Mathf.Abs(Input.Steer) * Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 8f);
                if (bite > 0.05f)
                    local.z = Mathf.MoveTowards(local.z, 0f, bite * 2.4f * dt);
            }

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
        /// Per-wheel tyre handling for cars when <see cref="PhysicsSettings.UseTyreModel"/> is on.
        /// Drive, braking and cornering all flow through the four contact patches and share a
        /// friction circle, so weight transfer, surfaces and throttle naturally create understeer,
        /// oversteer and drifts.
        /// </summary>
        void ApplyTyreForces(float dt)
        {
            bool canSteer = ControlsEnabled && !Frozen;
            float steer = canSteer ? Input.Steer : 0f;
            float throttle = canSteer ? Input.Throttle : 0f;
            bool handbrake = canSteer && Input.Handbrake;

            // Front wheel angle falls off with the square of speed so kinematic yaw rate
            // (v * tan(delta) / wheelbase) matches Classic across speeds instead of cornering
            // harder as speed climbs. Reverse works naturally from the slip angle sign.
            float maxSteerRad = TyreMaxSteerDeg * Mathf.Deg2Rad;
            float falloff = Mathf.Max(0.01f, TyreSteerFalloff);
            float speedRatio = Mathf.Abs(ForwardSpeed) / falloff;
            float targetDelta = steer * maxSteerRad / (1f + speedRatio * speedRatio);
            _steerDelta = Mathf.MoveTowards(_steerDelta, targetDelta, TyreSteerRate * dt);

            if (!IsGrounded)
            {
                SlipFrontDeg = 0f;
                SlipRearDeg = 0f;
                GripUseFront = 0f;
                GripUseRear = 0f;
                IsDrifting = false;
                _slipDrifting = false;

                // Keep today's playful air control while airborne.
                Vector3 airAv = Body.angularVelocity;
                airAv.y = Mathf.Lerp(airAv.y, steer * 1.4f, 2f * dt);
                airAv.x = Mathf.Lerp(airAv.x, 0f, 2f * dt);
                airAv.z = Mathf.Lerp(airAv.z, 0f, 2f * dt);
                Body.angularVelocity = airAv;
                return;
            }

            float speed = Body.linearVelocity.magnitude;
            float speedCap = TopSpeed * SpeedMultiplier();
            float mass = Body.mass;
            Vector3 com = Body.worldCenterOfMass;

            // Precompute axle share sums across grounded wheels so drive and brake forces
            // re-normalise cleanly when a wheel lifts over a curb or crest.
            float frontShare = Mathf.Clamp01(TyreDriveFront);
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
                // Frozen cars lose drive and clamp the brakes hard.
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
            float assist = Mathf.Clamp01(AssistStrength);

            float frontSlipSum = 0f;
            int frontCount = 0;
            float rearSlipSum = 0f;
            float rearAbsSlipSum = 0f;
            int rearCount = 0;
            float gripUseFront = 0f;
            float gripUseRear = 0f;
            float surfaceGripSum = 0f;

            for (int i = 0; i < 4; i++)
            {
                if (!_wheelGrounded[i]) continue;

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
                float alpha = TyreModel.SlipAngle(vx, vy, 2f);

                float mu = _wheelGrip[i] * TyreGripScale;
                if (SlipperyTimer > 0f) mu *= 0.35f;
                if (handbrake && !isFront) mu *= TyreHandbrakeGrip;

                // Cap lateral grip while touching another car so rivals still separate instead of welding.
                float muLat = _carContactTimer > 0f ? Mathf.Min(mu, 0.6f) : mu;
                float fy = -muLat * fz * TyreModel.Lateral(alpha, TyreB, TyreC);

                // A tyre must never push harder than it takes to stop its own sideways slide within
                // one physics step, or the slide overshoots and builds a wobble at low speed.
                if (groundedWheelCount > 0 && dt > 1e-6f)
                {
                    float cap = TyreLateralStability * (mass / groundedWheelCount) * Mathf.Abs(vy) / dt;
                    fy = Mathf.Clamp(fy, -cap, cap);
                }

                float maxForce = mu * fz;
                float fx = 0f;
                if (handbrake && !isFront)
                {
                    float vxDir = Mathf.Abs(vx) > 0.1f ? Mathf.Sign(vx) : vx / 0.1f;
                    fx = -vxDir * maxForce * TyreHandbrakeLock;
                }
                else if (totalBrakeForce > 0f && brakeWeightSum > 1e-4f)
                {
                    float share = (isFront ? 0.30f : 0.20f) / brakeWeightSum;
                    // Smooth sign ramp near standstill prevents brake chatter around zero speed.
                    float vxDir = Mathf.Abs(vx) > 0.1f ? Mathf.Sign(vx) : vx / 0.1f;
                    fx = -vxDir * totalBrakeForce * share;
                }
                else if (totalDriveForce != 0f && driveWeightSum > 1e-4f)
                {
                    float share = (isFront ? frontDriveHalf : rearDriveHalf) / driveWeightSum;
                    fx = totalDriveForce * share;

                    // Traction control reserves part of the friction circle for lateral grip only
                    // while cornering, so straight launches keep full traction while corners stay stable.
                    float available = Mathf.Sqrt(Mathf.Max(0f, maxForce * maxForce - fy * fy));
                    float corner = maxForce > 1e-4f ? Mathf.Clamp01(Mathf.Abs(fy) / maxForce * 3f) : 0f;
                    float driveLimit = available * (1f - 0.6f * assist * corner) + maxForce * 0.15f * (1f - assist);
                    fx = Mathf.Sign(fx) * Mathf.Min(Mathf.Abs(fx), driveLimit);
                }

                float usage = TyreModel.ClampFrictionCircle(ref fx, ref fy, maxForce);

                // Applying at ground level would roll the car over on the hover springs; raise
                // the application point to CoM height so lateral forces generate pure yaw.
                Vector3 force = wheelFwd * fx + wheelSide * fy;
                Vector3 applyPoint = point + transform.up * Vector3.Dot(com - point, transform.up);
                Body.AddForceAtPosition(force, applyPoint, ForceMode.Force);
                surfaceGripSum += _wheelGrip[i];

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

            SlipFrontDeg = frontCount > 0 ? (frontSlipSum / frontCount) * Mathf.Rad2Deg : 0f;
            SlipRearDeg = rearCount > 0 ? (rearSlipSum / rearCount) * Mathf.Rad2Deg : 0f;
            GripUseFront = gripUseFront;
            GripUseRear = gripUseRear;

            float rearAbsSlipRad = rearCount > 0 ? rearAbsSlipSum / rearCount : 0f;
            bool wasDrifting = IsDrifting;
            bool handbrakeDrift = canSteer && Input.Handbrake && IsGrounded &&
                                  Mathf.Abs(ForwardSpeed) > 6f && Mathf.Abs(steer) > 0.15f;
            if (!canSteer || !IsGrounded || speed < 6f)
            {
                _slipDrifting = false;
            }
            else if (_slipDrifting)
            {
                if (rearAbsSlipRad < 8f * Mathf.Deg2Rad)
                    _slipDrifting = false;
            }
            else if (speed > 8f && rearAbsSlipRad > 12f * Mathf.Deg2Rad)
            {
                _slipDrifting = true;
            }
            bool slipDrift = _slipDrifting;
            IsDrifting = handbrakeDrift || slipDrift;

            if (IsDrifting)
            {
                DriftCharge = Mathf.Clamp01(DriftCharge + DriftChargeRate * dt);
                if (OnDriftSparks != null) OnDriftSparks();
            }
            else if (IsPlayer && wasDrifting && !Input.Handbrake)
            {
                // Natural tyre slides (without holding handbrake) also pay out when straightening up.
                ReleaseDriftBoost();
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
            else if (speed > 5f)
            {
                // Stability assist calms runaway spins while still leaving room for slides.
                if (assist > 0f)
                {
                    int groundedCount = frontCount + rearCount;
                    float avgSurfaceGrip = groundedCount > 0 ? surfaceGripSum / groundedCount : 1f;
                    float excessGain = 10f / Mathf.Max(0.35f, avgSurfaceGrip);

                    float beta = Mathf.Atan2(LateralSpeed, Mathf.Max(Mathf.Abs(ForwardSpeed), 1f));
                    float wRef = ForwardSpeed * Mathf.Tan(_steerDelta) / _wheelbase;
                    float yawRate = Vector3.Dot(Body.angularVelocity, transform.up);
                    float betaLimit = IsDrifting ? 0.35f : 0.30f;
                    float excessBeta = Mathf.Max(0f, Mathf.Abs(beta) - betaLimit);
                    float yawAccel = -assist * (yawRate - wRef) * (2.5f + excessGain * excessBeta);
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
                case VehicleType.Plane: strength = 7f; break;
                case VehicleType.Bike: strength = 9f; break;
                case VehicleType.Speedboat: strength = 4f; break;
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
        /// slides while roll and pitch keep Classic's damping against kerb and contact impulses.
        /// </summary>
        void ApplyTyreAngularDamping()
        {
            Vector3 av = Body.angularVelocity;
            Vector3 up = transform.up;
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;

            Body.AddTorque(-up * (Vector3.Dot(av, up) * TyreAngularDamping), ForceMode.Acceleration);
            Body.AddTorque(-fwd * (Vector3.Dot(av, fwd) * TyreRollPitchDamping), ForceMode.Acceleration);
            Body.AddTorque(-right * (Vector3.Dot(av, right) * TyreRollPitchDamping), ForceMode.Acceleration);
        }

        /// <summary>
        /// Arcade roll stabiliser for the tyre model: when at least two wheels are on the ground
        /// and roll exceeds 18 degrees, adds a righting torque and clamps roll rate so kerbs, bumps
        /// and rival taps tilt the car without rolling it over. Airborne cars keep today's air levelling.
        /// </summary>
        void ApplyTyreRollStabiliser()
        {
            if (GroundedWheels < 2) return;

            float assist = Mathf.Clamp01(AssistStrength);
            if (assist <= 0f) return;

            float upDot = Vector3.Dot(transform.up, Vector3.up);
            float rightDot = Vector3.Dot(transform.right, Vector3.up);
            if (upDot * upDot + rightDot * rightDot <= 1e-6f) return;

            float thresholdRad = 18f * Mathf.Deg2Rad;
            float roll = Mathf.Atan2(rightDot, upDot);
            float excess = Mathf.Abs(roll) - thresholdRad;
            if (excess <= 0f) return;

            Vector3 fwd = transform.forward;

            // Cap roll rate around the forward axis so kerb/contact spikes cannot throw the car over.
            const float maxRollRate = 2.0f;
            Vector3 av = Body.angularVelocity;
            float rollRate = Vector3.Dot(av, fwd);
            float clampedRollRate = Mathf.Clamp(rollRate, -maxRollRate, maxRollRate);
            float targetRollRate = Mathf.Lerp(rollRate, clampedRollRate, assist);
            if (targetRollRate != rollRate)
            {
                av += fwd * (targetRollRate - rollRate);
                Body.angularVelocity = av;
            }

            float rightingAccel = -Mathf.Sign(roll) * excess * TyreRollAssist * assist;
            Body.AddTorque(fwd * rightingAccel, ForceMode.Acceleration);
        }

        /// <summary>
        /// A gentle crosswind that leans drifting planes back toward the flight lane — they were
        /// wandering far outside the course, and hard walls alone feel bad in the air.
        /// </summary>
        void ApplyFlightCentering()
        {
            if (TrackRef == null || TrackRef.Count == 0) return;

            _wpHint = TrackRef.NearestIndex(transform.position, _wpHint, 16);
            Vector3 c = TrackRef.Point(_wpHint);
            Vector3 right = TrackRef.Right(_wpHint);
            float lateral = Vector3.Dot(transform.position - c, right);
            float edge = TrackRef.Width * 0.5f - 1.5f;

            float excess = Mathf.Abs(lateral) - edge;
            if (excess <= 0f) return;

            Body.AddForce(-right * Mathf.Sign(lateral) * Mathf.Min(excess + 1f, 6f) * 3.5f,
                ForceMode.Acceleration);
        }

        void CheckFlipped(float dt)
        {
            if (Vector3.Dot(transform.up, Vector3.up) < 0.15f && Body.linearVelocity.magnitude < 4f)
            {
                _flipTimer += dt;
                if (_flipTimer > 2.2f) RespawnAtLastSafePoint();
            }
            else
            {
                _flipTimer = 0f;
            }

            if (transform.position.y < -25f) RespawnAtLastSafePoint();
        }

        // -------------------------------------------------------------------------------
        float SpeedMultiplier()
        {
            float m = _offRoadSpeed * Surface.TopSpeed;

            // Diving buys speed, climbing spends it (see the energy trade in ApplyDrive).
            if (Vehicle == VehicleType.Plane) m *= 1f + _airEnergy * 0.22f;

            // A plane dragging along the ground is not flying — skimming the floor costs speed,
            // so climbing back up is always the right move.
            if (Vehicle == VehicleType.Plane && _minHoverDist < 2.1f) m *= 0.55f;
            if (BoostTimer > 0f) m *= BoostMultiplier;
            if (SlowTimer > 0f) m *= SlowMultiplier;
            if (GiantTimer > 0f) m *= 1.15f;
            return m;
        }

        /// <summary>True while at least one wheel is on grass, dirt or the outer ground.</summary>
        public bool IsOffRoad { get { return _offRoad; } }

        float PowerMultiplier()
        {
            float m = Surface.Power;   // loose ground robs drive before anything else
            if (BoostTimer > 0f) m *= 2.4f;
            if (SlowTimer > 0f) m *= 0.5f;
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
                case VehicleType.Bike: return 0.88f;      // loses grip soonest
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

        public void RespawnAtLastSafePoint()
        {
            if (_respawnCooldown > 0f) return;
            _respawnCooldown = 1.5f;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;

            Vector3 position = _respawnPos;
            Quaternion rotation = _respawnRot;

            // Prefer a spot slightly up the racing line from where we are now. Dropping back onto a
            // fixed safe point can land the car straight back into whatever pinned it, which turns
            // the rescue into an endless loop.
            var manager = RaceManager.Instance;
            if (manager != null && manager.Track != null && manager.Track.Waypoints != null)
            {
                var track = manager.Track.Waypoints;
                int ahead = track.NearestIndex(transform.position) + 3;
                position = track.Point(ahead);
                rotation = Quaternion.LookRotation(track.Forward(ahead), Vector3.up);
            }

            // Jitter sideways so two cars rescued from the same pile-up do not land on each other.
            Vector3 lateral = rotation * Vector3.right * Random.Range(-3f, 3f);
            transform.SetPositionAndRotation(position + lateral + Vector3.up * 1.2f, rotation);
            _flipTimer = 0f;
            _carContactTimer = 0f;
            _steerDelta = 0f;
            _slipDrifting = false;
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
                transform.position = candidate;
                SetSafePoint(candidate, transform.rotation);
                return;
            }

            // Nothing clear nearby — lift clear of whatever it is rather than stay wedged.
            transform.position += Vector3.up * 2.5f;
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
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(pos, rot);
            _steerDelta = 0f;
            _slipDrifting = false;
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
            direction.y = Mathf.Max(direction.y, 0.25f);
            Body.AddForce(direction.normalized * force, ForceMode.VelocityChange);
            if (spin) SpinTimer = 1.1f;
            if (OnCrash != null) OnCrash(Mathf.Clamp01(force / 14f));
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

        void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 6f && OnCrash != null) OnCrash(Mathf.Clamp01(impact / 22f));

            // Car-on-car contact throws sparks so a bump reads as a bump.
            var otherCar = collision.rigidbody != null ? collision.rigidbody.GetComponent<CarController>() : null;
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
