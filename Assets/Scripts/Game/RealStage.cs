using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Procedural photorealistic scenery meshes for the Garage (old brick workshop in morning
    /// light), Menu Paddock (early-summer club race on a meadow), and Victory Podium (painted
    /// planks, steel edges and stretched canvas back wall).
    /// Built with <see cref="SceneryMeshBuilder"/> while <see cref="SceneryMeshBuilder.BakeSurfaces"/>
    /// is temporarily enabled and restored in <c>finally</c>. All runtime meshes are appended to
    /// <paramref name="ownedMeshes"/> so callers destroy them cleanly on Hide.
    /// Never uses letters, numbers (except podium 1/2/3 plates) or brand marks.
    /// </summary>
    public static class RealStage
    {
        // ================================================================================
        //  GARAGE — OLD BRICK WORKSHOP IN MORNING LIGHT
        // ================================================================================

        /// <summary>
        /// Builds the real-look brick workshop under <paramref name="parent"/>.
        /// Keeps the turntable bay (radius 3.6 m around origin) and the camera corridor (z &lt; 0)
        /// completely clear, and extends walls, floor and roof so 4:3 through 21:9 never see edges.
        /// </summary>
        public static void BuildGarage(Transform parent, LookTier tier, List<Mesh> ownedMeshes)
        {
            if (parent == null) return;
            bool best = tier >= LookTier.Best;

            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                var solid = new SceneryMeshBuilder();
                var windowGlow = new SceneryMeshBuilder();
                var bulbGlow = new SceneryMeshBuilder();

                BuildGarageFloor(solid, best);
                BuildGarageWallsAndRoof(solid, windowGlow, best);
                BuildGarageWorkbenchAndTools(solid, best);
                BuildGarageToolChest(solid);
                BuildGarageHelmetShelf(solid, best);
                BuildGarageTyreStacks(solid, best);
                BuildGarageCansAndJack(solid, best);
                BuildGarageHoistAndCables(solid, best);
                BuildGarageLamps(solid, bulbGlow, best);

                Mesh roomMesh = solid.ToMesh("RealGarage_Workshop");
                ownedMeshes.Add(roomMesh);
                GameObject roomGo = Build.MeshObject("RealGarage_Workshop", parent, roomMesh, RealLook.Surface(), false);
                // Keep enclosed brick walls & corrugated roof non-casting so the directional morning key
                // light from the left steel window illuminates the car, rider and concrete floor cleanly
                // while the hero car and rider cast soft shadows onto the floor (window sunbeam is vertex-baked).
                SetSceneryShadows(roomGo, castShadows: false, receiveShadows: true);

                // Warm sunlit dusty glass panes (soft glow just below bloom threshold -> crisp room reflections, zero bloom haze).
                Mesh winMesh = windowGlow.ToMesh("RealGarage_WindowPanes");
                ownedMeshes.Add(winMesh);
                Material winMat = RealLook.Glow(new Color(1.00f, 0.92f, 0.78f), 1.32f);
                GameObject winGo = Build.MeshObject("RealGarage_WindowPanes", parent, winMesh, winMat, false);
                SetSceneryShadows(winGo, castShadows: false, receiveShadows: false);

                // Warm enamel-lamp bulbs (subtle HDR glow reflected in car clear coat).
                Mesh bulbMesh = bulbGlow.ToMesh("RealGarage_LampBulbs");
                ownedMeshes.Add(bulbMesh);
                Material bulbMat = RealLook.Glow(new Color(1.00f, 0.85f, 0.58f), 2.35f);
                GameObject bulbGo = Build.MeshObject("RealGarage_LampBulbs", parent, bulbMesh, bulbMat, false);
                SetSceneryShadows(bulbGo, castShadows: false, receiveShadows: false);
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        static void BuildGarageFloor(SceneryMeshBuilder b, bool best)
        {
            // Subdivided main bay floor so morning window light patch, oil stains & wall AO bake smoothly.
            const float xMin = -10.0f, xMax = 10.0f;
            const float zMin = -14.0f, zMax = 6.0f;
            int cols = best ? 24 : 16;
            int rows = best ? 24 : 16;
            float dx = (xMax - xMin) / cols;
            float dz = (zMax - zMin) / rows;

            SetSurf(b, RealLook.ConcreteFloor, tint: 0.45f, turn: false, shade: 0f);

            for (int r = 0; r < rows; r++)
            {
                float z0 = zMin + r * dz;
                float z1 = z0 + dz;
                for (int c = 0; c < cols; c++)
                {
                    float x0 = xMin + c * dx;
                    float x1 = x0 + dx;

                    Color c00 = SampleGarageFloorColor(x0, z0);
                    Color c01 = SampleGarageFloorColor(x0, z1);
                    Color c11 = SampleGarageFloorColor(x1, z1);
                    Color c10 = SampleGarageFloorColor(x1, z0);

                    b.AddFlatQuad(
                        new Vector3(x0, 0f, z0),
                        new Vector3(x0, 0f, z1),
                        new Vector3(x1, 0f, z1),
                        new Vector3(x1, 0f, z0),
                        c00, c01, c11, c10);
                }
            }

            // Outer apron beyond main bay (prevents any floor gap behind camera on 4:3/21:9).
            Color outerCol = new Color(0.36f, 0.35f, 0.33f);
            b.AddFlatQuad(
                new Vector3(-28f, -0.004f, -26f),
                new Vector3(-28f, -0.004f, -13.9f),
                new Vector3( 28f, -0.004f, -13.9f),
                new Vector3( 28f, -0.004f, -26f),
                outerCol, outerCol, outerCol, outerCol);

            // Concrete expansion joints (recessed narrow dark seams on 3.2 m grid).
            SetSurf(b, RealLook.ConcreteFloor, tint: 0.30f, turn: false, shade: 0.55f);
            Color jointCol = new Color(0.19f, 0.19f, 0.18f);
            float[] jointXs = { -6.4f, -3.2f, 0.0f, 3.2f, 6.4f };
            for (int i = 0; i < jointXs.Length; i++)
                AddFloorStrip(b, new Vector3(jointXs[i], 0.002f, -4.0f), 0.030f, 19.6f, jointCol);

            float[] jointZs = { -9.6f, -6.4f, -3.2f, 0.0f, 3.2f };
            for (int i = 0; i < jointZs.Length; i++)
                AddFloorStrip(b, new Vector3(0f, 0.002f, jointZs[i]), 19.6f, 0.030f, jointCol);

            // Thin worn yellow safety ring around the turntable bay (radius 2.58..2.69 m) with chipped wear.
            int ringSegs = best ? 56 : 36;
            const float rIn = 2.58f;
            const float rOut = 2.69f;
            SetSurf(b, RealLook.ConcreteFloor, tint: 0.22f, turn: false, shade: 0.05f);
            Color wornYellowA = new Color(0.76f, 0.62f, 0.22f);
            Color wornYellowB = new Color(0.56f, 0.47f, 0.23f);

            for (int i = 0; i < ringSegs; i++)
            {
                float a0 = (i / (float)ringSegs) * (Mathf.PI * 2f);
                float a1 = ((i + 1) / (float)ringSegs) * (Mathf.PI * 2f);
                float wear = SceneryNoise.Hash(i, 19, 7);
                // Small natural chipped gaps where wheels rolled over the painted line.
                if (wear < 0.09f) continue;

                Color segCol = Color.Lerp(wornYellowB, wornYellowA, Mathf.Clamp01((wear - 0.09f) * 1.35f));
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                AddQuadUp(b,
                    new Vector3(c0 * rIn, 0.004f, s0 * rIn),
                    new Vector3(c0 * rOut, 0.004f, s0 * rOut),
                    new Vector3(c1 * rOut, 0.004f, s1 * rOut),
                    new Vector3(c1 * rIn, 0.004f, s1 * rIn),
                    segCol, segCol, segCol, segCol);
            }

            // Flush weathered steel turntable outer curb ring (TreadPlate).
            SetSurf(b, RealLook.TreadPlate, tint: 0.50f, turn: false, shade: 0.16f);
            Color steelRim = new Color(0.28f, 0.28f, 0.27f);
            const float trIn = 2.48f, trOut = 2.57f;
            int steelSegs = best ? 44 : 28;
            for (int i = 0; i < steelSegs; i++)
            {
                float a0 = (i / (float)steelSegs) * (Mathf.PI * 2f);
                float a1 = ((i + 1) / (float)steelSegs) * (Mathf.PI * 2f);
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                AddQuadUp(b,
                    new Vector3(c0 * trIn, 0.003f, s0 * trIn),
                    new Vector3(c0 * trOut, 0.003f, s0 * trOut),
                    new Vector3(c1 * trOut, 0.003f, s1 * trOut),
                    new Vector3(c1 * trIn, 0.003f, s1 * trIn),
                    steelRim, steelRim, steelRim, steelRim);
            }

            // Rectangular floor drain grate behind right rear of bay (TreadPlate).
            AddBox(b, new Vector3(1.95f, 0.004f, 3.65f), new Vector3(0.95f, 0.012f, 0.34f),
                Vector3.zero, new Color(0.24f, 0.24f, 0.23f));
        }

        static Color SampleGarageFloorColor(float x, float z)
        {
            // Base warm-grey aged workshop concrete.
            float nA = SceneryNoise.Fbm2D(x * 0.22f + 13.7f, z * 0.22f - 5.1f, 3);
            float nB = SceneryNoise.Fbm2D(x * 0.78f - 4.2f, z * 0.78f + 9.4f, 2);
            float baseTone = 0.44f + (nA - 0.5f) * 0.08f + (nB - 0.5f) * 0.05f;
            float r = baseTone * 1.02f;
            float g = baseTone * 1.00f;
            float bl = baseTone * 0.96f;

            // Subtle wall & corner occlusion darkening.
            float backEdge = Mathf.Clamp01((5.6f - z) / 2.2f);
            float sideEdge = Mathf.Clamp01((9.6f - Mathf.Abs(x)) / 2.4f);
            float wallAo = Mathf.Lerp(0.68f, 1.0f, backEdge * sideEdge);
            r *= wallAo; g *= wallAo; bl *= wallAo;

            // Organic oil stains (darker brown-charcoal pools near work areas and under sump zone).
            float oil = 0f;
            oil = Mathf.Max(oil, OilPatch(x, z, 0.35f, -0.35f, 1.05f, 0.75f, nB) * 0.34f);
            oil = Mathf.Max(oil, OilPatch(x, z, 2.25f, 3.85f, 1.15f, 0.85f, nA) * 0.52f);
            oil = Mathf.Max(oil, OilPatch(x, z, -1.55f, 3.10f, 0.80f, 0.60f, nB) * 0.38f);
            oil = Mathf.Max(oil, OilPatch(x, z, 4.90f, 3.90f, 0.90f, 0.65f, nA) * 0.42f);
            oil = Mathf.Max(oil, OilPatch(x, z, -4.40f, 3.60f, 0.85f, 0.70f, nB) * 0.34f);
            float oilDark = 1f - oil;
            r *= oilDark;
            g *= oilDark * (1f - oil * 0.06f);
            bl *= oilDark * (1f - oil * 0.14f);

            // Warm morning sunlight patch cast onto the concrete floor from the left & back-left steel windows
            // (vertex-baked light patch, NOT an extra real light!).
            // Patch 1: angled morning sunbeam entering from left wall window (-9.5, z -3..+3) onto floor.
            float beamU = (x + 2.8f) * 0.84f + (z - 0.6f) * 0.54f;
            float beamV = -(x + 2.8f) * 0.54f + (z - 0.6f) * 0.84f;
            float patch1 = (1f - SceneryNoise.SmoothStep(1.6f, 3.5f, Mathf.Abs(beamU)))
                         * (1f - SceneryNoise.SmoothStep(1.5f, 3.2f, Mathf.Abs(beamV)));
            // Subtle window-mullion grid shadow across the sunbeam.
            float mulX = Mathf.Abs(Mathf.Sin(beamU * 2.5f));
            float mulZ = Mathf.Abs(Mathf.Sin(beamV * 2.1f));
            float mullion = Mathf.Lerp(0.86f, 1.0f, SceneryNoise.SmoothStep(0.08f, 0.28f, Mathf.Min(mulX, mulZ)));
            patch1 *= mullion;

            // Patch 2: softer warm daylight spill beneath the back-left window (-5.8..-2.3, z ~ 2.4..5.4).
            float patch2 = (1f - SceneryNoise.SmoothStep(1.1f, 2.3f, Mathf.Abs(x + 4.1f)))
                         * (1f - SceneryNoise.SmoothStep(0.6f, 2.6f, Mathf.Abs(z - 4.1f))) * 0.72f;

            float sunPatch = Mathf.Clamp01(Mathf.Max(patch1, patch2));
            r = Mathf.Clamp01(r + sunPatch * 0.24f);
            g = Mathf.Clamp01(g + sunPatch * 0.20f);
            bl = Mathf.Clamp01(bl + sunPatch * 0.12f);

            return new Color(r, g, bl, 1f);
        }

        static float OilPatch(float x, float z, float cx, float cz, float rx, float rz, float noise)
        {
            float dx = (x - cx) / rx;
            float dz = (z - cz) / rz;
            float d = Mathf.Sqrt(dx * dx + dz * dz) + (noise - 0.5f) * 0.38f;
            return 1f - SceneryNoise.SmoothStep(0.32f, 1.05f, d);
        }

        static void BuildGarageWallsAndRoof(SceneryMeshBuilder b, SceneryMeshBuilder winGlow, bool best)
        {
            const float backZ = 5.60f;
            const float wallL = -9.60f;
            const float wallR = 9.60f;
            const float frontZ = -24.0f;
            const float wallH = 6.20f;
            const float dadoH = 1.40f;
            const float skirtH = 0.24f;

            Color skirtCol = new Color(0.34f, 0.33f, 0.31f);
            Color dadoTop = new Color(0.34f, 0.45f, 0.44f);   // weathered workshop slate-teal paint
            Color dadoBot = new Color(0.24f, 0.33f, 0.32f);   // darker scuffed lower paint
            Color brickMain = new Color(0.66f, 0.46f, 0.36f);
            Color brickWarm = new Color(0.72f, 0.52f, 0.40f);
            Color brickShade = new Color(0.50f, 0.35f, 0.28f);
            Color plasterTop = new Color(0.66f, 0.62f, 0.55f);
            Color plasterLow = new Color(0.56f, 0.52f, 0.46f);
            Color trimSteel = new Color(0.22f, 0.23f, 0.24f);

            // ---- BACK WALL (z = +5.60) with big steel window opening at x in [-5.85, -2.35], y in [1.48, 4.75] ----
            const float winX0 = -5.85f, winX1 = -2.35f;
            const float winY0 = 1.48f, winY1 = 4.75f;

            // Stone skirting across full back wall + outer wings.
            SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.28f);
            AddQuadFacing(b,
                new Vector3(-32f, 0f, backZ), new Vector3(-32f, skirtH, backZ),
                new Vector3( 32f, skirtH, backZ), new Vector3( 32f, 0f, backZ),
                Vector3.back, skirtCol, skirtCol, skirtCol, skirtCol);

            // Worn painted lower band (dado) across full back wall + wings (WornPlaster).
            SetSurf(b, RealLook.WornPlaster, tint: 0.30f, turn: false, shade: 0.14f);
            AddQuadFacing(b,
                new Vector3(-32f, skirtH, backZ), new Vector3(-32f, dadoH, backZ),
                new Vector3( 32f, dadoH, backZ), new Vector3( 32f, skirtH, backZ),
                Vector3.back, dadoBot, dadoTop, dadoTop, dadoBot);

            // Subtle worn timber/steel dado rail cap.
            SetSurf(b, RealLook.Planks, tint: 0.45f, turn: false, shade: 0.20f);
            AddBox(b, new Vector3(0f, dadoH + 0.03f, backZ - 0.035f), new Vector3(19.2f, 0.06f, 0.07f),
                Vector3.zero, new Color(0.32f, 0.25f, 0.19f));

            // Back wall upper bays around the back-left steel window:
            // Left of window (RedBrick), extending well off-screen for 21:9.
            SetSurf(b, RealLook.RedBrick, tint: 0.60f, turn: false, shade: 0.08f);
            AddQuadFacing(b,
                new Vector3(-32f, dadoH, backZ), new Vector3(-32f, wallH + 1.8f, backZ),
                new Vector3(winX0, wallH + 1.8f, backZ), new Vector3(winX0, dadoH, backZ),
                Vector3.back, brickWarm, brickShade, brickShade, brickWarm);

            // Strip under window (dadoH..winY0) & header above window (winY1..wallH+1.8).
            AddQuadFacing(b,
                new Vector3(winX0, dadoH, backZ), new Vector3(winX0, winY0, backZ),
                new Vector3(winX1, winY0, backZ), new Vector3(winX1, dadoH, backZ),
                Vector3.back, brickWarm, brickWarm, brickWarm, brickWarm);
            AddQuadFacing(b,
                new Vector3(winX0, winY1, backZ), new Vector3(winX0, wallH + 1.8f, backZ),
                new Vector3(winX1, wallH + 1.8f, backZ), new Vector3(winX1, winY1, backZ),
                Vector3.back, brickMain, brickShade, brickShade, brickMain);

            // Centre bay between window and workbench right pilaster (winX1..-0.05 = RedBrick, -0.05..+4.45 = aged WornPlaster patch over brick, +4.45..+32 = RedBrick).
            AddQuadFacing(b,
                new Vector3(winX1, dadoH, backZ), new Vector3(winX1, wallH + 1.8f, backZ),
                new Vector3( 0.15f, wallH + 1.8f, backZ), new Vector3( 0.15f, dadoH, backZ),
                Vector3.back, brickWarm, brickShade, brickShade, brickMain);

            SetSurf(b, RealLook.WornPlaster, tint: 0.58f, turn: false, shade: 0.08f);
            AddQuadFacing(b,
                new Vector3(0.15f, dadoH, backZ), new Vector3(0.15f, 4.45f, backZ),
                new Vector3(4.35f, 4.45f, backZ), new Vector3(4.35f, dadoH, backZ),
                Vector3.back, plasterLow, plasterTop, plasterTop, plasterLow);

            SetSurf(b, RealLook.RedBrick, tint: 0.60f, turn: false, shade: 0.08f);
            AddQuadFacing(b,
                new Vector3(0.15f, 4.45f, backZ), new Vector3(0.15f, wallH + 1.8f, backZ),
                new Vector3(4.35f, wallH + 1.8f, backZ), new Vector3(4.35f, 4.45f, backZ),
                Vector3.back, brickMain, brickShade, brickShade, brickMain);

            AddQuadFacing(b,
                new Vector3(4.35f, dadoH, backZ), new Vector3(4.35f, wallH + 1.8f, backZ),
                new Vector3(32f, wallH + 1.8f, backZ), new Vector3(32f, dadoH, backZ),
                Vector3.back, brickMain, brickShade, brickShade, brickMain);

            // Projecting RedBrick structural pilasters on back wall for real architectural depth.
            float[] pilasterXs = { -9.40f, -6.12f, -2.08f, 4.45f, 9.40f };
            for (int i = 0; i < pilasterXs.Length; i++)
            {
                float px = pilasterXs[i];
                SetSurf(b, RealLook.RedBrick, tint: 0.62f, turn: false, shade: 0.12f);
                AddBox(b, new Vector3(px, (wallH + dadoH) * 0.5f, backZ - 0.11f),
                    new Vector3(0.46f, wallH - dadoH, 0.22f), Vector3.zero, brickMain);
                SetSurf(b, RealLook.WornPlaster, tint: 0.30f, turn: false, shade: 0.18f);
                AddBox(b, new Vector3(px, (dadoH + skirtH) * 0.5f, backZ - 0.11f),
                    new Vector3(0.46f, dadoH - skirtH, 0.22f), Vector3.zero, dadoBot);
                SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.26f);
                AddBox(b, new Vector3(px, skirtH * 0.5f, backZ - 0.12f),
                    new Vector3(0.50f, skirtH, 0.24f), Vector3.zero, skirtCol);
            }

            // Big steel factory window #1 (back-left bay, directly visible behind rider).
            BuildSteelFactoryWindowBack(b, winGlow, winX0, winX1, winY0, winY1, backZ, 4, 5, trimSteel);

            // ---- LEFT SIDE WALL (x = -9.60, morning window side) ----
            const float lwZ0 = -3.40f, lwZ1 = 3.00f;
            const float lwY0 = 1.48f, lwY1 = 4.75f;

            SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.28f);
            AddQuadFacing(b,
                new Vector3(wallL, 0f, frontZ), new Vector3(wallL, skirtH, frontZ),
                new Vector3(wallL, skirtH, backZ), new Vector3(wallL, 0f, backZ),
                Vector3.right, skirtCol, skirtCol, skirtCol, skirtCol);

            SetSurf(b, RealLook.WornPlaster, tint: 0.30f, turn: false, shade: 0.12f);
            AddQuadFacing(b,
                new Vector3(wallL, skirtH, frontZ), new Vector3(wallL, dadoH, frontZ),
                new Vector3(wallL, dadoH, backZ), new Vector3(wallL, skirtH, backZ),
                Vector3.right, dadoBot, dadoTop, dadoTop, dadoBot);

            SetSurf(b, RealLook.RedBrick, tint: 0.60f, turn: false, shade: 0.06f);
            // Front of left window
            AddQuadFacing(b,
                new Vector3(wallL, dadoH, frontZ), new Vector3(wallL, wallH + 1.8f, frontZ),
                new Vector3(wallL, wallH + 1.8f, lwZ0), new Vector3(wallL, dadoH, lwZ0),
                Vector3.right, brickWarm, brickShade, brickShade, brickWarm);
            // Rear of left window
            AddQuadFacing(b,
                new Vector3(wallL, dadoH, lwZ1), new Vector3(wallL, wallH + 1.8f, lwZ1),
                new Vector3(wallL, wallH + 1.8f, backZ), new Vector3(wallL, dadoH, backZ),
                Vector3.right, brickWarm, brickShade, brickShade, brickWarm);
            // Under & above left window
            AddQuadFacing(b,
                new Vector3(wallL, dadoH, lwZ0), new Vector3(wallL, lwY0, lwZ0),
                new Vector3(wallL, lwY0, lwZ1), new Vector3(wallL, dadoH, lwZ1),
                Vector3.right, brickWarm, brickWarm, brickWarm, brickWarm);
            AddQuadFacing(b,
                new Vector3(wallL, lwY1, lwZ0), new Vector3(wallL, wallH + 1.8f, lwZ0),
                new Vector3(wallL, wallH + 1.8f, lwZ1), new Vector3(wallL, lwY1, lwZ1),
                Vector3.right, brickMain, brickShade, brickShade, brickMain);

            BuildSteelFactoryWindowLeft(b, winGlow, wallL, lwZ0, lwZ1, lwY0, lwY1, 5, 5, trimSteel);

            // ---- RIGHT SIDE WALL (x = +9.60, brick & plaster bays) ----
            SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.28f);
            AddQuadFacing(b,
                new Vector3(wallR, 0f, backZ), new Vector3(wallR, skirtH, backZ),
                new Vector3(wallR, skirtH, frontZ), new Vector3(wallR, 0f, frontZ),
                Vector3.left, skirtCol, skirtCol, skirtCol, skirtCol);

            SetSurf(b, RealLook.WornPlaster, tint: 0.30f, turn: false, shade: 0.16f);
            AddQuadFacing(b,
                new Vector3(wallR, skirtH, backZ), new Vector3(wallR, dadoH, backZ),
                new Vector3(wallR, dadoH, frontZ), new Vector3(wallR, skirtH, frontZ),
                Vector3.left, dadoBot, dadoTop, dadoTop, dadoBot);

            SetSurf(b, RealLook.RedBrick, tint: 0.60f, turn: false, shade: 0.10f);
            AddQuadFacing(b,
                new Vector3(wallR, dadoH, backZ), new Vector3(wallR, wallH + 1.8f, backZ),
                new Vector3(wallR, wallH + 1.8f, frontZ), new Vector3(wallR, dadoH, frontZ),
                Vector3.left, brickMain, brickShade, brickShade, brickMain);

            // Right wall plaster work bay panel + side pilasters.
            SetSurf(b, RealLook.WornPlaster, tint: 0.58f, turn: false, shade: 0.12f);
            AddQuadFacing(b,
                new Vector3(wallR - 0.02f, dadoH, 3.6f), new Vector3(wallR - 0.02f, 4.6f, 3.6f),
                new Vector3(wallR - 0.02f, 4.6f, -3.6f), new Vector3(wallR - 0.02f, dadoH, -3.6f),
                Vector3.left, plasterLow, plasterTop, plasterTop, plasterLow);

            float[] sidePilasterZs = { 3.5f, -3.7f, -10.5f };
            for (int i = 0; i < sidePilasterZs.Length; i++)
            {
                SetSurf(b, RealLook.RedBrick, tint: 0.60f, turn: false, shade: 0.12f);
                AddBox(b, new Vector3(wallR - 0.11f, (wallH + dadoH) * 0.5f, sidePilasterZs[i]),
                    new Vector3(0.22f, wallH - dadoH, 0.44f), Vector3.zero, brickMain);
                AddBox(b, new Vector3(wallL + 0.11f, (wallH + dadoH) * 0.5f, sidePilasterZs[i]),
                    new Vector3(0.22f, wallH - dadoH, 0.44f), Vector3.zero, brickMain);
            }

            // Close behind camera far at z = -24 m so reflection probe sees a full 4-walled workshop (never sky void).
            SetSurf(b, RealLook.RedBrick, tint: 0.55f, turn: false, shade: 0.24f);
            AddQuadFacing(b,
                new Vector3(wallR, 0f, frontZ), new Vector3(wallR, wallH + 1.8f, frontZ),
                new Vector3(wallL, wallH + 1.8f, frontZ), new Vector3(wallL, 0f, frontZ),
                Vector3.forward, brickShade, brickShade, brickShade, brickShade);

            // ---- WOODEN ROOF BEAMS (Planks) & CORRUGATED ROOF ABOVE ----
            Color timberMain = new Color(0.38f, 0.28f, 0.20f);
            Color timberDark = new Color(0.28f, 0.20f, 0.14f);
            Color corrRoofCol = new Color(0.38f, 0.40f, 0.39f);

            // Pitched corrugated roof sloping down gently from ridge (x = 0, y = 7.75) to eaves (x = +-9.6, y = 6.20).
            const float ridgeY = 7.75f;
            SetSurf(b, RealLook.Corrugated, tint: 0.55f, turn: false, shade: 0.24f);
            // Left roof slope (facing inward/downward +X, -Y)
            AddQuadFacing(b,
                new Vector3(wallL - 0.3f, wallH, backZ + 0.4f),
                new Vector3(0f, ridgeY, backZ + 0.4f),
                new Vector3(0f, ridgeY, frontZ - 0.4f),
                new Vector3(wallL - 0.3f, wallH, frontZ - 0.4f),
                new Vector3(0.2f, -1f, 0f), corrRoofCol, corrRoofCol, corrRoofCol, corrRoofCol);
            // Right roof slope (facing inward/downward -X, -Y)
            AddQuadFacing(b,
                new Vector3(0f, ridgeY, backZ + 0.4f),
                new Vector3(wallR + 0.3f, wallH, backZ + 0.4f),
                new Vector3(wallR + 0.3f, wallH, frontZ - 0.4f),
                new Vector3(0f, ridgeY, frontZ - 0.4f),
                new Vector3(-0.2f, -1f, 0f), corrRoofCol, corrRoofCol, corrRoofCol, corrRoofCol);

            // Longitudinal timber ridge beam & purlins running along Z.
            SetSurf(b, RealLook.Planks, tint: 0.60f, turn: false, shade: 0.26f);
            AddBox(b, new Vector3(0f, ridgeY - 0.16f, (backZ + frontZ) * 0.5f),
                new Vector3(0.22f, 0.28f, backZ - frontZ), Vector3.zero, timberDark);
            float[] purlinXs = { -6.2f, -3.1f, 3.1f, 6.2f };
            for (int i = 0; i < purlinXs.Length; i++)
            {
                float px = purlinXs[i];
                float py = Mathf.Lerp(ridgeY, wallH, Mathf.Abs(px) / 9.6f) - 0.14f;
                AddBox(b, new Vector3(px, py, (backZ + frontZ) * 0.5f),
                    new Vector3(0.14f, 0.18f, backZ - frontZ), Vector3.zero, timberDark);
            }

            // Wooden roof trusses spanning left-to-right every 3.6 m.
            int trussCount = best ? 7 : 5;
            for (int t = 0; t < trussCount; t++)
            {
                float tz = backZ - 1.15f - t * 3.55f;
                SetSurf(b, RealLook.Planks, tint: 0.62f, turn: false, shade: 0.22f);

                // Horizontal bottom tie beam
                AddBox(b, new Vector3(0f, 5.85f, tz), new Vector3(19.2f, 0.24f, 0.20f), Vector3.zero, timberMain);
                // Central vertical king post
                AddBox(b, new Vector3(0f, 6.72f, tz), new Vector3(0.20f, 1.65f, 0.18f), Vector3.zero, timberDark);
                // Left & right pitched top rafters
                AddBeamBetween(b, new Vector3(wallL, wallH - 0.08f, tz), new Vector3(0f, ridgeY - 0.12f, tz), 0.18f, 0.22f, timberMain);
                AddBeamBetween(b, new Vector3(wallR, wallH - 0.08f, tz), new Vector3(0f, ridgeY - 0.12f, tz), 0.18f, 0.22f, timberMain);
                // Diagonal struts & wall knee braces
                AddBeamBetween(b, new Vector3(0f, 5.95f, tz), new Vector3(-3.8f, 6.95f, tz), 0.14f, 0.14f, timberDark);
                AddBeamBetween(b, new Vector3(0f, 5.95f, tz), new Vector3( 3.8f, 6.95f, tz), 0.14f, 0.14f, timberDark);
                AddBeamBetween(b, new Vector3(wallL + 0.05f, 4.75f, tz), new Vector3(wallL + 1.35f, 5.85f, tz), 0.16f, 0.16f, timberDark);
                AddBeamBetween(b, new Vector3(wallR - 0.05f, 4.75f, tz), new Vector3(wallR - 1.35f, 5.85f, tz), 0.16f, 0.16f, timberDark);

                // Iron tie-strap gusset at the centre king-post joint.
                SetSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.24f);
                AddBox(b, new Vector3(0f, 5.92f, tz), new Vector3(0.46f, 0.34f, 0.23f), Vector3.zero, trimSteel);
            }
        }

        static void BuildSteelFactoryWindowBack(SceneryMeshBuilder b, SceneryMeshBuilder winGlow,
                                                float x0, float x1, float y0, float y1, float wallZ,
                                                int cols, int rows, Color steelCol)
        {
            float w = x1 - x0;
            float h = y1 - y0;
            float cx = (x0 + x1) * 0.5f;
            float cy = (y0 + y1) * 0.5f;
            const float depth = 0.34f;
            float paneZ = wallZ + depth;

            // Sunlit deep brick/plaster reveal jambs & lintel.
            SetSurf(b, RealLook.RedBrick, tint: 0.55f, turn: false, shade: 0.04f);
            Color revealLit = new Color(0.76f, 0.60f, 0.48f);
            Color revealShd = new Color(0.56f, 0.42f, 0.34f);
            // Left reveal (facing +X)
            AddQuadFacing(b,
                new Vector3(x0, y0, wallZ), new Vector3(x0, y1, wallZ),
                new Vector3(x0, y1, paneZ), new Vector3(x0, y0, paneZ),
                Vector3.right, revealLit, revealLit, revealLit, revealLit);
            // Right reveal (facing -X)
            AddQuadFacing(b,
                new Vector3(x1, y0, paneZ), new Vector3(x1, y1, paneZ),
                new Vector3(x1, y1, wallZ), new Vector3(x1, y0, wallZ),
                Vector3.left, revealShd, revealShd, revealShd, revealShd);
            // Top reveal (facing -Y)
            AddQuadFacing(b,
                new Vector3(x0, y1, wallZ), new Vector3(x1, y1, wallZ),
                new Vector3(x1, y1, paneZ), new Vector3(x0, y1, paneZ),
                Vector3.down, revealShd, revealShd, revealShd, revealShd);

            // Weathered projecting stone sill catching morning sun.
            SetSurf(b, RealLook.StoneBlock, tint: 0.50f, turn: false, shade: 0.04f);
            AddBox(b, new Vector3(cx, y0 - 0.04f, wallZ + depth * 0.40f),
                new Vector3(w + 0.24f, 0.10f, depth + 0.16f), Vector3.zero, new Color(0.68f, 0.64f, 0.57f));

            // Heavy steel lintel header above window.
            SetSurf(b, RealLook.RustMetal, tint: 0.50f, turn: false, shade: 0.18f);
            AddBox(b, new Vector3(cx, y1 + 0.09f, wallZ + 0.04f),
                new Vector3(w + 0.36f, 0.18f, 0.22f), Vector3.zero, steelCol);

            // Outer steel frame + grid of thin steel mullions (small panes).
            float frameZ = paneZ - 0.06f;
            AddBox(b, new Vector3(cx, y0 + 0.03f, frameZ), new Vector3(w, 0.06f, 0.07f), Vector3.zero, steelCol);
            AddBox(b, new Vector3(cx, y1 - 0.03f, frameZ), new Vector3(w, 0.06f, 0.07f), Vector3.zero, steelCol);
            AddBox(b, new Vector3(x0 + 0.03f, cy, frameZ), new Vector3(0.06f, h, 0.07f), Vector3.zero, steelCol);
            AddBox(b, new Vector3(x1 - 0.03f, cy, frameZ), new Vector3(0.06f, h, 0.07f), Vector3.zero, steelCol);

            for (int c = 1; c < cols; c++)
            {
                float mx = Mathf.Lerp(x0, x1, c / (float)cols);
                AddBox(b, new Vector3(mx, cy, frameZ), new Vector3(0.036f, h, 0.05f), Vector3.zero, steelCol);
            }
            for (int r = 1; r < rows; r++)
            {
                float my = Mathf.Lerp(y0, y1, r / (float)rows);
                AddBox(b, new Vector3(cx, my, frameZ), new Vector3(w, 0.036f, 0.05f), Vector3.zero, steelCol);
            }

            // Dusty glowing morning glass pane behind the steel mullions (top brighter warm sky, bottom dustier).
            SetSurf(winGlow, 0, tint: 0f, turn: false, shade: 0f);
            Color paneBot = new Color(0.84f, 0.78f, 0.66f);
            Color paneTop = new Color(1.00f, 0.98f, 0.92f);
            AddQuadFacing(winGlow,
                new Vector3(x0, y0, paneZ), new Vector3(x0, y1, paneZ),
                new Vector3(x1, y1, paneZ), new Vector3(x1, y0, paneZ),
                Vector3.back, paneBot, paneTop, paneTop, paneBot);
        }

        static void BuildSteelFactoryWindowLeft(SceneryMeshBuilder b, SceneryMeshBuilder winGlow,
                                                float wallX, float z0, float z1, float y0, float y1,
                                                int cols, int rows, Color steelCol)
        {
            float span = z1 - z0;
            float h = y1 - y0;
            float cz = (z0 + z1) * 0.5f;
            float cy = (y0 + y1) * 0.5f;
            const float depth = 0.34f;
            float paneX = wallX - depth;

            SetSurf(b, RealLook.RedBrick, tint: 0.55f, turn: false, shade: 0.04f);
            Color revealLit = new Color(0.76f, 0.60f, 0.48f);
            Color revealShd = new Color(0.56f, 0.42f, 0.34f);
            AddQuadFacing(b,
                new Vector3(paneX, y0, z0), new Vector3(paneX, y1, z0),
                new Vector3(wallX, y1, z0), new Vector3(wallX, y0, z0),
                Vector3.forward, revealLit, revealLit, revealLit, revealLit);
            AddQuadFacing(b,
                new Vector3(wallX, y0, z1), new Vector3(wallX, y1, z1),
                new Vector3(paneX, y1, z1), new Vector3(paneX, y0, z1),
                Vector3.back, revealShd, revealShd, revealShd, revealShd);
            AddQuadFacing(b,
                new Vector3(paneX, y1, z0), new Vector3(wallX, y1, z0),
                new Vector3(wallX, y1, z1), new Vector3(paneX, y1, z1),
                Vector3.down, revealShd, revealShd, revealShd, revealShd);

            SetSurf(b, RealLook.StoneBlock, tint: 0.50f, turn: false, shade: 0.04f);
            AddBox(b, new Vector3(wallX - depth * 0.40f, y0 - 0.04f, cz),
                new Vector3(depth + 0.16f, 0.10f, span + 0.24f), Vector3.zero, new Color(0.68f, 0.64f, 0.57f));

            SetSurf(b, RealLook.RustMetal, tint: 0.50f, turn: false, shade: 0.18f);
            float frameX = paneX + 0.06f;
            AddBox(b, new Vector3(frameX, y0 + 0.03f, cz), new Vector3(0.07f, 0.06f, span), Vector3.zero, steelCol);
            AddBox(b, new Vector3(frameX, y1 - 0.03f, cz), new Vector3(0.07f, 0.06f, span), Vector3.zero, steelCol);
            AddBox(b, new Vector3(frameX, cy, z0 + 0.03f), new Vector3(0.07f, h, 0.06f), Vector3.zero, steelCol);
            AddBox(b, new Vector3(frameX, cy, z1 - 0.03f), new Vector3(0.07f, h, 0.06f), Vector3.zero, steelCol);

            for (int c = 1; c < cols; c++)
            {
                float mz = Mathf.Lerp(z0, z1, c / (float)cols);
                AddBox(b, new Vector3(frameX, cy, mz), new Vector3(0.05f, h, 0.036f), Vector3.zero, steelCol);
            }
            for (int r = 1; r < rows; r++)
            {
                float my = Mathf.Lerp(y0, y1, r / (float)rows);
                AddBox(b, new Vector3(frameX, my, cz), new Vector3(0.05f, 0.036f, span), Vector3.zero, steelCol);
            }

            SetSurf(winGlow, 0, tint: 0f, turn: false, shade: 0f);
            Color paneBot = new Color(0.88f, 0.80f, 0.66f);
            Color paneTop = new Color(1.00f, 0.98f, 0.90f);
            AddQuadFacing(winGlow,
                new Vector3(paneX, y0, z0), new Vector3(paneX, y1, z0),
                new Vector3(paneX, y1, z1), new Vector3(paneX, y0, z1),
                Vector3.right, paneBot, paneTop, paneTop, paneBot);
        }

        static void BuildGarageWorkbenchAndTools(SceneryMeshBuilder b, bool best)
        {
            // Heavy timber workbench along back-right-center (x in +0.55..+4.05, z in +4.66..+5.48).
            const float bx = 2.30f;
            const float bz = 5.07f;
            const float bw = 3.50f;
            const float bd = 0.82f;
            const float bh = 0.90f;

            Color woodTop = new Color(0.46f, 0.35f, 0.24f);
            Color woodDark = new Color(0.32f, 0.23f, 0.16f);
            Color steelDark = new Color(0.26f, 0.27f, 0.28f);
            Color steelBright = new Color(0.58f, 0.59f, 0.60f);

            SetSurf(b, RealLook.Planks, tint: 0.65f, turn: false, shade: 0.08f);
            // Thick worn plank top + front edge wear
            AddBox(b, new Vector3(bx, bh - 0.04f, bz), new Vector3(bw, 0.08f, bd), Vector3.zero, woodTop);
            // Back splash lip
            AddBox(b, new Vector3(bx, bh + 0.05f, bz + bd * 0.5f - 0.03f), new Vector3(bw, 0.10f, 0.05f), Vector3.zero, woodDark);
            // Front apron & lower shelf
            AddBox(b, new Vector3(bx, bh - 0.14f, bz - bd * 0.5f + 0.06f), new Vector3(bw - 0.20f, 0.12f, 0.05f), Vector3.zero, woodDark);
            SetSurf(b, RealLook.Planks, tint: 0.65f, turn: false, shade: 0.28f);
            AddBox(b, new Vector3(bx, 0.24f, bz), new Vector3(bw - 0.18f, 0.05f, bd - 0.12f), Vector3.zero, woodDark);

            // 6 heavy timber legs (vertical grain)
            SetSurf(b, RealLook.Planks, tint: 0.60f, turn: true, shade: 0.22f);
            float[] legXs = { bx - bw * 0.5f + 0.10f, bx, bx + bw * 0.5f - 0.10f };
            float[] legZs = { bz - bd * 0.5f + 0.08f, bz + bd * 0.5f - 0.08f };
            for (int ix = 0; ix < legXs.Length; ix++)
                for (int iz = 0; iz < legZs.Length; iz++)
                    AddBox(b, new Vector3(legXs[ix], (bh - 0.08f) * 0.5f, legZs[iz]),
                        new Vector3(0.10f, bh - 0.08f, 0.10f), Vector3.zero, woodDark);

            // Heavy cast-steel bench vise bolted to front-left corner of workbench.
            Vector3 vp = new Vector3(0.92f, bh, 4.72f);
            Color viseBlue = new Color(0.24f, 0.34f, 0.42f);
            SetSurf(b, RealLook.PaintedSteel, tint: 0.35f, turn: false, shade: 0.14f);
            AddBox(b, vp + new Vector3(0f, 0.025f, 0.06f), new Vector3(0.24f, 0.05f, 0.26f), Vector3.zero, viseBlue);
            AddBox(b, vp + new Vector3(0f, 0.12f, 0.11f), new Vector3(0.18f, 0.15f, 0.14f), Vector3.zero, viseBlue); // fixed jaw
            AddBox(b, vp + new Vector3(0f, 0.12f, -0.05f), new Vector3(0.18f, 0.15f, 0.09f), Vector3.zero, viseBlue); // sliding jaw
            SetSurf(b, RealLook.RustMetal, tint: 0.40f, turn: false, shade: 0.10f);
            AddBox(b, vp + new Vector3(0f, 0.175f, 0.045f), new Vector3(0.19f, 0.04f, 0.025f), Vector3.zero, steelBright); // steel jaw plates
            AddBox(b, vp + new Vector3(0f, 0.175f, -0.005f), new Vector3(0.19f, 0.04f, 0.025f), Vector3.zero, steelBright);
            AddCylinder(b, vp + new Vector3(0f, 0.10f, -0.14f), 0.024f, 0.14f, new Vector3(90f, 0f, 0f), 8, steelBright); // screw hub
            AddCylinder(b, vp + new Vector3(0f, 0.10f, -0.19f), 0.011f, 0.32f, new Vector3(0f, 0f, 75f), 6, steelBright); // cross tommy bar

            // Wall tool board directly above workbench (x in +0.85..+3.75, y in 1.24..2.40, z = +5.52).
            SetSurf(b, RealLook.Planks, tint: 0.55f, turn: false, shade: 0.18f);
            Color boardCol = new Color(0.32f, 0.26f, 0.21f);
            Color frameCol = new Color(0.22f, 0.17f, 0.13f);
            AddBox(b, new Vector3(2.30f, 1.82f, 5.53f), new Vector3(2.88f, 1.16f, 0.04f), Vector3.zero, boardCol);
            // Frame border
            AddBox(b, new Vector3(2.30f, 2.41f, 5.51f), new Vector3(2.96f, 0.06f, 0.07f), Vector3.zero, frameCol);
            AddBox(b, new Vector3(2.30f, 1.23f, 5.51f), new Vector3(2.96f, 0.06f, 0.07f), Vector3.zero, frameCol);
            AddBox(b, new Vector3(0.85f, 1.82f, 5.51f), new Vector3(0.06f, 1.24f, 0.07f), Vector3.zero, frameCol);
            AddBox(b, new Vector3(3.75f, 1.82f, 5.51f), new Vector3(0.06f, 1.24f, 0.07f), Vector3.zero, frameCol);

            // 6 graduated open-end spanners (left side of tool board).
            float toolZ = 5.485f;
            SetSurf(b, RealLook.RustMetal, tint: 0.35f, turn: false, shade: 0.06f);
            int spanners = best ? 6 : 5;
            for (int i = 0; i < spanners; i++)
            {
                float sx = 1.08f + i * 0.16f;
                float len = 0.42f - i * 0.036f;
                float sw = 0.030f - i * 0.002f;
                float sy = 2.04f - len * 0.5f;
                AddBox(b, new Vector3(sx, sy, toolZ), new Vector3(sw, len, 0.014f), Vector3.zero, steelBright);
                // Top & bottom wrench jaw forks
                AddBox(b, new Vector3(sx - sw * 0.65f, sy + len * 0.52f, toolZ), new Vector3(sw * 0.58f, sw * 1.4f, 0.018f), new Vector3(0f, 0f, 16f), steelBright);
                AddBox(b, new Vector3(sx + sw * 0.65f, sy + len * 0.52f, toolZ), new Vector3(sw * 0.58f, sw * 1.4f, 0.018f), new Vector3(0f, 0f, -16f), steelBright);
                AddBox(b, new Vector3(sx, sy - len * 0.52f, toolZ), new Vector3(sw * 1.85f, sw * 1.55f, 0.016f), Vector3.zero, steelBright);
            }

            // 2 hammers (wooden handles + heavy dark steel heads) in centre of board.
            float[] hamXs = { 2.24f, 2.52f };
            float[] hamLens = { 0.44f, 0.36f };
            for (int i = 0; i < hamXs.Length; i++)
            {
                float hx = hamXs[i];
                float hl = hamLens[i];
                SetSurf(b, RealLook.Planks, tint: 0.55f, turn: true, shade: 0.10f);
                AddBox(b, new Vector3(hx, 2.12f - hl * 0.5f, toolZ), new Vector3(0.034f, hl, 0.026f), Vector3.zero, new Color(0.58f, 0.43f, 0.26f));
                SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.16f);
                AddBox(b, new Vector3(hx, 2.14f, toolZ - 0.008f), new Vector3(0.16f, 0.056f, 0.048f), Vector3.zero, steelDark);
            }

            // 5 screwdrivers (coloured handles + steel shafts) on right side of board.
            Color[] driverHandles =
            {
                new Color(0.74f, 0.18f, 0.16f),
                new Color(0.78f, 0.58f, 0.16f),
                new Color(0.20f, 0.42f, 0.64f),
                new Color(0.74f, 0.18f, 0.16f),
                new Color(0.26f, 0.27f, 0.28f)
            };
            for (int i = 0; i < driverHandles.Length; i++)
            {
                float dx = 2.86f + i * 0.135f;
                float shaftLen = 0.24f - i * 0.022f;
                SetSurf(b, RealLook.PaintedSteel, tint: 0.20f, turn: false, shade: 0.08f);
                AddCylinder(b, new Vector3(dx, 2.12f, toolZ - 0.008f), 0.020f, 0.12f, Vector3.zero, 6, driverHandles[i]);
                SetSurf(b, RealLook.RustMetal, tint: 0.30f, turn: false, shade: 0.06f);
                AddCylinder(b, new Vector3(dx, 2.06f - shaftLen * 0.5f, toolZ - 0.008f), 0.006f, shaftLen, Vector3.zero, 6, steelBright);
            }

            // Hacksaw hanging along lower half of tool board.
            SetSurf(b, RealLook.PaintedSteel, tint: 0.30f, turn: false, shade: 0.12f);
            AddBox(b, new Vector3(2.85f, 1.56f, toolZ - 0.005f), new Vector3(0.52f, 0.024f, 0.018f), Vector3.zero, new Color(0.22f, 0.38f, 0.52f));
            AddBox(b, new Vector3(2.60f, 1.48f, toolZ - 0.005f), new Vector3(0.024f, 0.16f, 0.018f), Vector3.zero, new Color(0.22f, 0.38f, 0.52f));
            AddBox(b, new Vector3(3.10f, 1.48f, toolZ - 0.005f), new Vector3(0.024f, 0.16f, 0.018f), Vector3.zero, new Color(0.22f, 0.38f, 0.52f));
            AddBox(b, new Vector3(3.22f, 1.46f, toolZ - 0.008f), new Vector3(0.14f, 0.06f, 0.028f), new Vector3(0f, 0f, -18f), new Color(0.72f, 0.20f, 0.16f));
            SetSurf(b, RealLook.RustMetal, tint: 0.30f, turn: false, shade: 0.08f);
            AddBox(b, new Vector3(2.85f, 1.41f, toolZ - 0.005f), new Vector3(0.50f, 0.014f, 0.008f), Vector3.zero, steelBright);

            // Loose tools resting on workbench surface (spanner + rag + small parts tray).
            AddBox(b, new Vector3(1.62f, bh + 0.010f, 4.92f), new Vector3(0.32f, 0.016f, 0.036f), new Vector3(0f, 24f, 0f), steelBright);
            AddBox(b, new Vector3(2.95f, bh + 0.025f, 4.98f), new Vector3(0.36f, 0.05f, 0.24f), new Vector3(0f, -10f, 0f), steelDark);
            SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.16f);
            AddBox(b, new Vector3(1.98f, bh + 0.014f, 4.86f), new Vector3(0.28f, 0.028f, 0.22f), new Vector3(0f, 14f, 0f), new Color(0.62f, 0.56f, 0.46f));
        }

        static void BuildGarageToolChest(SceneryMeshBuilder b)
        {
            // Red worn steel roll-cab tool chest beside the workbench (x = +4.88, z = +5.04).
            const float cx = 4.88f;
            const float cz = 5.04f;
            const float w = 1.08f;
            const float d = 0.62f;
            const float wheelH = 0.10f;
            const float bodyH = 1.04f;

            Color redWorn = new Color(0.68f, 0.16f, 0.14f);
            Color redDark = new Color(0.46f, 0.10f, 0.09f);
            Color handleCol = new Color(0.66f, 0.67f, 0.68f);
            Color casterCol = new Color(0.16f, 0.16f, 0.17f);

            // 4 swivel casters
            SetSurf(b, RealLook.RubberTile, tint: 0.40f, turn: false, shade: 0.26f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddCylinder(b, new Vector3(cx + sx * (w * 0.42f), 0.048f, cz + sz * (d * 0.38f)),
                        0.048f, 0.042f, new Vector3(0f, 0f, 90f), 8, casterCol);

            // Main red cabinet carcass
            SetSurf(b, RealLook.PaintedSteel, tint: 0.25f, turn: false, shade: 0.10f);
            AddBox(b, new Vector3(cx, wheelH + bodyH * 0.5f, cz), new Vector3(w, bodyH, d), Vector3.zero, redWorn);

            // Side push handle
            SetSurf(b, RealLook.RustMetal, tint: 0.35f, turn: false, shade: 0.10f);
            AddCylinder(b, new Vector3(cx - w * 0.5f - 0.07f, wheelH + bodyH - 0.14f, cz),
                0.016f, d * 0.72f, new Vector3(90f, 0f, 0f), 6, handleCol);

            // 5 recessed drawer fronts + full-width brushed steel pull handles facing -Z.
            float[] drawerH = { 0.12f, 0.12f, 0.15f, 0.20f, 0.26f };
            float curTop = wheelH + bodyH - 0.06f;
            for (int i = 0; i < drawerH.Length; i++)
            {
                float h = drawerH[i];
                float cy = curTop - h * 0.5f;
                // Recessed dark reveal groove
                SetSurf(b, RealLook.PaintedSteel, tint: 0.20f, turn: false, shade: 0.42f);
                AddBox(b, new Vector3(cx, cy, cz - d * 0.5f - 0.004f), new Vector3(w - 0.08f, h - 0.012f, 0.012f), Vector3.zero, redDark);
                // Raised red drawer front
                SetSurf(b, RealLook.PaintedSteel, tint: 0.25f, turn: false, shade: 0.08f);
                AddBox(b, new Vector3(cx, cy, cz - d * 0.5f - 0.018f), new Vector3(w - 0.10f, h - 0.026f, 0.020f), Vector3.zero, redWorn);
                // Brushed aluminium/steel pull bar
                SetSurf(b, RealLook.RustMetal, tint: 0.25f, turn: false, shade: 0.05f);
                AddBox(b, new Vector3(cx, cy + h * 0.24f, cz - d * 0.5f - 0.036f), new Vector3(w - 0.22f, 0.026f, 0.024f), Vector3.zero, handleCol);

                curTop -= h + 0.016f;
            }

            // Dark rubber workbench mat on top + smaller red top toolbox resting on the right half.
            SetSurf(b, RealLook.RubberTile, tint: 0.45f, turn: false, shade: 0.22f);
            AddBox(b, new Vector3(cx, wheelH + bodyH + 0.01f, cz), new Vector3(w - 0.04f, 0.02f, d - 0.04f), Vector3.zero, casterCol);

            SetSurf(b, RealLook.PaintedSteel, tint: 0.25f, turn: false, shade: 0.10f);
            AddBox(b, new Vector3(cx + 0.12f, wheelH + bodyH + 0.17f, cz + 0.02f), new Vector3(0.68f, 0.30f, 0.44f), Vector3.zero, redWorn);
            SetSurf(b, RealLook.RustMetal, tint: 0.25f, turn: false, shade: 0.06f);
            AddBox(b, new Vector3(cx + 0.12f, wheelH + bodyH + 0.24f, cz - 0.21f), new Vector3(0.54f, 0.022f, 0.020f), Vector3.zero, handleCol);
            AddBox(b, new Vector3(cx + 0.12f, wheelH + bodyH + 0.13f, cz - 0.21f), new Vector3(0.54f, 0.022f, 0.020f), Vector3.zero, handleCol);
        }

        static void BuildGarageHelmetShelf(SceneryMeshBuilder b, bool best)
        {
            // Wooden wall shelf on the back wall (x in -1.95..+0.25, y = 1.96, z = +5.28) with the 5 drivers' helmets.
            const float sx = -0.85f;
            const float sy = 1.96f;
            const float sz = 5.34f;
            const float sw = 2.24f;
            const float sd = 0.42f;

            SetSurf(b, RealLook.Planks, tint: 0.62f, turn: false, shade: 0.10f);
            AddBox(b, new Vector3(sx, sy, sz), new Vector3(sw, 0.055f, sd), Vector3.zero, new Color(0.45f, 0.34f, 0.24f));

            // 3 dark iron wall brackets
            SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.22f);
            Color iron = new Color(0.22f, 0.22f, 0.23f);
            for (int i = 0; i < 3; i++)
            {
                float bx = sx - 0.88f + i * 0.88f;
                AddBox(b, new Vector3(bx, sy - 0.15f, 5.56f), new Vector3(0.045f, 0.28f, 0.03f), Vector3.zero, iron);
                AddBox(b, new Vector3(bx, sy - 0.04f, sz + 0.02f), new Vector3(0.045f, 0.03f, sd - 0.04f), Vector3.zero, iron);
                AddBeamBetween(b, new Vector3(bx, sy - 0.26f, 5.55f), new Vector3(bx, sy - 0.04f, sz - 0.14f), 0.03f, 0.03f, iron);
            }

            // Five drivers' helmets in their signature colours (Layla, Sami, Nuri, Adam, Huda — zero letters/numbers).
            Color[] helmetColors =
            {
                ToneRealPaint(Palette.CarBody[0]), // Layla — crimson red
                ToneRealPaint(Palette.CarBody[5]), // Sami — warm racing orange
                ToneRealPaint(Palette.CarBody[2]), // Captain Nuri — deep cobalt blue
                ToneRealPaint(Palette.CarBody[1]), // Adam — warm mustard yellow
                ToneRealPaint(Palette.CarBody[4])  // Auntie Huda — plum purple
            };
            float[] yaws = { -16f, 10f, -6f, 18f, -12f };
            int segs = best ? 12 : 8;
            int rings = best ? 5 : 4;

            for (int i = 0; i < 5; i++)
            {
                float hx = sx - 0.84f + i * 0.42f;
                Vector3 hBase = new Vector3(hx, sy + 0.028f, sz - 0.02f);
                Quaternion hRot = Quaternion.Euler(0f, yaws[i], 0f);
                AddVintageHelmet(b, hBase, hRot, 0.145f, helmetColors[i], segs, rings);
            }
        }

        static void AddVintageHelmet(SceneryMeshBuilder b, Vector3 basePos, Quaternion rot,
                                     float radius, Color shellCol, int segs, int rings)
        {
            // Smooth racing helmet shell (open-face dome + cheek wrap + dark trim + smoked brow peak).
            SetSurf(b, 0, tint: 0f, turn: false, shade: 0.04f);
            Color shellLight = Palette.Lighter(shellCol, 0.14f);
            Color shellDark = Palette.Darker(shellCol, 0.22f);
            Vector3 center = basePos + Vector3.up * (radius * 0.88f);

            var verts = new Vector3[(rings + 1) * segs + 1];
            var cols = new Color[(rings + 1) * segs + 1];

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                // Sweep from below equator (-26 deg) up to near crown (+78 deg).
                float elev = Mathf.Lerp(-0.46f, 1.32f, t);
                float cr = Mathf.Cos(elev) * radius;
                float cy = Mathf.Sin(elev) * radius * 1.06f;

                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * (Mathf.PI * 2f);
                    // Slightly elongated front-to-back ovoid helmet profile.
                    Vector3 lp = new Vector3(Mathf.Sin(a) * cr * 0.94f, cy, Mathf.Cos(a) * cr * 1.08f);
                    // Trim face opening slightly at front (-Z) on lowest ring.
                    if (r == 0 && lp.z < -radius * 0.45f)
                        lp.y += radius * 0.28f;

                    verts[r * segs + s] = center + rot * lp;
                    cols[r * segs + s] = Color.Lerp(shellDark, shellLight, t * 0.82f);
                }
            }

            int apexIdx = (rings + 1) * segs;
            verts[apexIdx] = center + rot * new Vector3(0f, radius * 1.07f, 0f);
            cols[apexIdx] = shellLight;

            var tris = new List<int>(rings * segs * 6 + segs * 3);
            for (int r = 0; r < rings; r++)
            {
                int r0 = r * segs;
                int r1 = (r + 1) * segs;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    // Outward winding around +Y with x = sin(a), z = cos(a): Cross(+X, +Y) = +Z.
                    tris.Add(r0 + s); tris.Add(r0 + sn); tris.Add(r1 + sn);
                    tris.Add(r0 + s); tris.Add(r1 + sn); tris.Add(r1 + s);
                }
            }
            int topRow = rings * segs;
            for (int s = 0; s < segs; s++)
            {
                int sn = (s + 1) % segs;
                tris.Add(topRow + s); tris.Add(topRow + sn); tris.Add(apexIdx);
            }

            b.AddSmoothIndexed(verts, cols, tris.ToArray());

            // Dark leather/rubber bottom rim & smoked sun peak facing -Z.
            SetSurf(b, RealLook.Leather, tint: 0.35f, turn: false, shade: 0.25f);
            Color darkTrim = new Color(0.14f, 0.13f, 0.13f);
            AddBox(b, basePos + rot * new Vector3(0f, radius * 0.56f, -radius * 0.42f),
                new Vector3(radius * 1.38f, radius * 0.90f, radius * 0.45f), rot.eulerAngles, new Color(0.08f, 0.08f, 0.09f));
            AddBox(b, basePos + rot * new Vector3(0f, radius * 1.28f, -radius * 0.96f),
                new Vector3(radius * 1.24f, 0.022f, radius * 0.48f),
                (rot * Quaternion.Euler(14f, 0f, 0f)).eulerAngles, darkTrim);
        }

        static void BuildGarageTyreStacks(SceneryMeshBuilder b, bool best)
        {
            int segs = best ? 18 : 12;
            int profSegs = best ? 10 : 8;

            // Back-left stack of 3 tyres + 1 leaning tyre.
            Vector3 stackA = new Vector3(-6.20f, 0f, 4.42f);
            AddRealTyre(b, stackA + new Vector3(0.00f, 0.145f, 0.00f), Quaternion.identity, 0.36f, 0.21f, 0.28f, segs, profSegs, true);
            AddRealTyre(b, stackA + new Vector3(0.03f, 0.425f, -0.02f), Quaternion.Euler(0f, 32f, 0f), 0.36f, 0.21f, 0.28f, segs, profSegs, true);
            AddRealTyre(b, stackA + new Vector3(-0.02f, 0.705f, 0.02f), Quaternion.Euler(0f, 75f, 0f), 0.35f, 0.20f, 0.27f, segs, profSegs, true);
            AddRealTyre(b, stackA + new Vector3(0.56f, 0.35f, 0.18f), Quaternion.Euler(78f, -28f, 0f), 0.36f, 0.21f, 0.28f, segs, profSegs, true);

            // Back-right stack of 4 tyres beside tool chest.
            Vector3 stackB = new Vector3(6.25f, 0f, 4.45f);
            AddRealTyre(b, stackB + new Vector3(0.00f, 0.145f, 0.00f), Quaternion.identity, 0.37f, 0.22f, 0.29f, segs, profSegs, true);
            AddRealTyre(b, stackB + new Vector3(-0.02f, 0.435f, 0.02f), Quaternion.Euler(0f, 44f, 0f), 0.37f, 0.22f, 0.29f, segs, profSegs, true);
            AddRealTyre(b, stackB + new Vector3(0.02f, 0.725f, -0.02f), Quaternion.Euler(0f, 92f, 0f), 0.36f, 0.21f, 0.28f, segs, profSegs, true);
            AddRealTyre(b, stackB + new Vector3(0.00f, 1.005f, 0.01f), Quaternion.Euler(0f, 18f, 0f), 0.35f, 0.20f, 0.27f, segs, profSegs, true);

            // Far left wall pair of spare tyres (adds authentic detail on ultrawide 21:9).
            Vector3 stackC = new Vector3(-8.55f, 0f, 1.35f);
            AddRealTyre(b, stackC + new Vector3(0f, 0.145f, 0f), Quaternion.identity, 0.36f, 0.21f, 0.28f, segs, profSegs, false);
            AddRealTyre(b, stackC + new Vector3(0.02f, 0.425f, -0.03f), Quaternion.Euler(0f, 55f, 0f), 0.36f, 0.21f, 0.28f, segs, profSegs, false);
        }

        static void BuildGarageCansAndJack(SceneryMeshBuilder b, bool best)
        {
            // Stamped steel jerry cans (olive, worn red, dark slate — no letters or marks).
            AddJerryCan(b, new Vector3(0.18f, 0f, 4.98f), 14f, new Color(0.28f, 0.35f, 0.24f));
            AddJerryCan(b, new Vector3(-0.18f, 0f, 5.10f), -18f, new Color(0.64f, 0.19f, 0.16f));
            AddJerryCan(b, new Vector3(-5.12f, 0f, 5.02f), 22f, new Color(0.23f, 0.32f, 0.42f));

            // Cylindrical workshop oil cans & grease drums on floor, lower shelf & workbench.
            AddOilCan(b, new Vector3(3.52f, 0.90f, 5.12f), 0.085f, 0.22f, new Color(0.68f, 0.54f, 0.22f));
            AddOilCan(b, new Vector3(3.74f, 0.90f, 5.18f), 0.072f, 0.18f, new Color(0.24f, 0.42f, 0.34f));
            AddOilCan(b, new Vector3(1.38f, 0.265f, 4.98f), 0.13f, 0.32f, new Color(0.32f, 0.34f, 0.36f));
            AddOilCan(b, new Vector3(1.74f, 0.265f, 5.06f), 0.13f, 0.30f, new Color(0.58f, 0.24f, 0.18f));
            AddOilCan(b, new Vector3(-4.62f, 0f, 4.92f), 0.16f, 0.42f, new Color(0.30f, 0.32f, 0.34f));

            // Hydraulic trolley jack parked cleanly outside the turntable bay (x = +3.85, z = +3.10).
            Vector3 jp = new Vector3(3.85f, 0f, 3.10f);
            Quaternion jr = Quaternion.Euler(0f, -38f, 0f);
            Color jackBlue = new Color(0.20f, 0.36f, 0.54f);
            Color steel = new Color(0.36f, 0.37f, 0.39f);

            SetSurf(b, RealLook.PaintedSteel, tint: 0.28f, turn: false, shade: 0.12f);
            // Twin side chassis plates & hydraulic cylinder
            AddOrientedBox(b, jp, jr, new Vector3(-0.15f, 0.095f, 0f), new Vector3(0.032f, 0.11f, 0.74f), Vector3.zero, jackBlue);
            AddOrientedBox(b, jp, jr, new Vector3( 0.15f, 0.095f, 0f), new Vector3(0.032f, 0.11f, 0.74f), Vector3.zero, jackBlue);
            AddOrientedBox(b, jp, jr, new Vector3(0f, 0.085f, 0.10f), new Vector3(0.26f, 0.09f, 0.34f), Vector3.zero, steel);
            // Pivoted lifting arm & circular saddle pad
            AddOrientedBox(b, jp, jr, new Vector3(0f, 0.15f, -0.06f), new Vector3(0.14f, 0.055f, 0.46f), new Vector3(12f, 0f, 0f), jackBlue);
            SetSurf(b, RealLook.RustMetal, tint: 0.40f, turn: false, shade: 0.16f);
            AddCylinder(b, jp + jr * new Vector3(0f, 0.20f, -0.26f), 0.068f, 0.032f, Vector3.zero, best ? 10 : 8, steel);
            // 4 steel wheels
            AddCylinder(b, jp + jr * new Vector3(-0.19f, 0.045f, -0.28f), 0.045f, 0.038f, (jr * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, 8, steel);
            AddCylinder(b, jp + jr * new Vector3( 0.19f, 0.045f, -0.28f), 0.045f, 0.038f, (jr * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, 8, steel);
            AddCylinder(b, jp + jr * new Vector3(-0.16f, 0.035f,  0.28f), 0.035f, 0.032f, (jr * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, 8, steel);
            AddCylinder(b, jp + jr * new Vector3( 0.16f, 0.035f,  0.28f), 0.035f, 0.032f, (jr * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, 8, steel);
            // Long angled upright pump handle
            Vector3 hBot = jp + jr * new Vector3(0f, 0.12f, 0.32f);
            Vector3 hTop = jp + jr * new Vector3(0f, 1.18f, 0.68f);
            AddBeamBetween(b, hBot, hTop, 0.028f, 0.028f, jackBlue);
            SetSurf(b, RealLook.RubberTile, tint: 0.40f, turn: false, shade: 0.18f);
            AddBeamBetween(b, Vector3.Lerp(hBot, hTop, 0.80f), hTop, 0.038f, 0.038f, new Color(0.14f, 0.14f, 0.15f));
        }

        static void BuildGarageHoistAndCables(SceneryMeshBuilder b, bool best)
        {
            // Overhead steel I-beam rail & chain hoist suspended from roof truss (x = +2.55, z = +4.10).
            const float hx = 2.55f;
            const float hz = 4.10f;
            const float beamY = 5.56f;

            Color steelDark = new Color(0.24f, 0.25f, 0.26f);
            Color hoistYellow = new Color(0.68f, 0.50f, 0.18f);
            Color chainCol = new Color(0.38f, 0.39f, 0.40f);

            SetSurf(b, RealLook.RustMetal, tint: 0.50f, turn: false, shade: 0.20f);
            // Overhead steel I-beam spanning X
            AddBox(b, new Vector3(hx, beamY + 0.08f, hz), new Vector3(6.4f, 0.035f, 0.18f), Vector3.zero, steelDark);
            AddBox(b, new Vector3(hx, beamY - 0.08f, hz), new Vector3(6.4f, 0.035f, 0.18f), Vector3.zero, steelDark);
            AddBox(b, new Vector3(hx, beamY, hz), new Vector3(6.4f, 0.16f, 0.035f), Vector3.zero, steelDark);

            // Geared chain-hoist pulley block
            SetSurf(b, RealLook.PaintedSteel, tint: 0.35f, turn: false, shade: 0.16f);
            AddCylinder(b, new Vector3(hx, beamY - 0.28f, hz), 0.16f, 0.24f, new Vector3(90f, 0f, 0f), best ? 12 : 8, hoistYellow);
            SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.14f);
            AddBox(b, new Vector3(hx, beamY - 0.14f, hz), new Vector3(0.24f, 0.16f, 0.26f), Vector3.zero, steelDark);

            // Hanging load chain & forged steel hook down to y = 3.25 m (high & clear above cars/planes).
            int links = best ? 16 : 10;
            for (int i = 0; i < links; i++)
            {
                float ly = Mathf.Lerp(beamY - 0.44f, 3.44f, i / (float)links);
                float yaw = (i & 1) == 0 ? 0f : 90f;
                AddBox(b, new Vector3(hx, ly, hz), new Vector3(0.036f, 0.085f, 0.018f), new Vector3(0f, yaw, 0f), chainCol);
            }
            // Side pull chain loop
            int pullLinks = best ? 12 : 8;
            for (int i = 0; i < pullLinks; i++)
            {
                float u = i / (float)(pullLinks - 1);
                float ly = Mathf.Lerp(beamY - 0.40f, 3.65f, u);
                float ox = 0.15f + Mathf.Sin(u * Mathf.PI) * 0.08f;
                AddBox(b, new Vector3(hx + ox, ly, hz), new Vector3(0.022f, 0.075f, 0.016f), Vector3.zero, chainCol);
            }
            // Heavy hook block + curved J-hook
            AddBox(b, new Vector3(hx, 3.36f, hz), new Vector3(0.11f, 0.14f, 0.09f), Vector3.zero, steelDark);
            AddBox(b, new Vector3(hx, 3.24f, hz), new Vector3(0.036f, 0.12f, 0.036f), Vector3.zero, chainCol);
            AddBox(b, new Vector3(hx + 0.045f, 3.16f, hz), new Vector3(0.10f, 0.036f, 0.036f), new Vector3(0f, 0f, 22f), chainCol);
            AddBox(b, new Vector3(hx + 0.085f, 3.21f, hz), new Vector3(0.032f, 0.085f, 0.032f), new Vector3(0f, 0f, -15f), chainCol);

            // Coiled rubber air/power cable hanging on wall hook (x = -0.35, y = 1.36, z = +5.50).
            SetSurf(b, RealLook.RubberTile, tint: 0.40f, turn: false, shade: 0.22f);
            Color cableCol = new Color(0.12f, 0.12f, 0.13f);
            int coilLoops = best ? 4 : 3;
            int coilSegs = best ? 14 : 10;
            for (int l = 0; l < coilLoops; l++)
            {
                float rz = 5.47f - l * 0.026f;
                float r = 0.22f + (l & 1) * 0.025f;
                Vector3 cc = new Vector3(-0.35f, 1.24f, rz);
                for (int s = 0; s < coilSegs; s++)
                {
                    float a0 = (s / (float)coilSegs) * (Mathf.PI * 2f);
                    float a1 = ((s + 1) / (float)coilSegs) * (Mathf.PI * 2f);
                    Vector3 p0 = cc + new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r * 1.18f, 0f);
                    Vector3 p1 = cc + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r * 1.18f, 0f);
                    AddBeamBetween(b, p0, p1, 0.018f, 0.018f, cableCol);
                }
            }
            // Cable snaking neatly along the back skirting board from workbench toward left wall.
            Vector3[] snakePts =
            {
                new Vector3( 0.50f, 0.018f, 5.28f),
                new Vector3(-0.45f, 0.018f, 5.18f),
                new Vector3(-1.60f, 0.018f, 5.36f),
                new Vector3(-3.10f, 0.018f, 5.26f),
                new Vector3(-4.50f, 0.018f, 5.38f)
            };
            for (int i = 0; i < snakePts.Length - 1; i++)
                AddBeamBetween(b, snakePts[i], snakePts[i + 1], 0.022f, 0.022f, cableCol);
        }

        static void BuildGarageLamps(SceneryMeshBuilder b, SceneryMeshBuilder bulbGlow, bool best)
        {
            // 4 suspended industrial enamel dome lamps + 1 workbench hood lamp.
            Vector3[] pendants =
            {
                new Vector3(-2.65f, 4.65f,  2.10f),
                new Vector3( 2.65f, 4.65f,  2.10f),
                new Vector3(-2.65f, 4.65f, -1.80f),
                new Vector3( 2.65f, 4.65f, -1.80f),
                new Vector3( 2.30f, 2.82f,  5.02f) // over workbench
            };

            Color shadeGreen = new Color(0.14f, 0.28f, 0.21f);
            Color shadeInner = new Color(0.84f, 0.80f, 0.72f);
            Color pipeCol = new Color(0.24f, 0.25f, 0.26f);
            int segs = best ? 14 : 10;

            for (int i = 0; i < pendants.Length; i++)
            {
                Vector3 lp = pendants[i];
                bool isBench = i == 4;
                float shadeR = isBench ? 0.24f : 0.34f;
                float shadeH = isBench ? 0.16f : 0.22f;

                // Conduit stem up to roof beam (or wall bracket arm for workbench lamp)
                SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.18f);
                if (isBench)
                {
                    AddCylinder(b, lp + Vector3.up * (shadeH + 0.14f), 0.016f, 0.28f, Vector3.zero, 6, pipeCol);
                    AddBeamBetween(b, lp + Vector3.up * (shadeH + 0.26f), new Vector3(lp.x, lp.y + shadeH + 0.26f, 5.58f), 0.028f, 0.028f, pipeCol);
                    AddBox(b, new Vector3(lp.x, lp.y + shadeH + 0.26f, 5.57f), new Vector3(0.12f, 0.12f, 0.03f), Vector3.zero, pipeCol);
                }
                else
                {
                    const float topY = 5.85f;
                    AddCylinder(b, new Vector3(lp.x, (lp.y + topY) * 0.5f, lp.z), 0.016f, topY - lp.y, Vector3.zero, 6, pipeCol);
                }
                // Lamp neck socket
                AddCylinder(b, lp + Vector3.up * (shadeH + 0.04f), 0.055f, 0.10f, Vector3.zero, 8, pipeCol);

                // Spun enamel cone shade (outer green + warm reflective inner cone).
                SetSurf(b, RealLook.PaintedSteel, tint: 0.25f, turn: false, shade: 0.10f);
                AddLampCone(b, lp, 0.065f, shadeR, shadeH, segs, shadeGreen, shadeInner);

                // Warm glowing bulb tucked inside shade.
                SetSurf(bulbGlow, 0, tint: 0f, turn: false, shade: 0f);
                AddBulbOcta(bulbGlow, lp + Vector3.up * (shadeH * 0.32f), isBench ? 0.055f : 0.072f, new Color(1.0f, 0.92f, 0.74f));
            }
        }

        // ================================================================================
        //  PADDOCK — EARLY-SUMMER CLUB RACE ON A MEADOW
        // ================================================================================

        /// <summary>
        /// Builds the real-look early-summer meadow paddock under <paramref name="parent"/>.
        /// Keeps the left background calm behind the title &amp; menu buttons, places real oaks,
        /// hedgerows and daisy-dotted verge grass via <see cref="RealPlants"/>, and keeps draw
        /// calls and triangles well inside mobile budgets.
        /// </summary>
        public static void BuildPaddock(Transform parent, LookTier tier, List<Mesh> ownedMeshes)
        {
            if (parent == null) return;
            bool best = tier >= LookTier.Best;

            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                var solid = new SceneryMeshBuilder();

                BuildPaddockGroundAndHills(solid, best);
                BuildPaddockWoodenFence(solid);
                BuildPaddockAwning(solid, best);
                BuildPaddockTableAndProps(solid, best);
                BuildPaddockTyresAndCones(solid, best);
                BuildPaddockFlagString(solid, best);

                Mesh paddockMesh = solid.ToMesh("RealPaddock_GroundAndProps");
                ownedMeshes.Add(paddockMesh);
                GameObject paddockGo = Build.MeshObject("RealPaddock_GroundAndProps", parent, paddockMesh, RealLook.Surface(), false);
                SetSceneryShadows(paddockGo, castShadows: true, receiveShadows: true);

                // Short grass & daisies along the gravel/meadow verge using RealPlants.VergeChunk.
                BuildPaddockVergeGrassAndDaisies(parent, best, ownedMeshes);

                // Real oaks, hedgerows & bushes at 20..60 m using cached RealPlants meshes (do NOT add to ownedMeshes).
                BuildPaddockTreesAndHedges(parent, best);
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        static void BuildPaddockGroundAndHills(SceneryMeshBuilder b, bool best)
        {
            // 1. Worn club-race asphalt pad with subtle tyre marks around (0, 0, 0).
            const float axMin = -7.2f, axMax = 10.6f;
            const float azMin = -11.5f, azMax = 6.2f;
            int aCols = best ? 18 : 12;
            int aRows = best ? 16 : 12;
            float adx = (axMax - axMin) / aCols;
            float adz = (azMax - azMin) / aRows;

            SetSurf(b, RealLook.OldAsphalt, tint: 0.58f, turn: false, shade: 0.04f);
            for (int r = 0; r < aRows; r++)
            {
                float z0 = azMin + r * adz;
                float z1 = z0 + adz;
                for (int c = 0; c < aCols; c++)
                {
                    float x0 = axMin + c * adx;
                    float x1 = x0 + adx;
                    b.AddFlatQuad(
                        new Vector3(x0, 0f, z0),
                        new Vector3(x0, 0f, z1),
                        new Vector3(x1, 0f, z1),
                        new Vector3(x1, 0f, z0),
                        SamplePaddockAsphaltColor(x0, z0),
                        SamplePaddockAsphaltColor(x0, z1),
                        SamplePaddockAsphaltColor(x1, z1),
                        SamplePaddockAsphaltColor(x1, z0));
                }
            }

            // 2. Gravel parking verge & access apron surrounding the asphalt (StonyDirt).
            const float gxMin = -13.5f, gxMax = 15.5f;
            const float gzMin = -15.5f, gzMax = 9.4f;
            SetSurf(b, RealLook.StonyDirt, tint: 0.62f, turn: false, shade: 0.06f);
            Color gravA = new Color(0.56f, 0.51f, 0.44f);
            Color gravB = new Color(0.48f, 0.43f, 0.36f);
            // Back gravel strip (z = 6.1..9.4)
            AddSubdividedFlatPatch(b, gxMin, gxMax, azMax - 0.1f, gzMax, -0.006f, 8, 2, gravA, gravB);
            // Left gravel strip
            AddSubdividedFlatPatch(b, gxMin, axMin + 0.1f, gzMin, azMax, -0.006f, 3, 6, gravB, gravA);
            // Right gravel strip
            AddSubdividedFlatPatch(b, axMax - 0.1f, gxMax, gzMin, azMax, -0.006f, 3, 6, gravA, gravB);
            // Front gravel strip (behind camera)
            AddSubdividedFlatPatch(b, axMin, axMax, gzMin, azMin + 0.1f, -0.006f, 4, 2, gravB, gravB);

            // 3. Early-summer meadow & soft rolling hills with field patches extending to 155 m.
            int radRings = best ? 16 : 12;
            int angSegs = best ? 40 : 28;
            float[] ringRadii = BuildPaddockHillRadii(radRings);

            for (int r = 0; r < radRings; r++)
            {
                float r0 = ringRadii[r];
                float r1 = ringRadii[r + 1];

                for (int s = 0; s < angSegs; s++)
                {
                    float a0 = (s / (float)angSegs) * (Mathf.PI * 2f);
                    float a1 = ((s + 1) / (float)angSegs) * (Mathf.PI * 2f);
                    float aMid = 0.5f * (a0 + a1);
                    float rMid = 0.5f * (r0 + r1);
                    float mx = Mathf.Sin(aMid) * rMid;
                    float mz = Mathf.Cos(aMid) * rMid;

                    // Pick field surface on distant hills (mostly Grass, with sunlit DryGrass hayfields & one Soil ploughed strip).
                    int surf = RealLook.Grass;
                    if (rMid > 36f)
                    {
                        float fieldPatch = SceneryNoise.Fbm2D(mx * 0.018f + 5.2f, mz * 0.018f - 3.7f, 2);
                        if (fieldPatch > 0.64f) surf = RealLook.DryGrass;
                        else if (fieldPatch < 0.28f && mx > 10f && mz > 38f) surf = RealLook.Soil;
                    }
                    SetSurf(b, surf, tint: 0.60f, turn: false, shade: 0.04f);

                    Vector3 p00 = SampleMeadowHillPoint(r0, a0);
                    Vector3 p10 = SampleMeadowHillPoint(r1, a0);
                    Vector3 p11 = SampleMeadowHillPoint(r1, a1);
                    Vector3 p01 = SampleMeadowHillPoint(r0, a1);

                    Color c00 = SampleMeadowHillColor(p00, surf);
                    Color c10 = SampleMeadowHillColor(p10, surf);
                    Color c11 = SampleMeadowHillColor(p11, surf);
                    Color c01 = SampleMeadowHillColor(p01, surf);

                    AddQuadUp(b, p00, p10, p11, p01, c00, c10, c11, c01);
                }
            }
        }

        static Color SamplePaddockAsphaltColor(float x, float z)
        {
            float n = SceneryNoise.Fbm2D(x * 0.28f + 3.1f, z * 0.28f + 7.9f, 3);
            float wear = SceneryNoise.Fbm2D(x * 0.16f - 6.4f, z * 0.16f + 2.1f, 2);
            float baseTone = 0.42f + (n - 0.5f) * 0.08f + (wear - 0.5f) * 0.05f;

            // Curved club-race tyre tracks sweeping across the paddock apron.
            float curveZ1 = 1.4f + Mathf.Sin(x * 0.24f) * 1.1f;
            float track1 = Mathf.Exp(-Mathf.Pow((z - curveZ1) / 0.30f, 2f))
                         + Mathf.Exp(-Mathf.Pow((z - (curveZ1 + 1.48f)) / 0.30f, 2f));
            float curveZ2 = -2.2f + x * 0.18f;
            float track2 = Mathf.Exp(-Mathf.Pow((z - curveZ2) / 0.34f, 2f)) * 0.65f;
            float tyreDark = Mathf.Clamp01((track1 + track2) * 0.24f);

            // Dusty gravel scatter lightening near the outer asphalt borders.
            float edgeDist = Mathf.Min(
                Mathf.Min(x - (-7.2f), 10.6f - x),
                Mathf.Min(z - (-11.5f), 6.2f - z));
            float dust = 1f - SceneryNoise.SmoothStep(0.0f, 1.5f, edgeDist);

            float r = baseTone * (1f - tyreDark) + dust * 0.14f;
            float g = baseTone * (1f - tyreDark) + dust * 0.12f;
            float bl = baseTone * (1f - tyreDark) + dust * 0.08f;
            return new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(bl), 1f);
        }

        static float[] BuildPaddockHillRadii(int rings)
        {
            var r = new float[rings + 1];
            r[0] = 11.2f;
            for (int i = 1; i <= rings; i++)
            {
                float t = i / (float)rings;
                r[i] = Mathf.Lerp(11.2f, 155f, t * t);
            }
            return r;
        }

        static float SampleMeadowHillY(float x, float z)
        {
            float dist = Mathf.Sqrt(x * x + z * z);
            if (dist <= 13.0f) return -0.025f;

            float blend = SceneryNoise.SmootherStep(13.0f, 36.0f, dist);
            float farBlend = SceneryNoise.SmootherStep(32.0f, 118.0f, dist);

            float rollA = SceneryNoise.Fbm2D(x * 0.015f + 11.4f, z * 0.015f - 4.8f, 3);
            float rollB = Mathf.Sin(x * 0.032f + 0.6f) * Mathf.Cos(z * 0.025f - 0.3f) * 0.5f + 0.5f;

            // Gentle, calm rolling hills rising behind the paddock (+Z); slightly lower on the left behind the menu title.
            float backRise = Mathf.Clamp01((z + 10f) / 95f);
            float leftCalm = x < -4f ? 0.72f : 1.0f;
            float h = -0.025f
                    + blend * (rollA * 2.2f + rollB * 1.1f)
                    + farBlend * (3.5f + rollA * 10.5f + backRise * 5.2f) * leftCalm;
            return h;
        }

        static Vector3 SampleMeadowHillPoint(float radius, float angleRad)
        {
            float x = Mathf.Sin(angleRad) * radius;
            float z = Mathf.Cos(angleRad) * radius;
            return new Vector3(x, SampleMeadowHillY(x, z), z);
        }

        static Color SampleMeadowHillColor(Vector3 p, int surf)
        {
            float n = SceneryNoise.Fbm2D(p.x * 0.045f - 2.3f, p.z * 0.045f + 8.1f, 2);
            if (surf == RealLook.DryGrass)
                return Color.Lerp(new Color(0.64f, 0.56f, 0.36f), new Color(0.76f, 0.68f, 0.44f), n);
            if (surf == RealLook.Soil)
                return Color.Lerp(new Color(0.42f, 0.34f, 0.25f), new Color(0.50f, 0.41f, 0.30f), n);
            return Color.Lerp(new Color(0.40f, 0.52f, 0.28f), new Color(0.54f, 0.62f, 0.35f), n);
        }

        static void BuildPaddockWoodenFence(SceneryMeshBuilder b)
        {
            // Rustic weathered wooden post-and-rail fence along back of gravel apron (z = +8.8 m),
            // leaving an open club-race gateway at x in [-4.0, +1.8].
            const float fenceZ = 8.85f;
            Color postCol = new Color(0.42f, 0.35f, 0.28f);
            Color railCol = new Color(0.50f, 0.42f, 0.34f);

            BuildFenceRun(b, -26.0f, -4.0f, fenceZ, postCol, railCol, 11);
            BuildFenceRun(b,   1.8f, 24.0f, fenceZ, postCol, railCol, 29);

            // Sturdy timber gateway corner posts flanking the opening.
            SetSurf(b, RealLook.Bark, tint: 0.62f, turn: false, shade: 0.14f);
            AddCylinder(b, new Vector3(-4.0f, 0.62f, fenceZ), 0.11f, 1.32f, Vector3.zero, 8, postCol);
            AddCylinder(b, new Vector3( 1.8f, 0.62f, fenceZ), 0.11f, 1.32f, Vector3.zero, 8, postCol);
        }

        static void BuildFenceRun(SceneryMeshBuilder b, float xStart, float xEnd, float z,
                                  Color postCol, Color railCol, int seed)
        {
            float span = xEnd - xStart;
            int bays = Mathf.Max(1, Mathf.RoundToInt(span / 2.75f));
            float step = span / bays;

            for (int i = 0; i <= bays; i++)
            {
                float px = xStart + i * step;
                float py = Mathf.Max(0f, SampleMeadowHillY(px, z));
                float tiltZ = (SceneryNoise.Hash(i, seed, 3) - 0.5f) * 3.5f;
                float tiltX = (SceneryNoise.Hash(i, seed, 7) - 0.5f) * 3.0f;
                float h = 1.08f + (SceneryNoise.Hash(i, seed, 11) - 0.5f) * 0.08f;

                SetSurf(b, RealLook.Planks, tint: 0.62f, turn: true, shade: 0.16f);
                AddBox(b, new Vector3(px, py + h * 0.5f - 0.06f, z), new Vector3(0.12f, h + 0.12f, 0.12f),
                    new Vector3(tiltX, 0f, tiltZ), postCol);

                if (i < bays)
                {
                    float nx = px + step;
                    float ny = Mathf.Max(0f, SampleMeadowHillY(nx, z));
                    SetSurf(b, RealLook.Planks, tint: 0.62f, turn: false, shade: 0.10f);
                    AddBeamBetween(b, new Vector3(px, py + 0.90f, z - 0.06f), new Vector3(nx, ny + 0.90f, z - 0.06f), 0.04f, 0.11f, railCol);
                    AddBeamBetween(b, new Vector3(px, py + 0.48f, z - 0.06f), new Vector3(nx, ny + 0.48f, z - 0.06f), 0.04f, 0.11f, railCol);
                }
            }
        }

        static void BuildPaddockAwning(SceneryMeshBuilder b, bool best)
        {
            // Striped red & cream canvas paddock awning on wooden poles with real catenary sag (x +3.6..+9.0, z +4.8..+8.4).
            const float x0 = 3.60f, x1 = 9.00f;
            const float z0 = 4.80f, z1 = 8.40f;
            float cx = (x0 + x1) * 0.5f;
            float cz = (z0 + z1) * 0.5f;
            const float eaveY = 2.58f;
            const float ridgeY = 3.16f;

            Color poleCol = new Color(0.46f, 0.36f, 0.26f);
            Color ropeCol = new Color(0.70f, 0.66f, 0.56f);

            // 4 corner wooden poles + 2 taller ridge poles + timber ridge bar & side purlins.
            SetSurf(b, RealLook.Planks, tint: 0.62f, turn: true, shade: 0.14f);
            float[] poleXs = { x0, x1 };
            float[] poleZs = { z0, z1 };
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    AddCylinder(b, new Vector3(poleXs[ix], eaveY * 0.5f, poleZs[iz]), 0.052f, eaveY + 0.08f, Vector3.zero, 8, poleCol);

            AddCylinder(b, new Vector3(x0, ridgeY * 0.5f, cz), 0.058f, ridgeY + 0.08f, Vector3.zero, 8, poleCol);
            AddCylinder(b, new Vector3(x1, ridgeY * 0.5f, cz), 0.058f, ridgeY + 0.08f, Vector3.zero, 8, poleCol);

            SetSurf(b, RealLook.Planks, tint: 0.60f, turn: false, shade: 0.14f);
            AddCylinder(b, new Vector3(cx, ridgeY - 0.03f, cz), 0.045f, x1 - x0 + 0.24f, new Vector3(0f, 0f, 90f), 8, poleCol);
            AddCylinder(b, new Vector3(cx, eaveY - 0.03f, z0), 0.036f, x1 - x0 + 0.16f, new Vector3(0f, 0f, 90f), 8, poleCol);
            AddCylinder(b, new Vector3(cx, eaveY - 0.03f, z1), 0.036f, x1 - x0 + 0.16f, new Vector3(0f, 0f, 90f), 8, poleCol);

            // Angled guy ropes + wooden pegs at outer awning corners.
            SetSurf(b, RealLook.Linen, tint: 0.45f, turn: false, shade: 0.16f);
            AddBeamBetween(b, new Vector3(x0, eaveY - 0.05f, z0), new Vector3(x0 - 0.95f, 0.02f, z0 - 0.80f), 0.014f, 0.014f, ropeCol);
            AddBeamBetween(b, new Vector3(x1, eaveY - 0.05f, z0), new Vector3(x1 + 0.95f, 0.02f, z0 - 0.80f), 0.014f, 0.014f, ropeCol);
            AddBeamBetween(b, new Vector3(x0, eaveY - 0.05f, z1), new Vector3(x0 - 0.95f, 0.02f, z1 + 0.80f), 0.014f, 0.014f, ropeCol);
            AddBeamBetween(b, new Vector3(x1, eaveY - 0.05f, z1), new Vector3(x1 + 0.95f, 0.02f, z1 + 0.80f), 0.014f, 0.014f, ropeCol);

            // Striped red & cream canvas roof (Linen) with real catenary sag between ridge & eaves and along X.
            int stripes = 10; // alternating red / cream along X
            int slopeSteps = best ? 5 : 3;
            Color redStripe = new Color(0.76f, 0.18f, 0.16f);
            Color creamStripe = new Color(0.92f, 0.88f, 0.77f);
            Color redUnder = new Color(0.52f, 0.13f, 0.12f);
            Color creamUnder = new Color(0.68f, 0.64f, 0.54f);

            SetSurf(b, RealLook.Linen, tint: 0.25f, turn: false, shade: 0.06f);
            for (int side = -1; side <= 1; side += 2) // -1 = front slope (towards -Z), +1 = rear slope (towards +Z)
            {
                float zEave = side < 0 ? (z0 - 0.14f) : (z1 + 0.14f);
                for (int ix = 0; ix < stripes; ix++)
                {
                    float u0 = ix / (float)stripes;
                    float u1 = (ix + 1) / (float)stripes;
                    float sx0 = Mathf.Lerp(x0 - 0.14f, x1 + 0.14f, u0);
                    float sx1 = Mathf.Lerp(x0 - 0.14f, x1 + 0.14f, u1);
                    bool isRed = (ix & 1) == 0;
                    Color topCol = isRed ? redStripe : creamStripe;
                    Color botCol = isRed ? redUnder : creamUnder;

                    for (int iz = 0; iz < slopeSteps; iz++)
                    {
                        float v0 = iz / (float)slopeSteps;
                        float v1 = (iz + 1) / (float)slopeSteps;

                        Vector3 p00 = AwningRoofPoint(sx0, u0, cz, zEave, v0, ridgeY, eaveY);
                        Vector3 p10 = AwningRoofPoint(sx1, u1, cz, zEave, v0, ridgeY, eaveY);
                        Vector3 p11 = AwningRoofPoint(sx1, u1, cz, zEave, v1, ridgeY, eaveY);
                        Vector3 p01 = AwningRoofPoint(sx0, u0, cz, zEave, v1, ridgeY, eaveY);

                        // Top sunlit cloth face
                        AddQuadUp(b, p00, p10, p11, p01, topCol, topCol, topCol, topCol);
                        // Underside shaded cloth face (visible from low camera angle!)
                        Vector3 off = Vector3.down * 0.015f;
                        AddQuadFacing(b, p00 + off, p01 + off, p11 + off, p10 + off,
                            Vector3.down, botCol, botCol, botCol, botCol);
                    }
                }
            }

            // Striped scalloped front & side hanging canvas valance skirt (0.28 m drop).
            for (int ix = 0; ix < stripes; ix++)
            {
                float u0 = ix / (float)stripes;
                float u1 = (ix + 1) / (float)stripes;
                float sx0 = Mathf.Lerp(x0 - 0.14f, x1 + 0.14f, u0);
                float sx1 = Mathf.Lerp(x0 - 0.14f, x1 + 0.14f, u1);
                bool isRed = (ix & 1) == 0;
                Color vc = isRed ? redStripe : creamStripe;
                Color vb = isRed ? redUnder : creamUnder;

                float sag0 = Mathf.Sin(u0 * Mathf.PI) * 0.06f;
                float sag1 = Mathf.Sin(u1 * Mathf.PI) * 0.06f;
                Vector3 t0 = new Vector3(sx0, eaveY - sag0, z0 - 0.14f);
                Vector3 t1 = new Vector3(sx1, eaveY - sag1, z0 - 0.14f);
                Vector3 b0 = t0 + new Vector3(0f, -0.28f, -0.02f);
                Vector3 b1 = t1 + new Vector3(0f, -0.28f, -0.02f);

                AddQuadFacing(b, b0, t0, t1, b1, Vector3.back, vb, vc, vc, vb);
                AddQuadFacing(b, b1, t1, t0, b0, Vector3.forward, vb, vb, vb, vb);
            }
        }

        static Vector3 AwningRoofPoint(float x, float uAlongX, float zRidge, float zEave,
                                       float vFromRidge, float ridgeY, float eaveY)
        {
            float z = Mathf.Lerp(zRidge, zEave, vFromRidge);
            // Real catenary cloth sag both across the slope and between the two end poles.
            float slopeSag = Mathf.Sin(vFromRidge * Mathf.PI) * 0.15f;
            float spanSag = Mathf.Sin(uAlongX * Mathf.PI) * (0.05f + 0.07f * Mathf.Sin(vFromRidge * Mathf.PI));
            float y = Mathf.Lerp(ridgeY, eaveY, vFromRidge) - slopeSag - spanSag;
            return new Vector3(x, y, z);
        }

        static void BuildPaddockTableAndProps(SceneryMeshBuilder b, bool best)
        {
            // Folding wooden paddock table under the striped awning (x = +5.95, z = +6.15, y = 0..0.76).
            const float tx = 5.95f;
            const float tz = 6.15f;
            const float tw = 1.75f;
            const float td = 0.78f;
            const float th = 0.76f;

            Color plankCol = new Color(0.56f, 0.44f, 0.30f);
            Color legCol = new Color(0.26f, 0.27f, 0.28f);

            SetSurf(b, RealLook.Planks, tint: 0.62f, turn: false, shade: 0.06f);
            AddBox(b, new Vector3(tx, th - 0.025f, tz), new Vector3(tw, 0.05f, td), Vector3.zero, plankCol);

            // Folding tubular steel legs
            SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.20f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float lx = tx + sx * (tw * 0.42f);
                AddBeamBetween(b, new Vector3(lx, 0f, tz - td * 0.36f), new Vector3(lx, th - 0.04f, tz + td * 0.32f), 0.028f, 0.028f, legCol);
                AddBeamBetween(b, new Vector3(lx, 0f, tz + td * 0.36f), new Vector3(lx, th - 0.04f, tz - td * 0.32f), 0.028f, 0.028f, legCol);
            }

            // Thermos flask (brushed steel/red body + screw cup lid + side handle).
            Vector3 fp = new Vector3(tx - 0.42f, th, tz - 0.08f);
            int segs = best ? 12 : 8;
            SetSurf(b, RealLook.PaintedSteel, tint: 0.22f, turn: false, shade: 0.04f);
            AddCylinder(b, fp + Vector3.up * 0.135f, 0.054f, 0.27f, Vector3.zero, segs, new Color(0.70f, 0.17f, 0.15f));
            SetSurf(b, RealLook.RustMetal, tint: 0.22f, turn: false, shade: 0.02f);
            AddCylinder(b, fp + Vector3.up * 0.295f, 0.056f, 0.065f, Vector3.zero, segs, new Color(0.74f, 0.75f, 0.77f)); // cup lid
            AddBox(b, fp + new Vector3(0.062f, 0.145f, 0f), new Vector3(0.024f, 0.15f, 0.024f), Vector3.zero, new Color(0.15f, 0.15f, 0.16f)); // handle
            // Small enamel mug beside the thermos
            SetSurf(b, RealLook.PaintedSteel, tint: 0.18f, turn: false, shade: 0.04f);
            AddCylinder(b, fp + new Vector3(0.16f, 0.048f, -0.04f), 0.042f, 0.096f, Vector3.zero, 8, new Color(0.88f, 0.86f, 0.78f));

            // Tools laid out on the right side of the paddock table (spanners, oil tin, red metal toolbox, rag).
            SetSurf(b, RealLook.PaintedSteel, tint: 0.25f, turn: false, shade: 0.08f);
            AddBox(b, new Vector3(tx + 0.42f, th + 0.095f, tz + 0.06f), new Vector3(0.46f, 0.19f, 0.22f), new Vector3(0f, -12f, 0f), new Color(0.68f, 0.18f, 0.15f));
            SetSurf(b, RealLook.RustMetal, tint: 0.30f, turn: false, shade: 0.06f);
            AddBox(b, new Vector3(tx + 0.06f, th + 0.008f, tz - 0.12f), new Vector3(0.28f, 0.015f, 0.032f), new Vector3(0f, 18f, 0f), new Color(0.62f, 0.63f, 0.65f));
            AddBox(b, new Vector3(tx + 0.14f, th + 0.008f, tz + 0.02f), new Vector3(0.22f, 0.014f, 0.026f), new Vector3(0f, -24f, 0f), new Color(0.58f, 0.59f, 0.61f));
            AddOilCan(b, new Vector3(tx - 0.12f, th, tz + 0.14f), 0.062f, 0.17f, new Color(0.24f, 0.42f, 0.32f));
        }

        static void BuildPaddockTyresAndCones(SceneryMeshBuilder b, bool best)
        {
            int segs = best ? 16 : 12;
            int profSegs = best ? 10 : 8;

            // Tyre stack beside awning right corner & by left fence gate.
            Vector3 tA = new Vector3(9.35f, 0f, 5.45f);
            AddRealTyre(b, tA + new Vector3(0f, 0.145f, 0f), Quaternion.identity, 0.36f, 0.21f, 0.28f, segs, profSegs, true);
            AddRealTyre(b, tA + new Vector3(0.03f, 0.425f, -0.02f), Quaternion.Euler(0f, 40f, 0f), 0.36f, 0.21f, 0.28f, segs, profSegs, true);
            AddRealTyre(b, tA + new Vector3(-0.02f, 0.705f, 0.02f), Quaternion.Euler(0f, 80f, 0f), 0.35f, 0.20f, 0.27f, segs, profSegs, true);

            Vector3 tB = new Vector3(-5.15f, 0f, 7.85f);
            AddRealTyre(b, tB + new Vector3(0f, 0.145f, 0f), Quaternion.identity, 0.36f, 0.21f, 0.28f, segs, profSegs, true);
            AddRealTyre(b, tB + new Vector3(0.02f, 0.425f, 0.01f), Quaternion.Euler(0f, 25f, 0f), 0.35f, 0.20f, 0.27f, segs, profSegs, true);
            AddRealTyre(b, tB + new Vector3(0.54f, 0.35f, -0.14f), Quaternion.Euler(78f, 24f, 0f), 0.36f, 0.21f, 0.28f, segs, profSegs, true);

            // Traffic cones with scuffed dirt around bases marking the paddock edge.
            Vector3[] conePos =
            {
                new Vector3(-4.55f, 0f, 5.15f),
                new Vector3(-6.20f, 0f, 3.65f),
                new Vector3( 3.05f, 0f, 4.35f),
                new Vector3( 7.20f, 0f, 3.85f),
                new Vector3( 9.65f, 0f, 4.15f)
            };
            float[] coneYaws = { 12f, -18f, 26f, -8f, 35f };
            for (int i = 0; i < conePos.Length; i++)
                AddDirtyTrafficCone(b, conePos[i], coneYaws[i], best ? 10 : 8);
        }

        static void AddDirtyTrafficCone(SceneryMeshBuilder b, Vector3 pos, float yawDeg, int segs)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);

            // Weighted dark rubber square base with dusty rim.
            SetSurf(b, RealLook.RubberTile, tint: 0.45f, turn: false, shade: 0.22f);
            AddOrientedBox(b, pos, rot, new Vector3(0f, 0.024f, 0f), new Vector3(0.36f, 0.048f, 0.36f), Vector3.zero, new Color(0.18f, 0.17f, 0.16f));

            // Tapered road-orange body in 3 rings: dusty scuffed lower band, worn white collar, bright top.
            SetSurf(b, RealLook.WornPlaster, tint: 0.14f, turn: false, shade: 0.08f);
            Color orangeDirty = new Color(0.56f, 0.28f, 0.12f); // road dust & grime near base
            Color orangeMain = new Color(0.88f, 0.34f, 0.08f);
            Color whiteBand = new Color(0.86f, 0.84f, 0.78f);

            AddTaperedFrustum(b, pos, 0.045f, 0.26f, 0.135f, 0.095f, segs, orangeDirty, orangeMain);
            AddTaperedFrustum(b, pos, 0.26f, 0.42f, 0.095f, 0.068f, segs, whiteBand, whiteBand);
            AddTaperedFrustum(b, pos, 0.42f, 0.58f, 0.068f, 0.036f, segs, orangeMain, orangeMain);
        }

        static void BuildPaddockFlagString(SceneryMeshBuilder b, bool best)
        {
            // Bunting rope + small cloth pennants strung in a catenary from awning pole to wooden paddock poles.
            const float postZ = 8.45f;
            Color poleCol = new Color(0.42f, 0.35f, 0.28f);
            SetSurf(b, RealLook.Planks, tint: 0.60f, turn: true, shade: 0.14f);
            AddCylinder(b, new Vector3(-7.4f, 1.38f, postZ), 0.055f, 2.82f, Vector3.zero, 6, poleCol);
            AddCylinder(b, new Vector3(-16.2f, 1.38f, postZ + 0.2f), 0.055f, 2.82f, Vector3.zero, 6, poleCol);

            Vector3 pA = new Vector3(3.60f, 2.54f, 4.80f);
            Vector3 pB = new Vector3(-7.40f, 2.68f, postZ);
            Vector3 pC = new Vector3(-16.20f, 2.66f, postZ + 0.2f);

            AddFlagSpan(b, pA, pB, best ? 15 : 11, 0.42f, 101);
            AddFlagSpan(b, pB, pC, best ? 10 : 7, 0.34f, 211);
        }

        static void AddFlagSpan(SceneryMeshBuilder b, Vector3 a, Vector3 c, int flagCount, float sag, int seed)
        {
            Color cordCol = new Color(0.56f, 0.52f, 0.44f);
            Color[] palette =
            {
                new Color(0.76f, 0.18f, 0.16f), // club red
                new Color(0.90f, 0.86f, 0.74f), // cream
                new Color(0.18f, 0.30f, 0.52f), // navy
                new Color(0.84f, 0.66f, 0.20f)  // ochre yellow
            };

            Vector3 prev = a;
            int ropeSegs = flagCount + 1;
            SetSurf(b, RealLook.Linen, tint: 0.22f, turn: false, shade: 0.06f);
            for (int i = 1; i <= ropeSegs; i++)
            {
                float t = i / (float)ropeSegs;
                Vector3 cur = Vector3.Lerp(a, c, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);
                AddBeamBetween(b, prev, cur, 0.012f, 0.012f, cordCol);
                prev = cur;
            }

            Vector3 spanDir = (c - a);
            spanDir.y = 0f;
            if (spanDir.sqrMagnitude > 1e-4f) spanDir.Normalize();
            else spanDir = Vector3.left;
            Vector3 faceNorm = Vector3.Cross(Vector3.up, spanDir).normalized;

            for (int i = 0; i < flagCount; i++)
            {
                float t0 = (i + 0.35f) / (flagCount + 0.7f);
                float t1 = (i + 0.92f) / (flagCount + 0.7f);
                float tm = 0.5f * (t0 + t1);

                Vector3 top0 = Vector3.Lerp(a, c, t0) + Vector3.down * (Mathf.Sin(t0 * Mathf.PI) * sag);
                Vector3 top1 = Vector3.Lerp(a, c, t1) + Vector3.down * (Mathf.Sin(t1 * Mathf.PI) * sag);
                float breeze = 0.05f + 0.04f * SceneryNoise.Hash(i, seed, 5);
                Vector3 tip = Vector3.Lerp(a, c, tm) + Vector3.down * (Mathf.Sin(tm * Mathf.PI) * sag + 0.32f)
                            + faceNorm * breeze;

                Color col = palette[(i + seed) % palette.Length];
                Color tipCol = Palette.Darker(col, 0.12f);
                // Double-sided pennant triangle
                b.AddFlatTriangle(top0, top1, tip, col, col, tipCol);
                b.AddFlatTriangle(top1, top0, tip, col, col, tipCol);
            }
        }

        static void BuildPaddockVergeGrassAndDaisies(Transform parent, bool best, List<Mesh> ownedMeshes)
        {
            var rng = new System.Random(41209);
            var grassSpots = new List<Vector3>(110);
            var daisySpots = new List<Vector3>(48);

            int grassTarget = best ? 92 : 52;
            int daisyTarget = best ? 38 : 22;

            // Scatter short grass & daisies organically along the gravel-to-meadow margin (z = +5.8..+22 m and flanks).
            int guard = 0;
            while (grassSpots.Count < grassTarget && guard++ < 600)
            {
                float x = SceneryNoise.Range(rng, -22f, 22f);
                float z = SceneryNoise.Range(rng, -4f, 22f);
                // Keep asphalt paddock pad & awning interior clear of tall grass.
                if (x > -7.0f && x < 10.4f && z > -11.0f && z < 6.0f) continue;
                if (x > 3.2f && x < 9.4f && z > 4.4f && z < 8.6f) continue;

                float gy = SampleMeadowHillY(x, z);
                grassSpots.Add(new Vector3(x, Mathf.Max(0f, gy), z));
            }

            guard = 0;
            while (daisySpots.Count < daisyTarget && guard++ < 400)
            {
                float x = SceneryNoise.Range(rng, -19f, 18f);
                float z = SceneryNoise.Range(rng, 2.5f, 20f);
                if (x > -6.8f && x < 10.2f && z < 6.2f) continue;
                if (x > 3.2f && x < 9.4f && z > 4.4f && z < 8.8f) continue;

                float gy = SampleMeadowHillY(x, z);
                daisySpots.Add(new Vector3(x, Mathf.Max(0f, gy), z));
            }

            Material leafMat = RealLook.Leaves();
            if (grassSpots.Count > 0)
            {
                Mesh grassMesh = RealPlants.VergeChunk(grassSpots.ToArray(), RealPlants.CardGrass, 8011, new Color(0.92f, 0.99f, 0.84f));
                if (grassMesh != null)
                {
                    ownedMeshes.Add(grassMesh);
                    GameObject go = Build.MeshObject("RealPaddock_VergeGrass", parent, grassMesh, leafMat, false);
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr != null) RealMesh.SetMaterials(mr, grassMesh, leafMat);
                    SetSceneryShadows(go, castShadows: false, receiveShadows: true);
                }
            }

            if (daisySpots.Count > 0)
            {
                Mesh daisyMesh = RealPlants.VergeChunk(daisySpots.ToArray(), RealPlants.CardFlowers, 8093, new Color(1.00f, 1.00f, 0.96f));
                if (daisyMesh != null)
                {
                    ownedMeshes.Add(daisyMesh);
                    GameObject go = Build.MeshObject("RealPaddock_VergeDaisies", parent, daisyMesh, leafMat, false);
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr != null) RealMesh.SetMaterials(mr, daisyMesh, leafMat);
                    SetSceneryShadows(go, castShadows: false, receiveShadows: true);
                }
            }
        }

        static void BuildPaddockTreesAndHedges(Transform parent, bool best)
        {
            Material surfMat = RealLook.Surface();

            // Hedgerow bays (9 m each) along far paddock edge (20..26 m), keeping a scenic meadow gap in the middle.
            Vector4[] hedgeSpecs = // x, z, yawDeg, variant
            {
                new Vector4(-26.5f, 21.5f,  86f, 0),
                new Vector4(-17.8f, 20.6f,  92f, 1),
                new Vector4( -9.0f, 20.2f,  96f, 2),
                new Vector4(  7.5f, 20.8f,  84f, 0),
                new Vector4( 16.2f, 22.0f,  78f, 1),
                new Vector4( 24.8f, 23.8f,  74f, 2)
            };
            int hedgeCount = best ? hedgeSpecs.Length : 4;
            for (int i = 0; i < hedgeCount; i++)
            {
                Vector4 sp = hedgeSpecs[i];
                Mesh hm = RealPlants.MeadowHedgerowBay((int)sp.w);
                if (hm == null) continue;
                float y = SampleMeadowHillY(sp.x, sp.y);
                PlaceRealPlant(parent, "RealPaddock_Hedge_" + i, hm, surfMat,
                    new Vector3(sp.x, y, sp.y), Quaternion.Euler(0f, sp.z, 0f), Vector3.one, castShadows: best);
            }

            // Real oaks at 22..38 m (kept clear of upper-left title sky; rich framing left-edge & right-mid).
            Vector4[] oakSpecs = // x, z, scale, variant
            {
                new Vector4(-22.5f, 24.5f, 1.05f, 0),
                new Vector4(-13.5f, 28.5f, 0.92f, 1),
                new Vector4( -4.2f, 34.0f, 0.98f, 2),
                new Vector4( 10.5f, 25.5f, 1.08f, 0),
                new Vector4( 18.8f, 22.5f, 0.96f, 1),
                new Vector4( 27.5f, 29.0f, 1.12f, 2),
                new Vector4(-32.0f, 32.0f, 1.04f, 1)
            };
            int oakCount = best ? oakSpecs.Length : 5;
            for (int i = 0; i < oakCount; i++)
            {
                Vector4 sp = oakSpecs[i];
                Mesh tm = RealPlants.BroadleafTree(BroadleafSpecies.Oak, (int)sp.w);
                if (tm == null) continue;
                float y = SampleMeadowHillY(sp.x, sp.y) - 0.15f;
                PlaceRealPlant(parent, "RealPaddock_Oak_" + i, tm, surfMat,
                    new Vector3(sp.x, y, sp.y), Quaternion.Euler(0f, i * 67f + 22f, 0f),
                    Vector3.one * sp.z, castShadows: best);
            }

            // Distant meadow oaks at 44..60 m (low-poly RealPlants.MeadowFarBroadleaf -> 14 cards each).
            Vector4[] farSpecs =
            {
                new Vector4(-38f, 46f, 1.15f, 0),
                new Vector4(-20f, 52f, 1.05f, 1),
                new Vector4(  2f, 56f, 1.12f, 0),
                new Vector4( 21f, 48f, 1.20f, 1),
                new Vector4( 36f, 44f, 1.08f, 0),
                new Vector4( 46f, 54f, 1.18f, 1)
            };
            int farCount = best ? farSpecs.Length : 4;
            for (int i = 0; i < farCount; i++)
            {
                Vector4 sp = farSpecs[i];
                Mesh fm = RealPlants.MeadowFarBroadleaf((int)sp.w);
                if (fm == null) continue;
                float y = SampleMeadowHillY(sp.x, sp.y) - 0.25f;
                PlaceRealPlant(parent, "RealPaddock_FarOak_" + i, fm, surfMat,
                    new Vector3(sp.x, y, sp.y), Quaternion.Euler(0f, i * 83f, 0f),
                    Vector3.one * sp.z, castShadows: false);
            }

            // 3 flowering/green bushes nestled by fence ends.
            Vector3[] bushPos =
            {
                new Vector3(-11.2f, 0f, 10.2f),
                new Vector3( 12.2f, 0f,  9.8f),
                new Vector3(-16.8f, 0f, 11.4f)
            };
            int bushCount = best ? bushPos.Length : 2;
            for (int i = 0; i < bushCount; i++)
            {
                Vector3 bp = bushPos[i];
                bp.y = SampleMeadowHillY(bp.x, bp.z);
                Mesh bm = i == 1 ? RealPlants.FloweringBush(0) : RealPlants.GreenBush(i);
                if (bm == null) continue;
                PlaceRealPlant(parent, "RealPaddock_Bush_" + i, bm, surfMat,
                    bp, Quaternion.Euler(0f, i * 110f, 0f), Vector3.one * 1.15f, castShadows: false);
            }
        }

        static void PlaceRealPlant(Transform parent, string name, Mesh mesh, Material solidMat,
                                   Vector3 localPos, Quaternion localRot, Vector3 localScale, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            RealMesh.SetMaterials(mr, mesh, solidMat);
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        // ================================================================================
        //  PODIUM — PAINTED PLANKS, STEEL EDGES, SCUFFED DECK & CANVAS BACK WALL
        //  Uses ONLY CommonLayers (WornPlaster, StoneBlock, Planks, Linen, RustMetal)
        //  so it works cleanly across all 28 race worlds and in menu mode.
        // ================================================================================

        /// <summary>
        /// Builds the real-look victory podium (scuffed floor pad, three painted-plank steps with
        /// steel angle-iron edges and 1/2/3 front plates, plus curved canvas back wall on a steel
        /// frame) at <paramref name="parent"/> (exact same coordinates as classic <see cref="Podium"/>).
        /// </summary>
        public static void BuildPodium(Transform parent, TrackDefinition def, LookTier tier, List<Mesh> ownedMeshes)
        {
            if (parent == null) return;
            bool best = tier >= LookTier.Best;

            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                var solid = new SceneryMeshBuilder();
                var backdrop = new SceneryMeshBuilder();

                BuildPodiumFloor(solid, def, best);
                BuildPodiumCanvasWall(backdrop, def, best);

                // Three carpentry steps at exact Podium.cs coordinates & heights (viewer faces -Z: +X is left = 2nd, -X is right = 3rd).
                Color goldTrim = new Color(0.86f, 0.70f, 0.24f);
                Color silverTrim = new Color(0.74f, 0.78f, 0.82f);
                Color bronzeTrim = new Color(0.72f, 0.46f, 0.26f);

                BuildPodiumStep(solid, new Vector3(0f, 0f, 0f), 1.84f, 1.72f, Podium.Step1Height, goldTrim);
                BuildPodiumStep(solid, new Vector3(1.86f, 0f, -0.10f), 1.82f, 1.62f, Podium.Step2Height, silverTrim);
                BuildPodiumStep(solid, new Vector3(-1.86f, 0f, -0.10f), 1.82f, 1.62f, Podium.Step3Height, bronzeTrim);

                Mesh stageMesh = solid.ToMesh("RealPodium_Stage");
                ownedMeshes.Add(stageMesh);
                GameObject stageGo = Build.MeshObject("RealPodium_Stage", parent, stageMesh, RealLook.Surface(), false);
                SetSceneryShadows(stageGo, castShadows: true, receiveShadows: true);

                // Keep the 15 m curved canvas backdrop non-casting so race worlds whose sun shines from -Z
                // never throw the backdrop's shadow across the podium steps, drivers or winning vehicle.
                Mesh backdropMesh = backdrop.ToMesh("RealPodium_Backdrop");
                ownedMeshes.Add(backdropMesh);
                GameObject backdropGo = Build.MeshObject("RealPodium_Backdrop", parent, backdropMesh, RealLook.Surface(), false);
                SetSceneryShadows(backdropGo, castShadows: false, receiveShadows: true);

                // Crisp metallic/soft-lit 1, 2, 3 numerals on the front steel plates (same geometric numerals as today).
                BuildPodiumStepPlateNumeral(parent, 1, new Vector3(0f, Podium.Step1Height * 0.50f, 0.90f),
                    Mathf.Min(0.46f, Podium.Step1Height * 0.78f) * 0.58f, goldTrim, ownedMeshes);
                BuildPodiumStepPlateNumeral(parent, 2, new Vector3(1.86f, Podium.Step2Height * 0.50f, -0.10f + 0.85f),
                    Mathf.Min(0.46f, Podium.Step2Height * 0.78f) * 0.58f, silverTrim, ownedMeshes);
                BuildPodiumStepPlateNumeral(parent, 3, new Vector3(-1.86f, Podium.Step3Height * 0.50f, -0.10f + 0.85f),
                    Mathf.Min(0.46f, Podium.Step3Height * 0.78f) * 0.58f, bronzeTrim, ownedMeshes);
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        /// <summary>
        /// Middle and height of the chocks under a parked boat, whose place is 4 cm above the floor. The top
        /// stays at the hull; a boat that stands higher gets chocks that reach further down.
        /// </summary>
        public static void ChockHeight(float extraHeight, out float middle, out float height)
        {
            float top = extraHeight > 0f ? 0.37f : 0.35f;
            float foot = -0.04f - extraHeight;
            middle = (top + foot) * 0.5f;
            height = top - foot;
        }

        /// <summary>Real timber-and-steel hull chocks for parked boats on the real podium.</summary>
        public static void BuildPodiumBoatChocks(Transform parent, List<Mesh> ownedMeshes, float extraHeight = 0f)
        {
            if (parent == null) return;
            float y, h;
            ChockHeight(extraHeight, out y, out h);
            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                var b = new SceneryMeshBuilder();
                SetSurf(b, RealLook.Planks, tint: 0.62f, turn: false, shade: 0.16f);
                Color timber = new Color(0.36f, 0.28f, 0.20f);
                AddBox(b, new Vector3(0f, y,  0.95f), new Vector3(1.28f, h, 0.24f), Vector3.zero, timber);
                AddBox(b, new Vector3(0f, y, -1.05f), new Vector3(1.38f, h, 0.24f), Vector3.zero, timber);
                SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.22f);
                Color iron = new Color(0.24f, 0.25f, 0.26f);
                AddBox(b, new Vector3(-0.62f, y,  0.95f), new Vector3(0.06f, h + 0.01f, 0.26f), Vector3.zero, iron);
                AddBox(b, new Vector3( 0.62f, y,  0.95f), new Vector3(0.06f, h + 0.01f, 0.26f), Vector3.zero, iron);
                AddBox(b, new Vector3(-0.67f, y, -1.05f), new Vector3(0.06f, h + 0.01f, 0.26f), Vector3.zero, iron);
                AddBox(b, new Vector3( 0.67f, y, -1.05f), new Vector3(0.06f, h + 0.01f, 0.26f), Vector3.zero, iron);

                Mesh m = b.ToMesh("RealPodium_BoatChocks");
                ownedMeshes.Add(m);
                GameObject go = Build.MeshObject("BoatChocks", parent, m, RealLook.Surface(), false);
                SetSceneryShadows(go, castShadows: true, receiveShadows: true);
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        static void BuildPodiumFloor(SceneryMeshBuilder b, TrackDefinition def, bool best)
        {
            Color floorCol = def != null
                ? Color.Lerp(new Color(0.36f, 0.35f, 0.34f), def.Road, 0.28f)
                : new Color(0.36f, 0.35f, 0.34f);
            Color padCol = Palette.Darker(floorCol, 0.16f);
            Color kerbCol = new Color(0.46f, 0.44f, 0.40f);

            // Outer scuffed concrete/plaster stage disc (radius 18.5 m, WornPlaster).
            int discSegs = best ? 32 : 24;
            SetSurf(b, RealLook.WornPlaster, tint: 0.55f, turn: false, shade: 0.10f);
            AddFlatDisc(b, new Vector3(0f, -0.02f, -0.8f), 18.5f, discSegs, floorCol, Palette.Darker(floorCol, 0.20f));

            // Inner scuffed podium apron (radius 5.8 m) + weathered stone kerb border (StoneBlock).
            AddFlatDisc(b, new Vector3(0f, 0.0f, -1.2f), 5.75f, discSegs, padCol, Palette.Darker(padCol, 0.12f));
            SetSurf(b, RealLook.StoneBlock, tint: 0.58f, turn: false, shade: 0.14f);
            for (int i = 0; i < discSegs; i++)
            {
                float a0 = (i / (float)discSegs) * (Mathf.PI * 2f);
                float a1 = ((i + 1) / (float)discSegs) * (Mathf.PI * 2f);
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                AddQuadUp(b,
                    new Vector3(c0 * 5.72f, 0.014f, -1.2f + s0 * 5.72f),
                    new Vector3(c0 * 6.02f, 0.014f, -1.2f + s0 * 6.02f),
                    new Vector3(c1 * 6.02f, 0.014f, -1.2f + s1 * 6.02f),
                    new Vector3(c1 * 5.72f, 0.014f, -1.2f + s1 * 5.72f),
                    kerbCol, kerbCol, kerbCol, kerbCol);
            }
        }

        static void BuildPodiumCanvasWall(SceneryMeshBuilder b, TrackDefinition def, bool best)
        {
            // Curved taut canvas back wall (Linen) on a dark weathered steel frame (RustMetal).
            // Centered at (0, -0.5, +0.8), radius 15.8 m, height 15.2 m, arc 206 deg facing camera (+Z).
            const float radius = 15.8f;
            const float height = 15.2f;
            const float arcDeg = 206f;
            int segs = best ? 28 : 20;
            float halfArc = arcDeg * 0.5f * Mathf.Deg2Rad;
            Vector3 arcOrigin = new Vector3(0f, -0.5f, 0.8f);

            Color rawSky = def != null ? def.Sky : Palette.Sky;
            // Calm desaturated photographic canvas dye tinted by the level's sky/palette.
            float luma = rawSky.r * 0.299f + rawSky.g * 0.587f + rawSky.b * 0.114f;
            Color calmCanvas = Color.Lerp(new Color(luma, luma, luma), rawSky, 0.42f);
            Color canvasTop = Color.Lerp(calmCanvas, new Color(0.24f, 0.26f, 0.30f), 0.32f);
            Color canvasBot = Color.Lerp(calmCanvas, new Color(0.16f, 0.17f, 0.20f), 0.46f);

            SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.12f);
            for (int i = 0; i < segs; i++)
            {
                float u0 = i / (float)segs;
                float u1 = (i + 1) / (float)segs;
                float a0 = Mathf.PI - halfArc + u0 * (halfArc * 2f);
                float a1 = Mathf.PI - halfArc + u1 * (halfArc * 2f);

                // Subtle vertical canvas seam ripple so backdrop reads as real stretched fabric panels.
                float seam0 = (i % 4 == 0) ? 0.90f : 1.0f;
                float seam1 = ((i + 1) % 4 == 0) ? 0.90f : 1.0f;
                Vector3 p00 = arcOrigin + new Vector3(Mathf.Sin(a0) * radius, 0f, Mathf.Cos(a0) * radius);
                Vector3 p01 = arcOrigin + new Vector3(Mathf.Sin(a0) * radius, height, Mathf.Cos(a0) * radius);
                Vector3 p11 = arcOrigin + new Vector3(Mathf.Sin(a1) * radius, height, Mathf.Cos(a1) * radius);
                Vector3 p10 = arcOrigin + new Vector3(Mathf.Sin(a1) * radius, 0f, Mathf.Cos(a1) * radius);

                Vector3 midNorm = new Vector3(-Mathf.Sin(0.5f * (a0 + a1)), 0f, -Mathf.Cos(0.5f * (a0 + a1)));
                AddQuadFacing(b, p00, p01, p11, p10, midNorm,
                    ScaleColor(canvasBot, seam0), ScaleColor(canvasTop, seam0),
                    ScaleColor(canvasTop, seam1), ScaleColor(canvasBot, seam1));
            }

            // Visible vertical steel scaffold uprights & lower crossbar anchoring the canvas wall.
            SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.22f);
            Color frameCol = new Color(0.22f, 0.23f, 0.24f);
            int posts = 7;
            for (int i = 0; i < posts; i++)
            {
                float u = (i + 0.5f) / posts;
                float ang = Mathf.PI - halfArc * 0.78f + u * (halfArc * 1.56f);
                float px = Mathf.Sin(ang) * (radius - 0.10f);
                float pz = 0.8f + Mathf.Cos(ang) * (radius - 0.10f);
                AddCylinder(b, new Vector3(px, 4.2f, pz), 0.055f, 9.4f, Vector3.zero, 6, frameCol);
            }
        }

        static void BuildPodiumStep(SceneryMeshBuilder b, Vector3 basePos, float width, float depth,
                                    float height, Color accentTrim)
        {
            // Carpentry step built of horizontal painted Planks, scuffed dark base & deck wear,
            // plus riveted steel angle-iron corner trims & front steel number plate (RustMetal).
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            Color paintMain = new Color(0.76f, 0.75f, 0.71f);   // weathered warm off-white painted planks
            Color paintScuff = new Color(0.50f, 0.49f, 0.46f);  // scuffed boot-mark floor edge
            Color deckEdge = new Color(0.64f, 0.62f, 0.58f);
            Color deckCenter = new Color(0.48f, 0.46f, 0.42f);  // scuffed standing footprint in middle of deck
            Color steelDark = new Color(0.24f, 0.25f, 0.26f);
            Color plateSteel = new Color(0.14f, 0.16f, 0.20f);

            // Painted horizontal planks side walls (with scuffed gradient bottom->top).
            SetSurf(b, RealLook.Planks, tint: 0.32f, turn: false, shade: 0.10f);
            Vector3 b00 = basePos + new Vector3(-hw, 0f, -hd);
            Vector3 b10 = basePos + new Vector3( hw, 0f, -hd);
            Vector3 b11 = basePos + new Vector3( hw, 0f,  hd);
            Vector3 b01 = basePos + new Vector3(-hw, 0f,  hd);
            Vector3 t00 = basePos + new Vector3(-hw, height, -hd);
            Vector3 t10 = basePos + new Vector3( hw, height, -hd);
            Vector3 t11 = basePos + new Vector3( hw, height,  hd);
            Vector3 t01 = basePos + new Vector3(-hw, height,  hd);

            AddQuadFacing(b, b11, t11, t01, b01, Vector3.forward, paintScuff, paintMain, paintMain, paintScuff); // +Z front
            AddQuadFacing(b, b00, t00, t10, b10, Vector3.back, paintScuff, paintMain, paintMain, paintScuff);    // -Z back
            AddQuadFacing(b, b10, t10, t11, b11, Vector3.right, paintScuff, paintMain, paintMain, paintScuff);   // +X
            AddQuadFacing(b, b01, t01, t00, b00, Vector3.left, paintScuff, paintMain, paintMain, paintScuff);    // -X

            // Scuffed wooden plank top deck (4 triangles meeting at scuffed central standing spot).
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.08f);
            Vector3 topCenter = basePos + new Vector3(0f, height, 0f);
            b.AddFlatTriangle(topCenter, t00, t01, deckCenter, deckEdge, deckEdge);
            b.AddFlatTriangle(topCenter, t01, t11, deckCenter, deckEdge, deckEdge);
            b.AddFlatTriangle(topCenter, t11, t10, deckCenter, deckEdge, deckEdge);
            b.AddFlatTriangle(topCenter, t10, t00, deckCenter, deckEdge, deckEdge);

            // Weathered steel angle-iron vertical corner edges + bottom steel kick-plinth (RustMetal).
            SetSurf(b, RealLook.RustMetal, tint: 0.42f, turn: false, shade: 0.16f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddBox(b, basePos + new Vector3(sx * hw, height * 0.5f, sz * hd),
                        new Vector3(0.065f, height + 0.006f, 0.065f), Vector3.zero, steelDark);

            // Bottom steel kick rail
            AddBox(b, basePos + new Vector3(0f, 0.03f, hd + 0.012f), new Vector3(width + 0.05f, 0.06f, 0.04f), Vector3.zero, steelDark);
            AddBox(b, basePos + new Vector3(0f, 0.03f, -hd - 0.012f), new Vector3(width + 0.05f, 0.06f, 0.04f), Vector3.zero, steelDark);
            AddBox(b, basePos + new Vector3(hw + 0.012f, 0.03f, 0f), new Vector3(0.04f, 0.06f, depth + 0.05f), Vector3.zero, steelDark);
            AddBox(b, basePos + new Vector3(-hw - 0.012f, 0.03f, 0f), new Vector3(0.04f, 0.06f, depth + 0.05f), Vector3.zero, steelDark);

            // Top steel edge nosing strip tinted subtly with gold / silver / bronze for 1st / 2nd / 3rd.
            SetSurf(b, RealLook.RustMetal, tint: 0.22f, turn: false, shade: 0.06f);
            AddBox(b, basePos + new Vector3(0f, height - 0.022f, hd + 0.012f), new Vector3(width + 0.06f, 0.052f, 0.045f), Vector3.zero, accentTrim);
            AddBox(b, basePos + new Vector3(0f, height - 0.022f, -hd - 0.012f), new Vector3(width + 0.06f, 0.052f, 0.045f), Vector3.zero, accentTrim);
            AddBox(b, basePos + new Vector3(hw + 0.012f, height - 0.022f, 0f), new Vector3(0.045f, 0.052f, depth + 0.06f), Vector3.zero, accentTrim);
            AddBox(b, basePos + new Vector3(-hw - 0.012f, height - 0.022f, 0f), new Vector3(0.045f, 0.052f, depth + 0.06f), Vector3.zero, accentTrim);

            // Bolted dark steel front number plate on +Z face (matches Podium plaque placement).
            float plateW = Mathf.Min(0.56f, height * 0.90f);
            float plateH = Mathf.Min(0.46f, height * 0.78f);
            float plateY = height * 0.50f;
            SetSurf(b, RealLook.RustMetal, tint: 0.35f, turn: false, shade: 0.24f);
            AddBox(b, basePos + new Vector3(0f, plateY, hd + 0.018f), new Vector3(plateW, plateH, 0.028f), Vector3.zero, plateSteel);
            // Four corner rivet heads on the steel plate
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    AddBox(b, basePos + new Vector3(sx * (plateW * 0.42f), plateY + sy * (plateH * 0.38f), hd + 0.034f),
                        new Vector3(0.024f, 0.024f, 0.014f), Vector3.zero, accentTrim);
        }

        static void BuildPodiumStepPlateNumeral(Transform parent, int place, Vector3 localPos,
                                                float h, Color numeralCol, List<Mesh> ownedMeshes)
        {
            // Same chunky geometric 1, 2, 3 numerals as classic Podium.cs, rotated 180 deg around Y
            // so local +X runs left-to-right when viewed from +Z camera.
            var b = new SceneryMeshBuilder();
            SetSurf(b, 0, tint: 0f, turn: false, shade: 0f);

            float t = h * 0.22f;
            float w = h * 0.62f;
            float d = 0.024f;
            float halfH = h * 0.5f;
            float halfW = w * 0.5f;

            switch (place)
            {
                case 1:
                    AddBox(b, Vector3.zero, new Vector3(t, h, d), Vector3.zero, numeralCol);
                    AddBox(b, new Vector3(-t * 0.72f, halfH - t * 0.65f, 0f), new Vector3(t * 0.95f, t * 0.78f, d), new Vector3(0f, 0f, 24f), numeralCol);
                    AddBox(b, new Vector3(0f, -halfH + t * 0.45f, 0f), new Vector3(w * 0.95f, t * 0.90f, d), Vector3.zero, numeralCol);
                    break;
                case 2:
                    AddBox(b, new Vector3(0f, halfH - t * 0.5f, 0f), new Vector3(w, t, d), Vector3.zero, numeralCol);
                    AddBox(b, new Vector3(halfW - t * 0.5f, halfH * 0.5f, 0f), new Vector3(t, halfH, d), Vector3.zero, numeralCol);
                    AddBox(b, Vector3.zero, new Vector3(w, t, d), Vector3.zero, numeralCol);
                    AddBox(b, new Vector3(-halfW + t * 0.5f, -halfH * 0.5f, 0f), new Vector3(t, halfH, d), Vector3.zero, numeralCol);
                    AddBox(b, new Vector3(0f, -halfH + t * 0.5f, 0f), new Vector3(w, t, d), Vector3.zero, numeralCol);
                    break;
                default:
                    AddBox(b, new Vector3(0f, halfH - t * 0.5f, 0f), new Vector3(w, t, d), Vector3.zero, numeralCol);
                    AddBox(b, Vector3.zero, new Vector3(w * 0.88f, t, d), Vector3.zero, numeralCol);
                    AddBox(b, new Vector3(0f, -halfH + t * 0.5f, 0f), new Vector3(w, t, d), Vector3.zero, numeralCol);
                    AddBox(b, new Vector3(halfW - t * 0.5f, 0f, 0f), new Vector3(t, h, d), Vector3.zero, numeralCol);
                    break;
            }

            Mesh m = b.ToMesh("RealPodium_Numeral_" + place);
            ownedMeshes.Add(m);
            // Soft self-lit metallic glow (0.48) keeps 1/2/3 crisp in both daytime & night/mine worlds without blooming.
            Material mat = RealLook.Glow(numeralCol, 0.48f);
            GameObject go = Build.MeshObject("PlaceNumber_" + place, parent, m, mat, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            SetSceneryShadows(go, castShadows: false, receiveShadows: false);
        }

        // ================================================================================
        //  SHARED REAL PROP & GEOMETRY PRIMITIVES
        // ================================================================================

        static void AddRealTyre(SceneryMeshBuilder b, Vector3 center, Quaternion rot,
                                float outerR, float innerR, float width, int segs, int profSegs,
                                bool addTreadRibs)
        {
            // Real torus-profile tyre with flat tread crown, rounded shoulder, recessed bead sidewall & tread ribs.
            SetSurf(b, RealLook.RubberTile, tint: 0.45f, turn: false, shade: 0.22f);
            Color treadCol = new Color(0.14f, 0.14f, 0.15f);
            Color sideCol = new Color(0.18f, 0.18f, 0.19f);
            Color innerCol = new Color(0.10f, 0.10f, 0.11f);

            float midR = 0.5f * (outerR + innerR);
            float radR = 0.5f * (outerR - innerR);
            float halfW = width * 0.5f;

            var verts = new Vector3[segs * profSegs];
            var cols = new Color[segs * profSegs];

            for (int s = 0; s < segs; s++)
            {
                float a = (s / (float)segs) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);

                for (int p = 0; p < profSegs; p++)
                {
                    float phi = (p / (float)profSegs) * (Mathf.PI * 2f);
                    float cp = Mathf.Cos(phi);
                    float sp = Mathf.Sin(phi);
                    // Squarish real tyre cross-section (superellipse power 0.72 -> flatter tread & distinct shoulder).
                    float flatR = Mathf.Sign(cp) * Mathf.Pow(Mathf.Abs(cp), 0.72f);
                    float flatY = Mathf.Sign(sp) * Mathf.Pow(Mathf.Abs(sp), 0.72f);

                    float r = midR + flatR * radR;
                    float y = flatY * halfW;
                    verts[s * profSegs + p] = center + rot * new Vector3(ca * r, y, sa * r);

                    // Subtle dust on outer shoulder & tread grooves, darker inside bead cavity.
                    cols[s * profSegs + p] = cp > 0.35f ? treadCol : (cp < -0.35f ? innerCol : sideCol);
                }
            }

            var tris = new int[segs * profSegs * 6];
            int t = 0;
            for (int s = 0; s < segs; s++)
            {
                int sn = (s + 1) % segs;
                for (int p = 0; p < profSegs; p++)
                {
                    int pn = (p + 1) % profSegs;
                    int i00 = s * profSegs + p;
                    int i10 = sn * profSegs + p;
                    int i11 = sn * profSegs + pn;
                    int i01 = s * profSegs + pn;
                    tris[t++] = i00; tris[t++] = i01; tris[t++] = i11;
                    tris[t++] = i00; tris[t++] = i11; tris[t++] = i10;
                }
            }

            b.AddSmoothIndexed(verts, cols, tris);

            // Circumferential tread ribs around outer crown so tyres read with real tread relief.
            if (addTreadRibs)
            {
                Color ribCol = new Color(0.11f, 0.11f, 0.12f);
                int ribCount = segs;
                for (int i = 0; i < ribCount; i++)
                {
                    float a = (i / (float)ribCount) * (Mathf.PI * 2f);
                    Quaternion ribRot = rot * Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    Vector3 ribPos = center + rot * new Vector3(Mathf.Cos(a) * (outerR + 0.004f), 0f, Mathf.Sin(a) * (outerR + 0.004f));
                    AddOrientedBox(b, ribPos, ribRot, Vector3.zero, new Vector3(0.014f, width * 0.72f, 0.036f), Vector3.zero, ribCol);
                }
            }
        }

        static void AddJerryCan(SceneryMeshBuilder b, Vector3 basePos, float yawDeg, Color col)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            Color dark = Palette.Darker(col, 0.26f);

            SetSurf(b, RealLook.PaintedSteel, tint: 0.30f, turn: false, shade: 0.12f);
            AddOrientedBox(b, basePos, rot, new Vector3(0f, 0.22f, 0f), new Vector3(0.32f, 0.42f, 0.16f), Vector3.zero, col);
            // Embossed side panel X-bevel (classic stamped steel jerry can silhouette, no text)
            AddOrientedBox(b, basePos, rot, new Vector3(0f, 0.22f, -0.084f), new Vector3(0.24f, 0.28f, 0.012f), Vector3.zero, dark);
            AddOrientedBox(b, basePos, rot, new Vector3(0f, 0.22f,  0.084f), new Vector3(0.24f, 0.28f, 0.012f), Vector3.zero, dark);
            // Top handle bar & angled spout cap
            AddOrientedBox(b, basePos, rot, new Vector3(-0.04f, 0.455f, 0f), new Vector3(0.18f, 0.03f, 0.12f), Vector3.zero, col);
            AddOrientedBox(b, basePos, rot, new Vector3(-0.12f, 0.435f, 0f), new Vector3(0.03f, 0.05f, 0.12f), Vector3.zero, col);
            AddOrientedBox(b, basePos, rot, new Vector3( 0.04f, 0.435f, 0f), new Vector3(0.03f, 0.05f, 0.12f), Vector3.zero, col);
            SetSurf(b, RealLook.RustMetal, tint: 0.40f, turn: false, shade: 0.14f);
            AddOrientedBox(b, basePos, rot, new Vector3(0.11f, 0.45f, 0f), new Vector3(0.05f, 0.06f, 0.05f), new Vector3(0f, 0f, -22f), new Color(0.46f, 0.47f, 0.48f));
        }

        static void AddOilCan(SceneryMeshBuilder b, Vector3 basePos, float radius, float height, Color col)
        {
            SetSurf(b, RealLook.PaintedSteel, tint: 0.30f, turn: false, shade: 0.12f);
            AddCylinder(b, basePos + Vector3.up * (height * 0.5f), radius, height, Vector3.zero, 10, col);
            SetSurf(b, RealLook.RustMetal, tint: 0.35f, turn: false, shade: 0.10f);
            AddCylinder(b, basePos + Vector3.up * (height + 0.012f), radius * 0.28f, 0.032f, Vector3.zero, 6, new Color(0.56f, 0.56f, 0.58f));
        }

        static void AddLampCone(SceneryMeshBuilder b, Vector3 rimCenter, float topR, float botR, float height,
                                int segs, Color outerCol, Color innerCol)
        {
            float step = (Mathf.PI * 2f) / segs;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 b0 = rimCenter + new Vector3(c0 * botR, 0f, s0 * botR);
                Vector3 b1 = rimCenter + new Vector3(c1 * botR, 0f, s1 * botR);
                Vector3 t0 = rimCenter + new Vector3(c0 * topR, height, s0 * topR);
                Vector3 t1 = rimCenter + new Vector3(c1 * topR, height, s1 * topR);
                Vector3 midOut = new Vector3(Mathf.Cos(a0 + step * 0.5f), 0.45f, Mathf.Sin(a0 + step * 0.5f));

                AddQuadFacing(b, b0, t0, t1, b1, midOut, outerCol, outerCol, outerCol, outerCol);
                AddQuadFacing(b, b1, t1, t0, b0, -midOut, innerCol, innerCol, innerCol, innerCol);
            }
        }

        static void AddBulbOcta(SceneryMeshBuilder b, Vector3 center, float r, Color col)
        {
            Vector3 top = center + Vector3.up * (r * 1.15f);
            Vector3 bot = center - Vector3.up * (r * 1.15f);
            Vector3 px = center + Vector3.right * r;
            Vector3 nx = center - Vector3.right * r;
            Vector3 pz = center + Vector3.forward * r;
            Vector3 nz = center - Vector3.forward * r;

            AddTriFacing(b, top, pz, px, center, col);
            AddTriFacing(b, top, px, nz, center, col);
            AddTriFacing(b, top, nz, nx, center, col);
            AddTriFacing(b, top, nx, pz, center, col);
            AddTriFacing(b, bot, px, pz, center, col);
            AddTriFacing(b, bot, nz, px, center, col);
            AddTriFacing(b, bot, nx, nz, center, col);
            AddTriFacing(b, bot, pz, nx, center, col);
        }

        static void AddTaperedFrustum(SceneryMeshBuilder b, Vector3 basePos, float y0, float y1,
                                      float r0, float r1, int segs, Color colBot, Color colTop)
        {
            float step = (Mathf.PI * 2f) / segs;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                Vector3 p00 = basePos + new Vector3(c0 * r0, y0, s0 * r0);
                Vector3 p01 = basePos + new Vector3(c0 * r1, y1, s0 * r1);
                Vector3 p11 = basePos + new Vector3(c1 * r1, y1, s1 * r1);
                Vector3 p10 = basePos + new Vector3(c1 * r0, y0, s1 * r0);
                Vector3 outN = new Vector3(Mathf.Cos(a0 + step * 0.5f), 0.2f, Mathf.Sin(a0 + step * 0.5f));
                AddQuadFacing(b, p00, p01, p11, p10, outN, colBot, colTop, colTop, colBot);
            }
        }

        static void AddSubdividedFlatPatch(SceneryMeshBuilder b, float x0, float x1, float z0, float z1,
                                           float y, int cols, int rows, Color colA, Color colB)
        {
            float dx = (x1 - x0) / cols;
            float dz = (z1 - z0) / rows;
            for (int r = 0; r < rows; r++)
            {
                float pz0 = z0 + r * dz;
                float pz1 = pz0 + dz;
                for (int c = 0; c < cols; c++)
                {
                    float px0 = x0 + c * dx;
                    float px1 = px0 + dx;
                    Color c00 = Color.Lerp(colA, colB, SceneryNoise.Hash(c, r, 13));
                    Color c01 = Color.Lerp(colA, colB, SceneryNoise.Hash(c, r + 1, 13));
                    Color c11 = Color.Lerp(colA, colB, SceneryNoise.Hash(c + 1, r + 1, 13));
                    Color c10 = Color.Lerp(colA, colB, SceneryNoise.Hash(c + 1, r, 13));
                    AddQuadUp(b,
                        new Vector3(px0, y, pz0), new Vector3(px0, y, pz1),
                        new Vector3(px1, y, pz1), new Vector3(px1, y, pz0),
                        c00, c01, c11, c10);
                }
            }
        }

        static void AddFlatDisc(SceneryMeshBuilder b, Vector3 center, float radius, int segs,
                                Color centerCol, Color edgeCol)
        {
            float step = (Mathf.PI * 2f) / segs;
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                if (Vector3.Cross(p1 - center, p0 - center).y >= 0f)
                    b.AddFlatTriangle(center, p1, p0, centerCol, edgeCol, edgeCol);
                else
                    b.AddFlatTriangle(center, p0, p1, centerCol, edgeCol, edgeCol);
            }
        }

        static void AddFloorStrip(SceneryMeshBuilder b, Vector3 center, float w, float l, Color col)
        {
            float hw = w * 0.5f, hl = l * 0.5f;
            AddQuadUp(b,
                new Vector3(center.x - hw, center.y, center.z - hl),
                new Vector3(center.x - hw, center.y, center.z + hl),
                new Vector3(center.x + hw, center.y, center.z + hl),
                new Vector3(center.x + hw, center.y, center.z - hl),
                col, col, col, col);
        }

        static void AddBeamBetween(SceneryMeshBuilder b, Vector3 a, Vector3 c, float w, float h, Color col)
        {
            Vector3 d = c - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            Vector3 mid = (a + c) * 0.5f;
            Vector3 fwd = d / len;
            Vector3 upHint = Mathf.Abs(fwd.y) > 0.92f ? Vector3.forward : Vector3.up;
            Quaternion rot = Quaternion.LookRotation(fwd, upHint);
            AddOrientedBox(b, mid, rot, Vector3.zero, new Vector3(w, h, len), Vector3.zero, col);
        }

        static void AddBox(SceneryMeshBuilder b, Vector3 center, Vector3 size, Vector3 euler, Color col)
        {
            Quaternion rot = euler.sqrMagnitude > 1e-6f ? Quaternion.Euler(euler) : Quaternion.identity;
            AddOrientedBox(b, center, rot, Vector3.zero, size, Vector3.zero, col);
        }

        static void AddOrientedBox(SceneryMeshBuilder b, Vector3 parentOrigin, Quaternion parentRot,
                                   Vector3 localCenter, Vector3 size, Vector3 localEuler, Color col)
        {
            Quaternion rot = localEuler.sqrMagnitude > 1e-6f ? parentRot * Quaternion.Euler(localEuler) : parentRot;
            Vector3 center = parentOrigin + parentRot * localCenter;
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;

            Vector3 p000 = center + rot * new Vector3(-hx, -hy, -hz);
            Vector3 p100 = center + rot * new Vector3( hx, -hy, -hz);
            Vector3 p101 = center + rot * new Vector3( hx, -hy,  hz);
            Vector3 p001 = center + rot * new Vector3(-hx, -hy,  hz);
            Vector3 p010 = center + rot * new Vector3(-hx,  hy, -hz);
            Vector3 p110 = center + rot * new Vector3( hx,  hy, -hz);
            Vector3 p111 = center + rot * new Vector3( hx,  hy,  hz);
            Vector3 p011 = center + rot * new Vector3(-hx,  hy,  hz);

            AddQuadFacing(b, p010, p011, p111, p110, rot * Vector3.up, col, col, col, col);
            AddQuadFacing(b, p001, p000, p100, p101, rot * Vector3.down, col, col, col, col);
            AddQuadFacing(b, p000, p010, p110, p100, rot * Vector3.back, col, col, col, col);
            AddQuadFacing(b, p101, p111, p011, p001, rot * Vector3.forward, col, col, col, col);
            AddQuadFacing(b, p100, p110, p111, p101, rot * Vector3.right, col, col, col, col);
            AddQuadFacing(b, p001, p011, p010, p000, rot * Vector3.left, col, col, col, col);
        }

        static void AddCylinder(SceneryMeshBuilder b, Vector3 center, float radius, float height,
                                Vector3 euler, int segs, Color col)
        {
            int sCount = Mathf.Max(6, segs);
            Quaternion rot = euler.sqrMagnitude > 1e-6f ? Quaternion.Euler(euler) : Quaternion.identity;
            float hh = height * 0.5f;
            float step = (Mathf.PI * 2f) / sCount;

            Vector3 topCenter = center + rot * new Vector3(0f, hh, 0f);
            Vector3 botCenter = center + rot * new Vector3(0f, -hh, 0f);
            Vector3 topN = rot * Vector3.up;
            Vector3 botN = rot * Vector3.down;

            for (int i = 0; i < sCount; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 b0 = center + rot * new Vector3(c0 * radius, -hh, s0 * radius);
                Vector3 b1 = center + rot * new Vector3(c1 * radius, -hh, s1 * radius);
                Vector3 t0 = center + rot * new Vector3(c0 * radius,  hh, s0 * radius);
                Vector3 t1 = center + rot * new Vector3(c1 * radius,  hh, s1 * radius);

                Vector3 sideN = rot * new Vector3(Mathf.Cos(a0 + step * 0.5f), 0f, Mathf.Sin(a0 + step * 0.5f));
                AddQuadFacing(b, b0, t0, t1, b1, sideN, col, col, col, col);
                AddTriFacingDir(b, topCenter, t0, t1, topN, col);
                AddTriFacingDir(b, botCenter, b1, b0, botN, col);
            }
        }

        static void AddQuadUp(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                              Color c0, Color c1, Color c2, Color c3)
        {
            AddQuadFacing(b, p0, p1, p2, p3, Vector3.up, c0, c1, c2, c3);
        }

        static void AddQuadFacing(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                                  Vector3 wantNormal, Color c0, Color c1, Color c2, Color c3)
        {
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), wantNormal) >= 0f)
                b.AddFlatQuad(p0, p1, p2, p3, c0, c1, c2, c3);
            else
                b.AddFlatQuad(p0, p3, p2, p1, c0, c3, c2, c1);
        }

        static void AddTriFacing(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 interiorPoint, Color col)
        {
            Vector3 triCenter = (p0 + p1 + p2) * 0.3333333f;
            AddTriFacingDir(b, p0, p1, p2, triCenter - interiorPoint, col);
        }

        static void AddTriFacingDir(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 wantDir, Color col)
        {
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), wantDir) >= 0f)
                b.AddFlatTriangle(p0, p1, p2, col, col, col);
            else
                b.AddFlatTriangle(p0, p2, p1, col, col, col);
        }

        static void SetSurf(SceneryMeshBuilder b, int surface, float tint, bool turn, float shade)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        static void SetSceneryShadows(GameObject go, bool castShadows, bool receiveShadows)
        {
            if (go == null) return;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = receiveShadows;
            }
        }

        static Color ToneRealPaint(Color c)
        {
            float luma = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            return new Color(
                Mathf.Clamp01(Mathf.Lerp(luma, c.r, 0.82f) * 0.86f),
                Mathf.Clamp01(Mathf.Lerp(luma, c.g, 0.82f) * 0.86f),
                Mathf.Clamp01(Mathf.Lerp(luma, c.b, 0.82f) * 0.86f),
                1f);
        }

        static Color ScaleColor(Color c, float mul)
        {
            return new Color(
                Mathf.Clamp01(c.r * mul),
                Mathf.Clamp01(c.g * mul),
                Mathf.Clamp01(c.b * mul),
                1f);
        }
    }
}
