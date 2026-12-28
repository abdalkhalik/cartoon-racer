using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Slides a kinematic obstacle back and forth between two points. On water levels, buoys and
    /// floating logs additionally behave as buoyant, knockable floating bodies: buoys tilt, dip
    /// under the hull, and swing back on their anchor within ~1.5 s; logs dip under head-on hops
    /// or get pushed, turn slowly, and drift back to their path — deterministic in both play mode
    /// and headless edit-mode audits.
    /// </summary>
    public class MovingObstacle : MonoBehaviour
    {
        // ---- Wave-riding constants ------------------------------------------------------
        const float BuoyWaterOffset = 0.18f;      // m: sets buoy waterline bumper right on live waves
        const float LogWaterOffset = 0.14f;       // m: floats timber ~half-immersed on live waves
        const float BuoySecondaryBobAmp = 0.05f;  // m: subtle extra buoy heave even in calm bays
        const float WaveNormalTiltShare = 0.70f;  // unitless: gentle wave-slope rocking without flipping

        // ---- Buoy floating impact & anchor-return constants (~1.5 s swing-back) ---------
        const float BuoySpeedLossMin = 0.08f;     // unitless: grazing buoy speed loss (8%)
        const float BuoySpeedLossMax = 0.145f;    // unitless: dead-centre buoy speed loss (14.5%)
        const float BuoySidePushMin = 1.30f;      // m/s: minimum lateral nudge away from buoy
        const float BuoySidePushMax = 2.35f;      // m/s: maximum lateral nudge away from buoy
        const float BuoyHopMin = 1.00f;           // m/s: small upward hop on glancing buoy hit
        const float BuoyHopMax = 1.65f;           // m/s: small upward hop on dead-centre buoy hit
        const float BuoyBowPitchKick = 0.36f;     // rad/s: subtle nose-up pitch bump on buoy hit
        const float BuoyHitCooldown = 0.55f;      // s: per-boat cooldown so one pass impulses once
        const float BuoyAnchorOmega = 4.2f;       // rad/s: horizontal tether return frequency (~1.5 s settle)
        const float BuoyAnchorDamp = 6.2f;        // 1/s: horizontal tether damping (zeta ~0.74)
        const float BuoyMaxExcursion = 1.85f;     // m: max horizontal knock-aside on anchor chain
        const float BuoyDipOmega = 4.6f;          // rad/s: vertical buoyancy return frequency
        const float BuoyDipDamp = 6.8f;           // 1/s: vertical dip damping (resurfaces in ~1.4 s)
        const float BuoyMaxDip = 1.25f;           // m: max submersion depth under the hull
        const float BuoyTiltOmega = 4.4f;         // rad/s: pendulum righting frequency (~1.5 s upright)
        const float BuoyTiltDamp = 6.2f;          // 1/s: pendulum angular damping (zeta ~0.70)
        const float BuoyMaxTiltDeg = 78f;         // deg: max buoy knock-down lean angle
        const float BuoyKnockVelMin = 3.2f;       // m/s: minimum lateral buoy knock speed
        const float BuoyKnockVelMax = 5.2f;       // m/s: maximum lateral buoy knock speed
        const float BuoyDipImpulseMin = 2.8f;     // m/s: minimum downward dip speed under hull
        const float BuoyDipImpulseMax = 4.5f;     // m/s: maximum downward dip speed under hull
        const float BuoyTiltImpulseDeg = 320f;    // deg/s: angular knock impulse tilting buoy aside

        // ---- Floating log impact & slow drift-back constants ----------------------------
        const float LogHeadOnLossMin = 0.20f;     // unitless: head-on log ride-over min speed loss (20%)
        const float LogHeadOnLossMax = 0.27f;     // unitless: head-on log ride-over max speed loss (27%)
        const float LogGlanceLossMin = 0.11f;     // unitless: angled log glance min speed loss (11%)
        const float LogGlanceLossMax = 0.18f;     // unitless: angled log glance max speed loss (18%)
        const float LogGlancePerpMax = 0.52f;     // unitless: |dot(move, logNormal)| below which hit is pure glance
        const float LogHeadOnPerpMin = 0.78f;     // unitless: |dot(move, logNormal)| above which hit is pure head-on
        const float LogHeadOnHopSpeed = 3.15f;    // m/s: short upward hop riding over log head-on
        const float LogGlanceHopSpeed = 1.45f;    // m/s: mild hop on angled log glance
        const float LogHeadOnPitchKick = 1.05f;   // rad/s: nose-up pitch lift riding over log
        const float LogGlanceDeflect = 0.34f;     // unitless: velocity deflection share along log tangent on glance
        const float LogGlancePushSpeed = 2.10f;   // m/s: sideways separation off log on angled glance
        const float LogGlanceMaxYawRad = 1.15f;   // rad/s: cap on yaw nudge during angled log glance
        const float LogHitCooldown = 0.65f;       // s: per-boat cooldown so one crossing impulses once
        const float LogDriftOmega = 1.65f;        // rad/s: slow drift-back spring to patrol path (~2.5 s)
        const float LogDriftDamp = 3.0f;          // 1/s: water drag damping on log drift (zeta ~0.91)
        const float LogMaxDrift = 4.2f;           // m: max lateral/longitudinal drift off path
        const float LogYawOmega = 1.50f;          // rad/s: slow yaw return spring for turned log
        const float LogYawDamp = 2.6f;            // 1/s: rotational water drag damping on log yaw
        const float LogMaxYawDeg = 75f;           // deg: max yaw rotation when pushed at an angle
        const float LogDipOmega = 4.0f;           // rad/s: vertical buoyancy return frequency for timber
        const float LogDipDamp = 6.0f;            // 1/s: vertical damping for timber dip
        const float LogMaxDip = 1.10f;            // m: max timber dip under a riding hull
        const float LogRollOmega = 3.6f;          // rad/s: timber roll recovery frequency
        const float LogRollDamp = 5.2f;           // 1/s: timber roll damping
        const float LogPushVelGlance = 4.8f;      // m/s: push velocity imparted to log on angled hit
        const float LogPushVelHeadOn = 3.0f;      // m/s: push velocity imparted to log on head-on ride-over
        const float LogYawImpulseMin = 36f;       // deg/s: minimum yaw spin imparted to log
        const float LogYawImpulseMax = 92f;       // deg/s: maximum yaw spin at outer log end

        const int MaxTrackedBoats = 8;            // boats: zero-alloc per-obstacle cooldown slots

        enum FloatingObstacleKind
        {
            None = 0,
            Buoy = 1,
            Log = 2
        }

        public Vector3 PointA;
        public Vector3 PointB;
        public float Speed = 3.5f;
        public float Phase;
        public Vector3 SpinAxis = Vector3.zero;
        public float SpinSpeed;

        /// <summary>When true, rides <see cref="WaterSurface"/> height and normal instead of fixed Y.</summary>
        public bool RideWaterSurface;

        /// <summary>Height offset above live water elevation when <see cref="RideWaterSurface"/> is active.</summary>
        public float WaterSurfaceOffset = float.NaN;

        /// <summary>True when this obstacle is a buoyant knockable Buoy or FloatingLog on a water level.</summary>
        public bool IsFloatingWaterObstacle
        {
            get
            {
                EnsureFloatingInitialized();
                return _floatingKind != FloatingObstacleKind.None;
            }
        }

        Rigidbody _rb;
        Quaternion _baseRotation = Quaternion.identity;
        bool _isBuoyBob;
        bool _floatingInitDone;
        bool _boulderVisualsApplied;
        FloatingObstacleKind _floatingKind;
        Collider[] _solidColliders;
        float _buoyRadius = 0.85f;
        float _logHalfLength = 4.0f;
        float _logRadius = 0.55f;

        // Deterministic floating spring-damper perturbation state (zero allocations).
        Vector3 _dispOffset;
        Vector3 _dispVel;
        float _dipOffset;
        float _dipVel;
        Vector2 _tiltDeg;
        Vector2 _tiltVelDeg;
        float _yawOffsetDeg;
        float _yawVelDeg;
        float _rollOffsetDeg;
        float _rollVelDeg;

        // Per-boat hit cooldown table (deterministic against WaterSurface.Now).
        readonly CarController[] _hitBoats = new CarController[MaxTrackedBoats];
        readonly float[] _hitReadyAt = new float[MaxTrackedBoats];

        // Static registry of active floating water obstacles (shared across play & edit-mode audits).
        static readonly List<MovingObstacle> _floatingRegistry = new List<MovingObstacle>(64);
        static int _registryTrackRevision = -1;
        static int _lastAuditStepEpoch = -1;
        static int _lastAuditStepTick = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetFloatingStatics()
        {
            _floatingRegistry.Clear();
            _registryTrackRevision = -1;
            _lastAuditStepEpoch = -1;
            _lastAuditStepTick = -1;
            BoulderMeshKit.ClearCache();
        }

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
            }
            EnsureBoulderVisuals();
        }

        void OnDestroy()
        {
            _floatingRegistry.Remove(this);
        }

        void Start()
        {
            EnsureBoulderVisuals();
            EnsureFloatingInitialized();

            if (RideWaterSurface && WaterSurface.HasTrackField)
            {
                Vector3 pos;
                Quaternion rot;
                EvaluatePose(out pos, out rot);
                transform.SetPositionAndRotation(pos, rot);
                if (_rb != null)
                {
                    _rb.position = pos;
                    _rb.rotation = rot;
                }
            }
        }

        /// <summary>
        /// Upgrades crafted RollingBoulder visuals to cohesive, per-biome sculpted meshes
        /// (same colliders and ~2 m radius; Classic tier stays untouched).
        /// </summary>
        void EnsureBoulderVisuals()
        {
            if (_boulderVisualsApplied) return;
            _boulderVisualsApplied = true;

            if (LookSettings.Current == LookTier.Classic) return;
            if (RealLook.Active) return;
            if (gameObject.name != "RollingBoulder") return;

            Transform rockTr = transform.Find("Rock");
            Transform gumballTr = transform.Find("Gumball");
            Transform targetTr = rockTr != null ? rockTr : gumballTr;
            if (targetTr == null) return;

            var mf = targetTr.GetComponent<MeshFilter>();
            if (mf == null) return;

            // Leave NeonCity chrome/neon ball and RobotFactory riveted scrap ball as authored.
            if (transform.Find("ChromeBall") != null || transform.Find("Rivets") != null)
                return;

            TrackTheme theme = WorldLook.CurrentTheme;
            int variant = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 3f + transform.position.z * 7f)) & 1;
            if (mf.sharedMesh != null)
                BoulderMeshKit.TryParseThemeAndVariant(mf.sharedMesh.name, ref theme, ref variant);

            if (gumballTr != null) theme = TrackTheme.CandyCanyon;
            else if (transform.Find("LavaCore") != null) theme = TrackTheme.Volcano;
            else if (transform.Find("GeodeCrystals") != null) theme = TrackTheme.Mine;

            Mesh mesh = BoulderMeshKit.GetBoulderMesh(theme, variant);
            if (mesh != null)
                mf.sharedMesh = mesh;

            if (theme == TrackTheme.Volcano)
            {
                Transform coreTr = transform.Find("LavaCore");
                if (coreTr != null)
                {
                    var coreMf = coreTr.GetComponent<MeshFilter>();
                    if (coreMf != null)
                    {
                        Mesh coreMesh = BoulderMeshKit.GetVolcanoCoreMesh(variant);
                        if (coreMesh != null)
                            coreMf.sharedMesh = coreMesh;
                    }
                }
            }
        }

        /// <summary>
        /// Lazy one-time initialization safe in both Play mode and Edit-mode audits where
        /// <see cref="Awake"/> and <see cref="Start"/> are not guaranteed to run.
        /// </summary>
        void EnsureFloatingInitialized()
        {
            if (_floatingInitDone) return;
            _floatingInitDone = true;

            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }

            _baseRotation = transform.rotation;

            if (!RideWaterSurface && WaterSurface.HasTrackField)
                RideWaterSurface = true;

            if (!RideWaterSurface || !WaterSurface.HasTrackField)
                return;

            float dx = PointB.x - PointA.x;
            float dz = PointB.z - PointA.z;
            bool pureVerticalBob = dx * dx + dz * dz < 0.01f;
            string objName = gameObject.name;
            bool isBuoy = objName.StartsWith("Buoy") || pureVerticalBob;
            bool isLog = objName.StartsWith("FloatingLog");
            _isBuoyBob = isBuoy;

            if (isBuoy) _floatingKind = FloatingObstacleKind.Buoy;
            else if (isLog) _floatingKind = FloatingObstacleKind.Log;
            else _floatingKind = FloatingObstacleKind.None;

            if (float.IsNaN(WaterSurfaceOffset))
            {
                if (isBuoy) WaterSurfaceOffset = BuoyWaterOffset;
                else if (isLog) WaterSurfaceOffset = LogWaterOffset;
                else WaterSurfaceOffset = transform.position.y - WaterSurface.BaseHeight(transform.position.x, transform.position.z);
            }

            if (_floatingKind == FloatingObstacleKind.None)
                return;

            // Gather solid colliders (kept enabled for query/audit hit counts, ignored by boat rigidbodies)
            // and read exact trigger dimensions so hits adapt to every channel width.
            var cols = GetComponents<Collider>();
            int solidCount = 0;
            for (int i = 0; i < cols.Length; i++)
            {
                Collider c = cols[i];
                if (c == null) continue;
                if (c.isTrigger)
                {
                    var sp = c as SphereCollider;
                    if (sp != null) _buoyRadius = Mathf.Max(0.45f, sp.radius);
                    var bx = c as BoxCollider;
                    if (bx != null)
                    {
                        _logHalfLength = Mathf.Max(1.0f, bx.size.x * 0.5f);
                        _logRadius = Mathf.Max(0.35f, bx.size.z * 0.5f);
                    }
                }
                else
                {
                    solidCount++;
                }
            }

            if (solidCount > 0)
            {
                _solidColliders = new Collider[solidCount];
                int k = 0;
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null && !cols[i].isTrigger)
                        _solidColliders[k++] = cols[i];
                }
            }

            // Neutralize brute-force HazardImpulse wallop on floating buoys & logs so our buoyant
            // solver owns the exact speed loss, sideways push, hop, and obstacle reaction in both
            // Play mode and Edit-mode AIRaceAudit (while keeping trigger colliders enabled).
            var hi = GetComponent<HazardImpulse>();
            if (hi != null)
            {
                hi.Force = 0f;
                hi.SlowSeconds = 0f;
            }

            if (!_floatingRegistry.Contains(this))
                _floatingRegistry.Add(this);
        }

        /// <summary>
        /// Ensures all floating buoys and logs for the active track are discovered and initialized.
        /// Works identically in Play mode and headless Edit-mode audits.
        /// </summary>
        public static void EnsureFloatingRegistry(Transform searchRoot)
        {
            if (!WaterSurface.HasTrackField)
            {
                _floatingRegistry.Clear();
                _registryTrackRevision = WaterSurface.TrackFieldRevision;
                return;
            }

            int rev = WaterSurface.TrackFieldRevision;
            if (_registryTrackRevision == rev)
            {
                PruneNullFloatingEntries();
                if (_floatingRegistry.Count > 0) return;
            }

            _registryTrackRevision = rev;
            _floatingRegistry.Clear();
            _lastAuditStepEpoch = -1;
            _lastAuditStepTick = -1;

            MovingObstacle[] found = null;
            if (searchRoot != null)
                found = searchRoot.GetComponentsInChildren<MovingObstacle>(true);

            if (found == null || found.Length == 0)
                found = Object.FindObjectsByType<MovingObstacle>(FindObjectsSortMode.InstanceID);

            if (found == null) return;
            for (int i = 0; i < found.Length; i++)
            {
                MovingObstacle m = found[i];
                if (m == null) continue;
                m.EnsureFloatingInitialized();
                // Start can initialize the buoy before a track revision clears the registry.
                if (m._floatingKind != FloatingObstacleKind.None && !_floatingRegistry.Contains(m))
                    _floatingRegistry.Add(m);
            }
        }

        static void PruneNullFloatingEntries()
        {
            for (int i = _floatingRegistry.Count - 1; i >= 0; i--)
            {
                if (_floatingRegistry[i] == null)
                    _floatingRegistry.RemoveAt(i);
            }
        }

        /// <summary>
        /// Ignores rigid-wall PhysX contacts between a boat's hull colliders and floating buoys/logs
        /// while keeping those colliders enabled for query/audit contact counts and near-misses.
        /// </summary>
        public static void IgnoreFloatingSolidColliders(Collider[] boatColliders)
        {
            if (boatColliders == null || boatColliders.Length == 0) return;

            for (int i = 0; i < _floatingRegistry.Count; i++)
            {
                MovingObstacle obs = _floatingRegistry[i];
                if (obs == null || obs._solidColliders == null) continue;
                for (int s = 0; s < obs._solidColliders.Length; s++)
                {
                    Collider solid = obs._solidColliders[s];
                    if (solid == null) continue;
                    for (int b = 0; b < boatColliders.Length; b++)
                    {
                        Collider boatCol = boatColliders[b];
                        if (boatCol == null || boatCol.isTrigger || boatCol == solid) continue;
                        Physics.IgnoreCollision(boatCol, solid, true);
                    }
                }
            }
        }

        /// <summary>
        /// Advances all floating water obstacles once per fixed step in Edit-mode audits (where
        /// <see cref="FixedUpdate"/> does not run). No-op in Play mode.
        /// </summary>
        public static void StepFloatingForAudit(float dt, int auditEpoch, int auditStep)
        {
            if (Application.isPlaying) return;
            if (auditEpoch == _lastAuditStepEpoch && auditStep == _lastAuditStepTick) return;

            _lastAuditStepEpoch = auditEpoch;
            _lastAuditStepTick = auditStep;

            for (int i = _floatingRegistry.Count - 1; i >= 0; i--)
            {
                MovingObstacle obs = _floatingRegistry[i];
                if (obs == null)
                {
                    _floatingRegistry.RemoveAt(i);
                    continue;
                }
                obs.StepFloatingDynamics(dt);
                obs.ApplyCurrentPose(syncImmediateTransform: true);
            }
        }

        /// <summary>
        /// Checks and resolves buoyant physical impacts between a boat hull and all floating buoys
        /// and logs in the active water track. Deterministic and frame-rate-independent in both
        /// Play mode and Edit-mode audits.
        /// </summary>
        public static bool ResolveBoatFloatingObstacles(CarController boat, Vector3 flatFwd, Vector3 flatRight,
                                                        float hullHalfL, float hullHalfW, float maxLaunchUpSpeed,
                                                        float dt)
        {
            if (boat == null || boat.Body == null || boat.IsGhost || boat.IsInManoeuvre) return false;
            if (_floatingRegistry.Count == 0) return false;

            Vector3 boatPos = boat.transform.position;
            float now = WaterSurface.Now;
            bool hitAny = false;

            for (int i = 0; i < _floatingRegistry.Count; i++)
            {
                MovingObstacle obs = _floatingRegistry[i];
                if (obs == null || !obs.gameObject.activeInHierarchy) continue;

                if (obs._floatingKind == FloatingObstacleKind.Buoy)
                {
                    if (obs.TryResolveBuoyHit(boat, boatPos, flatFwd, flatRight, hullHalfL, hullHalfW, maxLaunchUpSpeed, now))
                        hitAny = true;
                }
                else if (obs._floatingKind == FloatingObstacleKind.Log)
                {
                    if (obs.TryResolveLogHit(boat, boatPos, flatFwd, flatRight, hullHalfL, hullHalfW, maxLaunchUpSpeed, now))
                        hitAny = true;
                }
            }

            return hitAny;
        }

        bool IsBoatOnCooldown(CarController boat, float now)
        {
            for (int i = 0; i < MaxTrackedBoats; i++)
            {
                if (ReferenceEquals(_hitBoats[i], boat))
                {
                    // Clock reset (new audit level) clears stale cooldowns automatically.
                    if (now < _hitReadyAt[i] - 5f)
                    {
                        _hitReadyAt[i] = 0f;
                        return false;
                    }
                    return now < _hitReadyAt[i];
                }
            }
            return false;
        }

        void MarkBoatCooldown(CarController boat, float readyAt)
        {
            int freeSlot = -1;
            int oldestSlot = 0;
            float oldestReady = float.MaxValue;
            for (int i = 0; i < MaxTrackedBoats; i++)
            {
                if (ReferenceEquals(_hitBoats[i], boat))
                {
                    _hitReadyAt[i] = readyAt;
                    return;
                }
                if (_hitBoats[i] == null && freeSlot < 0)
                    freeSlot = i;
                if (_hitReadyAt[i] < oldestReady)
                {
                    oldestReady = _hitReadyAt[i];
                    oldestSlot = i;
                }
            }

            int pick = freeSlot >= 0 ? freeSlot : oldestSlot;
            _hitBoats[pick] = boat;
            _hitReadyAt[pick] = readyAt;
        }

        bool TryResolveBuoyHit(CarController boat, Vector3 boatPos, Vector3 flatFwd, Vector3 flatRight,
                               float hullHalfL, float hullHalfW, float maxLaunchUpSpeed, float now)
        {
            if (IsBoatOnCooldown(boat, now)) return false;

            Vector3 buoyPos = transform.position;
            Vector3 rel = buoyPos - boatPos;
            float maxReach = hullHalfL + _buoyRadius + 0.35f;
            if (rel.x * rel.x + rel.z * rel.z > maxReach * maxReach) return false;
            if (Mathf.Abs(rel.y - 0.55f) > 1.65f) return false;

            float localX = rel.x * flatRight.x + rel.z * flatRight.z;
            float localZ = rel.x * flatFwd.x + rel.z * flatFwd.z;
            float latLimit = hullHalfW + _buoyRadius;
            float lonLimit = hullHalfL + _buoyRadius;
            if (Mathf.Abs(localX) > latLimit || Mathf.Abs(localZ) > lonLimit) return false;

            MarkBoatCooldown(boat, now + BuoyHitCooldown);

            Vector3 vel = boat.Body.linearVelocity;
            Vector3 horizVel = new Vector3(vel.x, 0f, vel.z);
            float speed = horizVel.magnitude;
            float speed01 = Mathf.Clamp01(speed / 24f);

            // Push buoy aside, dip it under the hull, and tilt it away on its anchor chain.
            float sideSign = localX >= 0f ? 1f : -1f; // +1 means buoy is on starboard side
            Vector3 moveDir = speed > 1.0f ? (horizVel / speed) : flatFwd;
            Vector3 knockDir = (flatRight * (sideSign * 0.85f) + moveDir * 0.52f).normalized;

            _dispVel += knockDir * Mathf.Lerp(BuoyKnockVelMin, BuoyKnockVelMax, speed01);
            _dipVel = Mathf.Min(_dipVel, -Mathf.Lerp(BuoyDipImpulseMin, BuoyDipImpulseMax, speed01));
            _dipOffset = Mathf.Max(-BuoyMaxDip, _dipOffset - 0.12f);

            // Tilt buoy top away from the hull: +X knock leans around -Z; +Z knock leans around +X.
            float tiltScale = 0.65f + 0.35f * speed01;
            _tiltVelDeg.x += knockDir.z * (BuoyTiltImpulseDeg * tiltScale);
            _tiltVelDeg.y -= knockDir.x * (BuoyTiltImpulseDeg * tiltScale);

            if (Application.isPlaying && !FXShutdown.Quitting)
            {
                FX.Burst(buoyPos + Vector3.up * 0.25f, new Color(0.88f, 0.97f, 1.0f), 14, 5.0f, 0.40f, 0.36f);
                AudioManager.Play(SfxId.Bump, buoyPos, 0.35f);
            }

            if (boat.ConsumeShield()) return true;

            // Boat loses 8..14.5% speed, gets a small sideways nudge away and a small hop.
            float centrality = 1f - Mathf.Clamp01(Mathf.Abs(localX) / Mathf.Max(0.2f, latLimit));
            float lossFrac = Mathf.Lerp(BuoySpeedLossMin, BuoySpeedLossMax, centrality);
            float sidePush = Mathf.Lerp(BuoySidePushMin, BuoySidePushMax, 0.35f + 0.65f * (1f - centrality))
                             * Mathf.Clamp01(speed / 12f);
            float hopUp = Mathf.Lerp(BuoyHopMin, BuoyHopMax, centrality) * Mathf.Clamp01(speed / 14f);

            Vector3 newHoriz = horizVel * (1f - lossFrac) + flatRight * (-sideSign * sidePush);
            float newVy = Mathf.Min(maxLaunchUpSpeed, Mathf.Max(vel.y + hopUp * 0.45f, hopUp));
            boat.Body.linearVelocity = new Vector3(newHoriz.x, newVy, newHoriz.z);

            // Mild nose-up pitch bump (negative around +right = nose up), zero roll spike.
            Vector3 av = boat.Body.angularVelocity;
            av -= boat.transform.right * (BuoyBowPitchKick * (0.4f + 0.6f * centrality) * speed01);
            boat.Body.angularVelocity = av;

            return true;
        }

        bool TryResolveLogHit(CarController boat, Vector3 boatPos, Vector3 flatFwd, Vector3 flatRight,
                              float hullHalfL, float hullHalfW, float maxLaunchUpSpeed, float now)
        {
            if (IsBoatOnCooldown(boat, now)) return false;

            Vector3 logPos = transform.position;
            float broadReach = hullHalfL + _logHalfLength + _logRadius + 0.5f;
            float rdx = logPos.x - boatPos.x;
            float rdz = logPos.z - boatPos.z;
            if (rdx * rdx + rdz * rdz > broadReach * broadReach) return false;
            if (Mathf.Abs((boatPos.y + 0.55f) - logPos.y) > 1.55f) return false;

            Vector3 logAxis = transform.right;
            logAxis.y = 0f;
            if (logAxis.sqrMagnitude < 0.0001f) logAxis = Vector3.right;
            logAxis.Normalize();

            Vector3 boatA = boatPos - flatFwd * hullHalfL;
            Vector3 boatB = boatPos + flatFwd * hullHalfL;
            Vector3 logA = logPos - logAxis * _logHalfLength;
            Vector3 logB = logPos + logAxis * _logHalfLength;

            Vector3 closestBoat;
            Vector3 closestLog;
            float xzDistSq = ClosestPointsSegmentsXZ(boatA, boatB, logA, logB, out closestBoat, out closestLog);
            float hitRadius = hullHalfW + _logRadius;
            if (xzDistSq > hitRadius * hitRadius) return false;

            MarkBoatCooldown(boat, now + LogHitCooldown);

            Vector3 vel = boat.Body.linearVelocity;
            Vector3 horizVel = new Vector3(vel.x, 0f, vel.z);
            float speed = horizVel.magnitude;
            float speed01 = Mathf.Clamp01(speed / 24f);
            Vector3 moveDir = speed > 1.2f ? (horizVel / speed) : flatFwd;

            // Measure hit angle relative to log axis: perp = 1 head-on, 0 parallel glance.
            Vector3 logNormal = new Vector3(-logAxis.z, 0f, logAxis.x);
            if (Vector3.Dot(logNormal, moveDir) < 0f) logNormal = -logNormal;
            float perp = Mathf.Abs(Vector3.Dot(moveDir, logNormal));
            float headOnT = Mathf.Clamp01((perp - LogGlancePerpMax) / (LogHeadOnPerpMin - LogGlancePerpMax));

            // Push the log, dip it under the hull, and spin it slowly from contact lever arm.
            float hitAlong = (closestLog.x - logPos.x) * logAxis.x + (closestLog.z - logPos.z) * logAxis.z;
            float armNorm = Mathf.Clamp(hitAlong / Mathf.Max(0.5f, _logHalfLength), -1f, 1f);
            float crossY = (closestLog.z - logPos.z) * moveDir.x - (closestLog.x - logPos.x) * moveDir.z;
            float yawSign = Mathf.Abs(crossY) > 0.05f
                ? (crossY >= 0f ? 1f : -1f)
                : (Vector3.Dot(moveDir, logAxis) >= 0f ? 1f : -1f);

            float logPush = Mathf.Lerp(LogPushVelGlance, LogPushVelHeadOn, headOnT) * (0.45f + 0.55f * speed01);
            _dispVel += moveDir * logPush;
            _dipVel = Mathf.Min(_dipVel, -Mathf.Lerp(1.8f, 3.5f, headOnT) * (0.45f + 0.55f * speed01));
            _dipOffset = Mathf.Max(-LogMaxDip, _dipOffset - 0.14f);

            float yawImpulse = Mathf.Lerp(LogYawImpulseMin, LogYawImpulseMax, Mathf.Abs(armNorm))
                               * (0.45f + 0.55f * (1f - headOnT)) * (0.45f + 0.55f * speed01);
            _yawVelDeg += yawSign * yawImpulse;
            _rollVelDeg += Mathf.Lerp(65f, 135f, headOnT) * (0.45f + 0.55f * speed01);

            if (Application.isPlaying && !FXShutdown.Quitting)
            {
                FX.Burst(closestLog + Vector3.up * 0.25f, new Color(0.86f, 0.95f, 1.0f), 18, 5.8f, 0.45f, 0.42f);
                AudioManager.Play(SfxId.Bump, closestLog, 0.48f);
            }

            if (boat.ConsumeShield()) return true;

            // Speed loss: 20..27% head-on ride-over, 11..18% angled glance (never a dead stop).
            float glanceLoss = Mathf.Lerp(LogGlanceLossMin, LogGlanceLossMax, Mathf.Clamp01(perp / LogGlancePerpMax));
            float headOnLoss = Mathf.Lerp(LogHeadOnLossMin, LogHeadOnLossMax,
                Mathf.Clamp01((perp - LogGlancePerpMax) / (1f - LogGlancePerpMax)));
            float lossFrac = Mathf.Lerp(glanceLoss, headOnLoss, headOnT);
            float keptSpeed = speed * (1f - lossFrac);

            Vector3 newHoriz;
            if (headOnT >= 0.5f)
            {
                // Head-on: keep straight heading and ride up over the timber.
                newHoriz = moveDir * keptSpeed;
            }
            else
            {
                // Angled glance: deflect smoothly partially along the log tangent + small separation.
                Vector3 logTang = Vector3.Dot(moveDir, logAxis) >= 0f ? logAxis : -logAxis;
                Vector3 awayFromLog = new Vector3(closestBoat.x - closestLog.x, 0f, closestBoat.z - closestLog.z);
                if (awayFromLog.sqrMagnitude < 0.001f) awayFromLog = -logNormal;
                else awayFromLog.Normalize();

                float deflect = LogGlanceDeflect * (1f - headOnT);
                Vector3 glanceDir = Vector3.Slerp(moveDir, logTang, deflect).normalized;
                newHoriz = glanceDir * keptSpeed + awayFromLog * (LogGlancePushSpeed * (1f - headOnT) * speed01);
            }

            float hopUp = Mathf.Lerp(LogGlanceHopSpeed, LogHeadOnHopSpeed, headOnT) * Mathf.Clamp01(speed / 12f);
            float newVy = Mathf.Min(maxLaunchUpSpeed, Mathf.Max(vel.y + hopUp * 0.35f, hopUp));
            boat.Body.linearVelocity = new Vector3(newHoriz.x, newVy, newHoriz.z);

            // Pitch nose-up over log on head-on ride-over; gentle yaw glance on angled hit (no roll spike).
            Vector3 av = boat.Body.angularVelocity;
            av -= boat.transform.right * (LogHeadOnPitchKick * (0.25f + 0.75f * headOnT) * speed01);
            if (headOnT < 0.65f)
            {
                Vector3 logTang = Vector3.Dot(moveDir, logAxis) >= 0f ? logAxis : -logAxis;
                float yawErr = Mathf.Atan2(
                    Vector3.Dot(Vector3.Cross(flatFwd, logTang), Vector3.up),
                    Vector3.Dot(flatFwd, logTang));
                float yawKick = Mathf.Clamp(yawErr * 1.4f * (1f - headOnT), -LogGlanceMaxYawRad, LogGlanceMaxYawRad);
                av.y = Mathf.Clamp(av.y + yawKick, -LogGlanceMaxYawRad, LogGlanceMaxYawRad);
            }
            boat.Body.angularVelocity = av;

            return true;
        }

        static float ClosestPointsSegmentsXZ(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1,
                                             out Vector3 outA, out Vector3 outB)
        {
            float ux = a1.x - a0.x, uz = a1.z - a0.z;
            float vx = b1.x - b0.x, vz = b1.z - b0.z;
            float wx = a0.x - b0.x, wz = a0.z - b0.z;

            float a = ux * ux + uz * uz;
            float b = ux * vx + uz * vz;
            float c = vx * vx + vz * vz;
            float d = ux * wx + uz * wz;
            float e = vx * wx + vz * wz;
            float denom = a * c - b * b;

            float sc, sN, sD = denom;
            float tc, tN, tD = denom;

            if (denom < 1e-6f)
            {
                sN = 0f; sD = 1f;
                tN = e; tD = c;
            }
            else
            {
                sN = b * e - c * d;
                tN = a * e - b * d;
                if (sN < 0f) { sN = 0f; tN = e; tD = c; }
                else if (sN > sD) { sN = sD; tN = e + b; tD = c; }
            }

            if (tN < 0f)
            {
                tN = 0f;
                if (-d < 0f) sN = 0f;
                else if (-d > a) sN = sD;
                else { sN = -d; sD = a; }
            }
            else if (tN > tD)
            {
                tN = tD;
                if ((-d + b) < 0f) sN = 0f;
                else if ((-d + b) > a) sN = sD;
                else { sN = -d + b; sD = a; }
            }

            sc = Mathf.Abs(sN) < 1e-6f ? 0f : sN / sD;
            tc = Mathf.Abs(tN) < 1e-6f ? 0f : tN / tD;

            float ax = a0.x + sc * ux;
            float az = a0.z + sc * uz;
            float bx = b0.x + tc * vx;
            float bz = b0.z + tc * vz;

            outA = new Vector3(ax, a0.y, az);
            outB = new Vector3(bx, b0.y, bz);

            float dx = ax - bx;
            float dz = az - bz;
            return dx * dx + dz * dz;
        }

        void StepFloatingDynamics(float dt)
        {
            if (dt <= 1e-5f || _floatingKind == FloatingObstacleKind.None) return;

            // Clamp dt for unconditional spring-damper stability across any frame rate.
            float stepDt = Mathf.Min(dt, 0.05f);

            if (_floatingKind == FloatingObstacleKind.Buoy)
            {
                // Anchor horizontal tether spring-damper (~1.5 s swing-back).
                Vector3 accXZ = -_dispOffset * (BuoyAnchorOmega * BuoyAnchorOmega) - _dispVel * BuoyAnchorDamp;
                accXZ.y = 0f;
                _dispVel += accXZ * stepDt;
                _dispOffset += _dispVel * stepDt;
                _dispOffset.y = 0f;
                float dispMag = _dispOffset.magnitude;
                if (dispMag > BuoyMaxExcursion)
                {
                    _dispOffset *= (BuoyMaxExcursion / dispMag);
                    _dispVel *= 0.4f;
                }

                // Vertical dip buoyancy recovery.
                float dipAcc = -_dipOffset * (BuoyDipOmega * BuoyDipOmega) - _dipVel * BuoyDipDamp;
                _dipVel += dipAcc * stepDt;
                _dipOffset = Mathf.Clamp(_dipOffset + _dipVel * stepDt, -BuoyMaxDip, 0.35f);

                // Anchor pendulum uprighting tilt.
                Vector2 tiltAcc = -_tiltDeg * (BuoyTiltOmega * BuoyTiltOmega) - _tiltVelDeg * BuoyTiltDamp;
                _tiltVelDeg += tiltAcc * stepDt;
                _tiltDeg += _tiltVelDeg * stepDt;
                float tiltMag = _tiltDeg.magnitude;
                if (tiltMag > BuoyMaxTiltDeg)
                {
                    _tiltDeg *= (BuoyMaxTiltDeg / tiltMag);
                    _tiltVelDeg *= 0.4f;
                }
            }
            else if (_floatingKind == FloatingObstacleKind.Log)
            {
                // Slow horizontal drift back to patrol path (~2.5 s).
                Vector3 accXZ = -_dispOffset * (LogDriftOmega * LogDriftOmega) - _dispVel * LogDriftDamp;
                accXZ.y = 0f;
                _dispVel += accXZ * stepDt;
                _dispOffset += _dispVel * stepDt;
                _dispOffset.y = 0f;
                float dispMag = _dispOffset.magnitude;
                if (dispMag > LogMaxDrift)
                {
                    _dispOffset *= (LogMaxDrift / dispMag);
                    _dispVel *= 0.5f;
                }

                // Vertical dip buoyancy recovery.
                float dipAcc = -_dipOffset * (LogDipOmega * LogDipOmega) - _dipVel * LogDipDamp;
                _dipVel += dipAcc * stepDt;
                _dipOffset = Mathf.Clamp(_dipOffset + _dipVel * stepDt, -LogMaxDip, 0.30f);

                // Slow yaw rotation damping and drift back to nominal orientation.
                float yawAcc = -_yawOffsetDeg * (LogYawOmega * LogYawOmega) - _yawVelDeg * LogYawDamp;
                _yawVelDeg += yawAcc * stepDt;
                _yawOffsetDeg = Mathf.Clamp(_yawOffsetDeg + _yawVelDeg * stepDt, -LogMaxYawDeg, LogMaxYawDeg);

                // Timber roll damping.
                float rollAcc = -_rollOffsetDeg * (LogRollOmega * LogRollOmega) - _rollVelDeg * LogRollDamp;
                _rollVelDeg += rollAcc * stepDt;
                _rollOffsetDeg = Mathf.Clamp(_rollOffsetDeg + _rollVelDeg * stepDt, -65f, 65f);
            }
        }

        void EvaluatePose(out Vector3 pos, out Quaternion rot)
        {
            float clock = RideWaterSurface ? WaterSurface.Now : Time.time;
            float t = Mathf.PingPong(clock * Speed * 0.2f + Phase, 1f);
            pos = Vector3.Lerp(PointA, PointB, Mathf.SmoothStep(0f, 1f, t));

            rot = transform.rotation;
            if (SpinSpeed != 0f && SpinAxis != Vector3.zero)
                rot = Quaternion.AngleAxis(clock * SpinSpeed, SpinAxis.normalized);

            if (RideWaterSurface && WaterSurface.HasTrackField)
            {
                if (_floatingKind != FloatingObstacleKind.None)
                {
                    pos.x += _dispOffset.x;
                    pos.z += _dispOffset.z;
                }

                float waterY = WaterSurface.BaseHeight(pos.x, pos.z) + WaterSurface.Height(pos.x, pos.z, clock);
                float extraBob = _isBuoyBob
                    ? Mathf.Sin(clock * (Speed * 0.85f) + Phase * (Mathf.PI * 2f)) * BuoySecondaryBobAmp
                    : 0f;
                pos.y = waterY + WaterSurfaceOffset + extraBob + _dipOffset;

                if (SpinSpeed == 0f)
                {
                    Vector3 waveN = WaterSurface.Normal(pos.x, pos.z, clock);
                    Vector3 tiltedUp = Vector3.Slerp(Vector3.up, waveN, WaveNormalTiltShare);
                    Quaternion waveRot = Quaternion.FromToRotation(Vector3.up, tiltedUp);

                    if (_floatingKind == FloatingObstacleKind.Buoy)
                    {
                        Quaternion knockTilt = Quaternion.Euler(_tiltDeg.x, 0f, _tiltDeg.y);
                        rot = waveRot * knockTilt * _baseRotation;
                    }
                    else if (_floatingKind == FloatingObstacleKind.Log)
                    {
                        Quaternion yawRot = Quaternion.AngleAxis(_yawOffsetDeg, Vector3.up);
                        Quaternion rollRot = Quaternion.AngleAxis(_rollOffsetDeg, Vector3.right);
                        rot = waveRot * yawRot * _baseRotation * rollRot;
                    }
                    else
                    {
                        rot = waveRot * _baseRotation;
                    }
                }
            }
        }

        void ApplyCurrentPose(bool syncImmediateTransform)
        {
            Vector3 pos;
            Quaternion rot;
            EvaluatePose(out pos, out rot);

            bool applyRot = SpinSpeed != 0f || (RideWaterSurface && WaterSurface.HasTrackField);
            if (_rb != null)
            {
                if (syncImmediateTransform)
                {
                    if (applyRot) transform.SetPositionAndRotation(pos, rot);
                    else transform.position = pos;
                }
                _rb.MovePosition(pos);
                if (applyRot) _rb.MoveRotation(rot);
            }
            else
            {
                transform.position = pos;
                if (applyRot) transform.rotation = rot;
            }
        }

        void FixedUpdate()
        {
            EnsureFloatingInitialized();
            if (_floatingKind != FloatingObstacleKind.None)
                StepFloatingDynamics(Time.fixedDeltaTime);
            ApplyCurrentPose(syncImmediateTransform: false);
        }
    }

    /// <summary>Rotates an arm around a pivot — the spinning hammer.</summary>
    public class RotatingObstacle : MonoBehaviour
    {
        public float DegreesPerSecond = 70f;
        public Vector3 Axis = Vector3.up;

        Rigidbody _rb;
        float _angle;
        HazardImpulse _childHazard;
        bool _childHazardChecked;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
            }
            _angle = Random.Range(0f, 360f);
        }

        HazardImpulse FindChildHazard()
        {
            if (!_childHazardChecked)
            {
                _childHazardChecked = true;
                _childHazard = GetComponentInChildren<HazardImpulse>();
            }
            return _childHazard;
        }

        void OnTriggerEnter(Collider other)
        {
            HazardImpulse h = FindChildHazard();
            if (h == null || other == null || other.attachedRigidbody == null) return;
            var car = other.attachedRigidbody.GetComponent<CarController>();
            if (car != null) h.ApplyHit(car, Time.time, true);
        }

        void OnCollisionEnter(Collision collision)
        {
            HazardImpulse h = FindChildHazard();
            if (h == null || collision == null || collision.rigidbody == null) return;
            var car = collision.rigidbody.GetComponent<CarController>();
            if (car != null) h.ApplyHit(car, Time.time, true);
        }

        void FixedUpdate()
        {
            _angle += DegreesPerSecond * Time.fixedDeltaTime;
            Quaternion rot = Quaternion.AngleAxis(_angle, Axis.normalized);
            if (_rb != null) _rb.MoveRotation(rot);
            else transform.localRotation = rot;
        }
    }

    /// <summary>
    /// Cartoon wallop for the big moving hazards. These use trigger volumes rather than solid
    /// colliders on purpose: a swinging kinematic collider can pin a car against a wall and end its
    /// race, whereas a trigger always swats it clear and keeps the pack moving.
    /// </summary>
    public class HazardImpulse : MonoBehaviour
    {
        public float Force = 10f;

        // Off by default: a scenery hazard should shove you off line, not spin you out. Spinning
        // is reserved for weapons the player chose to fire, otherwise the pack never recovers.
        public bool Spin = false;
        public float SlowSeconds = 0.7f;
        public float SlowMultiplier = 0.6f;
        public float PerCarCooldown = 1.5f;

        const float MinForwardShare = 0.45f;
        const float WallDampRangeM = 2.5f;
        const float MinKeptForwardFrac = 0.55f;

        struct IgnoredPair
        {
            public CarController Car;
            public Collider[] CarColliders;
            public float ExpireTime;
        }

        readonly Dictionary<CarController, float> _cooldowns = new Dictionary<CarController, float>();
        readonly List<IgnoredPair> _ignoredPairs = new List<IgnoredPair>(4);
        Collider[] _solidColliders;
        bool _solidsCached;

        void CacheSolidColliders()
        {
            if (_solidsCached) return;
            _solidsCached = true;
            var all = GetComponentsInChildren<Collider>();
            int count = 0;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && !all[i].isTrigger) count++;

            if (count == 0)
            {
                _solidColliders = System.Array.Empty<Collider>();
                return;
            }

            _solidColliders = new Collider[count];
            int k = 0;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && !all[i].isTrigger) _solidColliders[k++] = all[i];
        }

        void SetPairIgnored(Collider[] carCols, bool ignore)
        {
            if (_solidColliders == null || _solidColliders.Length == 0 || carCols == null) return;
            for (int a = 0; a < _solidColliders.Length; a++)
            {
                Collider oc = _solidColliders[a];
                if (oc == null) continue;
                for (int b = 0; b < carCols.Length; b++)
                {
                    Collider cc = carCols[b];
                    if (cc == null || cc.isTrigger) continue;
                    Physics.IgnoreCollision(oc, cc, ignore);
                }
            }
        }

        void IgnoreCarDuringCooldown(CarController car, float expireTime)
        {
            CacheSolidColliders();
            if (_solidColliders.Length == 0 || car == null) return;

            for (int i = 0; i < _ignoredPairs.Count; i++)
            {
                if (_ignoredPairs[i].Car == car)
                {
                    IgnoredPair entry = _ignoredPairs[i];
                    entry.ExpireTime = expireTime;
                    _ignoredPairs[i] = entry;
                    return;
                }
            }

            var carCols = car.GetComponentsInChildren<Collider>();
            SetPairIgnored(carCols, true);
            _ignoredPairs.Add(new IgnoredPair
            {
                Car = car,
                CarColliders = carCols,
                ExpireTime = expireTime
            });
        }

        /// <summary>
        /// Restores collider pairs whose immunity window has elapsed. Called from FixedUpdate in
        /// play mode and explicitly from headless audits with their simulation clock.
        /// </summary>
        public void StepCooldowns(float clock)
        {
            if (_ignoredPairs.Count == 0) return;
            for (int i = _ignoredPairs.Count - 1; i >= 0; i--)
            {
                IgnoredPair entry = _ignoredPairs[i];
                bool clockReset = clock < entry.ExpireTime - PerCarCooldown - 5f;
                if (entry.Car == null || clock >= entry.ExpireTime || clockReset)
                {
                    SetPairIgnored(entry.CarColliders, false);
                    _ignoredPairs.RemoveAt(i);
                }
            }
        }

        void FixedUpdate()
        {
            StepCooldowns(Time.time);
        }

        void OnDisable()
        {
            RestoreAllIgnoredPairs();
        }

        void OnDestroy()
        {
            RestoreAllIgnoredPairs();
        }

        void RestoreAllIgnoredPairs()
        {
            for (int i = _ignoredPairs.Count - 1; i >= 0; i--)
                SetPairIgnored(_ignoredPairs[i].CarColliders, false);
            _ignoredPairs.Clear();
        }

        void ComputeSafePush(CarController car, out Vector3 pushDir, out Vector3 roadFwdOut, out float forceScale)
        {
            forceScale = 1f;
            Vector3 dir = car.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = car.transform.right;
            else dir.Normalize();

            WaypointTrack track = car.TrackRef;
            if (track != null && track.Count > 0)
            {
                int wp = track.NearestIndex(car.transform.position);
                Vector3 roadFwd = track.Forward(wp);
                roadFwd.y = 0f;
                if (roadFwd.sqrMagnitude > 1e-4f) roadFwd.Normalize();
                else roadFwd = Vector3.forward;

                Vector3 roadRight = track.Right(wp);
                roadRight.y = 0f;
                if (roadRight.sqrMagnitude > 1e-4f) roadRight.Normalize();
                else roadRight = Vector3.Cross(Vector3.up, roadFwd);

                roadFwdOut = roadFwd;
                float dFwd = Vector3.Dot(dir, roadFwd);
                float dLat = Vector3.Dot(dir, roadRight);

                // Damp sideways push toward any guard wall nearer than 2.5 m so hazards never pin a vehicle.
                float lat = Vector3.Dot(car.transform.position - track.Point(wp), roadRight);
                float wallOffset = track.Width * 0.5f + 2.0f;
                float ownHalfW = AIPathPlanner.HalfWidthFor(car.Vehicle);
                if (dLat > 0f)
                {
                    float clearR = Mathf.Max(0f, wallOffset - (lat + ownHalfW));
                    if (clearR < WallDampRangeM)
                    {
                        float t = clearR / WallDampRangeM;
                        dLat *= t * 0.35f;
                        forceScale = Mathf.Lerp(0.55f, 1f, t);
                    }
                }
                else if (dLat < 0f)
                {
                    float clearL = Mathf.Max(0f, wallOffset - (-lat + ownHalfW));
                    if (clearL < WallDampRangeM)
                    {
                        float t = clearL / WallDampRangeM;
                        dLat *= t * 0.35f;
                        forceScale = Mathf.Lerp(0.55f, 1f, t);
                    }
                }

                // Always include at least 45% along road forward (even after ApplyKnock adds +0.3 up).
                float minFwd = Mathf.Max(MinForwardShare + 0.05f, Mathf.Abs(dLat) * 0.58f);
                if (dFwd < minFwd) dFwd = minFwd;

                Vector3 combined = roadFwd * dFwd + roadRight * dLat;
                pushDir = combined.sqrMagnitude > 1e-4f ? combined.normalized : roadFwd;
                return;
            }

            Vector3 fwd = new Vector3(car.transform.forward.x, 0f, car.transform.forward.z);
            if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            else fwd = Vector3.forward;
            roadFwdOut = fwd;

            float carFwd = Vector3.Dot(dir, fwd);
            if (carFwd < MinForwardShare + 0.05f)
                dir = (dir + fwd * (MinForwardShare + 0.15f - carFwd)).normalized;
            pushDir = dir;
        }

        /// <summary>
        /// Single source of truth for applying a hazard knock in both live gameplay
        /// (OnTriggerEnter / OnCollisionEnter) and headless audits (AIRaceAudit.StepTriggerHazards).
        /// Enforces the 1.5 s per-car immunity with Physics.IgnoreCollision for all collider pairs,
        /// >= 45% road-forward push, wall damping within 2.5 m, and preserves >= 55% forward speed.
        /// </summary>
        public bool ApplyHit(CarController car, float clock, bool playFX = true)
        {
            if (car && car.Machine == MachineId.MonsterTruck && TryGetComponent<Crushable>(out _)) return false;
            // Floating buoys and logs handle their own deterministic buoyant impacts in MovingObstacle.
            MovingObstacle floating;
            if (TryGetComponent(out floating) && floating.IsFloatingWaterObstacle) return false;

            if (car == null || car.Body == null) return false;

            StepCooldowns(clock);

            float ready;
            if (_cooldowns.TryGetValue(car, out ready) && clock < ready && clock >= ready - PerCarCooldown - 5f)
            {
                IgnoreCarDuringCooldown(car, ready);
                return false;
            }

            float expire = clock + PerCarCooldown;
            _cooldowns[car] = expire;

            if (car.IsGhost || car.IsInManoeuvre) return false;

            // Always ignore solid collision pairs during the 1.5 s immunity so the obstacle passes through cleanly.
            IgnoreCarDuringCooldown(car, expire);

            if (car.ConsumeShield()) return false;

            Vector3 pushDir;
            Vector3 roadFwd;
            float forceScale;
            ComputeSafePush(car, out pushDir, out roadFwd, out forceScale);

            // Preserve at least 55% of pre-hit forward speed along the road so a solid collider bounce
            // gives a fun sideways wobble rather than a dead stop or backward rebound.
            Vector3 vel = car.Body.linearVelocity;
            float curAlong = Vector3.Dot(vel, roadFwd);
            float preFwd = Mathf.Max(0f, car.ForwardSpeed);
            float refFwd = Mathf.Max(preFwd, curAlong);
            float minKeep = refFwd * MinKeptForwardFrac;
            if (refFwd > 2.0f && curAlong < minKeep)
            {
                vel += roadFwd * (minKeep - curAlong);
                if (vel.y > 4.5f) vel.y = 4.5f;
                car.Body.linearVelocity = vel;
            }

            car.ApplyKnock(pushDir + Vector3.up * 0.3f, Force * forceScale, Spin);
            if (SlowSeconds > 0f) car.ApplySlow(SlowSeconds, SlowMultiplier);

            var ai = car.GetComponent<AICarController>();
            if (ai != null) ai.NotifyHazardKnock();

            if (playFX)
            {
                FX.Burst(car.transform.position + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.3f), 24, 6f, 0.55f, 0.5f);
                AudioManager.Play(SfxId.Bump, transform.position);
            }
            return true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            ApplyHit(car, Time.time, true);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.rigidbody == null) return;
            var car = collision.rigidbody.GetComponent<CarController>();
            if (car == null) return;
            ApplyHit(car, Time.time, true);
        }
    }

    /// <summary>Trigger volume that slows cars down — puddles, mud, conveyor sludge.</summary>
    public class SlowZone : MonoBehaviour
    {
        public float Multiplier = 0.55f;
        public float Duration = 1.2f;
        public bool Slippery = true;

        // Visual-only puddle feedback (Balanced and Best tiers; unused on Classic and non-puddle zones).
        public bool IsPuddle;
        public Color PuddleSplashColor = new Color(0.76f, 0.92f, 1.00f, 0.88f);
        public Color32 PuddleTrackColor = new Color32(20, 28, 38, 175);
        public bool PuddleIsIce;

        /// <summary>When true, tracks <see cref="WaterSurface"/> elevation and normal (e.g. whirlpools).</summary>
        public bool RideWaterSurface;
        public float WaterSurfaceOffset = 0.06f;

        readonly Dictionary<CarController, WheelFX> _wheelFxCache = new Dictionary<CarController, WheelFX>();

        void Start()
        {
            if (!RideWaterSurface && WaterSurface.HasTrackField)
                RideWaterSurface = true;
            if (RideWaterSurface && WaterSurface.HasTrackField)
                SnapToWaterSurface();
        }

        void LateUpdate()
        {
            if (RideWaterSurface && WaterSurface.HasTrackField)
                SnapToWaterSurface();
        }

        void SnapToWaterSurface()
        {
            Vector3 pos = transform.position;
            float clock = WaterSurface.Now;
            pos.y = WaterSurface.BaseHeight(pos.x, pos.z) + WaterSurface.Height(pos.x, pos.z, clock) + WaterSurfaceOffset;
            transform.position = pos;

            Vector3 waveN = WaterSurface.Normal(pos.x, pos.z, clock);
            transform.rotation = Quaternion.FromToRotation(Vector3.up, waveN);
        }

        void OnTriggerStay(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;

            car.ApplySlow(Duration, Multiplier);
            // Low grip, never a spin: re-applying a spin every frame while the car sits inside the
            // trigger would lock it into a pirouette it can never drive out of.
            if (Slippery) car.ApplySlippery(0.4f);

            if (IsPuddle && LookSettings.Current != LookTier.Classic)
            {
                WheelFX wfx;
                if (!_wheelFxCache.TryGetValue(car, out wfx))
                {
                    wfx = car.GetComponent<WheelFX>();
                    _wheelFxCache[car] = wfx;
                }
                if (wfx != null)
                    wfx.NotifyPuddleContact(PuddleSplashColor, PuddleTrackColor, PuddleIsIce);
            }
        }
    }

    /// <summary>Trigger pad that hands out a free boost — the classic arcade speed ramp.</summary>
    public class BoostPad : MonoBehaviour
    {
        public float BoostSeconds = 1.6f;

        void OnTriggerEnter(Collider other)
        {
            // Floating buoys and logs handle their own deterministic buoyant impacts in MovingObstacle.
            MovingObstacle floating;
            if (TryGetComponent(out floating) && floating.IsFloatingWaterObstacle) return;

            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;

            car.AddBoost(BoostSeconds);
            Color burstCol = RealLook.Active
                ? RealHazardMeshes.BoostGlowColor(WorldLook.CurrentTheme)
                : Palette.Boost;
            FX.Burst(transform.position + Vector3.up * 0.4f, burstCol, 26, 7f, 0.6f, 0.4f);
            AudioManager.Play(SfxId.Boost, transform.position, 0.6f);
        }
    }

    /// <summary>Trigger volume that shoves cars sideways, like a big industrial fan.</summary>
    public class FanZone : MonoBehaviour
    {
        public Vector3 PushDirection = Vector3.right;
        public float Force = 16f;

        void OnTriggerStay(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            rb.AddForce(PushDirection.normalized * Force, ForceMode.Acceleration);
        }
    }

    /// <summary>Barrier that explodes into chunks when a car ploughs through it.</summary>
    public class BreakableBarrier : MonoBehaviour
    {
        public Color ChunkColor = new Color(0.9f, 0.6f, 0.3f);
        public Color AccentColor = new Color(0.9f, 0.25f, 0.2f);
        public float BarrierWidth = 4f;
        public bool UseCraftedFX;
        public float MinimumSpeed = 7f;
        public float SlowOnBreak = 0.7f;

        float _leanTime;

        void OnCollisionEnter(Collision collision)
        {
            var car = collision.rigidbody != null ? collision.rigidbody.GetComponent<CarController>() : null;
            if (car == null) return;
            if (collision.relativeVelocity.magnitude < MinimumSpeed) return;
            Break(car, collision.GetContact(0).point);
        }

        void OnCollisionStay(Collision collision)
        {
            var car = collision.rigidbody != null ? collision.rigidbody.GetComponent<CarController>() : null;
            if (car == null) return;

            // A car that has come to rest against the barrier can never build up the impact speed
            // again, so leaning on it would trap the car forever. Shoving for a moment breaks it.
            if (Mathf.Abs(car.Input.Throttle) < 0.1f) { _leanTime = 0f; return; }

            _leanTime += Time.fixedDeltaTime;
            if (_leanTime > 0.5f) Break(car, collision.GetContact(0).point);
        }

        internal void ClearByWave() => Break(null, transform.position);

        void Break(CarController car, Vector3 point)
        {
            // Giant mode smashes through without losing any speed at all.
            if (car && car.GiantTimer <= 0f && car.Machine != MachineId.MonsterTruck) car.ApplySlow(0.5f, SlowOnBreak);

            AudioManager.Play(SfxId.Break, point);

            if (UseCraftedFX && LookSettings.Current != LookTier.Classic)
            {
                Color dustCol = Color.Lerp(ChunkColor, new Color(0.84f, 0.79f, 0.70f), RealLook.Active ? 0.42f : 0.55f);
                dustCol.a = RealLook.Active ? 0.54f : 0.72f;
                FX.Burst(point + Vector3.up * 0.25f, dustCol, 14, 4.6f, 0.62f, 0.64f, 0.35f);
                HazardDebrisPool.SpawnBarrierDebris(
                    transform.position, transform.rotation, BarrierWidth,
                    ChunkColor, AccentColor, transform.position.y - 0.96f);
            }
            else
            {
                FX.Burst(point, ChunkColor, 30, 8f, 0.5f, 0.7f, 1.4f);
                SpawnChunks();
            }

            Destroy(gameObject);
        }

        void SpawnChunks()
        {
            for (int i = 0; i < 5; i++)
            {
                var chunk = Build.Part("Chunk", PrimitiveType.Cube, null,
                    transform.position + Random.insideUnitSphere * 0.6f + Vector3.up * 0.5f,
                    Vector3.one * Random.Range(0.35f, 0.7f), MatFactory.Solid(ChunkColor, 0.2f),
                    Random.insideUnitSphere * 90f, true);
                var rb = chunk.AddComponent<Rigidbody>();
                rb.AddForce(Random.insideUnitSphere * 5f + Vector3.up * 4f, ForceMode.VelocityChange);
                Destroy(chunk, 4f);
            }
        }
    }

    /// <summary>Drops a heavy object onto the road on a timer, then resets it.</summary>
    public class FallingObject : MonoBehaviour
    {
        public float Interval = 5f;
        public float DropHeight = 14f;
        public float FallSpeed = 22f;
        public Color WoodColor = new Color(0.75f, 0.55f, 0.30f);
        public bool UseCraftedFX;
        /// <summary>Balloon or drone that holds the crate (real look). It stays up while the crate drops.</summary>
        public Transform Lifter;

        Vector3 _top;
        float _timer;
        float _lift;
        bool _falling;

        void LateUpdate()
        {
            if (Lifter == null) return;
            _lift = Mathf.MoveTowards(_lift, _falling ? 2.6f : 0f, Time.deltaTime * (_falling ? 3.4f : 2.2f));
            Vector3 rest = _falling ? _top : transform.position;
            Lifter.position = rest + Vector3.up * _lift;
            Lifter.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f + _top.x) * 2.2f, 0f, Mathf.Cos(Time.time * 0.9f + _top.z) * 2.2f);
        }

        void Start()
        {
            _top = transform.position + Vector3.up * DropHeight;
            transform.position = _top;
            _timer = Random.Range(0f, Interval);
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (!_falling)
            {
                _timer -= dt;
                // Hover and wobble menacingly before letting go.
                transform.position = _top + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.35f;
                if (_timer <= 0f) _falling = true;
                return;
            }

            transform.position += Vector3.down * (FallSpeed * dt);
            if (transform.position.y <= _top.y - DropHeight)
            {
                if (UseCraftedFX && LookSettings.Current != LookTier.Classic)
                {
                    Vector3 groundPos = new Vector3(transform.position.x, _top.y - DropHeight - 1.38f, transform.position.z);
                    Color ringCol = RealLook.Active
                        ? RealHazardMeshes.ConePuffColor(WorldLook.CurrentTheme)
                        : new Color(0.84f, 0.78f, 0.68f, 0.82f);
                    FX.LandingRing(groundPos, Vector3.up, ringCol);
                    HazardDebrisPool.SpawnCrateSplinters(groundPos, WoodColor);
                }
                else
                {
                    FX.Burst(transform.position, new Color(0.85f, 0.8f, 0.7f), 26, 7f, 0.7f, 0.6f);
                }
                AudioManager.Play(SfxId.Land, transform.position, 0.7f);
                _falling = false;
                _timer = Interval;
                transform.position = _top;
            }
        }
    }

    // =========================================================================================
    //  COHESIVE PER-BIOME ROLLING BOULDER MESH KIT (cached, deterministic, zero-camo)
    // =========================================================================================
    static class BoulderMeshKit
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static void ClearCache()
        {
            Cache.Clear();
        }

        struct BVert
        {
            public Vector3 Pos;
            public Vector3 Norm;
            public Vector3 Dir;
            public float Crack;
        }

        struct BTri
        {
            public BVert A;
            public BVert B;
            public BVert C;
        }

        struct BCutEdge
        {
            public BVert P0;
            public BVert P1;
            public int PlaneIdx;
        }

        sealed class MeshAcc
        {
            readonly List<Vector3> _verts = new List<Vector3>(2048);
            readonly List<Vector3> _norms = new List<Vector3>(2048);
            readonly List<Color32> _cols = new List<Color32>(2048);
            readonly List<Vector2> _uvs = new List<Vector2>(2048);
            readonly List<int> _tris = new List<int>(4096);

            public void AddSmoothTri(Vector3 a, Vector3 b, Vector3 c,
                                     Vector3 na, Vector3 nb, Vector3 nc,
                                     Color ca, Color cb, Color cc)
            {
                int idx = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _norms.Add(na); _norms.Add(nb); _norms.Add(nc);
                _cols.Add((Color32)ca); _cols.Add((Color32)cb); _cols.Add((Color32)cc);
                _uvs.Add(Vector2.zero); _uvs.Add(Vector2.zero); _uvs.Add(Vector2.zero);
                _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
            }

            public void AddFlatTri(Vector3 a, Vector3 b, Vector3 c,
                                   Color ca, Color cb, Color cc, Vector3 outwardHint)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(n, outwardHint) < 0f)
                {
                    Vector3 tp = b; b = c; c = tp;
                    Color tc = cb; cb = cc; cc = tc;
                    n = -n;
                }
                n.Normalize();
                AddSmoothTri(a, b, c, n, n, n, ca, cb, cc);
            }

            public void AddFlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                                    Color ca, Color cb, Color cc, Color cd, Vector3 outwardHint)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
                if (n.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(n, outwardHint) < 0f)
                {
                    AddSmoothTri(a, d, c, -n.normalized, -n.normalized, -n.normalized, ca, cd, cc);
                    AddSmoothTri(a, c, b, -n.normalized, -n.normalized, -n.normalized, ca, cc, cb);
                }
                else
                {
                    n.Normalize();
                    AddSmoothTri(a, b, c, n, n, n, ca, cb, cc);
                    AddSmoothTri(a, c, d, n, n, n, ca, cc, cd);
                }
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName };
                mesh.SetVertices(_verts);
                mesh.SetNormals(_norms);
                mesh.SetColors(_cols);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        public static void TryParseThemeAndVariant(string meshName, ref TrackTheme theme, ref int variant)
        {
            if (string.IsNullOrEmpty(meshName)) return;
            const string prefix = "Hazard_Boulder_";
            if (!meshName.StartsWith(prefix)) return;

            int lastUs = meshName.LastIndexOf('_');
            if (lastUs <= prefix.Length || lastUs >= meshName.Length - 1) return;

            string themeToken = meshName.Substring(prefix.Length, lastUs - prefix.Length);
            string varToken = meshName.Substring(lastUs + 1);
            if (varToken == "0") variant = 0;
            else if (varToken == "1") variant = 1;

            switch (themeToken)
            {
                case "SunnyMeadow":  theme = TrackTheme.SunnyMeadow;  break;
                case "CandyCanyon":  theme = TrackTheme.CandyCanyon;  break;
                case "RobotFactory": theme = TrackTheme.RobotFactory; break;
                case "Volcano":      theme = TrackTheme.Volcano;      break;
                case "Dunes":        theme = TrackTheme.Dunes;        break;
                case "Forest":       theme = TrackTheme.Forest;       break;
                case "Glacier":      theme = TrackTheme.Glacier;      break;
                case "Beach":        theme = TrackTheme.Beach;        break;
                case "Swamp":        theme = TrackTheme.Swamp;        break;
                case "NeonCity":     theme = TrackTheme.NeonCity;     break;
                case "Mine":         theme = TrackTheme.Mine;         break;
                case "Farm":         theme = TrackTheme.Farm;         break;
                case "Mesa":         theme = TrackTheme.Mesa;         break;
                case "Riverside":    theme = TrackTheme.Riverside;    break;
            }
        }

        public static Mesh GetBoulderMesh(TrackTheme theme, int variant)
        {
            int v = (variant & 1);
            string key = "CohesiveBoulder_" + theme + "_" + v;
            Mesh cached;
            if (Cache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Mesh built;
            if (theme == TrackTheme.CandyCanyon)
                built = BuildCandyBall(v);
            else if (theme == TrackTheme.Dunes || theme == TrackTheme.Mesa || theme == TrackTheme.Riverside)
                built = BuildSandstoneBoulder(theme, v);
            else if (theme == TrackTheme.Volcano)
                built = BuildVolcanoBoulder(v);
            else if (theme == TrackTheme.Glacier)
                built = BuildGlacierBoulder(v);
            else if (theme == TrackTheme.Mine)
                built = BuildMineBoulder(v);
            else
                built = BuildMossyStoneBoulder(theme, v);

            built.name = key;
            Cache[key] = built;
            return built;
        }

        public static Mesh GetVolcanoCoreMesh(int variant)
        {
            int v = (variant & 1);
            string key = "CohesiveBoulder_VolcanoCore_" + v;
            Mesh cached;
            if (Cache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Mesh built = BuildVolcanoCore(v);
            built.name = key;
            Cache[key] = built;
            return built;
        }

        // ---- Shared Geometry Primitives -----------------------------------------------------

        static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(1e-5f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static BVert LerpVert(BVert a, BVert b, float t)
        {
            Vector3 n = Vector3.Lerp(a.Norm, b.Norm, t);
            Vector3 d = Vector3.Lerp(a.Dir, b.Dir, t);
            return new BVert
            {
                Pos = Vector3.Lerp(a.Pos, b.Pos, t),
                Norm = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up,
                Dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.up,
                Crack = Mathf.Lerp(a.Crack, b.Crack, t)
            };
        }

        static void BuildIcosphere(int subdiv, out List<Vector3> verts, out List<int> tris)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            verts = new List<Vector3>(642)
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            tris = new List<int>(3840)
            {
                0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
                1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
                3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
                4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
            };

            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = verts[tris[i]];
                Vector3 b = verts[tris[i + 1]];
                Vector3 c = verts[tris[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                {
                    int tmp = tris[i + 1];
                    tris[i + 1] = tris[i + 2];
                    tris[i + 2] = tmp;
                }
            }

            var midCache = new Dictionary<long, int>(1024);
            for (int s = 0; s < subdiv; s++)
            {
                midCache.Clear();
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int v0 = tris[i], v1 = tris[i + 1], v2 = tris[i + 2];
                    int a = MidPoint(v0, v1, verts, midCache);
                    int b = MidPoint(v1, v2, verts, midCache);
                    int c = MidPoint(v2, v0, verts, midCache);
                    next.Add(v0); next.Add(a); next.Add(c);
                    next.Add(v1); next.Add(b); next.Add(a);
                    next.Add(v2); next.Add(c); next.Add(b);
                    next.Add(a);  next.Add(b); next.Add(c);
                }
                tris = next;
            }
        }

        static int MidPoint(int i0, int i1, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long lo = i0 < i1 ? i0 : i1;
            long hi = i0 < i1 ? i1 : i0;
            long key = (lo << 32) | hi;
            int idx;
            if (cache.TryGetValue(key, out idx)) return idx;
            idx = verts.Count;
            verts.Add((verts[i0] + verts[i1]).normalized);
            cache[key] = idx;
            return idx;
        }

        static Quaternion VariantRotation(int variant)
        {
            return variant == 0 ? Quaternion.identity : Quaternion.Euler(18f, 125f, -22f);
        }

        static void GetStandardChipPlanes(int variant, float depthScale, out Vector3[] dirs, out float[] dists)
        {
            Quaternion vr = VariantRotation(variant);
            // 4 well-separated large flat chip planes (66-153 deg apart, all 100-164 deg from capDir).
            dirs = new[]
            {
                (vr * new Vector3( 0.82f, -0.30f, -0.49f)).normalized,
                (vr * new Vector3(-0.84f, -0.16f,  0.52f)).normalized,
                (vr * new Vector3( 0.12f, -0.58f,  0.80f)).normalized,
                (vr * new Vector3(-0.28f, -0.76f, -0.58f)).normalized
            };
            dists = new[]
            {
                1.77f * depthScale,
                1.75f * depthScale,
                1.80f * depthScale,
                1.78f * depthScale
            };
        }

        static float EvaluateSolidRadius(Vector3 d, float seed)
        {
            float n1 = Mathf.Sin(d.x * 2.5f + seed) * Mathf.Cos(d.y * 2.3f - seed * 0.7f);
            float n2 = Mathf.Sin(d.z * 3.4f + d.x * 2.0f + seed * 1.1f);
            float ovoid = 1f + d.x * d.x * 0.018f - d.y * d.y * 0.024f + d.z * d.z * 0.006f;
            return 1.99f * ovoid * (1f + n1 * 0.036f + n2 * 0.022f);
        }

        static float EvaluateCracks(Vector3 d, float seed, bool fullWrap)
        {
            // 3 distinct wandering fracture grooves wrapped asymmetrically so rolling motion stands out.
            float w1 = Mathf.Abs(Vector3.Dot(d, new Vector3( 0.74f,  0.46f,  0.49f).normalized)
                     + 0.13f * Mathf.Sin(d.y * 4.8f + seed));
            float w2 = Mathf.Abs(Vector3.Dot(d, new Vector3(-0.48f,  0.76f,  0.44f).normalized)
                     + 0.12f * Mathf.Cos(d.x * 5.2f - seed * 1.2f));
            float w3 = Mathf.Abs(Vector3.Dot(d, new Vector3( 0.28f, -0.46f,  0.84f).normalized)
                     + 0.11f * Mathf.Sin(d.z * 5.6f + seed * 0.8f));

            float inner = fullWrap ? 0.018f : 0.014f;
            float outer = fullWrap ? 0.092f : 0.064f;
            float k1 = 1f - SmoothStep(inner, outer, w1);
            float k2 = 1f - SmoothStep(inner, outer, w2);
            float k3 = 1f - SmoothStep(inner, outer, w3);

            if (!fullWrap)
            {
                // Taper each crack cleanly into ~190-deg natural fracture arcs instead of full equator rings.
                k1 *= SmoothStep(-0.35f, 0.10f, d.z);
                k2 *= SmoothStep(-0.35f, 0.10f, -d.x);
                k3 *= SmoothStep(-0.35f, 0.10f, -d.y);
            }
            return Mathf.Max(k1, Mathf.Max(k2, k3));
        }

        static List<BTri> BuildSculptedStoneBase(int variant, bool isVolcano, bool isMine)
        {
            List<Vector3> unitVerts;
            List<int> rawTris;
            BuildIcosphere(3, out unitVerts, out rawTris);

            float seed = variant * 2.17f + 0.65f;
            int vCount = unitVerts.Count;
            var pos = new Vector3[vCount];
            var nrm = new Vector3[vCount];
            var crk = new float[vCount];

            // Mine keeps 3 crystal pockets aligned with ObstacleManager's GeodeCrystals child mesh.
            Vector3[] pockets =
            {
                new Vector3( 0.75f,  0.45f,  0.48f).normalized,
                new Vector3(-0.68f, -0.35f,  0.64f).normalized,
                new Vector3( 0.15f, -0.62f, -0.77f).normalized
            };

            for (int i = 0; i < vCount; i++)
            {
                Vector3 d = unitVerts[i];
                float solidR = EvaluateSolidRadius(d, seed);
                float crack = EvaluateCracks(d, seed, fullWrap: isVolcano);
                crk[i] = crack;

                float r;
                if (isVolcano)
                {
                    // Outer basalt stays >= solidR (~1.95-2.04 m); deep cracks plunge -0.165 m exposing LavaCore.
                    r = solidR - crack * 0.165f;
                }
                else if (isMine)
                {
                    float pm = 0f;
                    for (int p = 0; p < pockets.Length; p++)
                    {
                        float dp = Vector3.Dot(d, pockets[p]);
                        if (dp > 0.78f)
                            pm = Mathf.Max(pm, SmoothStep(0.78f, 0.94f, dp));
                    }
                    r = solidR - crack * 0.055f - pm * 0.25f;
                }
                else
                {
                    r = solidR - crack * 0.055f;
                }

                pos[i] = d * r;
            }

            // Compute silky area-weighted smooth normals across the rounded stone body.
            for (int i = 0; i < rawTris.Count; i += 3)
            {
                int i0 = rawTris[i], i1 = rawTris[i + 1], i2 = rawTris[i + 2];
                Vector3 fn = Vector3.Cross(pos[i1] - pos[i0], pos[i2] - pos[i0]);
                nrm[i0] += fn; nrm[i1] += fn; nrm[i2] += fn;
            }
            for (int i = 0; i < vCount; i++)
                nrm[i] = nrm[i].sqrMagnitude > 1e-8f ? nrm[i].normalized : unitVerts[i];

            var result = new List<BTri>(rawTris.Count / 3);
            for (int i = 0; i < rawTris.Count; i += 3)
            {
                int i0 = rawTris[i], i1 = rawTris[i + 1], i2 = rawTris[i + 2];
                result.Add(new BTri
                {
                    A = new BVert { Pos = pos[i0], Norm = nrm[i0], Dir = unitVerts[i0], Crack = crk[i0] },
                    B = new BVert { Pos = pos[i1], Norm = nrm[i1], Dir = unitVerts[i1], Crack = crk[i1] },
                    C = new BVert { Pos = pos[i2], Norm = nrm[i2], Dir = unitVerts[i2], Crack = crk[i2] }
                });
            }
            return result;
        }

        /// <summary>
        /// Clips stone triangles against plane dot(pos, chipDir) &lt;= chipDist and emits a watertight
        /// flat-shaded freshly-cleaved chip face with doubled vertices along the exact rim.
        /// </summary>
        static List<BTri> ApplyFlatChipCut(List<BTri> src, Vector3 chipDir, float chipDist,
                                           MeshAcc acc, Color chipCol, Color crackCol)
        {
            var kept = new List<BTri>(src.Count);
            var edges = new List<BCutEdge>(64);

            for (int i = 0; i < src.Count; i++)
            {
                BTri tri = src[i];
                float d0 = Vector3.Dot(tri.A.Pos, chipDir) - chipDist;
                float d1 = Vector3.Dot(tri.B.Pos, chipDir) - chipDist;
                float d2 = Vector3.Dot(tri.C.Pos, chipDir) - chipDist;

                bool in0 = d0 <= 0f, in1 = d1 <= 0f, in2 = d2 <= 0f;
                if (in0 && in1 && in2)
                {
                    kept.Add(tri);
                    continue;
                }
                if (!in0 && !in1 && !in2)
                    continue;

                int inCount = (in0 ? 1 : 0) + (in1 ? 1 : 0) + (in2 ? 1 : 0);
                if (inCount == 1)
                {
                    BVert vIn, vO1, vO2;
                    float dIn, dO1, dO2;
                    if (in0) { vIn = tri.A; dIn = d0; vO1 = tri.B; dO1 = d1; vO2 = tri.C; dO2 = d2; }
                    else if (in1) { vIn = tri.B; dIn = d1; vO1 = tri.C; dO1 = d2; vO2 = tri.A; dO2 = d0; }
                    else { vIn = tri.C; dIn = d2; vO1 = tri.A; dO1 = d0; vO2 = tri.B; dO2 = d1; }

                    float t1 = Mathf.Clamp01(dIn / (dIn - dO1));
                    float t2 = Mathf.Clamp01(dIn / (dIn - dO2));
                    BVert m1 = LerpVert(vIn, vO1, t1);
                    BVert m2 = LerpVert(vIn, vO2, t2);
                    m1.Pos -= chipDir * (Vector3.Dot(m1.Pos, chipDir) - chipDist);
                    m2.Pos -= chipDir * (Vector3.Dot(m2.Pos, chipDir) - chipDist);

                    if (Vector3.Cross(m1.Pos - vIn.Pos, m2.Pos - vIn.Pos).sqrMagnitude > 1e-8f)
                        kept.Add(new BTri { A = vIn, B = m1, C = m2 });
                    if ((m2.Pos - m1.Pos).sqrMagnitude > 1e-6f)
                        edges.Add(new BCutEdge { P0 = m1, P1 = m2 });
                }
                else
                {
                    BVert vOut, vI1, vI2;
                    float dOut, dI1, dI2;
                    if (!in0) { vOut = tri.A; dOut = d0; vI1 = tri.B; dI1 = d1; vI2 = tri.C; dI2 = d2; }
                    else if (!in1) { vOut = tri.B; dOut = d1; vI1 = tri.C; dI1 = d2; vI2 = tri.A; dI2 = d0; }
                    else { vOut = tri.C; dOut = d2; vI1 = tri.A; dI1 = d0; vI2 = tri.B; dI2 = d1; }

                    float t1 = Mathf.Clamp01(dOut / (dOut - dI1));
                    float t2 = Mathf.Clamp01(dOut / (dOut - dI2));
                    BVert m1 = LerpVert(vOut, vI1, t1);
                    BVert m2 = LerpVert(vOut, vI2, t2);
                    m1.Pos -= chipDir * (Vector3.Dot(m1.Pos, chipDir) - chipDist);
                    m2.Pos -= chipDir * (Vector3.Dot(m2.Pos, chipDir) - chipDist);

                    if (Vector3.Cross(vI1.Pos - m1.Pos, vI2.Pos - m1.Pos).sqrMagnitude > 1e-8f)
                        kept.Add(new BTri { A = m1, B = vI1, C = vI2 });
                    if (Vector3.Cross(vI2.Pos - m1.Pos, m2.Pos - m1.Pos).sqrMagnitude > 1e-8f)
                        kept.Add(new BTri { A = m1, B = vI2, C = m2 });
                    if ((m2.Pos - m1.Pos).sqrMagnitude > 1e-6f)
                        edges.Add(new BCutEdge { P0 = m1, P1 = m2 });
                }
            }

            if (edges.Count >= 3)
            {
                Vector3 cLoop = Vector3.zero;
                float cCrack = 0f;
                for (int e = 0; e < edges.Count; e++)
                {
                    cLoop += (edges[e].P0.Pos + edges[e].P1.Pos) * 0.5f;
                    cCrack += (edges[e].P0.Crack + edges[e].P1.Crack) * 0.5f;
                }
                cLoop /= edges.Count;
                cLoop -= chipDir * (Vector3.Dot(cLoop, chipDir) - chipDist);
                cCrack = (cCrack / edges.Count) * 0.35f;

                Color centerCol = Color.Lerp(chipCol, crackCol, cCrack);
                for (int e = 0; e < edges.Count; e++)
                {
                    BCutEdge edge = edges[e];
                    Color c0 = Color.Lerp(chipCol, crackCol, edge.P0.Crack * 0.55f);
                    Color c1 = Color.Lerp(chipCol, crackCol, edge.P1.Crack * 0.55f);
                    acc.AddFlatTri(cLoop, edge.P0.Pos, edge.P1.Pos, centerCol, c0, c1, chipDir);
                }
            }

            return kept;
        }

        static void SplitByField(List<BTri> src, System.Func<BVert, float> eval, int planeIdx,
                                 List<BTri> posTris, List<BTri> negTris, List<BCutEdge> cutEdges)
        {
            for (int i = 0; i < src.Count; i++)
            {
                BTri tri = src[i];
                float d0 = eval(tri.A);
                float d1 = eval(tri.B);
                float d2 = eval(tri.C);

                bool s0 = d0 >= 0f, s1 = d1 >= 0f, s2 = d2 >= 0f;
                if (s0 && s1 && s2) { posTris.Add(tri); continue; }
                if (!s0 && !s1 && !s2) { negTris.Add(tri); continue; }

                BVert vL, v1, v2;
                float dL, d1v, d2v;
                bool lonePos;
                if (s0 != s1 && s0 != s2)
                {
                    vL = tri.A; dL = d0; v1 = tri.B; d1v = d1; v2 = tri.C; d2v = d2; lonePos = s0;
                }
                else if (s1 != s0 && s1 != s2)
                {
                    vL = tri.B; dL = d1; v1 = tri.C; d1v = d2; v2 = tri.A; d2v = d0; lonePos = s1;
                }
                else
                {
                    vL = tri.C; dL = d2; v1 = tri.A; d1v = d0; v2 = tri.B; d2v = d1; lonePos = s2;
                }

                float t1 = Mathf.Clamp01(dL / (dL - d1v));
                float t2 = Mathf.Clamp01(dL / (dL - d2v));
                BVert m1 = LerpVert(vL, v1, t1);
                BVert m2 = LerpVert(vL, v2, t2);

                List<BTri> loneDst = lonePos ? posTris : negTris;
                List<BTri> quadDst = lonePos ? negTris : posTris;

                if (Vector3.Cross(m1.Pos - vL.Pos, m2.Pos - vL.Pos).sqrMagnitude > 1e-8f)
                    loneDst.Add(new BTri { A = vL, B = m1, C = m2 });
                if (Vector3.Cross(v1.Pos - m1.Pos, v2.Pos - m1.Pos).sqrMagnitude > 1e-8f)
                    quadDst.Add(new BTri { A = m1, B = v1, C = v2 });
                if (Vector3.Cross(v2.Pos - m1.Pos, m2.Pos - m1.Pos).sqrMagnitude > 1e-8f)
                    quadDst.Add(new BTri { A = m1, B = v2, C = m2 });

                if ((m2.Pos - m1.Pos).sqrMagnitude > 1e-6f)
                    cutEdges.Add(new BCutEdge { P0 = m1, P1 = m2, PlaneIdx = planeIdx });
            }
        }

        static void EmitSmoothStoneTris(MeshAcc acc, List<BTri> tris, Color baseCol, Color crackCol, float crackStrength)
        {
            for (int i = 0; i < tris.Count; i++)
            {
                BTri tri = tris[i];
                Color cA = Color.Lerp(baseCol, crackCol, tri.A.Crack * crackStrength);
                Color cB = Color.Lerp(baseCol, crackCol, tri.B.Crack * crackStrength);
                Color cC = Color.Lerp(baseCol, crackCol, tri.C.Crack * crackStrength);
                acc.AddSmoothTri(tri.A.Pos, tri.B.Pos, tri.C.Pos, tri.A.Norm, tri.B.Norm, tri.C.Norm, cA, cB, cC);
            }
        }

        static void EmitWavyCap(MeshAcc acc, List<BTri> capTris, List<BCutEdge> borderEdges,
                                Vector3 capDir, Color capCol, Color lipCol, float capLift)
        {
            // One connected cap in a single cohesive colour, doubled vertices along the wavy border.
            for (int i = 0; i < capTris.Count; i++)
            {
                BTri tri = capTris[i];
                acc.AddSmoothTri(
                    tri.A.Pos + tri.A.Norm * capLift,
                    tri.B.Pos + tri.B.Norm * capLift,
                    tri.C.Pos + tri.C.Norm * capLift,
                    tri.A.Norm, tri.B.Norm, tri.C.Norm,
                    capCol, capCol, capCol);
            }

            // Watertight bevelled lip connecting raised cap edge cleanly down onto the stone body.
            for (int e = 0; e < borderEdges.Count; e++)
            {
                BCutEdge edge = borderEdges[e];
                Vector3 b0 = edge.P0.Pos;
                Vector3 b1 = edge.P1.Pos;
                Vector3 t0 = b0 + edge.P0.Norm * capLift;
                Vector3 t1 = b1 + edge.P1.Norm * capLift;

                Vector3 mid = (b0 + b1) * 0.5f;
                Vector3 awayFromCap = mid - capDir * Vector3.Dot(mid, capDir);
                Vector3 nMid = (edge.P0.Norm + edge.P1.Norm).normalized;
                Vector3 hint = awayFromCap.sqrMagnitude > 1e-6f
                    ? (awayFromCap.normalized + nMid * 0.30f).normalized
                    : nMid;

                acc.AddFlatQuad(b0, b1, t1, t0, lipCol, lipCol, capCol, capCol, hint);
            }
        }

        // ---- 1. GREEN WORLDS: Rounded Grey Stone + 4 Flat Bright Chips + 1 Connected Moss Cap + Cracks ----

        static Mesh BuildMossyStoneBoulder(TrackTheme theme, int variant)
        {
            var acc = new MeshAcc();
            Color stoneCol = theme == TrackTheme.Beach
                ? new Color(0.55f, 0.54f, 0.49f)
                : (theme == TrackTheme.Swamp ? new Color(0.41f, 0.43f, 0.42f) : new Color(0.47f, 0.48f, 0.50f));
            Color chipCol = Palette.Lighter(stoneCol, 0.28f);
            Color crackCol = Palette.Darker(stoneCol, 0.58f);
            Color mossCol = theme == TrackTheme.Swamp
                ? new Color(0.26f, 0.42f, 0.17f)
                : (theme == TrackTheme.Beach ? new Color(0.28f, 0.50f, 0.23f) : new Color(0.30f, 0.52f, 0.19f));
            Color mossLip = Palette.Darker(mossCol, 0.22f);

            List<BTri> tris = BuildSculptedStoneBase(variant, isVolcano: false, isMine: false);

            Vector3[] chipDirs;
            float[] chipDists;
            GetStandardChipPlanes(variant, depthScale: 1.0f, out chipDirs, out chipDists);
            for (int k = 0; k < chipDirs.Length; k++)
                tris = ApplyFlatChipCut(tris, chipDirs[k], chipDists[k], acc, chipCol, crackCol);

            // Cut ONE connected moss cap (~25% area, soft wavy border, doubled vertices).
            Quaternion vr = VariantRotation(variant);
            Vector3 capDir = (vr * new Vector3(0.32f, 0.88f, 0.35f)).normalized;
            Vector3 refAxis = Mathf.Abs(capDir.y) < 0.92f ? Vector3.up : Vector3.right;
            Vector3 capU = Vector3.Cross(refAxis, capDir).normalized;
            Vector3 capV = Vector3.Cross(capDir, capU).normalized;
            float wavePhase = variant * 1.45f + 0.35f;

            var capTris = new List<BTri>(420);
            var bodyTris = new List<BTri>(1100);
            var borderEdges = new List<BCutEdge>(64);

            SplitByField(tris, v =>
            {
                Vector3 d = v.Dir;
                float az = Mathf.Atan2(Vector3.Dot(d, capV), Vector3.Dot(d, capU));
                float wave = 0.082f * Mathf.Sin(az * 3f + wavePhase)
                           + 0.048f * Mathf.Cos(az * 5f - wavePhase * 1.3f)
                           + 0.025f * Mathf.Sin(az * 2f + 0.8f);
                return Vector3.Dot(d, capDir) + wave - 0.50f;
            }, 0, capTris, bodyTris, borderEdges);

            EmitSmoothStoneTris(acc, bodyTris, stoneCol, crackCol, 0.88f);
            EmitWavyCap(acc, capTris, borderEdges, capDir, mossCol, mossLip, capLift: 0.024f);
            return acc.ToMesh("CohesiveBoulder_Mossy_" + variant);
        }

        // ---- 2. SANDSTONE WORLDS (Dunes, Mesa, Riverside): Crisp Strata + 4 Flat Chips + Cracks ----

        static Mesh BuildSandstoneBoulder(TrackTheme theme, int variant)
        {
            var acc = new MeshAcc();
            bool isMesa = theme == TrackTheme.Mesa;

            Color[] bands = isMesa
                ? new[]
                {
                    new Color(0.58f, 0.25f, 0.16f), // deep red-brown
                    new Color(0.76f, 0.40f, 0.23f), // warm orange sandstone
                    new Color(0.49f, 0.20f, 0.14f), // dark terracotta
                    new Color(0.80f, 0.57f, 0.37f), // warm ochre-buff
                    new Color(0.62f, 0.28f, 0.18f)  // red caprock
                }
                : new[]
                {
                    new Color(0.72f, 0.48f, 0.27f), // warm desert sandstone
                    new Color(0.84f, 0.65f, 0.42f), // sunlit buff
                    new Color(0.64f, 0.39f, 0.22f), // sienna stratum
                    new Color(0.82f, 0.62f, 0.38f), // golden sandstone
                    new Color(0.70f, 0.45f, 0.25f)  // weathered ochre
                };

            Color chipCol = isMesa ? new Color(0.86f, 0.58f, 0.38f) : new Color(0.91f, 0.78f, 0.56f);
            Color crackCol = isMesa ? new Color(0.28f, 0.11f, 0.08f) : new Color(0.36f, 0.21f, 0.11f);

            List<BTri> tris = BuildSculptedStoneBase(variant, isVolcano: false, isMine: false);

            Vector3[] chipDirs;
            float[] chipDists;
            GetStandardChipPlanes(variant, depthScale: 1.0f, out chipDirs, out chipDists);
            for (int k = 0; k < chipDirs.Length; k++)
                tris = ApplyFlatChipCut(tris, chipDirs[k], chipDists[k], acc, chipCol, crackCol);

            // Tilt strata axis slightly off roll axis so crisp bands visibly tumble as the boulder rolls.
            Quaternion vr = VariantRotation(variant);
            Vector3 strataUp = (vr * new Vector3(0.28f, 0.90f, 0.32f)).normalized;
            float[] cutH = { -1.02f, -0.32f, 0.36f, 1.04f };

            var cur = tris;
            var posTmp = new List<BTri>(tris.Count);
            var negTmp = new List<BTri>(tris.Count);
            var next = new List<BTri>(tris.Count + 256);
            var unusedEdges = new List<BCutEdge>(160);

            for (int p = 0; p < cutH.Length; p++)
            {
                float hPlane = cutH[p];
                posTmp.Clear();
                negTmp.Clear();
                unusedEdges.Clear();
                SplitByField(cur, v => Vector3.Dot(v.Pos, strataUp) - hPlane, p, posTmp, negTmp, unusedEdges);
                next.Clear();
                next.AddRange(negTmp);
                next.AddRange(posTmp);
                var swap = cur;
                cur = next;
                next = swap;
            }

            // Emit each strata band with doubled vertices (razor-sharp seams, watertight against flat chip rims).
            for (int i = 0; i < cur.Count; i++)
            {
                BTri tri = cur[i];
                Vector3 mid = (tri.A.Pos + tri.B.Pos + tri.C.Pos) * (1f / 3f);
                float h = Vector3.Dot(mid, strataUp);
                int band = 0;
                while (band < cutH.Length && h > cutH[band]) band++;

                Color col = bands[band];
                acc.AddSmoothTri(tri.A.Pos, tri.B.Pos, tri.C.Pos, tri.A.Norm, tri.B.Norm, tri.C.Norm,
                    Color.Lerp(col, crackCol, tri.A.Crack * 0.85f),
                    Color.Lerp(col, crackCol, tri.B.Crack * 0.85f),
                    Color.Lerp(col, crackCol, tri.C.Crack * 0.85f));
            }

            return acc.ToMesh("CohesiveBoulder_Sandstone_" + variant);
        }

        // ---- 3. VOLCANO: Dark Basalt + 4 Angular Obsidian Chips + Deep Glowing Lava Cracks ----

        static Mesh BuildVolcanoBoulder(int variant)
        {
            var acc = new MeshAcc();
            Color basaltCol = new Color(0.16f, 0.15f, 0.18f);
            Color chipCol   = new Color(0.27f, 0.25f, 0.29f); // crisp flat cleaved dark basalt catching sun
            Color emberRim  = new Color(0.92f, 0.32f, 0.06f); // glowing hot lava rim inside carved cracks

            List<BTri> tris = BuildSculptedStoneBase(variant, isVolcano: true, isMine: false);

            Vector3[] chipDirs;
            float[] chipDists;
            GetStandardChipPlanes(variant, depthScale: 1.0f, out chipDirs, out chipDists);
            for (int k = 0; k < chipDirs.Length; k++)
                tris = ApplyFlatChipCut(tris, chipDirs[k], chipDists[k], acc, chipCol, emberRim);

            EmitSmoothStoneTris(acc, tris, basaltCol, emberRim, 0.92f);
            return acc.ToMesh("CohesiveBoulder_Volcano_" + variant);
        }

        static Mesh BuildVolcanoCore(int variant)
        {
            // Glowing magma core seated strictly 6.5 cm inside the solid basalt & chip planes,
            // emerging ONLY inside the deep -16.5 cm carved crack channels.
            List<Vector3> unitVerts;
            List<int> rawTris;
            BuildIcosphere(3, out unitVerts, out rawTris);

            float seed = variant * 2.17f + 0.65f;
            Vector3[] chipDirs;
            float[] chipDists;
            GetStandardChipPlanes(variant, depthScale: 1.0f, out chipDirs, out chipDists);

            int vCount = unitVerts.Count;
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];

            for (int i = 0; i < vCount; i++)
            {
                Vector3 d = unitVerts[i];
                Vector3 p = d * (EvaluateSolidRadius(d, seed) - 0.065f);
                for (int k = 0; k < chipDirs.Length; k++)
                {
                    float proj = Vector3.Dot(p, chipDirs[k]);
                    float limit = chipDists[k] - 0.065f;
                    if (proj > limit)
                        p -= chipDirs[k] * (proj - limit);
                }
                verts[i] = p;
                norms[i] = d;
                uvs[i] = Vector2.zero;
            }

            var mesh = new Mesh { name = "CohesiveBoulder_VolcanoCore_" + variant };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = rawTris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- 4. GLACIER: Faceted Glacial Ice Block + Bright Cleavage Chips + Connected Snow Cap ----

        static Mesh BuildGlacierBoulder(int variant)
        {
            var acc = new MeshAcc();
            Color iceBody   = new Color(0.46f, 0.72f, 0.92f);
            Color iceChip   = new Color(0.82f, 0.94f, 1.00f); // bright crisp flat glacial cleavage face
            Color iceCrack  = new Color(0.20f, 0.44f, 0.72f); // deep sapphire fracture line
            Color snowCap   = new Color(0.94f, 0.97f, 1.00f);
            Color snowLip   = new Color(0.74f, 0.86f, 0.96f);

            List<BTri> tris = BuildSculptedStoneBase(variant, isVolcano: false, isMine: false);

            // Slightly deeper, bolder flat cleavage planes so Glacier reads unmistakably as a carved ice block.
            Vector3[] chipDirs;
            float[] chipDists;
            GetStandardChipPlanes(variant, depthScale: 0.97f, out chipDirs, out chipDists);
            for (int k = 0; k < chipDirs.Length; k++)
                tris = ApplyFlatChipCut(tris, chipDirs[k], chipDists[k], acc, iceChip, iceCrack);

            Quaternion vr = VariantRotation(variant);
            Vector3 capDir = (vr * new Vector3(0.32f, 0.88f, 0.35f)).normalized;
            Vector3 refAxis = Mathf.Abs(capDir.y) < 0.92f ? Vector3.up : Vector3.right;
            Vector3 capU = Vector3.Cross(refAxis, capDir).normalized;
            Vector3 capV = Vector3.Cross(capDir, capU).normalized;
            float wavePhase = variant * 1.45f + 0.90f;

            var capTris = new List<BTri>(420);
            var bodyTris = new List<BTri>(1100);
            var borderEdges = new List<BCutEdge>(64);

            SplitByField(tris, v =>
            {
                Vector3 d = v.Dir;
                float az = Mathf.Atan2(Vector3.Dot(d, capV), Vector3.Dot(d, capU));
                float wave = 0.075f * Mathf.Sin(az * 3f + wavePhase)
                           + 0.045f * Mathf.Cos(az * 5f - wavePhase * 1.2f);
                return Vector3.Dot(d, capDir) + wave - 0.50f;
            }, 0, capTris, bodyTris, borderEdges);

            EmitSmoothStoneTris(acc, bodyTris, iceBody, iceCrack, 0.92f);
            EmitWavyCap(acc, capTris, borderEdges, capDir, snowCap, snowLip, capLift: 0.024f);
            return acc.ToMesh("CohesiveBoulder_Glacier_" + variant);
        }

        // ---- 5. MINE: Dark Slate Geode Stone + 3 Cleavage Chips Clear of Crystal Pockets ----

        static Mesh BuildMineBoulder(int variant)
        {
            var acc = new MeshAcc();
            Color slateCol = new Color(0.26f, 0.25f, 0.33f);
            Color chipCol  = new Color(0.42f, 0.41f, 0.50f);
            Color crackCol = new Color(0.13f, 0.12f, 0.18f);

            List<BTri> tris = BuildSculptedStoneBase(variant, isVolcano: false, isMine: true);

            // 3 flat cleavage chips angled strictly away from the 3 GeodeCrystals pockets.
            Vector3[] chipDirs =
            {
                new Vector3(-0.74f,  0.52f, -0.42f).normalized,
                new Vector3( 0.62f, -0.66f,  0.42f).normalized,
                new Vector3( 0.14f,  0.72f, -0.68f).normalized
            };
            float[] chipDists = { 1.80f, 1.78f, 1.81f };
            for (int k = 0; k < chipDirs.Length; k++)
                tris = ApplyFlatChipCut(tris, chipDirs[k], chipDists[k], acc, chipCol, crackCol);

            EmitSmoothStoneTris(acc, tris, slateCol, crackCol, 0.85f);
            return acc.ToMesh("CohesiveBoulder_Mine_" + variant);
        }

        // ---- 6. CANDY CANYON: Smooth Round Candy Ball With Crisp Cut Stripes (Doubled Vertices) ----

        static Mesh BuildCandyBall(int variant)
        {
            var acc = new MeshAcc();
            List<Vector3> unitVerts;
            List<int> rawTris;
            BuildIcosphere(3, out unitVerts, out rawTris);

            const float radius = 1.98f;
            var cur = new List<BTri>(rawTris.Count / 3);
            for (int i = 0; i < rawTris.Count; i += 3)
            {
                Vector3 d0 = unitVerts[rawTris[i]];
                Vector3 d1 = unitVerts[rawTris[i + 1]];
                Vector3 d2 = unitVerts[rawTris[i + 2]];
                cur.Add(new BTri
                {
                    A = new BVert { Pos = d0 * radius, Norm = d0, Dir = d0 },
                    B = new BVert { Pos = d1 * radius, Norm = d1, Dir = d1 },
                    C = new BVert { Pos = d2 * radius, Norm = d2, Dir = d2 }
                });
            }

            // Bold tilted candy stripes cut cleanly along exact planes with doubled vertices & smooth normals.
            Vector3 stripeAxis = variant == 0
                ? new Vector3(0.42f, 0.78f, 0.46f).normalized
                : new Vector3(-0.46f, 0.76f, 0.46f).normalized;
            float[] cuts = { -0.72f, -0.44f, -0.14f, 0.14f, 0.44f, 0.72f };

            Color strawberry = new Color(0.96f, 0.32f, 0.54f);
            Color cream      = new Color(0.98f, 0.95f, 0.88f);
            Color mint       = new Color(0.34f, 0.84f, 0.74f);
            Color lemon      = new Color(0.98f, 0.82f, 0.30f);
            Color[] stripeCols = { strawberry, cream, mint, cream, lemon, cream, strawberry };

            var posTmp = new List<BTri>(cur.Count);
            var negTmp = new List<BTri>(cur.Count);
            var next = new List<BTri>(cur.Count + 256);
            var unusedEdges = new List<BCutEdge>(64);

            for (int p = 0; p < cuts.Length; p++)
            {
                float hPlane = cuts[p] * radius;
                posTmp.Clear();
                negTmp.Clear();
                unusedEdges.Clear();
                SplitByField(cur, v => Vector3.Dot(v.Pos, stripeAxis) - hPlane, p, posTmp, negTmp, unusedEdges);
                next.Clear();
                next.AddRange(negTmp);
                next.AddRange(posTmp);
                var swap = cur;
                cur = next;
                next = swap;
            }

            for (int i = 0; i < cur.Count; i++)
            {
                BTri tri = cur[i];
                Vector3 pMid = (tri.A.Pos + tri.B.Pos + tri.C.Pos) * (1f / 3f);
                float hMid = Vector3.Dot(pMid, stripeAxis);
                int band = 0;
                while (band < cuts.Length && hMid > cuts[band] * radius) band++;

                // Re-project every vertex onto the exact sphere while preserving its plane height
                // so stripe circles stay mathematically smooth and watertight across doubled seams.
                Vector3 pA = ProjectOntoSphereAtHeight(tri.A.Pos, stripeAxis, radius);
                Vector3 pB = ProjectOntoSphereAtHeight(tri.B.Pos, stripeAxis, radius);
                Vector3 pC = ProjectOntoSphereAtHeight(tri.C.Pos, stripeAxis, radius);
                Color col = stripeCols[band];
                acc.AddSmoothTri(pA, pB, pC, pA.normalized, pB.normalized, pC.normalized, col, col, col);
            }

            return acc.ToMesh("CohesiveBoulder_Candy_" + variant);
        }

        static Vector3 ProjectOntoSphereAtHeight(Vector3 p, Vector3 axis, float radius)
        {
            float h = Mathf.Clamp(Vector3.Dot(p, axis), -radius, radius);
            Vector3 lat = p - axis * h;
            float ringR = Mathf.Sqrt(Mathf.Max(0f, radius * radius - h * h));
            if (lat.sqrMagnitude > 1e-10f)
                return axis * h + lat.normalized * ringR;
            return axis * h;
        }
    }
}
