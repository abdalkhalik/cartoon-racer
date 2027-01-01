using System;
using System.Collections.Generic;
using System.Globalization;
using CartoonRacer;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Checks the graphics levels without a phone: which level Automatic picks for which graphics chip
    /// (High for unknown ones), picture sizes, what a level sets in the renderer, choices of older versions,
    /// and what the frame time watch does with model phones. Prints one GRAPHICSCHECK PASS/FAIL line per
    /// check and exits 1 on failure.
    /// </summary>
    public static class GraphicsCheck
    {
        static int _passed;
        static int _failed;

        [MenuItem("Tools/Cartoon Racer/Run Graphics Check")]
        public static void Run()
        {
            _passed = 0;
            _failed = 0;
            GraphicsLevel? prevLevel = LookSettings.LevelOverride;
            LookTier? prevTier = LookSettings.Override;
            try
            {
                RunCheck("known_chips", CheckKnownChips);
                RunCheck("unknown_is_high", CheckUnknownIsHigh);
                RunCheck("weak_phones_low", CheckWeakPhones);
                RunCheck("computers", CheckComputers);
                RunCheck("renderers", CheckRenderers);
                RunCheck("haze_in_builds", CheckHazeInBuilds);
                RunCheck("view_ends_with_haze", CheckViewEndsWithHaze);
                RunCheck("picture_sizes", CheckPictureSizes);
                RunCheck("old_choices", CheckOldChoices);
                RunCheck("override_levels", CheckOverrides);
                RunCheck("levels_set_and_reset", CheckApply);
                RunCheck("watch_smooth_phone", CheckSmoothPhone);
                RunCheck("watch_steady_30", CheckSteady30);
                RunCheck("watch_unknown_weak_phone", CheckUnknownWeakPhone);
                RunCheck("watch_nearly_smooth", CheckNearlySmooth);
                RunCheck("watch_processor_limit", CheckProcessorLimit);
                RunCheck("watch_held_at_30", CheckHeldAt30);
                RunCheck("watch_high_too_slow", CheckHighTooSlow);
                RunCheck("watch_far_too_weak", CheckFarTooWeak);
                RunCheck("watch_ultra_too_much", CheckUltraTooMuch);
                RunCheck("watch_short_hiccups", CheckHiccups);
                RunCheck("watch_hot_phone", CheckHotPhone);
                RunCheck("watch_new_level_is_fresh", CheckNewLevelIsFresh);
                RunCheck("watch_restless_race", CheckRestlessRace);
                RunCheck("watch_short_jam", CheckShortJam);
                RunCheck("step_down_twice", CheckStepDownTwice);
                RunCheck("lamps_after_low", CheckLampsAfterLow);
            }
            finally
            {
                LookSettings.LevelOverride = prevLevel;
                LookSettings.Override = prevTier;
                GraphicsQuality.Reset();
            }

            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "GRAPHICSCHECK SUMMARY passed={0} failed={1}", _passed, _failed));
            if (Application.isBatchMode)
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        static void RunCheck(string name, Func<string> body)
        {
            try
            {
                string detail = body();
                _passed++;
                Debug.Log("GRAPHICSCHECK PASS " + name + " | " + detail);
            }
            catch (Exception e)
            {
                _failed++;
                Debug.Log("GRAPHICSCHECK FAIL " + name + " | " + e.Message);
            }
        }

        static void Must(bool ok, string what)
        {
            if (!ok) throw new Exception(what);
        }

        static string N(float v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        // =====================================================================================
        //  AUTOMATIC: WHICH LEVEL FOR WHICH PHONE
        // =====================================================================================

        static GraphicsLevel Level(string gpu, int memoryMB = 7600, int cores = 8, bool compute = true, int shaderLevel = 50)
        {
            string reason;
            return DeviceTier.LevelForPhone(gpu, memoryMB, cores, compute, shaderLevel, out reason);
        }

        static GraphicsLevel Computer(string gpu, int videoMB = 8000, int memoryMB = 16000, int processors = 8, int shaderLevel = 50)
        {
            string reason;
            return DesktopTier.LevelFor(gpu, videoMB, memoryMB, processors, shaderLevel, out reason);
        }

        static string CheckComputers()
        {
            var expected = new Dictionary<string, GraphicsLevel>
            {
                { "NVIDIA GeForce RTX 3070 Laptop GPU", GraphicsLevel.Ultra }, // measured: 60 with 10 to 20 % load
                { "NVIDIA GeForce RTX 5060", GraphicsLevel.Ultra },
                { "NVIDIA RTX A2000 Laptop GPU", GraphicsLevel.Ultra },
                { "NVIDIA GeForce GTX 1650", GraphicsLevel.Ultra },
                { "NVIDIA GeForce GTX 1060 6GB", GraphicsLevel.Ultra },
                { "NVIDIA GeForce GTX 1050", GraphicsLevel.High },
                { "NVIDIA GeForce GTX 970", GraphicsLevel.Ultra },
                { "NVIDIA GeForce GTX 960M", GraphicsLevel.High },
                { "NVIDIA GeForce GTX 750 Ti", GraphicsLevel.Medium },
                { "NVIDIA GeForce MX150", GraphicsLevel.Medium },
                { "NVIDIA GeForce GT 1030", GraphicsLevel.Medium },
                { "NVIDIA GeForce GT 710", GraphicsLevel.Low },
                { "NVIDIA GeForce 940MX", GraphicsLevel.Medium },
                { "NVIDIA GeForce 210", GraphicsLevel.Low },
                { "Intel(R) UHD Graphics 620", GraphicsLevel.Medium },
                { "Intel(R) UHD Graphics", GraphicsLevel.Medium },
                { "Intel(R) HD Graphics 520", GraphicsLevel.Medium },
                { "Intel(R) HD Graphics 5500", GraphicsLevel.Medium },
                { "Intel(R) HD Graphics 4000", GraphicsLevel.Low },
                { "Intel(R) HD Graphics", GraphicsLevel.Low },
                { "Intel(R) Iris(R) Plus Graphics", GraphicsLevel.Medium },
                { "Intel(R) Iris(R) Xe Graphics", GraphicsLevel.Medium },
                { "Intel(R) Arc(TM) A750 Graphics", GraphicsLevel.Ultra },
                { "Intel(R) Arc(TM) B580 Graphics", GraphicsLevel.Ultra },
                { "Intel(R) Arc(TM) A380 Graphics", GraphicsLevel.High },
                { "Intel(R) Arc(TM) Graphics", GraphicsLevel.High },
                { "Intel(R) Arc(TM) 140V GPU (16GB)", GraphicsLevel.High },
                { "AMD Radeon RX 580 Series", GraphicsLevel.Ultra },
                { "AMD Radeon RX 6600", GraphicsLevel.Ultra },
                { "AMD Radeon RX 9070 XT", GraphicsLevel.Ultra },
                { "Radeon RX 560 Series", GraphicsLevel.High },
                { "Radeon RX Vega", GraphicsLevel.Ultra },
                { "AMD Radeon(TM) Graphics", GraphicsLevel.Medium },
                { "AMD Radeon(TM) Vega 8 Graphics", GraphicsLevel.Medium },
                { "AMD Radeon(TM) R5 Graphics", GraphicsLevel.Medium },
                { "AMD Radeon(TM) 780M", GraphicsLevel.High },
                { "AMD Radeon(TM) 780M Graphics", GraphicsLevel.High },
                { "AMD Radeon(TM) 610M", GraphicsLevel.Medium },
                { "Qualcomm(R) Adreno(TM) X1-85 GPU", GraphicsLevel.High },
                { "Qualcomm(R) Adreno(TM) 680 GPU", GraphicsLevel.Medium },
                { "Microsoft Basic Render Driver", GraphicsLevel.Low },
                { "Some New Card 9000", GraphicsLevel.High },
                { "", GraphicsLevel.High },
            };
            foreach (KeyValuePair<string, GraphicsLevel> e in expected)
            {
                GraphicsLevel got = Computer(e.Key);
                Must(got == e.Value, e.Key + ": " + got + " instead of " + e.Value);
            }

            const string strong = "NVIDIA GeForce RTX 3070 Laptop GPU";
            Must(Computer(strong, 8000, 3000) == GraphicsLevel.Low, "3 GB of memory");
            Must(Computer(strong, 8000, 16000, 2) == GraphicsLevel.Low, "two processors");
            Must(Computer(strong, 8000, 16000, 4) == GraphicsLevel.High, "Ultra with a small processor");
            Must(Computer(strong, 2000) == GraphicsLevel.High, "Ultra with 2 GB on the card");
            Must(Computer(strong, 8000, 16000, 8, 40) == GraphicsLevel.Low, "old shader model");

            // 1920 x 1080 is drawn in full from Medium on; a 4K screen only at Ultra.
            const float hd = 1920f * 1080f, fourK = 3840f * 2160f;
            Must(DesktopTier.RenderScale(GraphicsLevel.Medium, hd, 1f) > 0.99f, "Medium smaller than 1080p");
            Must(DesktopTier.RenderScale(GraphicsLevel.Low, hd, 0.8f) > 0.79f, "Low smaller than before at 1080p");
            Must(DesktopTier.RenderScale(GraphicsLevel.Medium, fourK, 1f) < 0.52f, "Medium at 4K too big");
            Must(DesktopTier.RenderScale(GraphicsLevel.High, fourK, 1f) < 0.70f, "High at 4K too big");
            Must(DesktopTier.RenderScale(GraphicsLevel.Ultra, fourK, 1f) > 0.99f, "Ultra must be full size");
            return expected.Count + " cards";
        }

        static string CheckRenderers()
        {
            foreach (string name in new[] { "PC_RPAsset", "Mobile_RPAsset" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/" + name + ".asset");
                Must(asset != null, name + " missing");
                ReadOnlySpan<ScriptableRendererData> list = asset.rendererDataList;
                foreach (GraphicsLevel level in Enum.GetValues(typeof(GraphicsLevel)))
                {
                    int slot = GraphicsQuality.RendererFor(level, name);
                    Must(slot < list.Length && list[slot] != null, name + " has no renderer " + slot);
                    bool occlusion = false;
                    foreach (ScriptableRendererFeature feature in list[slot].rendererFeatures)
                        occlusion |= feature is ScreenSpaceAmbientOcclusion && feature.isActive;
                    Must(occlusion == (level == GraphicsLevel.Ultra), name + " " + level + ": ambient occlusion " + occlusion);
                }
                // No program of the game reads them, and each costs a copy of the whole picture.
                Must(!asset.supportsCameraDepthTexture && !asset.supportsCameraOpaqueTexture, name + " copies the picture for nothing");
            }
            return "ambient occlusion only at Ultra";
        }

        // The only scene has no fog, because the world is built in code. Left to itself Unity therefore takes the haze out
        // of every program of a build, and it was missing in all phone packages from 1.2 to 1.5.
        static string CheckHazeInBuilds()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            Must(settings.FindProperty("m_FogStripping").intValue == 1, "Unity decides about the haze: it must be Custom");
            Must(settings.FindProperty("m_FogKeepLinear").boolValue, "the linear haze is left out of builds");
            Must(!settings.FindProperty("m_FogKeepExp").boolValue && !settings.FindProperty("m_FogKeepExp2").boolValue,
                "two kinds of haze nobody uses are in the build");
            return "linear haze stays in";
        }

        static string CheckViewEndsWithHaze()
        {
            var sun = new GameObject("GraphicsCheckSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            var cam = new GameObject("GraphicsCheckCamera").AddComponent<Camera>();
            float View(GraphicsLevel level, int track)
            {
                LookSettings.LevelOverride = level;
                WorldLook.Apply(Levels.All[track].MakeDef(), cam, sun, new Bounds(Vector3.zero, Vector3.one * 200f));
                return cam.farClipPlane;
            }
            try
            {
                foreach (int track in new[] { 15, 20 }) // Pine Hollow, Croc Creek
                {
                    float view = View(GraphicsLevel.Medium, track);
                    Must(view > RenderSettings.fogEndDistance && view < RenderSettings.fogEndDistance + 20f,
                        $"track {track} at Medium: view {view:F0} m, haze to {RenderSettings.fogEndDistance:F0} m");
                    Must(View(GraphicsLevel.High, track) == WorldLook.FarthestView, $"track {track}: shorter view at High");
                }
                Must(View(GraphicsLevel.Medium, 22) == WorldLook.FarthestView, "shorter view in the mine, where rocks stand out");
                View(GraphicsLevel.Medium, 20);
                WorldLook.Cleanup();
                Must(cam.farClipPlane == WorldLook.FarthestView, "the shorter view stays after the race");
            }
            finally
            {
                LookSettings.LevelOverride = null;
                WorldLook.Cleanup();
                UnityEngine.Object.DestroyImmediate(sun.gameObject);
                UnityEngine.Object.DestroyImmediate(cam.gameObject);
            }
            return "Croc Creek and Pine Hollow at Medium, nowhere else";
        }

        static string CheckKnownChips()
        {
            var expected = new Dictionary<string, GraphicsLevel>
            {
                { "Mali-G76 MC4", GraphicsLevel.Medium },          // Redmi Note 8 Pro, measured
                { "Adreno (TM) 505", GraphicsLevel.Low },
                { "Adreno (TM) 610", GraphicsLevel.Low },
                { "Adreno (TM) 618", GraphicsLevel.Medium },
                { "Adreno (TM) 642L", GraphicsLevel.Medium },
                { "Adreno (TM) 650", GraphicsLevel.Medium },       // High would be 40 to 50 pictures a second
                { "Adreno (TM) 730", GraphicsLevel.High },
                { "Adreno (TM) 740", GraphicsLevel.Ultra },
                { "Adreno (TM) 830", GraphicsLevel.Ultra },
                { "ANGLE (Qualcomm, Adreno (TM) 750, OpenGL ES 3.2)", GraphicsLevel.Ultra },
                { "Mali-T830", GraphicsLevel.Low },
                { "Mali-450 MP", GraphicsLevel.Low },
                { "Mali-G52 MC2", GraphicsLevel.Low },
                { "Mali-G52", GraphicsLevel.Low },
                { "Mali-G57 MC2", GraphicsLevel.Medium },
                { "Mali-G68 MC4", GraphicsLevel.Medium },
                { "Mali-G710 MC10", GraphicsLevel.High },
                { "Mali-G71", GraphicsLevel.Low },                 // mostly the two cores of cheap phones
                { "Mali-G72", GraphicsLevel.Low },                 // Galaxy A50, A51: three cores
                { "Mali-G72 MP18", GraphicsLevel.Medium },
                { "Mali-G615 MC2", GraphicsLevel.Medium },
                { "Mali-G615", GraphicsLevel.High },
                { "Mali-G715-Immortalis MC11", GraphicsLevel.Ultra },
                { "Immortalis-G925", GraphicsLevel.Ultra },
                { "PowerVR Rogue GE8320", GraphicsLevel.Low },
                { "PowerVR GE8320", GraphicsLevel.Low },
                { "IMG BXE-2-32", GraphicsLevel.Low },
                { "PowerVR BXM-8-256", GraphicsLevel.Medium },
                { "ANGLE (Samsung Xclipse 940) on Vulkan 1.3.231", GraphicsLevel.Ultra },
                { "Apple A10 GPU", GraphicsLevel.Medium },
                { "Apple A12 GPU", GraphicsLevel.Medium },
                { "Apple A13 GPU", GraphicsLevel.High },
                { "Apple A15 GPU", GraphicsLevel.High },
                { "Apple A17 Pro GPU", GraphicsLevel.Ultra },
                { "Apple A18 Pro GPU", GraphicsLevel.Ultra },
                { "Apple M2 GPU", GraphicsLevel.Ultra },
            };
            foreach (KeyValuePair<string, GraphicsLevel> e in expected)
            {
                GraphicsLevel got = Level(e.Key);
                Must(got == e.Value, e.Key + ": " + got + " instead of " + e.Value
                    + " (strength " + N(DeviceTier.GpuStrength(e.Key)) + ")");
            }
            // A newer chip of the same series is at least as good as the older one.
            Must(DeviceTier.GpuStrength("Adreno (TM) 840") >= DeviceTier.GpuStrength("Adreno (TM) 830"), "newer Adreno weaker");
            Must(DeviceTier.GpuStrength("Apple A21 GPU") >= DeviceTier.GpuStrength("Apple A19 GPU"), "newer Apple chip weaker");
            Must(Level("Adreno (TM) 740", 3900) != GraphicsLevel.Ultra, "Ultra with 4 GB of memory");
            return expected.Count + " chips as expected, G76 MC4 = " + N(DeviceTier.GpuStrength("Mali-G76 MC4"));
        }

        static string CheckUnknownIsHigh()
        {
            foreach (string gpu in new[] { "", null, "Something New 9000", "NVIDIA Tegra X1", "Mali-G1-Ultra MC12", "Mali-G999 MC8", "Adreno (TM) 960", "PowerVR DXT-48-1536" })
                Must(Level(gpu) == GraphicsLevel.High, "'" + gpu + "' gives " + Level(gpu));
            return "High for 8 chips nobody told the game about";
        }

        static string CheckWeakPhones()
        {
            Must(Level("Adreno (TM) 740", 2800) == GraphicsLevel.Low, "3 GB of memory");
            Must(Level("Something New 9000", 2800) == GraphicsLevel.Low, "unknown chip with 3 GB of memory");
            Must(Level("Adreno (TM) 740", 7600, 4) == GraphicsLevel.Low, "4 processor cores");
            Must(Level("Adreno (TM) 740", 7600, 8, false) == GraphicsLevel.Low, "no compute shaders");
            Must(Level("Adreno (TM) 740", 7600, 8, true, 30) == GraphicsLevel.Low, "old shader level");
            Must(Level("Mali-G76 MC4", 3700) == GraphicsLevel.Medium, "4 GB of memory is enough for Medium");
            return "little memory, few cores and old drivers give Low";
        }

        // =====================================================================================
        //  WHAT A LEVEL SETS
        // =====================================================================================

        static string CheckPictureSizes()
        {
            string text = "";
            foreach (int[] s in new[] { new[] { 1600, 720 }, new[] { 2340, 1080 }, new[] { 3200, 1440 }, new[] { 2560, 1600 } })
            {
                float pixels = (float)s[0] * s[1], last = 0f;
                text += s[0] + "x" + s[1] + ":";
                foreach (GraphicsLevel level in Enum.GetValues(typeof(GraphicsLevel)))
                {
                    float scale = GraphicsQuality.PhoneRenderScale(level, pixels);
                    text += " " + N(scale);
                    Must(scale >= GraphicsQuality.MinRenderScale && scale <= 1f, level + " scale " + N(scale));
                    if (level > GraphicsLevel.Medium)
                        Must(scale >= last - 0.001f, level + " is smaller than the level below on " + s[0] + "x" + s[1]);
                    last = scale;
                }
                text += "; ";
            }
            Must(GraphicsQuality.PhoneRenderScale(GraphicsLevel.Medium, 1600f * 720f) == 1f, "a 720p phone draws Medium at full size");
            Must(GraphicsQuality.PhoneRenderScale(GraphicsLevel.Ultra, 2340f * 1080f) == 1f, "a 1080p phone draws Ultra at full size");
            return text;
        }

        static string CheckOldChoices()
        {
            Must(LookSettings.FromOldVersion(0) == GraphicsChoice.Low, "Light");
            foreach (int old in new[] { -1, 1, 2, 7 })
                Must(LookSettings.FromOldVersion(old) == GraphicsChoice.Automatic, "old choice " + old);
            return "Light stays Low, everything else is decided afresh";
        }

        static string CheckOverrides()
        {
            LookSettings.LevelOverride = null;
            foreach (LookTier tier in Enum.GetValues(typeof(LookTier)))
            {
                LookSettings.Override = tier;
                Must(LookSettings.Current == tier, "world " + LookSettings.Current + " instead of " + tier);
                Must(!LookSettings.IsAutomatic, "automatic while a tool decides");
            }
            LookSettings.Override = LookTier.Balanced;
            Must(LookSettings.Level == GraphicsLevel.High, "the standard world is High");
            LookSettings.LevelOverride = GraphicsLevel.Medium;
            Must(LookSettings.Level == GraphicsLevel.Medium && LookSettings.Current == LookTier.Balanced, "Medium builds the standard world");
            LookSettings.LevelOverride = null;
            LookSettings.Override = null;
            return "tools get exactly what they ask for";
        }

        static string CheckApply()
        {
            UniversalRenderPipelineAsset urp = GraphicsQuality.Asset;
            Must(urp != null, "no render pipeline");
            GraphicsQuality.Reset();
            float scale = urp.renderScale, distance = urp.shadowDistance;
            int map = urp.mainLightShadowmapResolution, cascades = urp.shadowCascadeCount, samples = urp.msaaSampleCount;

            foreach (GraphicsLevel level in Enum.GetValues(typeof(GraphicsLevel)))
            {
                GraphicsQuality.Apply(level);
                Must(Shader.IsKeywordEnabled("_CR_LIGHT") == (level == GraphicsLevel.Low), level + ": _CR_LIGHT");
                Must(Shader.IsKeywordEnabled("_CR_MID") == (level == GraphicsLevel.Medium), level + ": _CR_MID");
                Must(Shader.IsKeywordEnabled("_CR_RICH") == (level == GraphicsLevel.Ultra), level + ": _CR_RICH");
                if (level == GraphicsLevel.Medium)
                    Must(urp.shadowDistance <= 45.01f && urp.shadowCascadeCount == 1, "Medium shadows " + urp.shadowDistance + " m, " + urp.shadowCascadeCount);
                Must(urp.msaaSampleCount == (GraphicsQuality.HasLightFinish(level) ? Mathf.Max(2, samples) : samples), level + ": " + urp.msaaSampleCount + " samples");
            }
            GraphicsQuality.Reset();
            Must(urp.renderScale == scale && urp.shadowDistance == distance && urp.mainLightShadowmapResolution == map
                && urp.shadowCascadeCount == cascades && urp.msaaSampleCount == samples, "the project's own values did not come back");
            Must(!Shader.IsKeywordEnabled("_CR_MID"), "_CR_MID stays on");
            return "programs and shadows per level, back to scale " + N(scale) + ", " + distance + " m, " + map;
        }

        // =====================================================================================
        //  THE FRAME TIME WATCH WITH MODEL PHONES
        // =====================================================================================

        /// <summary>A phone as far as the watch can tell: frame times out of level and picture size.</summary>
        sealed class ModelPhone
        {
            public GraphicsLevel Level = GraphicsLevel.High;
            public float Scale = 0.8f, FullScale = 0.8f;
            public float Processor = 10f;
            public float HeldAt;
            public Func<GraphicsLevel, float> Fixed = l => 6f;
            public Func<GraphicsLevel, float> PerPixel; // ms at full screen size
            public Func<int, float> Extra = s => 0f;

            public readonly FrameTimeWatch Watch = new FrameTimeWatch();
            public GraphicsLevel? NextRace;
            public bool ForGood; // the step down also counts for the next start of the game
            public int SizeChanges, LevelChanges, LastChange, Seconds;

            public float Work
            {
                get { return Mathf.Max(Processor, Fixed(Level) + PerPixel(Level) * Scale * Scale); }
            }

            public float Ms
            {
                get { return Mathf.Max(Mathf.Max(Work, HeldAt), 16.7f); }
            }

            /// <summary>Every second shows more or less of the world, by up to this share of the work.</summary>
            public void Restless(float share, int seed)
            {
                var random = new System.Random(seed);
                Extra = s => Mathf.Max(16.7f, Work * (1f + share * (2f * (float)random.NextDouble() - 1f))) - Ms;
            }

            public void Race(int seconds)
            {
                Watch.StartRace();
                for (int i = 0; i < seconds; i++)
                {
                    Seconds++;
                    Watch.Second(Ms + Extra(Seconds), Level, Scale, FullScale);
                    if (Mathf.Abs(Watch.Scale - Scale) > 0.002f)
                    {
                        Scale = Watch.Scale;
                        SizeChanges++;
                        LastChange = Seconds;
                    }
                    if (!Watch.Lower.HasValue) continue;
                    ForGood = !Watch.RanWell;
                    if (LookSettings.TierOf(Watch.Lower.Value) != LookSettings.TierOf(Level))
                    {
                        NextRace = Watch.Lower;
                        continue;
                    }
                    Level = Watch.Lower.Value;
                    Scale = FullScale = 0.7f;
                    LevelChanges++;
                    LastChange = Seconds;
                }
            }

            public override string ToString()
            {
                return Level + " at " + N(Scale) + ", " + N(Ms) + " ms, " + LevelChanges + " level and " + SizeChanges
                    + " size changes, the last after " + LastChange + " s" + (NextRace.HasValue ? ", next race " + NextRace.Value : "");
            }
        }

        public static string CheckSteady30()
        {
            var watch = new FrameTimeWatch();
            const float full = .7f;
            watch.StartRace();
            for (int i = 0; i < 180; i++)
            {
                watch.Second(i % 2 == 0 ? 33.3f : 34f, GraphicsLevel.Medium, full, full, steady30: true);
                Must(watch.Scale == full && !watch.Lower.HasValue, "30 FPS caused a quality change at " + i);
            }
            // The Redmi briefly averaged 35.3 ms on Croc Creek. A small miss
            // must not start a 0.70 to 0.50 resolution probe or lower the tier.
            for (int i = 0; i < 20; i++)
            {
                watch.Second(i < 10 ? 35.3f : 39f, GraphicsLevel.Medium, full, full, steady30: true);
                Must(watch.Scale == full && !watch.Lower.HasValue, "Shortfall shrank the picture at " + i);
            }
            var slow = new FrameTimeWatch();
            slow.StartRace();
            for (int i = 0; i < 2; i++)
                slow.Second(60f, GraphicsLevel.Medium, full, full, steady30: true);
            Must(slow.Scale < full, "Real overload was ignored");
            var original = new FrameTimeWatch();
            original.StartRace();
            for (int i = 0; i < 4; i++)
                original.Second(33.3f, GraphicsLevel.Medium, full, full);
            Must(original.Scale < full, "The 60 FPS watch changed");
            return "Steady 30 kept full scale for 180 seconds and 20 seconds of dips, genuine overload still detected";
        }

        static string CheckSmoothPhone()
        {
            var p = new ModelPhone { PerPixel = l => 12f };
            p.Race(300);
            Must(p.SizeChanges == 0 && p.LevelChanges == 0 && !p.NextRace.HasValue, p.ToString());
            return p.ToString();
        }

        static string CheckUnknownWeakPhone()
        {
            // The Redmi Note 8 Pro if its chip were not known: 88 ms at High.
            var p = new ModelPhone
            {
                Fixed = l => l == GraphicsLevel.High ? 10f : 6f,
                PerPixel = l => l == GraphicsLevel.High ? 120f : 34f
            };
            p.Race(3);
            Must(p.Level == GraphicsLevel.Medium, "after 3 s: " + p);
            p.Race(180);
            Must(p.Level == GraphicsLevel.Medium && !p.NextRace.HasValue && p.Scale > 0.595f && p.Ms < 21f, p.ToString());
            int changes = p.SizeChanges, last = p.LastChange;
            for (int race = 0; race < 5; race++) p.Race(120);
            Must(p.SizeChanges - changes <= 4, "keeps changing the size: " + p);
            return p + " (first race done after " + last + " s)";
        }

        static string CheckNearlySmooth()
        {
            var p = new ModelPhone { Level = GraphicsLevel.Medium, Scale = 0.7f, FullScale = 0.7f, PerPixel = l => 28f };
            p.Race(180);
            Must(p.Level == GraphicsLevel.Medium && !p.NextRace.HasValue, p.ToString());
            Must(p.Scale > 0.595f && p.Ms <= 17.8f, p.ToString());
            return p.ToString();
        }

        static string CheckRestlessRace()
        {
            // Measured on the Redmi Note 8 Pro: 51 to 54 pictures a second at 0.70, 58 to 60 at 0.60, and every
            // second is different. It must not be luck whether the race gets smooth.
            const int Races = 60;
            int found = 0, kept = 0;
            for (int seed = 0; seed < Races; seed++)
            {
                var p = new ModelPhone { Level = GraphicsLevel.Medium, Scale = 0.7f, FullScale = 0.7f, PerPixel = l => 27f };
                p.Restless(0.15f, seed);
                p.Race(60);
                Must(p.Level == GraphicsLevel.Medium && !p.NextRace.HasValue, p.ToString());
                if (p.Scale < 0.66f) found++;

                // When the processor is the slow part, the picture keeps its size.
                var q = new ModelPhone { Level = GraphicsLevel.Medium, Scale = 0.7f, FullScale = 0.7f, Processor = 21f, PerPixel = l => 20f };
                q.Restless(0.15f, seed);
                q.Race(60);
                Must(q.Level == GraphicsLevel.Medium && !q.NextRace.HasValue, q.ToString());
                if (q.Scale > 0.69f) kept++;
            }
            string text = "smaller picture found in " + found + " of " + Races + " races, size kept in " + kept + " when it does not help";
            Must(found >= Races * 0.9f && kept >= Races * 0.65f, text);
            return text;
        }

        static string CheckShortJam()
        {
            // The phone does something else for some seconds: no other level, and the picture gets its size back.
            string text = "";
            foreach (int seconds in new[] { 2, 4, 9 })
                foreach (GraphicsLevel level in new[] { GraphicsLevel.Medium, GraphicsLevel.High })
                    foreach (int start in new[] { 30, 61, 200 })
                    {
                        if (seconds > 4 && level == GraphicsLevel.High) continue; // then Medium is right, for this session
                        var p = new ModelPhone { Level = level, Scale = 0.7f, FullScale = 0.7f, PerPixel = l => 12f };
                        p.Extra = s => s >= start && s < start + seconds ? 60f : 0f;
                        p.Race(start + 90);
                        text = seconds + " s after " + start + " s: " + p;
                        Must(p.Level == level && !p.NextRace.HasValue && Mathf.Abs(p.Scale - 0.7f) < 0.01f, text);
                    }
            return text;
        }

        static string CheckStepDownTwice()
        {
            int seen = 0;
            Must(!DeviceTier.SeenBefore(ref seen, GraphicsLevel.Medium), "the first step down is kept at once");
            Must(!DeviceTier.SeenBefore(ref seen, GraphicsLevel.Low), "so is the first one to Low");
            Must(DeviceTier.SeenBefore(ref seen, GraphicsLevel.Medium), "the second one to Medium is forgotten");
            Must(DeviceTier.SeenBefore(ref seen, GraphicsLevel.Low), "the second one to Low is forgotten");
            return "a step down is kept for the next starts when it comes a second time";
        }

        static string CheckProcessorLimit()
        {
            var p = new ModelPhone { Level = GraphicsLevel.Medium, Scale = 0.7f, FullScale = 0.7f, Processor = 24f, PerPixel = l => 20f };
            p.Race(300);
            Must(p.Level == GraphicsLevel.Medium && !p.NextRace.HasValue && Mathf.Abs(p.Scale - 0.7f) < 0.01f && p.SizeChanges <= 2, p.ToString());
            return "one try, then the full size again: " + p;
        }

        static string CheckHeldAt30()
        {
            string text = "";
            foreach (GraphicsLevel level in new[] { GraphicsLevel.Medium, GraphicsLevel.High, GraphicsLevel.Ultra })
                foreach (float full in new[] { 0.6f, 0.7f, 0.81f, 1f })
                {
                    var p = new ModelPhone { Level = level, Scale = full, FullScale = full, HeldAt = 33.4f, PerPixel = l => 12f };
                    p.Race(150);
                    p.Race(150);
                    Must(p.Level == level && !p.NextRace.HasValue && Mathf.Abs(p.Scale - full) < 0.01f && p.SizeChanges <= 4, p.ToString());
                    text = p.ToString();
                }
            return "stays as it is: " + text;
        }

        static string CheckHighTooSlow()
        {
            // Too slow at High, but not by much: a smaller picture shows that the graphics chip is the limit.
            var p = new ModelPhone { PerPixel = l => l == GraphicsLevel.High ? 38f : 16f };
            p.Race(10);
            Must(p.Level == GraphicsLevel.Medium && p.ForGood && !p.NextRace.HasValue, p.ToString());
            p.Race(100);
            Must(p.Level == GraphicsLevel.Medium && !p.NextRace.HasValue && p.Scale > 0.69f, p.ToString());
            return p.ToString();
        }

        static string CheckFarTooWeak()
        {
            var p = new ModelPhone { Level = GraphicsLevel.Medium, Scale = 0.7f, FullScale = 0.7f, Fixed = l => 15f, PerPixel = l => 95f };
            p.Race(60);
            Must(p.NextRace == GraphicsLevel.Low, p.ToString());
            Must(p.ForGood, "this phone was never fast enough, but the step is forgotten at the next start");
            Must(p.Scale <= 0.51f, "the rest of the race in the smallest picture: " + p);

            // The same with a small screen, where Medium starts at full size.
            var q = new ModelPhone { Level = GraphicsLevel.Medium, Scale = 1f, FullScale = 1f, Fixed = l => 22f, PerPixel = l => 70f };
            q.Race(40);
            Must(q.NextRace == GraphicsLevel.Low && q.LastChange <= 20, "720p: " + q);
            return p + " | 720p: " + q;
        }

        static string CheckUltraTooMuch()
        {
            var p = new ModelPhone { Level = GraphicsLevel.Ultra, Scale = 1f, FullScale = 1f, PerPixel = l => 45f };
            p.Race(60);
            Must(p.NextRace == GraphicsLevel.High, p.ToString());
            Must(p.Ms < 26f, "still slow: " + p);
            return p.ToString();
        }

        static string CheckHiccups()
        {
            // Smooth, but one slow second now and then (loading, a message coming in).
            var p = new ModelPhone { PerPixel = l => 12f, Extra = s => s % 20 == 0 ? 40f : 0f };
            p.Race(300);
            Must(p.SizeChanges == 0 && p.LevelChanges == 0 && !p.NextRace.HasValue, p.ToString());
            return "single slow seconds change nothing";
        }

        static string CheckHotPhone()
        {
            // Measured on the Redmi Note 8 Pro: after a long time everything takes more than twice as long.
            float heat = 1f;
            var p = new ModelPhone
            {
                Level = GraphicsLevel.Medium, Scale = 0.7f, FullScale = 0.7f, Fixed = l => 12f * heat, PerPixel = l => 20f * heat
            };
            for (int race = 0; race < 3; race++) p.Race(90);
            Must(!p.NextRace.HasValue, "too early: " + p);
            heat = 2.6f;
            p.Race(60);
            Must(p.NextRace == GraphicsLevel.Low, "hot: " + p);
            Must(!p.ForGood, "the step stays although the phone was only hot");

            // The same with a phone that ran High well before: two steps down, both only for today.
            heat = 1f;
            var q = new ModelPhone { Fixed = l => 8f * heat, PerPixel = l => (l == GraphicsLevel.High ? 16f : 9f) * heat };
            for (int race = 0; race < 3; race++) q.Race(90);
            Must(q.Level == GraphicsLevel.High && !q.NextRace.HasValue, "too early: " + q);
            heat = 4.5f;
            for (int race = 0; race < 2; race++) q.Race(60);
            Must(q.Level == GraphicsLevel.Medium && q.NextRace == GraphicsLevel.Low, "very hot: " + q);
            Must(!q.ForGood, "the step stays although the phone was only hot: " + q);
            return "for this session only: " + p + " | " + q;
        }

        static string CheckNewLevelIsFresh()
        {
            // At High the processor is the slow part at first, and a smaller picture does not help. Then the
            // graphics chip gets slow: Medium has to find out for itself that a smaller picture helps there.
            float perPixel = 12f;
            var p = new ModelPhone { Processor = 20f, PerPixel = l => perPixel };
            p.Extra = s =>
            {
                if (s == 30) perPixel = 60f;
                return 0f;
            };
            p.Race(120);
            Must(p.LevelChanges == 1 && p.Level == GraphicsLevel.Medium && !p.NextRace.HasValue && p.Ms < 26f, p.ToString());
            return p.ToString();
        }

        // =====================================================================================
        //  LAMPS
        // =====================================================================================

        static string CheckLampsAfterLow()
        {
            // The track is not built again when the player tries Low in the settings and goes back.
            TrackDefinition def = Levels.All[23].MakeDef();
            int place = Shader.PropertyToID("_CRLampMapPlace");
            var sun = new GameObject("GraphicsCheckSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            HeadLights.ClearLamps();
            for (int i = 0; i < 3; i++)
                HeadLights.AddLamp(new Vector3(30f * i, 8f, 12f * i), Color.white, 13f);
            try
            {
                Vector4 first = LampsAt(GraphicsLevel.Medium, def, sun, place);
                Must(first != Vector4.zero, "no lamps at Medium");
                Must(LampsAt(GraphicsLevel.Low, def, sun, place) == Vector4.zero, "lamps at Low");
                Must(LampsAt(GraphicsLevel.Medium, def, sun, place) == first, "the lamps are gone after Low and back");
                Must(LampsAt(GraphicsLevel.Medium, Levels.All[0].MakeDef(), sun, place) == Vector4.zero, "the lamps moved on to another track");
            }
            finally
            {
                LookSettings.LevelOverride = null;
                WorldLook.Cleanup();
                UnityEngine.Object.DestroyImmediate(sun.gameObject);
            }
            return "there again after Low and back, not on another track";
        }

        static Vector4 LampsAt(GraphicsLevel level, TrackDefinition def, Light sun, int place)
        {
            LookSettings.LevelOverride = level;
            WorldLook.Apply(def, null, sun, new Bounds(Vector3.zero, Vector3.one * 200f));
            return Shader.GetGlobalVector(place);
        }
    }
}
