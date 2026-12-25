using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Waterfalls of the real look: a rounded sheet with an uneven outline, loose strands beside and in front of it
    /// and, where it drops into the air, an end that frays out. The water shader draws them in its falling mode
    /// (_FallAmount) and reads four things from the mesh: UV.x = metres across, UV.y = seconds since this water left
    /// the edge, colour R = how full the water is, colour G = how white it is.
    /// No colliders, no shadows, no random numbers of the race.
    /// </summary>
    public static class RealFalls
    {
        public struct Shape
        {
            public Vector3 Lip;       // middle of the edge the water runs over; it falls towards +Z
            public float HalfWidth;   // at the edge
            public float Drop;        // metres
            public float Throw;       // how fast it leaves the edge, metres per second
            public float RunIn;       // length of the stream in front of the edge, 0 = none
            public Func<float, float, float> Bed; // ground under that stream, null = level
            public bool IntoPool;     // ends in water instead of fraying out in the air
            public int Seed;
        }

        // Air slows real water down a lot: it falls about half as fast as a stone.
        const float Pull = 5f, StartDown = 0.6f, Drag = 0.12f;

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Mats.Clear(); }

        /// <summary>Seconds this water needs to fall <paramref name="metres"/>.</summary>
        public static float Seconds(float metres)
        {
            return (Mathf.Sqrt(StartDown * StartDown + 2f * Pull * Mathf.Max(0f, metres)) - StartDown) / Pull;
        }

        /// <summary>How far out the water is after <paramref name="t"/> seconds.</summary>
        public static float Reach(float speed, float t) { return speed * t * (1f - Drag * t); }

        static float Down(float t) { return StartDown * t + 0.5f * Pull * t * t; }

        /// <summary>Falling water by day (sky levels) or in the dark (mine).</summary>
        public static Material FallMaterial(bool cave)
        {
            string key = cave ? "CR_Water_CaveFall" : "CR_Water_SkyFall";
            Material m = Get(key);
            if (m == null) return MatFactory.Scenery(Color.white, 0f);
            Set(m, "_FallAmount", 1f);
            Set(m, "_ShallowColor", cave ? new Color(0.13f, 0.21f, 0.25f) : new Color(0.44f, 0.61f, 0.67f));
            Set(m, "_DeepColor", cave ? new Color(0.03f, 0.07f, 0.09f) : new Color(0.17f, 0.33f, 0.39f));
            Set(m, "_FoamColor", cave ? new Color(0.50f, 0.61f, 0.67f) : new Color(0.93f, 0.96f, 0.98f));
            Set(m, "_SkyTintColor", cave ? new Color(0.09f, 0.12f, 0.17f) : new Color(0.72f, 0.84f, 0.93f));
            Set(m, "_SunGlintColor", cave ? new Color(0.75f, 0.84f, 1.00f) : new Color(1.00f, 0.97f, 0.90f));
            Set(m, "_GlintIntensity", cave ? 0.6f : 0.9f);
            return m;
        }

        /// <summary>Still, dark water at the bottom of the mine: small rings, the rock around it mirrored low down.</summary>
        public static Material CavePoolMaterial()
        {
            // Another level may have left its waves behind; a pool keeps its own time and lies flat.
            Shader.SetGlobalVector("_CRWave0", Vector4.zero);
            Shader.SetGlobalVector("_CRWave1", Vector4.zero);
            Shader.SetGlobalVector("_CRWave2", Vector4.zero);
            Shader.SetGlobalVector("_CRWave3", Vector4.zero);

            Material m = Get("CR_Water_CavePool");
            if (m == null) return MatFactory.Solid(new Color(0.05f, 0.09f, 0.11f), 0.88f, 0.06f);
            Set(m, "_RealWater", WaterSkyDecorator.RealRipples);
            Set(m, "_ShallowColor", new Color(0.09f, 0.14f, 0.15f));
            Set(m, "_DeepColor", new Color(0.015f, 0.040f, 0.052f));
            Set(m, "_AccentColor", new Color(0.05f, 0.09f, 0.10f));
            Set(m, "_SkyTintColor", new Color(0.13f, 0.17f, 0.24f));
            Set(m, "_FoamColor", new Color(0.50f, 0.60f, 0.66f));
            Set(m, "_SunGlintColor", new Color(0.75f, 0.84f, 1.00f));
            Set(m, "_BankMirror", new Color(0.13f, 0.12f, 0.14f, 0.20f));
            Set(m, "_WaveAmp", 0f);
            Set(m, "_RippleScale", 0.10f);
            Set(m, "_RippleStrength", 0.17f);
            if (m.HasProperty("_RippleSpeedA")) m.SetVector("_RippleSpeedA", new Vector4(0.012f, 0.007f, 0f, 0f));
            if (m.HasProperty("_RippleSpeedB")) m.SetVector("_RippleSpeedB", new Vector4(-0.009f, 0.011f, 0f, 0f));
            Set(m, "_FresnelPower", 3.6f);
            Set(m, "_FresnelStrength", 0.88f);
            Set(m, "_GlintPower", 64f);
            Set(m, "_GlintIntensity", 0.85f);
            Set(m, "_FoamScale", 0.30f);
            Set(m, "_FoamSpeed", 0.30f);
            Set(m, "_FoamStrength", 0.62f);
            return m;
        }

        static Material Get(string key)
        {
            Material m;
            if (Mats.TryGetValue(key, out m) && m != null) return m;
            var template = Resources.Load<Material>("CRMats/CR_Water");
            if (template != null) m = new Material(template);
            else
            {
                Shader sh = Shader.Find("CartoonRacer/Water");
                if (sh == null) return null;
                m = new Material(sh);
            }
            m.name = key;
            m.enableInstancing = true;
            Mats[key] = m;
            return m;
        }

        static void Set(Material m, string name, float v) { if (m.HasProperty(name)) m.SetFloat(name, v); }
        static void Set(Material m, string name, Color c) { if (m.HasProperty(name)) m.SetColor(name, c); }

        // ---- the mesh ------------------------------------------------------------------------------------------------

        sealed class Sheet
        {
            public readonly List<Vector3> Verts = new List<Vector3>(1024), Norms = new List<Vector3>(1024);
            public readonly List<Vector2> Uvs = new List<Vector2>(1024);
            public readonly List<Color> Cols = new List<Color>(1024);
            public readonly List<int> Tris = new List<int>(4096);

            /// <summary>Adds a grid of points (row by row, left to right as seen from the front) and its back side.</summary>
            public void Add(Vector3[] v, Vector2[] uv, Color[] c, int cols, bool back)
            {
                int rows = v.Length / cols, first = Verts.Count;
                var n = new Vector3[v.Length];
                for (int r = 0; r < rows; r++)
                {
                    for (int k = 0; k < cols; k++)
                    {
                        Vector3 across = v[r * cols + Mathf.Min(k + 1, cols - 1)] - v[r * cols + Mathf.Max(k - 1, 0)];
                        Vector3 along = v[Mathf.Min(r + 1, rows - 1) * cols + k] - v[Mathf.Max(r - 1, 0) * cols + k];
                        Vector3 at = Vector3.Cross(along, across);
                        n[r * cols + k] = at.sqrMagnitude > 1e-10f ? at.normalized : (r > 0 ? n[(r - 1) * cols + k] : Vector3.forward);
                    }
                }
                Verts.AddRange(v); Norms.AddRange(n); Uvs.AddRange(uv); Cols.AddRange(c);
                Faces(first, rows, cols, false);
                if (!back) return;
                first = Verts.Count;
                for (int i = 0; i < n.Length; i++) n[i] = -n[i];
                Verts.AddRange(v); Norms.AddRange(n); Uvs.AddRange(uv); Cols.AddRange(c);
                Faces(first, rows, cols, true);
            }

            void Faces(int first, int rows, int cols, bool flip)
            {
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int k = 0; k < cols - 1; k++)
                    {
                        int a = first + r * cols + k, b = a + 1, c = a + cols, d = c + 1;
                        if (!flip) { Tris.Add(a); Tris.Add(c); Tris.Add(d); Tris.Add(a); Tris.Add(d); Tris.Add(b); }
                        else { Tris.Add(a); Tris.Add(d); Tris.Add(c); Tris.Add(a); Tris.Add(b); Tris.Add(d); }
                    }
                }
            }
        }

        static float Soft(float x, int seed)
        {
            int i = Mathf.FloorToInt(x);
            float f = x - i;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(SceneryNoise.Hash(i, seed, 11), SceneryNoise.Hash(i + 1, seed, 11), f);
        }

        public static Mesh Build(string name, Shape s)
        {
            var sheet = new Sheet();
            float end = Seconds(s.Drop);
            AddMain(sheet, s, end);

            // Strands that broke away from the sheet: some beside it, some in front of it.
            int strands = s.IntoPool ? 9 : 13;
            for (int i = 0; i < strands; i++)
            {
                float h0 = SceneryNoise.Hash(i, s.Seed, 41), h1 = SceneryNoise.Hash(i, s.Seed, 43), h2 = SceneryNoise.Hash(i, s.Seed, 47);
                bool beside = i % 3 == 0;
                float side = (i / 3 & 1) == 0 ? -1f : 1f;
                float at = beside ? side * (1.02f + 0.22f * h0) : Mathf.Lerp(-0.92f, 0.92f, (i + h0) / strands);
                float half = beside ? 0.06f + 0.10f * h1 : 0.13f + 0.26f * h1;
                float from = beside ? 0f : end * (s.IntoPool ? 0.10f + 0.40f * h2 : 0.16f + 0.46f * h2);
                float to = s.IntoPool ? end : end * (beside ? 0.45f + 0.40f * h2 : 0.80f + 0.20f * h1);
                AddStrand(sheet, s, end, at, half, from, to, beside ? -0.10f - 0.10f * h1 : 0.14f + 0.22f * h0, beside, i);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(sheet.Verts);
            mesh.SetNormals(sheet.Norms);
            mesh.SetUVs(0, sheet.Uvs);
            mesh.SetColors(sheet.Cols);
            mesh.SetTriangles(sheet.Tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddMain(Sheet sheet, Shape s, float end)
        {
            const int cols = 11, falls = 15;
            int runs = s.RunIn > 0.05f ? 5 : 0;
            int rows = runs + falls;
            var v = new Vector3[rows * cols];
            var uv = new Vector2[v.Length];
            var c = new Color[v.Length];
            float speed = Mathf.Max(0.4f, s.Throw);
            for (int r = 0; r < rows; r++)
            {
                bool run = r < runs;
                float u = run ? r / (float)runs : (r - runs) / (float)(falls - 1); // 0..1 along the stream, then down the fall
                for (int k = 0; k < cols; k++)
                {
                    float a = k / (float)(cols - 1) * 2f - 1f;
                    // In the air every part of the sheet frays out at another height.
                    float last = s.IntoPool ? end : end * (0.52f + 0.36f * SceneryNoise.Hash(k, s.Seed, 23));
                    float t = run ? -(1f - u) * s.RunIn / speed : last * u;
                    float edge = 1f + (run ? 0f : 0.22f * (Soft(t * 3.1f + (a < 0f ? 0f : 40f), s.Seed) - 0.5f) * Mathf.Min(1f, t * 2f));
                    float wide = run ? Mathf.Lerp(0.42f, 1f, u * u * (3f - 2f * u)) : 1f + 0.16f * t;
                    float x = s.Lip.x + a * s.HalfWidth * wide * edge;
                    float round = 1f - a * a;
                    if (run)
                    {
                        float z = s.Lip.z - (1f - u) * s.RunIn;
                        float y = s.Bed != null ? s.Bed(x, z) : s.Lip.y;
                        v[r * cols + k] = new Vector3(x, Mathf.Lerp(y - 0.05f, y + 0.07f, Mathf.Sqrt(round)), z);
                    }
                    else
                    {
                        float folds = (Soft(a * 3.4f + t * 0.35f + 9f, s.Seed + 5) - 0.5f) * 0.34f * Mathf.Min(1f, t * 1.6f);
                        v[r * cols + k] = new Vector3(x, s.Lip.y + 0.06f * Mathf.Sqrt(round) - Down(t),
                            s.Lip.z + Reach(speed, t) + round * 0.26f * Mathf.Min(1f, t) + folds);
                    }
                    uv[r * cols + k] = new Vector2(x - s.Lip.x, t);
                    float white = run ? 0.05f + 0.10f * a * a : Mathf.Lerp(0.22f, 0.94f, Mathf.Clamp01(t / (end * 0.7f))) + 0.18f * a * a;
                    c[r * cols + k] = new Color(1f - 0.55f * a * a, Mathf.Clamp01(white), 0f, 0f);
                }
            }
            sheet.Add(v, uv, c, cols, true);
        }

        static void AddStrand(Sheet sheet, Shape s, float end, float at, float half, float from, float to, float front, bool beside, int index)
        {
            const int cols = 3, rows = 9;
            var v = new Vector3[rows * cols];
            var uv = new Vector2[v.Length];
            var c = new Color[v.Length];
            float speed = Mathf.Max(0.4f, s.Throw);
            for (int r = 0; r < rows; r++)
            {
                float u = r / (float)(rows - 1);
                float t = Mathf.Lerp(from, to, u);
                float open = beside ? 1f : Mathf.Clamp01(u * 4f);                      // grows out of the sheet
                float close = s.IntoPool && !beside ? 1f : 1f - u * u * u;             // and runs out in the air
                float w = half * (0.35f + 0.65f * open) * close * (1f + 0.20f * t);
                // The ones beside the sheet run over the edge with it and part from it on the way down.
                float part = beside ? Mathf.Lerp(0.74f, 1f, Mathf.SmoothStep(0f, 1f, t * 1.1f)) : 1f;
                float x = s.Lip.x + at * part * s.HalfWidth * (1f + 0.16f * t) + 0.16f * (Soft(t * 1.7f + index * 7f, s.Seed + 3) - 0.5f) * t;
                float y = s.Lip.y - Down(t);
                float z = s.Lip.z + Reach(speed, t) * (beside ? Mathf.Lerp(1f, 0.82f, Mathf.Clamp01(t)) : 1f) + front * (beside ? 1f : 0.30f + 0.70f * open);
                for (int k = 0; k < cols; k++)
                {
                    float a = k - 1f;
                    v[r * cols + k] = new Vector3(x + a * w, y, z + (1f - a * a) * w * 0.6f);
                    uv[r * cols + k] = new Vector2(x - s.Lip.x + a * w + 11f + index * 3.7f, t);
                    c[r * cols + k] = new Color(0.45f, Mathf.Clamp01(Mathf.Lerp(0.46f, 0.96f, t / end)), 0f, 0f);
                }
            }
            sheet.Add(v, uv, c, cols, true);
        }
    }
}
