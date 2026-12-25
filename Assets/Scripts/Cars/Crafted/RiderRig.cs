using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Describes how a <see cref="RiderRig"/> sits or stands on a vehicle. Hand and foot anchors
    /// may be live <see cref="Transform"/>s (so hands stay glued to a turning wheel or handlebar)
    /// or local coordinates in <see cref="Space"/> (defaults to the rig's parent Transform).
    /// </summary>
    public struct RiderSeat
    {
        public Transform Space;
        public float Scale;
        public Vector3 HipsPos;
        public float HipsPitchDeg;
        public float ChestPitchDeg;

        public Transform HandLeftTarget;
        public Vector3 HandLeftPos;
        public Quaternion HandLeftRot;

        public Transform HandRightTarget;
        public Vector3 HandRightPos;
        public Quaternion HandRightRot;

        public Transform FootLeftTarget;
        public Vector3 FootLeftPos;
        public Quaternion FootLeftRot;

        public Transform FootRightTarget;
        public Vector3 FootRightPos;
        public Quaternion FootRightRot;

        public Vector3 KneeLeftDir;
        public Vector3 KneeRightDir;
        public Vector3 ElbowLeftDir;
        public Vector3 ElbowRightDir;

        public bool UseArmIK;
        public bool UseLegIK;
        public bool Standing;
        public VehicleType DefaultVehicle;
    }

    /// <summary>
    /// Procedural skinned rider driven from <see cref="RiderState"/> via critically damped springs,
    /// analytic two-bone IK for arms and legs, a three-link Verlet scarf chain, celebration/dejection
    /// poses, and a non-Rigidbody cartoon tumble with a springy hop back onto the seat.
    /// </summary>
    public class RiderRig : MonoBehaviour
    {
        public const float DefaultSeatScale = 1.45f;
        const float FistCenterOffset = 0.088f;     // wrist -> closed fist centre along forearm (before scale)
        const float FootAnkleAboveSole = 0.088f;   // sole at ball of foot -> ankle +Y (before scale)
        const float FootAnkleBehindBall = 0.10f;   // sole at ball of foot -> ankle -Z (before scale)
        const float MaxReachFraction = 0.995f;
        const float MaxPullDeg = 32f;   // how far the arms may pull the upper body back to the grips
        const float TumbleTotalDuration = 1.60f;
        const float TumbleHopDuration = 0.45f;
        const float TumbleHopStart = TumbleTotalDuration - TumbleHopDuration;

        // Generous bounds in rootBone (hips) local space so updateWhenOffscreen = false never culls
        // the rider while hanging off, standing on pegs, celebrating or tumbling away from the bike.
        static readonly Bounds GenerousHipsBounds = new Bounds(Vector3.zero, new Vector3(3.4f, 3.4f, 3.4f));

        static readonly Vector3 DefaultKneeLeftDir = new Vector3(-0.28f, 0.10f, 1.00f).normalized;
        static readonly Vector3 DefaultKneeRightDir = new Vector3(0.28f, 0.10f, 1.00f).normalized;
        static readonly Vector3 DefaultElbowLeftDir = new Vector3(-0.78f, -0.58f, -0.24f).normalized;
        static readonly Vector3 DefaultElbowRightDir = new Vector3(0.78f, -0.58f, -0.24f).normalized;
        static readonly Vector3 RealGearLeverLocal = new Vector3(0.24f, 0.72f, -0.05f);
        static readonly int PropBlink = Shader.PropertyToID("_Blink");
        static MaterialPropertyBlock _blinkMpb;

        static int _nextInstanceSeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _nextInstanceSeed = 0;
            _blinkMpb = null;
        }

        struct DampedSpringFloat
        {
            public float Value;
            public float Velocity;

            public float Step(float target, float freqHz, float dampingRatio, float dt)
            {
                if (dt <= 0f) return Value;
                float omega = 6.2831853f * freqHz;
                float k = omega * omega;
                float c = 2f * dampingRatio * omega;
                int steps = dt > 0.0084f ? Mathf.Min(6, Mathf.CeilToInt(dt * 120f)) : 1;
                float h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    float acc = k * (target - Value) - c * Velocity;
                    Velocity += acc * h;
                    Value += Velocity * h;
                }
                return Value;
            }

            public void Reset(float value)
            {
                Value = value;
                Velocity = 0f;
            }
        }

        struct SpringFloat
        {
            public float Value;
            public float Velocity;

            public float Step(float target, float omega, float dt)
            {
                if (dt <= 0f) return Value;
                float x = Value - target;
                float e = Mathf.Exp(-omega * dt);
                float c2 = Velocity + omega * x;
                Value = target + (x + c2 * dt) * e;
                Velocity = (Velocity - omega * c2 * dt) * e;
                return Value;
            }

            public void Reset(float value)
            {
                Value = value;
                Velocity = 0f;
            }
        }

        struct SpringVec3
        {
            public Vector3 Value;
            public Vector3 Velocity;

            public Vector3 Step(Vector3 target, float omega, float dt)
            {
                if (dt <= 0f) return Value;
                Vector3 x = Value - target;
                float e = Mathf.Exp(-omega * dt);
                Vector3 c2 = Velocity + omega * x;
                Value = target + (x + c2 * dt) * e;
                Velocity = (Velocity - omega * c2 * dt) * e;
                return Value;
            }

            public void Reset(Vector3 value)
            {
                Value = value;
                Velocity = Vector3.zero;
            }
        }

        struct LimbBind
        {
            public float UpperLen;
            public float LowerLen;
            public Quaternion InvBindUpper;
            public Quaternion InvBindLower;
            public Quaternion InvBindEnd;
            public Vector3 JointToTargetCanonical; // wrist->fist centre or ankle->ball-of-foot sole (before scale)
            public bool Valid;
        }

        CraftedAsset _asset;
        SkinnedMeshRenderer _smr;
        Transform[] _bones;
        Vector3[] _bindPos;
        Vector3[] _bindLocalPos;
        Color _paintColor = Color.white;
        bool _isPlayer = true;
        bool _initialized;
        bool _hasSeat;
        bool _hasState;
        bool _wheelBound;

        // Cached bone indices (zero dictionary lookups per frame)
        int _hips = -1, _spine = -1, _chest = -1, _neck = -1, _head = -1;
        int _clavL = -1, _upArmL = -1, _foreArmL = -1, _handL = -1;
        int _clavR = -1, _upArmR = -1, _foreArmR = -1, _handR = -1;
        int _thighL = -1, _shinL = -1, _footL = -1, _toeL = -1;
        int _thighR = -1, _shinR = -1, _footR = -1, _toeR = -1;
        int _scarf0 = -1, _scarf1 = -1, _scarf2 = -1;

        LimbBind _armBindL;
        LimbBind _armBindR;
        LimbBind _legBindL;
        LimbBind _legBindR;

        // Scarf three-link Verlet chain (4 particles: anchor + 3 link tips)
        bool _hasScarf;
        bool _scarfSeeded;
        readonly Vector3[] _scarfCur = new Vector3[4];
        readonly Vector3[] _scarfPrev = new Vector3[4];
        readonly float[] _scarfRestLen = new float[3];
        readonly Quaternion[] _scarfInvBind = new Quaternion[3];

        RiderSeat _seat;
        RiderState _state;

        // Critically damped body-motion springs
        SpringVec3 _hipsOffsetSpring;
        SpringFloat _hipsPitchSpring;
        SpringFloat _hipsRollSpring;
        SpringFloat _spinePitchSpring;
        SpringFloat _spineRollSpring;
        SpringFloat _spineYawSpring;
        SpringFloat _headYawSpring;
        SpringFloat _headPitchSpring;
        SpringFloat _headRollSpring;
        SpringFloat _hangSpring;         // -1..1 bike corner hang-off
        SpringFloat _crouchSpring;       // 0..1 bike high-speed tuck
        SpringFloat _standSpring;        // 0..1 airborne / wave standing
        SpringFloat _celebrateSpring;    // 0..1 podium celebration blend
        SpringFloat _dejectedSpring;     // 0..1 4th/5th slump blend
        SpringVec3 _hitSpring;           // smoothed knock response

        float _idleTime;
        float _wavePhase;

        // Real-look car driver state (active only when RealLook.Active on cars; zero per-frame allocs).
        CarController _controller;
        bool _controllerChecked;
        bool _hasBlinkProp;
        DampedSpringFloat _realChestPitch;
        DampedSpringFloat _realChestRoll;
        DampedSpringFloat _realHeadPitch;
        DampedSpringFloat _realHeadRoll;
        DampedSpringFloat _realLandGive;
        bool _realSpringsInit;
        float _prevRealLandImpact;
        bool _wasAirborneReal;
        Transform _realSteerWheel;
        Quaternion _realSteerWheelRestRot = Quaternion.identity;
        Vector3 _realWheelRight = Vector3.right;
        Vector3 _realWheelUp = Vector3.up;
        Vector3 _realSteerAxis = Vector3.forward;
        float _realRimRadius = 0.185f;
        bool _hasRealWheel;
        bool _realWheelCached;
        float _rivalGlanceTimer;
        float _rivalGlanceCooldown;
        float _rivalGlanceYaw;
        float _blinkCooldown = 2.6f;
        float _blinkTimer;
        int _realGear;
        float _shiftTimer;
        int _shiftGearDir = 1;

        // Non-Rigidbody visual tumble state
        bool _tumbleActive;
        bool _hopStarted;
        float _tumbleElapsed;
        Vector3 _tumblePos;
        Vector3 _tumbleVel;
        Quaternion _tumbleRot;
        Vector3 _tumbleSpinAxis;
        float _tumbleGroundY;
        Vector3 _hopStartPos;
        Quaternion _hopStartRot;
        SpringVec3 _tumbleHandL;
        SpringVec3 _tumbleHandR;
        SpringVec3 _tumbleFootL;
        SpringVec3 _tumbleFootR;
        Vector3 _lastSeatWorldPos;
        bool _hasLastSeatPos;

        public SkinnedMeshRenderer Renderer { get { return _smr; } }
        public Transform HeadBone { get { return _head >= 0 && _bones != null ? _bones[_head] : null; } }
        public Transform HipsBone { get { return _hips >= 0 && _bones != null ? _bones[_hips] : null; } }
        public bool IsInitialized { get { return _initialized; } }
        public bool HasSeat { get { return _hasSeat; } }
        public bool IsPlayer { get { return _isPlayer; } }

        /// <summary>
        /// Builds the bone hierarchy and <see cref="SkinnedMeshRenderer"/> from <paramref name="asset"/>
        /// using the requested sections and vehicle paint colour. Returns false if the mesh is empty.
        /// </summary>
        public bool Init(CraftedAsset asset, string[] sections, Color paintColor, bool isPlayer)
        {
            if (asset == null || asset.Nodes == null || asset.Nodes.Length == 0)
                return false;

            bool isLight = LookSettings.Current == LookTier.Classic;
            bool hasGlass;
            Mesh mesh = asset.BuildCombined(sections, isLight, out hasGlass);
            if (mesh == null) return false;

            _asset = asset;
            _paintColor = paintColor;
            _isPlayer = isPlayer;

            int nodeCount = asset.Nodes.Length;
            _bones = new Transform[nodeCount];
            _bindPos = new Vector3[nodeCount];
            _bindLocalPos = new Vector3[nodeCount];

            // Create all bone GameObjects first so any parent ordering is safe.
            for (int i = 0; i < nodeCount; i++)
            {
                CraftedNode n = asset.Nodes[i];
                var go = new GameObject(string.IsNullOrEmpty(n.Name) ? ("Node_" + i) : n.Name);
                _bones[i] = go.transform;
                _bindPos[i] = n.BindPos;
            }

            for (int i = 0; i < nodeCount; i++)
            {
                int parentIdx = asset.Nodes[i].Parent;
                Transform bone = _bones[i];
                if (parentIdx >= 0 && parentIdx < nodeCount && parentIdx != i)
                {
                    bone.SetParent(_bones[parentIdx], false);
                    _bindLocalPos[i] = _bindPos[i] - _bindPos[parentIdx];
                }
                else
                {
                    bone.SetParent(transform, false);
                    _bindLocalPos[i] = _bindPos[i];
                }
                bone.localPosition = _bindLocalPos[i];
                bone.localRotation = Quaternion.identity;
                bone.localScale = Vector3.one;
            }

            CacheBoneIndices(asset);
            PrecomputeLimbBinds();
            PrecomputeScarfBinds(sections);

            // One SkinnedMeshRenderer carrying opaque submesh 0 and optional glass submesh 1.
            var meshGo = new GameObject("RiderMesh");
            meshGo.transform.SetParent(transform, false);
            _smr = meshGo.AddComponent<SkinnedMeshRenderer>();
            _smr.sharedMesh = mesh;
            _smr.bones = _bones;
            _smr.rootBone = _hips >= 0 ? _bones[_hips] : _bones[0];
            _smr.updateWhenOffscreen = false;
            _smr.localBounds = GenerousHipsBounds;

            ApplyMaterials(hasGlass);
            RefreshShadows();

            // Deterministic per-instance idle phase so rivals do not breathe in lockstep.
            _idleTime = (++_nextInstanceSeed % 97) * 0.13f;
            _wavePhase = _idleTime * 1.7f;
            _initialized = true;
            return true;
        }

        /// <summary>Configures seat geometry, hand/foot targets and pole directions, then snaps to pose.</summary>
        public void Seat(RiderSeat seat)
        {
            if (seat.Space == null) seat.Space = transform.parent != null ? transform.parent : transform;
            if (seat.Scale <= 0f) seat.Scale = DefaultSeatScale;
            seat.HandLeftRot = SafeQuat(seat.HandLeftRot);
            seat.HandRightRot = SafeQuat(seat.HandRightRot);
            seat.FootLeftRot = SafeQuat(seat.FootLeftRot);
            seat.FootRightRot = SafeQuat(seat.FootRightRot);

            if (seat.KneeLeftDir.sqrMagnitude < 1e-4f) seat.KneeLeftDir = DefaultKneeLeftDir;
            else seat.KneeLeftDir.Normalize();
            if (seat.KneeRightDir.sqrMagnitude < 1e-4f) seat.KneeRightDir = DefaultKneeRightDir;
            else seat.KneeRightDir.Normalize();

            if (seat.ElbowLeftDir.sqrMagnitude < 1e-4f) seat.ElbowLeftDir = DefaultElbowLeftDir;
            else seat.ElbowLeftDir.Normalize();
            if (seat.ElbowRightDir.sqrMagnitude < 1e-4f) seat.ElbowRightDir = DefaultElbowRightDir;
            else seat.ElbowRightDir.Normalize();

            _seat = seat;
            _hasSeat = true;
            _wheelBound = seat.HandLeftTarget != null && seat.HandRightTarget != null;

            transform.localScale = Vector3.one * seat.Scale;

            if (!_hasState)
                _state.Vehicle = seat.DefaultVehicle;

            _hipsPitchSpring.Reset(seat.HipsPitchDeg);
            _spinePitchSpring.Reset(seat.ChestPitchDeg);
            _realChestPitch.Reset(seat.ChestPitchDeg);
            _realChestRoll.Reset(0f);
            _realHeadPitch.Reset(0f);
            _realHeadRoll.Reset(0f);
            _realLandGive.Reset(0f);
            _realSpringsInit = true;
            _realWheelCached = false;
            CacheRealSteeringWheel();

            if (_initialized)
                EvaluatePose(0f);
        }

        /// <summary>
        /// Attaches both hand IK targets at 10 and 2 o'clock on a steering wheel transform
        /// (local XY rim, local Z spin) if the seat does not already have explicit Transform hand targets.
        /// </summary>
        public void BindSteeringWheel(Transform steeringWheel, float rimRadius = 0.195f)
        {
            if (!_hasSeat || steeringWheel == null || _wheelBound) return;
            const float sin60 = 0.8660254f;
            const float cos60 = 0.5f;

            _seat.HandLeftTarget = steeringWheel;
            _seat.HandLeftPos = new Vector3(-rimRadius * sin60, rimRadius * cos60, 0f);
            _seat.HandLeftRot = Quaternion.Euler(0f, 0f, 60f);

            _seat.HandRightTarget = steeringWheel;
            _seat.HandRightPos = new Vector3(rimRadius * sin60, rimRadius * cos60, 0f);
            _seat.HandRightRot = Quaternion.Euler(0f, 0f, -60f);
            _wheelBound = true;
            _realWheelCached = false;
            CacheRealSteeringWheel();

            if (_initialized)
                EvaluatePose(0f);
        }

        /// <summary>Updates the latest driving/vehicle state consumed during <c>LateUpdate</c>.</summary>
        public void SetState(in RiderState state)
        {
            _state = state;
            _hasState = true;
        }

        /// <summary>Updates player/rival ownership and refreshes shadow casting for the current look tier.</summary>
        public void SetPlayer(bool isPlayer)
        {
            _isPlayer = isPlayer;
            RefreshShadows();
        }

        /// <summary>Applies shadow rules: off on Light tier, on for the player, off for rivals below Best.</summary>
        public void RefreshShadows()
        {
            if (_smr == null) return;
            bool isLight = LookSettings.Current == LookTier.Classic;
            bool cast = !isLight && (_isPlayer || LookSettings.Current >= LookTier.Best);
            _smr.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            _smr.receiveShadows = !isLight;
        }

        /// <summary>Updates the paint-masked colour on the rider's opaque crafted material.</summary>
        public void SetPaintColor(Color paint)
        {
            _paintColor = paint;
            if (_smr == null || _smr.sharedMesh == null) return;
            ApplyMaterials(_smr.sharedMesh.subMeshCount > 1);
        }

        /// <summary>Returns the bone Transform for the named node, or null if absent.</summary>
        public Transform GetBone(string nodeName)
        {
            if (_asset == null || _bones == null) return null;
            int idx = _asset.FindNode(nodeName);
            return idx >= 0 && idx < _bones.Length ? _bones[idx] : null;
        }

        void ApplyMaterials(bool hasGlass)
        {
            Material opaqueMat = MatFactory.Crafted(_paintColor, _asset);
            _hasBlinkProp = opaqueMat != null && opaqueMat.HasProperty(PropBlink);
            if (hasGlass)
                _smr.sharedMaterials = new[] { opaqueMat, MatFactory.CraftedGlass() };
            else
                _smr.sharedMaterials = new[] { opaqueMat };
        }

        void EnsureController(bool allowLockNull)
        {
            if (_controller != null) return;
            if (_controllerChecked) return;
            _controller = GetComponentInParent<CarController>();
            if (_controller != null || allowLockNull)
                _controllerChecked = true;
        }

        void CacheRealSteeringWheel()
        {
            _realWheelCached = true;
            _hasRealWheel = false;
            _realSteerWheel = null;
            if (!_hasSeat || _seat.HandLeftTarget == null || _seat.HandRightTarget == null) return;

            if (_seat.HandLeftTarget != _seat.HandRightTarget &&
                _seat.HandLeftTarget.parent != null &&
                _seat.HandLeftTarget.parent == _seat.HandRightTarget.parent)
            {
                _realSteerWheel = _seat.HandLeftTarget.parent;
                _realSteerWheelRestRot = _realSteerWheel.localRotation;
                Vector3 pL = _seat.HandLeftTarget.localPosition;
                Vector3 pR = _seat.HandRightTarget.localPosition;
                Vector3 diff = pR - pL;
                Vector3 sum = pR + pL;
                if (diff.sqrMagnitude > 1e-5f && sum.sqrMagnitude > 1e-5f)
                {
                    _realRimRadius = Mathf.Max(0.05f, 0.5f * (pL.magnitude + pR.magnitude));
                    _realWheelRight = diff.normalized;
                    _realWheelUp = sum.normalized;
                    _realSteerAxis = Vector3.Cross(_realWheelRight, _realWheelUp);
                    if (_realSteerAxis.sqrMagnitude > 1e-5f)
                    {
                        _realSteerAxis.Normalize();
                        _hasRealWheel = true;
                    }
                }
            }
            else if (_seat.HandLeftTarget == _seat.HandRightTarget)
            {
                _realSteerWheel = _seat.HandLeftTarget;
                _realSteerWheelRestRot = _realSteerWheel.localRotation;
                _realRimRadius = Mathf.Max(0.05f, _seat.HandRightPos.magnitude);
                _realWheelRight = Vector3.right;
                _realWheelUp = Vector3.up;
                _realSteerAxis = Vector3.forward;
                _hasRealWheel = true;
            }
        }

        float MeasureRealSteeringWheelDeg(float fallbackSteer)
        {
            if (!_realWheelCached) CacheRealSteeringWheel();
            if (_hasRealWheel && _realSteerWheel != null)
            {
                Quaternion dq = Quaternion.Inverse(_realSteerWheelRestRot) * _realSteerWheel.localRotation;
                float sinHalf = dq.x * _realSteerAxis.x + dq.y * _realSteerAxis.y + dq.z * _realSteerAxis.z;
                return Mathf.Clamp(-2f * Mathf.Atan2(sinHalf, dq.w) * Mathf.Rad2Deg, -135f, 135f);
            }
            return Mathf.Clamp(fallbackSteer * 110f, -110f, 110f);
        }

        void CacheBoneIndices(CraftedAsset asset)
        {
            _hips = asset.FindNode("hips");
            _spine = asset.FindNode("spine");
            _chest = asset.FindNode("chest");
            _neck = asset.FindNode("neck");
            _head = asset.FindNode("head");

            _clavL = asset.FindNode("clavL");
            _upArmL = asset.FindNode("upArmL");
            _foreArmL = asset.FindNode("foreArmL");
            _handL = asset.FindNode("handL");

            _clavR = asset.FindNode("clavR");
            _upArmR = asset.FindNode("upArmR");
            _foreArmR = asset.FindNode("foreArmR");
            _handR = asset.FindNode("handR");

            _thighL = asset.FindNode("thighL");
            _shinL = asset.FindNode("shinL");
            _footL = asset.FindNode("footL");
            _toeL = asset.FindNode("toeL");

            _thighR = asset.FindNode("thighR");
            _shinR = asset.FindNode("shinR");
            _footR = asset.FindNode("footR");
            _toeR = asset.FindNode("toeR");

            _scarf0 = asset.FindNode("scarf0");
            _scarf1 = asset.FindNode("scarf1");
            _scarf2 = asset.FindNode("scarf2");
        }

        void PrecomputeLimbBinds()
        {
            _armBindL = BuildLimbBind(_upArmL, _foreArmL, _handL, -1, Vector3.back, true, -1f);
            _armBindR = BuildLimbBind(_upArmR, _foreArmR, _handR, -1, Vector3.back, true, 1f);
            _legBindL = BuildLimbBind(_thighL, _shinL, _footL, _toeL, Vector3.forward, false, -1f);
            _legBindR = BuildLimbBind(_thighR, _shinR, _footR, _toeR, Vector3.forward, false, 1f);
        }

        LimbBind BuildLimbBind(int a, int b, int c, int tip, Vector3 bindPoleRef, bool isHand, float sideSign)
        {
            var bind = new LimbBind();
            if (a < 0 || b < 0 || c < 0) return bind;

            Vector3 ab = _bindPos[b] - _bindPos[a];
            Vector3 bc = _bindPos[c] - _bindPos[b];
            float l1 = ab.magnitude;
            float l2 = bc.magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return bind;

            Vector3 u0 = ab / l1;
            Vector3 u1 = bc / l2;
            Vector3 b0 = ProjectPerp(bindPoleRef, u0, Vector3.back);
            Vector3 b1 = ProjectPerp(bindPoleRef, u1, Vector3.back);

            bind.UpperLen = l1;
            bind.LowerLen = l2;
            bind.InvBindUpper = Quaternion.Inverse(Quaternion.LookRotation(u0, b0));
            bind.InvBindLower = Quaternion.Inverse(Quaternion.LookRotation(u1, b1));

            if (isHand)
            {
                // Closed fists in A-pose: thumb faces +Z, fist hole runs along Z, back of right hand
                // faces (0.785, 0.600, 0). Map fist hole -> canonical X, back of hand -> canonical Y,
                // forearm projected perpendicular to Z -> canonical Z.
                Vector3 fistHoleRight = sideSign < 0f ? Vector3.forward : Vector3.back;
                Vector3 backOfHand = sideSign < 0f
                    ? Vector3.Cross(u1, Vector3.forward)
                    : Vector3.Cross(Vector3.forward, u1);
                if (backOfHand.sqrMagnitude < 1e-4f)
                    backOfHand = new Vector3(sideSign * 0.785f, 0.600f, 0f).normalized;
                else
                    backOfHand.Normalize();
                Vector3 fistFwd = Vector3.Cross(fistHoleRight, backOfHand).normalized;
                bind.InvBindEnd = Quaternion.Inverse(Quaternion.LookRotation(fistFwd, backOfHand));
                bind.JointToTargetCanonical = bind.InvBindEnd * (u1 * FistCenterOffset);
            }
            else
            {
                // Feet stand flat on y = 0 in A-pose: keep horizontal toe direction and +Y sole normal.
                Vector3 footFwd = Vector3.forward;
                if (tip >= 0)
                {
                    Vector3 ct = _bindPos[tip] - _bindPos[c];
                    ct.y = 0f;
                    if (ct.sqrMagnitude > 1e-5f) footFwd = ct.normalized;
                }
                bind.InvBindEnd = Quaternion.Inverse(Quaternion.LookRotation(footFwd, Vector3.up));
                bind.JointToTargetCanonical = new Vector3(0f, -FootAnkleAboveSole, FootAnkleBehindBall);
            }

            bind.Valid = true;
            return bind;
        }

        void PrecomputeScarfBinds(string[] sections)
        {
            bool hasScarfSection = false;
            if (sections != null)
            {
                for (int i = 0; i < sections.Length; i++)
                {
                    if (sections[i] == "scarf" && _asset.HasSection("scarf"))
                    {
                        hasScarfSection = true;
                        break;
                    }
                }
            }

            _hasScarf = hasScarfSection && _scarf0 >= 0 && _scarf1 >= 0 && _scarf2 >= 0;
            if (!_hasScarf) return;

            Vector3 d0 = _bindPos[_scarf1] - _bindPos[_scarf0];
            Vector3 d1 = _bindPos[_scarf2] - _bindPos[_scarf1];
            float len0 = d0.magnitude;
            float len1 = d1.magnitude;

            _scarfRestLen[0] = len0 > 0.02f ? len0 : 0.18f;
            _scarfRestLen[1] = len1 > 0.02f ? len1 : 0.18f;
            _scarfRestLen[2] = _scarfRestLen[1];

            Vector3 dir0 = len0 > 1e-4f ? d0 / len0 : Vector3.back;
            Vector3 dir1 = len1 > 1e-4f ? d1 / len1 : dir0;
            _scarfInvBind[0] = Quaternion.Inverse(Quaternion.LookRotation(dir0, ProjectPerp(Vector3.up, dir0, Vector3.up)));
            _scarfInvBind[1] = Quaternion.Inverse(Quaternion.LookRotation(dir1, ProjectPerp(Vector3.up, dir1, Vector3.up)));
            _scarfInvBind[2] = _scarfInvBind[1];
            _scarfSeeded = false;
        }

        void LateUpdate()
        {
            if (!_initialized) return;
            EvaluatePose(Time.deltaTime);
        }

        /// <summary>
        /// LateUpdate evaluation order:
        /// base pose -> body motion -> look -> analytic two-bone IK (arms & legs) -> hand/foot rotations -> scarf.
        /// </summary>
        void EvaluatePose(float dt)
        {
            float stepDt = dt > 0f ? Mathf.Min(dt, 0.05f) : 0f;
            _idleTime += stepDt;
            _wavePhase += stepDt * (2.6f + _state.SpeedFactor * 4.4f);

            Transform space = _hasSeat && _seat.Space != null
                ? _seat.Space
                : (transform.parent != null ? transform.parent : transform);
            float rigScale = Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));

            if (_hasSeat && _state.Tumbling)
            {
                EvaluateTumble(space, rigScale, stepDt);
                UpdateScarf(space, rigScale, stepDt);
                return;
            }

            if (_tumbleActive)
            {
                // Just finished tumbling: small springy absorption bounce into the seat.
                _tumbleActive = false;
                _hopStarted = false;
                _hipsOffsetSpring.Velocity.y -= 1.6f;
            }

            // 1. BASE POSE -------------------------------------------------------------------
            ResetBonesToBind();

            // 2. BODY MOTION (all through critically damped springs) -------------------------
            VehicleType vehicle = _hasState ? _state.Vehicle : (_hasSeat ? _seat.DefaultVehicle : VehicleType.Car);
            bool isBike = vehicle == VehicleType.Bike;
            bool isCar = vehicle == VehicleType.Car;
            bool isBoat = vehicle == VehicleType.Boat || vehicle == VehicleType.Speedboat;
            bool isPlane = vehicle == VehicleType.Plane;

            if (RealLook.Active && isCar && _hasSeat)
            {
                EvaluateRealCarPose(space, rigScale, stepDt);
                UpdateScarf(space, rigScale, stepDt);
                return;
            }

            float speed = Mathf.Clamp01(_state.SpeedFactor);
            float steer = Mathf.Clamp(_state.Steer, -1f, 1f);
            float throttle = Mathf.Clamp(_state.Throttle, -1f, 1f);
            float landImpact = Mathf.Clamp01(_state.LandImpact);

            float celebrateBlend = _celebrateSpring.Step(_state.Celebrate ? 1f : 0f, 8f, stepDt);
            float dejectedBlend = _dejectedSpring.Step(_state.Dejected ? 1f : 0f, 6f, stepDt);
            Vector3 hitSmooth = _hitSpring.Step(_state.HitLocal, 16f, stepDt);

            // Breathing and subtle rest motion
            float restWeight = Mathf.Clamp01(1f - speed * 5f) * (1f - celebrateBlend) * (1f - dejectedBlend);
            float breathRate = 2.0f + speed * 2.2f + (_state.Boosting ? 1.5f : 0f);
            float breath = Mathf.Sin(_idleTime * breathRate);

            // Targets accumulated in seat/vehicle local space
            Vector3 targetHipsOffset = Vector3.zero;
            float targetHipsPitch = _hasSeat ? _seat.HipsPitchDeg : 0f;
            float targetHipsRoll = 0f;
            float targetSpinePitch = (_hasSeat ? _seat.ChestPitchDeg : 0f) + breath * 1.4f;
            float targetSpineRoll = 0f;
            float targetSpineYaw = 0f;
            float targetHeadYaw = restWeight * Mathf.Sin(_idleTime * 0.72f) * 9f;
            float targetHeadPitch = restWeight * Mathf.Sin(_idleTime * 0.45f) * 3f;
            float targetHeadRoll = 0f;
            float horizonLevelWeight = 0.25f;

            float hangTarget = 0f;
            float crouchTarget = 0f;
            float standTarget = 0f;

            if (_hasSeat)
            {
                if (isBike)
                {
                    // Lean into corner & hang off the inside (hips slide sideways up to 0.22 m).
                    float leanDrive = Mathf.Abs(_state.LeanDeg) > 0.5f
                        ? Mathf.Clamp(_state.LeanDeg / 45f, -1f, 1f)
                        : steer * Mathf.Clamp01(speed * 1.4f);
                    hangTarget = leanDrive * (1f - celebrateBlend) * (1f - dejectedBlend);

                    // Crouch chest down onto the tank above 80% speed (or while boosting).
                    float speedTuck = Mathf.InverseLerp(0.80f, 1.00f, speed);
                    if (_state.Boosting) speedTuck = Mathf.Max(speedTuck, 0.85f);
                    crouchTarget = _state.Airborne ? 0f : speedTuck * (1f - celebrateBlend) * (1f - dejectedBlend);

                    // Stand up on the pegs in the air.
                    standTarget = _state.Airborne ? Mathf.Clamp01(0.45f + _state.AirTime * 3.5f) : 0f;

                    float hang = _hangSpring.Step(hangTarget, 9.5f, stepDt);
                    float crouch = _crouchSpring.Step(crouchTarget, 8.0f, stepDt);
                    float stand = _standSpring.Step(standTarget, 11.0f, stepDt);

                    targetHipsOffset.x += hang * 0.22f;
                    targetHipsOffset.y += stand * 0.19f - crouch * 0.04f - landImpact * 0.16f - Mathf.Abs(hang) * 0.03f;
                    targetHipsOffset.z += -crouch * 0.05f - stand * 0.04f;

                    targetHipsPitch += crouch * 10f + stand * 6f + landImpact * 10f - Mathf.Clamp(_state.PitchDeg, -20f, 35f) * 0.25f;
                    targetHipsRoll += -hang * 12f; // lean into corner (right turn = negative Z roll)

                    targetSpinePitch += crouch * 26f + landImpact * 14f - stand * 6f
                                      - Mathf.Clamp(_state.PitchDeg, -20f, 35f) * 0.30f;
                    targetSpineRoll += -hang * 16f;
                    targetSpineYaw += hang * 12f;

                    // Head stays level with horizon and looks into the corner (eyes stay ahead even when tucked).
                    horizonLevelWeight = 0.92f;
                    targetHeadYaw += Mathf.Clamp(steer * 26f + hang * 14f, -38f, 38f);
                    targetHeadPitch += -crouch * 4f - landImpact * 5f;
                }
                else if (isCar)
                {
                    _hangSpring.Step(0f, 8f, stepDt);
                    _crouchSpring.Step(0f, 8f, stepDt);
                    _standSpring.Step(0f, 8f, stepDt);

                    // Sway against lateral and longitudinal G in cars.
                    float driftScale = _state.Drifting ? 1.35f : 1.0f;
                    float lateralG = steer * (0.25f + 0.75f * speed) * driftScale;
                    float longG = throttle * (0.4f + 0.6f * speed) + (_state.Boosting ? 0.65f : 0f);

                    targetHipsOffset.x += -lateralG * 0.045f;
                    targetHipsOffset.y += -landImpact * 0.07f;
                    targetSpineRoll += lateralG * 13f; // outward sway: turning right pushes torso left (+Z)
                    targetSpinePitch += -longG * 9f + landImpact * 8f;
                    targetSpineYaw += steer * 6f;

                    horizonLevelWeight = 0.25f;
                    targetHeadYaw += steer * 24f;
                    targetHeadPitch += -longG * 3f;
                }
                else if (isBoat)
                {
                    _hangSpring.Step(0f, 8f, stepDt);
                    _crouchSpring.Step(0f, 8f, stepDt);

                    // Soft bent knees over waves at the riverboat helm; absorb slams and pitch swells.
                    float waveCycle = 0.5f - 0.5f * Mathf.Cos(_wavePhase);
                    float waveKneeDip = _seat.Standing ? waveCycle * (0.045f + 0.055f * speed) : 0f;
                    float waveBob = Mathf.Sin(_wavePhase) * (0.015f + 0.025f * speed);
                    float kneeFlex = Mathf.Clamp01(landImpact * 0.95f + (_state.Airborne ? 0.60f : 0f)
                        + Mathf.Abs(_state.PitchDeg) / 24f * 0.55f);
                    float standFlex = _standSpring.Step(kneeFlex, 10f, stepDt);

                    float standingScale = _seat.Standing ? 1.0f : 0.35f;
                    float vertOffset = (-standFlex * 0.14f - waveKneeDip + waveBob) * standingScale;
                    if (_seat.Standing) vertOffset = Mathf.Clamp(vertOffset, -0.18f, 0.025f);
                    targetHipsOffset.y += vertOffset;
                    targetHipsOffset.z += (-standFlex * 0.045f - waveKneeDip * 0.35f) * standingScale;

                    // Lean slightly outward in turns while counter-balancing hull heel.
                    float lateralBoat = steer * (0.25f + 0.75f * speed);
                    targetHipsOffset.x += -lateralBoat * (_seat.Standing ? 0.06f : 0.04f);

                    float heelCounter = Mathf.Clamp(_state.LeanDeg, -30f, 30f) * 0.35f;
                    targetSpineRoll += heelCounter + lateralBoat * 9f;
                    targetSpinePitch += standFlex * 10f * standingScale - throttle * 5f + (_state.Boosting ? -5f : 0f);
                    targetSpineYaw += steer * 7f;

                    horizonLevelWeight = 0.50f;
                    targetHeadYaw += steer * 22f;
                    targetHeadPitch += -Mathf.Clamp(_state.PitchDeg, -20f, 20f) * 0.30f;
                }
                else if (isPlane)
                {
                    _hangSpring.Step(0f, 8f, stepDt);
                    _crouchSpring.Step(0f, 8f, stepDt);
                    _standSpring.Step(0f, 8f, stepDt);

                    // Lean into the turn and look into the bank in planes; subtle G press from climb/dive and boost.
                    float bankNorm = Mathf.Abs(_state.LeanDeg) > 0.5f
                        ? Mathf.Clamp(_state.LeanDeg / 45f, -1.2f, 1.2f)
                        : steer;

                    targetHipsOffset.x += bankNorm * 0.032f;
                    targetHipsOffset.y += -Mathf.Abs(bankNorm) * 0.025f - (_state.Boosting ? 0.02f : 0f);
                    targetHipsRoll += -bankNorm * 3.5f;
                    targetSpineRoll += -bankNorm * 11f;
                    targetSpinePitch += -throttle * 7f - (_state.Boosting ? 6f : 0f);
                    targetSpineYaw += bankNorm * 10f;

                    horizonLevelWeight = 0.45f;
                    targetHeadYaw += Mathf.Clamp(bankNorm * 28f, -38f, 38f);
                    targetHeadPitch += -Mathf.Abs(bankNorm) * 7f - throttle * 8f;
                }
                else
                {
                    // Tank commander in hatch
                    _hangSpring.Step(0f, 8f, stepDt);
                    _crouchSpring.Step(0f, 8f, stepDt);
                    _standSpring.Step(0f, 8f, stepDt);

                    targetHipsOffset.y += -landImpact * 0.08f;
                    targetSpineRoll += steer * (0.3f + 0.5f * speed) * 8f;
                    targetSpinePitch += -throttle * 6f + landImpact * 10f;
                    targetHeadYaw += steer * 20f;
                    horizonLevelWeight = 0.30f;
                }
            }
            else
            {
                // Standing showcase / podium pose
                _hangSpring.Step(0f, 8f, stepDt);
                _crouchSpring.Step(0f, 8f, stepDt);
                _standSpring.Step(0f, 8f, stepDt);
                targetHipsOffset.y += breath * 0.008f;
            }

            // Brace and jerk from HitLocal (knock impulse in vehicle space)
            if (hitSmooth.sqrMagnitude > 1e-5f)
            {
                Vector3 clampedHit = Vector3.ClampMagnitude(hitSmooth, 1.5f);
                targetHipsOffset += new Vector3(-clampedHit.x * 0.05f, -clampedHit.magnitude * 0.04f, -clampedHit.z * 0.05f);
                targetSpineRoll += clampedHit.x * 16f;
                targetSpinePitch += clampedHit.z * 16f + clampedHit.magnitude * 6f;
                targetHeadYaw += -clampedHit.x * 14f;
                targetHeadPitch += clampedHit.z * 12f;
            }

            // Celebrate (podium): sit tall, look around joyfully, one arm pumping
            if (celebrateBlend > 0.001f)
            {
                float pump = Mathf.Sin(_idleTime * 8.5f);
                targetHipsOffset.y = Mathf.Lerp(targetHipsOffset.y, targetHipsOffset.y + 0.055f, celebrateBlend);
                targetHipsPitch = Mathf.Lerp(targetHipsPitch, Mathf.Min(targetHipsPitch, 6f), celebrateBlend);
                targetSpinePitch = Mathf.Lerp(targetSpinePitch, -6f + pump * 3f, celebrateBlend);
                targetSpineRoll = Mathf.Lerp(targetSpineRoll, -6f, celebrateBlend);
                targetSpineYaw = Mathf.Lerp(targetSpineYaw, Mathf.Sin(_idleTime * 2.4f) * 12f, celebrateBlend);
                targetHeadYaw = Mathf.Lerp(targetHeadYaw, Mathf.Sin(_idleTime * 2.4f) * 26f, celebrateBlend);
                targetHeadPitch = Mathf.Lerp(targetHeadPitch, -8f + Mathf.Sin(_idleTime * 4.8f) * 5f, celebrateBlend);
                targetHeadRoll = Mathf.Lerp(targetHeadRoll, Mathf.Sin(_idleTime * 2.4f) * 7f, celebrateBlend);
            }

            // Dejected (4th / 5th): head down, slumped shoulders
            if (dejectedBlend > 0.001f)
            {
                targetHipsOffset.y = Mathf.Lerp(targetHipsOffset.y, targetHipsOffset.y - 0.035f, dejectedBlend);
                targetSpinePitch = Mathf.Lerp(targetSpinePitch, targetSpinePitch + 18f, dejectedBlend);
                targetHeadPitch = Mathf.Lerp(targetHeadPitch, 26f, dejectedBlend);
                targetHeadYaw = Mathf.Lerp(targetHeadYaw, Mathf.Sin(_idleTime * 1.4f) * 8f, dejectedBlend);
                targetHeadRoll = Mathf.Lerp(targetHeadRoll, 5f, dejectedBlend);
            }

            // Advance springs
            Vector3 hipsOffset = _hipsOffsetSpring.Step(targetHipsOffset, 12f, stepDt);
            float hipsPitch = _hipsPitchSpring.Step(targetHipsPitch, 11f, stepDt);
            float hipsRoll = _hipsRollSpring.Step(targetHipsRoll, 11f, stepDt);
            float spinePitch = _spinePitchSpring.Step(targetSpinePitch, 11f, stepDt);
            float spineRoll = _spineRollSpring.Step(targetSpineRoll, 11f, stepDt);
            float spineYaw = _spineYawSpring.Step(targetSpineYaw, 10f, stepDt);
            float headYaw = _headYawSpring.Step(targetHeadYaw, 12f, stepDt);
            float headPitch = _headPitchSpring.Step(targetHeadPitch, 12f, stepDt);
            float headRoll = _headRollSpring.Step(targetHeadRoll, 11f, stepDt);

            // Apply hips transform
            if (_hips >= 0)
            {
                if (_hasSeat)
                {
                    Vector3 seatWorld = space.TransformPoint(_seat.HipsPos + hipsOffset);
                    _bones[_hips].position = seatWorld;
                    _bones[_hips].rotation = space.rotation * Quaternion.Euler(hipsPitch, 0f, hipsRoll);
                    _lastSeatWorldPos = seatWorld;
                    _hasLastSeatPos = true;
                }
                else
                {
                    _bones[_hips].localPosition = _bindLocalPos[_hips] + hipsOffset;
                    _bones[_hips].localRotation = Quaternion.Euler(hipsPitch, 0f, hipsRoll);
                }
            }

            // Split torso motion cleanly across spine (45%) and chest (55%).
            if (_spine >= 0)
                _bones[_spine].localRotation = Quaternion.Euler(spinePitch * 0.45f, spineYaw * 0.40f, spineRoll * 0.45f);
            if (_chest >= 0)
                _bones[_chest].localRotation = Quaternion.Euler(spinePitch * 0.55f, spineYaw * 0.60f, spineRoll * 0.55f);

            // Clavicle breathing + dejected slump + celebration shoulder lift.
            float clavBreath = breath * 1.5f;
            float clavSlump = dejectedBlend * 10f;
            if (_clavL >= 0)
                _bones[_clavL].localRotation = Quaternion.Euler(clavSlump, 0f, clavBreath - clavSlump * 0.6f);
            if (_clavR >= 0)
                _bones[_clavR].localRotation = Quaternion.Euler(clavSlump - celebrateBlend * 10f, 0f,
                    -clavBreath + clavSlump * 0.6f + celebrateBlend * 22f);

            // Nobody lets go of the bars: an upper body that hangs too far off comes back until both hands reach.
            if (_hasSeat && _seat.UseArmIK)
                PullTorsoIntoReach(space, rigScale, 1f - Mathf.SmoothStep(0f, 1f, celebrateBlend * 4f));

            // 3. LOOK (neck + head, with horizon leveling on bikes/planes) -------------------
            ApplyLook(space, headYaw, headPitch, headRoll, horizonLevelWeight);

            // 4. ANALYTIC TWO-BONE IK FOR ARMS & LEGS + 5. HAND/FOOT TARGET ROTATIONS -------
            if (_hasSeat)
            {
                // Legs first (independent of arms)
                if (_seat.UseLegIK)
                {
                    Vector3 footLPos, footRPos;
                    Quaternion footLRot, footRRot;
                    ResolveTarget(_seat.FootLeftTarget, _seat.FootLeftPos, _seat.FootLeftRot, space, out footLPos, out footLRot);
                    ResolveTarget(_seat.FootRightTarget, _seat.FootRightPos, _seat.FootRightRot, space, out footRPos, out footRRot);

                    Vector3 kneeLDirLocal = _seat.KneeLeftDir;
                    Vector3 kneeRDirLocal = _seat.KneeRightDir;

                    // Bike hang-off: inside knee opens up to 45 degrees into the corner.
                    if (isBike)
                    {
                        float hang = _hangSpring.Value;
                        if (hang > 0.01f)
                            kneeRDirLocal = Quaternion.AngleAxis(45f * Mathf.Clamp01(hang), Vector3.up) * kneeRDirLocal;
                        else if (hang < -0.01f)
                            kneeLDirLocal = Quaternion.AngleAxis(-45f * Mathf.Clamp01(-hang), Vector3.up) * kneeLDirLocal;
                    }

                    Vector3 kneeLWorld = space.TransformDirection(kneeLDirLocal);
                    Vector3 kneeRWorld = space.TransformDirection(kneeRDirLocal);

                    SolveTwoBoneIK(_thighL, _shinL, _footL, in _legBindL, footLPos, kneeLWorld, rigScale, true, footLRot);
                    SolveTwoBoneIK(_thighR, _shinR, _footR, in _legBindR, footRPos, kneeRWorld, rigScale, true, footRRot);
                }

                // Arms
                if (_seat.UseArmIK)
                {
                    Vector3 handLPos, handRPos;
                    Quaternion handLRot, handRRot;
                    ResolveTarget(_seat.HandLeftTarget, _seat.HandLeftPos, _seat.HandLeftRot, space, out handLPos, out handLRot);
                    ResolveTarget(_seat.HandRightTarget, _seat.HandRightPos, _seat.HandRightRot, space, out handRPos, out handRRot);

                    Vector3 elbowLDirLocal = _seat.ElbowLeftDir;
                    Vector3 elbowRDirLocal = _seat.ElbowRightDir;

                    // Bike hang-off: outside elbow lifts up over the tank.
                    if (isBike)
                    {
                        float hang = _hangSpring.Value;
                        if (hang > 0.01f)
                            elbowLDirLocal = (elbowLDirLocal + Vector3.up * (0.95f * Mathf.Clamp01(hang))).normalized;
                        else if (hang < -0.01f)
                            elbowRDirLocal = (elbowRDirLocal + Vector3.up * (0.95f * Mathf.Clamp01(-hang))).normalized;
                    }

                    Vector3 elbowLWorld = space.TransformDirection(elbowLDirLocal);
                    Vector3 elbowRWorld = space.TransformDirection(elbowRDirLocal);

                    // Left arm always grips the bar/wheel.
                    SolveTwoBoneIK(_upArmL, _foreArmL, _handL, in _armBindL, handLPos, elbowLWorld, rigScale, true, handLRot);

                    // Right arm lifts and pumps a fist while celebrating.
                    if (celebrateBlend > 0.01f)
                    {
                        Transform anchorT = _chest >= 0 ? _bones[_chest] : (_hips >= 0 ? _bones[_hips] : transform);
                        float pumpWave = Mathf.Sin(_idleTime * 8.5f);
                        Vector3 fistPos = anchorT.position
                            + space.right * (0.30f * rigScale)
                            + space.up * ((0.54f + 0.14f * pumpWave) * rigScale)
                            + space.forward * (0.10f * rigScale);
                        Vector3 targetR = Vector3.Lerp(handRPos, fistPos, celebrateBlend);
                        Vector3 celebElbow = space.TransformDirection(new Vector3(0.85f, -0.35f, 0.25f).normalized);
                        Vector3 poleR = Vector3.Slerp(elbowRWorld, celebElbow, celebrateBlend);
                        Quaternion fistRot = space.rotation * Quaternion.Euler(-75f, 0f, -15f);
                        Quaternion rotR = Quaternion.Slerp(handRRot, fistRot, celebrateBlend);
                        SolveTwoBoneIK(_upArmR, _foreArmR, _handR, in _armBindR, targetR, poleR, rigScale, true, rotR);
                    }
                    else
                    {
                        SolveTwoBoneIK(_upArmR, _foreArmR, _handR, in _armBindR, handRPos, elbowRWorld, rigScale, true, handRRot);
                    }
                }
            }
            else if (celebrateBlend > 0.01f && _armBindR.Valid)
            {
                // Standing podium celebration: pump right fist in the air.
                Transform anchorT = _chest >= 0 ? _bones[_chest] : transform;
                float pumpWave = Mathf.Sin(_idleTime * 8.5f);
                Vector3 fistPos = anchorT.position
                    + transform.right * (0.30f * rigScale)
                    + transform.up * ((0.56f + 0.14f * pumpWave) * rigScale)
                    + transform.forward * (0.12f * rigScale);
                Vector3 poleR = transform.TransformDirection(new Vector3(0.85f, -0.35f, 0.25f).normalized);
                Quaternion fistRot = transform.rotation * Quaternion.Euler(-75f, 0f, -15f);
                SolveTwoBoneIK(_upArmR, _foreArmR, _handR, in _armBindR, fistPos, poleR, rigScale, true, fistRot);
            }

            // 6. SCARF VERLET CHAIN ----------------------------------------------------------
            UpdateScarf(space, rigScale, stepDt);
        }

        void EvaluateRealCarPose(Transform space, float rigScale, float stepDt)
        {
            EnsureController(stepDt > 0f);
            if (!_realWheelCached) CacheRealSteeringWheel();
            if (!_realSpringsInit)
            {
                _realChestPitch.Reset(_seat.ChestPitchDeg);
                _realChestRoll.Reset(0f);
                _realHeadPitch.Reset(0f);
                _realHeadRoll.Reset(0f);
                _realLandGive.Reset(0f);
                _realSpringsInit = true;
            }

            float speed = Mathf.Clamp01(_state.SpeedFactor);
            float steer = Mathf.Clamp(_state.Steer, -1f, 1f);
            float throttle = Mathf.Clamp(_state.Throttle, -1f, 1f);
            float landImpact = Mathf.Clamp01(_state.LandImpact);
            float bump = Mathf.Clamp01(_state.Bump);
            float ax = Mathf.Clamp(_state.AccelLocal.x, -14f, 14f);
            float az = Mathf.Clamp(_state.AccelLocal.z, -14f, 14f);

            float celebrateBlend = _celebrateSpring.Step(_state.Celebrate ? 1f : 0f, 8f, stepDt);
            float dejectedBlend = _dejectedSpring.Step(_state.Dejected ? 1f : 0f, 6f, stepDt);
            Vector3 hitSmooth = _hitSpring.Step(_state.HitLocal, 16f, stepDt);
            Vector3 clampedHit = hitSmooth.sqrMagnitude > 1e-5f ? Vector3.ClampMagnitude(hitSmooth, 1.5f) : Vector3.zero;

            // Breathing stays alive at every speed.
            float restWeight = Mathf.Clamp01(1f - speed * 5f) * (1f - celebrateBlend) * (1f - dejectedBlend);
            float breathRate = 2.0f + speed * 2.2f + (_state.Boosting ? 1.5f : 0f);
            float breath = Mathf.Sin(_idleTime * breathRate);

            // Landing impulse: arms and knees give, head nods once.
            bool freshLanding = (landImpact > _prevRealLandImpact + 0.05f)
                             || (_wasAirborneReal && !_state.Airborne && landImpact > 0.04f);
            if (freshLanding)
            {
                _realLandGive.Velocity += landImpact * 9.5f;
                _realHeadPitch.Velocity += landImpact * 110f;
            }
            _prevRealLandImpact = landImpact;
            _wasAirborneReal = _state.Airborne;

            float landGive = Mathf.Clamp(_realLandGive.Step(0f, 2.6f, 0.55f, stepDt), -0.15f, 1.0f);
            float posLandGive = Mathf.Max(0f, landGive);

            // Blinking rhythm (3.0..5.2 s deterministic interval, 0.14 s blink pulse).
            float blinkPulse = 0f;
            if (stepDt > 0f)
            {
                if (_blinkTimer > 0f)
                {
                    _blinkTimer = Mathf.Max(0f, _blinkTimer - stepDt);
                    float bu = 1f - (_blinkTimer / 0.14f);
                    blinkPulse = Mathf.Sin(bu * Mathf.PI);
                }
                else
                {
                    _blinkCooldown -= stepDt;
                    if (_blinkCooldown <= 0f)
                    {
                        _blinkTimer = 0.14f;
                        _blinkCooldown = 3.2f + Mathf.Repeat(_idleTime * 1.37f + 0.41f, 2.1f);
                    }
                }
            }
            if (_hasBlinkProp && _smr != null)
            {
                if (_blinkMpb == null) _blinkMpb = new MaterialPropertyBlock();
                _smr.GetPropertyBlock(_blinkMpb);
                _blinkMpb.SetFloat(PropBlink, blinkPulse);
                _smr.SetPropertyBlock(_blinkMpb);
            }

            // 1. Hips held solidly by the seat (tiny vertical give on bumps/landings only).
            Vector3 targetHipsOffset = new Vector3(0f, -posLandGive * 0.045f - bump * 0.012f, 0f);
            if (celebrateBlend > 0.001f)
                targetHipsOffset.y = Mathf.Lerp(targetHipsOffset.y, targetHipsOffset.y + 0.045f, celebrateBlend);
            if (dejectedBlend > 0.001f)
                targetHipsOffset.y = Mathf.Lerp(targetHipsOffset.y, targetHipsOffset.y - 0.030f, dejectedBlend);

            Vector3 hipsOffset = _hipsOffsetSpring.Step(targetHipsOffset, 14f, stepDt);
            float hipsPitch = _hipsPitchSpring.Step(_seat.HipsPitchDeg, 12f, stepDt);

            // 2. Chest mass on spring (2.4 Hz, damping 0.5): leans outward <= 7 deg, forward <= 9 deg
            //    under braking, back <= 5 deg under power.
            float chestRollG = Mathf.Clamp((ax / 10f) * 7f, -7f, 7f);
            float chestPitchG = az < 0f
                ? Mathf.Clamp((-az / 10f) * 9f, 0f, 9f)
                : -Mathf.Clamp((az / 10f) * 5f, 0f, 5f);

            float hitChestRoll = clampedHit.x * 7f;
            float hitChestPitch = clampedHit.z * 6f;

            float chestRollTarget = Mathf.Clamp(chestRollG + hitChestRoll, -9.5f, 9.5f);
            float chestPitchTarget = _seat.ChestPitchDeg + chestPitchG + breath * 1.4f
                                   + posLandGive * 5f + bump * 2.5f + hitChestPitch;
            float chestYawTarget = steer * 3.5f;

            if (celebrateBlend > 0.001f)
            {
                float pump = Mathf.Sin(_idleTime * 8.5f);
                chestPitchTarget = Mathf.Lerp(chestPitchTarget, -6f + pump * 3f, celebrateBlend);
                chestRollTarget = Mathf.Lerp(chestRollTarget, -5f, celebrateBlend);
                chestYawTarget = Mathf.Lerp(chestYawTarget, Mathf.Sin(_idleTime * 2.4f) * 12f, celebrateBlend);
            }
            if (dejectedBlend > 0.001f)
            {
                chestPitchTarget = Mathf.Lerp(chestPitchTarget, _seat.ChestPitchDeg + 16f, dejectedBlend);
            }

            float chestPitch = _realChestPitch.Step(chestPitchTarget, 2.4f, 0.5f, stepDt);
            float chestRoll = _realChestRoll.Step(chestRollTarget, 2.4f, 0.5f, stepDt);
            chestRoll = Mathf.Clamp(chestRoll, -10f, 10f);
            float spineYaw = _spineYawSpring.Step(chestYawTarget, 10f, stepDt);

            // 3. Head mass in series behind chest (2.4 Hz, damping 0.5).
            float chestPitchDelta = chestPitch - _seat.ChestPitchDeg;
            float headPitchTarget = chestPitchDelta * 0.45f + chestPitchG * 0.25f
                                  + clampedHit.z * 5f + blinkPulse * 0.6f
                                  + restWeight * Mathf.Sin(_idleTime * 0.45f) * 2.2f;
            if (celebrateBlend > 0.001f)
                headPitchTarget = Mathf.Lerp(headPitchTarget, -8f + Mathf.Sin(_idleTime * 4.8f) * 4f, celebrateBlend);
            if (dejectedBlend > 0.001f)
                headPitchTarget = Mathf.Lerp(headPitchTarget, 14f, dejectedBlend);

            float headPitch = Mathf.Clamp(_realHeadPitch.Step(headPitchTarget, 2.4f, 0.5f, stepDt), -14f, 14f);

            float headRollDrive = chestRoll * 0.45f;
            float headRollSeries = _realHeadRoll.Step(headRollDrive, 2.4f, 0.5f, stepDt);
            // Dynamic roll lag from series spring; decays to 0 in steady corners so steady leveling = exact 55%.
            float headRollLag = Mathf.Clamp((headRollSeries - headRollDrive) * 0.75f, -6f, 6f);

            // 4. Look into the bend BEFORE turning in (up to 32 deg), plus 0.6 s rival glance <= once/6 s.
            float bendLookYaw = (_controller != null && _controller.HasBendAhead)
                ? Mathf.Clamp(_controller.BendAheadDeg, -32f, 32f)
                : Mathf.Clamp(steer * 32f, -32f, 32f);
            float targetHeadYaw = bendLookYaw + restWeight * Mathf.Sin(_idleTime * 0.72f) * 7f - clampedHit.x * 8f;

            UpdateRealRivalGlance(space, speed, celebrateBlend, dejectedBlend, stepDt, ref targetHeadYaw);

            if (celebrateBlend > 0.001f)
                targetHeadYaw = Mathf.Lerp(targetHeadYaw, Mathf.Sin(_idleTime * 2.4f) * 26f, celebrateBlend);
            if (dejectedBlend > 0.001f)
                targetHeadYaw = Mathf.Lerp(targetHeadYaw, Mathf.Sin(_idleTime * 1.4f) * 8f, dejectedBlend);

            float headYaw = _headYawSpring.Step(targetHeadYaw, 11f, stepDt);

            // 5. Apply hips, spine, chest, clavicles (breathing + 3 deg wheel follow) and look.
            if (_hips >= 0)
            {
                Vector3 seatWorld = space.TransformPoint(_seat.HipsPos + hipsOffset);
                _bones[_hips].position = seatWorld;
                _bones[_hips].rotation = space.rotation * Quaternion.Euler(hipsPitch, 0f, 0f);
                _lastSeatWorldPos = seatWorld;
                _hasLastSeatPos = true;
            }

            if (_spine >= 0)
                _bones[_spine].localRotation = Quaternion.Euler(chestPitch * 0.45f, spineYaw * 0.40f, chestRoll * 0.45f);
            if (_chest >= 0)
                _bones[_chest].localRotation = Quaternion.Euler(chestPitch * 0.55f, spineYaw * 0.60f, chestRoll * 0.55f);

            float wheelAngleDeg = MeasureRealSteeringWheelDeg(steer);
            float wheelNorm = Mathf.Clamp(wheelAngleDeg / 110f, -1f, 1f);
            float clavBreath = breath * 1.5f;
            float clavSlump = dejectedBlend * 10f;
            float shoulderYaw = wheelNorm * 3.0f;
            float shoulderRoll = -wheelNorm * 3.0f;
            if (_clavL >= 0)
                _bones[_clavL].localRotation = Quaternion.Euler(
                    clavSlump - wheelNorm * 1.0f, shoulderYaw, clavBreath - clavSlump * 0.6f + shoulderRoll);
            if (_clavR >= 0)
                _bones[_clavR].localRotation = Quaternion.Euler(
                    clavSlump - celebrateBlend * 10f + wheelNorm * 1.0f, shoulderYaw,
                    -clavBreath + clavSlump * 0.6f + celebrateBlend * 22f + shoulderRoll);

            // Eyes lift to keep level (55% roll correction); neck tilt strictly <= 14 deg from chest.
            ApplyLookReal(space, headYaw, headPitch, headRollLag, 0.55f, 14f);

            // 6. Legs IK (knees give on landing while feet stay on pedals).
            if (_seat.UseLegIK)
            {
                Vector3 footLPos, footRPos;
                Quaternion footLRot, footRRot;
                ResolveTarget(_seat.FootLeftTarget, _seat.FootLeftPos, _seat.FootLeftRot, space, out footLPos, out footLRot);
                ResolveTarget(_seat.FootRightTarget, _seat.FootRightPos, _seat.FootRightRot, space, out footRPos, out footRRot);

                Vector3 kneeLDir = _seat.KneeLeftDir;
                Vector3 kneeRDir = _seat.KneeRightDir;
                if (posLandGive > 0.001f)
                {
                    kneeLDir = (kneeLDir + new Vector3(-0.12f, 0.28f, 0f) * posLandGive).normalized;
                    kneeRDir = (kneeRDir + new Vector3( 0.12f, 0.28f, 0f) * posLandGive).normalized;
                }

                SolveTwoBoneIK(_thighL, _shinL, _footL, in _legBindL, footLPos, space.TransformDirection(kneeLDir), rigScale, true, footLRot);
                SolveTwoBoneIK(_thighR, _shinR, _footR, in _legBindR, footRPos, space.TransformDirection(kneeRDir), rigScale, true, footRRot);
            }

            // 7. Arms IK: real 9-and-3 wheel grip (outer hand slides > 100 deg) + 0.45 s gear shifts.
            if (_seat.UseArmIK)
            {
                Vector3 handLPos, handRPos;
                Quaternion handLRot, handRRot;
                ResolveRealSteeringHands(space, wheelAngleDeg, out handLPos, out handLRot, out handRPos, out handRRot);

                Vector3 elbowLDir = (_seat.ElbowLeftDir + new Vector3(-0.10f, -0.14f, -0.08f)).normalized;
                Vector3 elbowRDir = (_seat.ElbowRightDir + new Vector3( 0.10f, -0.14f, -0.08f)).normalized;
                if (posLandGive > 0.001f)
                {
                    elbowLDir = (elbowLDir + new Vector3(-0.24f, -0.22f, 0f) * posLandGive).normalized;
                    elbowRDir = (elbowRDir + new Vector3( 0.24f, -0.22f, 0f) * posLandGive).normalized;
                }

                // Gear changes at 30%, 55%, 78% of top speed while accelerating and |steer| < 0.35.
                UpdateRealGearShift(speed, throttle, steer, celebrateBlend, dejectedBlend, stepDt);

                Vector3 elbowLWorld = space.TransformDirection(elbowLDir);
                Vector3 elbowRWorld = space.TransformDirection(elbowRDir);

                SolveTwoBoneIK(_upArmL, _foreArmL, _handL, in _armBindL, handLPos, elbowLWorld, rigScale, true, handLRot);

                if (celebrateBlend > 0.01f)
                {
                    Transform anchorT = _chest >= 0 ? _bones[_chest] : (_hips >= 0 ? _bones[_hips] : transform);
                    float pumpWave = Mathf.Sin(_idleTime * 8.5f);
                    Vector3 fistPos = anchorT.position
                        + space.right * (0.30f * rigScale)
                        + space.up * ((0.54f + 0.14f * pumpWave) * rigScale)
                        + space.forward * (0.10f * rigScale);
                    Vector3 targetR = Vector3.Lerp(handRPos, fistPos, celebrateBlend);
                    Vector3 celebElbow = space.TransformDirection(new Vector3(0.85f, -0.35f, 0.25f).normalized);
                    Vector3 poleR = Vector3.Slerp(elbowRWorld, celebElbow, celebrateBlend);
                    Quaternion fistRot = space.rotation * Quaternion.Euler(-75f, 0f, -15f);
                    Quaternion rotR = Quaternion.Slerp(handRRot, fistRot, celebrateBlend);
                    SolveTwoBoneIK(_upArmR, _foreArmR, _handR, in _armBindR, targetR, poleR, rigScale, true, rotR);
                }
                else if (_shiftTimer > 0f)
                {
                    Vector3 shiftPos;
                    Quaternion shiftRot;
                    float shiftWeight;
                    EvaluateGearShiftHand(space, handRPos, handRRot, out shiftPos, out shiftRot, out shiftWeight);
                    Vector3 shiftElbow = space.TransformDirection(new Vector3(0.84f, -0.44f, -0.42f).normalized);
                    Vector3 poleR = Vector3.Slerp(elbowRWorld, shiftElbow, shiftWeight);
                    SolveTwoBoneIK(_upArmR, _foreArmR, _handR, in _armBindR, shiftPos, poleR, rigScale, true, shiftRot);
                }
                else
                {
                    SolveTwoBoneIK(_upArmR, _foreArmR, _handR, in _armBindR, handRPos, elbowRWorld, rigScale, true, handRRot);
                }
            }
        }

        void UpdateRealRivalGlance(Transform space, float speed, float celebrateBlend, float dejectedBlend,
                                   float stepDt, ref float targetHeadYaw)
        {
            if (_rivalGlanceCooldown > 0f)
                _rivalGlanceCooldown = Mathf.Max(0f, _rivalGlanceCooldown - stepDt);

            if (_rivalGlanceTimer > 0f)
            {
                _rivalGlanceTimer = Mathf.Max(0f, _rivalGlanceTimer - stepDt);
                float elapsed = 0.6f - _rivalGlanceTimer;
                float w;
                if (elapsed < 0.12f)
                    w = Mathf.SmoothStep(0f, 1f, elapsed / 0.12f);
                else if (elapsed < 0.44f)
                    w = 1f;
                else
                    w = Mathf.SmoothStep(1f, 0f, (elapsed - 0.44f) / 0.16f);
                targetHeadYaw = Mathf.Lerp(targetHeadYaw, _rivalGlanceYaw, w);
                return;
            }

            if (_rivalGlanceCooldown > 0f || _controller == null || speed < 0.15f
                || celebrateBlend > 0.05f || dejectedBlend > 0.05f)
                return;

            var racers = PowerUpUser.ActiveRacers();
            if (racers == null || racers.Count <= 1) return;

            float bestDistSq = 25f; // within 5 m
            bool found = false;
            float bestYaw = 0f;

            for (int i = 0; i < racers.Count; i++)
            {
                var r = racers[i];
                if (r == null || r.Car == null || r.Car == _controller) continue;
                Vector3 local = space.InverseTransformPoint(r.Car.transform.position);
                float dSq = local.sqrMagnitude;
                if (dSq > bestDistSq) continue;
                if (Mathf.Abs(local.z) > 3.5f || Mathf.Abs(local.x) < 1.2f) continue;

                bestDistSq = dSq;
                bestYaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.8f, local.z + 1.5f)) * Mathf.Rad2Deg, -45f, 45f);
                found = true;
            }

            if (found)
            {
                _rivalGlanceYaw = bestYaw;
                _rivalGlanceTimer = 0.6f;
                _rivalGlanceCooldown = 6.0f;
            }
        }

        void ResolveRealSteeringHands(Transform space, float wheelAngleDeg,
                                      out Vector3 handLPos, out Quaternion handLRot,
                                      out Vector3 handRPos, out Quaternion handRRot)
        {
            if (_hasRealWheel && _realSteerWheel != null)
            {
                // Both hands grip 9 and 3 o'clock and travel with the wheel; above 100 deg the outer hand slides.
                float slideDeg = 0f;
                if (wheelAngleDeg > 100f)
                    slideDeg = (wheelAngleDeg - 100f) * 1.2f;
                else if (wheelAngleDeg < -100f)
                    slideDeg = (wheelAngleDeg + 100f) * 1.2f;

                float alphaL = (180f + (slideDeg > 0f ? slideDeg : 0f)) * Mathf.Deg2Rad;
                float alphaR = (0f + (slideDeg < 0f ? slideDeg : 0f)) * Mathf.Deg2Rad;

                Vector3 radL = _realWheelRight * Mathf.Cos(alphaL) + _realWheelUp * Mathf.Sin(alphaL);
                Vector3 radR = _realWheelRight * Mathf.Cos(alphaR) + _realWheelUp * Mathf.Sin(alphaR);

                handLPos = _realSteerWheel.TransformPoint(radL * _realRimRadius);
                handLRot = _realSteerWheel.rotation * Quaternion.LookRotation(_realSteerAxis, radL);

                handRPos = _realSteerWheel.TransformPoint(radR * _realRimRadius);
                handRRot = _realSteerWheel.rotation * Quaternion.LookRotation(_realSteerAxis, radR);
                return;
            }

            ResolveTarget(_seat.HandLeftTarget, _seat.HandLeftPos, _seat.HandLeftRot, space, out handLPos, out handLRot);
            ResolveTarget(_seat.HandRightTarget, _seat.HandRightPos, _seat.HandRightRot, space, out handRPos, out handRRot);
        }

        void UpdateRealGearShift(float speed, float throttle, float steer,
                                 float celebrateBlend, float dejectedBlend, float stepDt)
        {
            if (_shiftTimer > 0f)
            {
                _shiftTimer = Mathf.Max(0f, _shiftTimer - stepDt);
                // If steering spikes hard while reaching out, turn smoothly back to the wheel.
                if (Mathf.Abs(steer) > 0.60f && _shiftTimer > 0.225f)
                    _shiftTimer = 0.45f - _shiftTimer;
            }

            // Downshift tracker with hysteresis so bumpy speed never chatters gears.
            if (_realGear >= 3 && speed < 0.70f) _realGear = 2;
            if (_realGear >= 2 && speed < 0.48f) _realGear = 1;
            if (_realGear >= 1 && speed < 0.24f) _realGear = 0;

            int nextGear = _realGear;
            if (_realGear == 0 && speed >= 0.30f) nextGear = 1;
            else if (_realGear == 1 && speed >= 0.55f) nextGear = 2;
            else if (_realGear == 2 && speed >= 0.78f) nextGear = 3;

            if (nextGear > _realGear)
            {
                _realGear = nextGear;
                bool canShift = throttle > 0.15f
                             && Mathf.Abs(steer) < 0.35f
                             && !_state.Airborne
                             && _shiftTimer <= 0f
                             && celebrateBlend < 0.05f
                             && dejectedBlend < 0.05f;
                if (canShift)
                {
                    _shiftTimer = 0.45f;
                    _shiftGearDir = (_realGear & 1) == 1 ? -1 : 1;
                }
            }
        }

        void EvaluateGearShiftHand(Transform space, Vector3 wheelHandPos, Quaternion wheelHandRot,
                                   out Vector3 outPos, out Quaternion outRot, out float shiftWeight)
        {
            float u = Mathf.Clamp01(1f - (_shiftTimer / 0.45f));
            Vector3 leverLocal = RealGearLeverLocal;
            float arcLift = 0f;

            if (u < 0.36f)
            {
                float t = u / 0.36f;
                shiftWeight = t * t * (3f - 2f * t);
                arcLift = Mathf.Sin(t * Mathf.PI);
            }
            else if (u < 0.64f)
            {
                float t = (u - 0.36f) / 0.28f;
                shiftWeight = 1f;
                leverLocal.z += Mathf.Sin(t * Mathf.PI) * 0.035f * _shiftGearDir;
            }
            else
            {
                float t = (u - 0.64f) / 0.36f;
                float ease = t * t * (3f - 2f * t);
                shiftWeight = 1f - ease;
                arcLift = Mathf.Sin(t * Mathf.PI);
            }

            Vector3 leverWorld = space.TransformPoint(leverLocal);
            Vector3 arcWorld = space.TransformDirection(new Vector3(0.04f, 0.035f, 0f)) * arcLift;
            outPos = Vector3.Lerp(wheelHandPos, leverWorld, shiftWeight) + arcWorld;

            Quaternion knobRot = space.rotation * Quaternion.Euler(24f, 12f, -72f);
            outRot = Quaternion.Slerp(wheelHandRot, knobRot, shiftWeight);
        }

        void ApplyLookReal(Transform space, float yawDeg, float pitchDeg, float rollLagDeg,
                           float horizonLevelWeight, float maxNeckTiltDeg)
        {
            if (_head < 0) return;

            Transform chestT = _chest >= 0 ? _bones[_chest] : (_spine >= 0 ? _bones[_spine] : (_hips >= 0 ? _bones[_hips] : transform));
            Quaternion chestRot = chestT.rotation;

            yawDeg = Mathf.Clamp(yawDeg, -45f, 45f);
            pitchDeg = Mathf.Clamp(pitchDeg, -14f, 14f);

            Vector3 lookFwd = space.TransformDirection(Quaternion.Euler(pitchDeg, yawDeg, 0f) * Vector3.forward);
            Vector3 chestUp = chestRot * Vector3.up;
            Vector3 targetUp = Vector3.Slerp(chestUp, Vector3.up, Mathf.Clamp01(horizonLevelWeight));
            if (Mathf.Abs(rollLagDeg) > 0.01f)
                targetUp = Quaternion.AngleAxis(-rollLagDeg, lookFwd) * targetUp;

            if (Mathf.Abs(Vector3.Dot(lookFwd, targetUp)) > 0.96f)
                targetUp = chestUp;

            Quaternion desiredHead = Quaternion.LookRotation(lookFwd, targetUp);

            // Swing-twist clamp around chest up: keep neck pitch/roll tilt strictly <= maxNeckTiltDeg (14 deg)
            // while allowing natural axial yaw to look 32 deg into bends and glance at rivals.
            Quaternion rel = Quaternion.Inverse(chestRot) * desiredHead;
            Quaternion twist = new Quaternion(0f, rel.y, 0f, rel.w);
            float twistMag = Mathf.Sqrt(twist.y * twist.y + twist.w * twist.w);
            if (twistMag > 1e-5f)
            {
                twist.y /= twistMag;
                twist.w /= twistMag;
            }
            else
            {
                twist = Quaternion.identity;
            }
            Quaternion swing = rel * Quaternion.Inverse(twist);
            float swingAngle = Quaternion.Angle(Quaternion.identity, swing);
            if (swingAngle > maxNeckTiltDeg)
                swing = Quaternion.Slerp(Quaternion.identity, swing, maxNeckTiltDeg / swingAngle);

            desiredHead = chestRot * (swing * twist);

            if (_neck >= 0)
                _bones[_neck].rotation = Quaternion.Slerp(chestRot, desiredHead, 0.45f);
            _bones[_head].rotation = desiredHead;
        }

        void ResetBonesToBind()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].localPosition = _bindLocalPos[i];
                _bones[i].localRotation = Quaternion.identity;
            }
        }

        void ApplyLook(Transform space, float yawDeg, float pitchDeg, float rollDeg, float horizonLevelWeight)
        {
            if (_head < 0) return;

            Transform chestT = _chest >= 0 ? _bones[_chest] : (_spine >= 0 ? _bones[_spine] : (_hips >= 0 ? _bones[_hips] : transform));
            Quaternion chestRot = chestT.rotation;

            yawDeg = Mathf.Clamp(yawDeg, -48f, 48f);
            pitchDeg = Mathf.Clamp(pitchDeg, -32f, 36f);
            rollDeg = Mathf.Clamp(rollDeg, -30f, 30f);

            Vector3 lookFwd = space.TransformDirection(Quaternion.Euler(pitchDeg, yawDeg, 0f) * Vector3.forward);
            Vector3 chestUp = chestRot * Vector3.up;
            Vector3 targetUp = Vector3.Slerp(chestUp, Vector3.up, Mathf.Clamp01(horizonLevelWeight));
            if (Mathf.Abs(rollDeg) > 0.01f)
                targetUp = Quaternion.AngleAxis(-rollDeg, lookFwd) * targetUp;

            if (Mathf.Abs(Vector3.Dot(lookFwd, targetUp)) > 0.96f)
                targetUp = chestUp;

            Quaternion desiredHead = Quaternion.LookRotation(lookFwd, targetUp);

            // Prevent impossible neck twist relative to chest while allowing full crouch look-ahead.
            float angleFromChest = Quaternion.Angle(chestRot, desiredHead);
            if (angleFromChest > 76f)
                desiredHead = Quaternion.Slerp(chestRot, desiredHead, 76f / angleFromChest);

            if (_neck >= 0)
                _bones[_neck].rotation = Quaternion.Slerp(chestRot, desiredHead, 0.50f);
            _bones[_head].rotation = desiredHead;
        }

        /// <summary>
        /// Turns the upper body about the waist, by as little as it takes, until both arms are long enough.
        /// Both arms pull at the same time, each by what it is short of: two equally short arms bend the body
        /// forward and do not twist it. <paramref name="rightHold"/> goes to 0 while the right hand leaves its grip.
        /// </summary>
        void PullTorsoIntoReach(Transform space, float rigScale, float rightHold)
        {
            int waist = _spine >= 0 ? _spine : _chest;
            if (waist < 0) return;

            Vector3 gripL, gripR;
            Quaternion rotL, rotR;
            ResolveTarget(_seat.HandLeftTarget, _seat.HandLeftPos, _seat.HandLeftRot, space, out gripL, out rotL);
            ResolveTarget(_seat.HandRightTarget, _seat.HandRightPos, _seat.HandRightRot, space, out gripR, out rotR);

            Transform pivot = _bones[waist];
            float left = MaxPullDeg, letGo = 0f;
            for (int i = 0; i < 8 && left > 0.05f; i++)
            {
                Vector3 shoulderL, dirL, shoulderR = Vector3.zero, dirR = Vector3.forward;
                float missL = MissingReach(_upArmL, in _armBindL, gripL, rotL, rigScale, out shoulderL, out dirL), missR = 0f;
                if (rightHold > 0.001f)
                {
                    missR = MissingReach(_upArmR, in _armBindR, gripR, rotR, rigScale, out shoulderR, out dirR);
                    if (i == 0) letGo = missR * (1f - rightHold);
                    missR = Mathf.Max(0f, missR - letGo);
                }
                if (missL < 0.002f && missR < 0.002f) return;

                // Turning by a small angle t about u brings an arm t * dot(u, lever) nearer to its grip.
                Vector3 leverL = Vector3.Cross(shoulderL - pivot.position, dirL);
                Vector3 leverR = Vector3.Cross(shoulderR - pivot.position, dirR);
                Vector3 axis = leverL * missL + leverR * missR;
                float size = axis.magnitude;
                if (size < 0.05f * rigScale * (missL + missR)) return;   // the grips are straight above or below the waist

                Vector3 u = axis / size;
                float nearL = Vector3.Dot(u, leverL), nearR = Vector3.Dot(u, leverR);
                float gain = missL * missL * nearL + missR * missR * nearR;
                float cost = missL * nearL * nearL + missR * nearR * nearR;
                if (gain <= 0f || cost <= 1e-6f) return;

                float turn = Mathf.Min(gain / cost * Mathf.Rad2Deg, left);
                pivot.rotation = Quaternion.AngleAxis(turn, u) * pivot.rotation;
                left -= turn;
            }
        }

        /// <summary>How much an arm is too short for its grip (m, 0 = long enough), and which way the shoulder has to go.</summary>
        float MissingReach(int upperIdx, in LimbBind bind, Vector3 grip, Quaternion gripRot, float rigScale, out Vector3 shoulder, out Vector3 dir)
        {
            shoulder = Vector3.zero;
            dir = Vector3.forward;
            if (!bind.Valid || upperIdx < 0) return 0f;
            shoulder = _bones[upperIdx].position;
            Vector3 way = grip - gripRot * (bind.JointToTargetCanonical * rigScale) - shoulder;
            float dist = way.magnitude;
            if (dist < 1e-4f) return 0f;
            dir = way / dist;
            return Mathf.Max(0f, dist - (bind.UpperLen + bind.LowerLen) * MaxReachFraction * rigScale);
        }

        void SolveTwoBoneIK(
            int rootIdx,
            int midIdx,
            int tipIdx,
            in LimbBind bind,
            Vector3 targetWorldPos,
            Vector3 poleWorldDir,
            float rigScale,
            bool applyTipRot,
            Quaternion targetWorldRot,
            bool applyTipOffset = true)
        {
            if (!bind.Valid || rootIdx < 0 || midIdx < 0 || tipIdx < 0) return;

            Transform rootT = _bones[rootIdx];
            Transform midT = _bones[midIdx];
            Transform tipT = _bones[tipIdx];

            float l1 = bind.UpperLen * rigScale;
            float l2 = bind.LowerLen * rigScale;
            if (l1 < 1e-4f || l2 < 1e-4f) return;

            Vector3 jointTargetPos = applyTipOffset
                ? targetWorldPos - targetWorldRot * (bind.JointToTargetCanonical * rigScale)
                : targetWorldPos;

            Vector3 aPos = rootT.position;
            Vector3 toTarget = jointTargetPos - aPos;
            float dist = toTarget.magnitude;

            float maxReach = (l1 + l2) * MaxReachFraction;
            float minReach = Mathf.Max(Mathf.Abs(l1 - l2) * 1.02f, 0.02f * rigScale);

            Vector3 dirToTarget;
            if (dist < 1e-5f)
            {
                dirToTarget = poleWorldDir.sqrMagnitude > 1e-5f ? poleWorldDir.normalized : Vector3.forward;
                dist = minReach;
            }
            else
            {
                dirToTarget = toTarget / dist;
                dist = Mathf.Clamp(dist, minReach, maxReach);
            }

            Vector3 bendDir = poleWorldDir - dirToTarget * Vector3.Dot(poleWorldDir, dirToTarget);
            if (bendDir.sqrMagnitude < 1e-6f)
            {
                Vector3 fallback = Mathf.Abs(dirToTarget.y) < 0.9f ? Vector3.up : Vector3.right;
                bendDir = Vector3.Cross(dirToTarget, fallback);
            }
            bendDir.Normalize();

            float cosAlpha = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinAlpha = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlpha * cosAlpha));

            Vector3 upperDir = (dirToTarget * cosAlpha + bendDir * sinAlpha).normalized;
            Vector3 midPos = aPos + upperDir * l1;
            Vector3 clampedTipPos = aPos + dirToTarget * dist;
            Vector3 lowerVec = clampedTipPos - midPos;
            Vector3 lowerDir = lowerVec.sqrMagnitude > 1e-8f ? lowerVec.normalized : upperDir;

            Vector3 planeNormal = Vector3.Cross(dirToTarget, bendDir);
            if (planeNormal.sqrMagnitude < 1e-8f)
            {
                planeNormal = Vector3.Cross(upperDir, Vector3.up);
                if (planeNormal.sqrMagnitude < 1e-8f) planeNormal = Vector3.right;
            }
            planeNormal.Normalize();

            Vector3 upperUp = Vector3.Cross(planeNormal, upperDir);
            Vector3 lowerUp = Vector3.Cross(planeNormal, lowerDir);

            rootT.rotation = Quaternion.LookRotation(upperDir, upperUp) * bind.InvBindUpper;
            midT.rotation = Quaternion.LookRotation(lowerDir, lowerUp) * bind.InvBindLower;

            if (applyTipRot)
                tipT.rotation = targetWorldRot * bind.InvBindEnd;
        }

        // =====================================================================================
        //  TUMBLING — non-Rigidbody cartoon roll + trailing spring limbs + 0.45 s hop back
        // =====================================================================================

        void EvaluateTumble(Transform space, float rigScale, float dt)
        {
            Vector3 seatedHipsPos = space.TransformPoint(_seat.HipsPos);
            Quaternion seatedHipsRot = space.rotation * Quaternion.Euler(_seat.HipsPitchDeg, 0f, 0f);

            if (!_tumbleActive)
            {
                _tumbleActive = true;
                _hopStarted = false;
                _tumbleElapsed = _state.TumbleTime > 0f ? _state.TumbleTime : 0f;

                _tumblePos = _hips >= 0 ? _bones[_hips].position : seatedHipsPos;
                _tumbleRot = _hips >= 0 ? _bones[_hips].rotation : seatedHipsRot;

                Vector3 carryVel = Vector3.zero;
                if (_hasLastSeatPos && dt > 1e-4f)
                    carryVel = Vector3.ClampMagnitude((seatedHipsPos - _lastSeatWorldPos) / dt, 22f);

                float sideSign = _state.LeanDeg >= 0f ? 1f : -1f;
                if (Mathf.Abs(_state.HitLocal.x) > 0.1f) sideSign = -Mathf.Sign(_state.HitLocal.x);

                _tumbleVel = carryVel * 0.72f + Vector3.up * 4.4f + space.right * (sideSign * 2.4f);
                _tumbleSpinAxis = (space.right * 0.78f + space.forward * (sideSign * 0.62f)).normalized;
                _tumbleGroundY = space.position.y + 0.34f * rigScale;

                _tumbleHandL.Reset(_handL >= 0 ? _bones[_handL].position : _tumblePos);
                _tumbleHandR.Reset(_handR >= 0 ? _bones[_handR].position : _tumblePos);
                _tumbleFootL.Reset(_footL >= 0 ? _bones[_footL].position : _tumblePos);
                _tumbleFootR.Reset(_footR >= 0 ? _bones[_footR].position : _tumblePos);
            }

            _tumbleElapsed += dt;
            float t = _state.TumbleTime > 0.001f ? _state.TumbleTime : _tumbleElapsed;
            _tumbleGroundY = Mathf.Lerp(_tumbleGroundY, space.position.y + 0.34f * rigScale, dt > 0f ? Mathf.Clamp01(dt * 8f) : 0f);

            ResetBonesToBind();

            bool hopping = t >= TumbleHopStart;
            float hopU = hopping ? Mathf.Clamp01((t - TumbleHopStart) / TumbleHopDuration) : 0f;
            float smoothHop = hopU * hopU * (3f - 2f * hopU);

            Vector3 hipsPos;
            Quaternion hipsRot;

            if (!hopping)
            {
                // Lively bouncing cartoon roll — never lies flat or still.
                _tumbleVel.y -= 14.5f * dt;
                _tumblePos += _tumbleVel * dt;

                if (_tumblePos.y < _tumbleGroundY)
                {
                    _tumblePos.y = _tumbleGroundY;
                    float bounce = Mathf.Max(2.1f, Mathf.Abs(_tumbleVel.y) * 0.52f);
                    _tumbleVel.y = bounce;
                    _tumbleVel.x *= 0.86f;
                    _tumbleVel.z *= 0.86f;
                }

                // Keep the tumbling rider within a clean visual tether around the sliding bike.
                Vector3 fromBike = _tumblePos - seatedHipsPos;
                Vector3 flatOffset = new Vector3(fromBike.x, 0f, fromBike.z);
                if (flatOffset.magnitude > 6.5f)
                {
                    flatOffset = flatOffset.normalized * 6.5f;
                    _tumblePos.x = seatedHipsPos.x + flatOffset.x;
                    _tumblePos.z = seatedHipsPos.z + flatOffset.z;
                }

                float rollSpeedDeg = Mathf.Lerp(540f, 240f, Mathf.Clamp01(t / TumbleHopStart));
                _tumbleRot = Quaternion.AngleAxis(rollSpeedDeg * dt, _tumbleSpinAxis) * _tumbleRot;

                hipsPos = _tumblePos;
                hipsRot = _tumbleRot;
            }
            else
            {
                if (!_hopStarted)
                {
                    _hopStarted = true;
                    _hopStartPos = _tumblePos;
                    _hopStartRot = _tumbleRot;
                }

                // Quick acrobatic hop back into the saddle over the last 0.45 s.
                float arcHeight = 4f * hopU * (1f - hopU) * 1.15f;
                hipsPos = Vector3.Lerp(_hopStartPos, seatedHipsPos, smoothHop) + Vector3.up * arcHeight;
                Quaternion tuckRot = Quaternion.Euler(Mathf.Sin(hopU * Mathf.PI) * 26f, 0f, 0f);
                hipsRot = Quaternion.Slerp(_hopStartRot, seatedHipsRot, smoothHop) * tuckRot;
                _tumblePos = hipsPos;
                _tumbleRot = hipsRot;
            }

            if (_hips >= 0)
            {
                _bones[_hips].position = hipsPos;
                _bones[_hips].rotation = hipsRot;
            }

            // Slight cartoon tuck in spine and springy head wobble while rolling.
            float tuckSpine = Mathf.Lerp(18f, _seat.ChestPitchDeg, smoothHop);
            if (_spine >= 0) _bones[_spine].localRotation = Quaternion.Euler(tuckSpine * 0.45f, 0f, 0f);
            if (_chest >= 0) _bones[_chest].localRotation = Quaternion.Euler(tuckSpine * 0.55f, 0f, 0f);
            if (_head >= 0)
            {
                float headBob = Mathf.Sin(t * 14f) * 16f * (1f - smoothHop);
                _bones[_head].localRotation = Quaternion.Euler(headBob, Mathf.Cos(t * 11f) * 14f * (1f - smoothHop), 0f);
            }

            // Trailing limb targets on critically damped springs, blending smoothly onto seat grips during hop.
            float flail = t * 9.5f;
            Vector3 desiredHandL = hipsPos + hipsRot * (new Vector3(-0.48f, 0.34f + 0.14f * Mathf.Sin(flail), 0.22f + 0.16f * Mathf.Cos(flail)) * rigScale);
            Vector3 desiredHandR = hipsPos + hipsRot * (new Vector3(0.48f, 0.34f - 0.14f * Mathf.Sin(flail), 0.22f - 0.16f * Mathf.Cos(flail)) * rigScale);
            Vector3 desiredFootL = hipsPos + hipsRot * (new Vector3(-0.26f, -0.52f + 0.14f * Mathf.Cos(flail), -0.10f + 0.18f * Mathf.Sin(flail)) * rigScale);
            Vector3 desiredFootR = hipsPos + hipsRot * (new Vector3(0.26f, -0.52f - 0.14f * Mathf.Cos(flail), -0.10f - 0.18f * Mathf.Sin(flail)) * rigScale);

            Vector3 trailHandL = _tumbleHandL.Step(desiredHandL, 9.5f, dt);
            Vector3 trailHandR = _tumbleHandR.Step(desiredHandR, 9.5f, dt);
            Vector3 trailFootL = _tumbleFootL.Step(desiredFootL, 9.5f, dt);
            Vector3 trailFootR = _tumbleFootR.Step(desiredFootR, 9.5f, dt);

            Vector3 seatHandLPos, seatHandRPos, seatFootLPos, seatFootRPos;
            Quaternion seatHandLRot, seatHandRRot, seatFootLRot, seatFootRRot;
            ResolveTarget(_seat.HandLeftTarget, _seat.HandLeftPos, _seat.HandLeftRot, space, out seatHandLPos, out seatHandLRot);
            ResolveTarget(_seat.HandRightTarget, _seat.HandRightPos, _seat.HandRightRot, space, out seatHandRPos, out seatHandRRot);
            ResolveTarget(_seat.FootLeftTarget, _seat.FootLeftPos, _seat.FootLeftRot, space, out seatFootLPos, out seatFootLRot);
            ResolveTarget(_seat.FootRightTarget, _seat.FootRightPos, _seat.FootRightRot, space, out seatFootRPos, out seatFootRRot);

            Vector3 seatHandLJoint = seatHandLPos - seatHandLRot * (_armBindL.JointToTargetCanonical * rigScale);
            Vector3 seatHandRJoint = seatHandRPos - seatHandRRot * (_armBindR.JointToTargetCanonical * rigScale);
            Vector3 seatFootLJoint = seatFootLPos - seatFootLRot * (_legBindL.JointToTargetCanonical * rigScale);
            Vector3 seatFootRJoint = seatFootRPos - seatFootRRot * (_legBindR.JointToTargetCanonical * rigScale);

            Vector3 handL = Vector3.Lerp(trailHandL, seatHandLJoint, smoothHop);
            Vector3 handR = Vector3.Lerp(trailHandR, seatHandRJoint, smoothHop);
            Vector3 footL = Vector3.Lerp(trailFootL, seatFootLJoint, smoothHop);
            Vector3 footR = Vector3.Lerp(trailFootR, seatFootRJoint, smoothHop);

            Vector3 elbowLPole = hipsRot * DefaultElbowLeftDir;
            Vector3 elbowRPole = hipsRot * DefaultElbowRightDir;
            Vector3 kneeLPole = hipsRot * DefaultKneeLeftDir;
            Vector3 kneeRPole = hipsRot * DefaultKneeRightDir;

            bool lockEnds = smoothHop > 0.75f;
            SolveTwoBoneIK(_upArmL, _foreArmL, _handL, in _armBindL, handL, elbowLPole, rigScale, lockEnds, seatHandLRot, false);
            SolveTwoBoneIK(_upArmR, _foreArmR, _handR, in _armBindR, handR, elbowRPole, rigScale, lockEnds, seatHandRRot, false);
            SolveTwoBoneIK(_thighL, _shinL, _footL, in _legBindL, footL, kneeLPole, rigScale, lockEnds, seatFootLRot, false);
            SolveTwoBoneIK(_thighR, _shinR, _footR, in _legBindR, footR, kneeRPole, rigScale, lockEnds, seatFootRRot, false);
        }

        // =====================================================================================
        //  SCARF — three-link Verlet chain blown back by speed
        // =====================================================================================

        void UpdateScarf(Transform space, float rigScale, float dt)
        {
            if (!_hasScarf) return;

            Transform scarfRootT = _bones[_scarf0];
            Transform anchorParent = scarfRootT.parent != null ? scarfRootT.parent : transform;
            Vector3 anchorPos = anchorParent.TransformPoint(_bindLocalPos[_scarf0]);
            Vector3 backDir = -space.forward;

            // Seed or snap after a large teleport/respawn.
            if (!_scarfSeeded || (anchorPos - _scarfCur[0]).sqrMagnitude > 25f)
            {
                _scarfSeeded = true;
                _scarfCur[0] = anchorPos;
                _scarfPrev[0] = anchorPos;
                for (int i = 1; i < 4; i++)
                {
                    Vector3 p = _scarfCur[i - 1] + backDir * (_scarfRestLen[i - 1] * rigScale);
                    _scarfCur[i] = p;
                    _scarfPrev[i] = p;
                }
            }

            if (dt > 0f)
            {
                float speed = Mathf.Clamp01(_state.SpeedFactor);
                float windMag = 4.5f + speed * 28f + (_state.Boosting ? 12f : 0f);
                Vector3 windAccel = backDir * windMag + Vector3.down * 6.5f;
                Vector3 sideAxis = space.right;
                Vector3 upAxis = space.up;
                float flutterAmp = 1.6f + speed * 7.5f;
                float dt2 = dt * dt;

                _scarfCur[0] = anchorPos;
                _scarfPrev[0] = anchorPos;

                for (int i = 1; i < 4; i++)
                {
                    Vector3 cur = _scarfCur[i];
                    Vector3 vel = (cur - _scarfPrev[i]) * 0.88f;
                    float wave = _idleTime * (7.5f + speed * 14f) - i * 1.45f;
                    Vector3 flutter = sideAxis * (Mathf.Sin(wave) * flutterAmp)
                                    + upAxis * (Mathf.Cos(wave * 1.37f) * flutterAmp * 0.45f);
                    _scarfPrev[i] = cur;
                    _scarfCur[i] = cur + vel + (windAccel + flutter) * dt2;
                }

                // Distance constraints (3 iterations keep the chain taut without stretching).
                for (int iter = 0; iter < 3; iter++)
                {
                    _scarfCur[0] = anchorPos;
                    for (int i = 1; i < 4; i++)
                    {
                        float rest = _scarfRestLen[i - 1] * rigScale;
                        Vector3 delta = _scarfCur[i] - _scarfCur[i - 1];
                        float dist = delta.magnitude;
                        if (dist > 1e-5f)
                            _scarfCur[i] = _scarfCur[i - 1] + delta * (rest / dist);
                        else
                            _scarfCur[i] = _scarfCur[i - 1] + backDir * rest;
                    }
                }
            }

            // Apply particle positions and orientations to scarf0, scarf1, scarf2.
            Vector3 upHint = space.up;
            ApplyScarfBone(_scarf0, _scarfCur[0], _scarfCur[1], _scarfInvBind[0], upHint);
            ApplyScarfBone(_scarf1, _scarfCur[1], _scarfCur[2], _scarfInvBind[1], upHint);
            ApplyScarfBone(_scarf2, _scarfCur[2], _scarfCur[3], _scarfInvBind[2], upHint);
        }

        void ApplyScarfBone(int boneIdx, Vector3 fromPos, Vector3 toPos, Quaternion invBind, Vector3 upHint)
        {
            Transform t = _bones[boneIdx];
            t.position = fromPos;
            Vector3 dir = toPos - fromPos;
            if (dir.sqrMagnitude < 1e-6f) return;
            dir.Normalize();
            Vector3 up = ProjectPerp(upHint, dir, Vector3.right);
            t.rotation = Quaternion.LookRotation(dir, up) * invBind;
        }

        static void ResolveTarget(Transform target, Vector3 localPos, Quaternion localRot, Transform space,
                                  out Vector3 worldPos, out Quaternion worldRot)
        {
            if (target != null)
            {
                worldPos = target.TransformPoint(localPos);
                worldRot = target.rotation * localRot;
            }
            else
            {
                worldPos = space.TransformPoint(localPos);
                worldRot = space.rotation * localRot;
            }
        }

        static Quaternion SafeQuat(Quaternion q)
        {
            return (q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f) ? Quaternion.identity : q;
        }

        static Vector3 ProjectPerp(Vector3 v, Vector3 axis, Vector3 fallback)
        {
            Vector3 p = v - axis * Vector3.Dot(v, axis);
            if (p.sqrMagnitude < 1e-6f)
                p = Vector3.Cross(axis, fallback);
            if (p.sqrMagnitude < 1e-6f)
                p = Vector3.Cross(axis, Vector3.right);
            return p.normalized;
        }
    }
}
