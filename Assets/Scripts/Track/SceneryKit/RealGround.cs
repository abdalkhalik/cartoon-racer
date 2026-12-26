using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>How a piece of scenery meets ground that is not level (real look only).</summary>
    public enum GroundFit
    {
        None,

        /// <summary>Buildings, trunks and posts: the foot reaches down until all of it is in the ground.</summary>
        Root,

        /// <summary>Boulders and big sweets: the lower part follows the ground, the top keeps its shape.</summary>
        Rock,

        /// <summary>Things that only lie there: bales, logs, boats, flat stones. They lean with the slope and sink in a little.</summary>
        Lean,

        /// <summary>Upright things and things that may not move on the map: they follow the slope but stay upright.</summary>
        Skew,

        /// <summary>Things that are ground themselves: dunes, drifts, tracks, hedges. Every point follows the ground.</summary>
        Drape
    }

    /// <summary>
    /// Keeps the scenery of the real look on its ground. Most pieces are placed by the height under their middle, so on a
    /// slope one side used to hang in the air. Only pictures change here: a piece with a collider keeps its transform, so
    /// the race is the same as in the simple look.
    /// </summary>
    public static class RealGround
    {
        public delegate float HeightAt(float x, float z);

        /// <summary>What the kit needs to know about a model, worked out once for each mesh.</summary>
        public sealed class Shape
        {
            public Vector3[] Verts;
            public int[] Tris;
            public float Low, High;
            public float Reach;      // how far the model stretches from its middle on the map
            public int[] Foot;       // points at or under the ground line of the model
            public List<Stone> Stones; // loose stones around a cliff, not part of its foot; null = none

            internal GroundFit Kind; // what the model itself asks for
            internal Mesh Source;    // normals and photo are read from here when they are needed
            internal Vector3[] Norms;
            internal Vector4[] Uvs;
            internal Vector2[] Photo; // how the photo moves when a point goes up by one unit
            internal Vector3[] Rim;   // outermost low points
            internal float Wide = float.NaN; // height of the widest part
        }

        /// <summary>A stone that belongs to the model of a cliff but touches nothing: it moves as a whole.</summary>
        public sealed class Stone
        {
            public int[] Points;
            public float Line;       // everything under this height belongs into the ground
        }

        struct Rule
        {
            public GroundFit Fit;
            public float MaxLean;
        }

        const float FootDepth = 0.06f;
        const float Visible = 0.03f;
        const float PhotoFrom = 0.12f; // smaller pulls do not stretch the photo so that anybody could see it
        const float OnGround = 0.6f; // a pivot higher than this over the ground stands on a deck, a pier or a roof

        static readonly HeightAt Terrain = TrackTerrain.SampleHeight;
        static readonly Dictionary<string, Rule> Rules = MakeRules();
        static readonly Dictionary<string, GroundFit> Models = MakeModels();
        static readonly HashSet<string> WithStones = new HashSet<string> { "Scenery_Mesa", "Scenery_Butte", "CandyFactory_CakeCliff" };
        static readonly Dictionary<Mesh, Shape> Shapes = new Dictionary<Mesh, Shape>();
        static readonly List<MeshFilter> Filters = new List<MeshFilter>(1024);
        static readonly List<KeyValuePair<MeshFilter, Mesh>> Made = new List<KeyValuePair<MeshFilter, Mesh>>(256);
        static readonly Dictionary<int, Vector3[]> SpareV = new Dictionary<int, Vector3[]>();
        static readonly Dictionary<int, Vector3[]> SpareN = new Dictionary<int, Vector3[]>();
        static readonly Dictionary<int, Vector3[]> SpareL = new Dictionary<int, Vector3[]>();
        static readonly Dictionary<int, Vector4[]> SpareU = new Dictionary<int, Vector4[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Made.Clear();
            Clear();
        }

        /// <summary>By the name of the object in the scene.</summary>
        static Dictionary<string, Rule> MakeRules()
        {
            var d = new Dictionary<string, Rule>();
            void Say(GroundFit fit, float maxLean, params string[] names)
            {
                foreach (string n in names) d[n] = new Rule { Fit = fit, MaxLean = maxLean };
            }

            Say(GroundFit.Root, 28f,
                "ChocolateRock", "Trunk", "CanopyTree", "CoastalTree", "LollipopPalm", "Bollard",
                "MeadowPlankBarn", "MeadowFiveBarGate", "MilkChurns", "HarbourCottage", "StripedLighthouse",
                "MesaButte", "MesaWaterTower", "MesaPetrolShack", "MesaCliffRubble", "SmallRock", "StoneArch",
                "MudBrickHouse", "DunesRuinArch", "DunesRock", "OasisRock", "VillagePots", "RuinPots",
                "BeachRock", "Sandcastle", "FishingNetRack",
                "AlpineBoulder", "IceShard", "VolcanoRimRock", "BasaltVergeRock",
                "GumDrop", "GumdropRock", "CookieRock", "CandyCane",
                "Crystal", "CrystalGlow", "CrystalGlowRim", "PoolCrysGlow");
            Say(GroundFit.Lean, 32f, "Bale", "MeadowStrawBale", "FloatingLog", "FallenCharredLog", "BeachDriftwood",
                "BasaltSlab", "CandyVergeDetail", "CandyRealDetail");
            Say(GroundFit.Lean, 45f, "BeachHalfStone", "DunesHalfStone");
            Say(GroundFit.Lean, 18f, "BeachedRowboat", "SwampWoodenBoat", "ForestLogPile", "SwampCrocStatue");
            Say(GroundFit.Drape, 0f,
                "DuneRidge", "DunesWindRipple", "BeachWindRipple", "BeachSeaweedLine", "BeachFootprints", "BeachTyreTracks",
                "BeachShells", "MineFloorPuddle", "Snowdrift", "InfieldSnowdrift", "BankedSnowDrift", "VolcanoAshDrift", "VolcanoAshHeap");
            return d;
        }

        /// <summary>One object name can stand for many things (a barn and a boulder), so the model has the last word.</summary>
        static Dictionary<string, GroundFit> MakeModels()
        {
            var d = new Dictionary<string, GroundFit>();
            foreach (string n in new[]
            {
                "Scenery_Rock", "Scenery_SmallRock", "Scenery_BoulderCluster", "GreenWorld_MossyBoulder", "MineOrePileBody",
                "MesaReal_MesaCliffRubble", "DunesBeach_BeachBlackRock", "DunesBeach_OchreRock", "DunesBeach_OchreOutcrop",
                "DunesBeach_BeachRockyPoint", "DunesBeach_RockGroyne", "DunesBeach_Sandcastle", "GlacierVolcano_SnowyBoulder",
                "GlacierVolcano_AlpineRockRidge", "GlacierVolcano_BasaltRock", "GlacierVolcano_BasaltRockLava",
                "GlacierVolcano_SmokingVent", "CrystalBase", "CandyFactory_GumdropHill"
            }) d[n] = GroundFit.Rock;
            foreach (string n in new[]
            {
                "CandyFactory_CookieRock", "DunesBeach_ClayPots", "DunesBeach_BeachUmbrella", "GreenWorld_PicnicSet",
                "GreenWorld_MilkChurns", "GreenWorld_MeadowFiveBarGate"
            }) d[n] = GroundFit.Skew;
            return d;
        }

        public static bool On => SceneryMeshBuilder.BakeSurfaces;

        /// <summary>
        /// Sets the pieces under <paramref name="root"/> on the ground and hands them over to be joined.
        /// Without the real look this is only the joining.
        /// </summary>
        public static void Combine(GameObject root, HeightAt ground = null)
        {
            if (On && root != null) Settle(root.transform, ground ?? Terrain);
            SceneryChunks.Add(root);
            if (!SceneryChunks.Collecting) FreeCopies();
        }

        /// <summary>Forgets the models of the level that was just built.</summary>
        public static void Clear()
        {
            Shapes.Clear();
            Filters.Clear();
            SpareV.Clear();
            SpareN.Clear();
            SpareL.Clear();
            SpareU.Clear();
        }

        /// <summary>The pieces are joined: their own fitted shapes are not needed any more.</summary>
        public static void FreeCopies()
        {
            for (int i = 0; i < Made.Count; i++)
            {
                MeshFilter mf = Made[i].Key;
                Mesh copy = Made[i].Value;
                if (copy == null || (mf != null && mf.sharedMesh == copy)) continue; // still drawn on its own
                if (Application.isPlaying) Object.Destroy(copy);
                else Object.DestroyImmediate(copy);
            }
            Made.Clear();
        }

        static void Settle(Transform root, HeightAt ground)
        {
            root.GetComponentsInChildren(true, Filters);
            for (int i = 0; i < Filters.Count; i++)
            {
                MeshFilter mf = Filters[i];
                Rule rule;
                if (!Rules.TryGetValue(mf.name, out rule)) continue;
                Mesh src = mf.sharedMesh;
                if (src == null || !src.isReadable) continue;
                Transform t = mf.transform;
                Vector3 pos = t.position;
                if (pos.y - ground(pos.x, pos.z) > OnGround) continue;
                Shape s = Describe(src);
                if (s == null) continue;

                Quaternion rot = t.rotation;
                Vector3 scale = t.lossyScale;
                bool free = t.childCount == 0 && t.GetComponent<Collider>() == null;
                GroundFit fit = rule.Fit == GroundFit.Root && s.Kind != GroundFit.None ? s.Kind : rule.Fit;
                Vector3 pos2 = pos;
                Quaternion rot2 = rot;
                Vector3[] v = null;
                Vector3[] n = null;
                Vector4[] u = null;
                if (!Fit(fit, rule.MaxLean, free, s, ref pos2, ref rot2, scale, ground, ref v, ref n, ref u)) continue;
                if (pos2 != pos || rot2 != rot)
                {
                    if (free) t.SetPositionAndRotation(pos2, rot2);
                    else MovePicture(s, pos, rot, pos2, rot2, scale, ref v, ref n); // the body stays where the race knows it
                }
                if (v == null) continue;

                Mesh copy = Object.Instantiate(src);
                copy.name = src.name;
                copy.SetVertices(v);
                if (n != null) copy.SetNormals(n);
                if (u != null) copy.SetUVs(0, u);
                copy.RecalculateBounds();
                mf.sharedMesh = copy;
                Made.Add(new KeyValuePair<MeshFilter, Mesh>(mf, copy));
            }
            Filters.Clear();
        }

        /// <summary>
        /// For pieces that are baked into bigger chunks: gives the point lists that make this piece meet the ground at its
        /// place. The lists are only good until the next call.
        /// </summary>
        public static void FitPiece(GroundFit fit, Shape s, ref Vector3 pos, ref Quaternion rot, Vector3 scale,
                                    ref Vector3[] verts, ref Vector3[] norms, ref Vector4[] uvs, HeightAt ground = null)
        {
            if (fit == GroundFit.None || s == null || !On) return;
            Vector3[] v = null;
            Vector3[] n = null;
            Vector4[] u = null;
            if (!Fit(fit, 32f, true, s, ref pos, ref rot, scale, ground ?? Terrain, ref v, ref n, ref u)) return;
            if (v != null) verts = v;
            if (n != null) norms = n;
            if (u != null) uvs = u;
        }

        /// <summary>The leaf cards of a draped piece go up and down with the ground under them.</summary>
        public static Vector3[] DrapeLeaves(Vector3[] verts, Vector3 pos, Quaternion rot, Vector3 scale, HeightAt ground = null)
        {
            if (verts == null || !On) return verts;
            HeightAt h = ground ?? Terrain;
            float h0 = h(pos.x, pos.z);
            var f = new Frame(pos, rot, scale);
            float reach = 0f;
            for (int i = 0; i < verts.Length; i++) reach = Mathf.Max(reach, verts[i].x * verts[i].x + verts[i].z * verts[i].z);
            reach = Mathf.Sqrt(reach) * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            bool fine = reach < Patch.Fine;
            if (fine) Under.Lay(h, pos.x, pos.z, reach, false);
            Vector3[] v = Spare(SpareL, verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 a = verts[i];
                float x = f.X(a), z = f.Z(a);
                v[i] = a + f.Up * ((fine ? Under.Height(x, z) : h(x, z)) - h0);
            }
            return v;
        }

        /// <summary>False when the piece is fine as it is. Lists that stay null have not changed.</summary>
        static bool Fit(GroundFit fit, float maxLean, bool free, Shape s, ref Vector3 pos, ref Quaternion rot, Vector3 scale,
                        HeightAt h, ref Vector3[] verts, ref Vector3[] norms, ref Vector4[] uvs)
        {
            switch (fit)
            {
                case GroundFit.Root: return RootFoot(free, s, ref pos, rot, scale, h, ref verts, ref uvs);
                case GroundFit.Rock: return RockFoot(s, ref pos, rot, scale, h, ref verts, ref uvs);
                case GroundFit.Lean: return LeanPose(s, ref pos, ref rot, scale, h, maxLean);
                case GroundFit.Skew: return SkewAll(s, pos, rot, scale, h, maxLean, ref verts, ref norms);
                case GroundFit.Drape: return DrapeAll(s, pos, rot, scale, h, ref verts, ref norms);
                default: return false;
            }
        }

        /// <summary>How far the foot hangs over the ground at its worst point.</summary>
        static float WorstGap(Shape s, ref Frame f, HeightAt h)
        {
            float worst = float.MinValue;
            int[] foot = s.Foot;
            for (int k = 0; k < foot.Length; k++)
            {
                Vector3 a = s.Verts[foot[k]];
                float gap = f.Y(a) - h(f.X(a), f.Z(a));
                if (gap > worst) worst = gap;
            }
            return worst;
        }

        static bool RootFoot(bool free, Shape s, ref Vector3 pos, Quaternion rot, Vector3 scale, HeightAt h,
                             ref Vector3[] verts, ref Vector4[] uvs)
        {
            int[] foot = s.Foot;
            if (foot.Length == 0 || s.Low * scale.y > 0.45f) return false; // hangs on a wall or a cable
            var f = new Frame(pos, rot, scale);
            float worst = WorstGap(s, ref f, h);
            bool stones = false;
            if (s.Stones != null)
                foreach (Stone one in s.Stones) stones |= StoneGap(one, s, ref f, h) > Visible;
            if (worst <= Visible && !stones) return false;
            if (free && !stones && worst < 0.08f)
            {
                pos.y -= worst + 0.02f; // too little to see on the thing itself
                return true;
            }

            float most = Mathf.Max(0.8f, (s.High - s.Low) * Mathf.Abs(scale.y));
            Vector4[] photo = worst > PhotoFrom ? UvsOf(s) : null;
            Vector2[] flow = photo != null ? PhotoOf(s) : null;
            verts = Spare(SpareV, s.Verts.Length);
            System.Array.Copy(s.Verts, verts, verts.Length);
            if (photo != null)
            {
                uvs = Spare(SpareU, photo.Length);
                System.Array.Copy(photo, uvs, uvs.Length);
            }
            for (int k = 0; k < foot.Length; k++)
            {
                int i = foot[k];
                Vector3 a = s.Verts[i];
                float down = Mathf.Min(f.Y(a) - h(f.X(a), f.Z(a)) + FootDepth, most);
                if (down > 0f) PullDown(i, f.Up * -down, flow, verts, uvs);
            }
            if (stones)
                foreach (Stone one in s.Stones)
                {
                    float down = Mathf.Min(StoneGap(one, s, ref f, h), most);
                    if (down <= 0f) continue;
                    foreach (int i in one.Points) verts[i] -= f.Up * down;
                }
            return true;
        }

        /// <summary>How far a loose stone has to go down until its lower part is in the ground all round.</summary>
        static float StoneGap(Stone one, Shape s, ref Frame f, HeightAt h)
        {
            float worst = float.MinValue;
            foreach (int i in one.Points)
            {
                Vector3 a = s.Verts[i];
                if (a.y <= one.Line) worst = Mathf.Max(worst, f.Y(a) - h(f.X(a), f.Z(a)));
            }
            return worst;
        }

        /// <summary>
        /// A boulder is sunk until its widest part is at the ground, so that no dark underside shows, and where the ground
        /// falls away its lower part goes down with it.
        /// </summary>
        static bool RockFoot(Shape s, ref Vector3 pos, Quaternion rot, Vector3 scale, HeightAt h,
                             ref Vector3[] verts, ref Vector4[] uvs)
        {
            float size = Mathf.Abs(scale.y);
            float tall = (s.High - Mathf.Max(s.Low, 0f)) * size;
            if (tall < 0.02f || s.Foot.Length == 0) return false;
            float sink = Mathf.Clamp(pos.y + WideOf(s) * size - h(pos.x, pos.z), 0f, 0.26f * tall);
            if (sink <= Visible) sink = 0f;
            pos.y -= sink;
            var f = new Frame(pos, rot, scale);
            float worst = WorstGap(s, ref f, h);
            if (worst <= Visible) return sink > 0f;

            float most = Mathf.Max(0.8f, (s.High - s.Low) * size);
            float from = pos.y + 0.10f * tall, span = 0.65f * tall, ground = pos.y + FootDepth;
            Under.Lay(h, pos.x, pos.z, s.Reach * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)), false);
            Vector4[] photo = worst > PhotoFrom ? UvsOf(s) : null;
            Vector2[] flow = photo != null ? PhotoOf(s) : null;
            verts = Spare(SpareV, s.Verts.Length);
            System.Array.Copy(s.Verts, verts, verts.Length);
            if (photo != null)
            {
                uvs = Spare(SpareU, photo.Length);
                System.Array.Copy(photo, uvs, uvs.Length);
            }
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 a = s.Verts[i];
                float k = (f.Y(a) - from) / span;
                if (k >= 1f) continue;
                float gap = ground - Under.Height(f.X(a), f.Z(a));
                if (gap <= 0f) continue;
                if (gap > most) gap = most;
                if (k > 0f) gap *= 1f - k * k * (3f - 2f * k);
                PullDown(i, f.Up * -gap, flow, verts, uvs);
            }
            return true;
        }

        static void PullDown(int i, Vector3 step, Vector2[] flow, Vector3[] verts, Vector4[] uvs)
        {
            verts[i] += step;
            if (uvs == null) return;
            uvs[i].x += flow[i].x * step.y;
            uvs[i].y += flow[i].y * step.y;
        }

        static bool DrapeAll(Shape s, Vector3 pos, Quaternion rot, Vector3 scale, HeightAt h,
                             ref Vector3[] verts, ref Vector3[] norms)
        {
            const float around = 1.2f;
            float reach = s.Reach * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float h0 = h(pos.x, pos.z);
            Under.Lay(h, pos.x, pos.z, reach + around, true);
            float bump = Mathf.Max(Visible, -0.55f * s.Low * Mathf.Abs(scale.y)); // drifts already reach into the ground a little
            if (Under.High - h0 < bump && h0 - Under.Low < bump) return false;
            bool fine = reach < Patch.Fine;
            var f = new Frame(pos, rot, scale);
            Vector3[] v = Spare(SpareV, s.Verts.Length);
            Vector3[] own = NormsOf(s);
            Vector3[] n = own != null ? Spare(SpareN, own.Length) : null;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 a = s.Verts[i];
                float x = f.X(a), z = f.Z(a), sx, sz;
                float y = Under.Height(x, z, out sx, out sz);
                if (!fine) y = h(x, z);
                v[i] = a + f.Up * (y - h0);
                if (n != null) n[i] = f.Tilt(own[i], sx, sz);
            }
            verts = v;
            norms = n;
            return true;
        }

        static readonly Vector3[] RimAt = new Vector3[8]; // the rim of the piece at hand in the world,
        static readonly float[] RimGround = new float[8]; // and the ground under it

        /// <summary>The plane that fits the ground under the rim of a piece best: a point on it and how it rises.</summary>
        static bool PlaneUnder(Shape s, ref Frame f, HeightAt h, out Vector3 mid, out float sx, out float sz)
        {
            mid = Vector3.zero;
            sx = sz = 0f;
            Vector3[] rim = RimOf(s);
            int n = rim.Length;
            if (n < 3) return false;
            for (int i = 0; i < n; i++)
            {
                float x = f.X(rim[i]), z = f.Z(rim[i]), y = h(x, z);
                RimAt[i] = new Vector3(x, f.Y(rim[i]), z);
                RimGround[i] = y;
                mid.x += x; mid.y += y; mid.z += z;
            }
            mid /= n;
            float xx = 0.02f, zz = 0.02f, xz = 0f, xg = 0f, zg = 0f;
            for (int i = 0; i < n; i++)
            {
                float dx = RimAt[i].x - mid.x, dz = RimAt[i].z - mid.z, dg = RimGround[i] - mid.y;
                xx += dx * dx; zz += dz * dz; xz += dx * dz; xg += dx * dg; zg += dz * dg;
            }
            float det = xx * zz - xz * xz;
            sx = (xg * zz - zg * xz) / det;
            sz = (zg * xx - xg * xz) / det;
            return true;
        }

        /// <summary>A thing that lies on the ground presses into it a little, and more where it would hang.</summary>
        static float Sink(float worst, Shape s, Vector3 scale)
        {
            float tall = (s.High - s.Low) * Mathf.Abs(scale.y);
            return Mathf.Clamp(worst + 0.02f, 0.035f * tall, 0.40f * tall);
        }

        /// <summary>Leans a lying thing with the slope under it and lowers it until nothing of its underside hangs.</summary>
        static bool LeanPose(Shape s, ref Vector3 pos, ref Quaternion rot, Vector3 scale, HeightAt h, float maxLean)
        {
            Vector3 mid;
            float sx, sz;
            var f = new Frame(pos, rot, scale);
            if (!PlaneUnder(s, ref f, h, out mid, out sx, out sz)) return false;
            Vector3 up = new Vector3(-sx, 1f, -sz).normalized;
            float angle = Vector3.Angle(Vector3.up, up);
            Quaternion lean = angle > 0.4f
                ? Quaternion.AngleAxis(Mathf.Min(angle, maxLean), Vector3.Cross(Vector3.up, up).normalized)
                : Quaternion.identity;
            float off = pos.y - h(pos.x, pos.z);
            Vector3 at = new Vector3(pos.x, mid.y + sx * (pos.x - mid.x) + sz * (pos.z - mid.z) + off, pos.z);

            int n = RimOf(s).Length;
            float worst = -1f;
            for (int i = 0; i < n; i++)
            {
                Vector3 w = at + lean * (RimAt[i] - pos);
                worst = Mathf.Max(worst, w.y - h(w.x, w.z));
            }
            at.y -= Sink(worst, s, scale);
            if (angle <= 0.4f && Mathf.Abs(at.y - pos.y) < Visible) return false;
            rot = lean * rot;
            pos = at;
            return true;
        }

        /// <summary>Like leaning, but every point only goes up or down, so the thing keeps its place on the map.</summary>
        static bool SkewAll(Shape s, Vector3 pos, Quaternion rot, Vector3 scale, HeightAt h, float maxLean,
                            ref Vector3[] verts, ref Vector3[] norms)
        {
            Vector3 mid;
            float sx, sz;
            var f = new Frame(pos, rot, scale);
            if (!PlaneUnder(s, ref f, h, out mid, out sx, out sz)) return false;
            float steep = Mathf.Sqrt(sx * sx + sz * sz), limit = Mathf.Tan(maxLean * Mathf.Deg2Rad);
            if (steep > limit)
            {
                sx *= limit / steep;
                sz *= limit / steep;
            }
            float lift = mid.y - h(pos.x, pos.z); // together with the slope: how much higher or lower each point goes
            int n = RimOf(s).Length;
            float worst = -1f;
            for (int i = 0; i < n; i++)
                worst = Mathf.Max(worst, RimAt[i].y + lift + sx * (RimAt[i].x - mid.x) + sz * (RimAt[i].z - mid.z) - RimGround[i]);
            lift -= Sink(worst, s, scale);
            if (steep < 0.02f && Mathf.Abs(lift) < Visible) return false;

            Vector3[] own = NormsOf(s);
            verts = Spare(SpareV, s.Verts.Length);
            norms = own != null ? Spare(SpareN, own.Length) : null;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 a = s.Verts[i];
                verts[i] = a + f.Up * (lift + sx * (f.X(a) - mid.x) + sz * (f.Z(a) - mid.z));
                if (norms != null) norms[i] = f.Tilt(own[i], sx, sz);
            }
            return true;
        }

        /// <summary>Moves only the picture: writes the new pose into the points.</summary>
        static void MovePicture(Shape s, Vector3 pos, Quaternion rot, Vector3 pos2, Quaternion rot2, Vector3 scale,
                                ref Vector3[] verts, ref Vector3[] norms)
        {
            Quaternion back = Quaternion.Inverse(rot);
            Vector3 inv = Inverse(scale);
            Vector3[] from = verts ?? s.Verts;
            if (verts == null) verts = Spare(SpareV, from.Length);
            for (int i = 0; i < from.Length; i++)
                verts[i] = Vector3.Scale(back * (pos2 - pos + rot2 * Vector3.Scale(from[i], scale)), inv);
            if (rot2 == rot) return;
            Vector3[] own = norms ?? NormsOf(s);
            if (own == null) return;
            if (norms == null) norms = Spare(SpareN, own.Length);
            for (int i = 0; i < own.Length; i++)
                norms[i] = Vector3.Scale(back * (rot2 * Vector3.Scale(own[i], inv)), scale).normalized;
        }

        // ---- one piece in the world, and the ground under it -------------------------------------------------------------

        /// <summary>Where the points of one piece are in the world. Written out in plain numbers because it runs for every point.</summary>
        struct Frame
        {
            public float Px, Py, Pz;          // the pivot
            public float Xx, Xy, Xz;          // world x of a point: Xx * x + Xy * y + Xz * z + Px
            public float Yx, Yy, Yz;
            public float Zx, Zy, Zz;
            public Vector3 Up;                // one metre straight up in the world, in the model's own units

            public Frame(Vector3 pos, Quaternion rot, Vector3 scale)
            {
                Vector3 a = rot * Vector3.right, b = rot * Vector3.up, c = rot * Vector3.forward;
                Up = Vector3.Scale(new Vector3(a.y, b.y, c.y), Inverse(scale));
                a *= scale.x;
                b *= scale.y;
                c *= scale.z;
                Px = pos.x; Py = pos.y; Pz = pos.z;
                Xx = a.x; Xy = b.x; Xz = c.x;
                Yx = a.y; Yy = b.y; Yz = c.y;
                Zx = a.z; Zy = b.z; Zz = c.z;
            }

            public float X(Vector3 v) { return Xx * v.x + Xy * v.y + Xz * v.z + Px; }
            public float Y(Vector3 v) { return Yx * v.x + Yy * v.y + Yz * v.z + Py; }
            public float Z(Vector3 v) { return Zx * v.x + Zy * v.y + Zz * v.z + Pz; }

            /// <summary>The normal of a face after its points went up by a slope of sx, sz.</summary>
            public Vector3 Tilt(Vector3 n, float sx, float sz)
            {
                float k = Up.x * n.x + Up.y * n.y + Up.z * n.z;
                n.x -= (Xx * sx + Zx * sz) * k;
                n.y -= (Xy * sx + Zy * sz) * k;
                n.z -= (Xz * sx + Zz * sz) * k;
                return n.normalized;
            }
        }

        /// <summary>The ground under one piece as a small grid, so that not every point has to search the terrain.</summary>
        sealed class Patch
        {
            const int Most = 16;
            public const float Fine = 9f; // up to this reach the grid is much finer than the terrain

            readonly float[] _y = new float[Most * Most], _sx = new float[Most * Most], _sz = new float[Most * Most];
            int _n;
            float _x0, _z0, _per;
            public float Low, High;

            public void Lay(HeightAt h, float x, float z, float reach, bool slopes)
            {
                reach = Mathf.Max(0.25f, reach);
                _n = Mathf.Clamp(Mathf.CeilToInt(2f * reach / 1.2f) + 1, 3, Most);
                float step = 2f * reach / (_n - 1);
                _per = 1f / step;
                _x0 = x - reach;
                _z0 = z - reach;
                TrackField field = h == Terrain ? TrackTerrain.CurrentField : null;
                int all = _n * _n, at;
                if (field == null || !field.SampleVisualGrid(_x0, _z0, step, _n, _y))
                    for (at = 0; at < all; at++) _y[at] = h(_x0 + (at % _n) * step, _z0 + (at / _n) * step);
                Low = High = _y[0];
                for (at = 1; at < all; at++)
                {
                    float y = _y[at];
                    if (y < Low) Low = y;
                    else if (y > High) High = y;
                }
                if (!slopes) return;
                at = 0;
                for (int iz = 0; iz < _n; iz++)
                {
                    int z0 = iz > 0 ? -_n : 0, z1 = iz < _n - 1 ? _n : 0;
                    float pz = _per * _n / (z1 - z0);
                    for (int ix = 0; ix < _n; ix++, at++)
                    {
                        int x0 = ix > 0 ? -1 : 0, x1 = ix < _n - 1 ? 1 : 0;
                        _sx[at] = (_y[at + x1] - _y[at + x0]) * _per / (x1 - x0);
                        _sz[at] = (_y[at + z1] - _y[at + z0]) * pz;
                    }
                }
            }

            int Cell(ref float fx, ref float fz)
            {
                fx = (fx - _x0) * _per;
                fz = (fz - _z0) * _per;
                int ix, iz, last = _n - 2;
                if (fx <= 0f) { ix = 0; fx = 0f; }
                else if ((ix = (int)fx) > last) { ix = last; fx = 1f; }
                else fx -= ix;
                if (fz <= 0f) { iz = 0; fz = 0f; }
                else if ((iz = (int)fz) > last) { iz = last; fz = 1f; }
                else fz -= iz;
                return iz * _n + ix;
            }

            float Mix(float[] of, int at, float fx, float fz)
            {
                float a = of[at], b = of[at + _n];
                a += (of[at + 1] - a) * fx;
                b += (of[at + _n + 1] - b) * fx;
                return a + (b - a) * fz;
            }

            public float Height(float x, float z)
            {
                int at = Cell(ref x, ref z);
                return Mix(_y, at, x, z);
            }

            public float Height(float x, float z, out float sx, out float sz)
            {
                int at = Cell(ref x, ref z);
                sx = Mix(_sx, at, x, z);
                sz = Mix(_sz, at, x, z);
                return Mix(_y, at, x, z);
            }
        }

        static readonly Patch Under = new Patch();

        // ---- what the kit knows about a model --------------------------------------------------------------------------

        static Shape Describe(Mesh mesh)
        {
            Shape s;
            if (Shapes.TryGetValue(mesh, out s)) return s;
            Vector3[] v = mesh.vertices;
            if (v.Length > 0 && mesh.subMeshCount > 0) s = Describe(v, null, null, mesh.GetTriangles(0));
            if (s != null)
            {
                string name = ModelName(mesh.name);
                s.Source = mesh;
                Models.TryGetValue(name, out s.Kind);
                if (WithStones.Contains(name)) FindStones(s);
            }
            Shapes[mesh] = s;
            return s;
        }

        /// <summary>"Scenery_Rock_2|R" is a "Scenery_Rock".</summary>
        static string ModelName(string name)
        {
            int end = name.IndexOf('|');
            if (end < 0) end = name.Length;
            while (end > 0 && (name[end - 1] == '_' || char.IsDigit(name[end - 1]))) end--;
            return name.Substring(0, end);
        }

        /// <summary>Studies the solid part of a model: how high and wide it is, and where its foot is.</summary>
        public static Shape Describe(Vector3[] verts, Vector3[] norms, Vector4[] uvs, int[] tris)
        {
            if (verts == null || tris == null || tris.Length < 3) return null;
            var s = new Shape { Verts = verts, Norms = norms, Uvs = uvs, Tris = tris, Low = float.MaxValue, High = float.MinValue };
            var used = new bool[verts.Length];
            float reach = 0f;
            for (int i = 0; i < tris.Length; i++)
            {
                int p = tris[i];
                if (used[p]) continue;
                used[p] = true;
                Vector3 a = verts[p];
                if (a.y < s.Low) s.Low = a.y;
                if (a.y > s.High) s.High = a.y;
                reach = Mathf.Max(reach, a.x * a.x + a.z * a.z);
            }
            s.Reach = Mathf.Sqrt(reach);

            // The foot: everything at or under the ground line of the model.
            float line = Mathf.Max(s.Low, 0f) + 0.06f;
            var foot = new List<int>(64);
            for (int i = 0; i < used.Length; i++)
                if (used[i] && verts[i].y <= line) foot.Add(i);
            s.Foot = foot.ToArray();
            return s;
        }

        /// <summary>Small parts on the ground that share no corner with the rest of the model are loose stones.</summary>
        static void FindStones(Shape s)
        {
            var first = new Dictionary<Vector3, int>(s.Verts.Length);
            var next = new int[s.Verts.Length]; // each point leads to another one of its part, the last one to itself
            for (int i = 0; i < next.Length; i++)
            {
                int same;
                if (first.TryGetValue(s.Verts[i], out same)) next[i] = same;
                else first[s.Verts[i]] = next[i] = i;
            }
            int Last(int i)
            {
                while (next[i] != i) i = next[i] = next[next[i]];
                return i;
            }
            for (int t = 0; t + 2 < s.Tris.Length; t += 3)
            {
                next[Last(s.Tris[t + 1])] = Last(s.Tris[t]);
                next[Last(s.Tris[t + 2])] = Last(s.Tris[t]);
            }

            var parts = new Dictionary<int, List<int>>();
            var seen = new bool[next.Length];
            foreach (int i in s.Tris)
            {
                if (seen[i]) continue;
                seen[i] = true;
                int part = Last(i);
                List<int> points;
                if (!parts.TryGetValue(part, out points)) parts[part] = points = new List<int>();
                points.Add(i);
            }

            var loose = new HashSet<int>();
            foreach (List<int> points in parts.Values)
            {
                var box = new Bounds(s.Verts[points[0]], Vector3.zero);
                foreach (int i in points) box.Encapsulate(s.Verts[i]);
                bool small = Mathf.Max(box.size.x, box.size.z) < 0.36f * s.Reach && box.max.y - s.Low < 0.30f * (s.High - s.Low);
                if (!small || box.min.y > Mathf.Max(s.Low, 0f) + 0.06f) continue;
                if (s.Stones == null) s.Stones = new List<Stone>();
                s.Stones.Add(new Stone { Points = points.ToArray(), Line = box.min.y + 0.35f * box.size.y });
                loose.UnionWith(points);
            }
            if (s.Stones != null) s.Foot = System.Array.FindAll(s.Foot, i => !loose.Contains(i));
        }

        static Vector3[] NormsOf(Shape s)
        {
            if (s.Norms == null && s.Source != null) s.Norms = s.Source.normals;
            return s.Norms != null && s.Norms.Length == s.Verts.Length ? s.Norms : null;
        }

        static Vector4[] UvsOf(Shape s)
        {
            if (s.Uvs == null && s.Source != null)
            {
                var uv = new List<Vector4>(s.Verts.Length);
                s.Source.GetUVs(0, uv);
                s.Uvs = uv.ToArray();
            }
            return s.Uvs != null && s.Uvs.Length == s.Verts.Length ? s.Uvs : null;
        }

        /// <summary>Eight outermost low points, all taken at the lowest height.</summary>
        static Vector3[] RimOf(Shape s)
        {
            if (s.Rim != null) return s.Rim;
            float reach = s.Low + 0.25f * (s.High - s.Low);
            var rim = new List<Vector3>(8);
            for (int d = 0; d < 8; d++)
            {
                float a = d * Mathf.PI * 0.25f, cx = Mathf.Cos(a), cz = Mathf.Sin(a), best = float.MinValue;
                Vector3 at = Vector3.zero;
                for (int i = 0; i < s.Tris.Length; i++)
                {
                    Vector3 p = s.Verts[s.Tris[i]];
                    if (p.y > reach) continue;
                    float f = p.x * cx + p.z * cz;
                    if (f > best) { best = f; at = new Vector3(p.x, s.Low, p.z); }
                }
                if (best > float.MinValue && !rim.Contains(at)) rim.Add(at);
            }
            return s.Rim = rim.ToArray();
        }

        /// <summary>Height of the widest part: the middle of the heights of the eight outermost points.</summary>
        static float WideOf(Shape s)
        {
            if (!float.IsNaN(s.Wide)) return s.Wide;
            float sum = 0f;
            for (int d = 0; d < 8; d++)
            {
                float a = d * Mathf.PI * 0.25f, cx = Mathf.Cos(a), cz = Mathf.Sin(a), best = float.MinValue, y = 0f;
                for (int i = 0; i < s.Tris.Length; i++)
                {
                    Vector3 p = s.Verts[s.Tris[i]];
                    float f = p.x * cx + p.z * cz;
                    if (f > best) { best = f; y = p.y; }
                }
                sum += y;
            }
            return s.Wide = sum / 8f;
        }

        /// <summary>
        /// When a point goes down, its photo has to run on instead of being stretched. Works out how the photo moves along
        /// the steepest face at each point.
        /// </summary>
        static Vector2[] PhotoOf(Shape s)
        {
            Vector4[] uvs = UvsOf(s);
            if (s.Photo != null || uvs == null) return s.Photo;
            var into = new Vector2[s.Verts.Length];
            var flat = new float[s.Verts.Length];
            for (int i = 0; i < flat.Length; i++) flat[i] = 2f;
            int[] t = s.Tris;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                Vector3 e1 = s.Verts[b] - s.Verts[a], e2 = s.Verts[c] - s.Verts[a];
                Vector3 nn = Vector3.Cross(e1, e2);
                float area = nn.magnitude;
                if (area < 1e-7f) continue;
                nn /= area;
                float ny = Mathf.Abs(nn.y);
                if (ny >= flat[a] && ny >= flat[b] && ny >= flat[c]) continue;
                Vector3 up = Vector3.up - nn * nn.y;
                float d11 = Vector3.Dot(e1, e1), d12 = Vector3.Dot(e1, e2), d22 = Vector3.Dot(e2, e2);
                float det = d11 * d22 - d12 * d12;
                if (det < 1e-12f) continue;
                float u1 = Vector3.Dot(up, e1), u2 = Vector3.Dot(up, e2);
                float f1 = (u1 * d22 - u2 * d12) / det, f2 = (u2 * d11 - u1 * d12) / det;
                Vector4 ua = uvs[a], g = (uvs[b] - ua) * f1 + (uvs[c] - ua) * f2;
                Take(a, ny, g, flat, into);
                Take(b, ny, g, flat, into);
                Take(c, ny, g, flat, into);
            }
            return s.Photo = into;
        }

        static void Take(int i, float ny, Vector4 g, float[] flat, Vector2[] into)
        {
            if (ny >= flat[i]) return;
            flat[i] = ny;
            into[i] = new Vector2(g.x, g.y);
        }

        static Vector3 Inverse(Vector3 scale)
        {
            return new Vector3(
                Mathf.Abs(scale.x) > 1e-5f ? 1f / scale.x : 1f,
                Mathf.Abs(scale.y) > 1e-5f ? 1f / scale.y : 1f,
                Mathf.Abs(scale.z) > 1e-5f ? 1f / scale.z : 1f);
        }

        static T[] Spare<T>(Dictionary<int, T[]> pool, int length)
        {
            T[] a;
            if (!pool.TryGetValue(length, out a)) pool[length] = a = new T[length];
            return a;
        }
    }
}
