using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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
        //  SHARED SCENERY-KIT PLACEMENT HELPERS (used by Mesa and future stylized worlds)
        // =============================================================================

        struct PlacedFootprint
        {
            public float X;
            public float Z;
            public float Radius;

            public PlacedFootprint(float x, float z, float radius)
            {
                X = x;
                Z = z;
                Radius = radius;
            }
        }

        static bool HasSpace(List<PlacedFootprint> placed, float x, float z, float radius)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                float dx = x - placed[i].X;
                float dz = z - placed[i].Z;
                float minD = radius + placed[i].Radius;
                if (dx * dx + dz * dz < minD * minD)
                    return false;
            }
            return true;
        }

        static TrackField GetOrBuildField(TrackDefinition def, List<Vector3> centers)
        {
            var f = TrackTerrain.CurrentField;
            if (f != null && f.CenterCount == centers.Count && f.TrackName == def.Name)
                return f;
            return new TrackField(def, centers);
        }

        static GameObject PlaceSceneryMesh(string name, Transform parent, Mesh mesh, Material mat,
                                           Vector3 pos, Quaternion rot, Vector3 scale, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.isStatic = true;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static void AddSimpleBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
        }

        static void AddSimpleCapsuleCollider(GameObject go, Vector3 center, float radius, float height)
        {
            var col = go.AddComponent<CapsuleCollider>();
            col.center = center;
            col.radius = radius;
            col.height = height;
            col.direction = 1;
        }

        // =============================================================================
        static void Mesa(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (LookSettings.Current == LookTier.Classic)
            {
                MesaClassic(root, def, centers, rights);
                return;
            }

            MesaStylized(root, def, centers, rights);
        }

        static void MesaClassic(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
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

        // =============================================================================
        //  SUNSET MESA — restyled sandstone walls, dense verge, clustered desert canyon
        // =============================================================================
        static void MesaStylized(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            float half = def.Width * 0.5f;
            TrackField field = GetOrBuildField(def, centers);
            Material mat = MatFactory.Scenery(Color.white, 0f);

            var shadowRoot = Build.Empty("MesaProps_Shadow", root);
            var detailRoot = Build.Empty("MesaProps_Detail", root);
            Transform shadowTr = shadowRoot.transform;
            Transform detailTr = detailRoot.transform;

            var placedBig = new List<PlacedFootprint>(320);
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 42) ^ 0x5E5A;

            // ---- 1. RESTYLED ROADSIDE WALLS & ~40% RANCH FENCE RUNS (visual swap; Wall_L/R colliders intact) ----
            BuildMesaRoadsideWallsAndFences(root, shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);

            // ---- 2. HERO LANDMARK: Natural Stone Arch with a long sightline from the straight ----
            PlaceStoneArchLandmark(shadowTr, detailTr, mat, def, centers, rights, field, placedBig);

            // ---- 3. CLOSE-LOOMING CANYON WALLS, MIDGROUND CLUSTERS & BACKGROUND RANGES ----
            PlaceCloseLoomingFormations(shadowTr, detailTr, mat, half, centers, rights, field, placedBig);
            PlaceBackgroundMesas(shadowTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceMidgroundClusters(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceInfieldDesertClusters(shadowTr, detailTr, mat, half, field, placedBig, worldSeed);

            // ---- 4. MIDGROUND SILHOUETTES: Hoodoo & rock-fin groups, boulder fields, cactus groves of 4-8, dead trees ----
            PlaceHoodooAndFinGroups(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceBoulderFields(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceSaguaroClusters(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);
            PlaceDeadTrees(shadowTr, detailTr, mat, half, centers, rights, field, placedBig);

            // ---- 5. DENSE 0-15 m ROADSIDE VERGE: rock edging, shrubs, grass tufts, prickly pear, cairns, cart wheels, signs ----
            PlaceRoadsideVerge(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, worldSeed);

            // ---- 6. HORIZON RING (~350-550 m out): two-layer atmospheric distant mesa silhouettes ----
            SceneryHorizon.Build(root, def, field, mat);

            // ---- 7. STATIC BATCHING: collapse scenery props into minimal draw calls ----
            if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
            if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);
        }

        // -----------------------------------------------------------------------------
        //  RESTYLED GUARD WALLS (low chunky sandstone block wall + rough rock edging + ~40% ranch fence)
        // -----------------------------------------------------------------------------

        static Vector3[] ExtractWallPolyline(Transform sceneryRoot, string wallName,
                                             List<Vector3> centers, List<Vector3> rights, float fallbackOffset)
        {
            int n = centers.Count;
            var line = new Vector3[n];

            Transform wallTr = (sceneryRoot != null && sceneryRoot.parent != null)
                ? sceneryRoot.parent.Find("Walls/" + wallName)
                : null;
            if (wallTr != null)
            {
                var mf = wallTr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var verts = mf.sharedMesh.vertices;
                    if (verts != null && verts.Length == n * 2)
                    {
                        for (int i = 0; i < n; i++)
                            line[i] = verts[i * 2];
                        return line;
                    }
                }
            }

            for (int i = 0; i < n; i++)
                line[i] = centers[i] + rights[i] * fallbackOffset;
            return line;
        }

        static bool[] ComputeOpenFenceMask(List<Vector3> centers, int sideSign)
        {
            int n = centers.Count;
            var isOpen = new bool[n];

            // Decide ~40% of each edge to use low rough rock edging + wooden ranch fence,
            // favouring open straights and gentle curves while sharper corners get chunky sandstone block walls.
            int phase = sideSign > 0 ? 18 : 6;
            const int blockLen = 22;

            for (int i = 0; i < n; i++)
            {
                Vector3 a = centers[i] - centers[(i - 3 + n) % n];
                Vector3 b = centers[(i + 3) % n] - centers[i];
                a.y = 0f;
                b.y = 0f;
                float turn = (a.sqrMagnitude > 0.01f && b.sqrMagnitude > 0.01f) ? Vector3.Angle(a, b) : 0f;

                int slot = ((i + phase) / blockLen) % 5;
                bool openZone = slot < 2; // 2 out of 5 stretches = 40%

                // Always showcase ranch fence + rock edging on the right side of the opening straight (wp 6..36),
                // and low sandstone block wall on the left side of that straight, echoing the concept art.
                if (i >= 6 && i <= 36)
                    openZone = sideSign > 0;
                else if (turn > 24f)
                    openZone = false;

                isOpen[i] = openZone;
            }

            // Smooth away tiny < 6-waypoint slivers so transitions look deliberate and handcrafted.
            var smoothed = new bool[n];
            for (int i = 0; i < n; i++)
            {
                int votes = 0;
                for (int k = -3; k <= 3; k++)
                    if (isOpen[(i + k + n) % n]) votes++;
                smoothed[i] = votes >= 4;
            }
            return smoothed;
        }

        static void BuildMesaRoadsideWallsAndFences(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                                    Material mat, float half,
                                                    List<Vector3> centers, List<Vector3> rights,
                                                    TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var blockBuilder = new SceneryMeshBuilder();
            var edgingBuilder = new SceneryMeshBuilder();

            Color[] lowerTints =
            {
                new Color(0.706f, 0.412f, 0.259f), // warm weathered sandstone
                new Color(0.635f, 0.341f, 0.212f), // deeper terracotta block
                new Color(0.769f, 0.514f, 0.333f), // sunlit ochre sandstone
                new Color(0.600f, 0.306f, 0.192f)  // muted red-brown block
            };
            Color[] capTints =
            {
                new Color(0.894f, 0.784f, 0.604f), // pale cream-buff top course
                new Color(0.855f, 0.737f, 0.549f), // warm cream sandstone cap
                new Color(0.914f, 0.824f, 0.651f), // bright sand-cream capstone
                new Color(0.816f, 0.663f, 0.471f)  // golden buff capstone
            };
            Color[] edgeRockTints =
            {
                new Color(0.604f, 0.255f, 0.165f),
                new Color(0.745f, 0.396f, 0.231f),
                new Color(0.788f, 0.612f, 0.427f),
                new Color(0.494f, 0.200f, 0.135f)
            };

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;
                bool[] openFence = ComputeOpenFenceMask(centers, sideSign);

                // ---- A. Low chunky 2-course sandstone block wall & rough rock edging along the exact wall line ----
                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    int iPrev = (i - 1 + n) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.75f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;

                    Vector3 outDir = mid - centers[i];
                    outDir.y = 0f;
                    if (outDir.sqrMagnitude < 0.01f) outDir = rights[i] * sideSign;
                    outDir.Normalize();

                    int bSeed = worldSeed + sideIdx * 10007 + i * 97;

                    if (!openFence[i])
                    {
                        // Low chunky sandstone block wall (~0.84-0.94 m visible height, lighter top course).
                        bool isStartEnd = openFence[iPrev] || openFence[iNext];
                        float hNoise = (SceneryNoise.Hash(bSeed, 1, 5) - 0.5f) * 0.08f;
                        float wNoise = (SceneryNoise.Hash(bSeed, 2, 11) - 0.5f) * 0.07f;
                        float latJog = (SceneryNoise.Hash(bSeed, 3, 17) - 0.5f) * 0.05f;

                        Vector3 basePos = mid + outDir * (0.42f + latJog);
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(basePos.x, basePos.z)) - 0.26f;
                        float lowerTopY = mid.y + (isStartEnd ? 0.44f : 0.52f) + hNoise;
                        float lowerH = Mathf.Max(0.45f, lowerTopY - groundY);

                        Color lowCol = lowerTints[ModHash(bSeed, lowerTints.Length)];
                        Color lowTop = Color.Lerp(lowCol, capTints[0], 0.25f);
                        Color lowAO = Palette.Darker(lowCol, 0.42f);

                        blockBuilder.AddStoneBlock(
                            new Vector3(basePos.x, groundY, basePos.z), fwd,
                            halfWidth: 0.36f + wNoise * 0.5f,
                            height: lowerH,
                            halfLength: segLen * 0.51f,
                            topTaper: 0.91f,
                            sideCol: lowCol, topCol: lowTop, baseAOCol: lowAO);

                        // Running-bond lighter top capstone course shifted half a waypoint along the wall.
                        if (!openFence[iNext])
                        {
                            Vector3 capPos = p1 + outDir * (0.42f - latJog * 0.5f);
                            Vector3 nextSeg = line[(i + 2) % n] - p0;
                            Vector3 capFwd = new Vector3(nextSeg.x, 0f, nextSeg.z);
                            if (capFwd.sqrMagnitude > 0.01f) capFwd.Normalize(); else capFwd = fwd;

                            bool capTaperEnd = openFence[(i + 2) % n] || openFence[iPrev];
                            float capBaseY = p1.y + (capTaperEnd ? 0.36f : 0.48f);
                            float capH = (capTaperEnd ? 0.24f : 0.35f) + (SceneryNoise.Hash(bSeed, 7, 23) - 0.5f) * 0.07f;

                            Color capCol = capTints[ModHash(bSeed + 31, capTints.Length)];
                            Color capTop = Color.Lerp(capCol, new Color(0.96f, 0.90f, 0.77f), 0.35f);
                            Color capAO = Palette.Darker(capCol, 0.34f);

                            blockBuilder.AddStoneBlock(
                                new Vector3(capPos.x, capBaseY, capPos.z), capFwd,
                                halfWidth: 0.39f + wNoise * 0.4f,
                                height: capH,
                                halfLength: Mathf.Clamp(segLen * 0.49f, 0.65f, 1.85f),
                                topTaper: 0.88f,
                                sideCol: capCol, topCol: capTop, baseAOCol: capAO);
                        }

                        // Occasional grounding verge stone tucked against the outside toe of the block wall.
                        if ((i % 4 == 0) && SceneryNoise.Hash(bSeed, 9, 29) > 0.35f)
                        {
                            Vector3 toePos = mid + outDir * (1.08f + SceneryNoise.Hash(bSeed, 13, 31) * 0.45f);
                            float toeY = field.SampleVisualY(toePos.x, toePos.z) - 0.14f;
                            Color rc = edgeRockTints[ModHash(bSeed + 19, edgeRockTints.Length)];
                            edgingBuilder.AddEdgingStone(
                                new Vector3(toePos.x, toeY, toePos.z), fwd,
                                rx: 0.42f + SceneryNoise.Hash(bSeed, 17, 7) * 0.30f,
                                height: 0.38f + SceneryNoise.Hash(bSeed, 19, 13) * 0.32f,
                                rz: 0.65f + SceneryNoise.Hash(bSeed, 23, 3) * 0.45f,
                                baseCol: rc, topCol: Color.Lerp(rc, capTints[0], 0.28f),
                                shadowCol: Palette.Darker(rc, 0.46f), seed: bSeed + 55);
                        }
                    }
                    else
                    {
                        // Low rough sandstone rock edging along open ranch-fence stretches (~0.45-0.78 m tall).
                        int stonesInSeg = segLen > 3.6f ? 2 : 1;
                        for (int st = 0; st < stonesInSeg; st++)
                        {
                            float t = stonesInSeg == 1 ? 0.5f : (st == 0 ? 0.26f : 0.74f);
                            int sSeed = bSeed + st * 41;
                            Vector3 sp = Vector3.Lerp(p0, p1, t) + outDir * (0.48f + SceneryNoise.Hash(sSeed, 4, 9) * 0.32f);
                            float groundY = Mathf.Min(sp.y, field.SampleVisualY(sp.x, sp.z)) - 0.18f;
                            float stoneH = 0.48f + SceneryNoise.Hash(sSeed, 5, 13) * 0.34f;
                            float rx = 0.48f + SceneryNoise.Hash(sSeed, 6, 17) * 0.30f;
                            float rz = Mathf.Clamp(segLen * (stonesInSeg == 1 ? 0.44f : 0.28f), 0.55f, 1.35f)
                                     * (0.86f + SceneryNoise.Hash(sSeed, 7, 21) * 0.26f);

                            Color rc = edgeRockTints[ModHash(sSeed, edgeRockTints.Length)];
                            Color rTop = Color.Lerp(rc, capTints[0], 0.30f);
                            Color rAO = Palette.Darker(rc, 0.46f);

                            edgingBuilder.AddEdgingStone(
                                new Vector3(sp.x, groundY, sp.z), fwd,
                                rx: rx, height: stoneH, rz: rz,
                                baseCol: rc, topCol: rTop, shadowCol: rAO, seed: sSeed);
                        }
                    }
                }

                // ---- B. Weathered wooden ranch fence running right behind the rock edging (~40% of track, with gaps) ----
                float clearMargin = half + 2.65f;
                float wpCursor = 0f;
                int runBayCount = 0;
                bool hasPrevPost = false;
                Vector3 prevPostPos = Vector3.zero;

                while (wpCursor < n - 1.5f)
                {
                    int iCur = Mathf.FloorToInt(wpCursor) % n;
                    int iEnd = Mathf.CeilToInt(wpCursor + 1.5f) % n;

                    if (!openFence[iCur] || !openFence[iEnd])
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                            hasPrevPost = false;
                            runBayCount = 0;
                        }
                        wpCursor = Mathf.Floor(wpCursor) + 1f;
                        continue;
                    }

                    // Occasional natural 9 m rustic gaps inside long fence stretches.
                    if (runBayCount >= 6 && ((runBayCount + sideIdx * 3) % 10 == 0))
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                            hasPrevPost = false;
                        }
                        runBayCount = 0;
                        wpCursor += 3.0f;
                        continue;
                    }

                    // Step exact 1.5 waypoints (~4.5 m) so every bay links post-to-post cleanly.
                    Vector3 pA = SampleWallLineOutward(line, centers, rights, wpCursor, sideSign, 1.38f);
                    Vector3 pB = SampleWallLineOutward(line, centers, rights, wpCursor + 1.5f, sideSign, 1.38f);
                    Vector3 mid = (pA + pB) * 0.5f;

                    bool validBay = field.IsClearOfRoad(pA, clearMargin)
                        && field.IsClearOfRoad(pB, clearMargin)
                        && field.IsClearOfRoad(mid, clearMargin)
                        && field.IsClearOfShortcut(mid, 6.5f);

                    if (!validBay)
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.identity);
                            hasPrevPost = false;
                            runBayCount = 0;
                        }
                        wpCursor += 1.5f;
                        continue;
                    }

                    pA.y = field.SampleVisualY(pA.x, pA.z);
                    pB.y = field.SampleVisualY(pB.x, pB.z);
                    Vector3 seg = pB - pA;
                    float len = seg.magnitude;
                    if (len < 1.8f || len > 8.0f)
                    {
                        if (hasPrevPost)
                        {
                            PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.identity);
                            hasPrevPost = false;
                            runBayCount = 0;
                        }
                        wpCursor += 1.5f;
                        continue;
                    }

                    Quaternion rot = Quaternion.LookRotation(seg.normalized, Vector3.up);
                    float zScale = len / SceneryMeshes.FenceBayLength;
                    float yScale = Random.Range(0.93f, 1.07f);

                    var bayGo = PlaceSceneryMesh("FenceRail", shadowTr, SceneryMeshes.FenceSegment((iCur + sideIdx) % 3), mat,
                        pA, rot, new Vector3(1f, yScale, zScale), castShadows: true);
                    AddSimpleBoxCollider(bayGo,
                        new Vector3(0.05f, 0.72f, SceneryMeshes.FenceBayLength * 0.5f),
                        new Vector3(0.32f, 1.44f, SceneryMeshes.FenceBayLength));
                    placedBig.Add(new PlacedFootprint(mid.x, mid.z, 1.15f));

                    // Grass tufts & occasional tumbleweed tucked along the fence posts.
                    if ((runBayCount & 1) == 0)
                    {
                        Vector3 gp = pA + rights[iCur] * (sideSign * Random.Range(0.45f, 1.35f));
                        if (field.IsClearOfRoad(gp, half + 2.8f))
                        {
                            gp.y = field.SampleVisualY(gp.x, gp.z);
                            PlaceSceneryMesh("GrassTuft", detailTr, SceneryMeshes.GrassTuft(Random.Range(0, 3)), mat,
                                gp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                Vector3.one * Random.Range(0.95f, 1.50f), castShadows: false);
                        }
                    }
                    if (runBayCount == 3 && Random.value < 0.55f)
                    {
                        Vector3 tp = pA + rights[iCur] * (sideSign * 1.10f);
                        if (field.IsClearOfRoad(tp, half + 2.9f))
                        {
                            tp.y = field.SampleVisualY(tp.x, tp.z);
                            PlaceSceneryMesh("Tumbleweed", detailTr, SceneryMeshes.Tumbleweed(Random.Range(0, 3)), mat,
                                tp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                Vector3.one * Random.Range(0.85f, 1.25f), castShadows: false);
                        }
                    }

                    prevPostPos = pB;
                    hasPrevPost = true;
                    runBayCount++;
                    wpCursor += 1.5f;
                }

                if (hasPrevPost)
                    PlaceFenceEndPost(shadowTr, mat, prevPostPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }

            if (blockBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("MesaBlockWall", shadowTr, blockBuilder.ToMesh("MesaBlockWall"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
            if (edgingBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("MesaRockEdging", shadowTr, edgingBuilder.ToMesh("MesaRockEdging"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        static Vector3 SampleWallLineOutward(Vector3[] wallLine, List<Vector3> centers, List<Vector3> rights,
                                             float wpFloat, int sideSign, float outwardPush)
        {
            int n = wallLine.Length;
            int i0 = ((Mathf.FloorToInt(wpFloat) % n) + n) % n;
            int i1 = (i0 + 1) % n;
            float frac = wpFloat - Mathf.Floor(wpFloat);

            Vector3 p = Vector3.Lerp(wallLine[i0], wallLine[i1], frac);
            Vector3 c = Vector3.Lerp(centers[i0], centers[i1], frac);
            Vector3 outDir = p - c;
            outDir.y = 0f;
            if (outDir.sqrMagnitude < 0.01f)
                outDir = Vector3.Lerp(rights[i0], rights[i1], frac) * sideSign;
            outDir.Normalize();
            return p + outDir * outwardPush;
        }

        static int ModHash(int seed, int mod)
        {
            uint h = (uint)(seed * 374761393);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (int)((h ^ (h >> 16)) % (uint)mod);
        }

        static void PlaceFenceEndPost(Transform shadowTr, Material mat, Vector3 pos, Quaternion rot)
        {
            var postGo = PlaceSceneryMesh("FencePost", shadowTr, SceneryMeshes.FenceEndPost(), mat,
                pos, rot, Vector3.one, castShadows: true);
            AddSimpleBoxCollider(postGo, new Vector3(0f, 0.70f, 0f), new Vector3(0.32f, 1.45f, 0.32f));
        }

        // -----------------------------------------------------------------------------
        //  1. HERO STONE ARCH LANDMARK
        // -----------------------------------------------------------------------------

        static void PlaceStoneArchLandmark(Transform shadowTr, Transform detailTr, Material mat,
                                           TrackDefinition def, List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, List<PlacedFootprint> placedBig)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;
            int viewWp = 12 % n;
            Vector3 eye = centers[viewWp];
            Vector3 fwd = centers[(viewWp + 2) % n] - eye;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            bool found = false;
            Vector3 bestPos = Vector3.zero;
            float bestScore = float.MaxValue;

            int startK = Mathf.Min(28, n / 4);
            int endK = Mathf.Min(72, n / 2);
            for (int k = startK; k <= endK; k += 2)
            {
                int idx = (viewWp + k) % n;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (float off = 32f; off <= 58f; off += 6f)
                    {
                        Vector3 cand = centers[idx] + rights[idx] * (side * (half + off));
                        if (!field.IsClearOfRoad(cand, half + 26f)) continue;
                        if (!field.IsClearOfShortcut(cand, 22f)) continue;

                        Vector3 delta = cand - eye;
                        delta.y = 0f;
                        float dist = delta.magnitude;
                        if (dist < 75f || dist > 165f) continue;

                        float ang = Vector3.Angle(fwd, delta);
                        if (ang < 11f || ang > 30f) continue;

                        Quaternion testRot = Quaternion.LookRotation(delta.normalized, Vector3.up)
                                           * Quaternion.Euler(0f, 14f, 0f);
                        Vector3 testRight = testRot * Vector3.right;
                        Vector3 legL = cand - testRight * 17f;
                        Vector3 legR = cand + testRight * 17f;
                        if (!field.IsClearOfRoad(legL, half + 12f) || !field.IsClearOfRoad(legR, half + 12f))
                            continue;
                        if (!field.IsClearOfShortcut(legL, 12f) || !field.IsClearOfShortcut(legR, 12f))
                            continue;

                        float score = Mathf.Abs(dist - 112f) * 0.6f + Mathf.Abs(ang - 19f) * 3.5f;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestPos = cand;
                            found = true;
                        }
                    }
                }
            }

            if (!found)
            {
                int fallbackIdx = (viewWp + Mathf.Min(36, n / 4)) % n;
                for (int side = 1; side >= -1; side -= 2)
                {
                    Vector3 cand = centers[fallbackIdx] + rights[fallbackIdx] * (side * (half + 38f));
                    if (field.IsClearOfRoad(cand, half + 22f))
                    {
                        bestPos = cand;
                        found = true;
                        break;
                    }
                }
            }

            if (!found) return;

            float groundY = field.SampleVisualY(bestPos.x, bestPos.z);
            Vector3 archPos = new Vector3(bestPos.x, groundY - 0.8f, bestPos.z);

            Vector3 lookDir = archPos - eye;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude < 0.001f) lookDir = Vector3.forward;
            Quaternion archRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up)
                               * Quaternion.Euler(0f, 14f, 0f);

            const float archScale = 1.15f;
            var archGo = PlaceSceneryMesh("StoneArch", shadowTr, SceneryMeshes.StoneArch(), mat,
                archPos, archRot, Vector3.one * archScale, castShadows: true);
            AddSimpleBoxCollider(archGo, new Vector3(-14.2f, 7.5f, 0.5f), new Vector3(6.8f, 16f, 6.8f));
            AddSimpleBoxCollider(archGo, new Vector3(13.8f, 7.5f, -0.5f), new Vector3(6.8f, 16f, 6.8f));
            placedBig.Add(new PlacedFootprint(archPos.x, archPos.z, 22f));

            Vector3 archRight = archRot * Vector3.right;
            for (int leg = -1; leg <= 1; leg += 2)
            {
                Vector3 foot = archPos + archRight * (leg * 16.5f);
                for (int b = 0; b < 2; b++)
                {
                    Vector3 bp = foot + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
                    if (!field.IsClearOfRoad(bp, half + 8.5f)) continue;
                    bp.y = field.SampleVisualY(bp.x, bp.z);
                    float bs = Random.Range(1.2f, 1.9f);
                    var rockGo = PlaceSceneryMesh("ChocolateRock", shadowTr, SceneryMeshes.BoulderCluster(b + (leg > 0 ? 2 : 0)),
                        mat, bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * bs, true);
                    AddSimpleBoxCollider(rockGo, new Vector3(0f, 0.7f, 0f), new Vector3(2.2f, 1.4f, 2.0f));
                }
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, foot, 5f, 12f, 2, 4);
            }
        }

        // -----------------------------------------------------------------------------
        //  2. CLOSE-LOOMING CANYON FORMATIONS, MIDGROUND CLUSTERS, BACKGROUND RANGES & INFIELD
        // -----------------------------------------------------------------------------

        static void PlaceCloseLoomingFormations(Transform shadowTr, Transform detailTr, Material mat, float half,
                                                List<Vector3> centers, List<Vector3> rights,
                                                TrackField field, List<PlacedFootprint> placedBig)
        {
            int n = centers.Count;

            // Dramatic canyon cliffs looming close over the road (16-34 m from road edge),
            // including scenic framers ahead of the main chase camera viewpoints (12, 60, 110).
            int[] heroCliffs = { 21 % n, 54 % n, 76 % n, 104 % n, 132 % n };
            for (int h = 0; h < heroCliffs.Length; h++)
            {
                int wp = heroCliffs[h];
                float side = (h % 2 == 0) ? -1f : 1f;
                float xzScale = Random.Range(9.5f, 13.5f);
                float yScale = Random.Range(22f, 34f);
                float footprintR = xzScale * 1.48f;
                float dist = footprintR + Random.Range(10.5f, 17.5f);

                Vector3 p = centers[wp] + rights[wp] * (side * (half + dist));
                if (!field.IsClearOfRoad(p, half + 5.8f + footprintR)) continue;
                if (!field.IsClearOfShortcut(p, 12f + footprintR)) continue;
                if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.92f)) continue;

                p.y = field.SampleVisualY(p.x, p.z) - 1.4f;
                bool useMesa = (h % 2 == 1);
                Mesh mesh = useMesa ? SceneryMeshes.Mesa(h % 4) : SceneryMeshes.Butte(h % 4);
                var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(xzScale, yScale, xzScale), castShadows: true);
                AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f),
                    useMesa ? new Vector3(1.60f, 0.90f, 1.40f) : new Vector3(1.35f, 0.90f, 1.25f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));

                // Dress the looming talus apron toe with boulders and desert scrub.
                Vector3 toRoad = (centers[wp] - p);
                toRoad.y = 0f;
                if (toRoad.sqrMagnitude > 0.01f) toRoad.Normalize();
                Vector3 toe = p + toRoad * (footprintR * 0.85f);
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, toe, 1.5f, 8.5f, 2, 4);
            }

            // Additional close-looming canyon buttes around the rest of the lap.
            int step = Mathf.Max(26, n / 12);
            for (int i = 18; i < n; i += step)
            {
                float side = ((i / step) % 2 == 0) ? 1f : -1f;
                if (Random.value > 0.65f) continue;

                float xzScale = Random.Range(7.5f, 11.8f);
                float yScale = Random.Range(16f, 28f);
                float footprintR = xzScale * 1.42f;
                float dist = footprintR + Random.Range(9.5f, 18.0f);
                Vector3 p = centers[i] + rights[i] * (side * (half + dist));

                if (!field.IsClearOfRoad(p, half + 5.8f + footprintR)) continue;
                if (!field.IsClearOfShortcut(p, 12f + footprintR)) continue;
                if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.90f)) continue;

                p.y = field.SampleVisualY(p.x, p.z) - 1.2f;
                var go = PlaceSceneryMesh("MesaButte", shadowTr, SceneryMeshes.Butte(Random.Range(0, 4)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(xzScale, yScale, xzScale), castShadows: true);
                AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f), new Vector3(1.35f, 0.90f, 1.25f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
            }
        }

        static void PlaceBackgroundMesas(Transform shadowTr, Material mat, float half,
                                         List<Vector3> centers, List<Vector3> rights,
                                         TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            Vector3 mid = field.TrackMid;

            // Clustered outer canyon rim ranges (85-265 m out): groups of 2-3 varied mesas
            // with scenic desert valleys & vistas left open between ranges.
            int clusterStep = Mathf.Max(14, n / 12);
            int clusterIdx = 0;

            for (int i = 4; i < n; i += clusterStep)
            {
                int wp = (i + Random.Range(0, Mathf.Max(1, clusterStep / 3))) % n;
                Vector3 c = centers[wp];
                Vector3 r = rights[wp];

                Vector3 fromMid = c - mid;
                fromMid.y = 0f;
                float outSign = Vector3.Dot(r, fromMid) >= 0f ? 1f : -1f;
                Vector3 outDir = r * outSign;
                Vector3 tangent = Vector3.Cross(Vector3.up, outDir).normalized;

                bool farBand = (clusterIdx & 1) == 1;
                float anchorDist = farBand ? Random.Range(148f, 245f) : Random.Range(86f, 138f);
                Vector3 anchor = c + outDir * (half + anchorDist);

                int countInRange = Random.Range(2, 4); // 2-3 mesas per range cluster
                for (int m = 0; m < countInRange; m++)
                {
                    float lateralOff = m == 0 ? 0f : (m == 1 ? Random.Range(28f, 52f) : Random.Range(-52f, -28f));
                    float depthOff = m == 0 ? 0f : Random.Range(-22f, 28f);
                    Vector3 p = anchor + tangent * lateralOff + outDir * depthOff;

                    float xzScale = m == 0
                        ? (farBand ? Random.Range(24f, 36f) : Random.Range(18f, 27f))
                        : (farBand ? Random.Range(16f, 25f) : Random.Range(12f, 19f));
                    float yScale = m == 0
                        ? (farBand ? Random.Range(42f, 64f) : Random.Range(28f, 46f))
                        : (farBand ? Random.Range(28f, 46f) : Random.Range(18f, 32f));
                    float footprintR = xzScale * 1.48f;

                    if (!field.IsClearOfRoad(p, half + 26f + footprintR * 0.72f)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.80f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z) - 2.4f;
                    Quaternion rot = Quaternion.LookRotation(tangent, Vector3.up)
                                   * Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);

                    int variant = (clusterIdx + m + worldSeed) & 3;
                    Mesh mesh = (m == 2 && Random.value < 0.5f)
                        ? SceneryMeshes.Butte(variant)
                        : SceneryMeshes.Mesa(variant);
                    var mesaGo = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                        p, rot, new Vector3(xzScale, yScale, xzScale), castShadows: true);
                    AddSimpleBoxCollider(mesaGo, new Vector3(0f, 0.45f, 0f), new Vector3(1.60f, 0.90f, 1.40f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
                }

                clusterIdx++;
            }
        }

        static void PlaceMidgroundClusters(Transform shadowTr, Transform detailTr, Material mat, float half,
                                           List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            // Doubled midground density organized in distinct clusters (2-3 buttes/mesas per group)
            // with open pale-sand expanses preserved between groups.
            int step = Mathf.Max(14, n / 16);

            for (int i = 7; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float clusterMask = SceneryNoise.Value2D(i * 0.08f + side * 5.7f, 11.4f, worldSeed + 41);
                    if (clusterMask < 0.36f || Random.value > 0.66f) continue;

                    float anchorDist = Random.Range(36f, 84f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + anchorDist));

                    int groupSize = Random.Range(2, 4); // 2-3 varied formations per cluster
                    int spawned = 0;

                    for (int k = 0; k < groupSize; k++)
                    {
                        Vector2 off = k == 0
                            ? Vector2.zero
                            : Random.insideUnitCircle.normalized * Random.Range(15f, 28f);
                        Vector3 p = anchor + new Vector3(off.x, 0f, off.y);

                        bool bigLeader = k == 0;
                        float xzScale = bigLeader ? Random.Range(9.0f, 14.5f) : Random.Range(5.5f, 9.8f);
                        float yScale = bigLeader ? Random.Range(16f, 30f) : Random.Range(9f, 20f);
                        float footprintR = xzScale * 1.42f;

                        if (!field.IsClearOfRoad(p, half + 10f + footprintR)) continue;
                        if (!field.IsClearOfShortcut(p, 12f + footprintR)) continue;
                        if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.85f)) continue;

                        p.y = field.SampleVisualY(p.x, p.z) - 1.2f;
                        Mesh mesh = (bigLeader && Random.value < 0.42f)
                            ? SceneryMeshes.Mesa(Random.Range(0, 4))
                            : SceneryMeshes.Butte(Random.Range(0, 4));
                        var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                            p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                            new Vector3(xzScale, yScale, xzScale), castShadows: true);
                        AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f), new Vector3(1.38f, 0.90f, 1.28f));
                        placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
                        spawned++;
                    }

                    if (spawned > 0)
                        ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 8f, 22f, 2, 4);
                }
            }
        }

        static void PlaceInfieldDesertClusters(Transform shadowTr, Transform detailTr, Material mat, float half,
                                               TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            // Populates the broad central basin inside the track loop with distinct geological islands
            // separated by open desert flats so the high aerial view looks composed and rich, not barren.
            Vector3 mid = field.TrackMid;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            // 1. 4 separated infield mesa/butte cluster islands across the basin.
            Vector2[] islandNorms =
            {
                new Vector2( 0.00f,  0.04f),
                new Vector2(-0.40f,  0.22f),
                new Vector2( 0.38f, -0.18f),
                new Vector2(-0.18f, -0.34f),
                new Vector2( 0.28f,  0.32f)
            };

            for (int k = 0; k < islandNorms.Length; k++)
            {
                Vector3 anchor = mid + new Vector3(
                    islandNorms[k].x * spanX * 0.85f + Random.Range(-14f, 14f),
                    0f,
                    islandNorms[k].y * spanZ * 0.85f + Random.Range(-12f, 12f));

                int count = (k < 2) ? 2 : 1;
                for (int m = 0; m < count; m++)
                {
                    Vector2 jitter = m == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(20f, 34f);
                    Vector3 p = anchor + new Vector3(jitter.x, 0f, jitter.y);

                    bool isMesa = (m == 0 && k < 3);
                    float xzScale = isMesa ? Random.Range(14f, 21f) : Random.Range(8.5f, 13.5f);
                    float yScale = isMesa ? Random.Range(24f, 40f) : Random.Range(14f, 26f);
                    float footprintR = xzScale * 1.48f;

                    if (!field.IsClearOfRoad(p, half + 26f + footprintR)) continue;
                    if (!field.IsClearOfShortcut(p, 18f + footprintR)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, footprintR * 0.95f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z) - 1.8f;
                    Mesh mesh = isMesa ? SceneryMeshes.Mesa((k + m) % 4) : SceneryMeshes.Butte((k + m) % 4);
                    var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(xzScale, yScale, xzScale), castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f),
                        isMesa ? new Vector3(1.60f, 0.90f, 1.40f) : new Vector3(1.35f, 0.90f, 1.25f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, footprintR));
                }

                // Pair infield islands with a flanking hoodoo/fin garden, boulder field, or cactus grove.
                Vector3 flank = anchor + new Vector3(Random.Range(-28f, 28f), 0f, Random.Range(-24f, 24f));
                if (field.IsClearOfRoad(flank, half + 18f) && field.IsClearOfShortcut(flank, 14f))
                {
                    if (k % 3 == 0)
                        SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, flank, field, placedBig, minSpires: 3, maxSpires: 5);
                    else if (k % 3 == 1)
                        SpawnBoulderFieldAt(shadowTr, detailTr, mat, half, flank, field, placedBig);
                    else
                        SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, flank, field, placedBig, minCount: 5, maxCount: 8);
                }
            }

            // 2. Additional infield cactus groves, hoodoo groups and boulder fields in open pockets.
            for (int pIdx = 0; pIdx < 9; pIdx++)
            {
                float ang = (pIdx / 9f) * (Mathf.PI * 2f) + SceneryNoise.Hash(worldSeed, pIdx, 17) * 0.5f;
                float rFrac = Random.Range(0.22f, 0.62f);
                Vector3 p = mid + new Vector3(Mathf.Cos(ang) * spanX * rFrac, 0f, Mathf.Sin(ang) * spanZ * rFrac);
                if (!field.IsClearOfRoad(p, half + 16f) || !field.IsClearOfShortcut(p, 14f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 10f)) continue;

                int kind = pIdx % 3;
                if (kind == 0)
                    SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, p, field, placedBig, minCount: 4, maxCount: 7);
                else if (kind == 1)
                    SpawnBoulderFieldAt(shadowTr, detailTr, mat, half, p, field, placedBig);
                else
                    SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, p, field, placedBig, minSpires: 3, maxSpires: 5);
            }
        }

        // -----------------------------------------------------------------------------
        //  3. HOODOOS & ROCK FINS (thin standing spires 6-18 m in groups)
        // -----------------------------------------------------------------------------

        static void PlaceHoodooAndFinGroups(Transform shadowTr, Transform detailTr, Material mat, float half,
                                            List<Vector3> centers, List<Vector3> rights,
                                            TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;

            // Two scenic hero spire groups visible from main chase camera stretches.
            int[] heroSpots = { 24 % n, 68 % n, 118 % n };
            for (int h = 0; h < heroSpots.Length; h++)
            {
                int wp = heroSpots[h];
                float side = (h % 2 == 0) ? 1f : -1f;
                Vector3 anchor = centers[wp] + rights[wp] * (side * (half + Random.Range(22f, 36f)));
                if (field.IsClearOfRoad(anchor, half + 14f) && field.IsClearOfShortcut(anchor, 12f))
                    SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, anchor, field, placedBig, minSpires: 3, maxSpires: 5);
            }

            // Clustered midground hoodoo & rock-fin spire gardens around the loop.
            int step = Mathf.Max(22, n / 12);
            for (int i = 11; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float mask = SceneryNoise.Value2D(i * 0.09f - side * 6.4f, 27.1f, worldSeed + 193);
                    if (mask < 0.44f || Random.value > 0.58f) continue;

                    float dist = Random.Range(22f, 78f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(anchor, half + 14f)) continue;
                    if (!field.IsClearOfShortcut(anchor, 12f)) continue;
                    if (!HasSpace(placedBig, anchor.x, anchor.z, 9f)) continue;

                    SpawnHoodooFinGroupAt(shadowTr, detailTr, mat, half, anchor, field, placedBig, minSpires: 3, maxSpires: 5);
                }
            }
        }

        static void SpawnHoodooFinGroupAt(Transform shadowTr, Transform detailTr, Material mat, float half,
                                          Vector3 anchor, TrackField field, List<PlacedFootprint> placedBig,
                                          int minSpires, int maxSpires)
        {
            int count = Random.Range(minSpires, maxSpires + 1);
            int spawned = 0;
            float baseYaw = Random.Range(0f, 360f);

            for (int k = 0; k < count; k++)
            {
                Vector2 jitter = k == 0
                    ? Vector2.zero
                    : Random.insideUnitCircle.normalized * Random.Range(3.8f, 9.8f);
                Vector3 p = anchor + new Vector3(jitter.x, 0f, jitter.y);

                bool isFin = (k == 0 && Random.value < 0.55f) || (k > 0 && Random.value < 0.45f);
                float yScale = isFin ? Random.Range(8.5f, 18.0f) : Random.Range(6.0f, 14.5f);
                float xzScale = isFin ? Random.Range(1.7f, 2.9f) : Random.Range(1.4f, 2.4f);
                float rad = xzScale * (isFin ? 2.2f : 1.35f);

                if (!field.IsClearOfRoad(p, half + 8.5f + rad)) continue;
                if (!field.IsClearOfShortcut(p, 9f + rad)) continue;
                if (!HasSpace(placedBig, p.x, p.z, rad * 0.78f)) continue;

                p.y = field.SampleVisualY(p.x, p.z) - 0.6f;
                // Align rock fins roughly along a shared geological strike angle for natural realism.
                float yaw = isFin ? (baseYaw + Random.Range(-18f, 18f)) : Random.Range(0f, 360f);
                Mesh mesh = isFin ? SceneryMeshes.RockFin(Random.Range(0, 4)) : SceneryMeshes.Hoodoo(Random.Range(0, 4));
                var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                    p, Quaternion.Euler(0f, yaw, 0f),
                    new Vector3(xzScale, yScale, xzScale), castShadows: true);
                AddSimpleBoxCollider(go, new Vector3(0f, 0.45f, 0f),
                    isFin ? new Vector3(2.8f, 0.90f, 0.95f) : new Vector3(1.15f, 0.90f, 1.15f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, rad * 0.85f));
                spawned++;
            }

            if (spawned > 0)
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 2.5f, 11f, 2, 4);
        }

        // -----------------------------------------------------------------------------
        //  4. BOULDER FIELDS (grouped rocks & scree with open desert between fields)
        // -----------------------------------------------------------------------------

        static void PlaceBoulderFields(Transform shadowTr, Transform detailTr, Material mat, float half,
                                       List<Vector3> centers, List<Vector3> rights,
                                       TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;
            int step = Mathf.Max(14, n / 18);

            for (int i = 4; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float density = SceneryNoise.Value2D(i * 0.10f - side * 4.7f, 19.2f, worldSeed + 71);
                    if (density < 0.42f || Random.value > 0.62f) continue;

                    float dist = Random.Range(14f, 76f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(anchor, half + 9.5f)) continue;
                    if (!field.IsClearOfShortcut(anchor, 10f)) continue;
                    if (!HasSpace(placedBig, anchor.x, anchor.z, 5.5f)) continue;

                    SpawnBoulderFieldAt(shadowTr, detailTr, mat, half, anchor, field, placedBig);
                }
            }
        }

        static void SpawnBoulderFieldAt(Transform shadowTr, Transform detailTr, Material mat, float half,
                                        Vector3 anchor, TrackField field, List<PlacedFootprint> placedBig)
        {
            int count = Random.Range(4, 7); // 4-6 boulders/clusters per boulder field
            int spawned = 0;

            for (int k = 0; k < count; k++)
            {
                Vector2 off = k == 0 ? Vector2.zero : Random.insideUnitCircle * Random.Range(3.5f, 12.5f);
                Vector3 p = anchor + new Vector3(off.x, 0f, off.y);

                bool bigCluster = k < 2;
                float scale = bigCluster ? Random.Range(1.25f, 2.35f) : (k < 4 ? Random.Range(0.95f, 1.65f) : Random.Range(0.55f, 0.95f));
                float rad = (bigCluster ? 2.0f : 1.15f) * scale;

                if (!field.IsClearOfRoad(p, half + 5.0f + rad)) continue;
                if (!field.IsClearOfShortcut(p, 6.5f + rad)) continue;
                if (!HasSpace(placedBig, p.x, p.z, rad * 0.82f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                if (bigCluster)
                {
                    var go = PlaceSceneryMesh("ChocolateRock", shadowTr,
                        SceneryMeshes.BoulderCluster(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(scale, scale * Random.Range(0.85f, 1.15f), scale), castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.72f, 0f), new Vector3(2.4f, 1.45f, 2.2f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, rad));
                }
                else if (k < 4)
                {
                    var go = PlaceSceneryMesh("ChocolateRock", shadowTr,
                        SceneryMeshes.Rock(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(scale, scale * Random.Range(0.75f, 1.15f), scale), castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.48f, 0f), new Vector3(1.45f, 0.95f, 1.35f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, rad));
                }
                else
                {
                    PlaceSceneryMesh("SmallRock", detailTr, SceneryMeshes.SmallRock(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(scale, scale * 0.75f, scale), castShadows: false);
                }
                spawned++;
            }

            if (spawned > 0)
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 2.0f, 11.5f, 2, 4);
        }

        // -----------------------------------------------------------------------------
        //  5. CACTUS GROVES OF 4-8 (sage-green saguaros with open sand between groves)
        // -----------------------------------------------------------------------------

        static void PlaceSaguaroClusters(Transform shadowTr, Transform detailTr, Material mat, float half,
                                         List<Vector3> centers, List<Vector3> rights,
                                         TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;

            // Iconic foreground-midground saguaro groves framing the three chase camera sightlines.
            int[] heroWaypoints = { 16 % n, 64 % n, 114 % n };
            for (int h = 0; h < heroWaypoints.Length; h++)
            {
                int wp = heroWaypoints[h];
                float side = (h % 2 == 0) ? -1f : 1f;
                Vector3 anchor = centers[wp] + rights[wp] * (side * (half + 11.5f));
                SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, anchor, field, placedBig, minCount: 4, maxCount: 6);
            }

            // Clustered midground cactus groves of 4-8 with open desert sand left between groves.
            int step = Mathf.Max(14, n / 16);
            for (int i = 5; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float density = SceneryNoise.Value2D(i * 0.085f + side * 7.1f, worldSeed * 0.001f, worldSeed);
                    if (density < 0.45f || Random.value > 0.62f) continue;

                    float dist = Random.Range(12f, 68f);
                    Vector3 center = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(center, half + 8.5f)) continue;
                    if (!HasSpace(placedBig, center.x, center.z, 4.5f)) continue;

                    SpawnSaguaroGrovesAt(shadowTr, detailTr, mat, half, center, field, placedBig, minCount: 4, maxCount: 8);
                }
            }
        }

        static void SpawnSaguaroGrovesAt(Transform shadowTr, Transform detailTr, Material mat, float half,
                                         Vector3 clusterCenter, TrackField field, List<PlacedFootprint> placedBig,
                                         int minCount, int maxCount)
        {
            int count = Random.Range(minCount, maxCount + 1);
            int spawned = 0;

            for (int k = 0; k < count; k++)
            {
                Vector2 jitter = k == 0
                    ? Vector2.zero
                    : Random.insideUnitCircle * Random.Range(3.2f, 13.5f);
                Vector3 p = clusterCenter + new Vector3(jitter.x, 0f, jitter.y);

                if (!field.IsClearOfRoad(p, half + 5.2f)) continue;
                if (!field.IsClearOfShortcut(p, 7f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 2.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                int variant = k < 2 ? Random.Range(0, 2) : Random.Range(0, 4);
                float scale = k == 0 ? Random.Range(1.02f, 1.30f) : Random.Range(0.74f, 1.12f);

                var cactusGo = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.Saguaro(variant), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * scale, castShadows: true);
                AddSimpleCapsuleCollider(cactusGo, new Vector3(0f, 2.3f, 0f), 0.42f, 4.6f);
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.8f * scale));
                spawned++;
            }

            if (spawned > 0)
            {
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, clusterCenter, 1.8f, 10.5f, 2, 4);

                // Companion prickly pear or barrel cactus inside the grove.
                Vector3 cp = clusterCenter + new Vector3(Random.Range(-5.5f, 5.5f), 0f, Random.Range(-5.5f, 5.5f));
                if (field.IsClearOfRoad(cp, half + 4.4f) && HasSpace(placedBig, cp.x, cp.z, 1.0f))
                {
                    cp.y = field.SampleVisualY(cp.x, cp.z);
                    if (Random.value < 0.55f)
                    {
                        float s = Random.Range(0.95f, 1.45f);
                        PlaceSceneryMesh("PricklyPear", shadowTr, SceneryMeshes.PricklyPear(Random.Range(0, 3)),
                            mat, cp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, true);
                    }
                    else
                    {
                        float s = Random.Range(0.85f, 1.35f);
                        var barrel = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.BarrelCactus(Random.Range(0, 3)),
                            mat, cp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, true);
                        AddSimpleCapsuleCollider(barrel, new Vector3(0f, 0.45f, 0f), 0.46f, 0.95f);
                        placedBig.Add(new PlacedFootprint(cp.x, cp.z, 0.9f * s));
                    }
                }
            }
        }

        static void PlaceDeadTrees(Transform shadowTr, Transform detailTr, Material mat, float half,
                                   List<Vector3> centers, List<Vector3> rights,
                                   TrackField field, List<PlacedFootprint> placedBig)
        {
            int n = centers.Count;
            int step = Mathf.Max(18, n / 15);

            for (int i = 9; i < n; i += step)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                if (Random.value > 0.70f) continue;

                float dist = Random.Range(14f, 64f);
                Vector3 p = centers[i] + rights[i] * (side * (half + dist));
                if (!field.IsClearOfRoad(p, half + 7f)) continue;
                if (!field.IsClearOfShortcut(p, 8f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 3.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                float scale = Random.Range(0.92f, 1.42f);
                var treeGo = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.DeadTree(Random.Range(0, 3)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * scale, castShadows: true);
                AddSimpleCapsuleCollider(treeGo, new Vector3(0f, 1.8f, 0f), 0.42f, 3.6f);
                placedBig.Add(new PlacedFootprint(p.x, p.z, 2.5f * scale));

                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.8f, 4.0f, 1, 2);
            }
        }

        // -----------------------------------------------------------------------------
        //  6. DENSE 0-15 m ROADSIDE VERGE (rocks, clumped shrubs & grass, prickly pear,
        //     small cairns, weathered cart wheels, wooden sign posts)
        // -----------------------------------------------------------------------------

        static void PlaceRoadsideVerge(Transform shadowTr, Transform detailTr, Material mat, float half,
                                       List<Vector3> centers, List<Vector3> rights,
                                       TrackField field, List<PlacedFootprint> placedBig, int worldSeed)
        {
            int n = centers.Count;

            // ---- A. Dense organic verge clumps (0-15 m outside walls -> half + 2.8 .. half + 17.0 m) ----
            const int step = 3; // every ~9 m along BOTH sides, with organic clustering pockets
            for (int i = 0; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float patch = SceneryNoise.Value2D(i * 0.15f + side * 11.3f, 5.7f, worldSeed + 313);
                    if (patch < 0.24f || Random.value > 0.78f) continue;

                    // Biased toward near-wall verge (1-6 m outside wall) and outer verge (6-15 m outside wall).
                    float vergeOff = Random.value < 0.58f
                        ? Random.Range(3.2f, 8.2f)
                        : Random.Range(8.2f, 16.8f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + vergeOff));
                    if (!field.IsClearOfRoad(anchor, half + 3.2f)) continue;
                    if (!field.IsClearOfShortcut(anchor, 5.5f)) continue;

                    // 1-2 angular verge rocks (small rocks stay non-solid low-tri detail; >1 m rocks get solid BoxCollider).
                    int rocks = Random.value < 0.74f ? Random.Range(1, 3) : 0;
                    for (int r = 0; r < rocks; r++)
                    {
                        Vector3 rp = anchor + new Vector3(Random.Range(-2.4f, 2.4f), 0f, Random.Range(-2.4f, 2.4f));
                        float s = Random.Range(0.36f, 1.28f);
                        bool solid = s > 0.62f;
                        if (!field.IsClearOfRoad(rp, half + (solid ? 3.8f + s * 0.9f : 3.0f))) continue;
                        if (solid && !HasSpace(placedBig, rp.x, rp.z, s * 0.95f)) continue;

                        rp.y = field.SampleVisualY(rp.x, rp.z);
                        Mesh rockMesh = solid ? SceneryMeshes.Rock(Random.Range(0, 4)) : SceneryMeshes.SmallRock(Random.Range(0, 4));
                        var rockGo = PlaceSceneryMesh(solid ? "ChocolateRock" : "SmallRock",
                            solid ? shadowTr : detailTr, rockMesh, mat,
                            rp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                            new Vector3(s, s * Random.Range(0.72f, 1.12f), s), castShadows: solid);
                        if (solid)
                        {
                            AddSimpleBoxCollider(rockGo, new Vector3(0f, 0.48f, 0f), new Vector3(1.45f, 0.95f, 1.35f));
                            placedBig.Add(new PlacedFootprint(rp.x, rp.z, s * 0.95f));
                        }
                    }

                    // Clumped olive & grey-green shrubs + dry straw grass tufts.
                    int shrubs = Random.value < 0.78f ? Random.Range(1, 3) : 0;
                    int grasses = Random.Range(2, 5);
                    ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, anchor, 0.35f, 3.8f, shrubs, grasses);

                    // Foreground plant accents: prickly pear, barrel cactus, or tumbleweed.
                    float accent = Random.value;
                    if (accent < 0.22f)
                    {
                        Vector3 pp = anchor + new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-2.2f, 2.2f));
                        if (field.IsClearOfRoad(pp, half + 3.6f) && HasSpace(placedBig, pp.x, pp.z, 0.8f))
                        {
                            pp.y = field.SampleVisualY(pp.x, pp.z);
                            float s = Random.Range(0.90f, 1.40f);
                            PlaceSceneryMesh("PricklyPear", shadowTr, SceneryMeshes.PricklyPear(Random.Range(0, 3)),
                                mat, pp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, castShadows: true);
                        }
                    }
                    else if (accent < 0.31f)
                    {
                        Vector3 bp = anchor + new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-2.2f, 2.2f));
                        if (field.IsClearOfRoad(bp, half + 3.9f) && HasSpace(placedBig, bp.x, bp.z, 0.9f))
                        {
                            bp.y = field.SampleVisualY(bp.x, bp.z);
                            float s = Random.Range(0.85f, 1.30f);
                            var barrel = PlaceSceneryMesh("Trunk", shadowTr, SceneryMeshes.BarrelCactus(Random.Range(0, 3)),
                                mat, bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * s, true);
                            AddSimpleCapsuleCollider(barrel, new Vector3(0f, 0.45f, 0f), 0.45f, 0.92f);
                            placedBig.Add(new PlacedFootprint(bp.x, bp.z, 0.85f * s));
                        }
                    }
                    else if (accent < 0.40f)
                    {
                        Vector3 tp = anchor + new Vector3(Random.Range(-2.8f, 2.8f), 0f, Random.Range(-2.8f, 2.8f));
                        if (field.IsClearOfRoad(tp, half + 3.2f))
                        {
                            tp.y = field.SampleVisualY(tp.x, tp.z);
                            PlaceSceneryMesh("Tumbleweed", detailTr, SceneryMeshes.Tumbleweed(Random.Range(0, 3)),
                                mat, tp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                Vector3.one * Random.Range(0.78f, 1.22f), castShadows: false);
                        }
                    }
                }
            }

            // ---- B. Small stone cairns (~16 per lap, 2-10 m outside walls) ----
            int cairnStep = Mathf.Max(14, n / 16);
            for (int i = 14; i < n; i += cairnStep)
            {
                float side = ((i / cairnStep) % 2 == 0) ? -1f : 1f;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(4.2f, 10.5f)));
                if (!field.IsClearOfRoad(p, half + 3.8f) || !field.IsClearOfShortcut(p, 6f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 1.1f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                float sc = Random.Range(0.90f, 1.35f);
                var cairnGo = PlaceSceneryMesh("ChocolateRock", shadowTr, SceneryMeshes.Cairn(Random.Range(0, 3)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                AddSimpleBoxCollider(cairnGo, new Vector3(0f, 0.50f, 0f), new Vector3(0.85f, 1.00f, 0.85f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.0f * sc));
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.5f, 2.2f, 0, 2);
            }

            // ---- C. Old weathered cart wheels (~9 per lap, leaning casually near verge boulders/fences) ----
            int wheelStep = Mathf.Max(22, n / 9);
            for (int i = 15; i < n; i += wheelStep)
            {
                float side = ((i / wheelStep) % 2 == 0) ? 1f : -1f;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(4.0f, 8.8f)));
                if (!field.IsClearOfRoad(p, half + 3.8f) || !field.IsClearOfShortcut(p, 6f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 1.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                float yaw = Random.Range(0f, 360f);
                float lean = Random.Range(20f, 34f);
                Quaternion rot = Quaternion.Euler(lean, yaw, Random.Range(-6f, 6f));
                float sc = Random.Range(0.95f, 1.22f);

                var wheelGo = PlaceSceneryMesh("CartWheel", shadowTr, SceneryMeshes.CartWheel((i / wheelStep) % 2), mat,
                    p, rot, Vector3.one * sc, castShadows: true);
                AddSimpleBoxCollider(wheelGo, new Vector3(0f, 0.55f, 0f), new Vector3(1.15f, 1.15f, 0.35f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.1f * sc));

                // Tuck a small backing stone & grass behind the leaning wheel so it looks naturally propped.
                Vector3 back = p - (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward) * 0.45f;
                if (field.IsClearOfRoad(back, half + 3.3f))
                {
                    back.y = field.SampleVisualY(back.x, back.z);
                    PlaceSceneryMesh("SmallRock", detailTr, SceneryMeshes.SmallRock(Random.Range(0, 4)), mat,
                        back, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(0.55f, 0.45f, 0.55f), castShadows: false);
                }
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.5f, 2.0f, 0, 2);
            }

            // ---- D. Wooden ranch sign posts (~11 per lap, 2-6 m outside walls angled toward racers) ----
            int signStep = Mathf.Max(20, n / 11);
            for (int i = 17; i < n; i += signStep)
            {
                float side = ((i / signStep) % 2 == 0) ? 1f : -1f;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(3.9f, 7.2f)));
                if (!field.IsClearOfRoad(p, half + 3.6f) || !field.IsClearOfShortcut(p, 6f)) continue;
                if (!HasSpace(placedBig, p.x, p.z, 1.0f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up)
                               * Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);
                float sc = Random.Range(0.95f, 1.18f);

                var signGo = PlaceSceneryMesh("SignPost", shadowTr, SceneryMeshes.SignPost((i / signStep) % 2), mat,
                    p, rot, Vector3.one * sc, castShadows: true);
                AddSimpleBoxCollider(signGo, new Vector3(0f, 1.05f, 0f), new Vector3(0.32f, 2.10f, 0.32f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 0.9f * sc));
                ScatterGroundDetailAround(shadowTr, detailTr, mat, field, half, p, 0.3f, 1.8f, 0, 2);
            }
        }

        static void ScatterGroundDetailAround(Transform shadowTr, Transform detailTr, Material mat,
                                              TrackField field, float half, Vector3 center,
                                              float minR, float maxR, int shrubCount, int grassCount)
        {
            for (int s = 0; s < shrubCount; s++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float rad = Random.Range(minR, maxR);
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                if (!field.IsClearOfRoad(p, half + 3.1f) || !field.IsClearOfShortcut(p, 5f)) continue;
                p.y = field.SampleVisualY(p.x, p.z);
                float sc = Random.Range(0.78f, 1.38f);
                PlaceSceneryMesh("Shrub", shadowTr, SceneryMeshes.Shrub(Random.Range(0, 4)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(sc, sc * Random.Range(0.82f, 1.15f), sc), castShadows: true);
            }

            for (int g = 0; g < grassCount; g++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float rad = Random.Range(minR * 0.5f, maxR * 1.1f);
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                if (!field.IsClearOfRoad(p, half + 2.9f) || !field.IsClearOfShortcut(p, 4.5f)) continue;
                p.y = field.SampleVisualY(p.x, p.z);
                float sc = Random.Range(0.88f, 1.55f);
                PlaceSceneryMesh("GrassTuft", detailTr, SceneryMeshes.GrassTuft(Random.Range(0, 3)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(sc, sc * Random.Range(0.85f, 1.25f), sc), castShadows: false);
            }
        }
    }
}
