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
                case TrackTheme.Riverside: Riverside(root, def, centers, rights); break;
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
            if (LookSettings.Current != LookTier.Classic)
            {
                GlacierVolcanoDecorator.DecorateVolcano(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                DunesBeachDecorator.DecorateDunes(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                GreenWorldDecorator.DecorateForest(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                GlacierVolcanoDecorator.DecorateGlacier(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                DunesBeachDecorator.DecorateBeach(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                GreenWorldDecorator.DecorateSwamp(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                NeonMineDecorator.DecorateNeonCity(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                NeonMineDecorator.DecorateMine(root, def, centers, rights);
                return;
            }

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
            if (LookSettings.Current != LookTier.Classic)
            {
                GreenWorldDecorator.DecorateFarm(root, def, centers, rights);
                return;
            }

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
                float xMul = Random.Range(0.84f, 1.12f);
                float zMul = Random.Range(0.76f, 1.04f);
                var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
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
                float xMul = Random.Range(0.84f, 1.12f);
                float zMul = Random.Range(0.74f, 1.04f);
                var go = PlaceSceneryMesh("MesaButte", shadowTr, SceneryMeshes.Butte(Random.Range(0, 4)), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                    new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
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
                    float xMul = Random.Range(0.85f, 1.18f);
                    float zMul = Random.Range(0.72f, 1.06f);
                    var mesaGo = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                        p, rot, new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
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
                        float xMul = Random.Range(0.84f, 1.14f);
                        float zMul = Random.Range(0.74f, 1.04f);
                        var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                            p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                            new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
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
                    float xMul = Random.Range(0.84f, 1.14f);
                    float zMul = Random.Range(0.74f, 1.04f);
                    var go = PlaceSceneryMesh("MesaButte", shadowTr, mesh, mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                        new Vector3(xzScale * xMul, yScale, xzScale * zMul), castShadows: true);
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

        // =============================================================================
        //  TIGRIS RIVERSIDE — old Baghdad riverbank, yellow-brick houses, shanasheel,
        //  6-arch bridge, date palms, gufa & balam boats, bustling old-town markets
        // =============================================================================

        static void Riverside(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (LookSettings.Current == LookTier.Classic)
            {
                RiversideClassic(root, def, centers, rights);
                return;
            }

            RiversideStylized(root, def, centers, rights);
        }

        /// <summary>Simple primitive fallback for Classic tier so Classic keeps working cleanly.</summary>
        static void RiversideClassic(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            var brick = MatFactory.Solid(new Color(0.84f, 0.70f, 0.44f), 0.12f);
            var wood = MatFactory.Solid(new Color(0.32f, 0.20f, 0.12f), 0.18f);
            var trunk = MatFactory.Solid(new Color(0.54f, 0.40f, 0.25f), 0.12f);
            var frond = MatFactory.Solid(new Color(0.24f, 0.56f, 0.24f), 0.12f);
            var river = MatFactory.Solid(new Color(0.16f, 0.46f, 0.52f), 0.80f, 0.10f);
            var awning = MatFactory.Solid(new Color(0.78f, 0.26f, 0.20f), 0.15f);
            var reed = MatFactory.Solid(new Color(0.66f, 0.52f, 0.32f), 0.15f);

            // Flat Tigris water strip south of the embankment, clear of the road.
            Build.Part("RiverWater", PrimitiveType.Cube, root,
                new Vector3(40f, 0.02f, -128f), new Vector3(560f, 0.08f, 114f), river);

            // Simple 5-pier yellow-brick bridge spanning the river.
            for (int p = 0; p < 5; p++)
            {
                float bz = -78f - p * 24f;
                Build.Part("BridgePier", PrimitiveType.Cube, root,
                    new Vector3(170f, 3.2f, bz), new Vector3(7f, 6.4f, 3.5f), brick, Vector3.zero, true);
            }
            Build.Part("BridgeDeck", PrimitiveType.Cube, root,
                new Vector3(170f, 6.8f, -126f), new Vector3(7.6f, 1.2f, 108f), brick);

            // A few primitive gufas on the water.
            for (int g = 0; g < 6; g++)
            {
                float gx = -60f + g * 46f;
                float gz = -88f - (g % 3) * 18f;
                Build.Part("Gufa", PrimitiveType.Cylinder, root,
                    new Vector3(gx, 0.35f, gz), new Vector3(3.0f, 0.35f, 3.0f), reed);
            }

            // Simple primitive Baghdadi houses with dark shanasheel boxes along the town sides.
            Scatter(root, def, centers, rights, 6, 0.72f, 9f, 22f, (p, side) =>
            {
                if (p.z < RiversideLayout.NearBankZ(p.x) + 4f) return;
                if (!TrackDecorator.ClearOfRoad(centers, p, def.Width * 0.5f + 7.5f)) return;
                float w = Random.Range(7.5f, 11f);
                float h = Random.Range(6.5f, 10.5f);
                Build.Part("BaghdadiHouse", PrimitiveType.Cube, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(w, h, 8f), brick, Vector3.zero, true);
                Build.Part("Shanasheel", PrimitiveType.Cube, root, p + Vector3.up * (h * 0.65f) + Vector3.forward * 4.4f,
                    new Vector3(w * 0.55f, 2.2f, 1.2f), wood);
            });

            // Primitive date palms.
            Scatter(root, def, centers, rights, 5, 0.55f, 4f, 18f, (p, side) =>
            {
                if (p.z < RiversideLayout.NearBankZ(p.x) - 1f && p.z > RiversideLayout.FarBankZ(p.x) + 2f) return;
                float h = Random.Range(7f, 10.5f);
                Build.Part("Trunk", PrimitiveType.Cylinder, root, p + Vector3.up * (h * 0.5f),
                    new Vector3(0.55f, h * 0.5f, 0.55f), trunk, Vector3.zero, true);
                for (int f = 0; f < 5; f++)
                {
                    float a = f * 72f;
                    Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    Build.Part("Frond", PrimitiveType.Cube, root, p + Vector3.up * (h + 0.1f) + dir * 1.6f,
                        new Vector3(0.85f, 0.12f, 3.2f), frond, new Vector3(-20f, a, 0f));
                }
            });

            // A handful of primitive market stalls outside the walls.
            Scatter(root, def, centers, rights, 9, 0.45f, 4.5f, 7.5f, (p, side) =>
            {
                if (p.z < RiversideLayout.NearBankZ(p.x) + 3f) return;
                Build.Part("MarketStall", PrimitiveType.Cube, root, p + Vector3.up * 0.6f,
                    new Vector3(3.0f, 1.2f, 1.8f), wood, Vector3.zero, true);
                Build.Part("Awning", PrimitiveType.Cube, root, p + Vector3.up * 2.5f,
                    new Vector3(3.4f, 0.16f, 2.2f), awning, new Vector3(12f, 0f, 0f));
            });
        }

        struct OpenSquareSpot
        {
            public Vector3 Center;
            public Vector3 FaceRoad;
            public Vector3 Along;
        }

        static void RiversideStylized(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            float half = def.Width * 0.5f;
            TrackField field = GetOrBuildField(def, centers);
            Material mat = MatFactory.Scenery(Color.white, 0f);

            var shadowRoot = Build.Empty("RiversideProps_Shadow", root);
            var detailRoot = Build.Empty("RiversideProps_Detail", root);
            Transform shadowTr = shadowRoot.transform;
            Transform detailTr = detailRoot.transform;

            var placedBig = new List<PlacedFootprint>(520);
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 77) ^ 0x7165;

            // ---- 1. WARM STONE-PAVED ROAD WITH DARKER JOINTS & BRICK KERBS (physics & Road collider intact) ----
            BuildRiversideStoneRoadAndKerbs(root, detailTr, mat, centers, worldSeed);

            // ---- 2. COURSED BRICK LANE WALLS WITH PILLARS & STONE CAPS + EMBANKMENT IRON RAILING & STEPS ----
            float[] stepTargetXs;
            BuildRiversideWallsAndEmbankment(root, shadowTr, mat, half, centers, rights, field, worldSeed, out stepTargetXs);

            // ---- 3. WIDE TEAL-BLUE TIGRIS RIVER SURFACE (MatFactory.Solid, high smoothness) ----
            BuildTigrisRiverSurface(root, field);

            // ---- 4. HERO LANDMARK: 6-ARCH YELLOW-BRICK BRIDGE SPANNING THE TIGRIS ----
            Vector3[] pierWorldPositions;
            Vector3 bridgeFlowDir;
            PlaceArchedBridgeLandmark(shadowTr, mat, placedBig, out pierWorldPositions, out bridgeFlowDir);

            // ---- 5. DENSE BAGHDADI TERRACES, COURTYARD WALL GAPS, OPEN SQUARES, COURTYARD BLOCKS & FAR BANK ----
            var courtyardPalmSpots = new List<Vector3>(120);
            var openSquares = new List<OpenSquareSpot>(8);
            PlaceBaghdadiTown(shadowTr, mat, half, centers, rights, field, placedBig, courtyardPalmSpots, openSquares, worldSeed);

            // ---- 6. TIGRIS BOATS (GUFAS & BALAMS) + WATER EDGE SHALLOWS & PIER/BOAT RIPPLE PATCHES ----
            Vector4[] gufaPosRadius;
            Vector4[] balamPosYaw;
            PlaceRiverBoats(shadowTr, mat, out gufaPosRadius, out balamPosYaw);
            BuildRiversideWaterDetails(detailTr, mat, field, stepTargetXs, pierWorldPositions, bridgeFlowDir, gufaPosRadius, balamPosYaw);

            // ---- 7. MARKET & STREET LIFE CLUSTERS RIGHT BEHIND LANE WALLS (stalls, tea, carts, crates, plants, lamps) ----
            // Placed before courtyard palm filler so prime bazaar clusters are never blocked by stray props.
            PlaceMarketAndStreetLife(shadowTr, detailTr, mat, half, centers, rights, field, placedBig, openSquares, worldSeed);

            // ---- 8. DATE PALM GROVES (embankment, behind courtyard walls, inside courtyards, squares & far bank) ----
            PlaceDatePalmGroves(shadowTr, mat, half, field, placedBig, courtyardPalmSpots, openSquares, worldSeed);

            // ---- 9. HAZY FAR SKYLINE (flat-roofed houses & palm silhouettes, no domes/minarets) ----
            SceneryHorizon.Build(root, def, field, mat);

            // ---- 10. STATIC BATCHING: collapse all shared SceneryLit props into minimal draw calls ----
            if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
            if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);
        }

        // -----------------------------------------------------------------------------
        //  1. WARM STONE-PAVED ROAD (VERTEX-COLOURED JOINTS) & WEATHERED BRICK KERBS
        // -----------------------------------------------------------------------------

        static void BuildRiversideStoneRoadAndKerbs(Transform sceneryRoot, Transform detailTr, Material mat,
                                                    List<Vector3> centers, int worldSeed)
        {
            if (sceneryRoot == null || sceneryRoot.parent == null) return;
            Transform surfacesTr = sceneryRoot.parent.Find("Surfaces");
            if (surfacesTr == null) return;

            Transform roadTr = surfacesTr.Find("Road");
            if (roadTr == null) return;
            var roadMf = roadTr.GetComponent<MeshFilter>();
            if (roadMf == null || roadMf.sharedMesh == null) return;

            int n = centers.Count;
            Vector3[] verts = roadMf.sharedMesh.vertices;
            if (verts == null || verts.Length != n * 2) return;

            var roadLeft = new Vector3[n];
            var roadRight = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                roadLeft[i] = verts[i * 2];
                roadRight[i] = verts[i * 2 + 1];
            }

            // Hide only the monochrome Road / Curb MeshRenderers — keep Road's MeshFilter & MeshCollider
            // 100% untouched so Asphalt physics and PhysicsAudit's fold check work unchanged!
            var roadMr = roadTr.GetComponent<MeshRenderer>();
            if (roadMr != null) roadMr.enabled = false;

            Transform curbA = surfacesTr.Find("Curb_A");
            if (curbA != null)
            {
                var mr = curbA.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
            Transform curbB = surfacesTr.Find("Curb_B");
            if (curbB != null)
            {
                var mr = curbB.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }

            Mesh stoneRoadMesh = RiversideMeshes.BuildStoneRoadMesh(roadLeft, roadRight, worldSeed);
            PlaceSceneryMesh("RiversideStoneRoad", detailTr, stoneRoadMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

            Mesh brickKerbMesh = RiversideMeshes.BuildBrickKerbsMesh(roadLeft, roadRight, worldSeed + 131);
            PlaceSceneryMesh("RiversideBrickKerbs", detailTr, brickKerbMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
        }

        // -----------------------------------------------------------------------------
        //  2. COURSED BRICK LANE WALLS WITH PILLARS & STONE CAPS + EMBANKMENT IRON RAILING
        // -----------------------------------------------------------------------------

        static void BuildRiversideWallsAndEmbankment(Transform sceneryRoot, Transform shadowTr, Material mat,
                                                     float half, List<Vector3> centers, List<Vector3> rights,
                                                     TrackField field, int worldSeed, out float[] stepTargetXs)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var wallBuilder = new SceneryMeshBuilder();

            Color[] brickTints =
            {
                new Color(0.845f, 0.710f, 0.455f), // warm Baghdadi honey brick
                new Color(0.790f, 0.630f, 0.390f), // warm ochre brick
                new Color(0.750f, 0.575f, 0.365f), // toasted tan brick
                new Color(0.875f, 0.775f, 0.560f), // pale buff brick
                new Color(0.815f, 0.670f, 0.435f)  // weathered straw-ochre brick
            };
            Color capSun     = new Color(0.925f, 0.855f, 0.700f);
            Color capSide    = new Color(0.855f, 0.760f, 0.575f);
            Color capAlt     = new Color(0.895f, 0.815f, 0.640f);
            Color mortarTint = new Color(0.565f, 0.445f, 0.285f);
            Color dampWall   = new Color(0.475f, 0.390f, 0.270f);
            Color dampQuay   = new Color(0.385f, 0.345f, 0.265f);
            Color ironPost   = new Color(0.155f, 0.160f, 0.170f);
            Color ironMid    = new Color(0.220f, 0.225f, 0.240f);
            Color ironTop    = new Color(0.320f, 0.330f, 0.350f);

            stepTargetXs = new[] { -56f, 18f, 84f, 142f };
            var stepPlaced = new bool[stepTargetXs.Length];

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;

                // Step by 2 waypoints (~6 m) with internal 3 m masonry subdivision & pillars every 6 m.
                const int wallStep = 2;
                for (int i = 0; i < n; i += wallStep)
                {
                    int iNext = (i + wallStep < n) ? (i + wallStep) : 0;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.75f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;

                    int iMid = (i + wallStep / 2) % n;
                    Vector3 outDir = mid - centers[iMid];
                    outDir.y = 0f;
                    if (outDir.sqrMagnitude < 0.01f) outDir = rights[iMid] * sideSign;
                    outDir.Normalize();

                    int bSeed = worldSeed + sideIdx * 10007 + i * 79;
                    Color brickA = brickTints[ModHash(bSeed, brickTints.Length)];
                    Color brickB = brickTints[ModHash(bSeed + 37, brickTints.Length)];
                    Color brickAO = Color.Lerp(brickA, dampWall, 0.65f);

                    bool isRiverEdge = (sideSign > 0) && RiversideLayout.IsEmbankmentZone(mid.x, mid.z);

                    if (isRiverEdge)
                    {
                        // A. Coursed brick embankment low curb wall + overhanging stone capstone.
                        Vector3 wallPos = mid + outDir * 0.36f;
                        float baseY = mid.y - 0.35f;
                        float capBotY = mid.y + 0.62f;
                        AddCoursedWallRun(wallBuilder, wallPos, fwd, outDir, 0.34f, baseY, capBotY, segLen * 0.51f,
                            brickA, brickB, mortarTint, dampWall, courses: 2);
                        // Overhanging pale sandstone capstone (2 stone slabs across the 6 m bay).
                        AddCapstonePair(wallBuilder, wallPos, fwd, 0.41f, capBotY - 0.01f, capBotY + 0.17f,
                            segLen * 0.515f, capSide, capSun, capAlt);

                        // B. Deep vertical brick quay wall dropping into the Tigris with wet waterline band.
                        Vector3 quayPos = mid + outDir * 1.48f;
                        wallBuilder.AddStoneBlock(
                            new Vector3(quayPos.x, -2.65f, quayPos.z), fwd,
                            halfWidth: 0.88f, height: 2.59f, halfLength: segLen * 0.52f, topTaper: 0.99f,
                            sideCol: brickA, topCol: capSide, baseAOCol: dampQuay);

                        // C. Masonry embankment piers every 12 m + proper sturdy iron newel posts every 3 m!
                        int bayIndex = i / wallStep;
                        bool hasMasonryPier = (bayIndex % 2 == 0);
                        if (hasMasonryPier)
                        {
                            Vector3 pierPos = p0 + outDir * 0.38f;
                            wallBuilder.AddStoneBlock(
                                new Vector3(pierPos.x, mid.y - 0.28f, pierPos.z), fwd,
                                halfWidth: 0.42f, height: 1.76f, halfLength: 0.42f, topTaper: 0.96f,
                                sideCol: brickA, topCol: capSun, baseAOCol: brickAO);
                            wallBuilder.AddStoneBlock(
                                new Vector3(pierPos.x, mid.y + 1.47f, pierPos.z), fwd,
                                halfWidth: 0.49f, height: 0.15f, halfLength: 0.49f, topTaper: 0.88f,
                                sideCol: capSide, topCol: capSun, baseAOCol: brickA);
                        }
                        else
                        {
                            // Sturdy iron main post at the bay boundary between masonry piers (6 m spacing).
                            AddIronRailingPost(wallBuilder, p0 + outDir * 0.36f, fwd, mid.y + 0.78f, mid.y + 1.50f,
                                ironPost, ironMid, ironTop);
                        }

                        // Mid-bay iron post (so iron posts stand every 3 m along the entire riverfront!).
                        AddIronRailingPost(wallBuilder, wallPos, fwd, mid.y + 0.78f, mid.y + 1.48f,
                            ironPost, ironMid, ironTop);

                        // Bold wrought-iron top handrail + upper frieze rail + bottom rail (clearly readable!).
                        wallBuilder.AddStoneBlock(
                            new Vector3(wallPos.x, mid.y + 1.38f, wallPos.z), fwd,
                            halfWidth: 0.062f, height: 0.095f, halfLength: segLen * 0.505f, topTaper: 0.96f,
                            sideCol: ironMid, topCol: ironTop, baseAOCol: ironPost);
                        wallBuilder.AddStoneBlock(
                            new Vector3(wallPos.x, mid.y + 1.24f, wallPos.z), fwd,
                            halfWidth: 0.040f, height: 0.048f, halfLength: segLen * 0.505f, topTaper: 1.0f,
                            sideCol: ironPost, topCol: ironMid, baseAOCol: ironPost);
                        wallBuilder.AddStoneBlock(
                            new Vector3(wallPos.x, mid.y + 0.89f, wallPos.z), fwd,
                            halfWidth: 0.046f, height: 0.060f, halfLength: segLen * 0.505f, topTaper: 1.0f,
                            sideCol: ironPost, topCol: ironMid, baseAOCol: ironPost);

                        // 4 crisp vertical iron balusters flanking the mid-post (2 per 3 m sub-bay).
                        float[] balFracs = { 0.18f, 0.36f, 0.64f, 0.82f };
                        for (int bIdx = 0; bIdx < balFracs.Length; bIdx++)
                        {
                            Vector3 bp = Vector3.Lerp(p0, p1, balFracs[bIdx]) + outDir * 0.36f;
                            wallBuilder.AddStoneBlock(
                                new Vector3(bp.x, mid.y + 0.80f, bp.z), fwd,
                                halfWidth: 0.032f, height: 0.60f, halfLength: 0.032f, topTaper: 1.0f,
                                sideCol: ironPost, topCol: ironMid, baseAOCol: ironPost);
                        }

                        // D. Brick steps descending from the embankment down into the Tigris water.
                        for (int st = 0; st < stepTargetXs.Length; st++)
                        {
                            if (!stepPlaced[st] && Mathf.Abs(mid.x - stepTargetXs[st]) < 4.5f)
                            {
                                stepPlaced[st] = true;
                                AddEmbankmentSteps(wallBuilder, mid + outDir * 2.25f, fwd, outDir, brickA, capSun, dampQuay);
                            }
                        }
                    }
                    else
                    {
                        // Old-town roadside low brick wall: 3-course brick coursing, overhanging 2-slab stone capstone,
                        // and chunky small brick pillars with stone caps EVERY ~6 m!
                        float hVar = (SceneryNoise.Hash(bSeed, 1, 7) - 0.5f) * 0.04f;
                        Vector3 wallPos = mid + outDir * 0.38f;
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(wallPos.x, wallPos.z)) - 0.25f;
                        float wallTopY = mid.y + 0.72f + hVar;

                        AddCoursedWallRun(wallBuilder, wallPos, fwd, outDir, 0.34f, groundY, wallTopY, segLen * 0.51f,
                            brickA, brickB, mortarTint, dampWall, courses: 3);

                        // Individual pale sandstone capstone slabs with overhanging shadow lip.
                        AddCapstonePair(wallBuilder, wallPos, fwd, 0.42f, wallTopY - 0.01f, wallTopY + 0.17f,
                            segLen * 0.515f, capSide, capSun, capAlt);

                        // Small brick pillar with stone cap EVERY 6 m breaking up the low wall rhythm!
                        Vector3 pilPos = p0 + outDir * 0.39f;
                        float pilTopY = mid.y + 1.04f + ((i / wallStep) % 2 == 0 ? 0.06f : 0f);
                        wallBuilder.AddStoneBlock(
                            new Vector3(pilPos.x, groundY, pilPos.z), fwd,
                            halfWidth: 0.36f, height: Mathf.Max(0.6f, pilTopY - groundY),
                            halfLength: 0.36f, topTaper: 0.96f,
                            sideCol: brickA, topCol: capSide, baseAOCol: brickAO);
                        wallBuilder.AddStoneBlock(
                            new Vector3(pilPos.x, pilTopY - 0.01f, pilPos.z), fwd,
                            halfWidth: 0.44f, height: 0.14f,
                            halfLength: 0.44f, topTaper: 0.88f,
                            sideCol: capSide, topCol: capSun, baseAOCol: brickA);
                    }
                }
            }

            if (wallBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("RiversideWalls", shadowTr, wallBuilder.ToMesh("RiversideWalls"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        /// <summary>
        /// Emits a lean open-ended wall run split into 2 longitudinal masonry halves, with 2-3 crisp
        /// horizontal brick courses on the road-facing side and a single damp-to-brick face on the back.
        /// </summary>
        static void AddCoursedWallRun(SceneryMeshBuilder b, Vector3 center, Vector3 fwd, Vector3 outDir,
                                      float halfW, float botY, float topY, float halfLen,
                                      Color brickA, Color brickB, Color mortarCol, Color dampCol, int courses)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized; // Cross(up, f) = r, Cross(f, r) = up
            bool plusRFacesRoad = Vector3.Dot(outDir, r) < 0f;

            float h = Mathf.Max(0.35f, topY - botY);
            float cH = h / courses;

            // Split longitudinally into 2 hand-laid brick sections (rear half & front half) for masonry variety.
            for (int halfIdx = 0; halfIdx < 2; halfIdx++)
            {
                float z0 = halfIdx == 0 ? -halfLen : 0f;
                float z1 = halfIdx == 0 ? 0f : halfLen;
                Color baseCol = halfIdx == 0 ? brickA : brickB;

                // Road-facing side gets full horizontal brick-coursing strips with mortar darkening & damp base.
                for (int c = 0; c < courses; c++)
                {
                    float y0 = botY + c * cH;
                    float y1 = botY + (c + 1) * cH;

                    Color courseCol = (c == 0)
                        ? Color.Lerp(baseCol, dampCol, 0.52f)
                        : ((c % 2 == 1) ? Color.Lerp(baseCol, mortarCol, 0.22f) : baseCol);
                    Color colBot = (c == 0) ? dampCol : Color.Lerp(courseCol, mortarCol, 0.34f);
                    Color colTop = courseCol;

                    if (plusRFacesRoad)
                    {
                        Vector3 pR00 = center + r * halfW + f * z0 + Vector3.up * y0;
                        Vector3 pR01 = center + r * halfW + f * z0 + Vector3.up * y1;
                        Vector3 pR11 = center + r * halfW + f * z1 + Vector3.up * y1;
                        Vector3 pR10 = center + r * halfW + f * z1 + Vector3.up * y0;
                        b.AddFlatQuad(pR00, pR01, pR11, pR10, colBot, colTop, colTop, colBot);
                    }
                    else
                    {
                        Vector3 pL10 = center - r * halfW + f * z1 + Vector3.up * y0;
                        Vector3 pL11 = center - r * halfW + f * z1 + Vector3.up * y1;
                        Vector3 pL01 = center - r * halfW + f * z0 + Vector3.up * y1;
                        Vector3 pL00 = center - r * halfW + f * z0 + Vector3.up * y0;
                        b.AddFlatQuad(pL10, pL11, pL01, pL00, colBot, colTop, colTop, colBot);
                    }
                }

                // Away-from-road side gets a single lean damp-to-brick quad per half.
                if (plusRFacesRoad)
                {
                    Vector3 pL10 = center - r * halfW + f * z1 + Vector3.up * botY;
                    Vector3 pL11 = center - r * halfW + f * z1 + Vector3.up * topY;
                    Vector3 pL01 = center - r * halfW + f * z0 + Vector3.up * topY;
                    Vector3 pL00 = center - r * halfW + f * z0 + Vector3.up * botY;
                    b.AddFlatQuad(pL10, pL11, pL01, pL00, dampCol, baseCol, baseCol, dampCol);
                }
                else
                {
                    Vector3 pR00 = center + r * halfW + f * z0 + Vector3.up * botY;
                    Vector3 pR01 = center + r * halfW + f * z0 + Vector3.up * topY;
                    Vector3 pR11 = center + r * halfW + f * z1 + Vector3.up * topY;
                    Vector3 pR10 = center + r * halfW + f * z1 + Vector3.up * botY;
                    b.AddFlatQuad(pR00, pR01, pR11, pR10, dampCol, baseCol, baseCol, dampCol);
                }
            }
        }

        /// <summary>Emits 2 overhanging pale sandstone capstone slabs along a 6 m wall bay (open-ended lean trim).</summary>
        static void AddCapstonePair(SceneryMeshBuilder b, Vector3 center, Vector3 fwd,
                                    float halfW, float botY, float topY, float halfLen,
                                    Color sideCol, Color topA, Color topB)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            float topHW = halfW * 0.94f;
            Color lipShd = Palette.Darker(sideCol, 0.24f);

            for (int halfIdx = 0; halfIdx < 2; halfIdx++)
            {
                float z0 = halfIdx == 0 ? -halfLen : 0.02f;
                float z1 = halfIdx == 0 ? -0.02f : halfLen;
                Color tc = halfIdx == 0 ? topA : topB;

                Vector3 bL0 = center - r * halfW + f * z0 + Vector3.up * botY;
                Vector3 bL1 = center - r * halfW + f * z1 + Vector3.up * botY;
                Vector3 bR0 = center + r * halfW + f * z0 + Vector3.up * botY;
                Vector3 bR1 = center + r * halfW + f * z1 + Vector3.up * botY;

                Vector3 tL0 = center - r * topHW + f * z0 + Vector3.up * topY;
                Vector3 tL1 = center - r * topHW + f * z1 + Vector3.up * topY;
                Vector3 tR0 = center + r * topHW + f * z0 + Vector3.up * topY;
                Vector3 tR1 = center + r * topHW + f * z1 + Vector3.up * topY;

                // Top (+Y): tL0 -> tL1 -> tR1 -> tR0 (Cross(+f, +r) = +Y)
                b.AddFlatQuad(tL0, tL1, tR1, tR0, tc, tc, tc, tc);
                // +r side lip
                b.AddFlatQuad(bR0, tR0, tR1, bR1, lipShd, sideCol, sideCol, lipShd);
                // -r side lip
                b.AddFlatQuad(bL1, tL1, tL0, bL0, lipShd, sideCol, sideCol, lipShd);
            }
        }

        /// <summary>Sturdy wrought-iron embankment railing post with tapered shaft and finial cap (20 tris).</summary>
        static void AddIronRailingPost(SceneryMeshBuilder b, Vector3 pos, Vector3 fwd, float botY, float topY,
                                       Color ironDark, Color ironMid, Color ironTop)
        {
            b.AddStoneBlock(new Vector3(pos.x, botY - 0.02f, pos.z), fwd,
                halfWidth: 0.068f, height: Mathf.Max(0.30f, topY - botY - 0.05f), halfLength: 0.068f, topTaper: 0.84f,
                sideCol: ironMid, topCol: ironTop, baseAOCol: ironDark);
            b.AddStoneBlock(new Vector3(pos.x, topY - 0.07f, pos.z), fwd,
                halfWidth: 0.082f, height: 0.11f, halfLength: 0.082f, topTaper: 0.68f,
                sideCol: ironMid, topCol: ironTop, baseAOCol: ironDark);
        }

        static void AddEmbankmentSteps(SceneryMeshBuilder b, Vector3 quayEdge, Vector3 fwd, Vector3 outDir,
                                       Color brickCol, Color capCol, Color dampCol)
        {
            const int steps = 7;
            const float halfLen = 2.85f;
            const float stepDepth = 0.62f;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 cheekBase = quayEdge + fwd * (side * (halfLen + 0.34f)) + outDir * (steps * stepDepth * 0.46f);
                b.AddStoneBlock(new Vector3(cheekBase.x, -2.5f, cheekBase.z), outDir,
                    halfWidth: 0.34f, height: 2.35f, halfLength: steps * stepDepth * 0.50f, topTaper: 0.96f,
                    sideCol: brickCol, topCol: capCol, baseAOCol: dampCol);
            }

            for (int s = 0; s < steps; s++)
            {
                float topY = Mathf.Lerp(-0.14f, -1.96f, s / (float)(steps - 1));
                float outOff = (s + 0.5f) * stepDepth;
                Vector3 treadPos = quayEdge + outDir * outOff;
                Color topTint = s >= 5 ? dampCol : capCol;
                Color sideTint = s >= 4 ? dampCol : brickCol;
                b.AddStoneBlock(
                    new Vector3(treadPos.x, -2.55f, treadPos.z), fwd,
                    halfWidth: stepDepth * 0.54f, height: Mathf.Max(0.35f, topY + 2.55f),
                    halfLength: halfLen, topTaper: 0.99f,
                    sideCol: sideTint, topCol: topTint, baseAOCol: dampCol);
            }

            Color postWood = new Color(0.34f, 0.22f, 0.13f);
            Color postDark = new Color(0.20f, 0.13f, 0.08f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 mp = quayEdge + fwd * (side * (halfLen + 1.05f)) + outDir * 0.45f;
                b.AddStoneBlock(new Vector3(mp.x, -0.35f, mp.z), fwd,
                    halfWidth: 0.16f, height: 1.05f, halfLength: 0.16f, topTaper: 0.92f,
                    sideCol: postWood, topCol: capCol, baseAOCol: postDark);
            }
        }

        // -----------------------------------------------------------------------------
        //  3. TIGRIS RIVER WATER SURFACE + DECORATIVE BANK SHALLOWS & RIPPLE PATCHES
        // -----------------------------------------------------------------------------

        static void BuildTigrisRiverSurface(Transform sceneryRoot, TrackField field)
        {
            float xMin = field.TrackMin.x - 360f;
            float xMax = field.TrackMax.x + 360f;
            Mesh waterMesh = RiversideMeshes.BuildRiverSurfaceMesh(xMin, xMax);

            Material waterMat = MatFactory.Solid(new Color(0.155f, 0.435f, 0.485f), smoothness: 0.88f, metallic: 0.12f);
            var riverGo = Build.MeshObject("TigrisRiver", sceneryRoot, waterMesh, waterMat, addCollider: false);
            riverGo.isStatic = true;
            var mr = riverGo.GetComponent<MeshRenderer>();
            if (mr != null)
                mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void BuildRiversideWaterDetails(Transform detailTr, Material mat, TrackField field,
                                               float[] stepXs, Vector3[] pierWorldPositions, Vector3 bridgeFlowDir,
                                               Vector4[] gufaPosRadius, Vector4[] balamPosYaw)
        {
            float xMin = field.TrackMin.x - 120f;
            float xMax = field.TrackMax.x + 120f;
            Mesh detailsMesh = RiversideMeshes.BuildWaterDetailsMesh(
                xMin, xMax, stepXs, pierWorldPositions, bridgeFlowDir, gufaPosRadius, balamPosYaw);
            PlaceSceneryMesh("RiversideWaterDetails", detailTr, detailsMesh, mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
        }

        // -----------------------------------------------------------------------------
        //  4. LANDMARK: 6-ARCH YELLOW-BRICK BRIDGE SPANNING THE TIGRIS
        // -----------------------------------------------------------------------------

        static void PlaceArchedBridgeLandmark(Transform shadowTr, Material mat, List<PlacedFootprint> placedBig,
                                              out Vector3[] pierWorldPositions, out Vector3 bridgeFlowDir)
        {
            Vector3 nearEnd = new Vector3(150f, 0f, RiversideLayout.NearBankZ(150f) - 2.8f);
            Vector3 farEnd  = new Vector3(194f, 0f, RiversideLayout.FarBankZ(194f) - 2.0f);
            Vector3 mid = (nearEnd + farEnd) * 0.5f;
            Vector3 spanVec = farEnd - nearEnd;
            float spanLen = spanVec.magnitude;
            Quaternion bridgeRot = Quaternion.LookRotation(spanVec.normalized, Vector3.up);
            float zScale = spanLen / RiversideMeshes.BridgeSpan;
            bridgeFlowDir = bridgeRot * Vector3.right;

            var bridgeGo = PlaceSceneryMesh("ArchedBridge", shadowTr, RiversideMeshes.ArchedBridge(), mat,
                mid, bridgeRot, new Vector3(1f, 1f, zScale), castShadows: true);

            float[] pierZs = RiversideMeshes.BridgePierLocalZs;
            pierWorldPositions = new Vector3[pierZs.Length];
            for (int p = 0; p < pierZs.Length; p++)
            {
                bool isEnd = (p == 0 || p == pierZs.Length - 1);
                var pierGo = new GameObject("BridgePier");
                pierGo.transform.SetParent(bridgeGo.transform, false);
                pierGo.transform.localPosition = new Vector3(0f, 2.2f, pierZs[p]);
                pierGo.isStatic = true;
                AddSimpleBoxCollider(pierGo, Vector3.zero,
                    new Vector3(RiversideMeshes.BridgeDeckWidth + 0.8f, 13.6f, isEnd ? 6.4f : 3.2f));

                Vector3 worldPier = bridgeGo.transform.TransformPoint(new Vector3(0f, 0f, pierZs[p]));
                pierWorldPositions[p] = worldPier;
                placedBig.Add(new PlacedFootprint(worldPier.x, worldPier.z, 7.5f));
            }
        }

        // -----------------------------------------------------------------------------
        //  5. BAGHDADI TERRACES, COURTYARD WALL GAPS, OPEN SQUARES, COURTYARD BLOCKS & FAR BANK
        // -----------------------------------------------------------------------------

        static bool HouseClearsTrackAndRiver(TrackField field, Vector3 pos, Vector3 right, Vector3 fwd,
                                             float halfW, float halfD, float roadMargin, bool allowFarBank)
        {
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    Vector3 pt = pos + right * (ix * (halfW + 0.45f)) + fwd * (iz * (halfD + 0.45f));
                    if (!field.IsClearOfRoad(pt, roadMargin)) return false;
                    if (!field.IsClearOfShortcut(pt, 5.5f)) return false;
                    if (!allowFarBank && pt.z < RiversideLayout.NearBankZ(pt.x) + 1.6f) return false;
                }
            }
            return true;
        }

        static bool IsOpenSquareZone(int wpIndex, int sideSign, int n)
        {
            // Keep 3 deliberate open market squares near the inland lanes so the dense town breathes!
            int sq1 = 122 % n; // east old-town lane (visible ahead in View 3!)
            int sq2 = 212 % n; // north inland lane
            int sq3 = 314 % n; // west old-town lane
            if (sideSign < 0 && Mathf.Abs(wpIndex - sq1) <= 4) return true;
            if (sideSign > 0 && Mathf.Abs(wpIndex - sq2) <= 4) return true;
            if (sideSign < 0 && Mathf.Abs(wpIndex - sq3) <= 4) return true;
            return false;
        }

        static void PlaceBaghdadiTown(Transform shadowTr, Material mat, float half,
                                      List<Vector3> centers, List<Vector3> rights,
                                      TrackField field, List<PlacedFootprint> placedBig,
                                      List<Vector3> courtyardPalmSpots, List<OpenSquareSpot> openSquares,
                                      int worldSeed)
        {
            int n = centers.Count;
            var specs = RiversideMeshes.HouseSpecs;
            var blockSpecs = RiversideMeshes.CourtyardSpecs;
            var houseFootprints = new List<PlacedFootprint>(360);
            var blockFootprints = new List<PlacedFootprint>(180);
            float roadMargin = half + 3.0f;

            // Track which of the 3 open squares have already been registered for market & palm dressing.
            int[] squareWps = { 122 % n, 212 % n, 314 % n };
            int[] squareSides = { -1, 1, -1 };
            var squareRecorded = new bool[squareWps.Length];

            // ---- A. Varied 1-3 storey street-facing terraces with courtyard wall gaps & open squares ----
            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                int housesInRow = 0;
                int gapCadence = 3 + (sideIdx & 1); // courtyard wall gap every 3-4 houses
                int slotIdx = 0;
                int prevVariant = -1;
                int prevStoreys = -1;
                float wpCursor = 2.0f;

                while (wpCursor < n - 3.0f)
                {
                    int i0 = Mathf.FloorToInt(wpCursor) % n;
                    int i1 = (i0 + 1) % n;
                    float frac = wpCursor - Mathf.Floor(wpCursor);
                    Vector3 c = Vector3.Lerp(centers[i0], centers[i1], frac);
                    Vector3 r = Vector3.Lerp(rights[i0], rights[i1], frac).normalized;
                    Vector3 outDir = r * sideSign;
                    Vector3 testWall = c + outDir * (half + 2.5f);

                    // Leave south embankment wide open to the Tigris river & bridge!
                    if (sideSign > 0 && RiversideLayout.IsEmbankmentZone(testWall.x, testWall.z))
                    {
                        wpCursor += 2.0f;
                        continue;
                    }

                    Vector3 houseFwd = -outDir;
                    houseFwd.y = 0f;
                    houseFwd.Normalize();
                    Vector3 houseRight = Vector3.Cross(Vector3.up, houseFwd).normalized;

                    // Leave deliberate open market squares near the lanes (pushing houses back +11 m).
                    bool inSquare = IsOpenSquareZone(i0, sideSign, n);
                    if (inSquare)
                    {
                        for (int sq = 0; sq < squareWps.Length; sq++)
                        {
                            if (!squareRecorded[sq] && squareSides[sq] == sideSign && Mathf.Abs(i0 - squareWps[sq]) <= 2)
                            {
                                squareRecorded[sq] = true;
                                Vector3 sqCenter = c + outDir * (half + 6.4f);
                                if (field.IsClearOfRoad(sqCenter, half + 4.5f) && sqCenter.z > RiversideLayout.NearBankZ(sqCenter.x) + 4f)
                                {
                                    openSquares.Add(new OpenSquareSpot
                                    {
                                        Center = sqCenter,
                                        FaceRoad = houseFwd,
                                        Along = houseRight
                                    });
                                }
                            }
                        }
                    }

                    // Every 3-4 houses, place a weathered courtyard brick wall + arched gate with palms behind it!
                    if (!inSquare && housesInRow >= gapCadence)
                    {
                        float gapW = RiversideMeshes.CourtyardGapWidth;
                        float wallSidewalk = 5.45f;
                        Vector3 wallPos = c + outDir * (half + 2.0f + wallSidewalk + 1.15f);
                        bool gapClear = HouseClearsTrackAndRiver(field, wallPos, houseRight, houseFwd,
                            gapW * 0.48f, 0.9f, roadMargin, allowFarBank: false);

                        if (gapClear && HasSpace(houseFootprints, wallPos.x, wallPos.z, 2.2f))
                        {
                            wallPos.y = field.SampleVisualY(wallPos.x, wallPos.z);
                            Quaternion wRot = Quaternion.LookRotation(houseFwd, Vector3.up);
                            var gapGo = PlaceSceneryMesh("BaghdadiHouse", shadowTr,
                                RiversideMeshes.CourtyardWallGap(slotIdx % 3), mat,
                                wallPos, wRot, Vector3.one, castShadows: true);
                            AddSimpleBoxCollider(gapGo, new Vector3(0f, 1.45f, 0f), new Vector3(gapW, 2.9f, 0.9f));
                            houseFootprints.Add(new PlacedFootprint(wallPos.x, wallPos.z, 2.6f));
                            placedBig.Add(new PlacedFootprint(wallPos.x, wallPos.z, 2.2f));

                            // Plant 1-2 tall date palms right behind the courtyard wall so fronds rise into the street!
                            Vector3 palmBehindA = wallPos + outDir * 3.4f - houseRight * 1.1f;
                            Vector3 palmBehindB = wallPos + outDir * 5.8f + houseRight * 1.5f;
                            courtyardPalmSpots.Add(palmBehindA);
                            if ((slotIdx & 1) == 0) courtyardPalmSpots.Add(palmBehindB);

                            housesInRow = 0;
                            gapCadence = 3 + ModHash(worldSeed + slotIdx * 17 + sideIdx * 13, 3); // 3, 4 or 5 houses
                            slotIdx++;
                            wpCursor += (gapW + 4.8f) / 3.0f;
                            continue;
                        }
                        housesInRow = 0;
                    }

                    // Pick varied 1-3 storey house module, ensuring adjacent neighbours differ in height & hue!
                    int variant = ModHash(worldSeed + sideIdx * 1009 + slotIdx * 43, specs.Length);
                    if (variant == prevVariant || specs[variant].Storeys == prevStoreys)
                        variant = (variant + 1 + (slotIdx % 3)) % specs.Length;
                    if (specs[variant].Storeys == prevStoreys)
                        variant = (variant + 2) % specs.Length;

                    int nextVariant = (variant + 1 + ((slotIdx + 1) % 3)) % specs.Length;
                    var spec = specs[variant];
                    var nextSpec = specs[nextVariant];

                    // Hand-made organic street setback (5.20..5.95 m sidewalk) leaves crisp room for market clusters
                    // right behind the lane wall, while stepping further back around open squares.
                    float jitterSetback = (SceneryNoise.Hash(worldSeed + slotIdx, sideIdx, 29) - 0.5f) * 0.72f;
                    float sidewalk = (inSquare ? 15.8f : 5.45f) + jitterSetback;
                    float centerDist = half + 2.0f + sidewalk + spec.Depth * 0.5f;

                    Vector3 pos = c + outDir * centerDist;
                    bool clear = HouseClearsTrackAndRiver(field, pos, houseRight, houseFwd,
                        spec.Width * 0.5f, spec.Depth * 0.5f, roadMargin, allowFarBank: false);

                    Vector3 cL = pos - houseRight * (spec.Width * 0.26f);
                    Vector3 cR = pos + houseRight * (spec.Width * 0.26f);
                    float lobeR = Mathf.Min(spec.Depth * 0.42f, spec.Width * 0.23f);

                    if (clear && HasSpace(houseFootprints, cL.x, cL.z, lobeR) && HasSpace(houseFootprints, cR.x, cR.z, lobeR))
                    {
                        pos.y = field.SampleVisualY(pos.x, pos.z);
                        Quaternion rot = Quaternion.LookRotation(houseFwd, Vector3.up);
                        var houseGo = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.BaghdadiHouse(variant),
                            mat, pos, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(houseGo, new Vector3(0f, spec.Height * 0.5f, 0f),
                            new Vector3(spec.Width, spec.Height, spec.Depth));

                        houseFootprints.Add(new PlacedFootprint(cL.x, cL.z, lobeR));
                        houseFootprints.Add(new PlacedFootprint(cR.x, cR.z, lobeR));
                        placedBig.Add(new PlacedFootprint(cL.x, cL.z, spec.Depth * 0.40f));
                        placedBig.Add(new PlacedFootprint(cR.x, cR.z, spec.Depth * 0.40f));

                        prevVariant = variant;
                        prevStoreys = spec.Storeys;
                        if (!inSquare) housesInRow++;
                        slotIdx++;

                        float advanceM = spec.Width * 0.5f + nextSpec.Width * 0.5f + 0.28f;
                        wpCursor += advanceM / 3.0f;
                    }
                    else
                    {
                        slotIdx++;
                        wpCursor += 1.8f;
                    }
                }
            }

            // ---- B. Dense Continuous Infield Courtyard-House Quarters (solves "scattered boxes" from air!) ----
            // Pack multi-wing CourtyardBlock compounds on a tight ~27 m x 24.5 m urban quarter grid inside the
            // entire infield, leaving 2 lush central palm oasis courtyards and keeping open squares clear.
            Vector3 mid = field.TrackMid;
            Vector3 oasisA = mid + new Vector3( -5f, 0f, -6f);
            Vector3 oasisB = mid + new Vector3(-92f, 0f, 34f);

            for (int gx = -7; gx <= 7; gx++)
            {
                for (int gz = -4; gz <= 4; gz++)
                {
                    int hSeed = worldSeed + gx * 97 + gz * 311;
                    float px = mid.x + gx * 28.0f + (SceneryNoise.Hash(hSeed, 1, 5) - 0.5f) * 3.8f;
                    float pz = mid.z + gz * 25.5f + (SceneryNoise.Hash(hSeed, 2, 11) - 0.5f) * 3.4f;
                    if (pz < RiversideLayout.NearBankZ(px) + 20f) continue;

                    Vector3 p = new Vector3(px, 0f, pz);
                    // Preserve 2 central palm oasis courtyards so the aerial town has lush green hearts.
                    if (Vector2.Distance(new Vector2(px, pz), new Vector2(oasisA.x, oasisA.z)) < 19f) continue;
                    if (Vector2.Distance(new Vector2(px, pz), new Vector2(oasisB.x, oasisB.z)) < 18f) continue;

                    // Keep clear of the 3 open lane squares!
                    bool nearSquare = false;
                    for (int sq = 0; sq < openSquares.Count; sq++)
                        if (Vector2.Distance(new Vector2(px, pz), new Vector2(openSquares[sq].Center.x, openSquares[sq].Center.z)) < 18f)
                            nearSquare = true;
                    if (nearSquare) continue;

                    int bv = ModHash(hSeed + 19, blockSpecs.Length);
                    var bSpec = blockSpecs[bv];
                    float yaw = ModHash(hSeed + 7, 4) * 90f + (SceneryNoise.Hash(hSeed, 5, 29) - 0.5f) * 10f;
                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 bRight = rot * Vector3.right;
                    Vector3 bFwd = rot * Vector3.forward;

                    bool clearRoad = HouseClearsTrackAndRiver(field, p, bRight, bFwd,
                        bSpec.Width * 0.5f, bSpec.Depth * 0.5f, half + 16.5f, allowFarBank: false);
                    float blockRadius = Mathf.Min(bSpec.Width, bSpec.Depth) * 0.45f;

                    if (clearRoad && HasSpace(blockFootprints, p.x, p.z, blockRadius) && HasSpace(houseFootprints, p.x, p.z, blockRadius * 0.72f))
                    {
                        p.y = field.SampleVisualY(p.x, p.z);
                        var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.CourtyardBlock(bv),
                            mat, p, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(go, new Vector3(0f, bSpec.MaxHeight * 0.45f, 0f),
                            new Vector3(bSpec.Width, bSpec.MaxHeight * 0.9f, bSpec.Depth));

                        blockFootprints.Add(new PlacedFootprint(p.x, p.z, blockRadius));
                        placedBig.Add(new PlacedFootprint(p.x, p.z, blockRadius));

                        // Register the compound's inner courtyard center so palm trees rise straight out of it!
                        Vector3 innerCourt = p + rot * new Vector3(bSpec.InnerOffsetX, 0f, bSpec.InnerOffsetZ);
                        courtyardPalmSpots.Add(innerCourt);
                    }
                    else if (field.IsClearOfRoad(p, half + 17.5f) && field.IsClearOfShortcut(p, 7f)
                             && HasSpace(blockFootprints, p.x, p.z, 6.2f) && HasSpace(houseFootprints, p.x, p.z, 5.8f))
                    {
                        // Tuck a varied SimpleTownHouse terrace infill where a full CourtyardBlock meets curved street rows.
                        int sv = ModHash(hSeed + 41, 6);
                        p.y = field.SampleVisualY(p.x, p.z);
                        var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(sv),
                            mat, p, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(go, new Vector3(0f, 4.5f, 0f), new Vector3(11.5f, 9.0f, 9.0f));
                        blockFootprints.Add(new PlacedFootprint(p.x, p.z, 6.2f));
                        placedBig.Add(new PlacedFootprint(p.x, p.z, 6.2f));
                    }
                }
            }

            // ---- C. Dense Outer Old-Town Fabric (courtyard blocks & terrace rows outside north/east/west lanes) ----
            int outerStep = Mathf.Max(10, n / 34);
            for (int i = 4; i < n; i += outerStep)
            {
                Vector3 c = centers[i];
                Vector3 fromMid = c - mid;
                fromMid.y = 0f;
                if (fromMid.sqrMagnitude < 1f) continue;
                Vector3 outDir = fromMid.normalized;
                Vector3 tangent = Vector3.Cross(Vector3.up, outDir).normalized;

                // Two staggered rings outside the street-facing row (28-36 m and 54-66 m out).
                for (int ring = 0; ring < 2; ring++)
                {
                    float dist = ring == 0 ? 31.5f : 58.0f;
                    Vector3 p = c + outDir * (half + dist) + tangent * ((ring == 1 ? 12f : 0f));
                    if (p.z < RiversideLayout.NearBankZ(p.x) + 18f) continue;

                    int bv = ModHash(worldSeed + i * 53 + ring * 19, blockSpecs.Length);
                    var bSpec = blockSpecs[bv];
                    Quaternion rot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, (ring * 90f) + ((i % 3) - 1) * 6f, 0f);
                    Vector3 bRight = rot * Vector3.right;
                    Vector3 bFwd = rot * Vector3.forward;

                    if (ring == 0)
                    {
                        bool clearRoad = HouseClearsTrackAndRiver(field, p, bRight, bFwd,
                            bSpec.Width * 0.5f, bSpec.Depth * 0.5f, half + 18.0f, allowFarBank: false);
                        float blockRadius = Mathf.Min(bSpec.Width, bSpec.Depth) * 0.45f;

                        if (clearRoad && HasSpace(blockFootprints, p.x, p.z, blockRadius) && HasSpace(houseFootprints, p.x, p.z, blockRadius * 0.7f))
                        {
                            p.y = field.SampleVisualY(p.x, p.z);
                            var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.CourtyardBlock(bv),
                                mat, p, rot, Vector3.one, castShadows: true);
                            AddSimpleBoxCollider(go, new Vector3(0f, bSpec.MaxHeight * 0.45f, 0f),
                                new Vector3(bSpec.Width, bSpec.MaxHeight * 0.9f, bSpec.Depth));
                            blockFootprints.Add(new PlacedFootprint(p.x, p.z, blockRadius));
                            placedBig.Add(new PlacedFootprint(p.x, p.z, blockRadius));
                            courtyardPalmSpots.Add(p + rot * new Vector3(bSpec.InnerOffsetX, 0f, bSpec.InnerOffsetZ));
                        }
                    }
                    else if (field.IsClearOfRoad(p, half + 26f) && HasSpace(blockFootprints, p.x, p.z, 8.5f))
                    {
                        // Outer backdrop ring uses lean rooftop-detailed SimpleTownHouse blocks for skyline depth.
                        int sv = ModHash(worldSeed + i * 71, 6);
                        p.y = field.SampleVisualY(p.x, p.z);
                        var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(sv),
                            mat, p, rot, Vector3.one * 1.15f, castShadows: false);
                        AddSimpleBoxCollider(go, new Vector3(0f, 4.5f, 0f), new Vector3(12f, 9f, 9.5f));
                        blockFootprints.Add(new PlacedFootprint(p.x, p.z, 8.5f));
                    }
                }
            }

            // ---- D. Dense Continuous Far Tigris Riverbank Settlement (courtyard blocks + waterfront terraces) ----
            int farIdx = 0;
            for (float fx = -210f; fx <= 310f; fx += 25.5f)
            {
                int fSeed = worldSeed + Mathf.RoundToInt(fx) * 19;
                float farBankZ = RiversideLayout.FarBankZ(fx);

                // Leave only rare narrow palm-grove breaks (~12%) so the far bank reads as continuous old Baghdad!
                if (SceneryNoise.Hash(fSeed, 7, 13) < 0.12f) { farIdx++; continue; }

                // Row 1: Continuous waterfront row of CourtyardBlocks facing north across the Tigris.
                int bv = ModHash(fSeed + farIdx * 7, blockSpecs.Length);
                var bSpec = blockSpecs[bv];
                float depthBack = 16.5f + SceneryNoise.Hash(fSeed, 8, 17) * 5.5f;
                Vector3 p = new Vector3(fx, 0f, farBankZ - depthBack);
                if (HasSpace(blockFootprints, p.x, p.z, 10.2f) && HasSpace(placedBig, p.x, p.z, 9.2f))
                {
                    p.y = field.SampleVisualY(p.x, p.z);
                    Quaternion rot = Quaternion.Euler(0f, (SceneryNoise.Hash(fSeed, 10, 31) - 0.5f) * 10f, 0f);
                    var go = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.CourtyardBlock(bv),
                        mat, p, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, bSpec.MaxHeight * 0.45f, 0f),
                        new Vector3(bSpec.Width, bSpec.MaxHeight * 0.9f, bSpec.Depth));
                    blockFootprints.Add(new PlacedFootprint(p.x, p.z, 10.8f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 10.5f));

                    // Second continuous staggered row behind the waterfront compounds for rich aerial depth.
                    Vector3 p2 = new Vector3(fx + 10.5f, 0f, farBankZ - depthBack - 25.0f);
                    p2.y = field.SampleVisualY(p2.x, p2.z);
                    int sv = ModHash(fSeed + 23, 6);
                    var go2 = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(sv),
                        mat, p2, Quaternion.Euler(0f, (farIdx % 2 == 0 ? 0f : 180f), 0f),
                        Vector3.one * 1.15f, castShadows: false);
                    AddSimpleBoxCollider(go2, new Vector3(0f, 4.5f, 0f), new Vector3(12f, 9f, 9.5f));
                }

                // Waterfront companion SimpleTownHouse tucked slightly forward between courtyard compounds.
                if ((farIdx % 2) == 0)
                {
                    Vector3 pf = new Vector3(fx + 12.8f, 0f, farBankZ - 9.8f);
                    if (HasSpace(placedBig, pf.x, pf.z, 6.0f))
                    {
                        pf.y = field.SampleVisualY(pf.x, pf.z);
                        var goF = PlaceSceneryMesh("BaghdadiHouse", shadowTr, RiversideMeshes.SimpleTownHouse(ModHash(fSeed + 5, 6)),
                            mat, pf, Quaternion.identity, Vector3.one * 0.94f, castShadows: true);
                        AddSimpleBoxCollider(goF, new Vector3(0f, 4.2f, 0f), new Vector3(10.5f, 8.4f, 8.2f));
                        placedBig.Add(new PlacedFootprint(pf.x, pf.z, 5.8f));
                    }
                }
                farIdx++;
            }
        }

        // -----------------------------------------------------------------------------
        //  6. TIGRIS BOATS: WOVEN-REED GUFAS & SLIM WOODEN BALAM CANOES
        // -----------------------------------------------------------------------------

        static void PlaceRiverBoats(Transform shadowTr, Material mat,
                                    out Vector4[] gufaPosRadius, out Vector4[] balamPosYaw)
        {
            float waterY = RiversideLayout.RiverWaterY - 0.04f;

            Vector3[] gufas =
            {
                new Vector3(-72f, 0.22f, 2f),
                new Vector3(-24f, 0.34f, 0f),
                new Vector3( 28f, 0.16f, 3f),
                new Vector3( 54f, 0.14f, 0f), // prime foreground gufa near embankment (View 1!)
                new Vector3( 82f, 0.24f, 2f), // seated boatman clearly visible in View 1
                new Vector3(106f, 0.15f, 1f),
                new Vector3(124f, 0.44f, 3f), // drifting toward the arched bridge
                new Vector3(144f, 0.62f, 0f),
                new Vector3(168f, 0.22f, 2f),
                new Vector3(212f, 0.38f, 1f),
                new Vector3(252f, 0.28f, 3f)
            };

            gufaPosRadius = new Vector4[gufas.Length];
            for (int i = 0; i < gufas.Length; i++)
            {
                float gx = gufas[i].x;
                float frac = gufas[i].y;
                int variant = Mathf.RoundToInt(gufas[i].z);
                float nearZ = RiversideLayout.NearBankZ(gx) - 5.5f;
                float farZ = RiversideLayout.FarBankZ(gx) + 10.0f;
                float gz = Mathf.Lerp(nearZ, farZ, frac);
                float sc = 0.95f + (i % 3) * 0.08f;

                PlaceSceneryMesh("GufaBoat", shadowTr, RiversideMeshes.GufaBoat(variant), mat,
                    new Vector3(gx, waterY, gz),
                    Quaternion.Euler(0f, (i * 53f + 22f) % 360f, 0f),
                    Vector3.one * sc, castShadows: true);

                float baseR = (variant % 2 == 0) ? 1.55f : 1.32f;
                gufaPosRadius[i] = new Vector4(gx, waterY, gz, baseR * sc);
            }

            Vector3[] balams =
            {
                new Vector3(-42f, 0.42f, 1f),
                new Vector3( 68f, 0.30f, 1f), // hero balam gliding along foreground river (View 1!)
                new Vector3(118f, 0.26f, 0f), // heading smoothly toward the arched bridge
                new Vector3(186f, 0.48f, 0f),
                new Vector3(238f, 0.40f, 1f)
            };

            balamPosYaw = new Vector4[balams.Length];
            for (int i = 0; i < balams.Length; i++)
            {
                float bx = balams[i].x;
                float frac = balams[i].y;
                int variant = Mathf.RoundToInt(balams[i].z);
                float nearZ = RiversideLayout.NearBankZ(bx) - 8.0f;
                float farZ = RiversideLayout.FarBankZ(bx) + 12.0f;
                float bz = Mathf.Lerp(nearZ, farZ, frac);
                float yaw = (i % 2 == 0 ? 82f : -96f) + (i - 2) * 5f;

                PlaceSceneryMesh("BalamCanoe", shadowTr, RiversideMeshes.BalamCanoe(variant), mat,
                    new Vector3(bx, waterY, bz),
                    Quaternion.Euler(0f, yaw, 0f),
                    Vector3.one, castShadows: true);

                balamPosYaw[i] = new Vector4(bx, waterY, bz, yaw);
            }
        }

        // -----------------------------------------------------------------------------
        //  7. MARKET & STREET LIFE CLUSTERS RIGHT BEHIND LANE WALLS (clearly visible!)
        // -----------------------------------------------------------------------------

        static void PlaceMarketAndStreetLife(Transform shadowTr, Transform detailTr, Material mat,
                                             float half, List<Vector3> centers, List<Vector3> rights,
                                             TrackField field, List<PlacedFootprint> placedBig,
                                             List<OpenSquareSpot> openSquares, int worldSeed)
        {
            int n = centers.Count;
            float clearMargin = half + 2.55f;

            // ---- A. Hero bazaar clusters along the ENTIRE north embankment (Views 1 & 2!) ----
            int[] embankmentClusterWps = { 17, 30, 44, 62, 76 };
            int clusterCounter = 0;
            for (int e = 0; e < embankmentClusterWps.Length; e++)
            {
                int wp = embankmentClusterWps[e] % n;
                if (TryPlaceMarketClusterAtWaypoint(shadowTr, detailTr, mat, half, clearMargin,
                    centers, rights, field, placedBig, wp, sideSign: -1, clusterCounter))
                {
                    clusterCounter++;
                }
            }

            // ---- B. Guaranteed inland lane market clusters every ~60 m (every 20 waypoints!) ----
            // Alternates left & right sides, and adds paired accents on the opposite side so every
            // 60-75 m of inland driving frames striped awnings, fruit piles, samovar tea stalls,
            // carts, stacked crates, hanging lanterns and potted plants right behind the lane walls!
            int primarySide = -1;
            for (int i = 92; i < n - 8; i += 20)
            {
                if (RiversideLayout.IsEmbankmentZone(centers[i].x, centers[i].z)) continue;

                // Try exact waypoint, then ±2 waypoints if a tight curve or courtyard gate sits there.
                bool placed = false;
                int[] offsets = { 0, 2, -2, 4 };
                for (int o = 0; o < offsets.Length && !placed; o++)
                {
                    int wp = (i + offsets[o] + n) % n;
                    placed = TryPlaceMarketClusterAtWaypoint(shadowTr, detailTr, mat, half, clearMargin,
                        centers, rights, field, placedBig, wp, primarySide, clusterCounter);
                }

                // Also drop a companion stall or cart on the opposite side slightly staggered (+7 wp)
                // so both sides of View 3 and every inland lane feel genuinely alive!
                int oppWp = (i + 7) % n;
                if (!RiversideLayout.IsEmbankmentZone(centers[oppWp].x, centers[oppWp].z))
                {
                    TryPlaceSecondaryRoadsideVignette(shadowTr, detailTr, mat, half, clearMargin,
                        centers, rights, field, placedBig, oppWp, -primarySide, clusterCounter);
                }

                if (placed) clusterCounter++;
                primarySide = -primarySide;
            }

            // ---- C. Open-Square Bazaar Plazas (rich grouped tea stall + fruit stall + cart + plants!) ----
            for (int sq = 0; sq < openSquares.Count; sq++)
            {
                var spot = openSquares[sq];
                Vector3 p = spot.Center;
                Quaternion rot = Quaternion.LookRotation(spot.FaceRoad, Vector3.up);
                if (!field.IsClearOfRoad(p, clearMargin + 1.5f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                if (HasSpace(placedBig, p.x, p.z, 1.8f))
                {
                    var teaGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.TeaStall(sq & 1),
                        mat, p, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(teaGo, new Vector3(0f, 1.50f, -0.30f), new Vector3(4.3f, 3.0f, 2.5f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 2.4f));
                }

                Vector3 stallPos = p + spot.Along * 5.2f - spot.FaceRoad * 1.2f;
                if (field.IsClearOfRoad(stallPos, clearMargin + 1.2f) && HasSpace(placedBig, stallPos.x, stallPos.z, 1.8f))
                {
                    stallPos.y = field.SampleVisualY(stallPos.x, stallPos.z);
                    var stGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall((sq + 1) % 3),
                        mat, stallPos, rot * Quaternion.Euler(0f, -14f, 0f), Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(stGo, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                    placedBig.Add(new PlacedFootprint(stallPos.x, stallPos.z, 2.2f));
                }

                Vector3 cartPos = p - spot.Along * 4.8f + spot.FaceRoad * 0.6f;
                if (field.IsClearOfRoad(cartPos, clearMargin + 1.0f) && HasSpace(placedBig, cartPos.x, cartPos.z, 1.5f))
                {
                    cartPos.y = field.SampleVisualY(cartPos.x, cartPos.z);
                    var cartGo = PlaceSceneryMesh("Cart", shadowTr, RiversideMeshes.WoodenCart(sq & 1),
                        mat, cartPos, rot * Quaternion.Euler(0f, 65f, 0f), Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(cartGo, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 1.56f, 2.4f));
                    placedBig.Add(new PlacedFootprint(cartPos.x, cartPos.z, 1.7f));
                }

                Vector3 potPos = p - spot.Along * 2.6f + spot.FaceRoad * 1.6f;
                if (field.IsClearOfRoad(potPos, clearMargin + 0.6f))
                {
                    potPos.y = field.SampleVisualY(potPos.x, potPos.z);
                    PlaceSceneryMesh("PottedPlants", detailTr, RiversideMeshes.PottedPlantCluster(sq & 1),
                        mat, potPos, rot, Vector3.one, castShadows: false);
                }
            }

            // ---- D. Old wrought-iron street lamps along the embankment & inland lanes ----
            // Placed after market clusters so lamps tuck gracefully between bazaar vignettes without blocking them.
            for (int i = 6; i < n; i += 14)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    bool embRight = (side > 0) && RiversideLayout.IsEmbankmentZone(centers[i].x, centers[i].z);
                    if (!embRight && ((i / 14 + (side > 0 ? 1 : 0)) % 2 != 0)) continue;

                    Vector3 outDir = rights[i] * side;
                    Vector3 p = centers[i] + outDir * (half + 2.88f);
                    if (!field.IsClearOfRoad(p, half + 2.50f)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, 1.25f)) continue;

                    p.y = embRight ? -0.06f : field.SampleVisualY(p.x, p.z);
                    Quaternion rot = Quaternion.LookRotation(-outDir, Vector3.up);
                    int lampVar = (i / 14) & 1;
                    var lampGo = PlaceSceneryMesh("Bollard", shadowTr, RiversideMeshes.StreetLamp(lampVar),
                        mat, p, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(lampGo, new Vector3(0f, 2.2f, 0f), new Vector3(0.32f, 4.4f, 0.32f));
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 0.9f));
                }
            }

            // ---- E. High overhead hanging lantern garlands spanning the inland old-town lanes ----
            for (int i = 96; i < n - 24; i += 32)
            {
                Vector3 c = centers[i];
                if (RiversideLayout.IsEmbankmentZone(c.x, c.z)) continue;
                Vector3 fwd = centers[(i + 1) % n] - c;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f) continue;
                Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                PlaceSceneryMesh("LanternGarland", detailTr, RiversideMeshes.HangingLanterns(1),
                    mat, c, rot, Vector3.one, castShadows: false);
            }
        }

        static bool TryPlaceMarketClusterAtWaypoint(Transform shadowTr, Transform detailTr, Material mat,
                                                    float half, float clearMargin,
                                                    List<Vector3> centers, List<Vector3> rights,
                                                    TrackField field, List<PlacedFootprint> placedBig,
                                                    int wp, int sideSign, int clusterIdx)
        {
            Vector3 outDir = rights[wp] * sideSign;
            Vector3 faceRoad = -outDir;
            faceRoad.y = 0f;
            if (faceRoad.sqrMagnitude < 0.001f) faceRoad = Vector3.forward;
            faceRoad.Normalize();
            Vector3 along = Vector3.Cross(Vector3.up, faceRoad).normalized;
            Quaternion rot = Quaternion.LookRotation(faceRoad, Vector3.up);

            // Tuck right behind the low lane wall (half + 3.92 m) so awnings, fruit pyramids & samovar show clearly!
            bool leadWithTea = (clusterIdx % 3 == 1);
            float mainSetback = leadWithTea ? 4.08f : 3.90f;
            Vector3 pMain = centers[wp] + outDir * (half + mainSetback);

            if (!field.IsClearOfRoad(pMain, clearMargin + 1.05f)) return false;
            if (!field.IsClearOfRoad(pMain - along * 2.0f, clearMargin + 0.85f)) return false;
            if (!field.IsClearOfRoad(pMain + along * 2.0f, clearMargin + 0.85f)) return false;
            if (pMain.z < RiversideLayout.NearBankZ(pMain.x) + 2.6f) return false;
            if (!HasSpace(placedBig, pMain.x, pMain.z, 1.55f)) return false;

            pMain.y = field.SampleVisualY(pMain.x, pMain.z);

            // 1. Primary stall (striped fruit market stall OR tea stall with brass samovar & low stools).
            if (leadWithTea)
            {
                var teaGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.TeaStall(clusterIdx & 1),
                    mat, pMain, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(teaGo, new Vector3(0f, 1.50f, -0.30f), new Vector3(4.3f, 3.0f, 2.5f));
                placedBig.Add(new PlacedFootprint(pMain.x, pMain.z, 2.25f));
            }
            else
            {
                var stallGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall(clusterIdx % 3),
                    mat, pMain, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(stallGo, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                placedBig.Add(new PlacedFootprint(pMain.x, pMain.z, 2.10f));
            }

            // 2. Companion prop right beside it (+4.6 m along wall): second stall, parked wooden cart, or draped carpet bench!
            Vector3 pComp = pMain + along * 4.65f;
            if (field.IsClearOfRoad(pComp, clearMargin + 0.95f)
                && pComp.z > RiversideLayout.NearBankZ(pComp.x) + 2.6f
                && HasSpace(placedBig, pComp.x, pComp.z, 1.50f))
            {
                pComp.y = field.SampleVisualY(pComp.x, pComp.z);
                int compKind = clusterIdx % 3;
                if (leadWithTea || compKind == 0)
                {
                    // Paired fruit stall beside tea stall, or parked wooden market cart!
                    if (leadWithTea)
                    {
                        var st2 = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall((clusterIdx + 1) % 3),
                            mat, pComp, rot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(st2, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                        placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 2.05f));
                    }
                    else
                    {
                        Quaternion cartRot = rot * Quaternion.Euler(0f, (sideSign > 0 ? 78f : -78f), 0f);
                        var cartGo = PlaceSceneryMesh("Cart", shadowTr, RiversideMeshes.WoodenCart(clusterIdx & 1),
                            mat, pComp, cartRot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(cartGo, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 1.56f, 2.4f));
                        placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 1.75f));
                    }
                }
                else if (compKind == 1)
                {
                    // Tea stall with samovar paired right beside fruit stall!
                    var tea2 = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.TeaStall(clusterIdx & 1),
                        mat, pComp + outDir * 0.15f, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(tea2, new Vector3(0f, 1.50f, -0.30f), new Vector3(4.3f, 3.0f, 2.5f));
                    placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 2.20f));
                }
                else
                {
                    // Low draped bazaar carpet bench (carpets draped down with fringe + rolled rugs).
                    var rugGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.CarpetRack(clusterIdx & 1),
                        mat, pComp, rot * Quaternion.Euler(0f, Random.Range(-8f, 8f), 0f), Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(rugGo, new Vector3(0f, 0.75f, 0f), new Vector3(3.2f, 1.5f, 1.3f));
                    placedBig.Add(new PlacedFootprint(pComp.x, pComp.z, 1.85f));
                }
            }

            // 3. Tall stacked fruit crates, spice sacks, clay jar & potted plant right on the other flank (-3.4 m)!
            Vector3 pCrate = pMain - along * 3.45f - outDir * 0.18f;
            if (field.IsClearOfRoad(pCrate, clearMargin + 0.65f) && pCrate.z > RiversideLayout.NearBankZ(pCrate.x) + 2.2f)
            {
                pCrate.y = field.SampleVisualY(pCrate.x, pCrate.z);
                PlaceSceneryMesh("FruitCrates", detailTr, RiversideMeshes.FruitCrateCluster(clusterIdx % 3),
                    mat, pCrate, rot * Quaternion.Euler(0f, Random.Range(-10f, 10f), 0f), Vector3.one, castShadows: false);
            }

            // 4. Hanging brass lantern post & potted plants accenting the cluster!
            Vector3 pLantern = pMain + along * 2.45f - outDir * 0.35f;
            if (field.IsClearOfRoad(pLantern, clearMargin + 0.55f) && pLantern.z > RiversideLayout.NearBankZ(pLantern.x) + 2.2f)
            {
                pLantern.y = field.SampleVisualY(pLantern.x, pLantern.z);
                PlaceSceneryMesh("HangingLantern", detailTr, RiversideMeshes.HangingLanterns(0),
                    mat, pLantern, rot, Vector3.one, castShadows: false);
            }

            return true;
        }

        static void TryPlaceSecondaryRoadsideVignette(Transform shadowTr, Transform detailTr, Material mat,
                                                      float half, float clearMargin,
                                                      List<Vector3> centers, List<Vector3> rights,
                                                      TrackField field, List<PlacedFootprint> placedBig,
                                                      int wp, int sideSign, int idx)
        {
            Vector3 outDir = rights[wp] * sideSign;
            Vector3 faceRoad = -outDir;
            faceRoad.y = 0f;
            if (faceRoad.sqrMagnitude < 0.001f) faceRoad = Vector3.forward;
            faceRoad.Normalize();
            Vector3 along = Vector3.Cross(Vector3.up, faceRoad).normalized;
            Quaternion rot = Quaternion.LookRotation(faceRoad, Vector3.up);

            Vector3 p = centers[wp] + outDir * (half + 3.85f);
            if (!field.IsClearOfRoad(p, clearMargin + 0.95f)) return;
            if (p.z < RiversideLayout.NearBankZ(p.x) + 2.6f) return;
            if (!HasSpace(placedBig, p.x, p.z, 1.45f)) return;

            p.y = field.SampleVisualY(p.x, p.z);
            if ((idx & 1) == 0)
            {
                Quaternion cartRot = rot * Quaternion.Euler(0f, (sideSign > 0 ? -74f : 74f), 0f);
                var cartGo = PlaceSceneryMesh("Cart", shadowTr, RiversideMeshes.WoodenCart(idx & 1),
                    mat, p, cartRot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(cartGo, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 1.56f, 2.4f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 1.75f));
            }
            else
            {
                var stGo = PlaceSceneryMesh("MarketStall", shadowTr, RiversideMeshes.MarketStall(idx % 3),
                    mat, p, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(stGo, new Vector3(0f, 1.55f, 0f), new Vector3(4.0f, 3.1f, 2.1f));
                placedBig.Add(new PlacedFootprint(p.x, p.z, 2.05f));
            }

            Vector3 pp = p + along * 2.95f - outDir * 0.25f;
            if (field.IsClearOfRoad(pp, clearMargin + 0.6f) && pp.z > RiversideLayout.NearBankZ(pp.x) + 2.2f)
            {
                pp.y = field.SampleVisualY(pp.x, pp.z);
                PlaceSceneryMesh("PottedPlants", detailTr, RiversideMeshes.PottedPlantCluster(idx & 1),
                    mat, pp, rot, Vector3.one, castShadows: false);
            }
        }

        // -----------------------------------------------------------------------------
        //  8. DATE PALM GROVES (embankment, courtyard walls, inner courtyards, oasis & far bank)
        // -----------------------------------------------------------------------------

        static void PlaceDatePalmGroves(Transform shadowTr, Material mat, float half,
                                        TrackField field, List<PlacedFootprint> placedBig,
                                        List<Vector3> courtyardPalmSpots, List<OpenSquareSpot> openSquares,
                                        int worldSeed)
        {
            // ---- A. River embankment date palm groups (2-3 palms each along the quay, framing bridge) ----
            float[] embGroupXs = { -102f, -66f, -20f, 32f, 70f, 110f, 162f, 206f };
            for (int g = 0; g < embGroupXs.Length; g++)
            {
                float gx = embGroupXs[g];
                int count = (g == 3 || g == 4 || g == 5) ? 3 : 2;
                for (int k = 0; k < count; k++)
                {
                    float px = gx + (k - (count - 1) * 0.5f) * 5.8f + Random.Range(-0.8f, 0.8f);
                    float nearZ = RiversideLayout.NearBankZ(px);
                    float pz = nearZ + 1.05f + (k % 2) * 0.45f;
                    float py = Mathf.Clamp(field.SampleVisualY(px, pz), -0.35f, -0.06f);
                    Vector3 p = new Vector3(px, py, pz);

                    if (!field.IsClearOfRoad(p, half + 2.85f)) continue;
                    if (!HasSpace(placedBig, p.x, p.z, 1.5f)) continue;

                    int variant = (g + k) & 3;
                    float sc = 0.88f + Random.Range(0f, 0.24f);
                    var palmGo = PlaceSceneryMesh("Trunk", shadowTr, RiversideMeshes.DatePalm(variant),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(palmGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 1.4f));
                }
            }

            // ---- B. Courtyard palms: rising behind every courtyard wall gap AND inside CourtyardBlock courtyards! ----
            var palmSpotsUsed = new List<PlacedFootprint>(160);
            int maxCourtPalms = 44;
            int courtPlaced = 0;
            for (int s = 0; s < courtyardPalmSpots.Count && courtPlaced < maxCourtPalms; s++)
            {
                Vector3 anchor = courtyardPalmSpots[s];
                // Place 1-2 palms per courtyard spot (note: courtyard spots lie inside CourtyardBlock's
                // open inner courtyard, so check against road/river & other palms rather than blockFootprint!).
                int count = (s < 24 || (s % 3 == 0)) ? 2 : 1;
                for (int k = 0; k < count && courtPlaced < maxCourtPalms; k++)
                {
                    Vector2 off = k == 0 ? Vector2.zero : new Vector2(Mathf.Cos(s * 2.1f) * 2.5f, Mathf.Sin(s * 2.1f) * 2.5f);
                    Vector3 p = anchor + new Vector3(off.x, 0f, off.y);
                    if (p.z < RiversideLayout.NearBankZ(p.x) + 3.0f) continue;
                    if (!field.IsClearOfRoad(p, half + 5.8f)) continue;
                    if (!field.IsClearOfShortcut(p, 5.5f)) continue;
                    if (!HasSpace(palmSpotsUsed, p.x, p.z, 2.2f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    float sc = Random.Range(0.88f, 1.22f);
                    var palmGo = PlaceSceneryMesh("Trunk", shadowTr, RiversideMeshes.DatePalm((s + k) & 3),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(palmGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);
                    palmSpotsUsed.Add(new PlacedFootprint(p.x, p.z, 2.1f));
                    courtPlaced++;
                }
            }

            // ---- C. Central infield oasis palm groves & open-square shade palms ----
            Vector3 mid = field.TrackMid;
            Vector3[] oasisCenters =
            {
                mid + new Vector3( -5f, 0f, -6f),
                mid + new Vector3(-92f, 0f, 34f)
            };
            for (int cIdx = 0; cIdx < oasisCenters.Length; cIdx++)
            {
                Vector3 anchor = oasisCenters[cIdx];
                for (int k = 0; k < 5; k++)
                {
                    float ang = (k / 5f) * (Mathf.PI * 2f) + cIdx * 0.8f;
                    float rad = k == 0 ? 1.5f : Random.Range(4.8f, 10.5f);
                    Vector3 p = anchor + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                    if (!field.IsClearOfRoad(p, half + 6f) || !HasSpace(palmSpotsUsed, p.x, p.z, 2.2f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    float sc = Random.Range(0.95f, 1.26f);
                    var palmGo = PlaceSceneryMesh("Trunk", shadowTr, RiversideMeshes.DatePalm((cIdx + k) & 3),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(palmGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);
                    palmSpotsUsed.Add(new PlacedFootprint(p.x, p.z, 2.2f));
                }
            }

            for (int sq = 0; sq < openSquares.Count; sq++)
            {
                var spot = openSquares[sq];
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 p = spot.Center + spot.Along * (k * 6.8f) - spot.FaceRoad * 4.2f;
                    if (!field.IsClearOfRoad(p, half + 5.5f) || !HasSpace(placedBig, p.x, p.z, 2.0f)) continue;
                    p.y = field.SampleVisualY(p.x, p.z);
                    var palmGo = PlaceSceneryMesh("Trunk", shadowTr, RiversideMeshes.DatePalm((sq + k + 4) & 3),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * 1.08f, castShadows: true);
                    AddSimpleCapsuleCollider(palmGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 1.8f));
                }
            }

            // ---- D. Lush far-bank date palm ribbon along the Tigris water's edge ----
            for (float fx = -190f; fx <= 295f; fx += 38f)
            {
                int count = (ModHash(worldSeed + Mathf.RoundToInt(fx), 2) == 0) ? 3 : 2;
                for (int k = 0; k < count; k++)
                {
                    float px = fx + (k - 1) * 4.8f;
                    float farZ = RiversideLayout.FarBankZ(px);
                    Vector3 p = new Vector3(px, 0f, farZ - 4.0f - (k % 2) * 3.0f);
                    if (!HasSpace(placedBig, p.x, p.z, 2.0f)) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    float sc = Random.Range(0.92f, 1.24f);
                    var palmGo = PlaceSceneryMesh("Trunk", shadowTr, RiversideMeshes.DatePalm((k + Mathf.Abs(Mathf.RoundToInt(fx))) & 3),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: false);
                    AddSimpleCapsuleCollider(palmGo, new Vector3(0f, 3.2f, 0f), 0.34f, 6.4f);
                    placedBig.Add(new PlacedFootprint(p.x, p.z, 1.8f));
                }
            }
        }
    }
}
