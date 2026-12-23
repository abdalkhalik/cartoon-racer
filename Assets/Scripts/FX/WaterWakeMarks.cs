using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CartoonRacer
{
    /// <summary>
    /// Per-boat foam wake ribbon continuity state stored by value inside <see cref="WheelFX"/>
    /// (zero heap allocations).
    /// </summary>
    public struct WakeStripState
    {
        public bool Active;
        public bool HasStarted;
        public int Generation;
        public int SegmentCount;
        public Vector3 LastPos;
        public Vector3 LastSide;
        public Vector3 LastLeft;
        public Vector3 LastRight;
        public Color32 LastColor;
        public float LastTime;
        public float VCoord;

        public void Reset()
        {
            Active = false;
            HasStarted = false;
            SegmentCount = 0;
            LastTime = 0f;
            VCoord = 0f;
        }
    }

    /// <summary>
    /// Shared pooled foam wake ribbon mesh AND deterministic static Kelvin wake height field for
    /// boat physics. Visual foam ribbons ride the live <see cref="WaterSurface.Height"/> waves with
    /// zero per-frame allocations; the static height field models two fading Kelvin wake arms
    /// (up to 0.28 m high, 2.5 s fade) behind each racer so other boats feel crossing a wake as a
    /// small physical ramp.
    /// </summary>
    [DefaultExecutionOrder(52)]
    public class WaterWakeMarks : MonoBehaviour
    {
        // ---- Visual foam ribbon constants ----------------------------------------------
        public const int MaxSegments = 2400;        // quads: ring buffer capacity shared across all boats
        const float SurfaceLift = 0.085f;           // m: small offset above live wave surface to prevent z-fighting
        const float MinSegmentLength = 0.35f;       // m: minimum advance before adding a new ribbon quad
        const float MaxSegmentLength = 6.50f;       // m: gap threshold that breaks a ribbon cleanly (teleports/jumps)
        const float UVTileScale = 0.36f;            // 1/m: V-coordinate repeat rate along the wake foam texture
        const int FadeInSegments = 2;               // quads: ramp-in segments at strip start to avoid hard square caps

        // ---- Kelvin wake physics height-field constants --------------------------------
        const int MaxWakeRacers = 8;                // boats: maximum simultaneous boats tracked in the wake field
        const int SamplesPerRacer = 40;             // samples: per-boat trail ring buffer (covers > 2.5 s at top speed)
        const float WakeMaxHeight = 0.28f;          // m: peak height of each Kelvin wake arm crest
        const float WakeFadeSeconds = 2.50f;        // s: lifetime over which a Kelvin wake decays to zero
        const float WakeRampInSeconds = 0.14f;      // s: short fade-in behind the transom to prevent sharp step edges
        const float WakeMinSampleSpacing = 2.0f;    // m: minimum stern travel between recorded physics wake samples
        const float WakeMaxSampleInterval = 0.08f;  // s: maximum time gap between samples while moving
        const float WakeBreakDistance = 16.0f;      // m: jump/teleport gap that starts a fresh wake segment
        const float WakeMinBoatSpeed = 4.0f;        // m/s: minimum forward speed required to leave a physical wake
        const float WakeFullSpeed = 24.0f;          // m/s: speed at which wake amplitude reaches full strength
        const float WakeInitialHalfBeam = 0.85f;    // m: initial lateral offset of the two arms at the transom
        const float WakeBaseSpreadRate = 0.90f;     // m/s: baseline outward expansion speed of each Kelvin arm
        const float WakeKelvinSlope = 0.22f;        // unitless: speed-scaled V-angle expansion (~12.5 deg half-angle)
        const float WakeMaxArmHalfWidth = 9.5f;     // m: maximum half-width of the Kelvin V so arms stay in channel
        const float WakeCrestHalfWidth = 1.65f;     // m: half-width of each smooth cosine wake crest profile

        struct WakeTrailSample
        {
            public float X;
            public float Z;
            public float SpawnTime;
            public float Speed;
            public float Strength;
            public bool BreakAfter;
        }

        sealed class RacerWakeTrail
        {
            public CarController Owner;
            public readonly WakeTrailSample[] Samples = new WakeTrailSample[SamplesPerRacer];
            public int Head;
            public int Count;
            public float LastX;
            public float LastZ;
            public float LastTime;
            public float MinX;
            public float MaxX;
            public float MinZ;
            public float MaxZ;

            public void Clear()
            {
                Owner = null;
                Head = 0;
                Count = 0;
                LastTime = float.NegativeInfinity;
                MinX = MaxX = MinZ = MaxZ = 0f;
            }
        }

        static readonly RacerWakeTrail[] _wakeTrails = CreateWakeTrails();

        static RacerWakeTrail[] CreateWakeTrails()
        {
            var arr = new RacerWakeTrail[MaxWakeRacers];
            for (int i = 0; i < MaxWakeRacers; i++)
                arr[i] = new RacerWakeTrail();
            return arr;
        }

        static WaterWakeMarks _instance;
        static int _generation = 1;
        static int _activeWaterCarCount;
        static bool _sceneHookRegistered;

        Mesh _mesh;
        MeshRenderer _renderer;

        Vector3[] _vertices;
        Vector3[] _baseVertices;
        float[] _baseWaterY;
        Vector3[] _prevSideDir;
        Vector3[] _segSideDir;
        Vector3[] _normals;
        Vector2[] _uvs;
        Color32[] _colors;
        byte[] _baseAlpha;
        float[] _spawnTimePrev;
        float[] _spawnTime;
        float[] _lifetime;
        float[] _expandRate;
        bool[] _segAlive;
        int[] _triangles;

        static readonly int[] EmptyTriangles = new int[3];

        int _head;
        int _count;
        int _aliveCount;
        bool _trianglesDirty;
        object _lastTrackRef;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _generation = 1;
            _activeWaterCarCount = 0;
            ClearWakeField();
            if (_sceneHookRegistered)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                _sceneHookRegistered = false;
            }
        }

        static void EnsureSceneHook()
        {
            if (_sceneHookRegistered) return;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            _sceneHookRegistered = true;
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Clear();
        }

        public static void RegisterBoat()
        {
            EnsureSceneHook();
            _activeWaterCarCount++;
        }

        public static void UnregisterBoat()
        {
            _activeWaterCarCount = Mathf.Max(0, _activeWaterCarCount - 1);
            if (_activeWaterCarCount == 0)
                Clear();
        }

        public static void Clear()
        {
            if (FXShutdown.Quitting) return;
            _generation++;
            ClearWakeField();
            if (_instance != null)
                _instance.ClearInternal();
        }

        // =================================================================================
        //  STATIC KELVIN WAKE HEIGHT FIELD (used by CarController.Water for OTHER boats)
        // =================================================================================

        /// <summary>Clears all recorded physics wake trails (called on track build / scene reset).</summary>
        public static void ClearWakeField()
        {
            for (int i = 0; i < _wakeTrails.Length; i++)
                _wakeTrails[i].Clear();
        }

        /// <summary>Clears one boat's wake trail (e.g. on teleport or respawn).</summary>
        public static void ClearWakeFor(CarController owner)
        {
            if (owner == null) return;
            for (int i = 0; i < _wakeTrails.Length; i++)
            {
                if (ReferenceEquals(_wakeTrails[i].Owner, owner))
                {
                    _wakeTrails[i].Clear();
                    return;
                }
            }
        }

        /// <summary>
        /// Appends a deterministic Kelvin wake trail sample behind a wet moving boat.
        /// Works identically in play mode and edit-mode audits using <see cref="WaterSurface.Now"/>.
        /// </summary>
        public static void RecordWake(CarController owner, Vector3 sternWorldPos, float forwardSpeed, float waterContact)
        {
            if (owner == null) return;

            float now = WaterSurface.Now;
            RacerWakeTrail trail = FindOrAllocateTrail(owner, now);
            if (trail == null) return;

            // If clock jumped backwards (e.g. new audit level), reset this trail cleanly.
            if (trail.Count > 0 && now < trail.LastTime - 0.001f)
            {
                trail.Head = 0;
                trail.Count = 0;
            }

            float absSpeed = Mathf.Abs(forwardSpeed);
            if (absSpeed < WakeMinBoatSpeed || waterContact < 0.12f)
            {
                // Mark a clean break when the boat launches into air or slows to a crawl.
                if (trail.Count > 0)
                {
                    int lastIdx = (trail.Head - 1 + SamplesPerRacer) % SamplesPerRacer;
                    trail.Samples[lastIdx].BreakAfter = true;
                }
                return;
            }

            float sx = sternWorldPos.x;
            float sz = sternWorldPos.z;

            if (trail.Count > 0)
            {
                float dx = sx - trail.LastX;
                float dz = sz - trail.LastZ;
                float distSq = dx * dx + dz * dz;
                float dt = now - trail.LastTime;

                if (distSq > WakeBreakDistance * WakeBreakDistance)
                {
                    int lastIdx = (trail.Head - 1 + SamplesPerRacer) % SamplesPerRacer;
                    trail.Samples[lastIdx].BreakAfter = true;
                }
                else if (distSq < WakeMinSampleSpacing * WakeMinSampleSpacing && dt < WakeMaxSampleInterval)
                {
                    return;
                }
            }

            float speedFactor = Mathf.Clamp01((absSpeed - WakeMinBoatSpeed) / (WakeFullSpeed - WakeMinBoatSpeed));
            // Heavier displacement hulls push a slightly fuller wake at the same speed.
            float hullScale = owner.Vehicle == VehicleType.Boat ? 1.0f : 0.90f;
            float strength = Mathf.Clamp01(speedFactor * Mathf.Clamp01(waterContact * 1.4f) * hullScale);

            trail.Samples[trail.Head] = new WakeTrailSample
            {
                X = sx,
                Z = sz,
                SpawnTime = now,
                Speed = absSpeed,
                Strength = strength,
                BreakAfter = false
            };

            trail.Head = (trail.Head + 1) % SamplesPerRacer;
            if (trail.Count < SamplesPerRacer) trail.Count++;

            trail.LastX = sx;
            trail.LastZ = sz;
            trail.LastTime = now;

            RefreshTrailBounds(trail, now);
        }

        /// <summary>
        /// Evaluates the combined Kelvin wake height contribution (0 .. 0.28 m) at world (x, z)
        /// from all OTHER boats (excluding <paramref name="ignoreOwner"/>).
        /// Not included in <see cref="WaterSurface.Height"/>; called by hull buoyancy points so
        /// crossing another racer's wake feels like a small physical ramp.
        /// </summary>
        public static float SampleWakeHeight(float x, float z, CarController ignoreOwner)
        {
            float now = WaterSurface.Now;
            float totalHeight = 0f;
            const float aabbPad = WakeMaxArmHalfWidth + WakeCrestHalfWidth + 1.0f;

            for (int r = 0; r < _wakeTrails.Length; r++)
            {
                RacerWakeTrail trail = _wakeTrails[r];
                if (trail.Owner == null || ReferenceEquals(trail.Owner, ignoreOwner) || trail.Count < 2)
                    continue;

                // Fast rejection if entire trail expired or query lies outside its bounding box.
                if (now - trail.LastTime >= WakeFadeSeconds)
                    continue;
                if (x < trail.MinX - aabbPad || x > trail.MaxX + aabbPad ||
                    z < trail.MinZ - aabbPad || z > trail.MaxZ + aabbPad)
                    continue;

                float racerContrib = EvaluateTrailWake(trail, x, z, now);
                totalHeight += racerContrib;
                if (totalHeight >= WakeMaxHeight)
                    return WakeMaxHeight;
            }

            return totalHeight;
        }

        static RacerWakeTrail FindOrAllocateTrail(CarController owner, float now)
        {
            int freeSlot = -1;
            int oldestSlot = 0;
            float oldestTime = float.MaxValue;

            for (int i = 0; i < _wakeTrails.Length; i++)
            {
                var t = _wakeTrails[i];
                if (ReferenceEquals(t.Owner, owner))
                    return t;
                if (t.Owner == null)
                {
                    if (freeSlot < 0) freeSlot = i;
                }
                else if (t.LastTime < oldestTime)
                {
                    oldestTime = t.LastTime;
                    oldestSlot = i;
                }
            }

            int pick = freeSlot >= 0 ? freeSlot : oldestSlot;
            var chosen = _wakeTrails[pick];
            chosen.Clear();
            chosen.Owner = owner;
            chosen.LastTime = now;
            return chosen;
        }

        static void RefreshTrailBounds(RacerWakeTrail trail, float now)
        {
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;
            bool any = false;

            int start = (trail.Head - trail.Count + SamplesPerRacer) % SamplesPerRacer;
            for (int k = 0; k < trail.Count; k++)
            {
                int idx = (start + k) % SamplesPerRacer;
                var s = trail.Samples[idx];
                if (now - s.SpawnTime >= WakeFadeSeconds) continue;
                if (s.X < minX) minX = s.X;
                if (s.X > maxX) maxX = s.X;
                if (s.Z < minZ) minZ = s.Z;
                if (s.Z > maxZ) maxZ = s.Z;
                any = true;
            }

            if (any)
            {
                trail.MinX = minX;
                trail.MaxX = maxX;
                trail.MinZ = minZ;
                trail.MaxZ = maxZ;
            }
            else
            {
                trail.MinX = trail.MaxX = trail.LastX;
                trail.MinZ = trail.MaxZ = trail.LastZ;
            }
        }

        static float EvaluateTrailWake(RacerWakeTrail trail, float x, float z, float now)
        {
            int count = trail.Count;
            int start = (trail.Head - count + SamplesPerRacer) % SamplesPerRacer;

            float bestHeight = 0f;

            for (int k = 0; k < count - 1; k++)
            {
                int i0 = (start + k) % SamplesPerRacer;
                WakeTrailSample a = trail.Samples[i0];
                if (a.BreakAfter) continue;

                int i1 = (i0 + 1) % SamplesPerRacer;
                WakeTrailSample b = trail.Samples[i1];

                // Skip segments that have completely faded out.
                float age1 = now - b.SpawnTime;
                if (age1 >= WakeFadeSeconds || age1 < 0f) continue;

                float abx = b.X - a.X;
                float abz = b.Z - a.Z;
                float abLenSq = abx * abx + abz * abz;
                if (abLenSq < 0.04f) continue;

                float t = ((x - a.X) * abx + (z - a.Z) * abz) / abLenSq;
                if (t < 0f) t = 0f;
                else if (t > 1f) t = 1f;

                float px = a.X + abx * t;
                float pz = a.Z + abz * t;
                float dx = x - px;
                float dz = z - pz;
                float latDistSq = dx * dx + dz * dz;

                const float maxReach = WakeMaxArmHalfWidth + WakeCrestHalfWidth;
                if (latDistSq >= maxReach * maxReach) continue;

                float spawnTime = a.SpawnTime + (b.SpawnTime - a.SpawnTime) * t;
                float age = now - spawnTime;
                if (age <= 0.03f || age >= WakeFadeSeconds) continue;

                float speed = a.Speed + (b.Speed - a.Speed) * t;
                float strength = a.Strength + (b.Strength - a.Strength) * t;
                if (strength <= 0.01f) continue;

                // Two symmetrical Kelvin arms expanding smoothly outward with age.
                float armOffset = WakeInitialHalfBeam + (WakeBaseSpreadRate + speed * WakeKelvinSlope) * age;
                if (armOffset > WakeMaxArmHalfWidth) armOffset = WakeMaxArmHalfWidth;

                float latDist = Mathf.Sqrt(latDistSq);
                float distToArm = Mathf.Abs(latDist - armOffset);
                if (distToArm >= WakeCrestHalfWidth) continue;

                // Smooth C1 cosine ramp profile across each Kelvin arm crest.
                float u = distToArm / WakeCrestHalfWidth;
                float profile = 0.5f * (1f + Mathf.Cos(u * Mathf.PI));

                float fadeOut = 1f - (age / WakeFadeSeconds);
                fadeOut *= fadeOut;
                float fadeIn = age < WakeRampInSeconds ? (age / WakeRampInSeconds) : 1f;

                float h = WakeMaxHeight * strength * fadeOut * fadeIn * profile;
                if (h > bestHeight) bestHeight = h;
            }

            return bestHeight;
        }

        // =================================================================================
        //  POOLED FOAM WAKE RIBBON RENDERING (rides live WaterSurface.Height waves)
        // =================================================================================

        static WaterWakeMarks EnsureInstance()
        {
            EnsureSceneHook();
            if (_instance != null) return _instance;

            var go = new GameObject("CR_WaterWakeMarks");
            _instance = go.AddComponent<WaterWakeMarks>();
            _instance.InitMesh();
            return _instance;
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (_mesh == null) InitMesh();
        }

        internal static void ReleaseForQuit()
        {
            if (_instance == null || _instance._mesh == null) return;
            Object.DestroyImmediate(_instance._mesh);
            _instance._mesh = null;
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_mesh != null)
            {
                Destroy(_mesh);
                _mesh = null;
            }
        }

        void InitMesh()
        {
            if (_mesh != null) return;

            int vertCount = MaxSegments * 4;
            int idxCount = MaxSegments * 6;

            _vertices = new Vector3[vertCount];
            _baseVertices = new Vector3[vertCount];
            _baseWaterY = new float[vertCount];
            _prevSideDir = new Vector3[MaxSegments];
            _segSideDir = new Vector3[MaxSegments];
            _normals = new Vector3[vertCount];
            _uvs = new Vector2[vertCount];
            _colors = new Color32[vertCount];
            _baseAlpha = new byte[vertCount];
            _spawnTimePrev = new float[MaxSegments];
            _spawnTime = new float[MaxSegments];
            _lifetime = new float[MaxSegments];
            _expandRate = new float[MaxSegments];
            _segAlive = new bool[MaxSegments];
            _triangles = new int[idxCount];

            for (int s = 0; s < MaxSegments; s++)
            {
                int v = s * 4;
                int t = s * 6;
                _normals[v + 0] = Vector3.up;
                _normals[v + 1] = Vector3.up;
                _normals[v + 2] = Vector3.up;
                _normals[v + 3] = Vector3.up;

                _triangles[t + 0] = v + 0;
                _triangles[t + 1] = v + 2;
                _triangles[t + 2] = v + 1;
                _triangles[t + 3] = v + 1;
                _triangles[t + 4] = v + 2;
                _triangles[t + 5] = v + 3;
            }

            _mesh = new Mesh { name = "CR_WaterWakeMarks_Mesh" };
            _mesh.MarkDynamic();
            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(EmptyTriangles, 0, false);
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(12000f, 4000f, 12000f));

            var mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = _mesh;

            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = MatFactory.SkidMark(FXTextures.WakeFoam);
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderer.enabled = false;
        }

        void ClearInternal()
        {
            _head = 0;
            _count = 0;
            _aliveCount = 0;
            _trianglesDirty = false;
            if (_segAlive != null)
            {
                for (int i = 0; i < _segAlive.Length; i++)
                    _segAlive[i] = false;
            }
            if (_mesh != null)
                _mesh.SetTriangles(EmptyTriangles, 0, false);
            if (_renderer != null)
                _renderer.enabled = false;
        }

        /// <summary>Appends a foam wake sample to the shared fading wake ribbon pool.</summary>
        public static void AddSample(ref WakeStripState state, Vector3 waterPos, float halfWidth,
                                     Color32 color, float lifetime, float expandRate)
        {
            if (LookSettings.Current == LookTier.Classic || !Application.isPlaying)
            {
                state.Reset();
                return;
            }

            if (state.Generation != _generation)
            {
                state.Reset();
                state.Generation = _generation;
            }

            // Store undisplaced base course height on the ribbon so LateUpdate can re-sample live waves cleanly.
            float baseY = WaterSurface.HasTrackField
                ? WaterSurface.BaseHeight(waterPos.x, waterPos.z)
                : (waterPos.y - WaterSurface.Height(waterPos.x, waterPos.z));
            Vector3 basePos = new Vector3(waterPos.x, baseY, waterPos.z);

            if (!state.Active)
            {
                state.Active = true;
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = basePos;
                state.LastSide = Vector3.right;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                return;
            }

            Vector3 delta = basePos - state.LastPos;
            float distSq = delta.sqrMagnitude;
            if (distSq < MinSegmentLength * MinSegmentLength)
                return;

            if (distSq > MaxSegmentLength * MaxSegmentLength)
            {
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = basePos;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                return;
            }

            Vector3 tangent = new Vector3(delta.x, 0f, delta.z);
            if (tangent.sqrMagnitude < 1e-5f) return;
            tangent.Normalize();

            Vector3 side = new Vector3(tangent.z, 0f, -tangent.x); // Cross(up, tangent)
            float dist = Mathf.Sqrt(distSq);
            Vector3 currLeft = basePos - side * halfWidth;
            Vector3 currRight = basePos + side * halfWidth;

            if (state.HasStarted && Vector3.Dot(currRight - currLeft, state.LastRight - state.LastLeft) < 0f)
            {
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = basePos;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                return;
            }

            int nextSeg = state.SegmentCount + 1;
            float fadeIn = nextSeg >= FadeInSegments ? 1f : (nextSeg / (float)FadeInSegments);
            byte outAlpha = (byte)Mathf.RoundToInt(color.a * fadeIn);
            Color32 currColor = new Color32(color.r, color.g, color.b, outAlpha);

            Vector3 prevLeft;
            Vector3 prevRight;
            Vector3 prevSide;
            Color32 prevColor;
            float prevTime;
            float nowTime = Time.time;

            if (!state.HasStarted)
            {
                prevLeft = state.LastPos - side * halfWidth;
                prevRight = state.LastPos + side * halfWidth;
                prevSide = side;
                prevColor = new Color32(color.r, color.g, color.b, 0);
                prevTime = nowTime;
                state.HasStarted = true;
            }
            else
            {
                prevLeft = state.LastLeft;
                prevRight = state.LastRight;
                prevSide = state.LastSide;
                prevColor = state.LastColor;
                prevTime = state.LastTime;
            }

            float nextV = state.VCoord + dist * UVTileScale;
            WaterWakeMarks mgr = EnsureInstance();
            mgr.PushQuad(prevLeft, prevRight, currLeft, currRight, prevSide, side,
                         state.VCoord, nextV, prevColor, currColor, prevTime, nowTime, lifetime, expandRate);

            state.SegmentCount = nextSeg;
            state.LastPos = basePos;
            state.LastSide = side;
            state.LastLeft = currLeft;
            state.LastRight = currRight;
            state.LastColor = currColor;
            state.LastTime = nowTime;
            state.VCoord = nextV;
        }

        /// <summary>Tapers off an active wake strip cleanly when a boat slows down or launches off a jump.</summary>
        public static void EndStrip(ref WakeStripState state, Vector3 waterPos, float halfWidth, float lifetime, float expandRate)
        {
            if (!state.Active) return;

            if (!state.HasStarted || state.Generation != _generation
                || LookSettings.Current == LookTier.Classic || !Application.isPlaying
                || _instance == null || state.LastColor.a <= 2)
            {
                state.Reset();
                return;
            }

            float baseY = WaterSurface.HasTrackField
                ? WaterSurface.BaseHeight(waterPos.x, waterPos.z)
                : (waterPos.y - WaterSurface.Height(waterPos.x, waterPos.z));
            Vector3 basePos = new Vector3(waterPos.x, baseY, waterPos.z);

            Vector3 delta = basePos - state.LastPos;
            float distSq = delta.sqrMagnitude;
            if (distSq >= 0.04f && distSq <= MaxSegmentLength * MaxSegmentLength)
            {
                Vector3 tang = new Vector3(delta.x, 0f, delta.z);
                if (tang.sqrMagnitude >= 1e-5f)
                {
                    tang.Normalize();
                    Vector3 side = new Vector3(tang.z, 0f, -tang.x);
                    Vector3 endLeft = basePos - side * halfWidth;
                    Vector3 endRight = basePos + side * halfWidth;
                    if (Vector3.Dot(endRight - endLeft, state.LastRight - state.LastLeft) >= 0f)
                    {
                        float dist = Mathf.Sqrt(distSq);
                        Color32 zeroCol = new Color32(state.LastColor.r, state.LastColor.g, state.LastColor.b, 0);
                        _instance.PushQuad(state.LastLeft, state.LastRight, endLeft, endRight, state.LastSide, side,
                            state.VCoord, state.VCoord + dist * UVTileScale, state.LastColor, zeroCol,
                            state.LastTime, Time.time, lifetime, expandRate);
                    }
                }
            }

            state.Reset();
        }

        void PushQuad(Vector3 pLeft, Vector3 pRight, Vector3 cLeft, Vector3 cRight,
                      Vector3 prevSideDir, Vector3 sideDir, float vStart, float vEnd,
                      Color32 pColor, Color32 cColor, float prevTime, float currTime, float lifetime, float expandRate)
        {
            int seg = _head;
            int v = seg * 4;

            _baseVertices[v + 0] = pLeft;
            _baseVertices[v + 1] = pRight;
            _baseVertices[v + 2] = cLeft;
            _baseVertices[v + 3] = cRight;

            _baseWaterY[v + 0] = pLeft.y;
            _baseWaterY[v + 1] = pRight.y;
            _baseWaterY[v + 2] = cLeft.y;
            _baseWaterY[v + 3] = cRight.y;

            float waveNow = WaterSurface.Now;
            _vertices[v + 0] = LiftOnWave(pLeft, pLeft.y, waveNow);
            _vertices[v + 1] = LiftOnWave(pRight, pRight.y, waveNow);
            _vertices[v + 2] = LiftOnWave(cLeft, cLeft.y, waveNow);
            _vertices[v + 3] = LiftOnWave(cRight, cRight.y, waveNow);

            _prevSideDir[seg] = prevSideDir;
            _segSideDir[seg] = sideDir;

            _uvs[v + 0] = new Vector2(0f, vStart);
            _uvs[v + 1] = new Vector2(1f, vStart);
            _uvs[v + 2] = new Vector2(0f, vEnd);
            _uvs[v + 3] = new Vector2(1f, vEnd);

            _colors[v + 0] = pColor;
            _colors[v + 1] = pColor;
            _colors[v + 2] = cColor;
            _colors[v + 3] = cColor;

            _baseAlpha[v + 0] = pColor.a;
            _baseAlpha[v + 1] = pColor.a;
            _baseAlpha[v + 2] = cColor.a;
            _baseAlpha[v + 3] = cColor.a;

            _spawnTimePrev[seg] = prevTime;
            _spawnTime[seg] = currTime;
            _lifetime[seg] = Mathf.Max(0.5f, lifetime);
            _expandRate[seg] = expandRate;
            if (!_segAlive[seg])
            {
                _segAlive[seg] = true;
                _aliveCount++;
            }

            _head = (_head + 1) % MaxSegments;
            if (_count < MaxSegments)
            {
                _count++;
                _trianglesDirty = true;
            }
        }

        static Vector3 LiftOnWave(Vector3 basePt, float baseY, float waveTime)
        {
            return new Vector3(basePt.x, baseY + WaterSurface.Height(basePt.x, basePt.z, waveTime) + SurfaceLift, basePt.z);
        }

        void LateUpdate()
        {
            if (LookSettings.Current == LookTier.Classic)
            {
                if (_count > 0) Clear();
                return;
            }

            var manager = RaceManager.Instance;
            object currentTrack = manager != null ? (object)manager.Track : null;
            if (currentTrack != null)
            {
                if (_lastTrackRef != null && !ReferenceEquals(currentTrack, _lastTrackRef))
                    Clear();
                _lastTrackRef = currentTrack;
            }

            if (_mesh == null || _count <= 0) return;

            if (_aliveCount <= 0)
            {
                if (_renderer != null && _renderer.enabled)
                    _renderer.enabled = false;
                return;
            }

            float now = Time.time;
            float waveTime = WaterSurface.Now;
            int remainingAlive = 0;

            for (int s = 0; s < _count; s++)
            {
                if (!_segAlive[s]) continue;

                int v = s * 4;
                float ageCurr = Mathf.Max(0f, now - _spawnTime[s]);
                float agePrev = Mathf.Max(0f, now - _spawnTimePrev[s]);
                float life = _lifetime[s];

                if (ageCurr >= life)
                {
                    _segAlive[s] = false;
                    _colors[v + 0].a = 0;
                    _colors[v + 1].a = 0;
                    _colors[v + 2].a = 0;
                    _colors[v + 3].a = 0;
                    continue;
                }

                remainingAlive++;
                float tPrev = Mathf.Clamp01(agePrev / life);
                float tCurr = Mathf.Clamp01(ageCurr / life);
                float fadePrev = (1f - tPrev) * (1f - tPrev);
                float fadeCurr = (1f - tCurr) * (1f - tCurr);

                _colors[v + 0].a = (byte)(_baseAlpha[v + 0] * fadePrev);
                _colors[v + 1].a = (byte)(_baseAlpha[v + 1] * fadePrev);
                _colors[v + 2].a = (byte)(_baseAlpha[v + 2] * fadeCurr);
                _colors[v + 3].a = (byte)(_baseAlpha[v + 3] * fadeCurr);

                float expRate = _expandRate[s];
                Vector3 v0 = _baseVertices[v + 0];
                Vector3 v1 = _baseVertices[v + 1];
                Vector3 v2 = _baseVertices[v + 2];
                Vector3 v3 = _baseVertices[v + 3];

                if (expRate > 0.001f)
                {
                    Vector3 offPrev = _prevSideDir[s] * (expRate * agePrev);
                    Vector3 offCurr = _segSideDir[s] * (expRate * ageCurr);
                    v0 -= offPrev;
                    v1 += offPrev;
                    v2 -= offCurr;
                    v3 += offCurr;
                }

                // Ride the live 3D waves so fading wakes never clip under crests or float over troughs.
                _vertices[v + 0] = LiftOnWave(v0, _baseWaterY[v + 0], waveTime);
                _vertices[v + 1] = LiftOnWave(v1, _baseWaterY[v + 1], waveTime);
                _vertices[v + 2] = LiftOnWave(v2, _baseWaterY[v + 2], waveTime);
                _vertices[v + 3] = LiftOnWave(v3, _baseWaterY[v + 3], waveTime);
            }

            _aliveCount = remainingAlive;

            _mesh.SetVertices(_vertices);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            if (_trianglesDirty)
            {
                _mesh.SetTriangles(_triangles, 0, _count * 6, 0, false);
                _trianglesDirty = false;
            }

            if (_renderer != null)
                _renderer.enabled = _aliveCount > 0;
        }
    }
}
