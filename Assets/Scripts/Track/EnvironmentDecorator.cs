using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Scenery for the Phase 8 environments. Every prop is scattered through <see cref="Scatter"/>,
    /// which enforces the same "never place anything over the road" rule the original decorator
    /// learned the hard way — a fence rail cutting a corner reads as an invisible wall.
    /// </summary>
    public static class EnvironmentDecorator
    {
        public static void Decorate(Transform root, TrackDefinition def,
                                    List<Vector3> centers, List<Vector3> rights)
        {
            switch (def.Theme)
            {
                case TrackTheme.Volcano: Volcano(root, def, centers, rights); break;
                case TrackTheme.Dunes: Dunes(root, def, centers, rights); break;
                case TrackTheme.Forest: Forest(root, def, centers, rights); break;
                case TrackTheme.Glacier: Glacier(root, def, centers, rights); break;
                case TrackTheme.Beach: Beach(root, def, centers, rights); break;
                case TrackTheme.Swamp: Swamp(root, def, centers, rights); break;
                case TrackTheme.NeonCity: NeonCity(root, def, centers, rights); break;
                case TrackTheme.Mine: Mine(root, def, centers, rights); break;
                case TrackTheme.Farm: Farm(root, def, centers, rights); break;
                case TrackTheme.Mesa: Mesa(root, def, centers, rights); break;
            }
        }

        /// <summary>
        /// Walks the course and offers each side a placement slot. <paramref name="place"/> gets a
        /// spot that is guaranteed clear of the whole centre line.
        /// </summary>
        static void Scatter(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights,
                            int step, float chance, float near, float far,
                            System.Action<Vector3, float> place)
        {
            float half = def.Width * 0.5f;
            float margin = half + 2.0f;
            int n = centers.Count;

            for (int i = 0; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Random.value > chance) continue;
                    float dist = half + Random.Range(near, far);
                    Vector3 p = centers[i] + rights[i] * (side * dist);
                    if (!TrackDecorator.ClearOfRoad(centers, p, margin)) continue;
                    place(p, side);
                }
            }
        }

        // =============================================================================
        static void Volcano(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var rock = MatFactory.Solid(new Color(0.16f, 0.14f, 0.16f), 0.15f);
            var rockLit = MatFactory.Solid(new Color(0.26f, 0.20f, 0.20f), 0.2f);
            var lava = MatFactory.Glow(new Color(1f, 0.42f, 0.08f), 3.2f);
            var ember = MatFactory.Glow(new Color(1f, 0.68f, 0.16f), 2.4f);

            // Obsidian spikes and cinder cones.
            Scatter(root, def, centers, rights, 5, 0.6f, 5f, 22f, (p, side) =>
            {
                float h = Random.Range(3f, 7.5f);
                Build.Part("Trunk", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(Random.Range(1.4f, 2.6f), h * 0.5f, Random.Range(1.4f, 2.6f)), rock,
                    new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(-7f, 7f)), true);
                Build.Part("Cap", PrimitiveType.Sphere, root, p + Vector3.up * (h + 0.2f),
                    new Vector3(1.2f, 0.8f, 1.2f), rockLit);
            });

            // Glowing lava pools well off the racing line.
            Scatter(root, def, centers, rights, 9, 0.55f, 14f, 38f, (p, side) =>
            {
                float r = Random.Range(4f, 9f);
                Build.Part("LavaPool", PrimitiveType.Cylinder, root, p + Vector3.up * 0.06f,
                    new Vector3(r, 0.06f, r * 0.8f), lava);
                Build.Part("PoolRim", PrimitiveType.Cylinder, root, p + Vector3.up * 0.03f,
                    new Vector3(r * 1.25f, 0.05f, r), rock);
            });

            // Ember rocks close to the verge.
            Scatter(root, def, centers, rights, 4, 0.4f, 2.5f, 6f, (p, side) =>
            {
                Build.Part("Stick", PrimitiveType.Sphere, root, p + Vector3.up * 0.5f,
                    new Vector3(1.0f, 0.8f, 1.0f), Random.value > 0.7f ? ember : rock,
                    Vector3.zero, true);
            });
        }

        // =============================================================================
        static void Dunes(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var sand = MatFactory.Solid(new Color(0.92f, 0.80f, 0.52f), 0.08f);
            var sandDark = MatFactory.Solid(new Color(0.78f, 0.63f, 0.38f), 0.08f);
            var cactus = MatFactory.Solid(new Color(0.28f, 0.62f, 0.34f), 0.15f);
            var stone = MatFactory.Solid(new Color(0.76f, 0.48f, 0.32f), 0.12f);

            // Rolling dunes: big squashed spheres, no collider — you can ride up them.
            Scatter(root, def, centers, rights, 6, 0.75f, 9f, 40f, (p, side) =>
            {
                float w = Random.Range(10f, 24f);
                Build.Part("Dune", PrimitiveType.Sphere, root, p + Vector3.up * (-w * 0.18f),
                    new Vector3(w, w * 0.42f, w * 0.75f), Random.value > 0.5f ? sand : sandDark,
                    new Vector3(0f, Random.Range(0f, 180f), 0f));
            });

            // Saguaro cacti with arms.
            Scatter(root, def, centers, rights, 7, 0.5f, 4f, 16f, (p, side) =>
            {
                float h = Random.Range(3f, 5.5f);
                Build.Part("Trunk", PrimitiveType.Capsule, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(0.9f, h * 0.5f, 0.9f), cactus, Vector3.zero, true);
                Build.Part("Arm", PrimitiveType.Capsule, root,
                    p + Vector3.up * (h * 0.7f) + Vector3.right * 0.9f,
                    new Vector3(0.5f, 0.8f, 0.5f), cactus, new Vector3(0f, 0f, 55f));
            });

            // Wind-carved rock stacks.
            Scatter(root, def, centers, rights, 11, 0.45f, 16f, 44f, (p, side) =>
            {
                float h = Random.Range(4f, 11f);
                Build.Part("ChocolateRock", PrimitiveType.Cube, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(Random.Range(4f, 9f), h, Random.Range(4f, 9f)), stone,
                    new Vector3(0f, Random.Range(0f, 90f), 0f), true);
            });
        }

        // =============================================================================
        static void Forest(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var trunk = MatFactory.Solid(new Color(0.36f, 0.24f, 0.15f), 0.1f);
            var pine = MatFactory.Solid(new Color(0.12f, 0.42f, 0.22f), 0.1f);
            var pineLight = MatFactory.Solid(new Color(0.20f, 0.56f, 0.28f), 0.1f);
            var moss = MatFactory.Solid(new Color(0.32f, 0.50f, 0.26f), 0.12f);
            var fern = MatFactory.Solid(new Color(0.38f, 0.70f, 0.34f), 0.15f);

            // Tall stacked pines — three shrinking spheres on a trunk.
            Scatter(root, def, centers, rights, 3, 0.8f, 3.5f, 32f, (p, side) =>
            {
                float h = Random.Range(6f, 12f);
                Build.Part("Trunk", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.28f),
                    new Vector3(0.7f, h * 0.28f, 0.7f), trunk, Vector3.zero, true);
                var leaf = Random.value > 0.5f ? pine : pineLight;
                Build.Part("Tier1", PrimitiveType.Sphere, root, p + Vector3.up * (h * 0.60f),
                    new Vector3(h * 0.52f, h * 0.34f, h * 0.52f), leaf);
                Build.Part("Tier2", PrimitiveType.Sphere, root, p + Vector3.up * (h * 0.82f),
                    new Vector3(h * 0.38f, h * 0.28f, h * 0.38f), leaf);
                Build.Part("Tier3", PrimitiveType.Sphere, root, p + Vector3.up * (h * 1.00f),
                    new Vector3(h * 0.22f, h * 0.22f, h * 0.22f), leaf);
            });

            // Mossy boulders and fallen logs at the verge.
            Scatter(root, def, centers, rights, 6, 0.45f, 2.5f, 9f, (p, side) =>
            {
                if (Random.value > 0.5f)
                {
                    Build.Part("Stick", PrimitiveType.Sphere, root, p + Vector3.up * 0.6f,
                        new Vector3(2.0f, 1.3f, 1.8f), moss, Vector3.zero, true);
                }
                else
                {
                    var log = Build.Part("FloatingLog", PrimitiveType.Cylinder, root, p + Vector3.up * 0.5f,
                        new Vector3(0.7f, 2.2f, 0.7f), trunk, new Vector3(90f, Random.Range(0f, 180f), 0f), true);
                    log.name = "Trunk";
                }
            });

            // Ferns hugging the edge.
            Scatter(root, def, centers, rights, 2, 0.4f, 1.5f, 4.5f, (p, side) =>
            {
                Build.Part("Fern", PrimitiveType.Sphere, root, p + Vector3.up * 0.30f,
                    new Vector3(1.1f, 0.5f, 1.1f), fern);
            });
        }

        // =============================================================================
        static void Glacier(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var ice = MatFactory.Glass(new Color(0.72f, 0.90f, 1.00f), 0.55f);
            var iceSolid = MatFactory.Solid(new Color(0.80f, 0.92f, 1.00f), 0.65f);
            var snow = MatFactory.Solid(new Color(0.97f, 0.98f, 1.00f), 0.15f);
            var pine = MatFactory.Solid(new Color(0.16f, 0.40f, 0.30f), 0.1f);

            // Icebergs and pressure ridges.
            Scatter(root, def, centers, rights, 5, 0.65f, 5f, 30f, (p, side) =>
            {
                float h = Random.Range(4f, 10f);
                Build.Part("ChocolateRock", PrimitiveType.Cube, root, p + Vector3.up * (h * 0.4f),
                    new Vector3(Random.Range(3f, 7f), h, Random.Range(3f, 7f)), iceSolid,
                    new Vector3(Random.Range(-12f, 12f), Random.Range(0f, 90f), Random.Range(-12f, 12f)), true);
            });

            // Icicle spikes catching the light.
            Scatter(root, def, centers, rights, 4, 0.5f, 2.5f, 10f, (p, side) =>
            {
                float h = Random.Range(1.6f, 4f);
                Build.Part("Stick", PrimitiveType.Capsule, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(0.5f, h * 0.5f, 0.5f), ice, Vector3.zero, true);
            });

            // Snow-loaded firs and drifts.
            Scatter(root, def, centers, rights, 7, 0.55f, 8f, 34f, (p, side) =>
            {
                float h = Random.Range(5f, 9f);
                Build.Part("Trunk", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.25f),
                    new Vector3(0.6f, h * 0.25f, 0.6f),
                    MatFactory.Solid(new Color(0.30f, 0.22f, 0.16f), 0.1f), Vector3.zero, true);
                Build.Part("Tier1", PrimitiveType.Sphere, root, p + Vector3.up * (h * 0.60f),
                    new Vector3(h * 0.46f, h * 0.32f, h * 0.46f), pine);
                Build.Part("Snowcap", PrimitiveType.Sphere, root, p + Vector3.up * (h * 0.86f),
                    new Vector3(h * 0.30f, h * 0.24f, h * 0.30f), snow);
            });
        }

        // =============================================================================
        static void Beach(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var trunk = MatFactory.Solid(new Color(0.62f, 0.46f, 0.28f), 0.12f);
            var frond = MatFactory.Solid(new Color(0.24f, 0.68f, 0.36f), 0.12f);
            var sand = MatFactory.Solid(new Color(0.95f, 0.87f, 0.65f), 0.08f);
            var surf = MatFactory.Solid(new Color(0.30f, 0.72f, 0.95f), 0.55f);
            var foam = MatFactory.Solid(new Color(0.96f, 0.99f, 1.00f), 0.3f);

            // Palms: a leaning trunk with a crown of fronds.
            Scatter(root, def, centers, rights, 5, 0.6f, 4f, 20f, (p, side) =>
            {
                float h = Random.Range(5f, 8.5f);
                float lean = Random.Range(-11f, 11f);
                Build.Part("Trunk", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(0.55f, h * 0.5f, 0.55f), trunk, new Vector3(lean, 0f, lean * 0.6f), true);
                for (int f = 0; f < 5; f++)
                {
                    float a = f * 72f;
                    Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    Build.Part("Frond", PrimitiveType.Cube, root,
                        p + Vector3.up * (h + 0.1f) + dir * 1.5f,
                        new Vector3(0.9f, 0.12f, 3.0f), frond, new Vector3(-18f, a, 0f));
                }
            });

            // Surf line and foam well outside the course.
            Scatter(root, def, centers, rights, 8, 0.7f, 26f, 60f, (p, side) =>
            {
                float w = Random.Range(14f, 30f);
                Build.Part("Surf", PrimitiveType.Cube, root, p + Vector3.up * 0.04f,
                    new Vector3(w, 0.08f, Random.Range(8f, 18f)), surf,
                    new Vector3(0f, Random.Range(0f, 180f), 0f));
                Build.Part("Foam", PrimitiveType.Cube, root, p + Vector3.up * 0.09f,
                    new Vector3(w * 0.8f, 0.06f, 2.2f), foam);
            });

            // Beach umbrellas and sand mounds at the verge.
            Scatter(root, def, centers, rights, 9, 0.4f, 3f, 9f, (p, side) =>
            {
                Build.Part("Stick", PrimitiveType.Cylinder, root, p + Vector3.up * 1.1f,
                    new Vector3(0.14f, 1.1f, 0.14f), MatFactory.Solid(Palette.Chrome, 0.7f, 0.5f),
                    Vector3.zero, true);
                Build.Part("Shade", PrimitiveType.Sphere, root, p + Vector3.up * 2.3f,
                    new Vector3(3.0f, 0.9f, 3.0f), Random.value > 0.5f ? def.DecorA : def.DecorB);
                Build.Part("Mound", PrimitiveType.Sphere, root, p + Vector3.up * -0.4f,
                    new Vector3(4.5f, 1.4f, 4.0f), sand);
            });
        }

        // =============================================================================
        static void Swamp(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var bark = MatFactory.Solid(new Color(0.30f, 0.26f, 0.20f), 0.1f);
            var canopy = MatFactory.Solid(new Color(0.24f, 0.46f, 0.26f), 0.1f);
            var water = MatFactory.Solid(new Color(0.22f, 0.34f, 0.24f), 0.6f);
            var pad = MatFactory.Solid(new Color(0.32f, 0.62f, 0.30f), 0.2f);
            var reed = MatFactory.Solid(new Color(0.52f, 0.58f, 0.28f), 0.1f);

            // Crooked mangroves on stilt roots.
            Scatter(root, def, centers, rights, 4, 0.7f, 4f, 26f, (p, side) =>
            {
                float h = Random.Range(5f, 9f);
                float lean = Random.Range(-16f, 16f);
                Build.Part("Trunk", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.45f),
                    new Vector3(0.8f, h * 0.45f, 0.8f), bark, new Vector3(lean, 0f, lean * 0.5f), true);
                Build.Part("Canopy", PrimitiveType.Sphere, root, p + Vector3.up * (h * 0.95f),
                    new Vector3(h * 0.7f, h * 0.35f, h * 0.7f), canopy);
                for (int r = 0; r < 3; r++)
                {
                    Vector3 dir = Quaternion.Euler(0f, r * 120f, 0f) * Vector3.forward;
                    Build.Part("Root", PrimitiveType.Capsule, root, p + dir * 0.8f + Vector3.up * 0.7f,
                        new Vector3(0.28f, 0.8f, 0.28f), bark,
                        new Vector3(24f, r * 120f, 0f));
                }
            });

            // Stagnant pools with lily pads.
            Scatter(root, def, centers, rights, 8, 0.6f, 10f, 34f, (p, side) =>
            {
                float r = Random.Range(5f, 12f);
                Build.Part("Pool", PrimitiveType.Cylinder, root, p + Vector3.up * 0.05f,
                    new Vector3(r, 0.05f, r * 0.85f), water);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 q = p + new Vector3(Random.Range(-r * 0.35f, r * 0.35f), 0.12f,
                                                Random.Range(-r * 0.3f, r * 0.3f));
                    Build.Part("LilyPad", PrimitiveType.Cylinder, root, q,
                        new Vector3(Random.Range(1.2f, 2.4f), 0.05f, Random.Range(1.2f, 2.4f)), pad);
                }
            });

            // Reed clumps along the verge.
            Scatter(root, def, centers, rights, 3, 0.45f, 2f, 7f, (p, side) =>
            {
                for (int k = 0; k < 3; k++)
                    Build.Part("Reed", PrimitiveType.Cylinder, root,
                        p + new Vector3(Random.Range(-0.5f, 0.5f), 0.9f, Random.Range(-0.5f, 0.5f)),
                        new Vector3(0.09f, 0.9f, 0.09f), reed,
                        new Vector3(Random.Range(-12f, 12f), 0f, Random.Range(-12f, 12f)));
            });
        }

        // =============================================================================
        static void NeonCity(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var concrete = MatFactory.Solid(new Color(0.16f, 0.17f, 0.24f), 0.3f);
            var glassLit = MatFactory.Glow(new Color(0.35f, 0.70f, 1.00f), 1.6f);
            var neonA = MatFactory.Glow(def.DecorA, 3f);
            var neonB = MatFactory.Glow(def.DecorB, 3f);

            // Towers set well back, with lit window bands.
            Scatter(root, def, centers, rights, 7, 0.8f, 16f, 60f, (p, side) =>
            {
                float h = Random.Range(18f, 52f);
                float w = Random.Range(7f, 14f);
                Build.Part("ChocolateRock", PrimitiveType.Cube, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(w, h, w * 0.9f), concrete,
                    new Vector3(0f, Random.Range(0f, 90f), 0f), true);
                int bands = Mathf.Clamp(Mathf.RoundToInt(h / 9f), 2, 5);
                for (int b = 1; b <= bands; b++)
                    Build.Part("Windows", PrimitiveType.Cube, root,
                        p + Vector3.up * (h * b / (bands + 1f)),
                        new Vector3(w * 1.02f, 1.1f, w * 0.92f), glassLit);
            });

            // Neon signs and street lamps at the barrier.
            Scatter(root, def, centers, rights, 5, 0.55f, 2.5f, 7f, (p, side) =>
            {
                Build.Part("Bollard", PrimitiveType.Cylinder, root, p + Vector3.up * 2.2f,
                    new Vector3(0.24f, 2.2f, 0.24f), concrete, Vector3.zero, true);
                Build.Part("Lamp", PrimitiveType.Sphere, root, p + Vector3.up * 4.6f,
                    new Vector3(0.9f, 0.5f, 0.9f), Random.value > 0.5f ? neonA : neonB);
                if (Random.value > 0.6f)
                    Build.Part("Sign", PrimitiveType.Cube, root, p + Vector3.up * 3.4f,
                        new Vector3(0.24f, 1.6f, 2.6f), Random.value > 0.5f ? neonA : neonB,
                        new Vector3(0f, Random.Range(-14f, 14f), 0f));
            });
        }

        // =============================================================================
        static void Mine(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var stone = MatFactory.Solid(new Color(0.26f, 0.24f, 0.28f), 0.2f);
            var timber = MatFactory.Solid(new Color(0.44f, 0.31f, 0.19f), 0.1f);
            var crystalA = MatFactory.Glow(new Color(0.45f, 0.85f, 1.00f), 2.6f);
            var crystalB = MatFactory.Glow(new Color(0.85f, 0.45f, 1.00f), 2.6f);
            var rail = MatFactory.Solid(Palette.Chrome, 0.8f, 0.6f);

            // Rock walls hemming the tunnel.
            Scatter(root, def, centers, rights, 3, 0.85f, 3f, 16f, (p, side) =>
            {
                float h = Random.Range(4f, 12f);
                Build.Part("ChocolateRock", PrimitiveType.Cube, root, p + Vector3.up * (h * 0.45f),
                    new Vector3(Random.Range(4f, 9f), h, Random.Range(4f, 9f)), stone,
                    new Vector3(Random.Range(-10f, 10f), Random.Range(0f, 90f), Random.Range(-10f, 10f)), true);
            });

            // Glowing crystal clusters — the only light down here. Solid, so you cannot drive
            // through them, and sparse enough that a lap is not 400 extra colliders.
            Scatter(root, def, centers, rights, 9, 0.5f, 3f, 12f, (p, side) =>
            {
                var mat = Random.value > 0.5f ? crystalA : crystalB;
                for (int k = 0; k < 2; k++)
                {
                    float h = Random.Range(1.4f, 3.2f);
                    Build.Part("Crystal", PrimitiveType.Capsule, root,
                        p + new Vector3(Random.Range(-0.9f, 0.9f), h * 0.5f, Random.Range(-0.9f, 0.9f)),
                        new Vector3(0.5f, h * 0.5f, 0.5f), mat,
                        new Vector3(Random.Range(-18f, 18f), 0f, Random.Range(-18f, 18f)), true);
                }
            });

            // Timber pit props and abandoned carts.
            Scatter(root, def, centers, rights, 9, 0.5f, 2.5f, 7f, (p, side) =>
            {
                Build.Part("Bollard", PrimitiveType.Cube, root, p + Vector3.up * 2.4f,
                    new Vector3(0.5f, 2.4f, 0.5f), timber, Vector3.zero, true);
                Build.Part("Beam", PrimitiveType.Cube, root, p + Vector3.up * 4.9f,
                    new Vector3(0.5f, 0.4f, 3.4f), timber);
                if (Random.value > 0.7f)
                {
                    Build.Part("Cart", PrimitiveType.Cube, root, p + Vector3.up * 0.8f,
                        new Vector3(1.8f, 1.2f, 2.6f), rail, Vector3.zero, true);
                }
            });
        }

        // =============================================================================
        static void Farm(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var wood = MatFactory.Solid(new Color(0.72f, 0.24f, 0.20f), 0.15f);
            var roof = MatFactory.Solid(new Color(0.30f, 0.30f, 0.36f), 0.2f);
            var hay = MatFactory.Solid(new Color(0.90f, 0.76f, 0.32f), 0.1f);
            var fence = MatFactory.Solid(new Color(0.95f, 0.95f, 0.92f), 0.15f);
            var stalk = MatFactory.Solid(new Color(0.34f, 0.62f, 0.28f), 0.12f);
            var petal = MatFactory.Solid(new Color(1.00f, 0.82f, 0.16f), 0.25f);

            // White paddock fencing.
            Scatter(root, def, centers, rights, 3, 0.9f, 2.5f, 4.5f, (p, side) =>
            {
                Build.Part("FencePost", PrimitiveType.Cube, root, p + Vector3.up * 0.85f,
                    new Vector3(0.22f, 1.7f, 0.22f), fence, Vector3.zero, true);
            });

            // Hay bales and barns.
            Scatter(root, def, centers, rights, 8, 0.6f, 7f, 26f, (p, side) =>
            {
                if (Random.value > 0.45f)
                {
                    Build.Part("Bale", PrimitiveType.Cylinder, root, p + Vector3.up * 1.1f,
                        new Vector3(2.2f, 1.1f, 2.2f), hay, new Vector3(90f, Random.Range(0f, 180f), 0f), true);
                }
                else
                {
                    float w = Random.Range(8f, 14f);
                    Build.Part("ChocolateRock", PrimitiveType.Cube, root, p + Vector3.up * 3f,
                        new Vector3(w, 6f, w * 1.3f), wood,
                        new Vector3(0f, Random.Range(0f, 90f), 0f), true);
                    Build.Part("Roof", PrimitiveType.Cube, root, p + Vector3.up * 6.6f,
                        new Vector3(w * 1.1f, 1.6f, w * 1.4f), roof, new Vector3(0f, 0f, 0f));
                }
            });

            // Sunflowers along the verge.
            Scatter(root, def, centers, rights, 2, 0.45f, 1.8f, 5f, (p, side) =>
            {
                Build.Part("Stalk", PrimitiveType.Cylinder, root, p + Vector3.up * 1.1f,
                    new Vector3(0.10f, 1.1f, 0.10f), stalk);
                Build.Part("Flower", PrimitiveType.Cylinder, root, p + Vector3.up * 2.3f,
                    new Vector3(1.0f, 0.09f, 1.0f), petal, new Vector3(72f, Random.Range(0f, 180f), 0f));
            });
        }

        // =============================================================================
        static void Mesa(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var red = MatFactory.Solid(new Color(0.74f, 0.36f, 0.22f), 0.1f);
            var redDark = MatFactory.Solid(new Color(0.56f, 0.26f, 0.16f), 0.12f);
            var dust = MatFactory.Solid(new Color(0.86f, 0.68f, 0.46f), 0.08f);
            var brush = MatFactory.Solid(new Color(0.52f, 0.50f, 0.26f), 0.12f);

            // Layered buttes standing over the course.
            Scatter(root, def, centers, rights, 8, 0.75f, 18f, 62f, (p, side) =>
            {
                float h = Random.Range(10f, 30f);
                float w = Random.Range(12f, 26f);
                Build.Part("ChocolateRock", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(w, h * 0.5f, w), red, Vector3.zero, true);
                Build.Part("Band", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.72f),
                    new Vector3(w * 1.04f, h * 0.08f, w * 1.04f), redDark);
                Build.Part("Cap", PrimitiveType.Cylinder, root, p + Vector3.up * (h + 0.4f),
                    new Vector3(w * 0.9f, 0.5f, w * 0.9f), redDark);
            });

            // Gravel piles and boulders at the edge.
            Scatter(root, def, centers, rights, 4, 0.5f, 2.5f, 10f, (p, side) =>
            {
                Build.Part("Stick", PrimitiveType.Sphere, root, p + Vector3.up * 0.55f,
                    new Vector3(Random.Range(1.2f, 2.4f), Random.Range(0.9f, 1.6f), Random.Range(1.2f, 2.4f)),
                    Random.value > 0.5f ? red : dust, Vector3.zero, true);
            });

            // Dry scrub.
            Scatter(root, def, centers, rights, 3, 0.4f, 2f, 12f, (p, side) =>
            {
                Build.Part("Brush", PrimitiveType.Sphere, root, p + Vector3.up * 0.4f,
                    new Vector3(1.4f, 0.7f, 1.4f), brush);
            });
        }
    }
}
