using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Clouds of the sky levels in the real look: picture cards (<c>CRReal/RealClouds</c>, REAL.md section 16)
    /// that turn towards the camera in the vertex shader. All cards of a level are one mesh with one material.
    /// </summary>
    public sealed class RealClouds
    {
        const float Foot = 0.13f; // the flat cloud base stands this far up in the picture

        struct Card
        {
            public Vector3 Pos;
            public float W, H;
            public int Tile;      // 0-5 wide clouds, 6-9 towers
            public bool Flip;
            public float Far;
        }

        readonly List<Card> _cards = new List<Card>(192);
        readonly Vector3 _mid;
        readonly Vector3 _toSun;
        readonly List<Vector3> _lane;
        readonly float _laneHalf;

        /// <param name="mid">Middle of the track.</param>
        /// <param name="sunAzimuth">Compass direction of the sun in degrees (0 = +Z).</param>
        /// <param name="lane">Middle line of the flying lane; no card may reach into it.</param>
        public RealClouds(Vector3 mid, float sunAzimuth, List<Vector3> lane, float laneHalf)
        {
            _mid = mid;
            float a = sunAzimuth * Mathf.Deg2Rad;
            _toSun = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            _lane = lane;
            _laneHalf = laneHalf;
        }

        public int Count { get { return _cards.Count; } }

        /// <summary>Distance from a point to the edge of the flying lane (seen from above).</summary>
        float ToLane(Vector3 p)
        {
            float best = 1e9f;
            if (_lane != null)
            {
                for (int i = 0; i < _lane.Count; i++)
                {
                    float dx = _lane[i].x - p.x, dz = _lane[i].z - p.z;
                    float d = dx * dx + dz * dz;
                    if (d < best) best = d;
                }
            }
            return Mathf.Sqrt(best) - _laneHalf;
        }

        void Add(Vector3 foot, float width, float height, int tile)
        {
            // A card can turn any way: half its width must fit between it and the lane.
            float room = ToLane(foot) - 1.0f;
            if (room < 2.5f) return;
            float k = Mathf.Min(1f, room * 2f / Mathf.Max(width, 0.1f));
            width *= k;
            height *= Mathf.Lerp(k, 1f, 0.35f);

            Vector3 v = foot - _mid;
            v.y = 0f;
            Vector3 right = new Vector3(v.z, 0f, -v.x);
            _cards.Add(new Card
            {
                Pos = foot, W = width, H = height, Tile = tile,
                Flip = Vector3.Dot(right, _toSun) > 0f,
                Far = v.sqrMagnitude
            });
        }

        static int Pick(int seed, int salt, int count)
        {
            return Mathf.Min(count - 1, Mathf.FloorToInt(SceneryNoise.Hash(seed, salt, 977) * count));
        }

        /// <summary>A wide fair-weather cloud, made of two or three cards behind each other.</summary>
        public void Wide(Vector3 foot, float width, int seed)
        {
            Vector3 v = foot - _mid;
            v.y = 0f;
            v = v.sqrMagnitude > 1f ? v.normalized : Vector3.forward;
            Vector3 side = new Vector3(v.z, 0f, -v.x);
            int t = Pick(seed, 1, 6);
            float s = SceneryNoise.Hash(seed, 2, 977) < 0.5f ? -1f : 1f;
            float deep = Mathf.Clamp(width * 0.22f, 4f, 16f);
            Add(foot + v * deep + side * (s * width * 0.30f) + Vector3.up * (width * 0.03f), width * 0.74f, width * 0.40f, (t + 2) % 6);
            Add(foot, width, width * 0.5f, t);
            if (width > 26f)
                Add(foot - v * deep - side * (s * width * 0.34f) - Vector3.up * (width * 0.015f), width * 0.52f, width * 0.24f, (t + 4) % 6);
        }

        /// <summary>A towering cloud with a lower shoulder beside it.</summary>
        public void Tower(Vector3 foot, float width, float height, int seed)
        {
            Vector3 v = foot - _mid;
            v.y = 0f;
            v = v.sqrMagnitude > 1f ? v.normalized : Vector3.forward;
            Vector3 side = new Vector3(v.z, 0f, -v.x);
            float s = SceneryNoise.Hash(seed, 3, 977) < 0.5f ? -1f : 1f;
            Add(foot, width, height, 6 + Pick(seed, 4, 4));
            Add(foot - v * 14f + side * (s * width * 0.42f), width * 1.15f, height * 0.46f, Pick(seed, 5, 6));
        }

        /// <summary>One low card, for the rims of the cloud floor.</summary>
        public void Low(Vector3 foot, float width, float height, int seed)
        {
            Add(foot, width, height, Pick(seed, 6, 6));
        }

        public void Emit(string name, Transform parent, Color sunTint, Color skyTint)
        {
            if (_cards.Count == 0) return;
            var tex = Resources.Load<Texture2D>("CRReal/RealClouds");
            if (tex == null) return;

            // Far cards first: they are drawn behind the near ones.
            _cards.Sort((x, y) => y.Far.CompareTo(x.Far));

            int n = _cards.Count;
            var verts = new List<Vector3>(n * 4);
            var uvs = new List<Vector2>(n * 4);
            var corners = new List<Vector2>(n * 4);
            var tris = new List<int>(n * 6);
            var bounds = new Bounds(_cards[0].Pos, Vector3.one);
            const float inset = 2f / 2048f;
            for (int i = 0; i < n; i++)
            {
                Card c = _cards[i];
                float u0, u1, v0, v1;
                if (c.Tile < 6)
                {
                    u0 = (c.Tile & 1) * 0.5f;
                    u1 = u0 + 0.5f;
                    v1 = 1f - (c.Tile / 2) * 0.25f;
                    v0 = v1 - 0.25f;
                }
                else
                {
                    u0 = (c.Tile - 6) * 0.25f;
                    u1 = u0 + 0.25f;
                    v0 = 0f;
                    v1 = 0.25f;
                }
                u0 += inset; u1 -= inset; v0 += inset; v1 -= inset;
                if (c.Flip) { float q = u0; u0 = u1; u1 = q; }

                float x = c.W * 0.5f, yLo = -Foot * c.H, yHi = (1f - Foot) * c.H;
                int b = verts.Count;
                for (int k = 0; k < 4; k++) verts.Add(c.Pos);
                corners.Add(new Vector2(-x, yLo)); uvs.Add(new Vector2(u0, v0));
                corners.Add(new Vector2(-x, yHi)); uvs.Add(new Vector2(u0, v1));
                corners.Add(new Vector2(x, yHi)); uvs.Add(new Vector2(u1, v1));
                corners.Add(new Vector2(x, yLo)); uvs.Add(new Vector2(u1, v0));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
                bounds.Encapsulate(new Bounds(c.Pos + Vector3.up * (yLo + yHi) * 0.5f, new Vector3(c.W, c.H, c.W)));
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, corners);
            mesh.SetTriangles(tris, 0, false);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);

            var template = Resources.Load<Material>("CRMats/CR_CloudReal");
            Material mat = template != null ? new Material(template) : new Material(Shader.Find("CartoonRacer/CloudReal"));
            mat.name = "CR_CloudReal";
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_SunColor", sunTint);
            mat.SetColor("_SkyColor", skyTint);
            mat.SetFloat("_Opacity", 1f);

            // Not static: batching would move the card feet and break the turning in the shader.
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>
        /// The land far below the sky levels: one large wavy sheet with a drawn picture on it
        /// (<c>CRReal/RealBelow_Valley</c> or <c>CRReal/RealBelow_Works</c>, made by Tools/CraftedArt/real/below.py).
        /// </summary>
        public static bool BuildLandBelow(string picture, Transform parent, Vector3 mid, float groundY, int seed)
        {
            var tex = Resources.Load<Texture2D>("CRReal/" + picture);
            if (tex == null) return false;

            const int cells = 40;
            const float half = 1500f;
            const float metres = 1240f; // width of the picture on the ground
            int side = cells + 1;
            var verts = new Vector3[side * side];
            var uvs = new Vector2[side * side];
            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    float px = Mathf.Lerp(-half, half, x / (float)cells);
                    float pz = Mathf.Lerp(-half, half, z / (float)cells);
                    float hill = (SceneryNoise.Fbm2D(px * 0.0028f + 7.1f, pz * 0.0028f - 4.3f, 2, seed + 19) - 0.5f) * 14f;
                    verts[z * side + x] = new Vector3(mid.x + px, groundY + hill, mid.z + pz);
                    uvs[z * side + x] = new Vector2(px / metres + 0.5f, pz / metres + 0.5f);
                }
            }
            var tris = new int[cells * cells * 6];
            int t = 0;
            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    int i = z * side + x;
                    tris[t++] = i; tris[t++] = i + side; tris[t++] = i + side + 1;
                    tris[t++] = i; tris[t++] = i + side + 1; tris[t++] = i + 1;
                }
            }
            var mesh = new Mesh { name = picture };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);

            var mat = new Material(MatFactory.Solid(Color.white, 0f)) { name = "CR_LandBelow" };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            // Under a low evening sun flat land would sink into the dark; a little lift keeps the picture readable.
            if (mat.HasProperty("_BaseColor") && picture == "RealBelow_Works") mat.SetColor("_BaseColor", new Color(2.1f, 1.95f, 1.85f));

            var go = new GameObject(picture);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return true;
        }
    }
}
