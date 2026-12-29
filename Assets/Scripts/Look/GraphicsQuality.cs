using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CartoonRacer
{
    /// <summary>
    /// What each graphics level means for the renderer: shader programs, picture size, shadows and the
    /// last step of the picture. Everything that differs between Medium and High is here.
    ///
    ///  Low     the light world, no shadows, no effects on the finished picture
    ///  Medium  the real world drawn with short programs (_CR_MID), near hard shadows, light last step
    ///  High    the real world with full programs, soft shadows; phones with the light last step too
    ///  Ultra   the real world with extras (_CR_RICH), full screen size, ambient occlusion, URP's post-processing
    /// </summary>
    public static class GraphicsQuality
    {
        /// <summary>Smallest picture the frame time watch may go down to.</summary>
        public const float MinRenderScale = 0.5f;

        // How many pixels a phone draws at each level, whatever its screen has: a small screen gets its
        // full size, a very fine one is drawn smaller and enlarged.
        const float LowPixels = 1.20e6f;
        const float MediumPixels = 1.25e6f;
        const float HighPixels = 1.65e6f;
        const float UltraPixels = 3.00e6f;
        const float LowMaxScale = 0.80f;

        const float MediumShadowDistance = 45f;
        const int MediumShadowMap = 1024;

        // The project's own values, for High and Ultra.
        static UniversalRenderPipelineAsset _captured;
        static float _baseScale = 1f;
        static float _baseShadowDistance = 50f;
        static int _baseShadowMap = 2048;
        static int _baseCascades = 1;
        static int _baseSamples = 1;

        // The picture size Automatic found to run smoothly in the last races.
        static GraphicsLevel _foundLevel;
        static float _foundScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _foundScale = 0f;
            Applied = GraphicsLevel.High;
        }

        /// <summary>The render pipeline settings in use, or null.</summary>
        public static UniversalRenderPipelineAsset Asset
        {
            get
            {
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                return urp != null ? urp : QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            }
        }

        /// <summary>The level everything is set to right now.</summary>
        internal static GraphicsLevel Applied { get; private set; }

        /// <summary>Shader programs, picture size and shadows for <paramref name="level"/>.</summary>
        public static void Apply(GraphicsLevel level)
        {
            Applied = level;
            SetKeyword("_CR_LIGHT", level == GraphicsLevel.Low);
            SetKeyword("_CR_MID", level == GraphicsLevel.Medium);
            SetKeyword("_CR_RICH", level == GraphicsLevel.Ultra);
            GroundPrograms.Apply(level);
            LampPicture.Show();

            UniversalRenderPipelineAsset urp = Capture();
            if (urp == null) return;

            float scale = StartRenderScale(level);
            if (_foundScale > 0f && _foundLevel == level && LookSettings.IsAutomatic)
                scale = Mathf.Min(scale, _foundScale);
            if (Mathf.Abs(urp.renderScale - scale) > 0.002f)
                urp.renderScale = scale;

            bool medium = level == GraphicsLevel.Medium;
            float distance = medium ? Mathf.Min(MediumShadowDistance, _baseShadowDistance) : _baseShadowDistance;
            // One shadow picture for everything; the desktop settings (several of them) can afford a finer one.
            int map = medium ? Mathf.Min(_baseCascades > 1 ? MediumShadowMap * 2 : MediumShadowMap, _baseShadowMap) : _baseShadowMap;
            int cascades = medium ? 1 : _baseCascades;
            if (Mathf.Abs(urp.shadowDistance - distance) > 0.01f) urp.shadowDistance = distance;
            if (urp.mainLightShadowmapResolution != map) urp.mainLightShadowmapResolution = map;
            if (urp.shadowCascadeCount != cascades) urp.shadowCascadeCount = cascades;

            // The light last step does not smooth edges, so they are drawn smooth: phones do that inside the
            // graphics chip at no cost worth mentioning (measured: under 0.1 ms at Medium).
            int samples = HasLightFinish(level) ? Mathf.Max(2, _baseSamples) : _baseSamples;
            if (urp.msaaSampleCount != samples) urp.msaaSampleCount = samples;
        }

        /// <summary>
        /// Levels that end with <see cref="FastFinish"/> instead of URP's post-processing: the same colours and
        /// glow in one step. Phones use it at High too, where URP's own takes a tenth of the frame.
        /// </summary>
        public static bool HasLightFinish(GraphicsLevel level)
        {
            return level == GraphicsLevel.Medium || (level == GraphicsLevel.High && Application.isMobilePlatform);
        }

        /// <summary>Back to the full programs and the project's own values.</summary>
        public static void Reset()
        {
            _foundScale = 0f;
            Apply(GraphicsLevel.High);
            GiveBack();
        }

        /// <summary>The picture size a level starts with (1 = full screen size).</summary>
        public static float StartRenderScale(GraphicsLevel level)
        {
            Capture();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (level == GraphicsLevel.Ultra && !DeviceTier.IsAutomatedOrBatch()) return 1f;
#endif
            float screen = (float)Screen.width * Screen.height;
            if (!Application.isMobilePlatform)
                return DesktopTier.RenderScale(level, screen, level == GraphicsLevel.Low ? Mathf.Min(_baseScale, LowMaxScale) : _baseScale);

            return screen < 1f ? _baseScale : PhoneRenderScale(level, screen);
        }

        /// <summary>The same for a phone with this many pixels.</summary>
        public static float PhoneRenderScale(GraphicsLevel level, float screenPixels)
        {
            float pixels = level == GraphicsLevel.Low ? LowPixels
                : level == GraphicsLevel.Medium ? MediumPixels
                : level == GraphicsLevel.High ? HighPixels
                : UltraPixels;
            float scale = Mathf.Sqrt(pixels / Mathf.Max(1f, screenPixels));
            scale = Mathf.Clamp(scale, MinRenderScale, level == GraphicsLevel.Low ? LowMaxScale : 1f);
            return Mathf.Round(scale * 100f) * 0.01f;
        }

        internal static void RememberScale(GraphicsLevel level, float scale)
        {
            _foundLevel = level;
            _foundScale = scale;
        }

        /// <summary>The window has another size: the size of the picture in it is worked out again.</summary>
        internal static void ScreenChanged()
        {
            _foundScale = 0f;
            Apply(Applied);
        }

        internal static void ForgetScale()
        {
            _foundScale = 0f;
        }

        /// <summary>How the sun (or the garage lamp) throws shadows at the level in use.</summary>
        public static LightShadows SunShadows
        {
            get
            {
                switch (LookSettings.Level)
                {
                    case GraphicsLevel.Low: return LightShadows.None;
                    case GraphicsLevel.Medium: return LightShadows.Hard;
                    default: return LightShadows.Soft;
                }
            }
        }

        /// <summary>
        /// Sets up how the game camera finishes the picture: nothing at Low, the light last step or URP's
        /// post-processing above.
        /// </summary>
        public static void ApplyToCamera(Camera camera, GraphicsLevel level)
        {
            if (camera == null) return;
            var data = camera.GetUniversalAdditionalCameraData();
            bool light = HasLightFinish(level) && FastFinish.On(camera, true);
            if (!light) FastFinish.Off();

            bool post = level != GraphicsLevel.Low && !light;
            data.renderPostProcessing = post;
            data.antialiasing = post ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            data.SetRenderer(RendererFor(level, Asset != null ? Asset.name : ""));

            FarLimits[SmallThings] = SmallThingsLimit(level);
            FarLimits[SmallScenery] = SmallSceneryLimit(level);
            camera.layerCullDistances = FarLimits;
            camera.layerCullSpherical = true; // the same distance everywhere, so nothing comes and goes in a turn
        }

        /// <summary>Drawing layer of the many small things on the road (coins). Their triggers stay where they are.</summary>
        public const int SmallThings = 28;
        /// <summary>Drawing layer of tufts, flowers and pebbles in the worlds for weak phones.</summary>
        public const int SmallScenery = 27;
        static readonly float[] FarLimits = new float[32];

        /// <summary>
        /// From this distance on small things are left out, 0 = never. A coin is about three points high there on a phone.
        /// </summary>
        public static float SmallThingsLimit(GraphicsLevel level)
        {
            return level == GraphicsLevel.Low ? 120f : level == GraphicsLevel.Medium ? 170f : 0f;
        }

        public static float SmallSceneryLimit(GraphicsLevel level)
        {
            return level == GraphicsLevel.Low ? 210f : level == GraphicsLevel.Medium ? 280f : 0f;
        }

        /// <summary>
        /// Which renderer of the pipeline draws a level: only Ultra has ambient occlusion, which draws the whole
        /// world once more. The settings for computers hold that renderer first, those for phones second.
        /// </summary>
        public static int RendererFor(GraphicsLevel level, string pipeline)
        {
            bool first = pipeline == "PC_RPAsset";
            return level == GraphicsLevel.Ultra == first ? 0 : 1;
        }

        static void SetKeyword(string keyword, bool on)
        {
            if (on) Shader.EnableKeyword(keyword);
            else Shader.DisableKeyword(keyword);
        }

        static UniversalRenderPipelineAsset Capture()
        {
            UniversalRenderPipelineAsset urp = Asset;
            if (urp == null || urp == _captured) return urp;
            GiveBack(); // another quality setting is in use now
            _captured = urp;
            _baseScale = Mathf.Clamp(urp.renderScale, 0.70f, 1.50f);
            _baseShadowDistance = urp.shadowDistance;
            _baseShadowMap = urp.mainLightShadowmapResolution;
            _baseCascades = urp.shadowCascadeCount;
            _baseSamples = urp.msaaSampleCount;
            return urp;
        }

        static void GiveBack()
        {
            if (_captured == null) return;
            _captured.renderScale = _baseScale;
            _captured.shadowDistance = _baseShadowDistance;
            _captured.msaaSampleCount = _baseSamples;
            _captured.mainLightShadowmapResolution = _baseShadowMap;
            _captured.shadowCascadeCount = _baseCascades;
            _captured = null; // read again: they can be changed by hand in the meantime
        }

#if UNITY_EDITOR
        // In the editor these are the project's files: give them their own values back after playing.
        [UnityEditor.InitializeOnLoadMethod]
        static void RestoreAfterPlaying()
        {
            UnityEditor.EditorApplication.playModeStateChanged += change =>
            {
                if (change == UnityEditor.PlayModeStateChange.ExitingPlayMode) Reset();
            };
        }
#endif
    }
}
