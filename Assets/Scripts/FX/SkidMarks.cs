using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CartoonRacer
{
    /// <summary>
    /// Per-wheel ribbon continuity state stored by value inside <see cref="WheelFX"/> (zero heap allocations).
    /// </summary>
    public struct SkidStripState
    {
        public bool Active;
        public bool HasStarted;
        public int Generation;
        public int SegmentCount;
        public int FadeOutRemaining;
        public Color32 FadeOutColor;
        public Vector3 LastPos;
        public Vector3 LastNormal;
        public Vector3 LastLeft;
        public Vector3 LastRight;
        public Color32 LastColor;
        public float VCoord;

        public void Reset()
        {
            Active = false;
            HasStarted = false;
            SegmentCount = 0;
            FadeOutRemaining = 0;
            VCoord = 0f;
        }
    }

    /// <summary>
    /// One shared pooled ribbon mesh per world for all tyre marks (2,048-segment ring buffer,
    /// single draw call, zero per-frame allocations). Marks are lifted 2 cm along the ground normal,
    /// fade in smoothly at their start, and clear automatically on race restart, track change,
    /// scene load, or switching to Classic mode.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class SkidMarks : MonoBehaviour
    {
        public const int MaxSegments = 2048;
        const float SurfaceLift = 0.035f;
        const float MinSegmentLength = 0.25f;
        const float MaxSegmentLength = 4.50f;
        const float EndTaperMinLength = 0.05f;
        const float UVTileScale = 0.50f;
        const int FadeInSegments = 3;
        const int FadeOutSegments = 3;
        const int TailFadeSegments = 16;

        static SkidMarks _instance;
        static int _generation = 1;
        static int _activeCarCount;
        static bool _sceneHookRegistered;

        Mesh _mesh;
        MeshRenderer _renderer;

        Vector3[] _vertices;
        Vector3[] _normals;
        Vector2[] _uvs;
        Color32[] _colors;
        byte[] _baseAlpha;
        int[] _triangles;
        // One degenerate triangle stands in for an empty mark buffer: a zero-length dynamic
        // index buffer makes D3D12 crash while the player shuts down after a level change.
        static readonly int[] EmptyTriangles = new int[3];

        int _head;
        int _count;
        bool _dirty;
        bool _trianglesDirty;
        object _lastTrackRef;

        public static int Generation { get { return _generation; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _generation = 1;
            _activeCarCount = 0;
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

        /// <summary>Tracks live cars with WheelFX so tearing down a race clears the ribbon buffer.</summary>
        public static void RegisterCar()
        {
            EnsureSceneHook();
            _activeCarCount++;
        }

        public static void UnregisterCar()
        {
            _activeCarCount = Mathf.Max(0, _activeCarCount - 1);
            if (_activeCarCount == 0)
                Clear();
        }

        /// <summary>Clears all active tyre marks without allocating or creating GameObjects.</summary>
        public static void Clear()
        {
            if (FXShutdown.Quitting) return;
            _generation++;
            if (_instance != null)
                _instance.ClearInternal();
        }

        /// <summary>Makes the mesh and the picture while the race loads, not at the first skid.</summary>
        internal static void Prepare() => EnsureInstance();

        static SkidMarks EnsureInstance()
        {
            EnsureSceneHook();
            if (_instance != null) return _instance;

            var go = new GameObject("CR_SkidMarks");
            _instance = go.AddComponent<SkidMarks>();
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

        /// <summary>Destroys the ribbon mesh while the graphics device is still alive.</summary>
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
            _normals = new Vector3[vertCount];
            _uvs = new Vector2[vertCount];
            _colors = new Color32[vertCount];
            _baseAlpha = new byte[vertCount];
            _triangles = new int[idxCount];

            for (int s = 0; s < MaxSegments; s++)
            {
                int v = s * 4;
                int t = s * 6;
                _normals[v + 0] = Vector3.up;
                _normals[v + 1] = Vector3.up;
                _normals[v + 2] = Vector3.up;
                _normals[v + 3] = Vector3.up;

                // Upward-facing clockwise winding when viewed from +normal:
                // v0 = prevLeft, v1 = prevRight, v2 = currLeft, v3 = currRight.
                _triangles[t + 0] = v + 0;
                _triangles[t + 1] = v + 2;
                _triangles[t + 2] = v + 1;
                _triangles[t + 3] = v + 1;
                _triangles[t + 4] = v + 2;
                _triangles[t + 5] = v + 3;
            }

            _mesh = new Mesh { name = "CR_SkidMarks_Mesh" };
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
            _renderer.sharedMaterial = MatFactory.SkidMark(FXTextures.SkidMark);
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
            _dirty = false;
            _trianglesDirty = false;
            if (_mesh != null)
                _mesh.SetTriangles(EmptyTriangles, 0, false);
            if (_renderer != null)
                _renderer.enabled = false;
        }

        /// <summary>Appends a wheel contact sample to the shared continuous ribbon mesh.</summary>
        public static void AddSample(ref SkidStripState state, Vector3 contactPos, Vector3 normal,
                                     float halfWidth, Color32 color)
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

            Vector3 safeNormal = normal.sqrMagnitude > 0.01f ? normal.normalized : Vector3.up;
            Vector3 lifted = contactPos + safeNormal * SurfaceLift;

            if (!state.Active)
            {
                state.Active = true;
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.FadeOutRemaining = 0;
                state.LastPos = lifted;
                state.LastNormal = safeNormal;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                return;
            }

            // If we were partway through a fade-out and the wheel slides again, resume seamlessly.
            state.FadeOutRemaining = 0;

            Vector3 delta = lifted - state.LastPos;
            float distSq = delta.sqrMagnitude;
            if (distSq < MinSegmentLength * MinSegmentLength)
                return;

            // Break the strip cleanly on teleports, respawns or big air gaps.
            if (distSq > MaxSegmentLength * MaxSegmentLength)
            {
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.FadeOutRemaining = 0;
                state.LastPos = lifted;
                state.LastNormal = safeNormal;
                state.LastColor = new Color32(color.r, color.g, color.b, 0);
                state.VCoord = 0f;
                return;
            }

            Vector3 tangent = Vector3.ProjectOnPlane(delta, safeNormal);
            if (tangent.sqrMagnitude < 1e-5f) return;
            tangent.Normalize();

            Vector3 side = Vector3.Cross(safeNormal, tangent);
            if (side.sqrMagnitude < 1e-5f) return;
            side.Normalize();

            float dist = Mathf.Sqrt(distSq);
            Vector3 currLeft = lifted - side * halfWidth;
            Vector3 currRight = lifted + side * halfWidth;

            // Avoid twisted bowtie quads if wheel travel suddenly reversed direction.
            if (state.HasStarted && Vector3.Dot(currRight - currLeft, state.LastRight - state.LastLeft) < 0f)
            {
                state.HasStarted = false;
                state.SegmentCount = 0;
                state.LastPos = lifted;
                state.LastNormal = safeNormal;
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
            Vector3 prevNormal;
            Color32 prevColor;

            if (!state.HasStarted)
            {
                prevLeft = state.LastPos - side * halfWidth;
                prevRight = state.LastPos + side * halfWidth;
                prevNormal = state.LastNormal;
                // First vertices of every mark have zero alpha so marks fade smoothly in over several segments.
                prevColor = new Color32(color.r, color.g, color.b, 0);
                state.HasStarted = true;
            }
            else
            {
                prevLeft = state.LastLeft;
                prevRight = state.LastRight;
                prevNormal = state.LastNormal;
                prevColor = state.LastColor;
            }

            float nextV = state.VCoord + dist * UVTileScale;
            SkidMarks mgr = EnsureInstance();
            mgr.PushQuad(prevLeft, prevRight, currLeft, currRight,
                         prevNormal, safeNormal, state.VCoord, nextV, prevColor, currColor);

            state.SegmentCount = nextSeg;
            state.LastPos = lifted;
            state.LastNormal = safeNormal;
            state.LastLeft = currLeft;
            state.LastRight = currRight;
            state.LastColor = currColor;
            state.VCoord = nextV;
        }

        /// <summary>
        /// Smoothly fades a wheel's active ribbon to zero opacity over several connected segments
        /// while rolling, or terminates immediately when stopped or airborne.
        /// </summary>
        public static void EndStrip(ref SkidStripState state, bool grounded, Vector3 contactPos,
                                    Vector3 normal, float halfWidth, bool immediate = false)
        {
            if (!state.Active) return;

            if (!state.HasStarted || !grounded || state.Generation != _generation
                || LookSettings.Current == LookTier.Classic || !Application.isPlaying
                || _instance == null || state.LastColor.a <= 2)
            {
                state.Reset();
                return;
            }

            Vector3 safeNormal = normal.sqrMagnitude > 0.01f ? normal.normalized : Vector3.up;
            Vector3 lifted = contactPos + safeNormal * SurfaceLift;
            Vector3 delta = lifted - state.LastPos;
            float distSq = delta.sqrMagnitude;

            if (distSq > MaxSegmentLength * MaxSegmentLength)
            {
                state.Reset();
                return;
            }

            if (immediate)
            {
                if (distSq >= EndTaperMinLength * EndTaperMinLength)
                {
                    Vector3 immTangent = Vector3.ProjectOnPlane(delta, safeNormal);
                    if (immTangent.sqrMagnitude >= 1e-5f)
                    {
                        immTangent.Normalize();
                        Vector3 immSide = Vector3.Cross(safeNormal, immTangent);
                        if (immSide.sqrMagnitude >= 1e-5f)
                        {
                            immSide.Normalize();
                            Vector3 immLeft = lifted - immSide * halfWidth;
                            Vector3 immRight = lifted + immSide * halfWidth;
                            if (Vector3.Dot(immRight - immLeft, state.LastRight - state.LastLeft) >= 0f)
                            {
                                float immDist = Mathf.Sqrt(distSq);
                                Color32 immFade = new Color32(state.LastColor.r, state.LastColor.g, state.LastColor.b, 0);
                                _instance.PushQuad(state.LastLeft, state.LastRight, immLeft, immRight,
                                                   state.LastNormal, safeNormal,
                                                   state.VCoord, state.VCoord + immDist * UVTileScale,
                                                   state.LastColor, immFade);
                            }
                        }
                    }
                }
                state.Reset();
                return;
            }

            if (state.FadeOutRemaining <= 0)
            {
                state.FadeOutRemaining = FadeOutSegments;
                state.FadeOutColor = state.LastColor;
            }

            // Keep the ribbon open until the wheel rolls far enough to emit the next fade-out segment.
            if (distSq < MinSegmentLength * MinSegmentLength)
                return;

            Vector3 tangent = Vector3.ProjectOnPlane(delta, safeNormal);
            if (tangent.sqrMagnitude < 1e-5f)
            {
                state.Reset();
                return;
            }
            tangent.Normalize();

            Vector3 side = Vector3.Cross(safeNormal, tangent);
            if (side.sqrMagnitude < 1e-5f)
            {
                state.Reset();
                return;
            }
            side.Normalize();

            Vector3 currLeft = lifted - side * halfWidth;
            Vector3 currRight = lifted + side * halfWidth;
            if (Vector3.Dot(currRight - currLeft, state.LastRight - state.LastLeft) < 0f)
            {
                state.Reset();
                return;
            }

            state.FadeOutRemaining--;
            float frac = state.FadeOutRemaining / (float)FadeOutSegments;
            byte nextAlpha = (byte)Mathf.RoundToInt(state.FadeOutColor.a * frac);
            Color32 fadeColor = new Color32(state.FadeOutColor.r, state.FadeOutColor.g, state.FadeOutColor.b, nextAlpha);

            float dist = Mathf.Sqrt(distSq);
            float nextV = state.VCoord + dist * UVTileScale;
            _instance.PushQuad(state.LastLeft, state.LastRight, currLeft, currRight,
                               state.LastNormal, safeNormal, state.VCoord, nextV,
                               state.LastColor, fadeColor);

            state.LastPos = lifted;
            state.LastNormal = safeNormal;
            state.LastLeft = currLeft;
            state.LastRight = currRight;
            state.LastColor = fadeColor;
            state.VCoord = nextV;

            if (state.FadeOutRemaining <= 0 || nextAlpha == 0)
                state.Reset();
        }

        void PushQuad(Vector3 pLeft, Vector3 pRight, Vector3 cLeft, Vector3 cRight,
                      Vector3 pNormal, Vector3 cNormal, float vStart, float vEnd,
                      Color32 pColor, Color32 cColor)
        {
            int v = _head * 4;

            _vertices[v + 0] = pLeft;
            _vertices[v + 1] = pRight;
            _vertices[v + 2] = cLeft;
            _vertices[v + 3] = cRight;

            _normals[v + 0] = pNormal;
            _normals[v + 1] = pNormal;
            _normals[v + 2] = cNormal;
            _normals[v + 3] = cNormal;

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

            _head = (_head + 1) % MaxSegments;
            if (_count < MaxSegments)
            {
                _count++;
                _trianglesDirty = true;
            }
            else
            {
                // Smoothly dissolve the oldest segments ahead of the write head so marks never pop.
                for (int k = 0; k < TailFadeSegments; k++)
                {
                    int seg = (_head + k) % MaxSegments;
                    int sv = seg * 4;
                    float f0 = k / (float)TailFadeSegments;
                    float f1 = (k + 1) / (float)TailFadeSegments;

                    _colors[sv + 0].a = (byte)(_baseAlpha[sv + 0] * f0);
                    _colors[sv + 1].a = (byte)(_baseAlpha[sv + 1] * f0);
                    _colors[sv + 2].a = (byte)(_baseAlpha[sv + 2] * f1);
                    _colors[sv + 3].a = (byte)(_baseAlpha[sv + 3] * f1);
                }
            }

            _dirty = true;
        }

        void LateUpdate()
        {
            if (LookSettings.Current == LookTier.Classic)
            {
                if (_count > 0) Clear();
                return;
            }

            // Detect race restart / track rebuild via RaceManager.Track reference change.
            var manager = RaceManager.Instance;
            object currentTrack = manager != null ? (object)manager.Track : null;
            if (currentTrack != null)
            {
                if (_lastTrackRef != null && !ReferenceEquals(currentTrack, _lastTrackRef))
                    Clear();
                _lastTrackRef = currentTrack;
            }

            if (!_dirty || _mesh == null) return;

            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            if (_trianglesDirty)
            {
                if (_count > 0) _mesh.SetTriangles(_triangles, 0, _count * 6, 0, false);
                else _mesh.SetTriangles(EmptyTriangles, 0, false);
                _trianglesDirty = false;
            }

            if (_renderer != null && !_renderer.enabled && _count > 0)
                _renderer.enabled = true;

            _dirty = false;
        }
    }
}
