using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Scatters the props that give each track its personality. Purely cosmetic — nothing here
    /// affects the race, so it is safe to tweak freely.
    /// </summary>
    public static class TrackDecorator
    {
        /// <summary>
        /// True when a point is at least <paramref name="margin"/> away (in XZ) from every sampled
        /// centre-line point. Lateral offsets bigger than the local corner radius fold decorations
        /// onto the asphalt — on tight corners, fence rails literally crossed the road — so every
        /// placement checks against the whole loop, not just its own waypoint.
        /// </summary>
        internal static bool ClearOfRoad(List<Vector3> centers, Vector3 p, float margin)
        {
            float m2 = margin * margin;
            for (int i = 0; i < centers.Count; i++)
            {
                float dx = p.x - centers[i].x;
                float dz = p.z - centers[i].z;
                if (dx * dx + dz * dz < m2) return false;
            }
            return true;
        }

        public static void Decorate(BuiltTrack track, List<Vector3> centers, List<Vector3> rights)
        {
            var def = track.Definition;
            var root = Build.Empty("Scenery", track.Root).transform;

            // Deterministic scatter so a track looks the same every time it is generated.
            Random.State previous = Random.state;
            Random.InitState(def.Name.GetHashCode());

            BuildSky(track, def);

            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            bool bakeReal = LookSettings.Current != LookTier.Classic
                         && RealLook.Active
                         && RealLook.WorldReady(def);
            if (bakeReal)
                SceneryMeshBuilder.BakeSurfaces = true;

            try
            {
                CourseLandmarks.Place(track,root,centers,rights);
                if (def.Vehicle == VehicleType.Plane)
                {
                    // Sky races get clouds, not ground scenery — trees under a plane read as a mistake.
                    SkyClouds(root, def, centers, rights);
                }
                else if (def.Vehicle.IsWater())
                {
                    // Boat races get open water: buoys, foam and little islands, not candy land.
                    WaterScatter(root, def, centers, rights);
                }
                else
                {
                    switch (def.Theme)
                    {
                        case TrackTheme.CandyCanyon: CandyCanyon(root, def, centers, rights); break;
                        case TrackTheme.RobotFactory: RobotFactory(root, def, centers, rights); break;
                        case TrackTheme.SunnyMeadow: SunnyMeadow(root, def, centers, rights); break;
                        default: EnvironmentDecorator.Decorate(root, def, centers, rights); break;
                    }
                }
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
                Random.state = previous;
            }
        }

        static void BuildSky(BuiltTrack track, TrackDefinition def)
        {
            // A tinted ambient + a huge inverted-looking backdrop disc keeps the horizon colourful
            // without needing a skybox asset.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Lighter(def.Sky, 0.25f);
            RenderSettings.ambientEquatorColor = def.Sky;
            RenderSettings.ambientGroundColor = Palette.Darker(def.Ground, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = def.Sky;
            RenderSettings.fogStartDistance = 170f;
            RenderSettings.fogEndDistance = 480f;
        }

        // ---------------------------------------------------------------------------------
        static void WaterScatter(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (LookSettings.Current != LookTier.Classic)
            {
                WaterSkyDecorator.DecorateWaterLevel(root, def, centers, rights);
                return;
            }

            float half = def.Width * 0.5f;
            int n = centers.Count;
            float roadMargin = half + 1.2f;

            var buoyRed = MatFactory.Solid(new Color(0.95f, 0.30f, 0.25f), 0.5f);
            var buoyWhite = MatFactory.Solid(Color.white, 0.5f);
            var foam = MatFactory.Solid(new Color(0.92f, 0.97f, 1f), 0.3f);
            var sand = MatFactory.Solid(new Color(0.93f, 0.84f, 0.55f), 0.2f);

            // Striped buoys marking the channel.
            for (int i = 0; i < n; i += 5)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = centers[i] + rights[i] * (side * (half + 2.6f));
                    if (!ClearOfRoad(centers, p, roadMargin)) continue;

                    var buoy = Build.Empty("Buoy", root, p);
                    Build.Part("Base", PrimitiveType.Cylinder, buoy.transform, new Vector3(0f, 0.35f, 0f),
                        new Vector3(0.9f, 0.35f, 0.9f), buoyRed, Vector3.zero, true);
                    Build.Part("Band", PrimitiveType.Cylinder, buoy.transform, new Vector3(0f, 0.75f, 0f),
                        new Vector3(0.7f, 0.18f, 0.7f), buoyWhite);
                    Build.Part("Top", PrimitiveType.Sphere, buoy.transform, new Vector3(0f, 1.1f, 0f),
                        new Vector3(0.5f, 0.5f, 0.5f), MatFactory.Glow(def.DecorB, 1.6f));
                }
            }

            // Foam patches drifting on the open water.
            for (int i = 0; i < n; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Random.value > 0.4f) continue;
                    Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(5f, 22f)));
                    if (!ClearOfRoad(centers, p, roadMargin)) continue;
                    Build.Part("Foam", PrimitiveType.Cylinder, root, p + Vector3.up * 0.02f,
                        new Vector3(Random.Range(1.2f, 3f), 0.02f, Random.Range(0.9f, 2f)), foam);
                }
            }

            // Little islands with a themed prop on top.
            for (int i = 4; i < n; i += 15)
            {
                float side = Random.value > 0.5f ? 1f : -1f;
                Vector3 p = centers[i] + rights[i] * (side * Random.Range(18f, 38f));
                if (!ClearOfRoad(centers, p, roadMargin + 6f)) continue;

                float s = Random.Range(4f, 8f);
                var island = Build.Empty("Island", root, p);
                Build.Part("Sand", PrimitiveType.Sphere, island.transform, new Vector3(0f, -s * 0.28f, 0f),
                    new Vector3(s, s * 0.5f, s * 0.85f), sand, Vector3.zero, true);
                Build.Part("Prop", PrimitiveType.Sphere, island.transform, new Vector3(0f, s * 0.24f, 0f),
                    new Vector3(s * 0.35f, s * 0.35f, s * 0.35f),
                    MatFactory.Solid(Random.value > 0.5f ? def.DecorA : def.DecorB, 0.5f));
            }
        }

        // ---------------------------------------------------------------------------------
        static void SkyClouds(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (LookSettings.Current != LookTier.Classic)
            {
                WaterSkyDecorator.DecorateSkyLevel(root, def, centers, rights);
                return;
            }

            float half = def.Width * 0.5f;
            int n = centers.Count;
            var cloudMat = MatFactory.Solid(new Color(0.97f, 0.98f, 1f), 0.05f);

            // Puffy clusters floating near the course at varied heights.
            for (int i = 0; i < n; i += 4)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Random.value > 0.65f) continue;
                    float dist = half + Random.Range(6f, 30f);
                    float height = Random.Range(1.5f, 10f);
                    Vector3 p = centers[i] + rights[i] * (side * dist) + Vector3.up * height;
                    if (height < 7f && !ClearOfRoad(centers, p, half + 2f)) continue;

                    float s = Random.Range(2.5f, 5.5f);
                    var cluster = Build.Empty("Cloud", root, p);
                    Build.Part("Puff1", PrimitiveType.Sphere, cluster.transform, Vector3.zero,
                        new Vector3(s, s * 0.55f, s * 0.8f), cloudMat);
                    Build.Part("Puff2", PrimitiveType.Sphere, cluster.transform,
                        new Vector3(s * 0.45f, s * 0.1f, 0.2f), new Vector3(s * 0.7f, s * 0.4f, s * 0.6f), cloudMat);
                    Build.Part("Puff3", PrimitiveType.Sphere, cluster.transform,
                        new Vector3(-s * 0.4f, s * 0.05f, -0.15f), new Vector3(s * 0.6f, s * 0.38f, s * 0.55f), cloudMat);
                }
            }

            // Big distant clouds for depth.
            for (int i = 0; i < n; i += 14)
            {
                float side = Random.value > 0.5f ? 1f : -1f;
                Vector3 p = centers[i] + rights[i] * (side * Random.Range(45f, 75f))
                          + Vector3.up * Random.Range(-6f, 14f);
                float s = Random.Range(8f, 15f);
                Build.Part("BigCloud", PrimitiveType.Sphere, root, p,
                    new Vector3(s, s * 0.45f, s * 0.8f), cloudMat);
            }
        }

        // ---------------------------------------------------------------------------------
        static void SunnyMeadow(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (LookSettings.Current != LookTier.Classic)
            {
                GreenWorldDecorator.DecorateSunnyMeadow(root, def, centers, rights);
                return;
            }

            float half = def.Width * 0.5f;
            int n = centers.Count;

            var fenceMat = MatFactory.Solid(new Color(0.80f, 0.60f, 0.36f), 0.15f);
            var leafMat = MatFactory.Solid(new Color(0.30f, 0.72f, 0.32f), 0.12f);
            var trunkMat = MatFactory.Solid(new Color(0.48f, 0.32f, 0.18f), 0.1f);

            float roadMargin = half + 1.2f;
            for (int i = 0; i < n; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = centers[i] + rights[i] * (side * (half + 2.6f));
                    if (!ClearOfRoad(centers, p, roadMargin)) continue;

                    Build.Part("FencePost", PrimitiveType.Cube, root, p + Vector3.up * 0.7f,
                        new Vector3(0.22f, 1.4f, 0.22f), fenceMat, Vector3.zero, true);
                    if (i % 6 == 0)
                    {
                        int j = Mathf.Min(i + 3, n - 1);
                        Vector3 q = centers[j] + rights[j] * (side * (half + 2.6f));
                        Vector3 mid = (p + q) * 0.5f;
                        // Straight rails become chords on corners — never route one over the road.
                        if (!ClearOfRoad(centers, q, roadMargin) || !ClearOfRoad(centers, mid, roadMargin))
                            continue;

                        var rail = Build.Part("FenceRail", PrimitiveType.Cube, root, mid + Vector3.up * 1.0f,
                            new Vector3(0.14f, 0.20f, Vector3.Distance(p, q)), fenceMat, Vector3.zero, true);
                        rail.transform.rotation = Quaternion.LookRotation((q - p).normalized, Vector3.up);
                    }
                }
            }

            for (int i = 0; i < n; i += 5)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Random.value > 0.55f) continue;
                    float dist = half + Random.Range(6f, 22f);
                    Vector3 p = centers[i] + rights[i] * (side * dist);
                    if (!ClearOfRoad(centers, p, roadMargin + 1.5f)) continue;
                    float h = Random.Range(2.4f, 4.6f);
                    Build.Part("Trunk", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.35f),
                        new Vector3(0.45f, h * 0.35f, 0.45f), trunkMat, Vector3.zero, true);
                    Build.Part("Leaves", PrimitiveType.Sphere, root, p + Vector3.up * (h * 0.85f),
                        new Vector3(h * 0.95f, h * 0.8f, h * 0.95f), leafMat);
                }
            }

            // Flowers hugging the verge.
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Random.value > 0.4f) continue;
                    Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(2.0f, 5.5f)));
                    if (!ClearOfRoad(centers, p, roadMargin)) continue;
                    Color c = Random.value > 0.5f ? def.DecorA : def.DecorB;
                    Build.Part("Flower", PrimitiveType.Sphere, root, p + Vector3.up * 0.35f,
                        new Vector3(0.36f, 0.36f, 0.36f), MatFactory.Solid(c, 0.4f));
                }
            }
        }

        // ---------------------------------------------------------------------------------
        static void CandyCanyon(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (LookSettings.Current != LookTier.Classic)
            {
                CandyFactoryDecorator.DecorateCandyCanyon(root, def, centers, rights);
                return;
            }

            float half = def.Width * 0.5f;
            int n = centers.Count;

            var pink = MatFactory.Solid(new Color(1f, 0.42f, 0.62f), 0.55f);
            var white = MatFactory.Solid(Color.white, 0.55f);
            var choc = MatFactory.Solid(new Color(0.36f, 0.20f, 0.12f), 0.25f);

            float roadMargin = half + 1.2f;
            for (int i = 0; i < n; i += 6)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = centers[i] + rights[i] * (side * (half + 3.2f));
                    if (!ClearOfRoad(centers, p, roadMargin)) continue;

                    // Candy cane: striped stack of short cylinders.
                    var cane = Build.Empty("CandyCane", root, p);
                    var caneCol = cane.AddComponent<CapsuleCollider>();
                    caneCol.center = new Vector3(0f, 1.9f, 0f);
                    caneCol.height = 3.8f;
                    caneCol.radius = 0.25f;
                    for (int s = 0; s < 6; s++)
                    {
                        Build.Part("Stripe", PrimitiveType.Cylinder, cane.transform,
                            new Vector3(0f, 0.35f + s * 0.6f, 0f), new Vector3(0.42f, 0.30f, 0.42f),
                            (s % 2 == 0) ? pink : white);
                    }
                    Build.Part("Hook", PrimitiveType.Sphere, cane.transform,
                        new Vector3(0f, 4.0f, 0f), new Vector3(0.75f, 0.75f, 0.75f), pink);
                }
            }

            for (int i = 3; i < n; i += 7)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Random.value > 0.6f) continue;
                    float dist = half + Random.Range(7f, 20f);
                    Vector3 p = centers[i] + rights[i] * (side * dist);
                    if (!ClearOfRoad(centers, p, roadMargin + 2f)) continue;
                    float s = Random.Range(2.2f, 5f);
                    Build.Part("ChocolateRock", PrimitiveType.Sphere, root, p + Vector3.up * (s * 0.35f),
                        new Vector3(s, s * 0.7f, s * 0.9f), choc, Vector3.zero, true);
                    Build.Part("GumDrop", PrimitiveType.Sphere, root,
                        p + rights[i] * (side * 3.5f) + Vector3.up * 0.9f,
                        new Vector3(1.8f, 1.5f, 1.8f),
                        MatFactory.Solid(Random.value > 0.5f ? def.DecorA : def.DecorB, 0.7f), Vector3.zero, true);
                }
            }

            // Giant lollipops as landmark props.
            for (int i = 0; i < n; i += 18)
            {
                Vector3 p = centers[i] + rights[i] * (half + 12f);
                if (!ClearOfRoad(centers, p, roadMargin + 2f)) continue;
                Build.Part("Stick", PrimitiveType.Cylinder, root, p + Vector3.up * 3.2f,
                    new Vector3(0.35f, 3.2f, 0.35f), white, Vector3.zero, true);
                Build.Part("Pop", PrimitiveType.Cylinder, root, p + Vector3.up * 7.2f,
                    new Vector3(4.4f, 0.35f, 4.4f), MatFactory.Glow(def.DecorA, 0.8f), new Vector3(90f, 0f, 0f));
            }
        }

        // ---------------------------------------------------------------------------------
        static void RobotFactory(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (LookSettings.Current != LookTier.Classic)
            {
                CandyFactoryDecorator.DecorateRobotFactory(root, def, centers, rights);
                return;
            }

            float half = def.Width * 0.5f;
            int n = centers.Count;

            var metal = MatFactory.Solid(new Color(0.55f, 0.58f, 0.64f), 0.7f, 0.6f);
            var dark = MatFactory.Solid(new Color(0.20f, 0.22f, 0.27f), 0.4f, 0.3f);
            var warn = MatFactory.Glow(def.DecorB, 2.2f);
            var neon = MatFactory.Glow(def.DecorA, 2.6f);

            float roadMargin = half + 1.2f;
            for (int i = 0; i < n; i += 4)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = centers[i] + rights[i] * (side * (half + 2.4f));
                    if (!ClearOfRoad(centers, p, roadMargin)) continue;
                    Build.Part("Bollard", PrimitiveType.Cylinder, root, p + Vector3.up * 0.55f,
                        new Vector3(0.35f, 0.55f, 0.35f), dark, Vector3.zero, true);
                    if (i % 8 == 0)
                        Build.Part("Beacon", PrimitiveType.Sphere, root, p + Vector3.up * 1.35f,
                            new Vector3(0.5f, 0.5f, 0.5f), warn);
                }
            }

            for (int i = 2; i < n; i += 9)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float dist = half + Random.Range(8f, 22f);
                    Vector3 p = centers[i] + rights[i] * (side * dist);
                    if (!ClearOfRoad(centers, p, roadMargin + 3f)) continue;

                    // Machine block with a glowing readout and a pipe on top.
                    float w = Random.Range(3f, 6f);
                    float h = Random.Range(3f, 8f);
                    Build.Part("Machine", PrimitiveType.Cube, root, p + Vector3.up * (h * 0.5f),
                        new Vector3(w, h, w), metal, Vector3.zero, true);
                    Build.Part("Readout", PrimitiveType.Cube, root,
                        p + Vector3.up * (h * 0.7f) - rights[i] * (side * (w * 0.52f)),
                        new Vector3(0.15f, h * 0.25f, w * 0.6f), neon);
                    Build.Part("Pipe", PrimitiveType.Cylinder, root, p + Vector3.up * (h + 1.2f),
                        new Vector3(0.8f, 1.2f, 0.8f), dark);
                }
            }

            // Overhead gantries every so often for a factory ceiling feel.
            for (int i = 0; i < n; i += 22)
            {
                Vector3 c = centers[i];
                Vector3 r = rights[i];
                Build.Part("GantryBeam", PrimitiveType.Cube, root, c + Vector3.up * 8.5f,
                    new Vector3(def.Width + 10f, 0.6f, 1.2f), metal,
                    Quaternion.LookRotation(Vector3.Cross(r, Vector3.up), Vector3.up).eulerAngles);
                Build.Part("GantryLight", PrimitiveType.Cube, root, c + Vector3.up * 8.0f,
                    new Vector3(def.Width + 4f, 0.25f, 0.5f), warn,
                    Quaternion.LookRotation(Vector3.Cross(r, Vector3.up), Vector3.up).eulerAngles);
            }
        }
    }
}
