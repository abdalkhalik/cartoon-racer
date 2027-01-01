using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>One bind-pose hierarchy node inside a <see cref="CraftedAsset"/>.</summary>
    public struct CraftedNode
    {
        public string Name;
        public int Parent;      // -1 for root
        public Vector3 BindPos; // model space, no rotation
    }

    /// <summary>One named geometry section inside a <see cref="CraftedAsset"/>.</summary>
    public sealed class CraftedSection
    {
        public string Name;
        public int VertexCount;
        public Vector3[] Positions;
        public Vector3[] Normals;
        public Color32[] Colors;        // rgb = sRGB albedo, a = smoothness
        public Vector4[] Extra;         // x = metallic, y = paint mask, z = AO, w = glow (0..1)
        public Vector2[] Uv;            // null for version 1
        public byte[] Surf;             // vertexCount * 2 bytes (photoId, strength 0..255); null for version 1
        public bool Skinned;
        public BoneWeight[] BoneWeights;
        public int NodeIndex;           // valid when !Skinned (-1 if root/none)
        public bool Glass;
        public int[] Indices;
    }

    /// <summary>
    /// Binary loader and mesh builder for crafted assets stored under
    /// <c>Assets/Resources/Crafted/*.bytes</c> (CRFT v1/v2 format). Caches parsed assets and built
    /// Unity meshes across spawns; returns null until the corresponding .bytes asset exists.
    /// </summary>
    public sealed class CraftedAsset
    {
        const int Magic = 0x54465243; // 'CRFT' little-endian
        const int DeltaMagic = 0x44465243; // 'CRFD', same layout with per-section index deltas
        const int PlaneMagic = 0x50465243; // CRFP, selected float streams grouped by byte
        const int MinVersion = 1;
        const int MaxVersion = 2;
        const float Inv255 = 1f / 255f;

        static readonly Dictionary<string, CraftedAsset> AssetCache = new Dictionary<string, CraftedAsset>();
        static readonly HashSet<string> MissingPlayCache = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            AssetCache.Clear();
            MissingPlayCache.Clear();
        }

        public const bool RigidVerticesInModelSpace = true;

        public string Name { get; private set; }
        public int Version { get; private set; }
        public CraftedNode[] Nodes { get; private set; }
        public CraftedSection[] Sections { get; private set; }
        public Matrix4x4[] BindPoses { get; private set; }
        public bool StaticSectionsInModelSpace { get { return RigidVerticesInModelSpace; } }

        readonly Dictionary<string, int> _nodeByName = new Dictionary<string, int>();
        readonly Dictionary<string, CraftedSection> _sectionByName = new Dictionary<string, CraftedSection>();
        readonly Dictionary<string, Mesh> _combinedCache = new Dictionary<string, Mesh>();
        readonly Dictionary<CraftedSection, Mesh> _staticCache = new Dictionary<CraftedSection, Mesh>();
        readonly Dictionary<CraftedSection, Mesh> _staticOpaqueGlassCache = new Dictionary<CraftedSection, Mesh>();

        CraftedAsset(string name, int version, CraftedNode[] nodes, CraftedSection[] sections)
        {
            Name = name;
            Version = version;
            Nodes = nodes;
            Sections = sections;

            BindPoses = new Matrix4x4[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!string.IsNullOrEmpty(nodes[i].Name) && !_nodeByName.ContainsKey(nodes[i].Name))
                    _nodeByName[nodes[i].Name] = i;
                // Bind nodes sit at BindPos in model space with identity rotation and unit scale.
                BindPoses[i] = Matrix4x4.Translate(-nodes[i].BindPos);
            }

            for (int i = 0; i < sections.Length; i++)
            {
                var sec = sections[i];
                if (sec != null && !string.IsNullOrEmpty(sec.Name) && !_sectionByName.ContainsKey(sec.Name))
                    _sectionByName[sec.Name] = sec;
            }
        }

        /// <summary>
        /// Loads and caches <c>Resources/Crafted/{name}.bytes</c>. Returns null if the asset does
        /// not exist yet or fails validation.
        /// </summary>
        public static CraftedAsset Load(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            CraftedAsset cached;
            if (AssetCache.TryGetValue(name, out cached))
                return cached;

            if (Application.isPlaying && MissingPlayCache.Contains(name))
                return null;

            var textAsset = Resources.Load<TextAsset>("Crafted/" + name);
            if (textAsset == null)
            {
                if (Application.isPlaying) MissingPlayCache.Add(name);
                return null;
            }

            byte[] bytes = textAsset.bytes;
            Resources.UnloadAsset(textAsset);   // everything needed is in the copy; all files together are 60 MB
            CraftedAsset parsed = ParseBuffer(bytes, name, null, owned:true);
            if (parsed != null)
                AssetCache[name] = parsed;
            else if (Application.isPlaying)
                MissingPlayCache.Add(name);

            return parsed;
        }

        /// <summary>Parses a raw CRFT v1/v2 byte buffer into a <see cref="CraftedAsset"/>.</summary>
        public static CraftedAsset Parse(byte[] bytes, string name = "")
            => ParseBuffer(bytes, name, null);

#if UNITY_EDITOR
        // Reuse the reader's section boundaries. Never rewrite the raw model on disk.
        public static byte[] PackForImport(byte[] source, string name)
        {
            var packed = (byte[])source.Clone();
            var raw = ParseBuffer(source, name, (offset, indices, wide) =>
            {
                int previous = 0;
                foreach (int index in indices)
                {
                    int delta = unchecked(index - previous);
                    previous = index;
                    packed[offset++] = unchecked((byte)delta);
                    packed[offset++] = unchecked((byte)(delta >> 8));
                    if (!wide) continue;
                    packed[offset++] = unchecked((byte)(delta >> 16));
                    packed[offset++] = unchecked((byte)(delta >> 24));
                }
            }, encode:packed);
            if (raw == null || BitConverter.ToInt32(source, 0) != Magic)
                throw new System.IO.InvalidDataException("Expected CRFT source: " + name);
            packed[3] = (byte)'P';
            var check = (byte[])packed.Clone();
            var decoded = ParseBuffer(check, name, null, owned:true);
            if (decoded == null || decoded.Sections.Length != raw.Sections.Length)
                throw new System.IO.InvalidDataException("Invalid imported model: " + name);
            for (int s = 0; s < raw.Sections.Length; s++)
                if (!raw.Sections[s].Indices.AsSpan().SequenceEqual(decoded.Sections[s].Indices))
                    throw new System.IO.InvalidDataException("Index mismatch: " + name);
            // Undo the index filter separately. Check vertex attributes, skin and metadata byte for byte.
            check[3] = (byte)'T';
            ParseBuffer(source, name, (offset, indices, wide) =>
                Buffer.BlockCopy(source,offset,check,offset,indices.Length*(wide?4:2)));
            if (!source.AsSpan().SequenceEqual(check))
                throw new System.IO.InvalidDataException("Vertex mismatch: " + name);
            return packed;
        }
#endif

        static CraftedAsset ParseBuffer(byte[] bytes, string name, Action<int, int[], bool> onIndices, bool owned=false, byte[] encode=null)
        {
            if (bytes == null || bytes.Length < 16)
            {
                Debug.LogWarning("[CraftedAsset] Buffer too small for " + name);
                return null;
            }

            var cursor = new ByteCursor(bytes);

            int magic, version;
            if (!cursor.ReadInt32(out magic) || (magic != Magic && magic != DeltaMagic && magic != PlaneMagic))
            {
                Debug.LogWarning("[CraftedAsset] Bad CRFT magic in " + name);
                return null;
            }
            if (!cursor.ReadInt32(out version) || version < MinVersion || version > MaxVersion)
            {
                Debug.LogWarning("[CraftedAsset] Unsupported CRFT version " + version + " in " + name);
                return null;
            }

            if (magic == PlaneMagic && !owned) bytes = (byte[])bytes.Clone();
            if (magic == PlaneMagic) cursor = new ByteCursor(bytes) { Offset = cursor.Offset };
            int nodeCount;
            if (!cursor.ReadInt32(out nodeCount) || nodeCount < 0 || nodeCount > 4096)
            {
                Debug.LogWarning("[CraftedAsset] Invalid nodeCount in " + name);
                return null;
            }

            var nodes = new CraftedNode[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                string nodeName;
                int parent;
                Vector3 pos;
                if (!cursor.ReadAsciiString(out nodeName) || !cursor.ReadInt32(out parent) || !cursor.ReadVector3(out pos))
                {
                    Debug.LogWarning("[CraftedAsset] Truncated node " + i + " in " + name);
                    return null;
                }
                nodes[i] = new CraftedNode { Name = nodeName, Parent = parent, BindPos = pos };
            }

            int sectionCount;
            if (!cursor.ReadInt32(out sectionCount) || sectionCount < 0 || sectionCount > 1024)
            {
                Debug.LogWarning("[CraftedAsset] Invalid sectionCount in " + name);
                return null;
            }

            var sections = new CraftedSection[sectionCount];
            for (int s = 0; s < sectionCount; s++)
            {
                string secName;
                int vCount;
                if (!cursor.ReadAsciiString(out secName) || !cursor.ReadInt32(out vCount) || !ReadLayout(magic, version, cursor.Offset, ref vCount, bytes, encode))
                {
                    Debug.LogWarning("[CraftedAsset] Invalid section header " + s + " in " + name);
                    return null;
                }

                var positions = new Vector3[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    if (!cursor.ReadVector3(out positions[i]))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated positions in " + name + "/" + secName);
                        return null;
                    }
                }

                var normals = new Vector3[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    if (!cursor.ReadVector3(out normals[i]))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated normals in " + name + "/" + secName);
                        return null;
                    }
                }

                var colors = new Color32[vCount];
                if (!cursor.HasBytes(vCount * 4))
                {
                    Debug.LogWarning("[CraftedAsset] Truncated colors in " + name + "/" + secName);
                    return null;
                }
                for (int i = 0; i < vCount; i++)
                    colors[i] = cursor.ReadColor32Unchecked();

                var extra = new Vector4[vCount];
                if (!cursor.HasBytes(vCount * 4))
                {
                    Debug.LogWarning("[CraftedAsset] Truncated extra in " + name + "/" + secName);
                    return null;
                }
                for (int i = 0; i < vCount; i++)
                    extra[i] = cursor.ReadByte4NormalizedUnchecked();

                Vector2[] uvs = null;
                byte[] surf = null;
                if (version >= 2)
                {
                    if (!cursor.HasBytes(vCount * 8))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated uv in " + name + "/" + secName);
                        return null;
                    }
                    uvs = new Vector2[vCount];
                    for (int i = 0; i < vCount; i++)
                        uvs[i] = cursor.ReadVector2Unchecked();

                    if (!cursor.HasBytes(vCount * 2))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated surf in " + name + "/" + secName);
                        return null;
                    }
                    surf = new byte[vCount * 2];
                    if (vCount > 0)
                    {
                        Buffer.BlockCopy(bytes, cursor.Offset, surf, 0, vCount * 2);
                        cursor.Skip(vCount * 2);
                    }
                }

                byte skinnedByte;
                if (!cursor.ReadByte(out skinnedByte))
                {
                    Debug.LogWarning("[CraftedAsset] Truncated skinned flag in " + name + "/" + secName);
                    return null;
                }

                bool skinned = skinnedByte != 0;
                BoneWeight[] weights = null;
                int nodeIndex = -1;

                if (skinned)
                {
                    if (!cursor.HasBytes(vCount * 8))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated skinning data in " + name + "/" + secName);
                        return null;
                    }

                    int idxStart = cursor.Offset;
                    int wgtStart = idxStart + vCount * 4;
                    cursor.Skip(vCount * 8);

                    weights = new BoneWeight[vCount];
                    int maxBone = nodeCount > 0 ? nodeCount - 1 : 0;

                    for (int i = 0; i < vCount; i++)
                    {
                        int io = idxStart + i * 4;
                        int wo = wgtStart + i * 4;

                        int b0 = bytes[io];
                        int b1 = bytes[io + 1];
                        int b2 = bytes[io + 2];
                        int b3 = bytes[io + 3];
                        if (b0 > maxBone) b0 = maxBone;
                        if (b1 > maxBone) b1 = maxBone;
                        if (b2 > maxBone) b2 = maxBone;
                        if (b3 > maxBone) b3 = maxBone;

                        int w0 = bytes[wo];
                        int w1 = bytes[wo + 1];
                        int w2 = bytes[wo + 2];
                        int w3 = bytes[wo + 3];
                        int sum = w0 + w1 + w2 + w3;

                        BoneWeight bw = default(BoneWeight);
                        if (sum > 0)
                        {
                            float inv = 1f / sum;
                            bw.boneIndex0 = b0; bw.weight0 = w0 * inv;
                            bw.boneIndex1 = b1; bw.weight1 = w1 * inv;
                            bw.boneIndex2 = b2; bw.weight2 = w2 * inv;
                            bw.boneIndex3 = b3; bw.weight3 = w3 * inv;
                        }
                        else
                        {
                            bw.boneIndex0 = b0;
                            bw.weight0 = 1f;
                        }
                        weights[i] = bw;
                    }
                }
                else
                {
                    if (!cursor.ReadInt32(out nodeIndex))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated rigid node in " + name + "/" + secName);
                        return null;
                    }
                }

                byte glassByte;
                int indexCount;
                byte wideByte;
                if (!cursor.ReadByte(out glassByte) || !cursor.ReadInt32(out indexCount) ||
                    indexCount < 0 || indexCount > 6000000 || !cursor.ReadByte(out wideByte) ||
                    (wideByte != 0 && wideByte != 1))
                {
                    Debug.LogWarning("[CraftedAsset] Invalid index header in " + name + "/" + secName);
                    return null;
                }

                int indexOffset = cursor.Offset;
                var indices = new int[indexCount];
                if (wideByte != 0)
                {
                    if (!cursor.HasBytes(indexCount * 4))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated uint32 indices in " + name + "/" + secName);
                        return null;
                    }
                    uint previous = 0;
                    for (int i = 0; i < indexCount; i++)
                    {
                        uint value = cursor.ReadUInt32Unchecked();
                        if (magic != Magic) value = previous = unchecked(previous + value);
                        indices[i] = unchecked((int)value);
                    }
                }
                else
                {
                    if (!cursor.HasBytes(indexCount * 2))
                    {
                        Debug.LogWarning("[CraftedAsset] Truncated uint16 indices in " + name + "/" + secName);
                        return null;
                    }
                    int previous = 0;
                    for (int i = 0; i < indexCount; i++)
                    {
                        int value = cursor.ReadUInt16Unchecked();
                        if (magic != Magic) value = previous = (previous + value) & 0xffff;
                        indices[i] = value;
                    }
                }
                onIndices?.Invoke(indexOffset, indices, wideByte != 0);

                sections[s] = new CraftedSection
                {
                    Name = secName,
                    VertexCount = vCount,
                    Positions = positions,
                    Normals = normals,
                    Colors = colors,
                    Extra = extra,
                    Uv = uvs,
                    Surf = surf,
                    Skinned = skinned,
                    BoneWeights = weights,
                    NodeIndex = nodeIndex,
                    Glass = glassByte != 0,
                    Indices = indices
                };
            }

            return new CraftedAsset(name, version, nodes, sections);
        }

        /// <summary>Clears all cached parsed assets and built meshes.</summary>
        public static void ClearCache()
        {
            foreach (var asset in AssetCache.Values)
                if (asset != null) asset.ClearMeshCache();
            AssetCache.Clear();
            MissingPlayCache.Clear();
        }

        public void ClearMeshCache()
        {
            foreach (var m in _combinedCache.Values)
                if (m != null) Build.SafeDestroy(m);
            _combinedCache.Clear();

            foreach (var m in _staticCache.Values)
                if (m != null) Build.SafeDestroy(m);
            _staticCache.Clear();

            foreach (var m in _staticOpaqueGlassCache.Values)
                if (m != null) Build.SafeDestroy(m);
            _staticOpaqueGlassCache.Clear();
        }

        /// <summary>Returns the node index matching <paramref name="nodeName"/>, or -1 if absent.</summary>
        public int FindNode(string nodeName)
        {
            if (string.IsNullOrEmpty(nodeName)) return -1;
            int idx;
            return _nodeByName.TryGetValue(nodeName, out idx) ? idx : -1;
        }

        /// <summary>Returns the section matching <paramref name="sectionName"/>, or null if absent.</summary>
        public CraftedSection FindSection(string sectionName)
        {
            if (string.IsNullOrEmpty(sectionName)) return null;
            CraftedSection sec;
            return _sectionByName.TryGetValue(sectionName, out sec) ? sec : null;
        }

        public bool HasSection(string sectionName)
        {
            return !string.IsNullOrEmpty(sectionName) && _sectionByName.ContainsKey(sectionName);
        }

        /// <summary>
        /// Merges the requested skinned sections into one cached Mesh with at most two submeshes:
        /// submesh 0 = opaque, submesh 1 = glass (only added when at least one glass section is included).
        /// Uses 32-bit indices only when vertex count exceeds 65,535 and uploads non-readable.
        /// </summary>
        public Mesh BuildCombined(string[] sectionNames)
        {
            bool hasGlass;
            return BuildCombined(sectionNames, out hasGlass);
        }

        /// <summary>
        /// Same as <see cref="BuildCombined(string[])"/> and reports whether submesh 1 (glass) exists.
        /// </summary>
        public Mesh BuildCombined(string[] sectionNames, out bool hasGlass)
        {
            return BuildCombined(sectionNames, false, out hasGlass);
        }

        /// <summary>
        /// Builds and caches a combined skinned mesh for <paramref name="sectionNames"/>.
        /// When <paramref name="mergeGlassOpaque"/> is true (Light tier), glass sections are baked
        /// as dark glossy opaque geometry into submesh 0 so the rider renders with one material
        /// and zero transparent glass draw calls.
        /// </summary>
        public Mesh BuildCombined(string[] sectionNames, bool mergeGlassOpaque, out bool hasGlass)
        {
            hasGlass = false;
            if (sectionNames == null || sectionNames.Length == 0) return null;

            string cacheKey = BuildCacheKey(sectionNames);
            if (mergeGlassOpaque) cacheKey += "#OG";
            Mesh cached;
            if (_combinedCache.TryGetValue(cacheKey, out cached) && cached != null)
            {
                hasGlass = cached.subMeshCount > 1;
                return cached;
            }

            var chosen = new List<CraftedSection>(sectionNames.Length);
            int totalVerts = 0;
            int opaqueIdxCount = 0;
            int glassIdxCount = 0;
            bool hasSurfaceData = false;

            for (int i = 0; i < sectionNames.Length; i++)
            {
                CraftedSection sec = FindSection(sectionNames[i]);
                if (sec == null || sec.VertexCount == 0 || sec.Indices == null || sec.Indices.Length == 0)
                    continue;
                chosen.Add(sec);
                totalVerts += sec.VertexCount;
                if (SectionHasSurfaceData(sec)) hasSurfaceData = true;
                if (sec.Glass && !mergeGlassOpaque) glassIdxCount += sec.Indices.Length;
                else opaqueIdxCount += sec.Indices.Length;
            }

            if (totalVerts == 0 || (opaqueIdxCount == 0 && glassIdxCount == 0))
                return null;

            var positions = new Vector3[totalVerts];
            var normals = new Vector3[totalVerts];
            var colors = new Color32[totalVerts];
            var extras = new Vector4[totalVerts];
            Vector4[] uv1 = hasSurfaceData ? new Vector4[totalVerts] : null;
            var weights = new BoneWeight[totalVerts];
            var opaqueTris = new int[opaqueIdxCount];
            var glassTris = glassIdxCount > 0 ? new int[glassIdxCount] : null;

            int vOffset = 0;
            int oOffset = 0;
            int gOffset = 0;
            int maxBone = Nodes.Length > 0 ? Nodes.Length - 1 : 0;

            for (int s = 0; s < chosen.Count; s++)
            {
                CraftedSection sec = chosen[s];
                int vc = sec.VertexCount;

                // Rigid and skinned vertices are always stored in model space in CRFT files.
                Array.Copy(sec.Positions, 0, positions, vOffset, vc);
                Array.Copy(sec.Normals, 0, normals, vOffset, vc);
                if (sec.Glass && mergeGlassOpaque)
                {
                    BakeOpaqueGlassAttributes(sec, colors, extras, vOffset);
                }
                else
                {
                    Array.Copy(sec.Colors, 0, colors, vOffset, vc);
                    Array.Copy(sec.Extra, 0, extras, vOffset, vc);
                }

                if (uv1 != null)
                    WriteSectionSurfaceUV(sec, uv1, vOffset);

                if (sec.Skinned && sec.BoneWeights != null && sec.BoneWeights.Length == vc)
                {
                    Array.Copy(sec.BoneWeights, 0, weights, vOffset, vc);
                }
                else
                {
                    int rigidBone = Mathf.Clamp(sec.NodeIndex, 0, maxBone);
                    var rigidWeight = new BoneWeight { boneIndex0 = rigidBone, weight0 = 1f };
                    for (int v = 0; v < vc; v++)
                        weights[vOffset + v] = rigidWeight;
                }

                int[] srcIdx = sec.Indices;
                if (sec.Glass && !mergeGlassOpaque)
                {
                    for (int k = 0; k < srcIdx.Length; k++)
                        glassTris[gOffset++] = srcIdx[k] + vOffset;
                }
                else
                {
                    for (int k = 0; k < srcIdx.Length; k++)
                        opaqueTris[oOffset++] = srcIdx[k] + vOffset;
                }

                vOffset += vc;
            }

            var mesh = new Mesh();
            mesh.name = Name + "_Combined_" + cacheKey;
            mesh.indexFormat = totalVerts > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.colors32 = colors;
            mesh.SetUVs(0, extras);
            if (uv1 != null)
                mesh.SetUVs(1, uv1);
            mesh.boneWeights = weights;
            mesh.bindposes = BindPoses;

            hasGlass = glassTris != null && glassTris.Length > 0;
            mesh.subMeshCount = hasGlass ? 2 : 1;
            mesh.SetTriangles(opaqueTris, 0, false);
            if (hasGlass)
                mesh.SetTriangles(glassTris, 1, false);

            mesh.RecalculateBounds();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!hasGlass) OptimizeOpaqueIndices(mesh);
#endif
            mesh.UploadMeshData(true);

            _combinedCache[cacheKey] = mesh;
            return mesh;
        }

        /// <summary>
        /// Builds and caches a static mesh for a glass section with dark glossy opaque vertex
        /// attributes baked in (paintMask = 0) so Light tier renders glass on the machine's single
        /// opaque material with zero transparent sorting passes.
        /// </summary>
        public Mesh BuildStaticOpaqueGlass(CraftedSection section)
        {
            if (section == null || section.VertexCount == 0 || section.Indices == null || section.Indices.Length == 0)
                return null;

            Mesh cached;
            if (_staticOpaqueGlassCache.TryGetValue(section, out cached) && cached != null)
                return cached;

            Vector3[] verts = section.Positions;
            if (!section.Skinned && section.NodeIndex >= 0 && section.NodeIndex < Nodes.Length)
            {
                Vector3 nodeOffset = Nodes[section.NodeIndex].BindPos;
                if (nodeOffset.sqrMagnitude > 1e-8f)
                {
                    verts = new Vector3[section.VertexCount];
                    for (int i = 0; i < section.VertexCount; i++)
                        verts[i] = section.Positions[i] - nodeOffset;
                }
            }

            var colors = new Color32[section.VertexCount];
            var extras = new Vector4[section.VertexCount];
            BakeOpaqueGlassAttributes(section, colors, extras, 0);

            string key = section.Name ?? string.Empty;
            var mesh = new Mesh();
            mesh.name = Name + "_" + key + "_OpaqueGlass";
            mesh.indexFormat = section.VertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = section.Normals;
            mesh.colors32 = colors;
            mesh.SetUVs(0, extras);
            if (SectionHasSurfaceData(section))
            {
                var uv1 = new Vector4[section.VertexCount];
                WriteSectionSurfaceUV(section, uv1, 0);
                mesh.SetUVs(1, uv1);
            }
            mesh.subMeshCount = 1;
            mesh.SetTriangles(section.Indices, 0, false);
            mesh.RecalculateBounds();
#if UNITY_ANDROID && !UNITY_EDITOR
            OptimizeOpaqueIndices(mesh);
#endif
            mesh.UploadMeshData(true);

            _staticOpaqueGlassCache[section] = mesh;
            return mesh;
        }

        static void BakeOpaqueGlassAttributes(CraftedSection sec, Color32[] dstColors, Vector4[] dstExtras, int dstOffset)
        {
            int vc = sec.VertexCount;
            Color32[] srcCols = sec.Colors;
            Vector4[] srcExt = sec.Extra;
            for (int i = 0; i < vc; i++)
            {
                Color32 c = srcCols[i];
                // Dark cool-tinted glossy opaque glass; paintMask forced to 0 so body paint never tints it.
                byte r = (byte)Mathf.Clamp((c.r * 20) / 100, 12, 46);
                byte g = (byte)Mathf.Clamp((c.g * 28) / 100, 18, 62);
                byte b = (byte)Mathf.Clamp((c.b * 38) / 100, 26, 84);
                dstColors[dstOffset + i] = new Color32(r, g, b, 218);

                Vector4 e = srcExt[i];
                dstExtras[dstOffset + i] = new Vector4(0.28f, 0f, Mathf.Max(0.75f, e.z), e.w);
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Once per cached mesh. Keep every vertex and skin weight in place, but let
        // adjacent opaque triangles reuse recently transformed vertices. Transparent
        // sections must retain their original draw order.
        static void OptimizeOpaqueIndices(Mesh mesh)
        {
            if (mesh.vertexCount >= 512) mesh.OptimizeIndexBuffers();
        }
#endif

        /// <summary>Builds and caches a single-submesh static (unskinned) Mesh for the named section.</summary>
        public Mesh BuildStatic(string sectionName)
        {
            return BuildStatic(FindSection(sectionName));
        }

        /// <summary>Builds and caches a single-submesh static (unskinned) Mesh for <paramref name="section"/>.</summary>
        public Mesh BuildStatic(CraftedSection section)
        {
            if (section == null || section.VertexCount == 0 || section.Indices == null || section.Indices.Length == 0)
                return null;

            Mesh cached;
            if (_staticCache.TryGetValue(section, out cached) && cached != null)
                return cached;

            Vector3[] verts = section.Positions;
            if (!section.Skinned && section.NodeIndex >= 0 && section.NodeIndex < Nodes.Length)
            {
                Vector3 nodeOffset = Nodes[section.NodeIndex].BindPos;
                if (nodeOffset.sqrMagnitude > 1e-8f)
                {
                    verts = new Vector3[section.VertexCount];
                    for (int i = 0; i < section.VertexCount; i++)
                        verts[i] = section.Positions[i] - nodeOffset;
                }
            }

            string key = section.Name ?? string.Empty;
            var mesh = new Mesh();
            mesh.name = Name + "_" + key;
            mesh.indexFormat = section.VertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = section.Normals;
            mesh.colors32 = section.Colors;
            mesh.SetUVs(0, section.Extra);
            if (SectionHasSurfaceData(section))
            {
                var uv1 = new Vector4[section.VertexCount];
                WriteSectionSurfaceUV(section, uv1, 0);
                mesh.SetUVs(1, uv1);
            }
            mesh.subMeshCount = 1;
            mesh.SetTriangles(section.Indices, 0, false);
            mesh.RecalculateBounds();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!section.Glass) OptimizeOpaqueIndices(mesh);
#endif
            mesh.UploadMeshData(true);

            _staticCache[section] = mesh;
            return mesh;
        }

        static bool SectionHasSurfaceData(CraftedSection sec)
        {
            if (sec == null || sec.VertexCount <= 0) return false;
            return (sec.Uv != null && sec.Uv.Length >= sec.VertexCount)
                || (sec.Surf != null && sec.Surf.Length >= sec.VertexCount * 2);
        }

        internal static void WriteSectionSurfaceUV(CraftedSection sec, Vector4[] dst, int dstOffset)
        {
            int vc = sec.VertexCount;
            Vector2[] uv = sec.Uv != null && sec.Uv.Length >= vc ? sec.Uv : null;
            byte[] surf = sec.Surf != null && sec.Surf.Length >= vc * 2 ? sec.Surf : null;
            if (uv == null && surf == null) return;

            for (int i = 0; i < vc; i++)
            {
                float u = uv != null ? uv[i].x : 0f;
                float v = uv != null ? uv[i].y : 0f;
                float id = surf != null ? surf[i * 2] : 0f;
                float str = surf != null ? surf[i * 2 + 1] * Inv255 : 0f;
                dst[dstOffset + i] = new Vector4(u, v, id, str);
            }
        }

        static string BuildCacheKey(string[] sectionNames)
        {
            if (sectionNames.Length == 1) return sectionNames[0] ?? string.Empty;
            return string.Join("|", sectionNames);
        }

        // The low 21 bits store the count. Bits 21..26 specify independent reversible
        // transforms for position, normal and UV buffers. Leave short or noisy sections raw.
        static bool ReadLayout(int magic,int version,int start,ref int count,byte[] bytes,byte[] encode)
        {
            int flags = magic == PlaneMagic ? count >> 21 : 0;
            if (magic == PlaneMagic) count &= 0x1fffff;
            if (count < 0 || count > 2000000 || flags < 0 || flags >= (version==2?64:16)
                || (bytes.Length-start) < count*(version==2?42:32)) return false;
            if (encode == null && flags == 0) return true;
            for (int stream=0; stream<(version==2?3:2); stream++)
            {
                int width = stream==2?8:12;
                int at = start + count*(stream==2?32:stream*12);
                int shift = 2*stream;
#if UNITY_EDITOR
                if (encode != null)
                {
                    if (count>=200) flags |= BestLayout(bytes,encode,at,count,width)<<shift;
                    continue;
                }
#endif
                int mode = (flags>>shift)&3;
                if (mode == 0) continue;
                byte[] scratch = System.Buffers.ArrayPool<byte>.Shared.Rent(count*width);
                try
                {
                    Buffer.BlockCopy(bytes,at,scratch,0,count*width);
                    int n=0;
                    for (int col=0; col<width; col++)
                    {
                        byte prev=0;
                        for(int i=0,pos=at+col;i<count;i++,pos+=width)
                        {
                            byte b=scratch[n++];
                            bytes[pos]=prev=mode==1?b:mode==2?unchecked((byte)(prev+b)):(byte)(prev^b);
                        }
                    }
                }
                finally { System.Buffers.ArrayPool<byte>.Shared.Return(scratch); }
            }
            if (flags!=0)
            {
                byte[] target=encode??bytes;
                int header=encode!=null ? count | (flags<<21) : count;
                target[start-2]=(byte)(header>>16);
                target[start-1]=(byte)(header>>24);
            }
            return true;
        }

#if UNITY_EDITOR
        static int BestLayout(byte[] input,byte[] output,int at,int count,int width)
        {
            int size=count*width;
            using var temp = new System.IO.MemoryStream(size);
            int Cost(byte[] data,int start)
            {
                temp.SetLength(0);
                using (var zip=new System.IO.Compression.DeflateStream(temp,System.IO.Compression.CompressionLevel.Fastest,true))
                    zip.Write(data,start,size);
                return (int)temp.Length;
            }
            int best=Cost(input,at)-64, chosen=0;
            var copy=new byte[size];
            for(int mode=1;mode<=3;mode++)
            {
                int n=0;
                for (int col=0;col<width;col++)
                {
                    byte prev=0;
                    for(int i=0,pos=at+col;i<count;i++,pos+=width)
                    {
                        byte b=input[pos];
                        copy[n++]=mode==1?b:mode==2?unchecked((byte)(b-prev)):(byte)(b^prev);
                        prev=b;
                    }
                }
                int cost=Cost(copy,0);
                if (cost>=best) continue;
                best=cost;
                chosen=mode;
                Buffer.BlockCopy(copy,0,output,at,size);
            }
            return chosen;
        }
#endif

        struct ByteCursor
        {
            readonly byte[] _data;
            public int Offset;

            public ByteCursor(byte[] data)
            {
                _data = data;
                Offset = 0;
            }

            public bool HasBytes(int count)
            {
                return count >= 0 && Offset + count <= _data.Length;
            }

            public void Skip(int count)
            {
                Offset += count;
            }

            public bool ReadByte(out byte value)
            {
                if (Offset + 1 > _data.Length) { value = 0; return false; }
                value = _data[Offset++];
                return true;
            }

            public bool ReadInt32(out int value)
            {
                if (Offset + 4 > _data.Length) { value = 0; return false; }
                value = BitConverter.ToInt32(_data, Offset);
                Offset += 4;
                return true;
            }

            public bool ReadVector3(out Vector3 value)
            {
                if (Offset + 12 > _data.Length) { value = Vector3.zero; return false; }
                float x = BitConverter.ToSingle(_data, Offset);
                float y = BitConverter.ToSingle(_data, Offset + 4);
                float z = BitConverter.ToSingle(_data, Offset + 8);
                Offset += 12;
                value = new Vector3(x, y, z);
                return true;
            }

            public bool ReadAsciiString(out string value)
            {
                byte len;
                if (!ReadByte(out len) || Offset + len > _data.Length)
                {
                    value = null;
                    return false;
                }
                value = len == 0 ? string.Empty : Encoding.ASCII.GetString(_data, Offset, len);
                Offset += len;
                return true;
            }

            public Color32 ReadColor32Unchecked()
            {
                byte r = _data[Offset];
                byte g = _data[Offset + 1];
                byte b = _data[Offset + 2];
                byte a = _data[Offset + 3];
                Offset += 4;
                return new Color32(r, g, b, a);
            }

            public Vector4 ReadByte4NormalizedUnchecked()
            {
                float x = _data[Offset] * Inv255;
                float y = _data[Offset + 1] * Inv255;
                float z = _data[Offset + 2] * Inv255;
                float w = _data[Offset + 3] * Inv255;
                Offset += 4;
                return new Vector4(x, y, z, w);
            }

            public Vector2 ReadVector2Unchecked()
            {
                float x = BitConverter.ToSingle(_data, Offset);
                float y = BitConverter.ToSingle(_data, Offset + 4);
                Offset += 8;
                return new Vector2(x, y);
            }

            public ushort ReadUInt16Unchecked()
            {
                ushort v = BitConverter.ToUInt16(_data, Offset);
                Offset += 2;
                return v;
            }

            public uint ReadUInt32Unchecked()
            {
                uint v = BitConverter.ToUInt32(_data, Offset);
                Offset += 4;
                return v;
            }
        }
    }
}
