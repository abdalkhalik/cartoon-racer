using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural meshes for the crafted Balanced/Best power-up visuals.
    /// Every mesh is built once on demand and stored in <see cref="MeshKit"/>'s shared cache so
    /// spawning power-ups never allocates mesh geometry during a race.
    /// </summary>
    public static class PowerUpMeshes
    {
        // =====================================================================================
        //  ITEM BOX — glossy rounded cube + 6-face question-free star & sparkle-pip emblem
        // =====================================================================================

        public static Mesh ItemBoxCube()
        {
            return MeshKit.GetOrCreateShared("PowerUp_ItemBoxCube", () =>
                MeshKit.RoundedBox(new Vector3(1.36f, 1.36f, 1.36f), 0.24f, 2));
        }

        public static Mesh ItemBoxEmblems()
        {
            return MeshKit.GetOrCreateShared("PowerUp_ItemBoxEmblems", BuildItemBoxEmblems);
        }

        static Mesh BuildItemBoxEmblems()
        {
            var verts = new List<Vector3>(256);
            var uvs = new List<Vector2>(256);
            var tris = new List<int>(384);

            Vector3[] normals =
            {
                Vector3.forward, Vector3.back,
                Vector3.right,   Vector3.left,
                Vector3.up,      Vector3.down
            };
            Vector3[] axisU =
            {
                Vector3.right,   Vector3.left,
                Vector3.back,    Vector3.forward,
                Vector3.right,   Vector3.right
            };
            Vector3[] axisV =
            {
                Vector3.up,      Vector3.up,
                Vector3.up,      Vector3.up,
                Vector3.back,    Vector3.forward
            };

            const float faceDist = 0.684f;
            const float starOuter = 0.42f;
            const float starWaist = 0.135f;
            const float starApex = 0.060f;
            const float starRimLift = 0.012f;

            for (int f = 0; f < 6; f++)
            {
                Vector3 fn = normals[f];
                Vector3 fu = axisU[f];
                Vector3 fv = axisV[f];
                Vector3 center = fn * faceDist;

                // Plump 4-point cartoon star (center apex + 8 perimeter points alternating tip/waist).
                int apexIdx = verts.Count;
                verts.Add(center + fn * starApex);
                uvs.Add(new Vector2(0.5f, 0.5f));

                int rimStart = verts.Count;
                for (int k = 0; k < 8; k++)
                {
                    float ang = (k / 8f) * (Mathf.PI * 2f);
                    bool isTip = (k & 1) == 0;
                    float rad = isTip ? starOuter : starWaist;
                    float lift = isTip ? starRimLift : starRimLift + 0.012f;
                    Vector3 pt = center + fu * (Mathf.Cos(ang) * rad) + fv * (Mathf.Sin(ang) * rad) + fn * lift;
                    verts.Add(pt);
                    uvs.Add(new Vector2(0.5f + Mathf.Cos(ang) * 0.5f, 0.5f + Mathf.Sin(ang) * 0.5f));
                }

                for (int k = 0; k < 8; k++)
                {
                    int kNext = (k + 1) % 8;
                    AddTriOutward(verts, tris, apexIdx, rimStart + k, rimStart + kNext, fn);
                }

                // Four tiny diagonal sparkle-diamond pips around the star (swirl constellation, no text).
                float[] sx = { 0.34f, -0.34f, -0.34f, 0.34f };
                float[] sy = { 0.34f, 0.34f, -0.34f, -0.34f };
                for (int p = 0; p < 4; p++)
                {
                    Vector3 pc = center + fu * sx[p] + fv * sy[p];
                    const float pipR = 0.075f;
                    int pApex = verts.Count;
                    verts.Add(pc + fn * 0.036f);
                    uvs.Add(new Vector2(0.5f, 0.5f));

                    int pBase = verts.Count;
                    verts.Add(pc + fu * pipR + fn * 0.008f);
                    verts.Add(pc + fv * pipR + fn * 0.008f);
                    verts.Add(pc - fu * pipR + fn * 0.008f);
                    verts.Add(pc - fv * pipR + fn * 0.008f);
                    uvs.Add(Vector2.right); uvs.Add(Vector2.up);
                    uvs.Add(Vector2.zero);  uvs.Add(Vector2.one);

                    for (int edge = 0; edge < 4; edge++)
                    {
                        int edgeNext = (edge + 1) % 4;
                        AddTriOutward(verts, tris, pApex, pBase + edge, pBase + edgeNext, fn);
                    }
                }
            }

            return FinalizeFlatMesh("PowerUp_ItemBoxEmblems", verts, uvs, tris);
        }

        // =====================================================================================
        //  ROCKET — lofted fuselage, racing collar, ogive nose cone, 4 swept fins & nozzle
        // =====================================================================================

        public static Mesh RocketBody()
        {
            return MeshKit.GetOrCreateShared("PowerUp_RocketBody", () =>
            {
                var sections = new[]
                {
                    new LoftSection(-0.68f, 0.16f, -0.16f, 0.16f, 0.15f),
                    new LoftSection(-0.46f, 0.23f, -0.23f, 0.23f, 0.22f),
                    new LoftSection(-0.08f, 0.26f, -0.26f, 0.26f, 0.25f),
                    new LoftSection( 0.22f, 0.25f, -0.25f, 0.25f, 0.24f),
                    new LoftSection( 0.38f, 0.23f, -0.23f, 0.23f, 0.22f)
                };
                return MeshKit.Loft(sections, 4, 0.05f, 0.03f, 1);
            });
        }

        public static Mesh RocketBand()
        {
            return MeshKit.GetOrCreateShared("PowerUp_RocketBand", () =>
            {
                var sections = new[]
                {
                    new LoftSection(-0.06f, 0.272f, -0.272f, 0.272f, 0.26f),
                    new LoftSection( 0.16f, 0.268f, -0.268f, 0.268f, 0.256f)
                };
                return MeshKit.Loft(sections, 4, 0.015f, 0.015f, 1);
            });
        }

        public static Mesh RocketNose()
        {
            return MeshKit.GetOrCreateShared("PowerUp_RocketNose", () =>
                MeshKit.Cone(0.235f, 0.54f, 16));
        }

        public static Mesh RocketFin()
        {
            return MeshKit.GetOrCreateShared("PowerUp_RocketFin", () =>
            {
                var stations = new[]
                {
                    new WingStation(0.14f, 0f, -0.34f, 0.44f, 0.065f),
                    new WingStation(0.32f, 0f, -0.49f, 0.30f, 0.044f),
                    new WingStation(0.48f, 0f, -0.62f, 0.18f, 0.026f)
                };
                return MeshKit.AirfoilWing(stations, 10, 0f, 0.03f, 1);
            });
        }

        public static Mesh RocketNozzle()
        {
            return MeshKit.GetOrCreateShared("PowerUp_RocketNozzle", () =>
                MeshKit.ExhaustTip(0.16f, 0.24f, 12));
        }

        // =====================================================================================
        //  BANANA PEEL — 4 arched cartoon petals (outer yellow + inner cream) & curved stem
        // =====================================================================================

        public static Mesh BananaOuter()
        {
            return MeshKit.GetOrCreateShared("PowerUp_BananaOuter", () => BuildBananaPetals(true));
        }

        public static Mesh BananaInner()
        {
            return MeshKit.GetOrCreateShared("PowerUp_BananaInner", () => BuildBananaPetals(false));
        }

        public static Mesh BananaStem()
        {
            return MeshKit.GetOrCreateShared("PowerUp_BananaStem", () =>
            {
                var pts = new[]
                {
                    new Vector3(0f, 0.50f, 0f),
                    new Vector3(0.02f, 0.62f, 0.01f),
                    new Vector3(0.06f, 0.74f, 0.03f),
                    new Vector3(0.09f, 0.80f, 0.04f)
                };
                return MeshKit.Tube(pts, 0.072f, 8, true);
            });
        }

        static Mesh BuildBananaPetals(bool outerSkin)
        {
            var verts = new List<Vector3>(256);
            var uvs = new List<Vector2>(256);
            var tris = new List<int>(512);

            float[] petalAngles = { 0f, 88f, 182f, 272f };
            float[] reachScale = { 1.00f, 0.94f, 1.04f, 0.96f };
            float[] curlLift = { 0.17f, 0.14f, 0.19f, 0.15f };

            // Spine (radial distance, height, half-width) from stem neck out to curled tip.
            float[] spR = { 0.07f, 0.18f, 0.34f, 0.50f, 0.64f, 0.74f };
            float[] spY = { 0.56f, 0.50f, 0.34f, 0.14f, 0.06f, 0.16f };
            float[] spW = { 0.075f, 0.135f, 0.165f, 0.145f, 0.095f, 0.024f };
            const int rings = 6;
            const int cols = 5; // across petal width

            for (int p = 0; p < petalAngles.Length; p++)
            {
                float radAng = petalAngles[p] * Mathf.Deg2Rad;
                Vector3 dirR = new Vector3(Mathf.Cos(radAng), 0f, Mathf.Sin(radAng));
                Vector3 dirT = new Vector3(-dirR.z, 0f, dirR.x);
                float rScale = reachScale[p];
                int baseV = verts.Count;

                for (int s = 0; s < rings; s++)
                {
                    float v = s / (float)(rings - 1);
                    float r = spR[s] * rScale;
                    float y = s == rings - 1 ? curlLift[p] : spY[s];
                    float hw = spW[s];

                    // Compute smooth local surface normal perpendicular to the spine in the (dirR, up) plane.
                    int sPrev = Mathf.Max(0, s - 1);
                    int sNext = Mathf.Min(rings - 1, s + 1);
                    float dr = (spR[sNext] - spR[sPrev]) * rScale;
                    float dy = (sNext == rings - 1 ? curlLift[p] : spY[sNext]) - spY[sPrev];
                    Vector3 tang = (dirR * dr + Vector3.up * dy).normalized;
                    Vector3 upN = Vector3.Cross(dirT, tang).normalized;
                    if (Vector3.Dot(upN, Vector3.up + dirR * 0.5f) < 0f) upN = -upN;

                    float thickOffset = outerSkin ? 0.018f : -0.018f;
                    for (int c = 0; c < cols; c++)
                    {
                        float u = c / (float)(cols - 1);
                        float lat = (u * 2f - 1f); // -1 .. +1
                        float cup = (1f - lat * lat) * 0.042f; // gentle curved banana cross-section
                        Vector3 pos = dirR * r + Vector3.up * y
                                    + dirT * (lat * hw)
                                    + upN * (cup + thickOffset);
                        verts.Add(pos);
                        uvs.Add(new Vector2(u, v));
                    }
                }

                for (int s = 0; s < rings - 1; s++)
                {
                    int row0 = baseV + s * cols;
                    int row1 = baseV + (s + 1) * cols;
                    for (int c = 0; c < cols - 1; c++)
                    {
                        int p00 = row0 + c;
                        int p01 = p00 + 1;
                        int p10 = row1 + c;
                        int p11 = p10 + 1;

                        Vector3 approxNormal = (dirR * 0.55f + Vector3.up * 0.85f).normalized;
                        if (!outerSkin) approxNormal = -approxNormal;
                        AddTriOutward(verts, tris, p00, p01, p11, approxNormal);
                        AddTriOutward(verts, tris, p00, p11, p10, approxNormal);
                    }
                }
            }

            return FinalizeSmoothMesh(outerSkin ? "PowerUp_BananaOuter" : "PowerUp_BananaInner", verts, uvs, tris);
        }

        // =====================================================================================
        //  OIL SLICK — organic wavy specular core disc (strictly inside soft texture rim)
        // =====================================================================================

        public static Mesh OilCoreDisc()
        {
            return MeshKit.GetOrCreateShared("PowerUp_OilCoreDisc", BuildOilCoreDisc);
        }

        static Mesh BuildOilCoreDisc()
        {
            const int segs = 28;
            var verts = new Vector3[segs + 1];
            var norms = new Vector3[segs + 1];
            var uvs = new Vector2[segs + 1];
            var tris = new int[segs * 3];

            verts[0] = new Vector3(0f, 0.012f, 0f);
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * (Mathf.PI * 2f);
                float lobe = 1f - Mathf.Sin(a * 3f + 0.7f) * 0.11f - Mathf.Cos(a * 5f - 1.3f) * 0.06f;
                float r = 0.64f * lobe;
                float px = Mathf.Cos(a) * r;
                float pz = Mathf.Sin(a) * r;
                verts[i + 1] = new Vector3(px, 0.002f, pz);
                norms[i + 1] = new Vector3(px * 0.18f, 1f, pz * 0.18f).normalized;
                uvs[i + 1] = new Vector2(0.5f + px * 0.5f, 0.5f + pz * 0.5f);
            }

            for (int i = 0; i < segs; i++)
            {
                int iNext = (i + 1) % segs;
                int v0 = 0;
                int v1 = i + 1;
                int v2 = iNext + 1;
                Vector3 cross = Vector3.Cross(verts[v1] - verts[v0], verts[v2] - verts[v0]);
                if (cross.y >= 0f)
                {
                    tris[i * 3 + 0] = v0;
                    tris[i * 3 + 1] = v1;
                    tris[i * 3 + 2] = v2;
                }
                else
                {
                    tris[i * 3 + 0] = v0;
                    tris[i * 3 + 1] = v2;
                    tris[i * 3 + 2] = v1;
                }
            }

            var mesh = new Mesh();
            mesh.name = "PowerUp_OilCoreDisc";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  SHIELD — smooth ellipsoid dome with seamless hex UVs + absorb ripple torus
        // =====================================================================================

        public static Mesh ShieldDome()
        {
            return MeshKit.GetOrCreateShared("PowerUp_ShieldDome", BuildShieldDome);
        }

        static Mesh BuildShieldDome()
        {
            const float rx = 2.25f;
            const float ry = 1.65f;
            const float rz = 2.85f;
            const int lonSegs = 28;
            const int latRings = 14;

            int cols = lonSegs + 1;
            int rows = latRings + 1;
            var verts = new Vector3[cols * rows];
            var norms = new Vector3[cols * rows];
            var uvs = new Vector2[cols * rows];

            for (int lat = 0; lat <= latRings; lat++)
            {
                float vFrac = lat / (float)latRings;
                // Keep a tiny polar margin so hex UVs stay crisp without pinching at the poles.
                float phi = Mathf.Lerp(0.08f, Mathf.PI - 0.08f, vFrac);
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float uFrac = lon / (float)lonSegs;
                    float theta = uFrac * (Mathf.PI * 2f);
                    float cosT = Mathf.Cos(theta);
                    float sinT = Mathf.Sin(theta);

                    float px = sinPhi * cosT * rx;
                    float py = cosPhi * ry;
                    float pz = sinPhi * sinT * rz;

                    int idx = lat * cols + lon;
                    verts[idx] = new Vector3(px, py, pz);
                    norms[idx] = new Vector3(px / (rx * rx), py / (ry * ry), pz / (rz * rz)).normalized;
                    uvs[idx] = new Vector2(uFrac * 3f, vFrac * 2f);
                }
            }

            var tris = new List<int>(lonSegs * latRings * 6);
            for (int lat = 0; lat < latRings; lat++)
            {
                int r0 = lat * cols;
                int r1 = (lat + 1) * cols;
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int a00 = r0 + lon;
                    int a01 = a00 + 1;
                    int a10 = r1 + lon;
                    int a11 = a10 + 1;
                    Vector3 refN = (norms[a00] + norms[a01] + norms[a10] + norms[a11]).normalized;
                    AddTriOutwardArray(verts, tris, a00, a01, a11, refN);
                    AddTriOutwardArray(verts, tris, a00, a11, a10, refN);
                }
            }

            var mesh = new Mesh();
            mesh.name = "PowerUp_ShieldDome";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh ShieldRippleRing()
        {
            return MeshKit.GetOrCreateShared("PowerUp_ShieldRippleRing", () =>
                BuildHorizontalTorus(1.0f, 0.08f, 0.055f, 32));
        }

        // =====================================================================================
        //  SHOCKWAVE — flat horizontal glowing torus ribbon + soft-faded vertical light collar
        // =====================================================================================

        public static Mesh ShockwaveRing()
        {
            return MeshKit.GetOrCreateShared("PowerUp_ShockwaveRing", () =>
                BuildHorizontalTorus(1.0f, 0.10f, 0.042f, 36));
        }

        public static Mesh VerticalPulseCollar()
        {
            return MeshKit.GetOrCreateShared("PowerUp_VerticalPulseCollar", BuildVerticalPulseCollar);
        }

        static Mesh BuildHorizontalTorus(float majorR, float radialHalfW, float verticalHalfH, int radialSegs)
        {
            const int tubeSegs = 8;
            int vertCount = (radialSegs + 1) * (tubeSegs + 1);
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            for (int r = 0; r <= radialSegs; r++)
            {
                float u = r / (float)radialSegs;
                float theta = u * (Mathf.PI * 2f);
                float ct = Mathf.Cos(theta);
                float st = Mathf.Sin(theta);

                for (int k = 0; k <= tubeSegs; k++)
                {
                    float v = k / (float)tubeSegs;
                    float phi = v * (Mathf.PI * 2f);
                    float cp = Mathf.Cos(phi);
                    float sp = Mathf.Sin(phi);

                    float ringR = majorR + cp * radialHalfW;
                    int idx = r * (tubeSegs + 1) + k;
                    verts[idx] = new Vector3(ct * ringR, sp * verticalHalfH, st * ringR);
                    norms[idx] = new Vector3(ct * cp / radialHalfW, sp / verticalHalfH, st * cp / radialHalfW).normalized;
                    uvs[idx] = new Vector2(u * 4f, v);
                }
            }

            var tris = new List<int>(radialSegs * tubeSegs * 6);
            int stride = tubeSegs + 1;
            for (int r = 0; r < radialSegs; r++)
            {
                int row0 = r * stride;
                int row1 = (r + 1) * stride;
                for (int k = 0; k < tubeSegs; k++)
                {
                    int p00 = row0 + k;
                    int p01 = p00 + 1;
                    int p10 = row1 + k;
                    int p11 = p10 + 1;
                    Vector3 refN = (norms[p00] + norms[p01] + norms[p10] + norms[p11]).normalized;
                    AddTriOutwardArray(verts, tris, p00, p01, p11, refN);
                    AddTriOutwardArray(verts, tris, p00, p11, p10, refN);
                }
            }

            var mesh = new Mesh();
            mesh.name = "PowerUp_HorizontalTorus";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildVerticalPulseCollar()
        {
            const int segs = 24;
            float[] heights = { 0f, 0.22f, 0.62f, 1.0f };
            float[] radii = { 0.96f, 1.00f, 1.08f, 1.18f };
            byte[] alphas = { 0, 235, 115, 0 };

            int rows = heights.Length;
            int cols = segs + 1;
            var verts = new Vector3[rows * cols];
            var norms = new Vector3[rows * cols];
            var uvs = new Vector2[rows * cols];
            var colors = new Color32[rows * cols];

            for (int row = 0; row < rows; row++)
            {
                float y = heights[row];
                float r = radii[row];
                byte a = alphas[row];
                for (int col = 0; col <= segs; col++)
                {
                    float u = col / (float)segs;
                    float ang = u * (Mathf.PI * 2f);
                    float cx = Mathf.Cos(ang);
                    float sz = Mathf.Sin(ang);
                    int idx = row * cols + col;
                    verts[idx] = new Vector3(cx * r, y, sz * r);
                    norms[idx] = new Vector3(cx, 0f, sz);
                    uvs[idx] = new Vector2(u, y);
                    colors[idx] = new Color32(255, 255, 255, a);
                }
            }

            var tris = new List<int>((rows - 1) * segs * 6);
            for (int row = 0; row < rows - 1; row++)
            {
                int r0 = row * cols;
                int r1 = (row + 1) * cols;
                for (int col = 0; col < segs; col++)
                {
                    int p00 = r0 + col;
                    int p01 = p00 + 1;
                    int p10 = r1 + col;
                    int p11 = p10 + 1;
                    Vector3 refN = (norms[p00] + norms[p01]).normalized;
                    AddTriOutwardArray(verts, tris, p00, p01, p11, refN);
                    AddTriOutwardArray(verts, tris, p00, p11, p10, refN);
                }
            }

            var mesh = new Mesh();
            mesh.name = "PowerUp_VerticalPulseCollar";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  FREEZE — faceted crystalline ice shell + tumbling crystal ice shard
        // =====================================================================================

        public static Mesh IceShell()
        {
            return MeshKit.GetOrCreateShared("PowerUp_IceShell", BuildIceShell);
        }

        public static Mesh IceShard()
        {
            return MeshKit.GetOrCreateShared("PowerUp_IceShard", BuildIceShard);
        }

        static Mesh BuildIceShell()
        {
            var verts = new List<Vector3>(256);
            var uvs = new List<Vector2>(256);
            var tris = new List<int>(384);

            // Core faceted crystal cage (3 stacked hexagonal-octagonal rings with angled crystal jitter).
            const int sides = 8;
            const float rx = 1.48f;
            const float ry = 1.32f;
            const float rz = 2.58f;

            Vector3 topPole = new Vector3(0.08f, ry * 1.12f, -0.06f);
            Vector3 botPole = new Vector3(0f, -ry * 0.72f, 0f);
            var upperRing = new Vector3[sides];
            var lowerRing = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * (Mathf.PI * 2f) + 0.18f;
                float a1 = ((i + 0.5f) / sides) * (Mathf.PI * 2f) + 0.18f;
                float j0 = 0.90f + 0.22f * Mathf.Abs(Mathf.Sin(i * 2.1f + 0.7f));
                float j1 = 0.94f + 0.18f * Mathf.Abs(Mathf.Cos(i * 1.7f + 1.4f));

                upperRing[i] = new Vector3(Mathf.Cos(a0) * rx * 0.84f * j0, ry * (0.48f + 0.12f * Mathf.Sin(i * 3f)), Mathf.Sin(a0) * rz * 0.86f * j0);
                lowerRing[i] = new Vector3(Mathf.Cos(a1) * rx * j1, -ry * (0.28f + 0.08f * Mathf.Cos(i * 2.4f)), Mathf.Sin(a1) * rz * j1);
            }

            for (int i = 0; i < sides; i++)
            {
                int iNext = (i + 1) % sides;
                AddFlatCrystalTri(verts, uvs, tris, topPole, upperRing[i], upperRing[iNext]);
                AddFlatCrystalTri(verts, uvs, tris, upperRing[i], lowerRing[i], upperRing[iNext]);
                AddFlatCrystalTri(verts, uvs, tris, upperRing[iNext], lowerRing[i], lowerRing[iNext]);
                AddFlatCrystalTri(verts, uvs, tris, botPole, lowerRing[iNext], lowerRing[i]);
            }

            // Six jutting faceted crystal spires sticking out of the hull at dynamic cartoon angles.
            Vector3[] spireBases =
            {
                new Vector3( 0.85f,  0.42f,  1.25f),
                new Vector3(-0.90f,  0.38f,  0.95f),
                new Vector3( 0.92f,  0.50f, -0.85f),
                new Vector3(-0.82f,  0.48f, -1.20f),
                new Vector3( 0.18f,  0.95f,  0.30f),
                new Vector3(-0.22f,  0.88f, -0.75f)
            };
            Vector3[] spireDirs =
            {
                new Vector3( 0.55f,  0.65f,  0.52f).normalized,
                new Vector3(-0.60f,  0.60f,  0.52f).normalized,
                new Vector3( 0.62f,  0.62f, -0.48f).normalized,
                new Vector3(-0.56f,  0.64f, -0.52f).normalized,
                new Vector3( 0.22f,  0.92f,  0.32f).normalized,
                new Vector3(-0.28f,  0.88f, -0.38f).normalized
            };
            float[] spireLengths = { 1.05f, 0.95f, 1.10f, 1.00f, 0.92f, 0.86f };
            float[] spireRadii = { 0.36f, 0.34f, 0.38f, 0.35f, 0.34f, 0.32f };

            for (int sp = 0; sp < spireBases.Length; sp++)
                AppendCrystalSpire(verts, uvs, tris, spireBases[sp], spireDirs[sp], spireLengths[sp], spireRadii[sp]);

            return FinalizeFlatMesh("PowerUp_IceShell", verts, uvs, tris);
        }

        static void AppendCrystalSpire(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                                       Vector3 baseCenter, Vector3 dir, float length, float radius)
        {
            const int sides = 5;
            Vector3 refAxis = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 axU = Vector3.Cross(refAxis, dir).normalized;
            Vector3 axV = Vector3.Cross(dir, axU).normalized;

            Vector3 tip = baseCenter + dir * length;
            var ringBase = new Vector3[sides];
            var ringMid = new Vector3[sides];

            for (int k = 0; k < sides; k++)
            {
                float a = (k / (float)sides) * (Mathf.PI * 2f);
                Vector3 radial = axU * Mathf.Cos(a) + axV * Mathf.Sin(a);
                ringBase[k] = baseCenter + radial * radius;
                ringMid[k] = baseCenter + dir * (length * 0.56f) + radial * (radius * 0.64f);
            }

            Vector3 spireMid = baseCenter + dir * (length * 0.45f);
            for (int k = 0; k < sides; k++)
            {
                int kNext = (k + 1) % sides;
                AddFlatCrystalTriFromCenter(verts, uvs, tris, ringBase[k], ringMid[k], ringMid[kNext], spireMid);
                AddFlatCrystalTriFromCenter(verts, uvs, tris, ringBase[k], ringMid[kNext], ringBase[kNext], spireMid);
                AddFlatCrystalTriFromCenter(verts, uvs, tris, ringMid[k], tip, ringMid[kNext], spireMid);
            }
        }

        static Mesh BuildIceShard()
        {
            var verts = new List<Vector3>(64);
            var uvs = new List<Vector2>(64);
            var tris = new List<int>(64);

            const int sides = 5;
            Vector3 top = new Vector3(0f, 0.28f, 0f);
            Vector3 bot = new Vector3(0f, -0.22f, 0f);
            var mid = new Vector3[sides];

            for (int k = 0; k < sides; k++)
            {
                float a = (k / (float)sides) * (Mathf.PI * 2f);
                float r = 0.13f + (k % 2) * 0.03f;
                mid[k] = new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r * 0.78f);
            }

            for (int k = 0; k < sides; k++)
            {
                int kNext = (k + 1) % sides;
                AddFlatCrystalTri(verts, uvs, tris, top, mid[k], mid[kNext]);
                AddFlatCrystalTri(verts, uvs, tris, bot, mid[kNext], mid[k]);
            }

            return FinalizeFlatMesh("PowerUp_IceShard", verts, uvs, tris);
        }

        static void AddFlatCrystalTri(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                                      Vector3 a, Vector3 b, Vector3 c)
        {
            AddFlatCrystalTriFromCenter(verts, uvs, tris, a, b, c, Vector3.zero);
        }

        static void AddFlatCrystalTriFromCenter(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                                                Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            Vector3 triCenter = (a + b + c) / 3f;
            Vector3 outward = triCenter - center;
            Vector3 cross = Vector3.Cross(b - a, c - a);

            int idx = verts.Count;
            verts.Add(a);
            if (Vector3.Dot(cross, outward) >= 0f)
            {
                verts.Add(b);
                verts.Add(c);
            }
            else
            {
                verts.Add(c);
                verts.Add(b);
            }

            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        // =====================================================================================
        //  MAGNET — cartoon horseshoe U-arch, metallic pole tips & pulsing field arc
        // =====================================================================================

        public static Mesh MagnetBody()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MagnetBody", () =>
            {
                // Horseshoe U-arch in XY plane: left leg up -> smooth semicircle top -> right leg down.
                const int arcSteps = 12;
                var pts = new Vector3[arcSteps + 5];
                const float r = 0.44f;

                pts[0] = new Vector3(-r, -0.14f, 0f);
                pts[1] = new Vector3(-r,  0.04f, 0f);
                for (int i = 0; i <= arcSteps; i++)
                {
                    float ang = Mathf.PI - (i / (float)arcSteps) * Mathf.PI;
                    pts[2 + i] = new Vector3(Mathf.Cos(ang) * r, 0.16f + Mathf.Sin(ang) * r, 0f);
                }
                pts[arcSteps + 3] = new Vector3(r,  0.04f, 0f);
                pts[arcSteps + 4] = new Vector3(r, -0.14f, 0f);

                return MeshKit.EllipticalTube(pts, 0.135f, 0.155f, 10, true);
            });
        }

        public static Mesh MagnetTips()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MagnetTips", BuildMagnetTips);
        }

        static Mesh BuildMagnetTips()
        {
            Mesh single = MeshKit.RoundedBox(new Vector3(0.30f, 0.26f, 0.34f), 0.045f, 1);
            Vector3[] srcV = single.vertices;
            Vector3[] srcN = single.normals;
            Vector2[] srcUv = single.uv;
            int[] srcT = single.triangles;

            int vPer = srcV.Length;
            int tPer = srcT.Length;
            var verts = new Vector3[vPer * 2];
            var norms = new Vector3[vPer * 2];
            var uvs = new Vector2[vPer * 2];
            var tris = new int[tPer * 2];

            Vector3 leftOff = new Vector3(-0.44f, -0.24f, 0f);
            Vector3 rightOff = new Vector3(0.44f, -0.24f, 0f);

            for (int i = 0; i < vPer; i++)
            {
                verts[i] = srcV[i] + leftOff;
                norms[i] = srcN[i];
                uvs[i] = srcUv[i];

                verts[vPer + i] = srcV[i] + rightOff;
                norms[vPer + i] = srcN[i];
                uvs[vPer + i] = srcUv[i];
            }
            for (int i = 0; i < tPer; i++)
            {
                tris[i] = srcT[i];
                tris[tPer + i] = srcT[i] + vPer;
            }

            Object.DestroyImmediate(single);

            var mesh = new Mesh();
            mesh.name = "PowerUp_MagnetTips";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh MagnetFieldArc()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MagnetFieldArc", () =>
            {
                const int steps = 14;
                var pts = new Vector3[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    float frac = i / (float)steps;
                    float ang = Mathf.Lerp(-0.18f * Mathf.PI, 1.18f * Mathf.PI, frac);
                    float x = -Mathf.Cos(ang) * 0.52f;
                    float y = -0.36f - Mathf.Sin(ang) * 0.34f;
                    pts[i] = new Vector3(x, y, 0f);
                }
                return MeshKit.Tube(pts, 0.042f, 6, true);
            });
        }

        // =====================================================================================
        //  MINE — cast-iron round dome with flange, hazard band, 6 horns, 4 little feet & lamp
        // =====================================================================================

        public static Mesh MineBody()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MineBody", () =>
            {
                // Revolved around X; rotate (0, 0, 90) so +X stands upright along +Y.
                var profile = new[]
                {
                    new Vector2(-0.44f, 0.00f),
                    new Vector2(-0.44f, 0.24f),
                    new Vector2(-0.34f, 0.38f),
                    new Vector2(-0.14f, 0.47f),
                    new Vector2(-0.04f, 0.53f), // equatorial bolted rim flange
                    new Vector2( 0.04f, 0.53f),
                    new Vector2( 0.12f, 0.47f),
                    new Vector2( 0.30f, 0.39f),
                    new Vector2( 0.43f, 0.24f),
                    new Vector2( 0.48f, 0.16f), // flat top lamp collar
                    new Vector2( 0.48f, 0.00f)
                };
                return MeshKit.Lathe(profile, 20);
            });
        }

        public static Mesh MineStripe()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MineStripe", () =>
            {
                var profile = new[]
                {
                    new Vector2(0.14f, 0.465f),
                    new Vector2(0.16f, 0.485f),
                    new Vector2(0.26f, 0.438f),
                    new Vector2(0.28f, 0.405f)
                };
                return MeshKit.Lathe(profile, 20);
            });
        }

        public static Mesh MineHorns()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MineHorns", BuildMineHorns);
        }

        static Mesh BuildMineHorns()
        {
            var verts = new List<Vector3>(160);
            var uvs = new List<Vector2>(160);
            var tris = new List<int>(240);

            const int hornCount = 6;
            const int segs = 6;
            for (int h = 0; h < hornCount; h++)
            {
                float az = (h / (float)hornCount) * (Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(az) * 0.82f, 0.57f, Mathf.Sin(az) * 0.82f).normalized;
                Vector3 basePos = dir * 0.41f;
                Vector3 midPos = dir * 0.59f;
                Vector3 tipPos = dir * 0.66f;

                Vector3 axU = Vector3.Cross(Vector3.up, dir).normalized;
                Vector3 axV = Vector3.Cross(dir, axU).normalized;

                int rBase = verts.Count;
                for (int k = 0; k < segs; k++)
                {
                    float a = (k / (float)segs) * (Mathf.PI * 2f);
                    Vector3 rad = axU * Mathf.Cos(a) + axV * Mathf.Sin(a);
                    verts.Add(basePos + rad * 0.088f);
                    uvs.Add(new Vector2(k / (float)segs, 0f));
                }
                int rMid = verts.Count;
                for (int k = 0; k < segs; k++)
                {
                    float a = (k / (float)segs) * (Mathf.PI * 2f);
                    Vector3 rad = axU * Mathf.Cos(a) + axV * Mathf.Sin(a);
                    verts.Add(midPos + rad * 0.056f);
                    uvs.Add(new Vector2(k / (float)segs, 0.7f));
                }
                int tipIdx = verts.Count;
                verts.Add(tipPos);
                uvs.Add(new Vector2(0.5f, 1f));

                for (int k = 0; k < segs; k++)
                {
                    int kNext = (k + 1) % segs;
                    Vector3 outRef = (verts[rBase + k] - basePos).normalized;
                    AddTriOutward(verts, tris, rBase + k, rBase + kNext, rMid + kNext, outRef);
                    AddTriOutward(verts, tris, rBase + k, rMid + kNext, rMid + k, outRef);
                    AddTriOutward(verts, tris, rMid + k, rMid + kNext, tipIdx, (outRef + dir).normalized);
                }
            }

            return FinalizeSmoothMesh("PowerUp_MineHorns", verts, uvs, tris);
        }

        public static Mesh MineFeet()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MineFeet", BuildMineFeet);
        }

        static Mesh BuildMineFeet()
        {
            var verts = new List<Vector3>(192);
            var uvs = new List<Vector2>(192);
            var tris = new List<int>(288);

            // Four splayed chunky cartoon little legs + wide foot pads resting at y = -0.52.
            const int footCount = 4;
            for (int f = 0; f < footCount; f++)
            {
                float az = (f / (float)footCount) * (Mathf.PI * 2f) + Mathf.PI * 0.25f;
                Vector3 radDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 tanDir = new Vector3(-radDir.z, 0f, radDir.x);

                // Splayed leg strut from body underside to foot pad.
                Vector3 hip = radDir * 0.26f + Vector3.up * -0.30f;
                Vector3 ankle = radDir * 0.44f + Vector3.up * -0.46f;
                AppendOrientedBox(verts, uvs, tris, (hip + ankle) * 0.5f,
                    (ankle - hip).normalized, tanDir, 0.26f, 0.085f, 0.085f);

                // Little flat chunky cartoon foot pad planted horizontally at y = -0.50.
                Vector3 padCenter = radDir * 0.48f + Vector3.up * -0.48f;
                AppendOrientedBox(verts, uvs, tris, padCenter, radDir, tanDir, 0.24f, 0.08f, 0.18f);
            }

            return FinalizeFlatMesh("PowerUp_MineFeet", verts, uvs, tris);
        }

        public static Mesh MineLampDome()
        {
            return MeshKit.GetOrCreateShared("PowerUp_MineLampDome", () =>
                MeshKit.LampDome(0.155f, 0.17f, 12));
        }

        // =====================================================================================
        //  TORNADO — soft-edged flared conical vortex ribbon ring
        // =====================================================================================

        public static Mesh TornadoBand()
        {
            return MeshKit.GetOrCreateShared("PowerUp_TornadoBand", BuildTornadoBand);
        }

        static Mesh BuildTornadoBand()
        {
            const int segs = 20;
            float[] ys = { -0.36f, -0.08f, 0.14f, 0.38f };
            float[] radii = { 0.84f, 0.98f, 1.08f, 1.22f };
            byte[] alphas = { 0, 220, 190, 0 };

            int rows = ys.Length;
            int cols = segs + 1;
            var verts = new Vector3[rows * cols];
            var norms = new Vector3[rows * cols];
            var uvs = new Vector2[rows * cols];
            var colors = new Color32[rows * cols];

            for (int r = 0; r < rows; r++)
            {
                float v = r / (float)(rows - 1);
                for (int c = 0; c <= segs; c++)
                {
                    float u = c / (float)segs;
                    float ang = u * (Mathf.PI * 2f);
                    float cx = Mathf.Cos(ang);
                    float sz = Mathf.Sin(ang);
                    int idx = r * cols + c;
                    verts[idx] = new Vector3(cx * radii[r], ys[r], sz * radii[r]);
                    norms[idx] = new Vector3(cx, -0.25f, sz).normalized;
                    uvs[idx] = new Vector2(u, v);
                    colors[idx] = new Color32(255, 255, 255, alphas[r]);
                }
            }

            var tris = new List<int>((rows - 1) * segs * 6);
            for (int r = 0; r < rows - 1; r++)
            {
                int r0 = r * cols;
                int r1 = (r + 1) * cols;
                for (int c = 0; c < segs; c++)
                {
                    int p00 = r0 + c;
                    int p01 = p00 + 1;
                    int p10 = r1 + c;
                    int p11 = p10 + 1;
                    Vector3 refN = (norms[p00] + norms[p01]).normalized;
                    AddTriOutwardArray(verts, tris, p00, p01, p11, refN);
                    AddTriOutwardArray(verts, tris, p00, p11, p10, refN);
                }
            }

            var mesh = new Mesh();
            mesh.name = "PowerUp_TornadoBand";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  TELEPORT — vertical glowing portal torus hoop
        // =====================================================================================

        public static Mesh PortalRing()
        {
            return MeshKit.GetOrCreateShared("PowerUp_PortalRing", () =>
                MeshKit.TorusRing(1.52f, 0.095f, 28));
        }

        // =====================================================================================
        //  SHARED GEOMETRY HELPERS
        // =====================================================================================

        static void AppendOrientedBox(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                                      Vector3 center, Vector3 axFwd, Vector3 axRight,
                                      float lenFwd, float lenUp, float lenRight)
        {
            Vector3 f = axFwd.normalized;
            Vector3 r = axRight.normalized;
            Vector3 u = Vector3.Cross(f, r).normalized;
            r = Vector3.Cross(u, f).normalized;

            Vector3 hf = f * (lenFwd * 0.5f);
            Vector3 hu = u * (lenUp * 0.5f);
            Vector3 hr = r * (lenRight * 0.5f);

            Vector3[] c =
            {
                center - hf - hu - hr, // 0
                center + hf - hu - hr, // 1
                center + hf - hu + hr, // 2
                center - hf - hu + hr, // 3
                center - hf + hu - hr, // 4
                center + hf + hu - hr, // 5
                center + hf + hu + hr, // 6
                center - hf + hu + hr  // 7
            };

            int[,] faces =
            {
                { 4, 5, 6, 7 }, // +U
                { 0, 3, 2, 1 }, // -U
                { 1, 2, 6, 5 }, // +F
                { 0, 4, 7, 3 }, // -F
                { 2, 3, 7, 6 }, // +R
                { 0, 1, 5, 4 }  // -R
            };
            Vector3[] fNorms = { u, -u, f, -f, r, -r };

            for (int fi = 0; fi < 6; fi++)
            {
                int vBase = verts.Count;
                for (int corner = 0; corner < 4; corner++)
                {
                    verts.Add(c[faces[fi, corner]]);
                    uvs.Add(new Vector2(corner == 1 || corner == 2 ? 1f : 0f, corner >= 2 ? 1f : 0f));
                }
                AddTriOutward(verts, tris, vBase, vBase + 1, vBase + 2, fNorms[fi]);
                AddTriOutward(verts, tris, vBase, vBase + 2, vBase + 3, fNorms[fi]);
            }
        }

        static void AddTriOutward(List<Vector3> verts, List<int> tris, int i0, int i1, int i2, Vector3 refNormal)
        {
            Vector3 cross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
            if (Vector3.Dot(cross, refNormal) >= 0f)
            {
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
            }
            else
            {
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
            }
        }

        static void AddTriOutwardArray(Vector3[] verts, List<int> tris, int i0, int i1, int i2, Vector3 refNormal)
        {
            Vector3 cross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
            if (Vector3.Dot(cross, refNormal) >= 0f)
            {
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
            }
            else
            {
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
            }
        }

        static Mesh FinalizeSmoothMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            var vArr = verts.ToArray();
            var tArr = tris.ToArray();
            var norms = new Vector3[vArr.Length];

            for (int i = 0; i < tArr.Length; i += 3)
            {
                int i0 = tArr[i];
                int i1 = tArr[i + 1];
                int i2 = tArr[i + 2];
                Vector3 cross = Vector3.Cross(vArr[i1] - vArr[i0], vArr[i2] - vArr[i0]);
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
            mesh.name = name;
            mesh.vertices = vArr;
            mesh.normals = norms;
            mesh.uv = uvs.ToArray();
            mesh.triangles = tArr;
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh FinalizeFlatMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            int triCount = tris.Count;
            var outV = new Vector3[triCount];
            var outN = new Vector3[triCount];
            var outUv = new Vector2[triCount];
            var outT = new int[triCount];

            for (int i = 0; i < triCount; i += 3)
            {
                Vector3 v0 = verts[tris[i]];
                Vector3 v1 = verts[tris[i + 1]];
                Vector3 v2 = verts[tris[i + 2]];
                Vector3 cross = Vector3.Cross(v1 - v0, v2 - v0);
                float sq = cross.sqrMagnitude;
                Vector3 n = sq > 1e-12f ? cross / Mathf.Sqrt(sq) : Vector3.up;

                outV[i] = v0;     outN[i] = n;     outUv[i] = uvs[tris[i]];     outT[i] = i;
                outV[i + 1] = v1; outN[i + 1] = n; outUv[i + 1] = uvs[tris[i + 1]]; outT[i + 1] = i + 1;
                outV[i + 2] = v2; outN[i + 2] = n; outUv[i + 2] = uvs[tris[i + 2]]; outT[i + 2] = i + 2;
            }

            var mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = outV;
            mesh.normals = outN;
            mesh.uv = outUv;
            mesh.triangles = outT;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
