using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CartoonRacer
{
    /// <summary>
    /// Joins the many light pieces of a finished world (tufts, bushes, trees, stones, posts, lamps) into bigger ones, square by
    /// square. A phone then has some dozens of things to draw instead of many hundreds, and the picture stays the same.
    /// The long walls, rails and mountain rings go the other way: they are cut into the same squares, so that only the part in
    /// front of the camera is drawn and only the part near it throws a shadow.
    /// Heavy pieces, see-through ones and everything with a script or detail steps stay on their own in Unity's static batches.
    /// </summary>
    public static class SceneryChunks
    {
        /// <summary>Tools that need every piece on its own can switch the joining off.</summary>
        public static bool Off;

        /// <summary>What the last world was made of, for the graphics check.</summary>
        public static int LastPieces { get; private set; }
        public static int LastJoined { get; private set; }
        public static int LastChunks { get; private set; }

        const float Square = 48f;        // metres; pieces that cast no shadow
        const float ShadowSquare = 32f;  // casters in smaller squares: a whole square goes into the shadow map
        const float OuterSquare = 96f;   // the land behind, where no shadow is ever seen
        const float OuterSquareLight = 144f;
        // Large terrain and dense decoration batches can straddle both sides of the
        // camera. Cull smaller cells on phones while retaining the original triangles.
        static bool TightCells => _light && Application.isMobilePlatform;
#if UNITY_ANDROID && !UNITY_EDITOR
        // Denser cells are expensive on a tile GPU when only a thin strip is visible.
        // Bound their footprint without changing a mesh, shadow flag or draw distance.
        const float DenseOuterCell = 56f;
        static float HorizonCell => TightCells ? 112f : FarSquare;
#else
        const float DenseOuterCell = 72f;
        static float HorizonCell => TightCells ? 160f : FarSquare;
#endif
        const float SmallDetail = 1.7f;  // metres from the middle; tufts, flowers and pebbles that weak phones drop far away
        const float FarSquare = 260f;    // the mountain ring and other things as wide as the world
        const float NearRoad = 80f;      // the shadows end 70 m from the camera at most
        const float SmallPiece = 14f;    // metres across
        const float BigPiece = 60f;      // bigger ones are better sorted and hidden one by one
        const int SmallPoints = 2600;    // a piece with more points gains nothing from being joined
        const int BigPoints = 1300;
        const int ChunkPoints = 30000;   // still small enough to be left out when it is behind the camera
        const float LongPiece = 110f;    // metres; from here on it is worth cutting
        const float WorldPiece = 900f;
        const int LongCorners = 6000;    // corners of triangles

        static readonly List<GameObject> Waiting = new List<GameObject>();
        static readonly List<MeshRenderer> Renderers = new List<MeshRenderer>();
        static readonly List<Component> Parts = new List<Component>();
        static readonly List<Material> Mats = new List<Material>();
        static readonly List<VertexAttributeDescriptor> Layout = new List<VertexAttributeDescriptor>();
        static readonly Dictionary<Mesh, int> Layouts = new Dictionary<Mesh, int>();
        static readonly Dictionary<Key, Chunk> Open = new Dictionary<Key, Chunk>();
        static readonly List<Chunk> Chunks = new List<Chunk>();
        static readonly List<GameObject> Rest = new List<GameObject>();
        static readonly HashSet<Renderer> Steps = new HashSet<Renderer>();
        static readonly List<Mesh> Cuts = new List<Mesh>();
        static readonly List<Vector3> Points = new List<Vector3>();
        static readonly List<int> Corners = new List<int>();
        static readonly List<int> Where = new List<int>();
        static readonly Dictionary<long, int> Squares = new Dictionary<long, int>();
        static readonly List<Vector3> Road = new List<Vector3>();
        static bool _light, _detail; // a world for Low or Medium; a group of small things without shadow
        /// <summary>True while a world is being built.</summary>
        public static bool Collecting { get; private set; }

        struct Key : IEquatable<Key>
        {
            public Material Mat;
            public int X, Z, Flags, Layout;

            public bool Equals(Key o)
            {
                return X == o.X && Z == o.Z && Flags == o.Flags && Layout == o.Layout && ReferenceEquals(Mat, o.Mat);
            }

            public override bool Equals(object o) { return o is Key && Equals((Key)o); }

            public override int GetHashCode()
            {
                unchecked { return ((((Mat.GetHashCode() * 397) ^ X) * 397 ^ Z) * 397 ^ Flags) * 397 ^ Layout; }
            }
        }

        sealed class Chunk
        {
            public Material Mat;
            public ShadowCastingMode Cast;
            public bool Receive;
            public int Layer, Points;
            public string Name;
            public readonly List<Matrix4x4> Places = new List<Matrix4x4>();
            public readonly List<Mesh> Meshes = new List<Mesh>();
            public readonly List<int> Subs = new List<int>(); // which part of the mesh: wood or leaves
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Off = Collecting = false;
            Waiting.Clear();
        }

        /// <summary>From here on the groups of the new world wait for <see cref="Finish"/>.</summary>
        public static void Begin(List<Vector3> road)
        {
            Waiting.Clear();
            Road.Clear();
            if (road != null) Road.AddRange(road);
            LastPieces = LastJoined = LastChunks = 0;
            Collecting = !Off;
        }

        /// <summary>A finished group of still scenery. Outside a world being built it is batched at once.</summary>
        public static void Add(GameObject root)
        {
            if (root == null) return;
            if (Collecting) Waiting.Add(root);
            else StaticBatchingUtility.Combine(root);
        }

        /// <summary>One wide piece that is only worth cutting, not batching.</summary>
        public static void AddLong(GameObject piece)
        {
            if (piece != null && Collecting) Waiting.Add(piece);
        }

        /// <summary>The world is complete: joins what waited. Called last, because the water looks at the single pieces first.</summary>
        public static void Finish()
        {
            Collecting = false;
            for (int i = 0; i < Waiting.Count; i++)
                if (Waiting[i] != null) Join(Waiting[i]);
            Waiting.Clear();
            Layouts.Clear();
            RealGround.FreeCopies();
        }

        /// <summary>
        /// The box around the points of a piece. Unity's own box is that of the unturned mesh and grows when the piece is
        /// turned, which would put foam far out on the water around a turned island.
        /// </summary>
        public static Bounds BoxOfPoints(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>();
            Mesh mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null || mr.isPartOfStaticBatch || !mesh.isReadable || mesh.vertexCount == 0) return mr.bounds;
            Matrix4x4 place = mr.localToWorldMatrix;
            mesh.GetVertices(Points);
            var box = new Bounds(place.MultiplyPoint3x4(Points[0]), Vector3.zero);
            for (int i = 1; i < Points.Count; i++) box.Encapsulate(place.MultiplyPoint3x4(Points[i]));
            Points.Clear();
            return box;
        }

        static void Join(GameObject root)
        {
            foreach (LODGroup g in root.GetComponentsInChildren<LODGroup>(true))
                foreach (LOD step in g.GetLODs())
                    foreach (Renderer r in step.renderers)
                        if (r != null) Steps.Add(r);

            _light = LookSettings.Level <= GraphicsLevel.Medium;
            _detail = _light && root.name.EndsWith("_Detail", StringComparison.Ordinal);
            root.GetComponentsInChildren(false, Renderers);
            int joined = 0;
            for (int i = 0; i < Renderers.Count; i++)
            {
                MeshRenderer mr = Renderers[i];
                Mesh mesh;
                if (CanJoin(mr, out mesh))
                {
                    Vector3 size = mr.bounds.size;
                    float across = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                    bool cut = IsLong(mesh, across);
                    if (cut || IsLight(mesh, across))
                    {
                        for (int s = 0; s < mesh.subMeshCount; s++)
                        {
                            if (mesh.GetIndexCount(s) == 0) continue;
                            if (cut) Cut(mr, mesh, s, Mats[s], across);
                            else Put(mr, mesh, s, Mats[s], mr.bounds.center, mr.bounds.extents.magnitude, false);
                        }
                        Renderers[joined++] = mr;
                        continue;
                    }
                }
                Rest.Add(mr.gameObject);
            }
            LastPieces += Renderers.Count;
            LastJoined += joined;
            LastChunks += Chunks.Count;

            for (int i = 0; i < Chunks.Count; i++) Make(Chunks[i], root.transform);
            for (int i = 0; i < joined; i++) Remove(Renderers[i], root);
            for (int i = 0; i < Cuts.Count; i++) Drop(Cuts[i]);
            if (Rest.Count > 1) StaticBatchingUtility.Combine(Rest.ToArray(), root);

            Renderers.Clear();
            Cuts.Clear();
            Mats.Clear();
            Chunks.Clear();
            Open.Clear();
            Rest.Clear();
            Steps.Clear();
        }

        static bool CanJoin(MeshRenderer mr, out Mesh mesh)
        {
            mesh = null;
            if (!mr.enabled || mr.HasPropertyBlock() || Steps.Contains(mr)) return false;
            mr.GetSharedMaterials(Mats);
            for (int i = 0; i < Mats.Count; i++)
                if (Mats[i] == null || !OrderFree(Mats[i])) return false;

            mr.GetComponents(Parts);
            for (int i = 0; i < Parts.Count; i++)
            {
                Component c = Parts[i];
                if (c is Transform || c is MeshRenderer || c is Collider) continue;
                var mf = c as MeshFilter;
                if (mf == null) return false; // a script, a light, a particle system: leave it alone
                mesh = mf.sharedMesh;
            }
            if (mesh == null || !mesh.isReadable || mesh.vertexCount == 0 || mesh.subMeshCount != Mats.Count) return false;
            for (int s = 0; s < mesh.subMeshCount; s++)
                if (mesh.GetTopology(s) != MeshTopology.Triangles) return false;
            return mr.localToWorldMatrix.determinant > 0f; // a mirrored piece would turn inside out
        }

        static bool IsLight(Mesh mesh, float across)
        {
            return across <= BigPiece && mesh.vertexCount <= (across > SmallPiece ? BigPoints : SmallPoints);
        }

        static bool IsLong(Mesh mesh, float across)
        {
            return across > LongPiece && mesh.vertexBufferCount == 1 && mesh.GetIndexCount(0) >= LongCorners;
        }

        /// <summary>See-through things must be drawn from far to near, so only our own light glow may be joined.</summary>
        static bool OrderFree(Material mat)
        {
            return mat.renderQueue <= 2500 || (mat.shader != null && mat.shader.name == "CartoonRacer/NightGlow");
        }

        static bool IsNearRoad(Vector3 p, float size)
        {
            if (Road.Count == 0) return true;
            float reach = NearRoad + size;
            for (int i = 0; i < Road.Count; i++)
            {
                float x = p.x - Road[i].x, z = p.z - Road[i].z;
                if (x * x + z * z < reach * reach) return true;
            }
            return false;
        }

        static void Put(MeshRenderer mr, Mesh mesh, int sub, Material mat, Vector3 c, float size, bool worldWide)
        {
            ShadowCastingMode cast = mr.shadowCastingMode;
            float square = cast != ShadowCastingMode.Off ? ShadowSquare : Square;
            bool small = _detail && !worldWide && size < SmallDetail && cast == ShadowCastingMode.Off;
            if (worldWide) square = HorizonCell;
            else if (cast != ShadowCastingMode.ShadowsOnly && !IsNearRoad(c, size))
            {
                cast = ShadowCastingMode.Off;
                square = TightCells && (mesh.vertexCount >= 300 || small) ? DenseOuterCell : _light ? OuterSquareLight : OuterSquare;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            else if (TightCells && mesh.vertexCount >= 300)
            {
                // Keep cheap posts batched. Split heavy trees and buildings so that
                // objects outside the camera or shadow frustum can be skipped.
                square = cast == ShadowCastingMode.Off ? 32f : 20f;
            }
#endif
            int layer = small ? GraphicsQuality.SmallScenery : mr.gameObject.layer;
            var key = new Key
            {
                Mat = mat,
                X = Mathf.FloorToInt(c.x / square),
                Z = Mathf.FloorToInt(c.z / square),
                Flags = (int)cast | (mr.receiveShadows ? 8 : 0) | (layer << 4) | ((int)square << 10),
                Layout = LayoutOf(mesh)
            };
            int points = mesh.vertexCount;
            Chunk chunk;
            if (!Open.TryGetValue(key, out chunk) || chunk.Points + points > ChunkPoints)
            {
                chunk = new Chunk
                {
                    Mat = mat, Cast = cast, Receive = mr.receiveShadows, Layer = layer, Name = mr.name
                };
                Open[key] = chunk;
                Chunks.Add(chunk);
            }
            chunk.Places.Add(mr.localToWorldMatrix);
            chunk.Meshes.Add(mesh);
            chunk.Subs.Add(sub);
            chunk.Points += points;
        }

        /// <summary>Only pieces that store their points the same way go together.</summary>
        static int LayoutOf(Mesh mesh)
        {
            int code;
            if (Layouts.TryGetValue(mesh, out code)) return code;
            mesh.GetVertexAttributes(Layout);
            code = 17;
            for (int i = 0; i < Layout.Count; i++)
            {
                VertexAttributeDescriptor a = Layout[i];
                unchecked { code = code * 31 + ((int)a.attribute * 64 + (int)a.format) * 8 + a.dimension; }
            }
            Layouts.Add(mesh, code);
            return code;
        }

        /// <summary>One long piece becomes a small mesh for every square it runs through.</summary>
        static void Cut(MeshRenderer mr, Mesh mesh, int sub, Material mat, float across)
        {
            bool worldWide = across > WorldPiece;
            float square = worldWide ? HorizonCell : mr.shadowCastingMode != ShadowCastingMode.Off ? ShadowSquare : Square;
            Matrix4x4 place = mr.localToWorldMatrix;
            mesh.GetVertices(Points);
            mesh.GetTriangles(Corners, sub);
            Where.Clear();
            Squares.Clear();
            for (int i = 0; i < Corners.Count; i += 3)
            {
                Vector3 c = place.MultiplyPoint3x4((Points[Corners[i]] + Points[Corners[i + 1]] + Points[Corners[i + 2]]) / 3f);
                long key = ((long)Mathf.FloorToInt(c.x / square) << 32) ^ (uint)Mathf.FloorToInt(c.z / square);
                int n;
                if (!Squares.TryGetValue(key, out n))
                {
                    n = Squares.Count;
                    Squares.Add(key, n);
                }
                Where.Add(n);
            }

            // the triangles sorted by square, then every square takes the points it needs exactly as they are stored
            int count = Squares.Count;
            var start = new int[count + 1];
            for (int i = 0; i < Where.Count; i++) start[Where[i] + 1] += 3;
            for (int i = 0; i < count; i++) start[i + 1] += start[i];
            var next = new int[count];
            Array.Copy(start, next, count);
            var sorted = new int[Corners.Count];
            for (int i = 0; i < Where.Count; i++)
            {
                int at = next[Where[i]];
                next[Where[i]] = at + 3;
                sorted[at] = Corners[i * 3];
                sorted[at + 1] = Corners[i * 3 + 1];
                sorted[at + 2] = Corners[i * 3 + 2];
            }

            var layout = mesh.GetVertexAttributes();
            int words = mesh.GetVertexBufferStride(0) / 4;
            var newNumber = new int[mesh.vertexCount];
            var owner = new int[mesh.vertexCount];
            var used = new List<int>(4096);
            using (Mesh.MeshDataArray source = Mesh.AcquireReadOnlyMeshData(mesh))
            {
                NativeArray<uint> from = source[0].GetVertexData<uint>();
                for (int q = 0; q < count; q++)
                {
                    used.Clear();
                    int first = start[q], corners = start[q + 1] - first;
                    var tris = new int[corners];
                    Vector3 mid = Vector3.zero;
                    for (int i = 0; i < corners; i++)
                    {
                        int p = sorted[first + i];
                        if (owner[p] != q + 1)
                        {
                            owner[p] = q + 1;
                            newNumber[p] = used.Count;
                            used.Add(p);
                        }
                        tris[i] = newNumber[p];
                        mid += Points[p];
                    }

                    var to = new NativeArray<uint>(used.Count * words, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                    for (int i = 0; i < used.Count; i++)
                    {
                        int a = used[i] * words, b = i * words;
                        for (int w = 0; w < words; w++) to[b + w] = from[a + w];
                    }
                    var part = new Mesh { name = "SceneryCut", indexFormat = used.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    part.SetVertexBufferParams(used.Count, layout);
                    part.SetVertexBufferData(to, 0, 0, to.Length);
                    part.SetTriangles(tris, 0, false);
                    to.Dispose();
                    Cuts.Add(part);
                    Put(mr, part, 0, mat, place.MultiplyPoint3x4(mid / corners), square * 0.7f, worldWide);
                }
            }
        }

        static void Make(Chunk chunk, Transform root)
        {
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            var parts = new CombineInstance[chunk.Places.Count];
            for (int i = 0; i < parts.Length; i++)
                parts[i] = new CombineInstance
                {
                    mesh = chunk.Meshes[i], subMeshIndex = chunk.Subs[i], transform = toRoot * chunk.Places[i]
                };

            var mesh = new Mesh { name = "SceneryChunk", indexFormat = chunk.Points > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.CombineMeshes(parts, true, true, false);
            mesh.RecalculateBounds();
            if (TightCells && mesh.vertexCount >= 1024) mesh.OptimizeIndexBuffers();
            mesh.UploadMeshData(true);

            var go = new GameObject("Chunk_" + chunk.Name);
            go.layer = chunk.Layer;
            go.isStatic = true;
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = chunk.Mat;
            mr.shadowCastingMode = chunk.Cast;
            mr.receiveShadows = chunk.Receive;
        }

        /// <summary>The single piece is not drawn any more; its body for the race stays.</summary>
        static void Remove(MeshRenderer mr, GameObject root)
        {
            GameObject go = mr.gameObject;
            var filter = go.GetComponent<MeshFilter>();
            if (filter != null) filter.sharedMesh = null; // so that RealGround can free a shape made for this piece
            if (go != root && go.transform.childCount == 0 && go.GetComponent<Collider>() == null)
            {
                Drop(go);
                return;
            }
            mr.enabled = false;
            Drop(filter);
            Drop(mr);
        }

        static void Drop(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }
    }
}
