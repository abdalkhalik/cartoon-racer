using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CartoonRacer
{
    /// <summary>
    /// The light last step of the picture for phones. Takes the place of URP's post-processing on the
    /// game camera: the same tone mapping, colour grading and dark edge (read from the same volumes, so
    /// race and garage moods work unchanged) out of one table of colours, and a small glow of its own.
    /// URP works the film colours out for every pixel of every frame, which costs a middle phone 3 to 5
    /// ms; here that happens only when a mood or the weather changes.
    /// </summary>
    public static class FastFinish
    {
        const string TemplatePath = "CRMats/CR_FastFinish";
        const string ShaderName = "CartoonRacer/FastFinish";

        static Material _material;
        static FinishPass _pass;
        static Camera _camera;
        static bool _hooked;
        static bool _missing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Off();
            _missing = false;
        }

        /// <summary>
        /// Lets this pass finish the picture of <paramref name="camera"/>. Returns false when it cannot
        /// (shader missing): the caller then keeps URP's post-processing.
        /// </summary>
        public static bool On(Camera camera, bool glow)
        {
            if (camera == null || !EnsureMaterial())
            {
                Off();
                return false;
            }

            if (_pass == null)
                _pass = new FinishPass(_material);
            _pass.Glow = glow;
            _camera = camera;
            if (!_hooked)
            {
                RenderPipelineManager.beginCameraRendering += OnBeginCamera;
                Application.focusChanged += OnFocusChanged;
                _hooked = true;
            }
            return true;
        }

        /// <summary>Hands the camera back and frees everything.</summary>
        public static void Off()
        {
            if (_hooked)
            {
                RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
                Application.focusChanged -= OnFocusChanged;
                _hooked = false;
            }
            _camera = null;
            if (_pass != null)
            {
                _pass.Dispose();
                _pass = null;
            }
            if (_material != null)
            {
                CoreUtils.Destroy(_material);
                _material = null;
            }
        }

        static bool EnsureMaterial()
        {
            if (_material != null) return true;
            if (_missing) return false;

            var template = Resources.Load<Material>(TemplatePath);
            Shader shader = template != null ? template.shader : Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported)
            {
                _missing = true;
                Debug.LogWarning("[FastFinish] Shader missing or not supported, URP finishes the picture instead.");
                return false;
            }
            _material = new Material(shader) { name = "CR_FastFinish_Runtime", hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        static void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (_pass == null || camera != _camera) return;
            var data = camera.GetUniversalAdditionalCameraData();
            if (data == null || data.renderPostProcessing || data.scriptableRenderer == null) return;
            data.scriptableRenderer.EnqueuePass(_pass);
        }

        // Android can drop everything on the graphics chip while the game is in the background.
        static void OnFocusChanged(bool focused)
        {
            if (focused && _pass != null) _pass.TablesLost();
        }

        sealed class FinishPass : ScriptableRenderPass
        {
            const int Size = 32;
            const int GlowSteps = 4; // quarter, eighth, 16th and 32nd of the size
            const float FaintGlow = 0.18f; // by day the worlds glow so little that nobody misses it

            const int GradeTablePass = 0;
            const int FilmTablePass = 1;
            const int GlowPickPass = 2;
            const int GlowDownPass = 3;
            const int GlowUpPass = 4;
            const int FinishPassIndex = 5;

            static readonly int FilmTableId = Shader.PropertyToID("_FilmTable");
            static readonly int GradeTableId = Shader.PropertyToID("_GradeTable");
            static readonly int GlowTexId = Shader.PropertyToID("_GlowTex");
            static readonly int TableSizeId = Shader.PropertyToID("_TableSize");
            static readonly int ColorBalanceId = Shader.PropertyToID("_ColorBalance");
            static readonly int ColorFilterId = Shader.PropertyToID("_ColorFilter");
            static readonly int HueSatConId = Shader.PropertyToID("_HueSatCon");
            static readonly int FilmId = Shader.PropertyToID("_Film");
            static readonly int GlowPickId = Shader.PropertyToID("_GlowPick");
            static readonly int GlowTintId = Shader.PropertyToID("_GlowTint");
            static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
            static readonly int EdgeId = Shader.PropertyToID("_Edge");

            static readonly string[] GlowNames = { "_CRGlow4", "_CRGlow8", "_CRGlow16", "_CRGlow32" };

            readonly Material _mat;
            readonly LocalKeyword _glowKey;
            readonly LocalKeyword _encodeKey;
            readonly TextureHandle[] _glow = new TextureHandle[GlowSteps];
            readonly GraphicsFormat _glowFormat = SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Blend)
                ? GraphicsFormat.B10G11R11_UFloatPack32
                : GraphicsFormat.R8G8B8A8_UNorm;
            RTHandle _filmTable;
            RTHandle _gradeTable;
            bool _tablesReady;

            // What the tables were made from.
            Vector4 _balance, _filter, _hueSatCon;
            float _filmKind = -1f;

            public bool Glow;

            class PassData
            {
                public Material Mat;
                public int Pass;
                public TextureHandle Source;
                public TextureHandle Target;
                public TextureHandle GlowTex;
                public Rect Screen;
            }

            public FinishPass(Material mat)
            {
                _mat = mat;
                _glowKey = new LocalKeyword(mat.shader, "_CR_GLOW");
                _encodeKey = new LocalKeyword(mat.shader, "_CR_ENCODE_SRGB");
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public void TablesLost()
            {
                _tablesReady = false;
            }

            public void Dispose()
            {
                _filmTable?.Release();
                _gradeTable?.Release();
                _filmTable = null;
                _gradeTable = null;
                _tablesReady = false;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                if (_mat == null || resources.isActiveTargetBackBuffer) return;

                TextureHandle picture = resources.activeColorTexture;
                if (!picture.IsValid()) return;

                VolumeStack stack = VolumeManager.instance.stack;
                TextureHandle film = MakeTables(renderGraph, stack);

                TextureHandle glow = TextureHandle.nullHandle;
                var bloom = stack.GetComponent<Bloom>();
                if (Glow && bloom != null && bloom.IsActive() && bloom.intensity.value >= FaintGlow)
                    glow = MakeGlow(renderGraph, picture, bloom);

                Camera camera = cameraData.camera;
                SetEdge(stack.GetComponent<Vignette>(), camera);
                _mat.SetKeyword(_glowKey, glow.IsValid());
                _mat.SetKeyword(_encodeKey, camera.targetTexture == null
                    && QualitySettings.activeColorSpace == ColorSpace.Linear && Display.main.requiresSrgbBlitToBackbuffer);

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("CR Finish", out var data))
                {
                    data.Mat = _mat;
                    data.Pass = FinishPassIndex;
                    data.Source = picture;
                    data.Target = resources.backBufferColor;
                    data.GlowTex = glow;
                    data.Screen = camera.pixelRect;
                    builder.UseTexture(picture);
                    builder.UseTexture(film);
                    if (glow.IsValid()) builder.UseTexture(glow);
                    builder.SetRenderAttachment(data.Target, 0);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                    {
                        if (d.GlowTex.IsValid()) d.Mat.SetTexture(GlowTexId, d.GlowTex);
                        bool flip = context.GetTextureUVOrigin(in d.Source) != context.GetTextureUVOrigin(in d.Target);
                        context.cmd.SetViewport(d.Screen);
                        Blitter.BlitTexture(context.cmd, d.Source,
                            flip ? new Vector4(1f, -1f, 0f, 1f) : new Vector4(1f, 1f, 0f, 0f), d.Mat, d.Pass);
                    });
                }
                resources.SwitchActiveTexturesToBackbuffer();
            }

            // ---- Colour tables -------------------------------------------------------------------

            TextureHandle MakeTables(RenderGraph renderGraph, VolumeStack stack)
            {
                var tone = stack.GetComponent<Tonemapping>();
                var adjust = stack.GetComponent<ColorAdjustments>();
                var white = stack.GetComponent<WhiteBalance>();

                // The same numbers as in URP's ColorGradingLutPass and UberPostProcessPass.
                Vector4 balance = ColorUtils.ColorBalanceToLMSCoeffs(white.temperature.value, white.tint.value);
                Vector4 filter = adjust.colorFilter.value.linear;
                var hueSatCon = new Vector4(
                    adjust.hueShift.value / 360f,
                    adjust.saturation.value / 100f + 1f,
                    adjust.contrast.value / 100f + 1f,
                    Mathf.Pow(2f, adjust.postExposure.value));
                float kind = (float)(int)tone.mode.value;

                bool made = _filmTable == null || _gradeTable == null;
                if (made)
                {
                    _filmTable?.Release();
                    _gradeTable?.Release();
                    _filmTable = AllocTable("_CRFilmTable");
                    _gradeTable = AllocTable("_CRGradeTable");
                }

                TextureHandle film = renderGraph.ImportTexture(_filmTable);
                bool lost = !_filmTable.rt.IsCreated() || !_gradeTable.rt.IsCreated();
                if (!made && !lost && _tablesReady && kind == _filmKind
                    && Same(balance, _balance) && Same(filter, _filter) && Same(hueSatCon, _hueSatCon))
                    return film;

                _balance = balance;
                _filter = filter;
                _hueSatCon = hueSatCon;
                _filmKind = kind;
                _tablesReady = true;

                _mat.SetVector(TableSizeId, new Vector4(Size, 0.5f / (Size * Size), 0.5f / Size, Size / (Size - 1f)));
                _mat.SetVector(ColorBalanceId, balance);
                _mat.SetVector(ColorFilterId, filter);
                _mat.SetVector(HueSatConId, hueSatCon);
                _mat.SetVector(FilmId, new Vector4(kind, 0f, 0f, 0f));
                _mat.SetTexture(GradeTableId, _gradeTable);
                _mat.SetTexture(FilmTableId, _filmTable);

                TextureHandle grade = renderGraph.ImportTexture(_gradeTable);
                AddStep(renderGraph, "CR Grade Table", GradeTablePass, TextureHandle.nullHandle, grade, AccessFlags.WriteAll, TextureHandle.nullHandle);
                AddStep(renderGraph, "CR Film Table", FilmTablePass, TextureHandle.nullHandle, film, AccessFlags.WriteAll, grade);
                return film;
            }

            static RTHandle AllocTable(string name)
            {
                return RTHandles.Alloc(Size * Size, Size, GraphicsFormat.R8G8B8A8_UNorm, 1, FilterMode.Bilinear,
                    TextureWrapMode.Clamp, TextureDimension.Tex2D, name: name);
            }

            // Weather fades these numbers slowly: steps nobody can see need no new table.
            static bool Same(Vector4 a, Vector4 b)
            {
                return Mathf.Abs(a.x - b.x) < 0.0015f && Mathf.Abs(a.y - b.y) < 0.0015f
                    && Mathf.Abs(a.z - b.z) < 0.0015f && Mathf.Abs(a.w - b.w) < 0.0015f;
            }

            // ---- Glow ----------------------------------------------------------------------------

            TextureHandle MakeGlow(RenderGraph renderGraph, TextureHandle picture, Bloom bloom)
            {
                TextureDesc size = renderGraph.GetTextureDesc(picture);
                int w = Mathf.Max(8, size.width / 4), h = Mathf.Max(8, size.height / 4);
                for (int i = 0; i < GlowSteps; i++)
                {
                    _glow[i] = renderGraph.CreateTexture(new TextureDesc(w, h)
                    {
                        name = GlowNames[i],
                        format = _glowFormat,
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        clearBuffer = false
                    });
                    w = Mathf.Max(4, w / 2);
                    h = Mathf.Max(4, h / 2);
                }

                float threshold = Mathf.GammaToLinearSpace(bloom.threshold.value);
                _mat.SetVector(GlowPickId, new Vector4(threshold, threshold * 0.5f, Mathf.Lerp(0.05f, 0.95f, bloom.scatter.value), 0f));
                Color tint = bloom.tint.value.linear;
                float grey = ColorUtils.Luminance(tint);
                tint = grey > 0f ? tint * (1f / grey) : Color.white;
                _mat.SetVector(GlowTintId, tint * bloom.intensity.value);

                AddStep(renderGraph, "CR Glow Pick", GlowPickPass, picture, _glow[0], AccessFlags.WriteAll, TextureHandle.nullHandle);
                for (int i = 1; i < GlowSteps; i++)
                    AddStep(renderGraph, "CR Glow Down", GlowDownPass, _glow[i - 1], _glow[i], AccessFlags.WriteAll, TextureHandle.nullHandle);
                for (int i = GlowSteps - 2; i >= 1; i--)
                    AddStep(renderGraph, "CR Glow Up", GlowUpPass, _glow[i + 1], _glow[i], AccessFlags.ReadWrite, TextureHandle.nullHandle);
                return _glow[1];
            }

            // ---- Shared --------------------------------------------------------------------------

            void AddStep(RenderGraph renderGraph, string name, int pass, TextureHandle source, TextureHandle target, AccessFlags access, TextureHandle alsoReads)
            {
                using (var builder = renderGraph.AddRasterRenderPass<PassData>(name, out var data))
                {
                    data.Mat = _mat;
                    data.Pass = pass;
                    data.Source = source;
                    data.Target = target;
                    if (source.IsValid()) builder.UseTexture(source);
                    if (alsoReads.IsValid()) builder.UseTexture(alsoReads);
                    builder.SetRenderAttachment(target, 0, access);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                    {
                        if (d.Source.IsValid())
                            Blitter.BlitTexture(context.cmd, d.Source, new Vector4(1f, 1f, 0f, 0f), d.Mat, d.Pass);
                        else
                            Blitter.BlitTexture(context.cmd, new Vector4(1f, 1f, 0f, 0f), d.Mat, d.Pass);
                    });
                }
            }

            void SetEdge(Vignette edge, Camera camera)
            {
                Color color = edge.color.value;
                Vector2 center = edge.center.value;
                _mat.SetVector(EdgeColorId, new Vector4(color.r, color.g, color.b, 1f));
                _mat.SetVector(EdgeId, new Vector4(center.x, center.y, edge.intensity.value * 3f, edge.smoothness.value * 5f));
            }
        }
    }
}
