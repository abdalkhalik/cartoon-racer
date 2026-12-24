using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Collects the still light of a night level (lamp pools on the ground, neon shine on walls and road edges,
    /// crystal and lava light on rock) into a few meshes drawn with <see cref="RealLook.LightPool"/>.
    /// Real look only: no Light components, no colliders, no random numbers.
    /// </summary>
    public sealed class LightPools
    {
        const float CellSize = 110f;

        sealed class Chunk
        {
            public readonly List<Vector3> Verts = new List<Vector3>(512);
            public readonly List<Color> Colors = new List<Color>(512);
            public readonly List<Vector2> Uvs = new List<Vector2>(512);
            public readonly List<int> Tris = new List<int>(1024);
        }

        readonly Dictionary<long, Chunk> _chunks = new Dictionary<long, Chunk>();

        Chunk At(Vector3 p)
        {
            int cx = Mathf.FloorToInt(p.x / CellSize);
            int cz = Mathf.FloorToInt(p.z / CellSize);
            long key = ((long)cx << 32) ^ (uint)cz;
            Chunk c;
            if (!_chunks.TryGetValue(key, out c))
            {
                c = new Chunk();
                _chunks[key] = c;
            }
            return c;
        }

        static Color Light(Color srgb, float strength)
        {
            Color l = QualitySettings.activeColorSpace == ColorSpace.Linear ? srgb.linear : srgb;
            return new Color(l.r * strength, l.g * strength, l.b * strength, 1f);
        }

        /// <summary>
        /// One length of a light band: brightest along <paramref name="a0"/>-<paramref name="a1"/>,
        /// fading to nothing at <paramref name="b0"/>-<paramref name="b1"/>.
        /// </summary>
        public void Band(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, Color colour, float strength0, float strength1)
        {
            Chunk c = At(a0);
            int i = c.Verts.Count;
            Color c0 = Light(colour, strength0);
            Color c1 = Light(colour, strength1);
            c.Verts.Add(a0); c.Colors.Add(c0); c.Uvs.Add(new Vector2(0f, 0f));
            c.Verts.Add(a1); c.Colors.Add(c1); c.Uvs.Add(new Vector2(0f, 0f));
            c.Verts.Add(b1); c.Colors.Add(c1); c.Uvs.Add(new Vector2(0f, 1f));
            c.Verts.Add(b0); c.Colors.Add(c0); c.Uvs.Add(new Vector2(0f, 1f));
            c.Tris.Add(i); c.Tris.Add(i + 1); c.Tris.Add(i + 2);
            c.Tris.Add(i); c.Tris.Add(i + 2); c.Tris.Add(i + 3);
        }

        /// <summary>A round or oval shine on a flat face (wall, sign board, rock side).</summary>
        public void Face(Vector3 centre, Vector3 right, Vector3 up, float halfW, float halfH, Color colour, float strength)
        {
            Chunk c = At(centre);
            int i = c.Verts.Count;
            Color col = Light(colour, strength);
            for (int k = 0; k < 4; k++)
            {
                float u = (k == 0 || k == 3) ? -1f : 1f;
                float v = k < 2 ? -1f : 1f;
                c.Verts.Add(centre + right * (u * halfW) + up * (v * halfH));
                c.Colors.Add(col);
                c.Uvs.Add(new Vector2(u, v));
            }
            c.Tris.Add(i); c.Tris.Add(i + 1); c.Tris.Add(i + 2);
            c.Tris.Add(i); c.Tris.Add(i + 2); c.Tris.Add(i + 3);
        }

        /// <summary>A round pool of light lying on the ground; <paramref name="height"/> gives the ground height.</summary>
        public void Ground(Vector3 centre, float radius, Color colour, float strength,
                           Func<float, float, float> height, float lift = 0.05f, int cells = 5)
        {
            if (radius < 0.1f || height == null) return;
            Chunk c = At(centre);
            int first = c.Verts.Count;
            Color col = Light(colour, strength);
            int side = Mathf.Clamp(cells, 1, 12) + 1;
            for (int z = 0; z < side; z++)
            {
                float v = z / (float)(side - 1) * 2f - 1f;
                for (int x = 0; x < side; x++)
                {
                    float u = x / (float)(side - 1) * 2f - 1f;
                    float px = centre.x + u * radius;
                    float pz = centre.z + v * radius;
                    c.Verts.Add(new Vector3(px, height(px, pz) + lift, pz));
                    c.Colors.Add(col);
                    c.Uvs.Add(new Vector2(u, v));
                }
            }
            for (int z = 0; z < side - 1; z++)
            {
                for (int x = 0; x < side - 1; x++)
                {
                    int i = first + z * side + x;
                    c.Tris.Add(i); c.Tris.Add(i + side); c.Tris.Add(i + side + 1);
                    c.Tris.Add(i); c.Tris.Add(i + side + 1); c.Tris.Add(i + 1);
                }
            }
        }

        /// <summary>Builds the meshes. Call once, after everything was added.</summary>
        public void Emit(string name, Transform parent)
        {
            Material mat = RealLook.LightPool();
            int n = 0;
            foreach (var kv in _chunks)
            {
                Chunk c = kv.Value;
                if (c.Tris.Count == 0) continue;
                var mesh = new Mesh { name = name + "_" + n };
                if (c.Verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(c.Verts);
                mesh.SetColors(c.Colors);
                mesh.SetUVs(0, c.Uvs);
                mesh.SetTriangles(c.Tris, 0, true);
                mesh.UploadMeshData(true);

                var go = new GameObject(mesh.name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                n++;
            }
            _chunks.Clear();
        }
    }
}
