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
    /// One shared pooled ribbon mesh per water level for all boat and speedboat white foam wakes
    /// (2,400-segment ring buffer, single draw call, zero per-frame allocations). Reuses the
    /// <see cref="SkidMarks"/> ring-buffer approach and adds smooth time-based fading and gentle
    /// lateral wake expansion over a few seconds so wakes fan out and dissolve naturally behind boats.
    /// </summary>
    [DefaultExecutionOrder(52)]
    public class WaterWakeMarks : MonoBehaviour
    {
        public const int MaxSegments = 2400;
        const float SurfaceLift = 0.115f;     // sits cleanly above <= 0.08 m water waves without clipping
        const float MinSegmentLength = 0.35f;
        const float MaxSegmentLength = 6.50f;
        const float UVTileScale = 0.36f;
        const int FadeInSegments = 2;

        static WaterWakeMarks _instance;
        static int _generation = 1;
        static int _activeWaterCarCount;
        static bool _sceneHookRegistered;

        Mesh _mesh;
        MeshRenderer _renderer;

        Vector3[] _vertices;
        Vector3[] _baseVertices;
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
            if (_instance != null)
                _instance.ClearInternal();
        }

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

            Vector3 lifted = waterPos + Vector3.up * SurfaceLift;

            if (!state.Active)
            {
                state.Active = true;
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = lifted;
                state.LastSide = Vector3.right;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                return;
            }

            Vector3 delta = lifted - state.LastPos;
            float distSq = delta.sqrMagnitude;
            if (distSq < MinSegmentLength * MinSegmentLength)
                return;

            if (distSq > MaxSegmentLength * MaxSegmentLength)
            {
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = lifted;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                return;
            }

            Vector3 tangent = new Vector3(delta.x, 0f, delta.z);
            if (tangent.sqrMagnitude < 1e-5f) return;
            tangent.Normalize();

            Vector3 side = new Vector3(tangent.z, 0f, -tangent.x); // Cross(up, tangent)
            float dist = Mathf.Sqrt(distSq);
            Vector3 currLeft = lifted - side * halfWidth;
            Vector3 currRight = lifted + side * halfWidth;

            if (state.HasStarted && Vector3.Dot(currRight - currLeft, state.LastRight - state.LastLeft) < 0f)
            {
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = lifted;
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
            state.LastPos = lifted;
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

            Vector3 lifted = waterPos + Vector3.up * SurfaceLift;
            Vector3 delta = lifted - state.LastPos;
            float distSq = delta.sqrMagnitude;
            if (distSq >= 0.04f && distSq <= MaxSegmentLength * MaxSegmentLength)
            {
                Vector3 tang = new Vector3(delta.x, 0f, delta.z);
                if (tang.sqrMagnitude >= 1e-5f)
                {
                    tang.Normalize();
                    Vector3 side = new Vector3(tang.z, 0f, -tang.x);
                    Vector3 endLeft = lifted - side * halfWidth;
                    Vector3 endRight = lifted + side * halfWidth;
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

            _vertices[v + 0] = pLeft;
            _vertices[v + 1] = pRight;
            _vertices[v + 2] = cLeft;
            _vertices[v + 3] = cRight;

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
                if (expRate > 0.001f)
                {
                    Vector3 offPrev = _prevSideDir[s] * (expRate * agePrev);
                    Vector3 offCurr = _segSideDir[s] * (expRate * ageCurr);
                    _vertices[v + 0] = _baseVertices[v + 0] - offPrev;
                    _vertices[v + 1] = _baseVertices[v + 1] + offPrev;
                    _vertices[v + 2] = _baseVertices[v + 2] - offCurr;
                    _vertices[v + 3] = _baseVertices[v + 3] + offCurr;
                }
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
