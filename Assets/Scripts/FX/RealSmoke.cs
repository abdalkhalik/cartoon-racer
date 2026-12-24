using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Shared photorealistic smoke and steam plume builder used by Robot Factory, Steel Yard,
    /// Volcano (Ember Ridge / Ash Battalion) and any other real-look level.
    /// Produces a single prewarmed <see cref="ParticleSystem"/> with soft lumpy cloud puffs,
    /// sun-side gradient shading, wind drift, zero collision, zero shadows, and 260 m distance
    /// culling (zero per-frame allocations).
    /// Callers pick at most 10 plumes nearest to the track per level.
    /// </summary>
    public static class RealSmoke
    {
        const float CullDistanceMetres = 260f;
        const float CullDistanceSq = CullDistanceMetres * CullDistanceMetres;

        static Texture2D _lumpySmokeSheet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _lumpySmokeSheet = null;
        }

        /// <summary>
        /// Spawns a single prewarmed soft smoke/steam plume at <paramref name="pos"/>.
        /// Best tier uses full particle count (14..22); Balanced uses half (7..11).
        /// </summary>
        public static GameObject Plume(Transform parent, Vector3 pos, float height, float width,
                                       Color colour, float speed, int seed)
        {
            float safeHeight = Mathf.Max(2.0f, height);
            float safeWidth = Mathf.Max(0.45f, width);
            float riseSpeed = Mathf.Max(0.45f, speed);

            int h = seed * 73856093 ^ 0x5A17D3;
            int fullCount = 14 + ((h & 0x7fffffff) % 9); // 14..22 big soft puffs on Best
            bool isBest = LookSettings.Current == LookTier.Best;
            int targetCount = isBest ? fullCount : Mathf.Max(7, (fullCount + 1) / 2);

            float lifetime = Mathf.Clamp(safeHeight / riseSpeed, 3.2f, 16.0f);
            float emissionRate = targetCount / lifetime;

            // At least 60 % overlap between consecutive puffs: the rise distance between two births must
            // stay below 40 % of the smallest newborn puff. First add puffs (thin plumes are cheap), then widen.
            float riseAtBirth = riseSpeed * (0.47f + 0.66f);          // mean start speed + velocityOverLifetime at t = 0
            float birthSizeMin = safeWidth * 1.05f * 0.68f;           // startSize min * sizeOverLifetime at t = 0
            float maxSpacing = birthSizeMin * 0.40f;
            float spacing = riseAtBirth / Mathf.Max(0.01f, emissionRate);
            if (spacing > maxSpacing)
            {
                int countCap = isBest ? 40 : 22;
                int needed = Mathf.CeilToInt(riseAtBirth * lifetime / Mathf.Max(0.01f, maxSpacing));
                targetCount = Mathf.Clamp(needed, targetCount, countCap);
                emissionRate = targetCount / lifetime;
                spacing = riseAtBirth / Mathf.Max(0.01f, emissionRate);
            }
            float startSizeScale = Mathf.Clamp(spacing / Mathf.Max(0.01f, maxSpacing), 1f, 2.5f);

            // Prevailing downwind direction with slight deterministic variation per stack.
            float yawOffset = (Hash01(seed, 19) - 0.5f) * 18f;
            Vector3 windDir = Quaternion.Euler(0f, yawOffset, 0f) * new Vector3(0.84f, 0f, 0.54f).normalized;
            float windSpeed = riseSpeed * Mathf.Lerp(0.75f, 1.15f, Hash01(seed, 37));

            // Sun-side lighting gradient: brighter toward the active sun, cooler shadowed underside.
            Color sunCol = new Color(1.00f, 0.96f, 0.90f, 1f);
            if (RenderSettings.sun != null)
                sunCol = RenderSettings.sun.color;

            // Keep peak particle alpha soft (~0.22) so overlapping puffs build volumetric haze without harsh edges.
            float peakAlpha = 0.22f;
            if (colour.a > 0.01f && colour.a < 0.22f)
                peakAlpha = colour.a;
            Color baseRgb = new Color(colour.r, colour.g, colour.b, 1f);
            Color sunSide = Color.Lerp(baseRgb, Color.Lerp(Color.white, sunCol, 0.45f), 0.34f);
            Color shadeSide = new Color(
                Mathf.Clamp01(baseRgb.r * 0.66f),
                Mathf.Clamp01(baseRgb.g * 0.68f),
                Mathf.Clamp01(baseRgb.b * 0.74f),
                1f);
            sunSide.a = peakAlpha;
            shadeSide.a = peakAlpha;

            var go = new GameObject("RealSmokePlume");
            if (parent != null)
                go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false;
            ps.randomSeed = (uint)((seed == 0 ? 1 : seed) & 0x7fffffff);

            // Main module: looping, prewarmed, world-space drift, bigger overlapping soft puffs.
            var main = ps.main;
            main.duration = lifetime;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.90f, lifetime * 1.14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(riseSpeed * 0.38f, riseSpeed * 0.56f);
            main.startSize = new ParticleSystem.MinMaxCurve(safeWidth * 1.05f * startSizeScale, safeWidth * 1.48f * startSizeScale);
            // Gentle start angle keeps RealPuffs' upper-left lighting naturally oriented toward sky/sun.
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.36f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(shadeSide, sunSide);
            main.gravityModifier = 0f;
            main.maxParticles = targetCount + 2;

            // Steady continuous emission tuned to hold targetCount live particles.
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(emissionRate);

            // Compact circular mouth emitter pointing straight up out of the stack/vent.
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = safeWidth * 0.30f;
            shape.radiusThickness = 0.70f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            // Smooth upward rise tapering off as wind bends the plume horizontally downwind (more overlap!).
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            AnimationCurve windRamp = new AnimationCurve(
                new Keyframe(0.00f, 0.18f),
                new Keyframe(0.35f, 0.72f),
                new Keyframe(1.00f, 1.18f));
            AnimationCurve riseCurve = new AnimationCurve(
                new Keyframe(0.00f, 0.66f),
                new Keyframe(0.45f, 0.48f),
                new Keyframe(1.00f, 0.20f));
            vel.x = new ParticleSystem.MinMaxCurve(windDir.x * windSpeed, windRamp);
            vel.y = new ParticleSystem.MinMaxCurve(riseSpeed, riseCurve);
            vel.z = new ParticleSystem.MinMaxCurve(windDir.z * windSpeed, windRamp);

            // Billows expand generously so adjacent puffs overlap smoothly across the whole plume.
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0.00f, 0.68f),
                new Keyframe(0.28f, 1.48f),
                new Keyframe(0.68f, 2.45f),
                new Keyframe(1.00f, 3.35f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            // Gentle slow rolling turn so puffs feel alive while preserving upper-left sun shading.
            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);

            // Sun-lit colour & smooth fade-in / fade-out envelope (peak multiplier 1.0 -> final alpha ~0.22).
            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.84f, 0.85f, 0.88f), 0.00f),
                    new GradientColorKey(new Color(0.96f, 0.96f, 0.96f), 0.30f),
                    new GradientColorKey(Color.white, 0.68f),
                    new GradientColorKey(new Color(0.95f, 0.96f, 0.98f), 1.00f)
                },
                new[]
                {
                    new GradientAlphaKey(0.00f, 0.00f),
                    new GradientAlphaKey(1.00f, 0.12f),
                    new GradientAlphaKey(0.92f, 0.48f),
                    new GradientAlphaKey(0.42f, 0.78f),
                    new GradientAlphaKey(0.00f, 1.00f)
                });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            // Mild turbulence breaks up regular spacing without heavy mobile cost.
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = safeWidth * 0.13f;
            noise.frequency = 0.24f;
            noise.scrollSpeed = 0.18f;
            noise.damping = true;
            noise.octaveCount = 1;
            noise.quality = ParticleSystemNoiseQuality.Low;

            // Use shared FXTextures.RealPuffs (4x4, top two rows = tiles 0..7 lumpy upper-left lit puffs),
            // falling back to our own procedural 2x2 lumpy smoke sheet if RealPuffs is unavailable.
            Texture2D puffTex = FXTextures.HasRealPuffs ? FXTextures.RealPuffs : null;
            bool useRealPuffs = puffTex != null;
            if (!useRealPuffs)
                puffTex = GetLumpySmokeSheet();

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = useRealPuffs ? 4 : 2;
            sheet.numTilesY = useRealPuffs ? 4 : 2;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.cycleCount = 1;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            // WholeSheet normalized 0..0.499 selects tiles 0..7 (top two rows of the 4x4 atlas) at random.
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, useRealPuffs ? (7.99f / 16f) : 0.99f);

            // Explicitly disable collision.
            var collision = ps.collision;
            collision.enabled = false;

            // Unlit soft alpha-blended particle material shared with the rest of the project's FX.
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.alignment = ParticleSystemRenderSpace.View;
            psr.sortMode = ParticleSystemSortMode.Distance;
            psr.minParticleSize = 0.0f;
            psr.maxParticleSize = 1.25f;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.sharedMaterial = MatFactory.ParticleAlpha(puffTex, Color.white, queueOffset: 2, doubleSided: false);

            // Pre-populate immediately so frame-0 captures show a full drifting plume.
            ps.Simulate(lifetime, true, true);
            ps.Play(true);

            var culler = go.AddComponent<RealSmokeCuller>();
            culler.Init(ps, psr, pos, seed);

            return go;
        }

        static Texture2D GetLumpySmokeSheet()
        {
            if (_lumpySmokeSheet != null)
                return _lumpySmokeSheet;

            // 2x2 atlas of 128 px soft, multi-lobed lumpy cloud puffs (256x256, straight alpha)
            // with gentle upper-sunlit billow shading and guaranteed zero-alpha tile borders.
            const int tiles = 2;
            const int cell = 128;
            const int atlasRes = tiles * cell;
            var pixels = new Color32[atlasRes * atlasRes];
            float inv = 1f / (cell - 1);

            // Predefined organic multi-lobe offsets per tile (5 overlapping soft lobes each).
            Vector3[][] tileLobes =
            {
                new[] { new Vector3(0.00f,  0.02f, 0.56f), new Vector3(-0.26f,  0.16f, 0.40f), new Vector3( 0.28f,  0.10f, 0.42f), new Vector3(-0.18f, -0.22f, 0.38f), new Vector3( 0.22f, -0.20f, 0.36f) },
                new[] { new Vector3(0.02f,  0.00f, 0.54f), new Vector3(-0.28f, -0.06f, 0.42f), new Vector3( 0.24f,  0.22f, 0.38f), new Vector3( 0.26f, -0.18f, 0.40f), new Vector3(-0.12f,  0.26f, 0.36f) },
                new[] { new Vector3(-0.02f, 0.04f, 0.55f), new Vector3( 0.28f,  0.02f, 0.41f), new Vector3(-0.24f,  0.22f, 0.37f), new Vector3(-0.24f, -0.18f, 0.39f), new Vector3( 0.14f, -0.26f, 0.35f) },
                new[] { new Vector3(0.00f, -0.02f, 0.56f), new Vector3(-0.22f,  0.20f, 0.40f), new Vector3( 0.26f,  0.18f, 0.38f), new Vector3(-0.26f, -0.14f, 0.38f), new Vector3( 0.20f, -0.22f, 0.40f) }
            };

            for (int ty = 0; ty < tiles; ty++)
            {
                for (int tx = 0; tx < tiles; tx++)
                {
                    int frame = ty * tiles + tx;
                    Vector3[] lobes = tileLobes[frame];
                    float ox = 13.7f + frame * 37.3f;
                    float oy = 29.1f + frame * 51.9f;
                    int baseX = tx * cell;
                    int baseY = ty * cell;

                    for (int ly = 0; ly < cell; ly++)
                    {
                        float ny = ly * inv * 2f - 1f;
                        int row = (baseY + ly) * atlasRes;

                        for (int lx = 0; lx < cell; lx++)
                        {
                            float nx = lx * inv * 2f - 1f;

                            // 3-octave FBM noise perturbs the multi-lobe silhouette into fluffy clouds.
                            float n1 = SmoothNoise(nx * 2.4f + ox, ny * 2.4f + oy);
                            float n2 = SmoothNoise(nx * 5.1f + ox + 17.3f, ny * 5.1f + oy + 9.1f);
                            float n3 = SmoothNoise(nx * 10.2f + ox + 41.7f, ny * 10.2f + oy + 23.5f);
                            float fbm = n1 * 0.54f + n2 * 0.30f + n3 * 0.16f;

                            float density = 0f;
                            float lobeLit = 0f;
                            for (int l = 0; l < lobes.Length; l++)
                            {
                                float dx = nx - lobes[l].x;
                                float dy = ny - lobes[l].y;
                                float lr = lobes[l].z;
                                float dist = Mathf.Sqrt(dx * dx + dy * dy) / lr;
                                float pDist = dist + (0.50f - fbm) * 0.42f;
                                float d = 1f - SmoothStep(0.18f, 1.02f, pDist);
                                if (d > density)
                                {
                                    density = d;
                                    // Gentle upper-left sun highlight inside each cloud lobe.
                                    lobeLit = Mathf.Clamp01(0.55f + (dy / lr) * 0.34f - (dx / lr) * 0.14f);
                                }
                                else
                                {
                                    density = Mathf.Clamp01(density + d * 0.28f);
                                }
                            }

                            // Strict zero-alpha margin inside each 128 px tile prevents atlas bleeding across mips.
                            float boxEdge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                            float rad = Mathf.Sqrt(nx * nx + ny * ny);
                            float guard = (1f - SmoothStep(0.74f, 0.90f, boxEdge))
                                        * (1f - SmoothStep(0.76f, 0.94f, rad));
                            float alpha = Mathf.Clamp01(density * guard);
                            alpha = alpha * alpha * (3f - 2f * alpha);

                            // Soft volumetric shading: brighter sunlit top billows, softly shadowed lower rim.
                            float topGrad = Mathf.Clamp01(0.52f + ny * 0.46f);
                            float billow = Mathf.Lerp(0.70f, 1.00f, topGrad * 0.56f + lobeLit * 0.28f + fbm * 0.16f);
                            byte rgb = (byte)Mathf.Clamp(Mathf.RoundToInt(billow * 255f), 0, 255);
                            byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 242f), 0, 255);
                            pixels[row + baseX + lx] = new Color32(rgb, rgb, rgb, aByte);
                        }
                    }
                }
            }

            var tex = new Texture2D(atlasRes, atlasRes, TextureFormat.RGBA32, true, false);
            tex.name = "FX_Tex_RealSmokeLumpy";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 1;
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            _lumpySmokeSheet = tex;
            return _lumpySmokeSheet;
        }

        static float Hash01(int seed, int salt)
        {
            int n = seed * 374761393 + salt * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= n >> 16;
            return (n & 0x7fffffff) / (float)0x7fffffff;
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(1e-5f, b - a));
            return t * t * (3f - 2f * t);
        }

        static float SmoothNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            float v00 = Hash01(ix, iy);
            float v10 = Hash01(ix + 1, iy);
            float v01 = Hash01(ix, iy + 1);
            float v11 = Hash01(ix + 1, iy + 1);

            return Mathf.Lerp(Mathf.Lerp(v00, v10, ux), Mathf.Lerp(v01, v11, ux), uy);
        }

        /// <summary>
        /// Zero-allocation distance culler pausing and hiding plumes beyond 260 m from the active camera.
        /// </summary>
        sealed class RealSmokeCuller : MonoBehaviour
        {
            ParticleSystem _ps;
            ParticleSystemRenderer _psr;
            Vector3 _pos;
            int _frameOffset;
            bool _visible = true;

            public void Init(ParticleSystem ps, ParticleSystemRenderer psr, Vector3 pos, int seed)
            {
                _ps = ps;
                _psr = psr;
                _pos = pos;
                _frameOffset = seed & 7;
                _visible = true;
            }

            void LateUpdate()
            {
                if (((Time.frameCount + _frameOffset) & 7) != 0)
                    return;
                if (_ps == null || _psr == null)
                    return;

                Camera cam = Camera.main;
                if (cam == null)
                    return;

                Vector3 d = cam.transform.position - _pos;
                bool inside = (d.x * d.x + d.y * d.y + d.z * d.z) <= CullDistanceSq;
                if (inside == _visible)
                    return;

                _visible = inside;
                _psr.enabled = inside;
                if (inside)
                    _ps.Play(false);
                else
                    _ps.Pause(false);
            }
        }
    }
}
