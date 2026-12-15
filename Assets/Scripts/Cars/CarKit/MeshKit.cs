using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// One cross-section along +Z for <see cref="MeshKit.Loft"/>. Represents a rounded rectangle
    /// (or rounded trapezoid when <see cref="TopHalfWidth"/> differs from <see cref="HalfWidth"/>).
    /// </summary>
    public struct LoftSection
    {
        public float Z;
        public float HalfWidth;
        public float TopHalfWidth;
        public float BottomY;
        public float TopY;
        public float CornerRadius;

        public LoftSection(float z, float halfWidth, float bottomY, float topY, float cornerRadius)
        {
            Z = z;
            HalfWidth = halfWidth;
            TopHalfWidth = halfWidth;
            BottomY = bottomY;
            TopY = topY;
            CornerRadius = cornerRadius;
        }

        public LoftSection(float z, float bottomHalfWidth, float topHalfWidth, float bottomY, float topY, float cornerRadius)
        {
            Z = z;
            HalfWidth = bottomHalfWidth;
            TopHalfWidth = topHalfWidth;
            BottomY = bottomY;
            TopY = topY;
            CornerRadius = cornerRadius;
        }
    }

    /// <summary>
    /// One horizontal (XZ) rounded-rectangle cross-section along +Y for <see cref="MeshKit.Pillar"/>,
    /// used for body-coloured A/B/C cabin pillars.
    /// </summary>
    public struct PillarSection
    {
        public Vector3 Center;
        public float HalfX;
        public float HalfZ;
        public float CornerRadius;

        public PillarSection(Vector3 center, float halfX, float halfZ, float cornerRadius)
        {
            Center = center;
            HalfX = halfX;
            HalfZ = halfZ;
            CornerRadius = cornerRadius;
        }
    }

    /// <summary>One spanwise airfoil station along +X for <see cref="MeshKit.AirfoilWing"/>.</summary>
    public struct WingStation
    {
        public float X;
        public float Y;
        public float Z;
        public float Chord;
        public float Thickness;
        public float Camber;
        public float TwistDeg;

        public WingStation(float x, float y, float z, float chord, float thickness,
                           float camber = 0f, float twistDeg = 0f)
        {
            X = x;
            Y = y;
            Z = z;
            Chord = chord;
            Thickness = thickness;
            Camber = camber;
            TwistDeg = twistDeg;
        }
    }

    /// <summary>One arched upper-dome cross-section along +Z for <see cref="MeshKit.ArchLoft"/>.</summary>
    public struct ArchSection
    {
        public float Z;
        public float HalfWidth;
        public float BaseY;
        public float TopY;
        public float Power;

        public ArchSection(float z, float halfWidth, float baseY, float topY, float power = 1f)
        {
            Z = z;
            HalfWidth = halfWidth;
            BaseY = baseY;
            TopY = topY;
            Power = power;
        }
    }

    /// <summary>One longitudinal hull cross-section along +Z for <see cref="MeshKit.BoatHull"/>.</summary>
    public struct HullSection
    {
        public float Z;
        public float KeelY;
        public float ChineX;
        public float ChineY;
        public float SheerX;
        public float SheerY;
        public float DeckY;
        public float FlareBulge;
        public bool CrispStep;

        public HullSection(float z, float keelY, float chineX, float chineY,
                           float sheerX, float sheerY, float deckY,
                           float flareBulge = 0.025f, bool crispStep = false)
        {
            Z = z;
            KeelY = keelY;
            ChineX = chineX;
            ChineY = chineY;
            SheerX = sheerX;
            SheerY = sheerY;
            DeckY = deckY;
            FlareBulge = flareBulge;
            CrispStep = crispStep;
        }
    }

    /// <summary>Which surface region of a boat hull <see cref="MeshKit.BoatHull"/> generates.</summary>
    public enum HullRegion
    {
        FullClosed = 0,
        Topsides = 1,
        Bottom = 2,
        Deck = 3
    }

    /// <summary>
    /// Procedural mesh builders and shared mesh cache for the car kit. Every mesh is built from
    /// explicit vertices, smooth outward normals, and outward-wound triangles (UInt16 index format).
    /// </summary>
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh GetOrCreate(CarArchetype archetype, string part, Func<Mesh> builder)
        {
            string key = ((int)archetype) + ":" + part;
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = archetype + "_" + part;
                Cache[key] = mesh;
            }
            return mesh;
        }

        public static Mesh GetOrCreateShared(string part, Func<Mesh> builder)
        {
            string key = "S:" + part;
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "Shared_" + part;
                Cache[key] = mesh;
            }
            return mesh;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }

        // =====================================================================================
        //  LOFT — skin cross-sections along +Z with rounded end caps and smooth normals
        // =====================================================================================

        /// <summary>
        /// Skins a series of <see cref="LoftSection"/> cross-sections ordered along +Z (rear to front)
        /// into a closed mesh with smooth outward normals and rounded front/rear caps.
        /// <paramref name="pointsPerCorner"/> sets ring density (4 * pointsPerCorner points per ring;
        /// default 5 = 20 points/ring).
        /// </summary>
        public static Mesh Loft(LoftSection[] sections, int pointsPerCorner = 5,
                                float rearCapDepth = 0.12f, float frontCapDepth = 0.14f,
                                int capRings = 2)
        {
            if (sections == null || sections.Length < 2)
                return new Mesh();

            int cSegs = Mathf.Clamp(pointsPerCorner, 2, 8);
            int ringPts = cSegs * 4;
            int cRings = Mathf.Max(0, capRings);

            var allSections = new List<LoftSection>(sections.Length + cRings * 2);

            // Rear rounded cap rings (from closest-to-pole toward sections[0]).
            LoftSection first = sections[0];
            bool hasRearCap = rearCapDepth > 0.001f && cRings > 0;
            if (hasRearCap)
            {
                for (int c = cRings; c >= 1; c--)
                {
                    float u = c / (float)(cRings + 1);
                    float angle = u * (Mathf.PI * 0.5f);
                    float scale = Mathf.Cos(angle);
                    float dz = rearCapDepth * Mathf.Sin(angle);
                    allSections.Add(ScaleSection(first, first.Z - dz, scale));
                }
            }

            for (int i = 0; i < sections.Length; i++)
                allSections.Add(sections[i]);

            // Front rounded cap rings (from sections[last] toward front pole).
            LoftSection last = sections[sections.Length - 1];
            bool hasFrontCap = frontCapDepth > 0.001f && cRings > 0;
            if (hasFrontCap)
            {
                for (int c = 1; c <= cRings; c++)
                {
                    float u = c / (float)(cRings + 1);
                    float angle = u * (Mathf.PI * 0.5f);
                    float scale = Mathf.Cos(angle);
                    float dz = frontCapDepth * Mathf.Sin(angle);
                    allSections.Add(ScaleSection(last, last.Z + dz, scale));
                }
            }

            int ringCount = allSections.Count;
            int vertCount = ringCount * ringPts + 2; // +2 for rear and front cap poles
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            float minZ = first.Z - (hasRearCap ? rearCapDepth : 0f);
            float maxZ = last.Z + (hasFrontCap ? frontCapDepth : 0f);
            float zSpan = Mathf.Max(0.001f, maxZ - minZ);

            for (int s = 0; s < ringCount; s++)
            {
                SampleSection(allSections[s], cSegs, verts, s * ringPts);
                float v = (allSections[s].Z - minZ) / zSpan;
                for (int j = 0; j < ringPts; j++)
                    uvs[s * ringPts + j] = new Vector2(j / (float)ringPts, v);
            }

            int rearPoleIdx = ringCount * ringPts;
            int frontPoleIdx = rearPoleIdx + 1;
            verts[rearPoleIdx] = new Vector3(0f, (first.BottomY + first.TopY) * 0.5f,
                first.Z - (hasRearCap ? rearCapDepth : 0f));
            verts[frontPoleIdx] = new Vector3(0f, (last.BottomY + last.TopY) * 0.5f,
                last.Z + (hasFrontCap ? frontCapDepth : 0f));
            uvs[rearPoleIdx] = new Vector2(0.5f, 0f);
            uvs[frontPoleIdx] = new Vector2(0.5f, 1f);

            int sideQuads = (ringCount - 1) * ringPts;
            int triIndices = sideQuads * 6 + ringPts * 6;
            var tris = new int[triIndices];
            int t = 0;

            // Side skin: ring s (rear) to ring s+1 (front). Outward winding: (p00, p01, p11), (p00, p11, p10).
            for (int s = 0; s < ringCount - 1; s++)
            {
                int row0 = s * ringPts;
                int row1 = (s + 1) * ringPts;
                for (int j = 0; j < ringPts; j++)
                {
                    int jNext = (j + 1) % ringPts;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;

                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            // Rear end cap (outward -Z): (poleRear, ring0[j+1], ring0[j]).
            for (int j = 0; j < ringPts; j++)
            {
                int jNext = (j + 1) % ringPts;
                tris[t++] = rearPoleIdx;
                tris[t++] = jNext;
                tris[t++] = j;
            }

            // Front end cap (outward +Z): (poleFront, ringLast[j], ringLast[j+1]).
            int lastRow = (ringCount - 1) * ringPts;
            for (int j = 0; j < ringPts; j++)
            {
                int jNext = (j + 1) % ringPts;
                tris[t++] = frontPoleIdx;
                tris[t++] = lastRow + j;
                tris[t++] = lastRow + jNext;
            }

            return BuildMesh(verts, uvs, tris);
        }

        static LoftSection ScaleSection(LoftSection src, float newZ, float scale)
        {
            float midY = (src.BottomY + src.TopY) * 0.5f;
            float halfH = (src.TopY - src.BottomY) * 0.5f * scale;
            float hw = Mathf.Max(0.005f, src.HalfWidth * scale);
            float topHw = Mathf.Max(0.005f, (src.TopHalfWidth > 0f ? src.TopHalfWidth : src.HalfWidth) * scale);
            float r = Mathf.Max(0.002f, src.CornerRadius * scale);
            return new LoftSection(newZ, hw, topHw, midY - halfH, midY + halfH, r);
        }

        static void SampleSection(LoftSection sec, int cSegs, Vector3[] verts, int offset)
        {
            float hwBot = Mathf.Max(0.004f, sec.HalfWidth);
            float hwTop = sec.TopHalfWidth > 0f ? Mathf.Max(0.004f, sec.TopHalfWidth) : hwBot;
            float halfH = Mathf.Max(0.004f, (sec.TopY - sec.BottomY) * 0.5f);
            float r = Mathf.Clamp(sec.CornerRadius, 0.001f, Mathf.Min(Mathf.Min(hwBot, hwTop), halfH) * 0.96f);

            float topInnerX = hwTop - r;
            float botInnerX = hwBot - r;
            float topInnerY = sec.TopY - r;
            float botInnerY = sec.BottomY + r;
            float z = sec.Z;

            int idx = offset;
            float denom = Mathf.Max(1, cSegs - 1);

            // Corner 0: top-right (0 .. pi/2)
            for (int k = 0; k < cSegs; k++)
            {
                float a = (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(topInnerX + Mathf.Cos(a) * r, topInnerY + Mathf.Sin(a) * r, z);
            }
            // Corner 1: top-left (pi/2 .. pi)
            for (int k = 0; k < cSegs; k++)
            {
                float a = Mathf.PI * 0.5f + (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(-topInnerX + Mathf.Cos(a) * r, topInnerY + Mathf.Sin(a) * r, z);
            }
            // Corner 2: bottom-left (pi .. 3pi/2)
            for (int k = 0; k < cSegs; k++)
            {
                float a = Mathf.PI + (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(-botInnerX + Mathf.Cos(a) * r, botInnerY + Mathf.Sin(a) * r, z);
            }
            // Corner 3: bottom-right (3pi/2 .. 2pi)
            for (int k = 0; k < cSegs; k++)
            {
                float a = Mathf.PI * 1.5f + (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(botInnerX + Mathf.Cos(a) * r, botInnerY + Mathf.Sin(a) * r, z);
            }
        }

        // =====================================================================================
        //  LATHE — revolve a 2D (x, radius) profile around the X axis
        // =====================================================================================

        /// <summary>
        /// Revolves a 2D profile around the X axis (<c>p.x</c> = position along X, <c>p.y</c> = radius >= 0).
        /// Walk the profile so the outward surface normal sits to the LEFT of travel (e.g., from (-w, 0) up
        /// to (-w, R), across to (+w, R), down to (+w, 0)). Duplicate consecutive points to form crisp
        /// normal creases; use <paramref name="treadAmp"/> and <paramref name="treadLugs"/> for knobbly tyres.
        /// </summary>
        public static Mesh Lathe(Vector2[] profile, int segments = 24,
                                 float treadAmp = 0f, int treadLugs = 0, float treadMinRadius = 0f)
        {
            if (profile == null || profile.Length < 2)
                return new Mesh();

            int segs = Mathf.Clamp(segments, 6, 48);
            int pCount = profile.Length;

            // Identify pole rings (r <= epsilon) so poles use a single shared vertex.
            var ringStart = new int[pCount];
            var isPole = new bool[pCount];
            int vertCount = 0;
            for (int i = 0; i < pCount; i++)
            {
                ringStart[i] = vertCount;
                bool pole = profile[i].y <= 1e-4f;
                isPole[i] = pole;
                vertCount += pole ? 1 : segs;
            }

            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            float invP = 1f / Mathf.Max(1, pCount - 1);

            for (int i = 0; i < pCount; i++)
            {
                float px = profile[i].x;
                float pr = Mathf.Max(0f, profile[i].y);
                float v = i * invP;

                if (isPole[i])
                {
                    verts[ringStart[i]] = new Vector3(px, 0f, 0f);
                    uvs[ringStart[i]] = new Vector2(0.5f, v);
                    continue;
                }

                bool applyTread = treadAmp > 0f && treadLugs > 0 && pr >= treadMinRadius;
                for (int j = 0; j < segs; j++)
                {
                    float theta = (j / (float)segs) * (Mathf.PI * 2f);
                    float r = pr;
                    if (applyTread)
                    {
                        float wave = Mathf.Cos(theta * treadLugs);
                        r += wave > 0f ? treadAmp * wave : -treadAmp * 0.25f;
                    }
                    verts[ringStart[i] + j] = new Vector3(px, r * Mathf.Cos(theta), r * Mathf.Sin(theta));
                    uvs[ringStart[i] + j] = new Vector2(j / (float)segs, v);
                }
            }

            var tris = new List<int>(pCount * segs * 6);
            for (int i = 0; i < pCount - 1; i++)
            {
                // Skip coincident duplicate profile points (they act as intentional crease splits).
                if ((profile[i + 1] - profile[i]).sqrMagnitude < 1e-10f)
                    continue;

                bool p0 = isPole[i];
                bool p1 = isPole[i + 1];
                if (p0 && p1) continue;

                int r0 = ringStart[i];
                int r1 = ringStart[i + 1];

                if (p0)
                {
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        tris.Add(r0);
                        tris.Add(r1 + jNext);
                        tris.Add(r1 + j);
                    }
                }
                else if (p1)
                {
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        tris.Add(r0 + j);
                        tris.Add(r0 + jNext);
                        tris.Add(r1);
                    }
                }
                else
                {
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        int a00 = r0 + j;
                        int a01 = r0 + jNext;
                        int a10 = r1 + j;
                        int a11 = r1 + jNext;

                        tris.Add(a00); tris.Add(a01); tris.Add(a11);
                        tris.Add(a00); tris.Add(a11); tris.Add(a10);
                    }
                }
            }

            return BuildMesh(verts, uvs, tris.ToArray());
        }

        // =====================================================================================
        //  ROUNDED BOX — bevelled box with exact analytical smooth normals
        // =====================================================================================

        static readonly Vector3[] FaceU =
        {
            Vector3.up,      // +X
            Vector3.forward, // -X
            Vector3.forward, // +Y
            Vector3.right,   // -Y
            Vector3.right,   // +Z
            Vector3.up       // -Z
        };

        static readonly Vector3[] FaceV =
        {
            Vector3.forward, // +X
            Vector3.up,      // -X
            Vector3.right,   // +Y
            Vector3.forward, // -Y
            Vector3.up,      // +Z
            Vector3.right    // -Z
        };

        static readonly Vector3[] FaceW =
        {
            Vector3.right,   // +X
            Vector3.left,    // -X
            Vector3.up,      // +Y
            Vector3.down,    // -Y
            Vector3.forward, // +Z
            Vector3.back     // -Z
        };

        /// <summary>
        /// Builds a bevelled box centred at the origin with smooth outward normals.
        /// <paramref name="bevelSteps"/> = 1 gives 108 triangles (crisp bevel for small trim);
        /// 2 gives 300 triangles (silky smooth for hero bumpers and spoilers).
        /// </summary>
        public static Mesh RoundedBox(Vector3 size, float radius, int bevelSteps = 1)
        {
            float hx = Mathf.Max(0.005f, size.x * 0.5f);
            float hy = Mathf.Max(0.005f, size.y * 0.5f);
            float hz = Mathf.Max(0.005f, size.z * 0.5f);
            float r = Mathf.Clamp(radius, 0.001f, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.96f);

            float ix = hx - r;
            float iy = hy - r;
            float iz = hz - r;

            int b = Mathf.Clamp(bevelSteps, 1, 4);
            int k = b * 2 + 2; // vertices per face edge
            int quadsPerAxis = k - 1;

            int vertsPerFace = k * k;
            int totalVerts = 6 * vertsPerFace;
            int totalTris = 6 * quadsPerAxis * quadsPerAxis * 6;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var uvs = new Vector2[totalVerts];
            var tris = new int[totalTris];

            // Precompute tangent-spaced bevel offsets for even angular corner steps.
            var dirTable = new float[k];
            var coreSign = new float[k];
            for (int i = 0; i < k; i++)
            {
                if (i <= b)
                {
                    float frac = (b - i) / (float)b;
                    dirTable[i] = -Mathf.Tan(frac * (Mathf.PI * 0.25f));
                    coreSign[i] = -1f;
                }
                else
                {
                    float frac = (i - (b + 1)) / (float)b;
                    dirTable[i] = Mathf.Tan(frac * (Mathf.PI * 0.25f));
                    coreSign[i] = 1f;
                }
            }

            int vIdx = 0;
            int tIdx = 0;
            float invQ = 1f / quadsPerAxis;

            for (int f = 0; f < 6; f++)
            {
                Vector3 axU = FaceU[f];
                Vector3 axV = FaceV[f];
                Vector3 axW = FaceW[f];
                int faceBase = vIdx;

                for (int iv = 0; iv < k; iv++)
                {
                    for (int iu = 0; iu < k; iu++)
                    {
                        Vector3 core = axU * coreSign[iu] + axV * coreSign[iv] + axW;
                        core.x *= ix;
                        core.y *= iy;
                        core.z *= iz;

                        Vector3 n = (axU * dirTable[iu] + axV * dirTable[iv] + axW).normalized;
                        verts[vIdx] = core + n * r;
                        norms[vIdx] = n;
                        uvs[vIdx] = new Vector2(iu * invQ, iv * invQ);
                        vIdx++;
                    }
                }

                for (int iv = 0; iv < quadsPerAxis; iv++)
                {
                    for (int iu = 0; iu < quadsPerAxis; iu++)
                    {
                        int p00 = faceBase + iv * k + iu;
                        int p10 = p00 + 1;
                        int p01 = p00 + k;
                        int p11 = p01 + 1;

                        tris[tIdx++] = p00; tris[tIdx++] = p10; tris[tIdx++] = p11;
                        tris[tIdx++] = p00; tris[tIdx++] = p11; tris[tIdx++] = p01;
                    }
                }
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Cheap 12-triangle box with flat outward normals for recessed dark panels, undertrays and small bars.
        /// </summary>
        public static Mesh Box(Vector3 size)
        {
            float hx = Mathf.Max(0.004f, size.x * 0.5f);
            float hy = Mathf.Max(0.004f, size.y * 0.5f);
            float hz = Mathf.Max(0.004f, size.z * 0.5f);

            var verts = new Vector3[24];
            var norms = new Vector3[24];
            var uvs = new Vector2[24];
            var tris = new int[36];

            int v = 0;
            int t = 0;
            for (int f = 0; f < 6; f++)
            {
                Vector3 u = FaceU[f];
                Vector3 vv = FaceV[f];
                Vector3 w = FaceW[f];
                int b = v;

                for (int iv = 0; iv < 2; iv++)
                {
                    float sv = iv == 0 ? -1f : 1f;
                    for (int iu = 0; iu < 2; iu++)
                    {
                        float su = iu == 0 ? -1f : 1f;
                        Vector3 p = u * su + vv * sv + w;
                        verts[v] = new Vector3(p.x * hx, p.y * hy, p.z * hz);
                        norms[v] = w;
                        uvs[v] = new Vector2(iu, iv);
                        v++;
                    }
                }

                tris[t++] = b + 0; tris[t++] = b + 1; tris[t++] = b + 3;
                tris[t++] = b + 0; tris[t++] = b + 3; tris[t++] = b + 2;
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  TUBE & RIBBON — swept circular tubes (roll cages, springs, exhausts) & racing stripes
        // =====================================================================================

        /// <summary>
        /// Sweeps a circular cross-section along <paramref name="points"/> using parallel-transport
        /// frames so roll cages, helical springs and curved exhaust pipes never pinch or twist.
        /// </summary>
        public static Mesh Tube(Vector3[] points, float radius, int radialSegs = 8, bool closedCaps = true)
        {
            return EllipticalTube(points, radius, radius, radialSegs, closedCaps);
        }

        /// <summary>
        /// Sweeps an elliptical cross-section (<paramref name="radiusN"/> along the parallel-transport
        /// normal, <paramref name="radiusB"/> along the binormal) along <paramref name="points"/>.
        /// For planar YZ curves such as wheel arches, <paramref name="radiusN"/> controls lateral X flare
        /// width and <paramref name="radiusB"/> controls radial/vertical thickness.
        /// </summary>
        public static Mesh EllipticalTube(Vector3[] points, float radiusN, float radiusB,
                                          int radialSegs = 8, bool closedCaps = true)
        {
            if (points == null || points.Length < 2)
                return new Mesh();

            int pCount = points.Length;
            int segs = Mathf.Clamp(radialSegs, 4, 24);

            // Compute smooth tangents and parallel-transport frames.
            var tangents = new Vector3[pCount];
            for (int i = 0; i < pCount; i++)
            {
                Vector3 dir;
                if (i == 0) dir = points[1] - points[0];
                else if (i == pCount - 1) dir = points[pCount - 1] - points[pCount - 2];
                else dir = points[i + 1] - points[i - 1];
                tangents[i] = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;
            }

            var normals = new Vector3[pCount];
            var binormals = new Vector3[pCount];
            Vector3 refUp = Mathf.Abs(Vector3.Dot(tangents[0], Vector3.up)) > 0.92f ? Vector3.right : Vector3.up;
            normals[0] = Vector3.Cross(refUp, tangents[0]).normalized;
            binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

            for (int i = 1; i < pCount; i++)
            {
                Quaternion rot = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);
                Vector3 n = rot * normals[i - 1];
                n = (n - tangents[i] * Vector3.Dot(n, tangents[i]));
                normals[i] = n.sqrMagnitude > 1e-8f ? n.normalized : normals[i - 1];
                binormals[i] = Vector3.Cross(tangents[i], normals[i]).normalized;
            }

            int vertCount = pCount * segs + (closedCaps ? 2 : 0);
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            float invP = 1f / (pCount - 1);

            for (int i = 0; i < pCount; i++)
            {
                Vector3 c = points[i];
                Vector3 n = normals[i];
                Vector3 b = binormals[i];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    Vector3 offset = n * (Mathf.Cos(a) * radiusN) + b * (Mathf.Sin(a) * radiusB);
                    verts[i * segs + j] = c + offset;
                    uvs[i * segs + j] = new Vector2(j / (float)segs, i * invP);
                }
            }

            int triCount = (pCount - 1) * segs * 6 + (closedCaps ? segs * 6 : 0);
            var tris = new int[triCount];
            int t = 0;

            for (int i = 0; i < pCount - 1; i++)
            {
                int r0 = i * segs;
                int r1 = (i + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    int a00 = r0 + j;
                    int a01 = r0 + jNext;
                    int a10 = r1 + j;
                    int a11 = r1 + jNext;

                    tris[t++] = a00; tris[t++] = a01; tris[t++] = a11;
                    tris[t++] = a00; tris[t++] = a11; tris[t++] = a10;
                }
            }

            if (closedCaps)
            {
                float capPush = Mathf.Min(radiusN, radiusB) * 0.45f;
                int startPole = pCount * segs;
                int endPole = startPole + 1;
                verts[startPole] = points[0] - tangents[0] * capPush;
                verts[endPole] = points[pCount - 1] + tangents[pCount - 1] * capPush;
                uvs[startPole] = new Vector2(0.5f, 0f);
                uvs[endPole] = new Vector2(0.5f, 1f);

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    tris[t++] = startPole;
                    tris[t++] = jNext;
                    tris[t++] = j;
                }

                int lastRow = (pCount - 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    tris[t++] = endPole;
                    tris[t++] = lastRow + j;
                    tris[t++] = lastRow + jNext;
                }
            }

            return BuildMesh(verts, uvs, tris);
        }

        // =====================================================================================
        //  PILLAR & CURVED PANEL — vertical cabin pillars and inset curved glass panes
        // =====================================================================================

        /// <summary>
        /// Skins horizontal rounded-rectangle cross-sections ordered bottom-to-top along +Y into a
        /// closed pillar mesh with smooth outward normals. Ideal for raked A/B/C roof pillars whose
        /// ends tuck cleanly into the beltline and roof.
        /// </summary>
        public static Mesh Pillar(PillarSection[] sections, int pointsPerCorner = 3)
        {
            if (sections == null || sections.Length < 2)
                return new Mesh();

            int cSegs = Mathf.Clamp(pointsPerCorner, 2, 6);
            int ringPts = cSegs * 4;
            int ringCount = sections.Length;

            int vertCount = ringCount * ringPts + 2;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            float invR = 1f / (ringCount - 1);

            for (int s = 0; s < ringCount; s++)
            {
                SamplePillarSection(sections[s], cSegs, verts, s * ringPts);
                float v = s * invR;
                for (int j = 0; j < ringPts; j++)
                    uvs[s * ringPts + j] = new Vector2(j / (float)ringPts, v);
            }

            int botPole = ringCount * ringPts;
            int topPole = botPole + 1;
            verts[botPole] = sections[0].Center;
            verts[topPole] = sections[ringCount - 1].Center;
            uvs[botPole] = new Vector2(0.5f, 0f);
            uvs[topPole] = new Vector2(0.5f, 1f);

            int sideQuads = (ringCount - 1) * ringPts;
            var tris = new int[sideQuads * 6 + ringPts * 6];
            int t = 0;

            for (int s = 0; s < ringCount - 1; s++)
            {
                int row0 = s * ringPts;
                int row1 = (s + 1) * ringPts;
                for (int j = 0; j < ringPts; j++)
                {
                    int jNext = (j + 1) % ringPts;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;

                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            // Bottom cap (-Y outward)
            for (int j = 0; j < ringPts; j++)
            {
                int jNext = (j + 1) % ringPts;
                tris[t++] = botPole;
                tris[t++] = jNext;
                tris[t++] = j;
            }

            // Top cap (+Y outward)
            int lastRow = (ringCount - 1) * ringPts;
            for (int j = 0; j < ringPts; j++)
            {
                int jNext = (j + 1) % ringPts;
                tris[t++] = topPole;
                tris[t++] = lastRow + j;
                tris[t++] = lastRow + jNext;
            }

            return BuildMesh(verts, uvs, tris);
        }

        static void SamplePillarSection(PillarSection sec, int cSegs, Vector3[] verts, int offset)
        {
            float hx = Mathf.Max(0.004f, sec.HalfX);
            float hz = Mathf.Max(0.004f, sec.HalfZ);
            float r = Mathf.Clamp(sec.CornerRadius, 0.001f, Mathf.Min(hx, hz) * 0.96f);

            float ix = hx - r;
            float iz = hz - r;
            float cx = sec.Center.x;
            float cy = sec.Center.y;
            float cz = sec.Center.z;

            int idx = offset;
            float denom = Mathf.Max(1, cSegs - 1);

            // Walk around XZ so Cross(dRing, +Y) points radially outward: x = +cos(a), z = -sin(a).
            // Corner 0: (+X, -Z), 0 .. pi/2
            for (int k = 0; k < cSegs; k++)
            {
                float a = (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(cx + ix + Mathf.Cos(a) * r, cy, cz - iz - Mathf.Sin(a) * r);
            }
            // Corner 1: (-X, -Z), pi/2 .. pi
            for (int k = 0; k < cSegs; k++)
            {
                float a = Mathf.PI * 0.5f + (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(cx - ix + Mathf.Cos(a) * r, cy, cz - iz - Mathf.Sin(a) * r);
            }
            // Corner 2: (-X, +Z), pi .. 3pi/2
            for (int k = 0; k < cSegs; k++)
            {
                float a = Mathf.PI + (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(cx - ix + Mathf.Cos(a) * r, cy, cz + iz - Mathf.Sin(a) * r);
            }
            // Corner 3: (+X, +Z), 3pi/2 .. 2pi
            for (int k = 0; k < cSegs; k++)
            {
                float a = Mathf.PI * 1.5f + (k / denom) * (Mathf.PI * 0.5f);
                verts[idx++] = new Vector3(cx + ix + Mathf.Cos(a) * r, cy, cz + iz - Mathf.Sin(a) * r);
            }
        }

        /// <summary>
        /// Builds a single-sided outward-facing curved bilinear glass panel spanning four corner
        /// points (ordered so Cross(botRight - botLeft, topLeft - botLeft) points outward), bowed
        /// smoothly along <paramref name="bowDir"/> to catch sky reflections.
        /// </summary>
        public static Mesh CurvedPanel(Vector3 botLeft, Vector3 botRight, Vector3 topRight, Vector3 topLeft,
                                       Vector3 bowDir, float bowU, float bowV = 0f, int segsU = 4, int segsV = 2)
        {
            int su = Mathf.Clamp(segsU, 1, 12);
            int sv = Mathf.Clamp(segsV, 1, 8);
            int cols = su + 1;
            int rows = sv + 1;

            Vector3 dir = bowDir.sqrMagnitude > 1e-8f ? bowDir.normalized : Vector3.forward;

            var verts = new Vector3[cols * rows];
            var uvs = new Vector2[cols * rows];

            for (int iv = 0; iv < rows; iv++)
            {
                float v = iv / (float)sv;
                float sinV = Mathf.Sin(v * Mathf.PI);
                for (int iu = 0; iu < cols; iu++)
                {
                    float u = iu / (float)su;
                    Vector3 bot = Vector3.Lerp(botLeft, botRight, u);
                    Vector3 top = Vector3.Lerp(topLeft, topRight, u);
                    float bow = Mathf.Sin(u * Mathf.PI) * bowU + sinV * bowV;
                    int idx = iv * cols + iu;
                    verts[idx] = Vector3.Lerp(bot, top, v) + dir * bow;
                    uvs[idx] = new Vector2(u, v);
                }
            }

            var tris = new int[su * sv * 6];
            int t = 0;
            for (int iv = 0; iv < sv; iv++)
            {
                for (int iu = 0; iu < su; iu++)
                {
                    int p00 = iv * cols + iu;
                    int p10 = p00 + 1;
                    int p01 = p00 + cols;
                    int p11 = p01 + 1;

                    tris[t++] = p00; tris[t++] = p10; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p01;
                }
            }

            return BuildMesh(verts, uvs, tris);
        }

        /// <summary>
        /// Builds a thin closed racing-stripe ribbon hugging a series of (z, topY) points along +Z
        /// at a given X offset. Sits proud of the loft surface to avoid z-fighting.
        /// </summary>
        public static Mesh Stripe(Vector2[] zyPoints, float centerX, float halfWidth, float thickness = 0.014f)
        {
            if (zyPoints == null || zyPoints.Length < 2)
                return new Mesh();

            int n = zyPoints.Length;
            // 4-point cross-section per station (top-right, top-left, bot-left, bot-right), closed at ends.
            var verts = new Vector3[n * 4];
            var uvs = new Vector2[n * 4];
            float invN = 1f / (n - 1);

            for (int i = 0; i < n; i++)
            {
                float z = zyPoints[i].x;
                float topY = zyPoints[i].y;
                float botY = topY - thickness;
                float xL = centerX - halfWidth;
                float xR = centerX + halfWidth;

                int b = i * 4;
                verts[b + 0] = new Vector3(xR, topY, z);
                verts[b + 1] = new Vector3(xL, topY, z);
                verts[b + 2] = new Vector3(xL, botY, z);
                verts[b + 3] = new Vector3(xR, botY, z);

                float v = i * invN;
                uvs[b + 0] = new Vector2(1f, v);
                uvs[b + 1] = new Vector2(0f, v);
                uvs[b + 2] = new Vector2(0f, v);
                uvs[b + 3] = new Vector2(1f, v);
            }

            var tris = new List<int>((n - 1) * 4 * 6 + 12);
            for (int i = 0; i < n - 1; i++)
            {
                int r0 = i * 4;
                int r1 = (i + 1) * 4;
                for (int j = 0; j < 4; j++)
                {
                    int jNext = (j + 1) % 4;
                    int p00 = r0 + j;
                    int p01 = r0 + jNext;
                    int p10 = r1 + j;
                    int p11 = r1 + jNext;

                    tris.Add(p00); tris.Add(p01); tris.Add(p11);
                    tris.Add(p00); tris.Add(p11); tris.Add(p10);
                }
            }

            // Rear end quad (outward -Z): 0, 3, 2, 1
            tris.Add(0); tris.Add(3); tris.Add(2);
            tris.Add(0); tris.Add(2); tris.Add(1);

            // Front end quad (outward +Z)
            int e = (n - 1) * 4;
            tris.Add(e + 0); tris.Add(e + 1); tris.Add(e + 2);
            tris.Add(e + 0); tris.Add(e + 2); tris.Add(e + 3);

            return BuildMesh(verts, uvs, tris.ToArray());
        }

        // =====================================================================================
        //  AIRFOIL WING — NACA-style tapered wing, tailplane, fin or propeller blade along +X
        // =====================================================================================

        /// <summary>
        /// Sweeps a tapered, cambered airfoil along +X (stations must have monotonically increasing X)
        /// with optional rounded root/tip caps. Rotate (0, 0, 90) for vertical tail fins.
        /// </summary>
        public static Mesh AirfoilWing(WingStation[] stations, int profileSegs = 14,
                                       float rootCapDepth = 0f, float tipCapDepth = 0.08f, int capRings = 2)
        {
            if (stations == null || stations.Length < 2)
                return new Mesh();

            int ringPts = Mathf.Clamp(profileSegs, 6, 28);
            int cRings = Mathf.Max(0, capRings);
            var all = new List<WingStation>(stations.Length + cRings * 2);

            WingStation first = stations[0];
            bool hasRootCap = rootCapDepth > 0.001f && cRings > 0;
            if (hasRootCap)
            {
                for (int c = cRings; c >= 1; c--)
                {
                    float frac = c / (float)(cRings + 1);
                    float ang = frac * (Mathf.PI * 0.5f);
                    float sc = Mathf.Cos(ang);
                    float dx = rootCapDepth * Mathf.Sin(ang);
                    all.Add(new WingStation(first.X - dx, first.Y, first.Z,
                        Mathf.Max(0.01f, first.Chord * sc),
                        Mathf.Max(0.006f, first.Thickness * sc),
                        first.Camber * sc, first.TwistDeg));
                }
            }

            for (int idx = 0; idx < stations.Length; idx++)
                all.Add(stations[idx]);

            WingStation last = stations[stations.Length - 1];
            bool hasTipCap = tipCapDepth > 0.001f && cRings > 0;
            if (hasTipCap)
            {
                for (int c = 1; c <= cRings; c++)
                {
                    float frac = c / (float)(cRings + 1);
                    float ang = frac * (Mathf.PI * 0.5f);
                    float sc = Mathf.Cos(ang);
                    float dx = tipCapDepth * Mathf.Sin(ang);
                    all.Add(new WingStation(last.X + dx, last.Y, last.Z,
                        Mathf.Max(0.01f, last.Chord * sc),
                        Mathf.Max(0.006f, last.Thickness * sc),
                        last.Camber * sc, last.TwistDeg));
                }
            }

            int ringCount = all.Count;
            var verts = new Vector3[ringCount * ringPts + 2];
            var uvs = new Vector2[ringCount * ringPts + 2];

            float minX = first.X - (hasRootCap ? rootCapDepth : 0f);
            float maxX = last.X + (hasTipCap ? tipCapDepth : 0f);
            float xSpan = Mathf.Max(0.001f, maxX - minX);

            for (int s = 0; s < ringCount; s++)
            {
                WingStation st = all[s];
                float v = (st.X - minX) / xSpan;
                float twistRad = st.TwistDeg * Mathf.Deg2Rad;
                float cosT = Mathf.Cos(twistRad);
                float sinT = Mathf.Sin(twistRad);
                int rowBase = s * ringPts;

                for (int j = 0; j < ringPts; j++)
                {
                    float u = (j / (float)ringPts) * (Mathf.PI * 2f);
                    float sCoord = 0.5f * (1f - Mathf.Cos(u));
                    float dzLocal = (sCoord - 0.5f) * st.Chord;
                    float env = 0.42f + 0.78f * Mathf.Sqrt(Mathf.Clamp01(sCoord));
                    float camberY = st.Camber * (4f * sCoord * (1f - sCoord));
                    float dyLocal = 0.5f * st.Thickness * Mathf.Sin(u) * env + camberY;

                    float zRot = dzLocal * cosT - dyLocal * sinT;
                    float yRot = dzLocal * sinT + dyLocal * cosT;

                    verts[rowBase + j] = new Vector3(st.X, st.Y + yRot, st.Z + zRot);
                    uvs[rowBase + j] = new Vector2(j / (float)ringPts, v);
                }
            }

            int startPole = ringCount * ringPts;
            int endPole = startPole + 1;
            verts[startPole] = new Vector3(first.X - (hasRootCap ? rootCapDepth : 0f), first.Y, first.Z);
            verts[endPole] = new Vector3(last.X + (hasTipCap ? tipCapDepth : 0f), last.Y, last.Z);
            uvs[startPole] = new Vector2(0.5f, 0f);
            uvs[endPole] = new Vector2(0.5f, 1f);

            var tris = new int[(ringCount - 1) * ringPts * 6 + ringPts * 6];
            int t = 0;

            for (int s = 0; s < ringCount - 1; s++)
            {
                int row0 = s * ringPts;
                int row1 = (s + 1) * ringPts;
                for (int j = 0; j < ringPts; j++)
                {
                    int jNext = (j + 1) % ringPts;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;

                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            for (int j = 0; j < ringPts; j++)
            {
                int jNext = (j + 1) % ringPts;
                tris[t++] = startPole;
                tris[t++] = jNext;
                tris[t++] = j;
            }

            int lastRow = (ringCount - 1) * ringPts;
            for (int j = 0; j < ringPts; j++)
            {
                int jNext = (j + 1) % ringPts;
                tris[t++] = endPole;
                tris[t++] = lastRow + j;
                tris[t++] = lastRow + jNext;
            }

            return BuildMesh(verts, uvs, tris);
        }

        // =====================================================================================
        //  ARCH LOFT — smooth semi-elliptical dome loft for bubble canopies & sleek fairings
        // =====================================================================================

        /// <summary>
        /// Skins arched upper-dome sections ordered along +Z with smooth rounded front/rear dome caps.
        /// Set <paramref name="closeBottom"/> false for transparent canopies sitting over an opaque deck.
        /// </summary>
        public static Mesh ArchLoft(ArchSection[] sections, int arcSegs = 12,
                                    float rearCapDepth = 0.10f, float frontCapDepth = 0.10f,
                                    int capRings = 2, bool closeBottom = false)
        {
            if (sections == null || sections.Length < 2)
                return new Mesh();

            int segs = Mathf.Clamp(arcSegs, 4, 24);
            int ptsPerRing = segs + 1;
            int cRings = Mathf.Max(0, capRings);
            var all = new List<ArchSection>(sections.Length + cRings * 2);

            ArchSection first = sections[0];
            bool hasRear = rearCapDepth > 0.001f && cRings > 0;
            if (hasRear)
            {
                for (int c = cRings; c >= 1; c--)
                {
                    float frac = c / (float)(cRings + 1);
                    float ang = frac * (Mathf.PI * 0.5f);
                    float sc = Mathf.Cos(ang);
                    float dz = rearCapDepth * Mathf.Sin(ang);
                    float h = Mathf.Max(0.005f, (first.TopY - first.BaseY) * sc);
                    all.Add(new ArchSection(first.Z - dz, Mathf.Max(0.005f, first.HalfWidth * sc),
                        first.BaseY, first.BaseY + h, first.Power));
                }
            }

            for (int idx = 0; idx < sections.Length; idx++)
                all.Add(sections[idx]);

            ArchSection last = sections[sections.Length - 1];
            bool hasFront = frontCapDepth > 0.001f && cRings > 0;
            if (hasFront)
            {
                for (int c = 1; c <= cRings; c++)
                {
                    float frac = c / (float)(cRings + 1);
                    float ang = frac * (Mathf.PI * 0.5f);
                    float sc = Mathf.Cos(ang);
                    float dz = frontCapDepth * Mathf.Sin(ang);
                    float h = Mathf.Max(0.005f, (last.TopY - last.BaseY) * sc);
                    all.Add(new ArchSection(last.Z + dz, Mathf.Max(0.005f, last.HalfWidth * sc),
                        last.BaseY, last.BaseY + h, last.Power));
                }
            }

            int ringCount = all.Count;
            var verts = new Vector3[ringCount * ptsPerRing + 2];
            var uvs = new Vector2[ringCount * ptsPerRing + 2];

            float minZ = first.Z - (hasRear ? rearCapDepth : 0f);
            float maxZ = last.Z + (hasFront ? frontCapDepth : 0f);
            float zSpan = Mathf.Max(0.001f, maxZ - minZ);

            for (int s = 0; s < ringCount; s++)
            {
                ArchSection sec = all[s];
                float v = (sec.Z - minZ) / zSpan;
                float hw = Mathf.Max(0.004f, sec.HalfWidth);
                float h = Mathf.Max(0.004f, sec.TopY - sec.BaseY);
                float pwr = sec.Power > 0.05f ? sec.Power : 1f;
                int rowBase = s * ptsPerRing;

                for (int j = 0; j < ptsPerRing; j++)
                {
                    float ang = (j / (float)segs) * Mathf.PI;
                    float cx = Mathf.Cos(ang);
                    float sy = Mathf.Sin(ang);
                    float px = (cx >= 0f ? 1f : -1f) * Mathf.Pow(Mathf.Abs(cx), pwr) * hw;
                    float py = sec.BaseY + Mathf.Pow(Mathf.Max(0f, sy), pwr) * h;

                    verts[rowBase + j] = new Vector3(px, py, sec.Z);
                    uvs[rowBase + j] = new Vector2(j / (float)segs, v);
                }
            }

            int rearPole = ringCount * ptsPerRing;
            int frontPole = rearPole + 1;
            verts[rearPole] = new Vector3(0f, first.BaseY, first.Z - (hasRear ? rearCapDepth : 0f));
            verts[frontPole] = new Vector3(0f, last.BaseY, last.Z + (hasFront ? frontCapDepth : 0f));
            uvs[rearPole] = new Vector2(0.5f, 0f);
            uvs[frontPole] = new Vector2(0.5f, 1f);

            var tris = new List<int>((ringCount - 1) * segs * 6 + segs * 6 + (closeBottom ? ringCount * 6 : 0));

            for (int s = 0; s < ringCount - 1; s++)
            {
                int row0 = s * ptsPerRing;
                int row1 = (s + 1) * ptsPerRing;
                for (int j = 0; j < segs; j++)
                {
                    int p00 = row0 + j;
                    int p01 = row0 + j + 1;
                    int p10 = row1 + j;
                    int p11 = row1 + j + 1;

                    tris.Add(p00); tris.Add(p01); tris.Add(p11);
                    tris.Add(p00); tris.Add(p11); tris.Add(p10);
                }
            }

            for (int j = 0; j < segs; j++)
            {
                tris.Add(rearPole);
                tris.Add(j + 1);
                tris.Add(j);
            }

            int lastRow = (ringCount - 1) * ptsPerRing;
            for (int j = 0; j < segs; j++)
            {
                tris.Add(frontPole);
                tris.Add(lastRow + j);
                tris.Add(lastRow + j + 1);
            }

            if (closeBottom)
            {
                tris.Add(rearPole); tris.Add(0); tris.Add(segs);
                for (int s = 0; s < ringCount - 1; s++)
                {
                    int r0 = s * ptsPerRing;
                    int r1 = (s + 1) * ptsPerRing;
                    tris.Add(r0); tris.Add(r1); tris.Add(r1 + segs);
                    tris.Add(r0); tris.Add(r1 + segs); tris.Add(r0 + segs);
                }
                tris.Add(frontPole); tris.Add(lastRow + segs); tris.Add(lastRow);
            }

            return BuildMesh(verts, uvs, tris.ToArray());
        }

        // =====================================================================================
        //  BOAT HULL — sharp-bow V-hull with crisp chine, flared topsides, steps & crowned deck
        // =====================================================================================

        /// <summary>
        /// Builds a boat or speedboat hull (or one paintable region of it) from ordered rear-to-front
        /// <see cref="HullSection"/> stations. Splits vertices along keel, chine, sheer and
        /// <see cref="HullSection.CrispStep"/> stations so nautical creases catch crisp highlights.
        /// </summary>
        public static Mesh BoatHull(HullSection[] sections, HullRegion region = HullRegion.FullClosed)
        {
            if (sections == null || sections.Length < 2)
                return new Mesh();

            int n = sections.Length;
            var verts = new List<Vector3>(n * 24);
            var uvs = new List<Vector2>(n * 24);
            var tris = new List<int>(n * 72);

            float minZ = sections[0].Z;
            float zSpan = Mathf.Max(0.001f, sections[n - 1].Z - minZ);

            bool doBottom = region == HullRegion.FullClosed || region == HullRegion.Bottom;
            bool doTopsides = region == HullRegion.FullClosed || region == HullRegion.Topsides;
            bool doDeck = region == HullRegion.FullClosed || region == HullRegion.Deck;

            if (doBottom)
            {
                const int bCols = 3;
                var stbdBot = new Vector3[n, bCols];
                var portBot = new Vector3[n, bCols];

                for (int s = 0; s < n; s++)
                {
                    HullSection h = sections[s];
                    float cx = Mathf.Max(0.002f, h.ChineX);
                    for (int u = 0; u < bCols; u++)
                    {
                        float f = u / (float)(bCols - 1);
                        float yCurve = Mathf.Lerp(h.KeelY, h.ChineY, Mathf.Pow(f, 1.08f));
                        stbdBot[s, u] = new Vector3(cx * f, yCurve, h.Z);

                        float pf = 1f - f;
                        float pyCurve = Mathf.Lerp(h.KeelY, h.ChineY, Mathf.Pow(pf, 1.08f));
                        portBot[s, u] = new Vector3(-cx * pf, pyCurve, h.Z);
                    }
                }

                EmitHullStrip(verts, uvs, tris, stbdBot, sections, minZ, zSpan);
                EmitHullStrip(verts, uvs, tris, portBot, sections, minZ, zSpan);

                // Lower transom (-Z outward).
                HullSection t0 = sections[0];
                int tb = verts.Count;
                verts.Add(new Vector3(0f, t0.KeelY, t0.Z));
                verts.Add(new Vector3(-Mathf.Max(0.002f, t0.ChineX), t0.ChineY, t0.Z));
                verts.Add(new Vector3( Mathf.Max(0.002f, t0.ChineX), t0.ChineY, t0.Z));
                uvs.Add(new Vector2(0.5f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                tris.Add(tb); tris.Add(tb + 1); tris.Add(tb + 2);
            }

            if (doTopsides)
            {
                const int tCols = 4;
                var stbdTop = new Vector3[n, tCols];
                var portTop = new Vector3[n, tCols];

                for (int s = 0; s < n; s++)
                {
                    HullSection h = sections[s];
                    float cx = Mathf.Max(0.002f, h.ChineX);
                    float sx = Mathf.Max(0.002f, h.SheerX);
                    for (int u = 0; u < tCols; u++)
                    {
                        float f = u / (float)(tCols - 1);
                        float bulge = Mathf.Sin(f * Mathf.PI) * h.FlareBulge;
                        float px = Mathf.Lerp(cx, sx, f) + bulge;
                        float py = Mathf.Lerp(h.ChineY, h.SheerY, f);
                        stbdTop[s, u] = new Vector3(px, py, h.Z);

                        float pf = 1f - f;
                        float pBulge = Mathf.Sin(pf * Mathf.PI) * h.FlareBulge;
                        float ppx = Mathf.Lerp(cx, sx, pf) + pBulge;
                        float ppy = Mathf.Lerp(h.ChineY, h.SheerY, pf);
                        portTop[s, u] = new Vector3(-ppx, ppy, h.Z);
                    }
                }

                EmitHullStrip(verts, uvs, tris, stbdTop, sections, minZ, zSpan);
                EmitHullStrip(verts, uvs, tris, portTop, sections, minZ, zSpan);

                // Upper transom (-Z outward).
                HullSection t0 = sections[0];
                float tcx = Mathf.Max(0.002f, t0.ChineX);
                float tsx = Mathf.Max(0.002f, t0.SheerX);
                int ut = verts.Count;
                verts.Add(new Vector3(0f, t0.ChineY, t0.Z));
                verts.Add(new Vector3(-tcx, t0.ChineY, t0.Z));
                verts.Add(new Vector3(-tsx, t0.SheerY, t0.Z));
                verts.Add(new Vector3(0f, t0.DeckY, t0.Z));
                verts.Add(new Vector3( tsx, t0.SheerY, t0.Z));
                verts.Add(new Vector3( tcx, t0.ChineY, t0.Z));
                for (int q = 0; q < 6; q++)
                    uvs.Add(new Vector2(q / 5f, 0f));

                tris.Add(ut); tris.Add(ut + 1); tris.Add(ut + 2);
                tris.Add(ut); tris.Add(ut + 2); tris.Add(ut + 3);
                tris.Add(ut); tris.Add(ut + 3); tris.Add(ut + 4);
                tris.Add(ut); tris.Add(ut + 4); tris.Add(ut + 5);
            }

            if (doDeck)
            {
                const int dCols = 5;
                var deckGrid = new Vector3[n, dCols];
                for (int s = 0; s < n; s++)
                {
                    HullSection h = sections[s];
                    float sx = Mathf.Max(0.002f, h.SheerX);
                    for (int u = 0; u < dCols; u++)
                    {
                        float f = u / (float)(dCols - 1);
                        float x = Mathf.Lerp(sx, -sx, f);
                        float edge = 2f * f - 1f;
                        float crown = 1f - edge * edge;
                        float y = h.SheerY + (h.DeckY - h.SheerY) * crown;
                        deckGrid[s, u] = new Vector3(x, y, h.Z);
                    }
                }

                EmitHullStrip(verts, uvs, tris, deckGrid, sections, minZ, zSpan);
            }

            return BuildMesh(verts.ToArray(), uvs.ToArray(), tris.ToArray());
        }

        static void EmitHullStrip(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                                  Vector3[,] grid, HullSection[] sections, float minZ, float zSpan)
        {
            int n = grid.GetLength(0);
            int cols = grid.GetLength(1);
            int runStart = 0;

            while (runStart < n - 1)
            {
                int runEnd = runStart + 1;
                while (runEnd < n - 1 && !sections[runEnd].CrispStep)
                    runEnd++;

                int rows = runEnd - runStart + 1;
                int baseIdx = verts.Count;

                for (int r = 0; r < rows; r++)
                {
                    int srcRow = runStart + r;
                    float v = (sections[srcRow].Z - minZ) / zSpan;
                    for (int c = 0; c < cols; c++)
                    {
                        verts.Add(grid[srcRow, c]);
                        uvs.Add(new Vector2(c / (float)(cols - 1), v));
                    }
                }

                for (int r = 0; r < rows - 1; r++)
                {
                    int r0 = baseIdx + r * cols;
                    int r1 = r0 + cols;
                    for (int c = 0; c < cols - 1; c++)
                    {
                        int p00 = r0 + c;
                        int p01 = p00 + 1;
                        int p10 = r1 + c;
                        int p11 = p10 + 1;

                        tris.Add(p00); tris.Add(p01); tris.Add(p11);
                        tris.Add(p00); tris.Add(p11); tris.Add(p10);
                    }
                }

                runStart = runEnd;
            }
        }

        // =====================================================================================
        //  TRACK LOOP & TREAD PADS — hollow extruded tank track belt + individual tread segments
        // =====================================================================================

        /// <summary>
        /// Extrudes a closed hollow band around a 2D (z, y) loop ordered clockwise in ZY
        /// (top-rear -> top-front -> front-down -> bottom-front -> bottom-rear -> rear-up).
        /// </summary>
        public static Mesh ClosedBand(Vector2[] zyLoop, float halfWidth, float halfThick)
        {
            if (zyLoop == null || zyLoop.Length < 4)
                return new Mesh();

            int n = zyLoop.Length;
            var outR = new Vector3[n];
            var outL = new Vector3[n];
            var inL = new Vector3[n];
            var inR = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                Vector2 prev = zyLoop[(i - 1 + n) % n];
                Vector2 next = zyLoop[(i + 1) % n];
                Vector2 tang = next - prev;
                float len = tang.magnitude;
                tang = len > 1e-6f ? tang / len : Vector2.right;
                Vector2 norm = new Vector2(-tang.y, tang.x);

                Vector2 pt = zyLoop[i];
                Vector2 pOut = pt + norm * halfThick;
                Vector2 pIn = pt - norm * halfThick;

                outR[i] = new Vector3( halfWidth, pOut.y, pOut.x);
                outL[i] = new Vector3(-halfWidth, pOut.y, pOut.x);
                inL[i]  = new Vector3(-halfWidth, pIn.y,  pIn.x);
                inR[i]  = new Vector3( halfWidth, pIn.y,  pIn.x);
            }

            // 4 separate face rings (outer, inner, right +X, left -X) so sidewalls stay crisp.
            int ringVerts = n * 2;
            var verts = new Vector3[ringVerts * 4];
            var uvs = new Vector2[ringVerts * 4];
            var tris = new int[n * 4 * 6];
            int tIdx = 0;

            Vector3[][] stripA = { outR, inL, inR, outL };
            Vector3[][] stripB = { outL, inR, outR, inL };

            for (int face = 0; face < 4; face++)
            {
                int fBase = face * ringVerts;
                for (int i = 0; i < n; i++)
                {
                    float v = i / (float)n;
                    verts[fBase + i * 2 + 0] = stripA[face][i];
                    verts[fBase + i * 2 + 1] = stripB[face][i];
                    uvs[fBase + i * 2 + 0] = new Vector2(0f, v);
                    uvs[fBase + i * 2 + 1] = new Vector2(1f, v);
                }

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    int a0 = fBase + i * 2 + 0;
                    int b0 = fBase + i * 2 + 1;
                    int a1 = fBase + iNext * 2 + 0;
                    int b1 = fBase + iNext * 2 + 1;

                    tris[tIdx++] = a0; tris[tIdx++] = b0; tris[tIdx++] = b1;
                    tris[tIdx++] = a0; tris[tIdx++] = b1; tris[tIdx++] = a1;
                }
            }

            return BuildMesh(verts, uvs, tris);
        }

        /// <summary>
        /// Places <paramref name="padCount"/> crisp raised tread grouser blocks evenly spaced around
        /// a closed 2D (z, y) track loop into one combined mesh.
        /// </summary>
        public static Mesh TrackPads(Vector2[] zyLoop, float width, float padLen, float padHeight,
                                     float beltHalfThick, int padCount)
        {
            if (zyLoop == null || zyLoop.Length < 4 || padCount < 4)
                return new Mesh();

            int n = zyLoop.Length;
            var cumLen = new float[n + 1];
            for (int i = 0; i < n; i++)
                cumLen[i + 1] = cumLen[i] + Vector2.Distance(zyLoop[i], zyLoop[(i + 1) % n]);

            float totalLen = Mathf.Max(0.01f, cumLen[n]);
            float hx = width * 0.5f;
            float hy = padHeight * 0.5f;
            float hz = padLen * 0.5f;
            float lift = beltHalfThick + hy - 0.006f;

            var verts = new Vector3[padCount * 24];
            var norms = new Vector3[padCount * 24];
            var uvs = new Vector2[padCount * 24];
            var tris = new int[padCount * 36];

            int vIdx = 0;
            int tIdx = 0;

            for (int p = 0; p < padCount; p++)
            {
                float dist = (p / (float)padCount) * totalLen;
                int seg = 0;
                while (seg < n - 1 && cumLen[seg + 1] < dist)
                    seg++;

                float segLen = Mathf.Max(1e-5f, cumLen[seg + 1] - cumLen[seg]);
                float frac = Mathf.Clamp01((dist - cumLen[seg]) / segLen);
                Vector2 p0 = zyLoop[seg];
                Vector2 p1 = zyLoop[(seg + 1) % n];
                Vector2 pt = Vector2.Lerp(p0, p1, frac);
                Vector2 tang2 = (p1 - p0).normalized;
                Vector2 norm2 = new Vector2(-tang2.y, tang2.x);

                Vector3 axR = Vector3.right;
                Vector3 axU = new Vector3(0f, norm2.y, norm2.x);
                Vector3 axF = new Vector3(0f, tang2.y, tang2.x);
                Vector3 center = new Vector3(0f, pt.y, pt.x) + axU * lift;

                for (int f = 0; f < 6; f++)
                {
                    Vector3 fu = FaceU[f];
                    Vector3 fv = FaceV[f];
                    Vector3 fw = FaceW[f];
                    Vector3 worldN = axR * fw.x + axU * fw.y + axF * fw.z;
                    int b = vIdx;

                    for (int iv = 0; iv < 2; iv++)
                    {
                        float sv = iv == 0 ? -1f : 1f;
                        for (int iu = 0; iu < 2; iu++)
                        {
                            float su = iu == 0 ? -1f : 1f;
                            Vector3 lp = fu * su + fv * sv + fw;
                            verts[vIdx] = center + axR * (lp.x * hx) + axU * (lp.y * hy) + axF * (lp.z * hz);
                            norms[vIdx] = worldN;
                            uvs[vIdx] = new Vector2(iu, iv);
                            vIdx++;
                        }
                    }

                    tris[tIdx++] = b + 0; tris[tIdx++] = b + 1; tris[tIdx++] = b + 3;
                    tris[tIdx++] = b + 0; tris[tIdx++] = b + 3; tris[tIdx++] = b + 2;
                }
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  SHARED PROFILE PARTS — tyres, rims, discs, cones, spokes, lamps, exhausts & helices
        // =====================================================================================

        public static Mesh Tyre(float outerR, float xMin, float xMax, int segments = 18,
                                bool knobbly = false, float treadAmp = 0.028f, int treadLugs = 14)
        {
            float baseR = knobbly ? outerR - treadAmp * 0.9f : outerR;
            float innerR = outerR * 0.54f;
            float w = xMax - xMin;
            float sh = Mathf.Min(0.044f, w * 0.28f);

            var profile = new[]
            {
                new Vector2(xMin + sh * 0.35f, innerR),
                new Vector2(xMin, baseR - sh),
                new Vector2(xMin + sh, baseR),
                new Vector2(xMax - sh, baseR),
                new Vector2(xMax, baseR - sh),
                new Vector2(xMax - sh * 0.35f, innerR)
            };

            return knobbly
                ? Lathe(profile, segments, treadAmp, treadLugs, baseR - 0.015f)
                : Lathe(profile, segments);
        }

        public static Mesh Rim(float rimR, float xInner, float xOuter, int segments = 16, bool domedHubcap = false)
        {
            if (domedHubcap)
            {
                var dome = new[]
                {
                    new Vector2(xInner, 0f),
                    new Vector2(xInner, rimR),
                    new Vector2(xOuter - 0.02f, rimR),
                    new Vector2(xOuter + 0.022f, rimR * 0.58f),
                    new Vector2(xOuter + 0.045f, 0f)
                };
                return Lathe(dome, segments);
            }

            float dishX = xOuter - Mathf.Min(0.065f, (xOuter - xInner) * 0.35f);
            var dish = new[]
            {
                new Vector2(xInner, 0f),
                new Vector2(xInner, rimR),
                new Vector2(xOuter, rimR),
                new Vector2(dishX, rimR * 0.80f),
                new Vector2(dishX, rimR * 0.30f),
                new Vector2(xOuter + 0.012f, 0f)
            };
            return Lathe(dish, segments);
        }

        /// <summary>Lathed circular disc revolved around X (bevelled rim, outward normals).</summary>
        public static Mesh Disc(float radius, float thickness, int segments = 18)
        {
            float ht = Mathf.Max(0.004f, thickness * 0.5f);
            float b = Mathf.Min(ht * 0.45f, radius * 0.08f);
            var profile = new[]
            {
                new Vector2(-ht, 0f),
                new Vector2(-ht, radius - b),
                new Vector2(-ht + b, radius),
                new Vector2( ht - b, radius),
                new Vector2( ht, radius - b),
                new Vector2( ht, 0f)
            };
            return Lathe(profile, segments);
        }

        /// <summary>Lathed ogive spinner cone along +X from x = 0 (base) to x = length (tip).</summary>
        public static Mesh Cone(float baseRadius, float length, int segments = 16)
        {
            var profile = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, baseRadius),
                new Vector2(length * 0.32f, baseRadius * 0.86f),
                new Vector2(length * 0.68f, baseRadius * 0.52f),
                new Vector2(length * 0.92f, baseRadius * 0.18f),
                new Vector2(length, 0f)
            };
            return Lathe(profile, segments);
        }

        /// <summary>Combines <paramref name="spokeCount"/> radial alloy spokes in the YZ plane into one mesh.</summary>
        public static Mesh SpokedWheelHub(float innerR, float outerR, float spokeWidth, float spokeDepth, int spokeCount)
        {
            int count = Mathf.Clamp(spokeCount, 3, 12);
            float len = Mathf.Max(0.02f, outerR - innerR);
            float midR = (innerR + outerR) * 0.5f;
            float hx = spokeDepth * 0.5f;
            float hy = len * 0.5f;
            float hz = spokeWidth * 0.5f;

            var verts = new Vector3[count * 24];
            var norms = new Vector3[count * 24];
            var uvs = new Vector2[count * 24];
            var tris = new int[count * 36];

            int vIdx = 0;
            int tIdx = 0;

            for (int k = 0; k < count; k++)
            {
                float ang = (k / (float)count) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(ang);
                float sa = Mathf.Sin(ang);

                for (int f = 0; f < 6; f++)
                {
                    Vector3 fu = FaceU[f];
                    Vector3 fv = FaceV[f];
                    Vector3 fw = FaceW[f];
                    Vector3 rn = new Vector3(fw.x, fw.y * ca - fw.z * sa, fw.y * sa + fw.z * ca);
                    int b = vIdx;

                    for (int iv = 0; iv < 2; iv++)
                    {
                        float sv = iv == 0 ? -1f : 1f;
                        for (int iu = 0; iu < 2; iu++)
                        {
                            float su = iu == 0 ? -1f : 1f;
                            Vector3 lp = fu * su + fv * sv + fw;
                            float lx = lp.x * hx;
                            float ly = midR + lp.y * hy;
                            float lz = lp.z * hz;
                            verts[vIdx] = new Vector3(lx, ly * ca - lz * sa, ly * sa + lz * ca);
                            norms[vIdx] = rn;
                            uvs[vIdx] = new Vector2(iu, iv);
                            vIdx++;
                        }
                    }

                    tris[tIdx++] = b + 0; tris[tIdx++] = b + 1; tris[tIdx++] = b + 3;
                    tris[tIdx++] = b + 0; tris[tIdx++] = b + 3; tris[tIdx++] = b + 2;
                }
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh LampHousing(float r, float depth, int segments = 12)
        {
            var profile = new[]
            {
                new Vector2(-depth * 0.5f, r * 0.84f),
                new Vector2( depth * 0.12f, r),
                new Vector2( depth * 0.50f, r * 0.94f),
                new Vector2( depth * 0.50f, r * 0.74f)
            };
            return Lathe(profile, segments);
        }

        public static Mesh LampDome(float r, float depth, int segments = 12)
        {
            var profile = new[]
            {
                new Vector2(0f, r),
                new Vector2(depth * 0.42f, r * 0.86f),
                new Vector2(depth * 0.84f, r * 0.46f),
                new Vector2(depth, 0f)
            };
            return Lathe(profile, segments);
        }

        public static Mesh ExhaustTip(float r, float len, int segments = 10)
        {
            float innerR = r * 0.72f;
            var profile = new[]
            {
                new Vector2(-len * 0.5f, r),
                new Vector2( len * 0.48f, r * 1.04f),
                new Vector2( len * 0.48f, innerR),
                new Vector2( len * 0.14f, innerR),
                new Vector2( len * 0.14f, 0f)
            };
            return Lathe(profile, segments);
        }

        public static Mesh Sphere(float r, int segments = 10)
        {
            var profile = new Vector2[5];
            for (int i = 0; i <= 4; i++)
            {
                float a = -Mathf.PI * 0.5f + (i / 4f) * Mathf.PI;
                profile[i] = new Vector2(Mathf.Sin(a) * r, Mathf.Max(0f, Mathf.Cos(a) * r));
            }
            return Lathe(profile, segments);
        }

        public static Mesh TorusRing(float majorR, float tubeR, int segments = 12)
        {
            var profile = new Vector2[7];
            for (int i = 0; i <= 6; i++)
            {
                float a = (i / 6f) * (Mathf.PI * 2f);
                profile[i] = new Vector2(Mathf.Sin(a) * tubeR, majorR + Mathf.Cos(a) * tubeR);
            }
            return Lathe(profile, segments);
        }

        public static Mesh Helix(float coilR, float height, float turns, int steps, float wireR, int radialSegs = 5)
        {
            var pts = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float frac = i / (float)steps;
                float a = frac * turns * Mathf.PI * 2f;
                pts[i] = new Vector3(Mathf.Cos(a) * coilR, frac * height, Mathf.Sin(a) * coilR);
            }
            return Tube(pts, wireR, radialSegs, true);
        }

        // =====================================================================================
        //  SHARED MESH FINALISER — area-weighted smooth normals + bounds
        // =====================================================================================

        static Mesh BuildMesh(Vector3[] verts, Vector2[] uvs, int[] tris)
        {
            var norms = new Vector3[verts.Length];
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];
                Vector3 e1 = verts[i1] - verts[i0];
                Vector3 e2 = verts[i2] - verts[i0];
                Vector3 cross = Vector3.Cross(e1, e2); // area-weighted outward normal
                norms[i0] += cross;
                norms[i1] += cross;
                norms[i2] += cross;
            }

            for (int i = 0; i < norms.Length; i++)
            {
                float sq = norms[i].sqrMagnitude;
                norms[i] = sq > 1e-12f ? norms[i] / Mathf.Sqrt(sq) : Vector3.up;
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
