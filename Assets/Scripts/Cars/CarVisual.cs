using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Holds the references the controller needs to animate the car body: spinning wheels,
    /// steering front wheels, squash-and-stretch root, brake lights and so on.
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        public Transform Root;                 // squash-and-stretch target
        public Transform[] Wheels = new Transform[0];
        public Transform[] FrontWheels = new Transform[0];
        public Transform Spoiler;
        public Transform Antenna;
        public Transform Propeller;
        public MeshRenderer[] BodyRenderers = new MeshRenderer[0];
        public MeshRenderer[] TailLights = new MeshRenderer[0];
        public Vector3 BaseScale = Vector3.one;
        public float PaintSmoothness = 0.45f;
        public float PaintMetallic = 0f;

        // Crafted machine rendering & articulation (used when built via MachineKit).
        public bool CraftedBody;
        public MachineInstance CraftedMachine;
        public string CraftedMachineName;
        public bool CraftedHi;
        public bool CraftedFine; // the finest model, not the lighter one of a race at Medium
        public Color CurrentPaintColor = Color.white;
        public MeshRenderer[] CraftedGlassRenderers = new MeshRenderer[0];
        public MeshRenderer[] CraftedGlowBrakeRenderers = new MeshRenderer[0];
        public bool CraftedWheels;
        public float CraftedWheelRadius = 0.62f;
        public float[] CraftedWheelRadii;
        public float CraftedFrontSteerMaxDeg = 28f;
        public int[] WheelSpringIndices;
        public float WheelSuspensionTravel = 0.14f;
        public Transform SteerFork;
        public Vector3 SteerAxis = new Vector3(0f, 0.8867f, -0.4623f);
        public float SteerMaxDeg = 26f;
        public float SteerMinDeg = 5f;
        public float SteerWalkSpeed = 2f;
        public float ForkCompressionTravel = 0.10f;
        public Transform RearSwing;
        public float SwingCompressionMaxDeg = 7f;
        public float SteerSmoothRate = 12f;
        public float SuspensionCompressRate = 22f;
        public float SuspensionReboundRate = 9f;
        public float CraftedBrakeGlowOff = 1.5f;
        public float CraftedBrakeGlowOn = 5.5f;

        // Crafted tilted steering wheels, outboard motor, aero surfaces & tank barrel recoil.
        public bool CraftedSteeringWheel;
        public Vector3 SteeringWheelAxis = Vector3.forward;
        public float SteeringWheelMaxDeg = 110f;
        public Transform OutboardMotor;
        public float OutboardMaxYawDeg = 28f;
        public GameObject PropBlurDisc;
        public MeshRenderer[] PropSolidRenderers = new MeshRenderer[0];
        public float PropDiscSwapSpeed = 14f;
        public Transform AileronLeft;
        public Transform AileronRight;
        public float AileronMaxDeg = 18f;
        public Transform Rudder;
        public float RudderMaxDeg = 24f;
        public Transform Elevator;
        public float ElevatorMaxDeg = 20f;
        public Transform ControlStick;
        public float StickRollMaxDeg = 16f;
        public float StickPitchMaxDeg = 14f;
        public Transform RecoilBarrel;
        public float BarrelRecoilDist = 0.28f;
        public float BarrelRecoilReturnRate = 7f;

        // Which vehicle this is, and where its sparks come out. Smoke and flames leave the pipes that BoostLook lists;
        // ExhaustAt is only for vehicles without one there. The places are mirrored to the left, unless there is only one.
        public MachineId Machine;
        public bool HasExhaust = true;        // electric cars have none
        public bool OnePipe;
        public Vector3 ExhaustAt = new Vector3(0.48f, 0.58f, -2.3f);
        public Vector3 SparkAt = new Vector3(0.92f, 0.2f, -1.34f);

        /// <summary>Modern vehicles carry smoke and sparks on the body that leans and rises, the others on the upright frame.</summary>
        public Transform EffectFrame { get { return Root != null && Machines.Info(Machine).IsModern ? Root : transform; } }
        public Transform LandingGear;         // the jet's wheels: out on the ground, away in the air
        public bool Foils;                    // hydrofoil: the hull rises out of the water at speed

        // The character at the controls. Kept out of BodyRenderers on purpose: repainting or
        // ghosting the vehicle must never recolour the driver's face.
        public Transform Driver;
        public Transform DriverHead;
        public Transform[] DriverArms = new Transform[0];
        public RiderRig Rider;
        public Transform SteeringWheel;
        public Transform Turret;      // tanks: swivels onto the target
        public Transform Barrel;      // tanks: muzzle transform, used as the shell spawn

        static readonly int PropGlowStrength = Shader.PropertyToID("_GlowStrength");
        static MaterialPropertyBlock _brakeMpb;
        static Material _blobShadowMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _brakeMpb = null;
            _blobShadowMat = null;
            HullLidMeshes.Clear();
            _hullLidMat = null;
        }

        Transform _blobShadow;
        Vector3 _blobShadowBaseScale = Vector3.one;

        CarController _controller;
        bool _controllerChecked;
        int _awakeFrame = -1;
        bool _craftedRestCached;
        Vector3 _forkRestPos;
        Quaternion _forkRestRot = Quaternion.identity;
        Quaternion _swingRestRot = Quaternion.identity;
        Quaternion _outboardRestRot = Quaternion.identity;
        Quaternion _ailLRestRot = Quaternion.identity;
        Quaternion _ailRRestRot = Quaternion.identity;
        Quaternion _rudderRestRot = Quaternion.identity;
        Quaternion _elevatorRestRot = Quaternion.identity;
        Quaternion _stickRestRot = Quaternion.identity;
        Vector3 _barrelRestPos;
        Quaternion _barrelRestRot = Quaternion.identity;
        float _frontComp;
        float _rearComp;
        float _barrelRecoil;
        float _barrelPitchDeg;
        float _aeroBank;
        float _aeroPitch;
        bool _propDiscActive;
        bool _propDiscInit;
        bool _brakeStateInit;
        bool _brakeOn;

        // Per-wheel rest pose, suspension smoothing & multi-radius spin buffers (allocated once).
        bool _wheelCachesReady;
        Vector3[] _wheelRestPos;
        Vector3[] _wheelRestCarPos;
        float[] _wheelComp;
        float[] _wheelVertOffset;
        float[] _wheelSpins;
        float[] _wheelYawDeg;
        bool[] _wheelIsFront;
        bool[] _wheelIsGrounded;
        bool[] _wheelWasGrounded;
        float[] _wheelRemainders;
        float[] _wheelFloorRemainders;
        float _wheelbaseMidZ;

        // Real-look sprung body motion & wheel brake-lock state (allocated lazily only when RealLook.Active).
        const float AirWheelDroopM = 0.09f;
        const float AckermannInnerBoost = 1.15f;
        const float HardBrakeLockThresholdMs2 = 9.0f;
        const float HardBrakeSpinRatio = 0.35f;
        const float MaxSteerAtBumpLimitDeg = 20.0f;
        const float SteerLimitTopM = 0.045f;
        BodyMotion _bodyMotion;
        bool _bodyMotionApplied;
        bool _rootRestCached;
        Vector3 _rootRestPos;
        Quaternion _rootRestRot = Quaternion.identity;
        float _frontBrakeLock;
        float _rearBrakeLock;

        // Base vs active upgrade renderer tracking so UpgradeParts.Apply can replace parts cleanly.
        MeshRenderer[] _baseBodyRenderers;
        MeshRenderer[] _baseGlassRenderers;
        GameObject[] _upgradeRoots;
        bool _isGhosted;
        Color _ghostColor = Color.white;

        Quaternion _headBase = Quaternion.identity;
        Quaternion[] _armBase;
        Quaternion _wheelBase = Quaternion.identity;
        bool _driverBaseCached;
        float _driverSteer;

        float _wheelSpin;
        float _steerAngle;
        float _antennaPhase;

        void Awake()
        {
            _awakeFrame = Time.frameCount;
            if (Root == null) Root = transform;
            BaseScale = Root.localScale;
            CacheRootRestPose();
        }

        void CacheRootRestPose()
        {
            if (_rootRestCached || Root == null) return;
            _rootRestPos = Root.localPosition;
            _rootRestRot = Root.localRotation;
            _rootRestCached = true;
        }

        bool IsRealCar()
        {
            if (!RealLook.Active) return false;
            EnsureController();
            return _controller != null && _controller.Vehicle == VehicleType.Car;
        }

        /// <summary>Resets sprung body motion state (e.g. after teleport or respawn).</summary>
        internal void Jolt(Vector3 normal, float force) => _bodyMotion?.Strike(normal, force);

        public void ResetBodyMotion()
        {
            if (_bodyMotion != null) _bodyMotion.Reset();
            _foilRise01 = 0f;
            _floatLift = 0f;
            _frontBrakeLock = 0f;
            _rearBrakeLock = 0f;
            if (_wheelVertOffset != null)
            {
                for (int i = 0; i < _wheelVertOffset.Length; i++)
                {
                    _wheelVertOffset[i] = 0f;
                    if (_wheelIsGrounded != null && i < _wheelIsGrounded.Length) _wheelIsGrounded[i] = false;
                    if (_wheelWasGrounded != null && i < _wheelWasGrounded.Length) _wheelWasGrounded[i] = false;
                    if (_wheelRemainders != null && i < _wheelRemainders.Length) _wheelRemainders[i] = 0f;
                    if (_wheelFloorRemainders != null && i < _wheelFloorRemainders.Length) _wheelFloorRemainders[i] = 0f;
                }
            }
            if (Root != null)
            {
                // The lean of a bike, boat or plane and the lift of a hull belong to the place before.
                if (_rootRestCached) Root.localPosition = _rootRestPos;
                if (_bodyMotionApplied && _rootRestCached) Root.localRotation = _rootRestRot;
                else if (_bankRoll != 0f || _bankPitch != 0f) Root.localRotation = Quaternion.identity;
            }
            _bodyMotionApplied = false;
            _bankRoll = 0f;
            _bankPitch = 0f;
        }

        float _bankRoll;
        float _bankPitch;

        /// <summary>Leans the body into turns — planes bank hard, boats heel gently.</summary>
        public void ApplyBank(float steer, float verticalVel, float rollDegrees, float dt)
        {
            if (Root == null) return;

            if (IsRealCar())
            {
                CacheRootRestPose();
                if (!_wheelCachesReady || _wheelRestCarPos == null || _wheelRestCarPos.Length != (Wheels != null ? Wheels.Length : 0))
                    CacheWheelBuffers();

                if (_bodyMotion == null) _bodyMotion = new BodyMotion();
                bool onPaving = _controller.IsGrounded && !_controller.IsOffRoad;
                _bodyMotion.Step(
                    dt,
                    _controller.AccelLocal,
                    _controller.WheelCompression,
                    _controller.IsGrounded,
                    _controller.LandImpact,
                    _controller.HitLocal,
                    _controller.SpeedFactor,
                    onPaving);

                // Measure upward arch remainders against the base sprung pose and lift the body
                // at those corners with a fast bump-stop spring so tyres neither cut the wings
                // nor sink into the road.
                Vector3 pivot = BodyPivot();
                Quaternion baseRot = Quaternion.Euler(_bodyMotion.BasePitchDeg, 0f, _bodyMotion.BaseRollDeg);
                Vector3 baseUp = baseRot * Vector3.up;
                float invBaseUpY = 1f / Mathf.Max(0.25f, baseUp.y);
                int wheelCount = Wheels != null ? Wheels.Length : 0;

                for (int i = 0; i < wheelCount; i++)
                {
                    if (Wheels[i] == null || !_wheelIsGrounded[i])
                    {
                        _wheelRemainders[i] = 0f;
                        continue;
                    }
                    float desiredCarY = _wheelRestCarPos[i].y + _wheelVertOffset[i];
                    float rawRelUp = MeasureWheelRelUp(i, desiredCarY, pivot, baseRot, baseUp, _bodyMotion.BaseHeave);
                    float clampedRelUp = BodyMotion.SoftClamp(
                        rawRelUp,
                        -BodyMotion.MaxWheelDownRelM,
                        BodyMotion.MaxWheelUpRelM,
                        BodyMotion.WheelSoftClampZoneM);
                    _wheelRemainders[i] = rawRelUp > clampedRelUp ? (rawRelUp - clampedRelUp) * invBaseUpY : 0f;
                }

                float bumpTargetHeave, bumpTargetPitchDeg, bumpTargetRollDeg;
                SolveBumpStopTargets(
                    _wheelRemainders,
                    0f,
                    0f,
                    out bumpTargetHeave,
                    out bumpTargetPitchDeg,
                    out bumpTargetRollDeg);

                _bodyMotion.StepBumpStop(dt, bumpTargetHeave, bumpTargetPitchDeg, bumpTargetRollDeg);

                // If a sudden bump/landing still pushes any grounded wheel above its arch limit
                // before the fast spring finishes rising, engage the bump-stop floor so the tyre
                // bottom stays within 0.01 m of the road while grounded.
                Quaternion bodyRot = Quaternion.Euler(_bodyMotion.PitchDeg, 0f, _bodyMotion.RollDeg);
                Vector3 bodyUp = bodyRot * Vector3.up;
                float invBodyUpY = 1f / Mathf.Max(0.25f, bodyUp.y);
                bool needFloor = false;

                for (int i = 0; i < wheelCount; i++)
                {
                    if (Wheels[i] == null || !_wheelIsGrounded[i])
                    {
                        _wheelFloorRemainders[i] = 0f;
                        continue;
                    }
                    float desiredCarY = _wheelRestCarPos[i].y + _wheelVertOffset[i];
                    float rawRelUp = MeasureWheelRelUp(i, desiredCarY, pivot, bodyRot, bodyUp, _bodyMotion.Heave);
                    float over = rawRelUp - BodyMotion.MaxWheelUpRelM;
                    if (over > 0.0005f)
                    {
                        _wheelFloorRemainders[i] = over * invBodyUpY;
                        needFloor = true;
                    }
                    else
                    {
                        _wheelFloorRemainders[i] = 0f;
                    }
                }

                if (needFloor)
                {
                    float addHeave, addPitchDeg, addRollDeg;
                    SolveBumpStopTargets(
                        _wheelFloorRemainders,
                        _bodyMotion.BumpPitchDeg,
                        _bodyMotion.BumpRollDeg,
                        out addHeave,
                        out addPitchDeg,
                        out addRollDeg);
                    _bodyMotion.EnforceBumpStopFloor(addHeave, addPitchDeg, addRollDeg);

                    bodyRot = Quaternion.Euler(_bodyMotion.PitchDeg, 0f, _bodyMotion.RollDeg);
                    bodyUp = bodyRot * Vector3.up;

                    float maxResidual = 0f;
                    for (int i = 0; i < wheelCount; i++)
                    {
                        if (Wheels[i] == null || !_wheelIsGrounded[i]) continue;
                        float desiredCarY = _wheelRestCarPos[i].y + _wheelVertOffset[i];
                        float rawRelUp = MeasureWheelRelUp(i, desiredCarY, pivot, bodyRot, bodyUp, _bodyMotion.Heave);
                        float over = rawRelUp - BodyMotion.MaxWheelUpRelM;
                        if (over > maxResidual) maxResidual = over;
                    }
                    if (maxResidual > 0.0005f)
                    {
                        _bodyMotion.EnforceBumpStopFloor(maxResidual / Mathf.Max(0.25f, bodyUp.y), 0f, 0f);
                        bodyRot = Quaternion.Euler(_bodyMotion.PitchDeg, 0f, _bodyMotion.RollDeg);
                    }
                }

                Root.localRotation = bodyRot * _rootRestRot;
                Root.localPosition = pivot + bodyRot * (_rootRestPos - pivot) + new Vector3(0f, _bodyMotion.Heave, 0f);
                _bodyMotionApplied = true;

                // Keep all wheel nodes counter-transformed under the sprung body on the same frame.
                ApplyRealWheelTransforms();
                return;
            }

            if (_bodyMotionApplied)
            {
                if (_rootRestCached) Root.localPosition = _rootRestPos;
                _bodyMotionApplied = false;
            }

            _bankRoll = Mathf.Lerp(_bankRoll, -steer * rollDegrees, 5f * dt);
            _bankPitch = Mathf.Lerp(_bankPitch, Mathf.Clamp(-verticalVel * 3f, -12f, 12f), 4f * dt);
            Root.localRotation = Quaternion.Euler(_bankPitch, 0f, _bankRoll);

            EnsureController();
            if (_controller != null && _controller.Vehicle.IsWater()) KeepAfloat(dt);
        }

        // ---- Boats: the picture always floats --------------------------------------------------------------
        // In steep waves the hull of the physics dips so deep that the sea showed inside the open boat and over its
        // stern (also in 1.3). The picture alone is lifted until its rim is clear of the water, and an invisible lid
        // hides what water is left inside the hull. Body, colliders and camera stay where they are.

        // Rim of the hulls in metres, right side; the left side is the mirror image.
        static readonly Vector3[] RiverboatRim =
        {
            new Vector3(0.92f, 1.03f, -2.20f), new Vector3(1.02f, 1.07f, -0.60f),
            new Vector3(0.83f, 1.20f, 1.00f), new Vector3(0.36f, 1.39f, 2.20f)
        };
        static readonly Vector3[] SpeedboatRim =
        {
            new Vector3(0.86f, 0.97f, -2.20f), new Vector3(0.88f, 1.01f, -0.60f),
            new Vector3(0.74f, 1.13f, 1.00f), new Vector3(0.22f, 1.29f, 2.60f)
        };

        // Lid of the open riverboat from stern to bow: half width, height, length position.
        static readonly Vector3[] RiverboatLid =
        {
            new Vector3(0.86f, 1.01f, -2.16f), new Vector3(0.94f, 1.03f, -1.40f), new Vector3(0.97f, 1.05f, -0.60f),
            new Vector3(0.92f, 1.10f, 0.20f), new Vector3(0.90f, 1.14f, 0.60f), new Vector3(0.78f, 1.18f, 1.00f),
            new Vector3(0.67f, 1.24f, 1.40f), new Vector3(0.48f, 1.31f, 1.80f), new Vector3(0.29f, 1.37f, 2.20f),
            new Vector3(0.05f, 1.40f, 2.38f)
        };

        // The round coracle: a basket of 1.08 m radius, its edge 0.92 m high.
        static readonly Vector3[] CoracleRim =
        {
            new Vector3(0.62f, 0.90f, -0.80f), new Vector3(1.02f, 0.90f, 0f), new Vector3(0.62f, 0.90f, 0.80f)
        };
        static readonly Vector3[] CoracleLid = RoundLid(1.02f, 0.86f);

        // The swamp airboat: a flat hull with its deck at 0.66 m. The rim is set 0.2 m above it, so that the sea may come
        // within 0.1 m of the deck: with the whole RimClearance the boat hovers 0.2 m over the water.
        static readonly Vector3[] AirboatRim =
        {
            new Vector3(1.02f, 0.86f, -2.00f), new Vector3(1.04f, 0.86f, -0.20f),
            new Vector3(0.98f, 0.86f, 1.60f), new Vector3(0.80f, 0.86f, 2.35f)
        };
        static readonly Vector3[] AirboatLid =
        {
            new Vector3(1.00f, 0.62f, -2.05f), new Vector3(1.03f, 0.62f, 0.00f), new Vector3(1.00f, 0.62f, 1.40f),
            new Vector3(0.94f, 0.62f, 1.90f), new Vector3(0.76f, 0.62f, 2.40f)
        };

        static Vector3[] RoundLid(float radius, float height)
        {
            var edge = new Vector3[13];
            for (int i = 0; i < edge.Length; i++)
            {
                float a = Mathf.PI * i / (edge.Length - 1);
                edge[i] = new Vector3(radius * Mathf.Sin(a), height, -radius * Mathf.Cos(a));
            }
            return edge;
        }

        /// <summary>
        /// The lid that keeps the sea out of an open boat, from stern to bow (half width, height, length position).
        /// It must lie inside the hull: where it sticks out, the water behind it is missing.
        /// </summary>
        public static Vector3[] LidOf(MachineId boat)
        {
            return boat == MachineId.Quffa ? CoracleLid : boat == MachineId.Airboat ? AirboatLid : RiverboatLid;
        }

        static Vector3[] OpenBoatRim(MachineId boat)
        {
            return boat == MachineId.Quffa ? CoracleRim : boat == MachineId.Airboat ? AirboatRim : RiverboatRim;
        }

        // Edge of the hydrofoil's flat deck.
        static readonly Vector3[] HydrofoilRim =
        {
            new Vector3(0.56f, 0.90f, -2.18f), new Vector3(0.76f, 0.90f, -0.50f),
            new Vector3(0.53f, 0.90f, 1.14f), new Vector3(0.25f, 0.90f, 2.05f)
        };

        const float RimClearance = 0.30f;       // m: the water stays this far below the rim
        const float FoilRise = 0.45f;           // m: the hydrofoil flies this high at full lift
        const float FoilRiseFrom = 6f;          // m/s
        const float FoilRiseFull = 16f;         // m/s
        const float FoilRiseTime = 0.5f;        // s
        float _foilRise01;

        /// <summary>0 = the hydrofoil swims on its hull, 1 = it flies on its wings.</summary>
        public float FoilRise01 { get { return Foils ? _foilRise01 : 0f; } }

        /// <summary>How far the hull stands above its usual place, for cameras that look at the driver.</summary>
        public float FoilLift { get { return FoilRise01 * FoilRise * (Root != null ? Root.lossyScale.y : 1f); } }

        float StepFoils(float speed, float dt)
        {
            float want = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FoilRiseFrom, FoilRiseFull, speed));
            _foilRise01 = Mathf.Lerp(_foilRise01, want, 1f - Mathf.Exp(-dt / FoilRiseTime));
            return FoilLift;
        }

        const float MaxFloatLift = 0.90f;       // m
        static readonly Dictionary<Vector3[], Mesh> HullLidMeshes = new Dictionary<Vector3[], Mesh>();
        static Material _hullLidMat;
        MeshRenderer _hullLid;
        float _floatLift;

        void KeepAfloat(float dt)
        {
            CacheRootRestPose();
            Root.localPosition = _rootRestPos;

            bool openBoat = _controller.Vehicle == VehicleType.Boat && !Foils;
            if (openBoat && _hullLid == null) AddHullLid();

            float need = 0f;
            if (WaterSurface.HasTrackField && Root.up.y > 0.35f)
            {
                Vector3[] rim = Foils ? HydrofoilRim : openBoat ? OpenBoatRim(_controller.Machine) : SpeedboatRim;
                float clear = RimClearance * Root.lossyScale.y;
                float time = WaterSurface.Now;
                for (int i = 0; i < rim.Length; i++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 p = Root.TransformPoint(new Vector3(rim[i].x * side, rim[i].y, rim[i].z));
                        float over = WaterSurface.BaseHeight(p.x, p.z) + WaterSurface.Height(p.x, p.z, time) + clear - p.y;
                        if (over > need) need = over;
                    }
                }
                need = Mathf.Min(need, MaxFloatLift);
            }

            // Quick up, slow down, so that the boat rides the wave instead of twitching.
            _floatLift = Mathf.Lerp(_floatLift, need, 1f - Mathf.Exp(-(need > _floatLift ? 16f : 4f) * dt));
            float wings = Foils ? StepFoils(Root.up.y > 0.35f ? _controller.ForwardSpeed : 0f, dt) : 0f;   // not upside down
            float lift = Mathf.Max(_floatLift, wings);
            if (lift > 0.001f) Root.position += Vector3.up * lift;
        }

        /// <summary>Lid that only writes depth: drawn after the boat and before the sea, it hides the water inside the hull.</summary>
        void AddHullLid()
        {
            Vector3[] lid = LidOf(_controller.Machine);
            Mesh mesh;
            if (!HullLidMeshes.TryGetValue(lid, out mesh) || mesh == null)
                HullLidMeshes[lid] = mesh = LidMesh(lid);
            if (_hullLidMat == null)
            {
                _hullLidMat = new Material(MatFactory.Crafted(Color.white)) { name = "CR_HullLid" };
                _hullLidMat.SetFloat("_SrcBlend", (float)BlendMode.Zero);
                _hullLidMat.SetFloat("_DstBlend", (float)BlendMode.One);
                _hullLidMat.SetFloat("_ZWrite", 1f);
                _hullLidMat.renderQueue = (int)RenderQueue.Geometry + 10;
                _hullLidMat.SetShaderPassEnabled("ShadowCaster", false);
                _hullLidMat.SetShaderPassEnabled("DepthOnly", false);
                _hullLidMat.SetShaderPassEnabled("DepthNormals", false);
            }

            var go = Build.Empty("HullLid", Root);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            _hullLid = go.AddComponent<MeshRenderer>();
            _hullLid.sharedMaterial = _hullLidMat;
            _hullLid.shadowCastingMode = ShadowCastingMode.Off;
            _hullLid.receiveShadows = false;
            _hullLid.lightProbeUsage = LightProbeUsage.Off;
            _hullLid.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _hullLid.enabled = !_isGhosted;
        }

        static Mesh LidMesh(Vector3[] lid)
        {
            int n = lid.Length;
            var verts = new Vector3[n * 2];
            var tris = new int[(n - 1) * 6];
            for (int i = 0; i < n; i++)
            {
                verts[i * 2] = new Vector3(-lid[i].x, lid[i].y, lid[i].z);
                verts[i * 2 + 1] = lid[i];
                if (i == n - 1) break;
                int t = i * 6, a = i * 2;
                tris[t] = a; tris[t + 1] = a + 2; tris[t + 2] = a + 3;
                tris[t + 3] = a; tris[t + 4] = a + 3; tris[t + 5] = a + 1;
            }
            var mesh = new Mesh { name = "HullLid", vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Snapshots rest transforms of crafted suspension, steering, aero and turret nodes.</summary>
        public void CacheCraftedRestPose()
        {
            if (SteerFork != null)
            {
                _forkRestPos = SteerFork.localPosition;
                _forkRestRot = SteerFork.localRotation;
            }
            if (RearSwing != null)
                _swingRestRot = RearSwing.localRotation;
            if (OutboardMotor != null)
                _outboardRestRot = OutboardMotor.localRotation;
            if (AileronLeft != null)
                _ailLRestRot = AileronLeft.localRotation;
            if (AileronRight != null)
                _ailRRestRot = AileronRight.localRotation;
            if (Rudder != null)
                _rudderRestRot = Rudder.localRotation;
            if (Elevator != null)
                _elevatorRestRot = Elevator.localRotation;
            if (ControlStick != null)
                _stickRestRot = ControlStick.localRotation;
            if (RecoilBarrel != null)
            {
                _barrelRestPos = RecoilBarrel.localPosition;
                _barrelRestRot = RecoilBarrel.localRotation;
            }
            CacheWheelBuffers();
            _craftedRestCached = true;
        }

        void CacheWheelBuffers()
        {
            CacheRootRestPose();
            int count = Wheels != null ? Wheels.Length : 0;
            _wheelRestPos = new Vector3[count];
            _wheelRestCarPos = new Vector3[count];
            _wheelComp = new float[count];
            _wheelVertOffset = new float[count];
            _wheelSpins = new float[count];
            _wheelYawDeg = new float[count];
            _wheelIsFront = new bool[count];
            _wheelIsGrounded = new bool[count];
            _wheelWasGrounded = new bool[count];
            _wheelRemainders = new float[count];
            _wheelFloorRemainders = new float[count];

            Transform carSpace = Root != null && Root.parent != null ? Root.parent : Root;
            float zSum = 0f;
            int zCount = 0;

            for (int i = 0; i < count; i++)
            {
                Transform w = Wheels[i];
                _wheelRestPos[i] = w != null ? w.localPosition : Vector3.zero;
                _wheelRestCarPos[i] = (w != null && carSpace != null)
                    ? carSpace.InverseTransformPoint(w.position)
                    : _wheelRestPos[i];
                _wheelIsFront[i] = w != null && FrontWheels != null && System.Array.IndexOf(FrontWheels, w) >= 0;
                if (w != null)
                {
                    zSum += _wheelRestCarPos[i].z;
                    zCount++;
                }
            }
            _wheelbaseMidZ = zCount > 0 ? zSum / zCount : 0f;
            _wheelCachesReady = true;
        }

        void EnsureController()
        {
            if (_controller != null) return;
            if (_controllerChecked) return;
            _controller = GetComponentInParent<CarController>();
            if (_controller != null || Time.frameCount != _awakeFrame)
                _controllerChecked = true;
        }

        /// <summary>Records the base crafted renderer arrays so upgrades can be swapped cleanly.</summary>
        public void SetCraftedBaseRenderers(MeshRenderer[] body, MeshRenderer[] glass,
                                            MeshRenderer[] tailLights, MeshRenderer[] glowBrakes)
        {
            _baseBodyRenderers = body ?? System.Array.Empty<MeshRenderer>();
            _baseGlassRenderers = glass ?? System.Array.Empty<MeshRenderer>();
            BodyRenderers = _baseBodyRenderers;
            CraftedGlassRenderers = _baseGlassRenderers;
            TailLights = tailLights ?? System.Array.Empty<MeshRenderer>();
            CraftedGlowBrakeRenderers = glowBrakes ?? System.Array.Empty<MeshRenderer>();
        }

        /// <summary>Replaces any mounted crafted upgrade objects and merges their renderers.</summary>
        public void SetUpgradeParts(GameObject[] roots, MeshRenderer[] opaqueRenderers,
                                    MeshRenderer[] glassRenderers)
        {
            if (_upgradeRoots != null)
            {
                for (int i = 0; i < _upgradeRoots.Length; i++)
                    if (_upgradeRoots[i] != null) Build.SafeDestroy(_upgradeRoots[i]);
            }
            _upgradeRoots = roots;

            if (_baseBodyRenderers == null)
                _baseBodyRenderers = BodyRenderers ?? System.Array.Empty<MeshRenderer>();
            if (_baseGlassRenderers == null)
                _baseGlassRenderers = CraftedGlassRenderers ?? System.Array.Empty<MeshRenderer>();

            BodyRenderers = CombineRenderers(_baseBodyRenderers, opaqueRenderers);
            CraftedGlassRenderers = CombineRenderers(_baseGlassRenderers, glassRenderers);

            if (_isGhosted)
                SetGhosted(true, _ghostColor);
        }

        /// <summary>Removes all mounted crafted upgrade parts and restores base renderer arrays.</summary>
        public void ClearUpgradeParts()
        {
            SetUpgradeParts(null, null, null);
        }

        static MeshRenderer[] CombineRenderers(MeshRenderer[] a, MeshRenderer[] b)
        {
            int lenA = a != null ? a.Length : 0;
            int lenB = b != null ? b.Length : 0;
            if (lenB == 0) return a ?? System.Array.Empty<MeshRenderer>();
            if (lenA == 0) return b;
            var merged = new MeshRenderer[lenA + lenB];
            System.Array.Copy(a, 0, merged, 0, lenA);
            System.Array.Copy(b, 0, merged, lenA, lenB);
            return merged;
        }

        /// <summary>Wheels of the jet: shown in the garage and on the podium, folded away in the air.</summary>
        public void ShowLandingGear(bool on)
        {
            if (LandingGear != null) LandingGear.gameObject.SetActive(on);
        }

        /// <summary>Kicks the crafted tank barrel backwards along its bore on firing.</summary>
        public void TriggerBarrelRecoil()
        {
            if (RecoilBarrel == null) return;
            if (!_craftedRestCached) CacheCraftedRestPose();
            _barrelRecoil = 1f;
            ApplyBarrelTransform();
        }

        /// <summary>Smoothly pitches the crafted tank barrel (positive degrees elevates muzzle).</summary>
        public void SetBarrelPitch(float pitchDeg, float dt)
        {
            if (RecoilBarrel == null) return;
            if (!_craftedRestCached) CacheCraftedRestPose();
            float clamped = Mathf.Clamp(pitchDeg, -8f, 14f);
            float safeDt = dt > 0f ? Mathf.Min(dt, 0.1f) : 0f;
            _barrelPitchDeg = safeDt > 0f
                ? Mathf.MoveTowards(_barrelPitchDeg, clamped, 45f * safeDt)
                : clamped;
            ApplyBarrelTransform();
        }

        void ApplyBarrelTransform()
        {
            if (RecoilBarrel == null) return;
            // Negative X rotation tilts +Z barrel upward toward +Y.
            Quaternion rot = _barrelRestRot * Quaternion.Euler(-_barrelPitchDeg, 0f, 0f);
            RecoilBarrel.localRotation = rot;
            Vector3 recoilBack = rot * Vector3.back;
            RecoilBarrel.localPosition = _barrelRestPos + recoilBack * (_barrelRecoil * BarrelRecoilDist);
        }

        /// <summary>Spins the wheels by ground speed and turns the front pair by the steer input.</summary>
        public void UpdateWheels(float forwardSpeed, float steer, float dt)
        {
            float safeDt = dt > 0f ? Mathf.Min(dt, 0.1f) : 0f;

            if (Propeller != null)
            {
                Propeller.Rotate(0f, 0f, safeDt * (700f + Mathf.Abs(forwardSpeed) * 90f), Space.Self);
                UpdatePropBlurDisc(forwardSpeed);
            }

            // The ghost of a hydrofoil has no controller; its wings lift by its own speed.
            if (Foils && Root != null)
            {
                EnsureController();
                if (_controller == null)
                {
                    CacheRootRestPose();
                    Root.localPosition = _rootRestPos;
                    Root.position += Vector3.up * StepFoils(forwardSpeed, safeDt);
                }
            }

            if (RecoilBarrel != null && _barrelRecoil > 0f)
            {
                if (!_craftedRestCached) CacheCraftedRestPose();
                if (safeDt > 0f)
                {
                    _barrelRecoil = Mathf.Lerp(_barrelRecoil, 0f, 1f - Mathf.Exp(-BarrelRecoilReturnRate * safeDt));
                    if (_barrelRecoil < 0.001f) _barrelRecoil = 0f;
                }
                ApplyBarrelTransform();
            }

            if (CraftedWheels)
            {
                UpdateCraftedWheels(forwardSpeed, steer, safeDt);
                return;
            }

            if (IsRealCar())
            {
                if (!_wheelCachesReady || _wheelRestCarPos == null || _wheelRestCarPos.Length != Wheels.Length)
                    CacheWheelBuffers();

                _steerAngle = Mathf.Lerp(_steerAngle, steer * 26f, 12f * safeDt);
                float frontSpinScale, rearSpinScale;
                ComputeRealBrakeLockScales(forwardSpeed, safeDt, out frontSpinScale, out rearSpinScale);
                UpdateRealPerWheelSuspension(safeDt);

                for (int i = 0; i < Wheels.Length; i++)
                {
                    if (Wheels[i] == null) continue;
                    bool isFront = _wheelIsFront[i];
                    float spinScale = isFront ? frontSpinScale : rearSpinScale;
                    _wheelSpins[i] += forwardSpeed * spinScale * 1.6f * Mathf.Rad2Deg * safeDt / 60f;
                    _wheelYawDeg[i] = isFront ? ApplyAckermann(_steerAngle, _wheelRestCarPos[i].x) : 0f;
                }
                ApplyRealWheelTransforms();
                return;
            }

            _wheelSpin += forwardSpeed * 1.6f * Mathf.Rad2Deg * safeDt / 60f;
            _steerAngle = Mathf.Lerp(_steerAngle, steer * 26f, 12f * safeDt);

            if (WheelSpringIndices != null && WheelSpringIndices.Length > 0)
                UpdatePerWheelSuspension(safeDt);

            for (int i = 0; i < Wheels.Length; i++)
            {
                var w = Wheels[i];
                if (w == null) continue;
                bool isFront = _wheelCachesReady && i < _wheelIsFront.Length
                    ? _wheelIsFront[i]
                    : System.Array.IndexOf(FrontWheels, w) >= 0;
                float yaw = isFront ? _steerAngle : 0f;
                w.localRotation = Quaternion.Euler(0f, yaw, 90f) * Quaternion.Euler(0f, _wheelSpin, 0f);
            }
        }

        void UpdatePropBlurDisc(float forwardSpeed)
        {
            if (PropBlurDisc == null) return;
            float absSpeed = Mathf.Abs(forwardSpeed);
            bool wantDisc = _propDiscInit
                ? (_propDiscActive ? absSpeed > (PropDiscSwapSpeed - 2f) : absSpeed >= PropDiscSwapSpeed)
                : absSpeed >= PropDiscSwapSpeed;

            if (!_propDiscInit || wantDisc != _propDiscActive)
            {
                _propDiscInit = true;
                _propDiscActive = wantDisc;
                PropBlurDisc.SetActive(wantDisc);
                if (PropSolidRenderers != null)
                {
                    for (int i = 0; i < PropSolidRenderers.Length; i++)
                        if (PropSolidRenderers[i] != null)
                            PropSolidRenderers[i].enabled = !wantDisc;
                }
            }
        }

        void UpdatePerWheelSuspension(float safeDt)
        {
            if (Wheels == null || Wheels.Length == 0 || WheelSpringIndices == null || WheelSpringIndices.Length == 0)
                return;

            EnsureController();
            if (!_wheelCachesReady || _wheelRestPos == null || _wheelRestPos.Length != Wheels.Length)
                CacheWheelBuffers();

            float[] comps = _controller != null ? _controller.WheelCompression : null;
            int count = Mathf.Min(Wheels.Length, WheelSpringIndices.Length);

            for (int i = 0; i < count; i++)
            {
                Transform w = Wheels[i];
                if (w == null) continue;

                int springIdx = WheelSpringIndices[i];
                float target = (comps != null && springIdx >= 0 && springIdx < comps.Length)
                    ? Mathf.Clamp01(comps[springIdx])
                    : 0f;

                if (safeDt > 0f)
                {
                    float rate = target > _wheelComp[i] ? SuspensionCompressRate : SuspensionReboundRate;
                    _wheelComp[i] = Mathf.Lerp(_wheelComp[i], target, 1f - Mathf.Exp(-rate * safeDt));
                }
                else
                {
                    _wheelComp[i] = target;
                }

                Vector3 rest = _wheelRestPos[i];
                w.localPosition = new Vector3(rest.x, rest.y + _wheelComp[i] * WheelSuspensionTravel, rest.z);
            }
        }

        void UpdateCraftedWheels(float forwardSpeed, float steer, float safeDt)
        {
            EnsureController();
            if (!_craftedRestCached)
                CacheCraftedRestPose();
            else if (!_wheelCachesReady || _wheelRestPos == null || _wheelRestPos.Length != Wheels.Length)
                CacheWheelBuffers();

            bool steerFrontNodes = SteerFork == null && FrontWheels != null && FrontWheels.Length > 0;
            if (steerFrontNodes)
            {
                float targetFrontYaw = Mathf.Clamp(steer, -1f, 1f) * CraftedFrontSteerMaxDeg;
                _steerAngle = safeDt > 0f
                    ? Mathf.Lerp(_steerAngle, targetFrontYaw, 1f - Mathf.Exp(-SteerSmoothRate * safeDt))
                    : targetFrontYaw;
            }

            float defaultRadius = Mathf.Max(0.05f, CraftedWheelRadius);
            bool hasPerWheelRadii = CraftedWheelRadii != null && CraftedWheelRadii.Length > 0;

            if (IsRealCar())
            {
                float frontSpinScale, rearSpinScale;
                ComputeRealBrakeLockScales(forwardSpeed, safeDt, out frontSpinScale, out rearSpinScale);

                for (int i = 0; i < Wheels.Length; i++)
                {
                    if (Wheels[i] == null) continue;
                    float r = (hasPerWheelRadii && i < CraftedWheelRadii.Length)
                        ? Mathf.Max(0.05f, CraftedWheelRadii[i])
                        : defaultRadius;
                    bool isFront = _wheelIsFront[i];
                    float spinScale = isFront ? frontSpinScale : rearSpinScale;
                    _wheelSpins[i] = Mathf.Repeat(_wheelSpins[i] + (forwardSpeed * spinScale / r) * Mathf.Rad2Deg * safeDt, 360f);
                    _wheelYawDeg[i] = (steerFrontNodes && isFront)
                        ? ApplyAckermann(_steerAngle, _wheelRestCarPos[i].x)
                        : 0f;
                }

                UpdateRealPerWheelSuspension(safeDt);
                ApplyRealWheelTransforms();
                return;
            }

            // Crafted wheels spin about local X only (positive X rolls top forward along +Z).
            if (!hasPerWheelRadii)
                _wheelSpin = Mathf.Repeat(_wheelSpin + (forwardSpeed / defaultRadius) * Mathf.Rad2Deg * safeDt, 360f);

            for (int i = 0; i < Wheels.Length; i++)
            {
                Transform w = Wheels[i];
                if (w == null) continue;

                float spin;
                if (hasPerWheelRadii)
                {
                    float r = i < CraftedWheelRadii.Length ? Mathf.Max(0.05f, CraftedWheelRadii[i]) : defaultRadius;
                    _wheelSpins[i] = Mathf.Repeat(_wheelSpins[i] + (forwardSpeed / r) * Mathf.Rad2Deg * safeDt, 360f);
                    spin = _wheelSpins[i];
                }
                else
                {
                    spin = _wheelSpin;
                }

                if (steerFrontNodes && _wheelIsFront[i])
                    w.localRotation = Quaternion.Euler(0f, _steerAngle, 0f) * Quaternion.Euler(spin, 0f, 0f);
                else
                    w.localRotation = Quaternion.Euler(spin, 0f, 0f);
            }

            // Per-wheel independent suspension (cars / buggy).
            if (WheelSpringIndices != null && WheelSpringIndices.Length > 0)
                UpdatePerWheelSuspension(safeDt);

            // Fork + swingarm suspension & steering (motorbikes).
            if (SteerFork != null || RearSwing != null)
            {
                float targetFront = _controller != null ? Mathf.Clamp01(_controller.FrontCompression) : 0f;
                float targetRear = _controller != null ? Mathf.Clamp01(_controller.RearCompression) : 0f;

                if (safeDt > 0f)
                {
                    float frontRate = targetFront > _frontComp ? SuspensionCompressRate : SuspensionReboundRate;
                    float rearRate = targetRear > _rearComp ? SuspensionCompressRate : SuspensionReboundRate;
                    _frontComp = Mathf.Lerp(_frontComp, targetFront, 1f - Mathf.Exp(-frontRate * safeDt));
                    _rearComp = Mathf.Lerp(_rearComp, targetRear, 1f - Mathf.Exp(-rearRate * safeDt));
                }
                else
                {
                    _frontComp = targetFront;
                    _rearComp = targetRear;
                }

                if (SteerFork != null)
                {
                    Vector3 axis = SteerAxis.sqrMagnitude > 1e-6f
                        ? SteerAxis.normalized
                        : new Vector3(0f, 0.8867f, -0.4623f).normalized;
                    float topSpeed = _controller != null ? Mathf.Max(SteerWalkSpeed + 1f, _controller.TopSpeed) : 30f;
                    float speedT = Mathf.InverseLerp(SteerWalkSpeed, topSpeed, Mathf.Abs(forwardSpeed));
                    float maxDeg = Mathf.Lerp(SteerMaxDeg, SteerMinDeg, speedT);
                    float targetSteer = Mathf.Clamp(steer, -1f, 1f) * maxDeg;
                    _steerAngle = safeDt > 0f
                        ? Mathf.Lerp(_steerAngle, targetSteer, 1f - Mathf.Exp(-SteerSmoothRate * safeDt))
                        : targetSteer;

                    SteerFork.localRotation = _forkRestRot * Quaternion.AngleAxis(_steerAngle, axis);
                    SteerFork.localPosition = _forkRestPos + axis * (_frontComp * ForkCompressionTravel);
                }

                if (RearSwing != null)
                {
                    // Positive X rotation pitches -Z rear wheel upward on compression.
                    RearSwing.localRotation = _swingRestRot * Quaternion.Euler(_rearComp * SwingCompressionMaxDeg, 0f, 0f);
                }
            }
        }

        static float ApplyAckermann(float steerDeg, float wheelLocalX)
        {
            bool isInner = (steerDeg > 0f && wheelLocalX > 0f) || (steerDeg < 0f && wheelLocalX < 0f);
            return isInner ? steerDeg * AckermannInnerBoost : steerDeg;
        }

        void ComputeRealBrakeLockScales(float forwardSpeed, float safeDt, out float frontSpinScale, out float rearSpinScale)
        {
            float targetFrontLock = 0f;
            float targetRearLock = 0f;
            if (_controller != null && _controller.IsGrounded && forwardSpeed > 0.5f)
            {
                bool braking = _controller.Input.Throttle < -0.05f || _controller.Input.Handbrake;
                float brakeDecel = braking ? Mathf.Max(0f, -_controller.AccelLocal.z) : 0f;
                if (brakeDecel > HardBrakeLockThresholdMs2)
                {
                    targetFrontLock = 1f;
                    targetRearLock = _controller.Input.Handbrake ? 1f : 0.5f;
                }
                else if (_controller.Input.Handbrake)
                {
                    targetRearLock = 1f;
                }
            }

            if (safeDt > 0f)
            {
                float blend = 1f - Mathf.Exp(-24f * safeDt);
                _frontBrakeLock = Mathf.Lerp(_frontBrakeLock, targetFrontLock, blend);
                _rearBrakeLock = Mathf.Lerp(_rearBrakeLock, targetRearLock, blend);
            }
            else
            {
                _frontBrakeLock = targetFrontLock;
                _rearBrakeLock = targetRearLock;
            }

            frontSpinScale = Mathf.Lerp(1f, HardBrakeSpinRatio, _frontBrakeLock);
            rearSpinScale = Mathf.Lerp(1f, HardBrakeSpinRatio, _rearBrakeLock);
        }

        float GetWheelRadius(int index)
        {
            if (CraftedWheels)
            {
                if (CraftedWheelRadii != null && index >= 0 && index < CraftedWheelRadii.Length)
                    return Mathf.Max(0.05f, CraftedWheelRadii[index]);
                return Mathf.Max(0.05f, CraftedWheelRadius);
            }
            if (_wheelRestCarPos != null && index >= 0 && index < _wheelRestCarPos.Length && _wheelRestCarPos[index].y > 0.05f)
                return _wheelRestCarPos[index].y;
            return CarVisualBuilder.WheelRadius;
        }

        Vector3 BodyPivot()
        {
            return new Vector3(0f, BodyMotion.RollCentreHeight, _wheelbaseMidZ);
        }

        float MeasureWheelRelUp(int wheelIndex, float desiredCarY, Vector3 pivot, Quaternion bodyRot, Vector3 bodyUp, float heave)
        {
            Vector3 restCarPos = _wheelRestCarPos[wheelIndex];
            Vector3 bodyCornerPos = pivot + bodyRot * (restCarPos - pivot);
            bodyCornerPos.y += heave;

            Vector3 desiredPos = restCarPos;
            desiredPos.y = desiredCarY;
            return Vector3.Dot(desiredPos - bodyCornerPos, bodyUp);
        }

        void SolveBumpStopTargets(
            float[] remainders,
            float existingPitchDeg,
            float existingRollDeg,
            out float targetHeave,
            out float targetPitchDeg,
            out float targetRollDeg)
        {
            int count = Wheels != null ? Wheels.Length : 0;
            float sumR = 0f;
            float sumRZ = 0f;
            float sumRX = 0f;
            float sumZ2 = 0f;
            float sumX2 = 0f;
            int validCount = 0;

            for (int i = 0; i < count; i++)
            {
                if (Wheels[i] == null) continue;
                float r = remainders[i];
                float x = _wheelRestCarPos[i].x;
                float dz = _wheelRestCarPos[i].z - _wheelbaseMidZ;

                sumR += r;
                sumRZ += -dz * r; // +pitch lifts rear (dz < 0)
                sumRX += x * r;   // +roll lifts right (x > 0)
                sumZ2 += dz * dz;
                sumX2 += x * x;
                validCount++;
            }

            if (validCount == 0 || sumR <= 1e-6f)
            {
                targetHeave = 0f;
                targetPitchDeg = 0f;
                targetRollDeg = 0f;
                return;
            }

            float h = sumR / validCount;
            float pitchRad = sumZ2 > 1e-4f ? (sumRZ / sumZ2) : 0f;
            float rollRad = sumX2 > 1e-4f ? (sumRX / sumX2) : 0f;

            float minPitchRad = (-BodyMotion.MaxBumpLiftPitchDeg - existingPitchDeg) * Mathf.Deg2Rad;
            float maxPitchRad = (BodyMotion.MaxBumpLiftPitchDeg - existingPitchDeg) * Mathf.Deg2Rad;
            float minRollRad = (-BodyMotion.MaxBumpLiftRollDeg - existingRollDeg) * Mathf.Deg2Rad;
            float maxRollRad = (BodyMotion.MaxBumpLiftRollDeg - existingRollDeg) * Mathf.Deg2Rad;
            pitchRad = Mathf.Clamp(pitchRad, minPitchRad, maxPitchRad);
            rollRad = Mathf.Clamp(rollRad, minRollRad, maxRollRad);

            // Guarantee every wheel corner receives at least its needed lift (and no corner dips
            // below zero due to diagonal twist or tilt limits).
            float maxDeficit = 0f;
            for (int i = 0; i < count; i++)
            {
                if (Wheels[i] == null) continue;
                float x = _wheelRestCarPos[i].x;
                float dz = _wheelRestCarPos[i].z - _wheelbaseMidZ;
                float achieved = h - dz * pitchRad + x * rollRad;
                float deficit = remainders[i] - achieved;
                if (deficit > maxDeficit) maxDeficit = deficit;
            }

            targetHeave = Mathf.Max(0f, h + maxDeficit);
            targetPitchDeg = pitchRad * Mathf.Rad2Deg;
            targetRollDeg = rollRad * Mathf.Rad2Deg;
        }

        void UpdateRealPerWheelSuspension(float safeDt)
        {
            if (Wheels == null || Wheels.Length == 0 || !_wheelCachesReady) return;
            EnsureController();

            float[] comps = _controller != null ? _controller.WheelCompression : null;
            bool[] groundedArr = _controller != null ? _controller.WheelGrounded : null;
            Vector3[] points = _controller != null ? _controller.WheelPoint : null;
            Vector3[] normals = _controller != null ? _controller.WheelNormal : null;
            bool anyGrounded = _controller != null && _controller.IsGrounded;
            bool hasSpringMap = WheelSpringIndices != null && WheelSpringIndices.Length > 0;
            Transform carSpace = Root != null && Root.parent != null ? Root.parent : null;

            for (int i = 0; i < Wheels.Length; i++)
            {
                if (Wheels[i] == null) continue;
                int springIdx = hasSpringMap && i < WheelSpringIndices.Length ? WheelSpringIndices[i] : i;
                bool hasSpring = springIdx >= 0 && springIdx < 4;
                bool wGrounded = (groundedArr != null && hasSpring && springIdx < groundedArr.Length)
                    ? groundedArr[springIdx]
                    : anyGrounded;

                float restY = _wheelRestCarPos[i].y;
                float wheelRadius = GetWheelRadius(i);
                bool usedGroundPoint = false;
                float targetOffset;

                if (wGrounded)
                {
                    if (carSpace != null && points != null && hasSpring && springIdx < points.Length)
                    {
                        Vector3 gLocal = carSpace.InverseTransformPoint(points[springIdx]);
                        float dx = _wheelRestCarPos[i].x - gLocal.x;
                        float dz = _wheelRestCarPos[i].z - gLocal.z;
                        if (dx * dx + dz * dz < 4.0f)
                        {
                            float groundY = gLocal.y;
                            if (normals != null && springIdx < normals.Length)
                            {
                                Vector3 nLocal = carSpace.InverseTransformDirection(normals[springIdx]);
                                if (nLocal.y > 0.25f)
                                    groundY -= (nLocal.x * dx + nLocal.z * dz) / nLocal.y;
                            }

                            if (groundY > -1.0f && groundY < 1.0f)
                            {
                                targetOffset = Mathf.Max((groundY + wheelRadius) - restY, -0.35f);
                                usedGroundPoint = true;
                            }
                            else
                            {
                                float comp = (comps != null && springIdx < comps.Length)
                                    ? Mathf.Clamp01(comps[springIdx])
                                    : 0f;
                                targetOffset = comp * WheelSuspensionTravel;
                            }
                        }
                        else
                        {
                            float comp = (comps != null && springIdx < comps.Length)
                                ? Mathf.Clamp01(comps[springIdx])
                                : 0f;
                            targetOffset = comp * WheelSuspensionTravel;
                        }
                    }
                    else
                    {
                        float comp = (comps != null && hasSpring && springIdx < comps.Length)
                            ? Mathf.Clamp01(comps[springIdx])
                            : 0f;
                        targetOffset = comp * WheelSuspensionTravel;
                    }
                }
                else
                {
                    // Wheels droop 0.09 m downwards when airborne.
                    targetOffset = -AirWheelDroopM;
                }

                if (wGrounded && usedGroundPoint)
                {
                    // Track the actual road contact immediately so the tyre bottom stays within
                    // 0.01 m of the ground point; ease downward extension smoothly only on the
                    // frame an airborne wheel first touches ground.
                    if (targetOffset >= _wheelVertOffset[i] || _wheelWasGrounded[i] || safeDt <= 0f)
                        _wheelVertOffset[i] = targetOffset;
                    else
                        _wheelVertOffset[i] = Mathf.Lerp(_wheelVertOffset[i], targetOffset, 1f - Mathf.Exp(-25f * safeDt));
                }
                else if (safeDt > 0f)
                {
                    float rate = targetOffset > _wheelVertOffset[i] ? SuspensionCompressRate : SuspensionReboundRate;
                    _wheelVertOffset[i] = Mathf.Lerp(_wheelVertOffset[i], targetOffset, 1f - Mathf.Exp(-rate * safeDt));
                }
                else
                {
                    _wheelVertOffset[i] = targetOffset;
                }

                _wheelIsGrounded[i] = wGrounded;
                _wheelWasGrounded[i] = wGrounded;
            }
        }

        void ApplyRealWheelTransforms()
        {
            if (Wheels == null || !_wheelCachesReady || _wheelRestCarPos == null) return;
            Transform carSpace = Root != null && Root.parent != null ? Root.parent : null;

            Vector3 pivot = BodyPivot();
            float heave = (_bodyMotionApplied && _bodyMotion != null) ? _bodyMotion.Heave : 0f;
            Quaternion bodyRot = (_bodyMotionApplied && _bodyMotion != null)
                ? Quaternion.Euler(_bodyMotion.PitchDeg, 0f, _bodyMotion.RollDeg)
                : Quaternion.identity;
            Vector3 bodyUp = bodyRot * Vector3.up;
            float invBodyUpY = 1f / Mathf.Max(0.25f, bodyUp.y);
            float uncompSteerMaxDeg = Mathf.Max(
                26f,
                (CraftedWheels ? CraftedFrontSteerMaxDeg : 26f) * AckermannInnerBoost);

            for (int i = 0; i < Wheels.Length; i++)
            {
                Transform w = Wheels[i];
                if (w == null) continue;
                Transform parent = w.parent;
                if (parent == null) continue;

                Vector3 carPos = _wheelRestCarPos[i];
                float desiredCarY = carPos.y + _wheelVertOffset[i];

                float rawRelUp = MeasureWheelRelUp(i, desiredCarY, pivot, bodyRot, bodyUp, heave);
                float clampedRelUp = BodyMotion.SoftClamp(
                    rawRelUp,
                    -BodyMotion.MaxWheelDownRelM,
                    BodyMotion.MaxWheelUpRelM,
                    BodyMotion.WheelSoftClampZoneM);
                carPos.y = desiredCarY + (clampedRelUp - rawRelUp) * invBodyUpY;

                float yawDeg = _wheelYawDeg[i];
                if (_wheelIsFront[i] && clampedRelUp > 0f)
                {
                    float t = Mathf.Clamp01(clampedRelUp / SteerLimitTopM);
                    float ease = 1f - (1f - t) * (1f - t);
                    float maxYawDeg = Mathf.Lerp(uncompSteerMaxDeg, MaxSteerAtBumpLimitDeg, ease);
                    yawDeg = Mathf.Clamp(yawDeg, -maxYawDeg, maxYawDeg);
                }

                Quaternion carRot = CraftedWheels
                    ? Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(_wheelSpins[i], 0f, 0f)
                    : Quaternion.Euler(0f, yawDeg, 90f) * Quaternion.Euler(0f, _wheelSpins[i], 0f);

                if (carSpace != null)
                {
                    Vector3 worldPos = carSpace.TransformPoint(carPos);
                    Quaternion worldRot = carSpace.rotation * carRot;
                    w.localPosition = parent.InverseTransformPoint(worldPos);
                    w.localRotation = Quaternion.Inverse(parent.rotation) * worldRot;
                }
                else
                {
                    w.localPosition = parent.InverseTransformPoint(carPos);
                    w.localRotation = Quaternion.Inverse(parent.rotation) * carRot;
                }
            }
        }

        /// <summary>Cartoon squash and stretch: stretch when accelerating, squash when landing.</summary>
        public void ApplySquash(float stretch, float squash, float dt)
        {
            if (Root == null) return;
            if (RealLook.Active)
            {
                if (Root.localScale != BaseScale) Root.localScale = BaseScale;
                return;
            }
            var target = new Vector3(
                BaseScale.x * (1f - stretch * 0.10f + squash * 0.16f),
                BaseScale.y * (1f + stretch * 0.06f - squash * 0.24f),
                BaseScale.z * (1f + stretch * 0.16f + squash * 0.06f));
            Root.localScale = Vector3.Lerp(Root.localScale, target, 12f * dt);
        }

        public void WobbleAntenna(float speedFactor, float dt)
        {
            if (Antenna == null) return;
            _antennaPhase += dt * (4f + speedFactor * 14f);
            float tilt = Mathf.Sin(_antennaPhase) * (3f + speedFactor * 22f);
            Antenna.localRotation = Quaternion.Euler(tilt, 0f, Mathf.Cos(_antennaPhase * 0.7f) * tilt * 0.4f);
        }

        public void SetBrakeLights(bool on)
        {
            if (_brakeStateInit && _brakeOn == on) return;
            _brakeStateInit = true;
            _brakeOn = on;

            if (TailLights != null && TailLights.Length > 0)
            {
                var mat = on ? MatFactory.Glow(Palette.Taillight, 4f) : MatFactory.Glow(Palette.Taillight, 0.6f);
                for (int i = 0; i < TailLights.Length; i++)
                    if (TailLights[i] != null) TailLights[i].sharedMaterial = mat;
            }

            if (CraftedGlowBrakeRenderers != null && CraftedGlowBrakeRenderers.Length > 0)
            {
                if (_brakeMpb == null) _brakeMpb = new MaterialPropertyBlock();
                float strength = on ? CraftedBrakeGlowOn : CraftedBrakeGlowOff;
                for (int i = 0; i < CraftedGlowBrakeRenderers.Length; i++)
                {
                    var mr = CraftedGlowBrakeRenderers[i];
                    if (mr == null) continue;
                    mr.GetPropertyBlock(_brakeMpb);
                    _brakeMpb.SetFloat(PropGlowStrength, strength);
                    mr.SetPropertyBlock(_brakeMpb);
                }
            }
        }

        public void SetBodyColor(Color color)
        {
            CurrentPaintColor = color;
            var mat = CraftedBody
                ? (CraftedMachine != null && CraftedMachine.Asset != null
                    ? MatFactory.Crafted(color, CraftedMachine.Asset)
                    : MatFactory.Crafted(color))
                : MatFactory.Solid(color, PaintSmoothness, PaintMetallic);
            for (int i = 0; i < BodyRenderers.Length; i++)
                if (BodyRenderers[i] != null) BodyRenderers[i].sharedMaterial = mat;
        }

        /// <summary>
        /// Brings the character to life: drives the crafted <see cref="RiderRig"/> when present,
        /// or falls back to animating the primitive cartoon driver. Turns the steering wheel either way.
        /// </summary>
        public void UpdateDriver(in RiderState s, float dt)
        {
            if (!_driverBaseCached)
            {
                if (Rider == null && Driver != null)
                    Rider = Driver.GetComponent<RiderRig>();
                _headBase = DriverHead != null ? DriverHead.localRotation : Quaternion.identity;
                _armBase = new Quaternion[DriverArms.Length];
                for (int i = 0; i < DriverArms.Length; i++)
                    _armBase[i] = DriverArms[i] != null ? DriverArms[i].localRotation : Quaternion.identity;
                _wheelBase = SteeringWheel != null ? SteeringWheel.localRotation : Quaternion.identity;
                if (Rider != null && SteeringWheel != null && !CraftedSteeringWheel)
                    Rider.BindSteeringWheel(SteeringWheel);
                _driverBaseCached = true;
            }

            float safeDt = dt > 0f ? Mathf.Min(dt, 0.1f) : 0f;
            _driverSteer = safeDt > 0f ? Mathf.Lerp(_driverSteer, s.Steer, 8f * safeDt) : s.Steer;

            if (SteeringWheel != null)
            {
                if (CraftedSteeringWheel)
                {
                    Vector3 axis = SteeringWheelAxis.sqrMagnitude > 1e-6f ? SteeringWheelAxis : Vector3.forward;
                    SteeringWheel.localRotation = _wheelBase * Quaternion.AngleAxis(-_driverSteer * SteeringWheelMaxDeg, axis);
                }
                else
                {
                    float maxDeg = RealLook.Active ? 110f : 62f;
                    SteeringWheel.localRotation = _wheelBase * Quaternion.Euler(0f, 0f, -_driverSteer * maxDeg);
                }
            }

            // Riverboat outboard motor swings the opposite way around Y when steering.
            if (OutboardMotor != null)
            {
                if (!_craftedRestCached) CacheCraftedRestPose();
                OutboardMotor.localRotation = _outboardRestRot * Quaternion.Euler(0f, -_driverSteer * OutboardMaxYawDeg, 0f);
            }

            // Stuntplane control surfaces & cockpit stick (updated before RiderRig.LateUpdate).
            if (AileronLeft != null || AileronRight != null || Rudder != null || Elevator != null || ControlStick != null)
            {
                if (!_craftedRestCached) CacheCraftedRestPose();
                float bankFromLean = Mathf.Abs(s.LeanDeg) > 0.5f ? Mathf.Clamp(s.LeanDeg / 45f, -1f, 1f) : 0f;
                float targetBank = Mathf.Clamp(bankFromLean + s.Steer * 0.45f, -1f, 1f);
                float targetPitch = Mathf.Clamp(s.Throttle * 0.85f + s.PitchDeg / 35f, -1f, 1f);
                float aeroBlend = safeDt > 0f ? (1f - Mathf.Exp(-10f * safeDt)) : 1f;
                _aeroBank = Mathf.Lerp(_aeroBank, targetBank, aeroBlend);
                _aeroPitch = Mathf.Lerp(_aeroPitch, targetPitch, aeroBlend);

                if (AileronLeft != null)
                    AileronLeft.localRotation = _ailLRestRot * Quaternion.Euler(-_aeroBank * AileronMaxDeg, 0f, 0f);
                if (AileronRight != null)
                    AileronRight.localRotation = _ailRRestRot * Quaternion.Euler(_aeroBank * AileronMaxDeg, 0f, 0f);
                if (Rudder != null)
                    Rudder.localRotation = _rudderRestRot * Quaternion.Euler(0f, -_driverSteer * RudderMaxDeg, 0f);
                if (Elevator != null)
                    Elevator.localRotation = _elevatorRestRot * Quaternion.Euler(_aeroPitch * ElevatorMaxDeg, 0f, 0f);
                if (ControlStick != null)
                    ControlStick.localRotation = _stickRestRot * Quaternion.Euler(-_aeroPitch * StickPitchMaxDeg, 0f, -_aeroBank * StickRollMaxDeg);
            }

            if (Rider != null)
            {
                Rider.SetState(in s);
                return;
            }

            if (Driver == null) return;

            float lean = _driverSteer * 9f * Mathf.Clamp01(0.35f + s.SpeedFactor);

            // Body braces against the turn, head looks where it is going.
            Driver.localRotation = Quaternion.Euler(0f, _driverSteer * 5f, -lean);
            if (DriverHead != null)
                DriverHead.localRotation = _headBase * Quaternion.Euler(0f, _driverSteer * 16f, 0f);

            for (int i = 0; i < DriverArms.Length; i++)
            {
                if (DriverArms[i] == null || _armBase == null || i >= _armBase.Length) continue;
                float side = i == 0 ? 1f : -1f;
                DriverArms[i].localRotation = _armBase[i] * Quaternion.Euler(_driverSteer * 7f * side, 0f, 0f);
            }
        }

        /// <summary>Compatibility overload forwarding to <see cref="UpdateDriver(in RiderState, float)"/>.</summary>
        public void UpdateDriver(float steer, float speedFactor, float dt)
        {
            var s = new RiderState
            {
                Vehicle = VehicleType.Car,
                Steer = steer,
                SpeedFactor = speedFactor
            };
            UpdateDriver(in s, dt);
        }

        /// <summary>
        /// Attaches a single shared-material soft blob shadow quad underneath the vehicle on Light tier
        /// so vehicles remain firmly grounded without paying for a full shadow map pass.
        /// </summary>
        public void AttachLightBlobShadow(VehicleType vehicle)
        {
            if (_blobShadow != null) return;
            Transform parent = transform.parent != null ? transform.parent : transform;

            float width, length, zOffset;
            switch (vehicle)
            {
                case VehicleType.Bike:
                    width = 1.35f; length = 3.60f; zOffset = 0.02f;
                    break;
                case VehicleType.Tank:
                    width = 3.20f; length = 5.10f; zOffset = -0.05f;
                    break;
                case VehicleType.Boat:
                    width = 2.40f; length = 5.00f; zOffset = -0.10f;
                    break;
                case VehicleType.Speedboat:
                    width = 1.95f; length = 5.40f; zOffset = -0.05f;
                    break;
                default:
                    width = 2.55f; length = 4.65f; zOffset = -0.02f;
                    break;
            }

            if (_blobShadowMat == null)
                _blobShadowMat = MatFactory.ParticleAlpha(FXTextures.SoftPuff, new Color(0.05f, 0.07f, 0.12f, 0.50f), 0);

            var go = new GameObject("LightBlobShadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.05f, zOffset);
            go.transform.localRotation = Quaternion.identity;
            _blobShadowBaseScale = new Vector3(width, 1f, length);
            go.transform.localScale = _blobShadowBaseScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = FX.HorizontalQuadMesh();

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _blobShadowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            _blobShadow = go.transform;
        }

        void LateUpdate()
        {
            if (_blobShadow == null) return;
            EnsureController();
            if (_controller == null) return;

            bool grounded = _controller.IsGrounded;
            if (_blobShadow.gameObject.activeSelf != grounded)
                _blobShadow.gameObject.SetActive(grounded);
        }

        /// <summary>True while the ghost power makes the body see-through.</summary>
        Renderer[] _ghostDriver;
        Material[][] _driverPaint;
        public bool IsGhosted { get { return _isGhosted; } }

        /// <summary>Ghost power: body goes see-through, restored to the solid paint after.</summary>
        public void SetGhosted(bool on, Color bodyColor)
        {
            _isGhosted = on;
            if (_hullLid != null) _hullLid.enabled = !on;
            _ghostColor = bodyColor;
            CurrentPaintColor = bodyColor;

            if (on)
            {
                var mat = MatFactory.GhostBody(bodyColor);
                if (Driver && _ghostDriver == null)
                {
                    _ghostDriver = Driver.GetComponentsInChildren<Renderer>(true);
                    _driverPaint = new Material[_ghostDriver.Length][];
                    for (int i=0; i<_ghostDriver.Length; i++)
                    {
                        _driverPaint[i] = _ghostDriver[i].sharedMaterials;
                        var ghost = new Material[_driverPaint[i].Length];
                        for (int j=0; j<ghost.Length; j++) ghost[j]=mat;
                        _ghostDriver[i].sharedMaterials=ghost;
                    }
                }
                for (int i = 0; i < BodyRenderers.Length; i++)
                    if (BodyRenderers[i] != null) BodyRenderers[i].sharedMaterial = mat;
                if (CraftedBody && CraftedGlassRenderers != null)
                {
                    for (int i = 0; i < CraftedGlassRenderers.Length; i++)
                        if (CraftedGlassRenderers[i] != null) CraftedGlassRenderers[i].sharedMaterial = mat;
                }
            }
            else
            {
                if (_ghostDriver != null)
                {
                    for (int i=0; i<_ghostDriver.Length; i++)
                        if (_ghostDriver[i]) _ghostDriver[i].sharedMaterials = _driverPaint[i];
                    _ghostDriver = null;
                    _driverPaint = null;
                }
                SetBodyColor(bodyColor);
                if (CraftedBody && CraftedGlassRenderers != null && CraftedGlassRenderers.Length > 0)
                {
                    var glassMat = MatFactory.CraftedGlass();
                    for (int i = 0; i < CraftedGlassRenderers.Length; i++)
                        if (CraftedGlassRenderers[i] != null) CraftedGlassRenderers[i].sharedMaterial = glassMat;
                }
            }
        }
    }

    /// <summary>
    /// Backwards-compatible entry point kept for callers expecting <see cref="CarVisualBuilder"/>
    /// and <see cref="WheelRadius"/>. Delegates directly to the sculpted crafted car builder.
    /// </summary>
    public static class CarVisualBuilder
    {
        public const float WheelRadius = 0.62f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            return CarKitBuilder.Create(parent, bodyColor, CarArchetype.ClassicGT, name);
        }
    }
}
