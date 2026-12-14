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
