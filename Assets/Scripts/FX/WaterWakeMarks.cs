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
        internal sbyte ArmSign;
        internal float LastSpeed;
        internal float LastDriftRate;

        public void Reset()
        {
            Active = false;
            HasStarted = false;
            SegmentCount = 0;
            LastTime = 0f;
            VCoord = 0f;
            ArmSign = 0;
            LastSpeed = 0f;
            LastDriftRate = 0f;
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
        static Texture2D _realWakeFoamTex;
        static Texture2D _realChocoWakeTex;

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
        sbyte[] _segKind;
        Vector4[] _segNoise; // where the foam breaks up: patch and break noise at the older end (xy) and the newer end (zw)
        float[] _segSpeedPrev;
        float[] _segSpeed;
        float[] _segDriftPrev;
        float[] _segDrift;
        bool[] _segAlive;
        int[] _triangles;

        static int _lastSideFrame = -1;
        static Vector3 _lastSidePos;

        static readonly int[] EmptyTriangles = new int[3];

        int _head;
        int _count;
        int _aliveCount;
        bool _trianglesDirty;
        object _lastTrackRef;
        bool _appearanceSynced;
        bool _realWakeActive;
        bool _chocoWakeActive;
        float _stormWakeFactor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _generation = 1;
            _activeWaterCarCount = 0;
            _realWakeFoamTex = null;
            _realChocoWakeTex = null;
            _lastSideFrame = -1;
            _lastSidePos = Vector3.zero;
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
            if (owner.Visual != null) hullScale *= 1f - 0.45f * owner.Visual.FoilRise01;   // wings leave little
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

        /// <summary>Makes the mesh and the foam picture while the race loads, not at the first wake.</summary>
        internal static void Prepare(BuiltTrack track) => EnsureInstance().SyncWakeAppearance(track);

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
            if (_instance != null && _instance._mesh != null)
            {
                Object.DestroyImmediate(_instance._mesh);
                _instance._mesh = null;
            }
            if (_realWakeFoamTex != null)
            {
                Object.DestroyImmediate(_realWakeFoamTex);
                _realWakeFoamTex = null;
            }
            if (_realChocoWakeTex != null)
            {
                Object.DestroyImmediate(_realChocoWakeTex);
                _realChocoWakeTex = null;
            }
        }

        // ---- Procedural real-look wake textures (broken lacy sea foam & silky chocolate swirls) ----

        static float WakeHash2(int ix, int iy, int seed)
        {
            int n = ix * 374761393 + iy * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / 2147483647f;
        }

        static float WakeNoiseTileV(float u, float v, float freqU, int periodV, int seed)
        {
            float x = u * freqU;
            float y = v * periodV;
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            int iy0 = ((iy % periodV) + periodV) % periodV;
            int iy1 = (iy0 + 1) % periodV;

            float a = WakeHash2(ix, iy0, seed);
            float b = WakeHash2(ix + 1, iy0, seed);
            float c = WakeHash2(ix, iy1, seed);
            float d = WakeHash2(ix + 1, iy1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        static Texture2D GetRealWakeFoamTex()
        {
            if (_realWakeFoamTex != null) return _realWakeFoamTex;

            // 2-column seamless atlas (256x512):
            //   Left  half (u 0.00..0.50): churned white-green central prop-wash strip with torn noisy edges.
            //   Right half (u 0.50..1.00): thin 19-deg Kelvin foam arm breaking up into lacy organic patches.
            const int w = 256;
            const int halfW = 128;
            const int h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "CR_RealWakeFoam",
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    bool isArmHalf = x >= halfW;
                    float uLocal = isArmHalf
                        ? (x - halfW) / (float)(halfW - 1)
                        : x / (float)(halfW - 1);

                    // Strictly transparent outer margin on both halves so quad borders and corners are invisible.
                    float edgeDist = Mathf.Abs(uLocal - 0.5f) * 2f;
                    float hardGuard = 1f - SceneryNoise.SmoothStep(isArmHalf ? 0.72f : 0.80f, isArmHalf ? 0.92f : 0.95f, edgeDist);
                    if (hardGuard <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(230, 244, 240, 0);
                        continue;
                    }

                    if (!isArmHalf)
                    {
                        // ---- Left half: churned white-green central strip behind the hull with torn noisy edges ----
                        float nLow  = WakeNoiseTileV(uLocal, v, 4.5f, 8, 17);
                        float nMid  = WakeNoiseTileV(uLocal, v, 10.5f, 18, 43);
                        float nFine = WakeNoiseTileV(uLocal, v, 24.0f, 44, 89);

                        // Jagged torn margin driven by multi-scale noise (zero straight borders).
                        float tearWarp = (nLow - 0.5f) * 0.52f + (nMid - 0.5f) * 0.24f;
                        float bodyMask = 1f - SceneryNoise.SmoothStep(0.18f, 0.86f, edgeDist + tearWarp);

                        // Turbulent eddies, lacy foam webs and open dark-water pockets inside the churn.
                        float web = 1f - Mathf.Abs(nMid * 2f - 1f);
                        web = web * web;
                        float pockets = SceneryNoise.SmoothStep(0.24f, 0.70f, nLow * 0.56f + nFine * 0.44f);
                        float propWash = Mathf.Exp(-edgeDist * edgeDist * 2.3f) * 0.54f;
                        float foamLace = SceneryNoise.SmoothStep(0.30f, 0.82f, web * 0.62f + nFine * 0.46f);
                        float beads = SceneryNoise.SmoothStep(0.76f, 0.96f, nFine) * bodyMask * 0.34f;

                        float alpha = hardGuard * bodyMask * Mathf.Clamp01(
                            propWash * Mathf.Lerp(0.30f, 1.0f, pockets)
                            + foamLace * 0.74f * Mathf.Lerp(0.15f, 1.0f, pockets)
                            + beads);
                        alpha = SceneryNoise.SmoothStep(0.06f, 0.84f, alpha) * 0.88f;

                        // Aerated white-green turbulent wash tint transitioning to bright white foam crests.
                        float foamWhiteness = SceneryNoise.SmoothStep(0.22f, 0.78f, foamLace * 0.75f + beads);
                        float r = Mathf.Lerp(0.74f, 0.97f, foamWhiteness);
                        float g = Mathf.Lerp(0.90f, 0.99f, foamWhiteness);
                        float b = Mathf.Lerp(0.85f, 0.97f, foamWhiteness);
                        pixels[y * w + x] = new Color32(
                            (byte)Mathf.RoundToInt(r * 255f),
                            (byte)Mathf.RoundToInt(g * 255f),
                            (byte)Mathf.RoundToInt(b * 255f),
                            (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                    else
                    {
                        // ---- Right half: thin undulating 19-deg foam arm broken into frothy patches ----
                        float nDrift = WakeNoiseTileV(0.5f, v, 1.0f, 6, 211);
                        float nPatch = WakeNoiseTileV(uLocal, v, 3.0f, 10, 257);
                        float nMed   = WakeNoiseTileV(uLocal, v, 11.0f, 22, 307);
                        float nFine  = WakeNoiseTileV(uLocal, v, 26.0f, 48, 353);

                        // Organic sinusoidal meander along V breaks ruler-straight ray feel.
                        float armCenter = 0.50f + (nDrift - 0.5f) * 0.24f + (nMed - 0.5f) * 0.08f;
                        float dArm = Mathf.Abs(uLocal - armCenter) * 2f;
                        float armProfile = 1f - SceneryNoise.SmoothStep(0.06f, 0.54f, dArm + (nFine - 0.5f) * 0.26f);

                        // Break along length into disconnected lacy patches with genuine transparent water gaps.
                        float patchBreak = SceneryNoise.SmoothStep(0.30f, 0.72f, nPatch * 0.68f + nMed * 0.32f);
                        float web = 1f - Mathf.Abs(nMed * 2f - 1f);
                        float lace = SceneryNoise.SmoothStep(0.28f, 0.80f, web * 0.56f + nFine * 0.50f);

                        float alpha = hardGuard * armProfile * patchBreak * Mathf.Lerp(0.24f, 1.0f, lace);
                        alpha = SceneryNoise.SmoothStep(0.08f, 0.78f, alpha) * 0.86f;

                        float crest = SceneryNoise.SmoothStep(0.20f, 0.80f, lace);
                        float r = Mathf.Lerp(0.84f, 0.99f, crest);
                        float g = Mathf.Lerp(0.93f, 1.00f, crest);
                        float b = Mathf.Lerp(0.91f, 0.99f, crest);
                        pixels[y * w + x] = new Color32(
                            (byte)Mathf.RoundToInt(r * 255f),
                            (byte)Mathf.RoundToInt(g * 255f),
                            (byte)Mathf.RoundToInt(b * 255f),
                            (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            _realWakeFoamTex = tex;
            return _realWakeFoamTex;
        }

        static Texture2D GetRealChocoWakeTex()
        {
            if (_realChocoWakeTex != null) return _realChocoWakeTex;

            // Matching 2-column layout for Choco Rapids: glossy marbled caramel-cream central swirl + thin cream arms.
            const int w = 256;
            const int halfW = 128;
            const int h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "CR_RealChocoWake",
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    bool isArmHalf = x >= halfW;
                    float uLocal = isArmHalf
                        ? (x - halfW) / (float)(halfW - 1)
                        : x / (float)(halfW - 1);

                    float edgeDist = Mathf.Abs(uLocal - 0.5f) * 2f;
                    float hardGuard = 1f - SceneryNoise.SmoothStep(isArmHalf ? 0.68f : 0.76f, isArmHalf ? 0.92f : 0.94f, edgeDist);
                    if (hardGuard <= 0.001f)
                    {
                        pixels[y * w + x] = new Color32(190, 152, 110, 0);
                        continue;
                    }

                    float warp = (WakeNoiseTileV(uLocal, v, 3.5f, 8, 101) - 0.5f) * 0.34f;
                    float uW = Mathf.Clamp01(uLocal + warp);
                    float swirl = 0.5f + 0.5f * Mathf.Sin((uW * 4.8f + v * 2.0f) * Mathf.PI * 2f
                        + WakeNoiseTileV(uW, v, 5f, 10, 137) * 3.1f);
                    float fold = SceneryNoise.SmoothStep(0.28f, 0.82f, swirl);

                    float profile = isArmHalf
                        ? (1f - SceneryNoise.SmoothStep(0.08f, 0.58f, Mathf.Abs(uLocal - 0.5f + warp * 0.45f) * 2f))
                        : (1f - SceneryNoise.SmoothStep(0.18f, 0.88f, edgeDist + warp * 0.65f));
                    float patchBreak = isArmHalf
                        ? SceneryNoise.SmoothStep(0.26f, 0.70f, WakeNoiseTileV(uLocal, v, 3f, 8, 191))
                        : 1f;

                    float alpha = hardGuard * profile * patchBreak * Mathf.Lerp(0.26f, 0.88f, fold);
                    alpha = SceneryNoise.SmoothStep(0.06f, 0.82f, alpha) * 0.82f;

                    float r = Mathf.Lerp(0.72f, 0.98f, fold);
                    float g = Mathf.Lerp(0.56f, 0.90f, fold);
                    float b = Mathf.Lerp(0.40f, 0.74f, fold);
                    pixels[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt(r * 255f),
                        (byte)Mathf.RoundToInt(g * 255f),
                        (byte)Mathf.RoundToInt(b * 255f),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            _realChocoWakeTex = tex;
            return _realChocoWakeTex;
        }

        void SyncWakeAppearance(BuiltTrack currentTrack)
        {
            if (_renderer == null) return;

            bool real = RealLook.Active;
            TrackDefinition def = currentTrack != null ? currentTrack.Definition : null;
            bool choco = real && def != null && def.Name == "Choco Rapids";
            float storm = 0f;
            if (real && !choco)
            {
                if (Weather.Kind == WeatherKind.Storm)
                    storm = Mathf.Clamp01(Weather.Intensity);
                else if (def != null && def.Name == "Thunder Bay")
                    storm = 0.55f;
            }

            if (_appearanceSynced && real == _realWakeActive && choco == _chocoWakeActive)
            {
                _stormWakeFactor = storm;
                return;
            }

            _appearanceSynced = true;
            _realWakeActive = real;
            _chocoWakeActive = choco;
            _stormWakeFactor = storm;

            if (!real)
                _renderer.sharedMaterial = MatFactory.SkidMark(FXTextures.WakeFoam);
            else if (choco)
                _renderer.sharedMaterial = MatFactory.SkidMark(GetRealChocoWakeTex());
            else
                _renderer.sharedMaterial = MatFactory.SkidMark(GetRealWakeFoamTex());
        }

        Color32 StyleWakeColor(Color32 raw)
        {
            if (!_realWakeActive) return raw;

            if (_chocoWakeActive)
            {
                // Thick marbled cream swirl over molten dark chocolate.
                return new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Lerp(raw.r, 218f, 0.78f)),
                    (byte)Mathf.RoundToInt(Mathf.Lerp(raw.g, 182f, 0.78f)),
                    (byte)Mathf.RoundToInt(Mathf.Lerp(raw.b, 138f, 0.78f)),
                    (byte)Mathf.RoundToInt(raw.a * 0.86f));
            }

            // Sea foam adopts ambient storm dimming so wakes look physically lit in Thunder Bay.
            float dim = Mathf.Lerp(0.98f, 0.76f, _stormWakeFactor);
            float coolR = Mathf.Lerp(1.00f, 0.92f, _stormWakeFactor);
            float coolG = Mathf.Lerp(1.00f, 0.96f, _stormWakeFactor);
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(raw.r * dim * coolR), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(raw.g * dim * coolG), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(raw.b * dim), 0, 255),
                raw.a);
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
            _segKind = new sbyte[MaxSegments];
            _segNoise = new Vector4[MaxSegments];
            _segSpeedPrev = new float[MaxSegments];
            _segSpeed = new float[MaxSegments];
            _segDriftPrev = new float[MaxSegments];
            _segDrift = new float[MaxSegments];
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
            _appearanceSynced = false;
            var initMgr = RaceManager.Instance;
            SyncWakeAppearance(initMgr != null ? initMgr.Track : null);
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

            bool realMode = RealLook.Active;
            float effHalfW = halfWidth;
            if (realMode)
            {
                if (!state.HasStarted)
                {
                    bool isCenter = expandRate < halfWidth * 0.75f;
                    state.ArmSign = isCenter ? (sbyte)0 : InferSideArmSign(basePos, side);
                }
                effHalfW = state.ArmSign == 0 ? halfWidth * 1.48f : halfWidth * 1.65f;
            }

            Vector3 currLeft = basePos - side * effHalfW;
            Vector3 currRight = basePos + side * effHalfW;

            if (state.HasStarted && Vector3.Dot(currRight - currLeft, state.LastRight - state.LastLeft) < 0f)
            {
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = basePos;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                state.ArmSign = 0;
                state.LastSpeed = 0f;
                state.LastDriftRate = 0f;
                return;
            }

            int nextSeg = state.SegmentCount + 1;
            int rampSegs = realMode ? 4 : FadeInSegments;
            float fadeIn = nextSeg >= rampSegs ? 1f : (nextSeg / (float)rampSegs);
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
                prevLeft = state.LastPos - side * effHalfW;
                prevRight = state.LastPos + side * effHalfW;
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

            float dtSeg = Mathf.Max(0.016f, nowTime - prevTime);
            float rawSpeed = Mathf.Clamp(dist / dtSeg, 4f, 45f);
            float currSpeed = state.LastSpeed > 0.01f ? Mathf.Lerp(state.LastSpeed, rawSpeed, 0.35f) : rawSpeed;
            float prevSpeed = state.LastSpeed > 0.01f ? state.LastSpeed : currSpeed;

            // Two thin Kelvin foam arms fan outward at ~19 deg (tan(19 deg) ~= 0.3443).
            float currDrift = (realMode && state.ArmSign != 0)
                ? state.ArmSign * Mathf.Clamp(currSpeed * 0.3443f, 2.2f, 9.2f)
                : 0f;
            float prevDrift = (realMode && state.ArmSign != 0 && Mathf.Abs(state.LastDriftRate) > 0.001f)
                ? state.LastDriftRate
                : currDrift;

            float nextV = state.VCoord + dist * (realMode ? UVTileScale * 0.72f : UVTileScale);
            WaterWakeMarks mgr = EnsureInstance();
            mgr.PushQuad(prevLeft, prevRight, currLeft, currRight, prevSide, side,
                         state.VCoord, nextV, prevColor, currColor, prevTime, nowTime, lifetime, expandRate,
                         realMode ? state.ArmSign : (sbyte)0, prevSpeed, currSpeed, prevDrift, currDrift);

            state.SegmentCount = nextSeg;
            state.LastPos = basePos;
            state.LastSide = side;
            state.LastLeft = currLeft;
            state.LastRight = currRight;
            state.LastColor = currColor;
            state.LastTime = nowTime;
            state.VCoord = nextV;
            state.LastSpeed = currSpeed;
            state.LastDriftRate = currDrift;
        }

        static sbyte InferSideArmSign(Vector3 samplePos, Vector3 sideDir)
        {
            // First check live physics trails which record exact hull center stern positions per boat.
            float bestSq = 49f; // 7 m max search
            sbyte inferred = 0;
            for (int i = 0; i < _wakeTrails.Length; i++)
            {
                RacerWakeTrail tr = _wakeTrails[i];
                if (tr.Owner == null || tr.Count <= 0) continue;
                float dx = samplePos.x - tr.LastX;
                float dz = samplePos.z - tr.LastZ;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    float lat = dx * sideDir.x + dz * sideDir.z;
                    inferred = lat >= 0f ? (sbyte)1 : (sbyte)-1;
                }
            }
            if (inferred != 0) return inferred;

            // Fallback on very first frame before physics trail records: WheelFX submits port then starboard.
            int frame = Time.frameCount;
            if (_lastSideFrame == frame)
            {
                Vector3 d = samplePos - _lastSidePos;
                if (d.sqrMagnitude < 20f)
                {
                    float lat = d.x * sideDir.x + d.z * sideDir.z;
                    return lat >= 0f ? (sbyte)1 : (sbyte)-1;
                }
            }
            _lastSideFrame = frame;
            _lastSidePos = samplePos;
            return -1;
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
                    bool realMode = RealLook.Active;
                    float effHalfW = realMode
                        ? (state.ArmSign == 0 ? halfWidth * 1.48f : halfWidth * 1.65f)
                        : halfWidth;
                    Vector3 endLeft = basePos - side * effHalfW;
                    Vector3 endRight = basePos + side * effHalfW;
                    if (Vector3.Dot(endRight - endLeft, state.LastRight - state.LastLeft) >= 0f)
                    {
                        float dist = Mathf.Sqrt(distSq);
                        Color32 zeroCol = new Color32(state.LastColor.r, state.LastColor.g, state.LastColor.b, 0);
                        float vStep = dist * (realMode ? UVTileScale * 0.72f : UVTileScale);
                        _instance.PushQuad(state.LastLeft, state.LastRight, endLeft, endRight, state.LastSide, side,
                            state.VCoord, state.VCoord + vStep, state.LastColor, zeroCol,
                            state.LastTime, Time.time, lifetime, expandRate,
                            realMode ? state.ArmSign : (sbyte)0, state.LastSpeed, state.LastSpeed,
                            state.LastDriftRate, state.LastDriftRate);
                    }
                }
            }

            state.Reset();
        }

        void PushQuad(Vector3 pLeft, Vector3 pRight, Vector3 cLeft, Vector3 cRight,
                      Vector3 prevSideDir, Vector3 sideDir, float vStart, float vEnd,
                      Color32 pColor, Color32 cColor, float prevTime, float currTime, float lifetime, float expandRate,
                      sbyte segKind = 0, float prevSpeed = 16f, float currSpeed = 16f,
                      float prevDrift = 0f, float currDrift = 0f)
        {
            var pushMgr = RaceManager.Instance;
            BuiltTrack pushTrack = pushMgr != null ? pushMgr.Track : null;
            if (!_appearanceSynced || RealLook.Active != _realWakeActive || !ReferenceEquals(pushTrack, _lastTrackRef))
                SyncWakeAppearance(pushTrack);

            pColor = StyleWakeColor(pColor);
            cColor = StyleWakeColor(cColor);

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

            float uMin = 0f;
            float uMax = 1f;
            if (_realWakeActive)
            {
                if (segKind == 0)
                {
                    uMin = 0.015f;
                    uMax = 0.485f;
                }
                else
                {
                    uMin = 0.515f;
                    uMax = 0.985f;
                }
            }
            _uvs[v + 0] = new Vector2(uMin, vStart);
            _uvs[v + 1] = new Vector2(uMax, vStart);
            _uvs[v + 2] = new Vector2(uMin, vEnd);
            _uvs[v + 3] = new Vector2(uMax, vEnd);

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
            _segKind[seg] = segKind;
            if (_realWakeActive)
                _segNoise[seg] = new Vector4(PatchNoise(vStart, segKind), BreakNoise(vStart, segKind),
                                             PatchNoise(vEnd, segKind), BreakNoise(vEnd, segKind));
            _segSpeedPrev[seg] = prevSpeed;
            _segSpeed[seg] = currSpeed;
            _segDriftPrev[seg] = prevDrift;
            _segDrift[seg] = currDrift;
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

        static float PatchNoise(float vCoord, sbyte kind) => SceneryNoise.Value2D(vCoord * 0.85f, kind * 13.7f + 4.1f, 73);

        static float BreakNoise(float vCoord, sbyte kind) => SceneryNoise.Value2D(vCoord * 2.10f, kind * 29.3f + 9.7f, 131);

        /// <summary>How much of the foam is left; it only ever gets less with age.</summary>
        static float EvalRealWakeFade(float nPatch, float nBreak, float age, float life, float speed, sbyte kind)
        {
            float tLife = Mathf.Clamp01(age / life);
            float travel = Mathf.Max(speed, 8f) * age;

            if (kind == 0)
            {
                // Churned central prop-wash fades smoothly over 25 to 40 m with ragged uneven dissolution.
                float fadeDist = Mathf.Lerp(26f, 39f, nPatch);
                float tDist = Mathf.Clamp01(travel / fadeDist);
                float t = Mathf.Max(tLife, tDist);
                float baseFade = (1f - t) * (1f - t);
                float tailBreak = SceneryNoise.SmoothStep(t * 0.85f - 0.18f, t * 0.85f + 0.18f, nBreak * 0.65f + nPatch * 0.35f);
                return Mathf.Clamp01(baseFade * Mathf.Lerp(1f, tailBreak, SceneryNoise.SmoothStep(0.28f, 0.78f, t)));
            }
            else
            {
                // Two 19-deg foam arms break up into floating patches as they spread outward.
                float fadeDist = Mathf.Lerp(24f, 38f, nPatch);
                float tDist = Mathf.Clamp01(travel / fadeDist);
                float t = Mathf.Max(tLife, tDist);
                float baseFade = Mathf.Pow(1f - t, 1.65f);
                float patchMask = SceneryNoise.SmoothStep(t * 0.90f - 0.10f, t * 0.90f + 0.22f, nBreak * 0.60f + nPatch * 0.40f);
                return Mathf.Clamp01(baseFade * Mathf.Lerp(1f, patchMask, SceneryNoise.SmoothStep(0.12f, 0.64f, t)));
            }
        }

        static float EvalArmDrift(float driftRate, float age)
        {
            float raw = driftRate * age;
            float absRaw = Mathf.Abs(raw);
            if (absRaw < 0.001f) return 0f;
            const float maxDrift = 11.5f;
            float damped = maxDrift * (1f - Mathf.Exp(-absRaw / maxDrift));
            return raw >= 0f ? damped : -damped;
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
            BuiltTrack currentTrack = manager != null ? manager.Track : null;
            if (currentTrack != null)
            {
                if (_lastTrackRef != null && !ReferenceEquals(currentTrack, _lastTrackRef))
                    Clear();
                _lastTrackRef = currentTrack;
            }
            SyncWakeAppearance(currentTrack);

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

                float fadePrev;
                float fadeCurr;
                if (_realWakeActive)
                {
                    sbyte kind = _segKind[s];
                    Vector4 noise = _segNoise[s];
                    fadePrev = EvalRealWakeFade(noise.x, noise.y, agePrev, life, _segSpeedPrev[s], kind);
                    fadeCurr = EvalRealWakeFade(noise.z, noise.w, ageCurr, life, _segSpeed[s], kind);
                }
                else
                {
                    float tPrev = Mathf.Clamp01(agePrev / life);
                    float tCurr = Mathf.Clamp01(ageCurr / life);
                    fadePrev = (1f - tPrev) * (1f - tPrev);
                    fadeCurr = (1f - tCurr) * (1f - tCurr);
                }

                _colors[v + 0].a = (byte)(_baseAlpha[v + 0] * fadePrev);
                _colors[v + 1].a = (byte)(_baseAlpha[v + 1] * fadePrev);
                _colors[v + 2].a = (byte)(_baseAlpha[v + 2] * fadeCurr);
                _colors[v + 3].a = (byte)(_baseAlpha[v + 3] * fadeCurr);

                // Foam that can no longer be seen never comes back: no need to carry it on the waves any longer.
                if ((_colors[v + 0].a | _colors[v + 1].a | _colors[v + 2].a | _colors[v + 3].a) == 0)
                {
                    _segAlive[s] = false;
                    continue;
                }
                remainingAlive++;

                float expRate = _expandRate[s];
                Vector3 v0 = _baseVertices[v + 0];
                Vector3 v1 = _baseVertices[v + 1];
                Vector3 v2 = _baseVertices[v + 2];
                Vector3 v3 = _baseVertices[v + 3];

                if (_realWakeActive)
                {
                    sbyte kind = _segKind[s];
                    float realExp = kind == 0 ? expRate * 0.62f : expRate * 0.42f;
                    Vector3 offPrev = _prevSideDir[s] * (realExp * agePrev);
                    Vector3 offCurr = _segSideDir[s] * (realExp * ageCurr);
                    if (kind != 0)
                    {
                        Vector3 driftPrev = _prevSideDir[s] * EvalArmDrift(_segDriftPrev[s], agePrev);
                        Vector3 driftCurr = _segSideDir[s] * EvalArmDrift(_segDrift[s], ageCurr);
                        v0 += driftPrev - offPrev;
                        v1 += driftPrev + offPrev;
                        v2 += driftCurr - offCurr;
                        v3 += driftCurr + offCurr;
                    }
                    else
                    {
                        v0 -= offPrev;
                        v1 += offPrev;
                        v2 -= offCurr;
                        v3 += offCurr;
                    }
                }
                else if (expRate > 0.001f)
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
