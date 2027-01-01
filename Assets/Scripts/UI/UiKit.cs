using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Shared flat-cartoon UI building blocks: bold ink outlines, hard 6-unit ink drop shadows,
    /// crisp 9-slice rounded plates, cover-cropped pictures, Baloo typography and unscaled
    /// tactile animations with zero per-frame allocations.
    /// </summary>
    public static class UiKit
    {
        // ---- Approved palette ----------------------------------------------------------
        public static readonly Color Ink      = Hex(0x141821);
        public static readonly Color White    = Color.white;
        public static readonly Color Yellow   = Hex(0xFFD028);
        public static readonly Color Red      = Hex(0xE2323A);
        public static readonly Color Sky      = Hex(0x28A9F5);
        public static readonly Color Green    = Hex(0x4FC36A);
        public static readonly Color Violet   = Hex(0x8A5CF0);
        public static readonly Color Muted    = Hex(0x5A6478);
        public static readonly Color Row      = Hex(0xEEF2F7);
        public static readonly Color RowYou   = Hex(0xFFE58A);
        public static readonly Color GoodText = Hex(0x23803C);

        internal static readonly Color StarOff       = Hex(0xC9D0DC);
        internal static readonly Color PipOff        = Hex(0xDFE5EE);
        internal static readonly Color DailyBlue     = Hex(0x0B6FB0);
        internal static readonly Color CupBg         = Hex(0x0F7F8C);
        internal static readonly Color CupLockedBg   = Hex(0x0B5F69);
        internal static readonly Color CupLockedText = Hex(0xD9F3F5);
        internal static readonly Color DescText      = Hex(0x3A4356);

        public const float OutlineWidth = 4f;
        public const float ShadowDrop = 6f;

        // ---- Cached fonts --------------------------------------------------------------
        static bool _heavyLoaded;
        static bool _semiLoaded;
        static Font _heavyFont;
        static Font _semiFont;
        static bool _heavyIsBaloo;
        static bool _semiIsBaloo;

        public static Font Heavy
        {
            get
            {
                if (!_heavyLoaded)
                {
                    _heavyLoaded = true;
                    _heavyFont = Resources.Load<Font>("UI/Fonts/Baloo-ExtraBold");
                    _heavyIsBaloo = _heavyFont != null;
                    if (_heavyFont == null) _heavyFont = UIFactory.UiFont;
                }
                return _heavyFont;
            }
        }

        public static Font Semi
        {
            get
            {
                if (!_semiLoaded)
                {
                    _semiLoaded = true;
                    _semiFont = Resources.Load<Font>("UI/Fonts/Baloo-SemiBold");
                    _semiIsBaloo = _semiFont != null;
                    if (_semiFont == null) _semiFont = Heavy;
                }
                return _semiFont;
            }
        }

        // ---- Cached sprites & textures -------------------------------------------------
        struct PlateSpriteSet
        {
            public Sprite Solid;
            public Sprite Fill;
            public Sprite Outline;
        }

        static readonly Dictionary<int, PlateSpriteSet> PlateCache = new Dictionary<int, PlateSpriteSet>(16);
        static readonly Dictionary<long, Sprite> ThickOutlineCache = new Dictionary<long, Sprite>(8);
        static readonly Dictionary<string, Texture> PortraitCache = new Dictionary<string, Texture>(8, StringComparer.Ordinal);
        static readonly Dictionary<string, Texture> PortraitRealCache = new Dictionary<string, Texture>(8, StringComparer.Ordinal);
        static Texture[] _levelPictures;
        static bool[] _levelPicturesLoaded;
        static Texture[] _levelPicturesReal;
        static bool[] _levelPicturesRealLoaded;
        static TrackDefinition[] _levelDefs;
        static bool[] _levelDefsLoaded;
        static Texture2D[] _levelPlaceholders;
        static Color[] _levelThemeColors;
        static bool[] _levelThemeLoaded;

        static Sprite _starSprite;
        static Sprite _starOutlineSprite;
        static Sprite _coinSprite;
        static Sprite _gearSprite;
        static Sprite _chevronLeftSprite;
        static Sprite _chevronRightSprite;
        static Sprite _closeSprite;
        static Sprite _lockSprite;
        static Sprite _stripeSprite;
        static Sprite[] _vehicleIcons;

        // ---- Formatting caches (zero per-frame allocations) ----------------------------
        const int SmallNumberCacheLimit = 2048;
        static string[] _smallNumbers;
        static int _lastClockCentis = -1;
        static string _lastClockText = "0:00.00";
        static readonly StringBuilder ClockSb = new StringBuilder(16);
        static readonly StringBuilder FitSb = new StringBuilder(64);
        static readonly string[] TwoDigits = BuildTwoDigits();
        static readonly string[] Ordinals = { "", "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th" };

        static string[] BuildTwoDigits()
        {
            var arr = new string[100];
            for (int i = 0; i < 100; i++)
                arr[i] = i < 10 ? "0" + i.ToString(CultureInfo.InvariantCulture) : i.ToString(CultureInfo.InvariantCulture);
            return arr;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _heavyLoaded = false;
            _semiLoaded = false;
            _heavyFont = null;
            _semiFont = null;
            _heavyIsBaloo = false;
            _semiIsBaloo = false;
            PlateCache.Clear();
            ThickOutlineCache.Clear();
            PortraitCache.Clear();
            PortraitRealCache.Clear();
            _levelPictures = null;
            _levelPicturesLoaded = null;
            _levelPicturesReal = null;
            _levelPicturesRealLoaded = null;
            _levelDefs = null;
            _levelDefsLoaded = null;
            _levelPlaceholders = null;
            _levelThemeColors = null;
            _levelThemeLoaded = null;
            _starSprite = null;
            _starOutlineSprite = null;
            _coinSprite = null;
            _gearSprite = null;
            _chevronLeftSprite = null;
            _chevronRightSprite = null;
            _closeSprite = null;
            _lockSprite = null;
            _stripeSprite = null;
            _vehicleIcons = null;
            _lastClockCentis = -1;
            _lastClockText = "0:00.00";
        }

        static Color Hex(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }

        // ================================================================================
        //  CANVAS & LAYOUT
        // ================================================================================

        public static Canvas CreateCanvas(string name, Transform parent, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;

            go.AddComponent<GraphicRaycaster>();
            UIFactory.EnsureEventSystem();
            return canvas;
        }

        /// <summary>
        /// Anchors a box to the given edge or corner (pivot == anchor).
        /// <paramref name="x"/> and <paramref name="y"/> are measured inwards from that corner
        /// (right and down from top-left, left and down from top-right, etc.).
        /// </summary>
        public static RectTransform Box(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = new Vector2(w, h);
            float ax = anchor.x > 0.5f ? -x : x;
            float ay = anchor.y < 0.5f ? y : -y;
            rt.anchoredPosition = new Vector2(ax, ay);
            return rt;
        }

        internal static RectTransform Stretch(string name, Transform parent, float padLeft = 0f, float padBottom = 0f,
                                              float padRight = 0f, float padTop = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padLeft, padBottom);
            rt.offsetMax = new Vector2(-padRight, -padTop);
            return rt;
        }

        // ================================================================================
        //  TYPOGRAPHY
        // ================================================================================

        internal static float BalooShift(int size, TextAnchor align, bool isBaloo)
        {
            if (!isBaloo) return 0f;
            switch (align)
            {
                case TextAnchor.MiddleLeft:
                case TextAnchor.MiddleCenter:
                case TextAnchor.MiddleRight:
                    return Mathf.Round(size * 0.16f);
                case TextAnchor.UpperLeft:
                case TextAnchor.UpperCenter:
                case TextAnchor.UpperRight:
                    return Mathf.Round(size * 0.06f);
                default:
                    return 0f;
            }
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color,
                                 TextAnchor align = TextAnchor.MiddleLeft, bool semi = false)
        {
            Font font = semi ? Semi : Heavy;
            bool isBaloo = semi ? _semiIsBaloo : _heavyIsBaloo;
            float shift = BalooShift(size, align, isBaloo);

            var rt = Stretch(name, parent);
            if (shift > 0f)
            {
                rt.offsetMin = new Vector2(0f, -shift);
                rt.offsetMax = new Vector2(0f, -shift);
            }

            var label = rt.gameObject.AddComponent<RacerLabel>();
            label.font = font;
            label.fontStyle = FontStyle.Normal; // dynamic Baloo fonts must never use FontStyle.Bold
            label.text = text ?? "";
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>
        /// Fits <paramref name="fullText"/> onto a single line inside <paramref name="maxWidth"/>:
        /// shrinks down to <paramref name="minSize"/> first, then trims with "..." if still too wide.
        /// Intended for screen open / layout callbacks only (never per frame).
        /// </summary>
        internal static void FitSingleLineWithEllipsis(Text label, string fullText, float maxWidth,
                                                       int maxSize, int minSize = 16)
        {
            if (label == null) return;
            string text = fullText ?? "";
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.resizeTextForBestFit = false;

            Font font = label.font;
            if (font == null || maxWidth <= 4f || text.Length == 0)
            {
                label.fontSize = maxSize;
                label.text = text;
                return;
            }

            int size = maxSize;
            float w = MeasureTextWidth(font, text, size);
            if (w > maxWidth && maxSize > minSize)
            {
                size = Mathf.Clamp(Mathf.FloorToInt(size * (maxWidth / Mathf.Max(1f, w))), minSize, maxSize);
                w = MeasureTextWidth(font, text, size);
                while (w > maxWidth && size > minSize)
                {
                    size--;
                    w = MeasureTextWidth(font, text, size);
                }
                while (size < maxSize && MeasureTextWidth(font, text, size + 1) <= maxWidth)
                    size++;
            }

            label.fontSize = size;
            bool isBaloo = (font == _heavyFont && _heavyIsBaloo) || (font == _semiFont && _semiIsBaloo);
            float shift = BalooShift(size, label.alignment, isBaloo);
            RectTransform lrt = label.rectTransform;
            if (lrt != null && lrt.anchorMin == Vector2.zero && lrt.anchorMax == Vector2.one)
            {
                lrt.offsetMin = new Vector2(0f, -shift);
                lrt.offsetMax = new Vector2(0f, -shift);
            }

            if (w <= maxWidth)
            {
                label.text = text;
                return;
            }

            const string ellipsis = "...";
            float ellW = MeasureTextWidth(font, ellipsis, size);
            float budget = Mathf.Max(0f, maxWidth - ellW);
            font.RequestCharactersInTexture(text, size, FontStyle.Normal);

            float accum = 0f;
            int keep = 0;
            CharacterInfo ci;
            for (int i = 0; i < text.Length; i++)
            {
                float adv = (font.GetCharacterInfo(text[i], out ci, size, FontStyle.Normal) && ci.advance > 0)
                    ? (float)ci.advance
                    : size * 0.55f;
                if (accum + adv > budget) break;
                accum += adv;
                keep = i + 1;
            }

            while (keep > 0 && (text[keep - 1] == ' ' || text[keep - 1] == ','))
                keep--;

            FitSb.Length = 0;
            if (keep > 0) FitSb.Append(text, 0, keep);
            FitSb.Append(ellipsis);
            label.text = FitSb.ToString();
        }

        static float MeasureTextWidth(Font font, string text, int size)
        {
            if (font == null || string.IsNullOrEmpty(text)) return 0f;
            font.RequestCharactersInTexture(text, size, FontStyle.Normal);
            float total = 0f;
            CharacterInfo ci;
            for (int i = 0; i < text.Length; i++)
            {
                total += (font.GetCharacterInfo(text[i], out ci, size, FontStyle.Normal) && ci.advance > 0)
                    ? (float)ci.advance
                    : size * 0.55f;
            }
            return total;
        }

        public static Text Title(string name, Transform parent, string text, int size, Color fill)
        {
            var label = Label(name, parent, text, size, fill, TextAnchor.MiddleLeft, false);
            var outline = label.gameObject.AddComponent<InkTextOutline>();
            outline.OutlineColor = Ink;
            outline.Thickness = Mathf.Clamp(size * 0.068f, 2.5f, 8f);
            outline.DropShadow = Mathf.Clamp(size * 0.036f, 2f, 5f);
            return label;
        }

        // ================================================================================
        //  PLATES & BUTTONS
        // ================================================================================

        public static Image Plate(RectTransform rt, Color fill, float radius = 20f, bool shadow = true)
        {
            if (rt == null) return null;

            PlateSpriteSet sprites = GetPlateSprites(radius);

            Transform existingBody = rt.Find("Body");
            if (existingBody != null)
            {
                Image existingFill = existingBody.GetComponent<Image>();
                if (existingFill != null)
                {
                    existingFill.sprite = sprites.Fill;
                    existingFill.type = Image.Type.Sliced;
                    existingFill.color = fill;
                    return existingFill;
                }
            }

            if (shadow)
            {
                var shadowRt = Stretch("Shadow", rt);
                shadowRt.offsetMin = new Vector2(0f, -ShadowDrop);
                shadowRt.offsetMax = new Vector2(0f, -ShadowDrop);
                shadowRt.SetAsFirstSibling();

                var shadowImg = shadowRt.gameObject.AddComponent<Image>();
                shadowImg.sprite = sprites.Solid;
                shadowImg.type = Image.Type.Sliced;
                shadowImg.color = Ink;
                shadowImg.raycastTarget = false;
            }

            var bodyRt = Stretch("Body", rt);
            bodyRt.SetSiblingIndex(shadow ? 1 : 0);

            var fillImg = bodyRt.gameObject.AddComponent<Image>();
            fillImg.sprite = sprites.Fill;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fill;
            fillImg.raycastTarget = false;

            var outlineRt = Stretch("Outline", bodyRt);
            var outlineImg = outlineRt.gameObject.AddComponent<Image>();
            outlineImg.sprite = sprites.Outline;
            outlineImg.type = Image.Type.Sliced;
            outlineImg.color = Ink;
            outlineImg.raycastTarget = false;

            return fillImg;
        }

        internal static Image SolidRect(RectTransform rt, Color fill, float radius = 16f)
        {
            if (rt == null) return null;
            PlateSpriteSet sprites = GetPlateSprites(radius);
            var img = rt.GetComponent<Image>();
            if (img == null) img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprites.Solid;
            img.type = Image.Type.Sliced;
            img.color = fill;
            img.raycastTarget = false;
            return img;
        }

        internal static Image AddOutlineOverlay(RectTransform parent, float radius, float thickness, Color color,
                                                float expand = 0f, string name = "RingOutline")
        {
            var rt = Stretch(name, parent, -expand, -expand, -expand, -expand);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = GetOutlineSprite(radius, thickness);
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Button PlateButton(RectTransform rt, string caption, int size, Color fill,
                                         Color textColor, Action onClick)
        {
            float defaultRadius = 20f;
            float minDim = Mathf.Min(rt.sizeDelta.x, rt.sizeDelta.y);
            if (minDim > 4f && defaultRadius > minDim * 0.5f)
                defaultRadius = Mathf.Floor(minDim * 0.5f);
            return PlateButtonWithRadius(rt, caption, size, fill, textColor, onClick, defaultRadius, true);
        }

        internal static Button PlateButtonWithRadius(RectTransform rt, string caption, int size, Color fill,
                                                     Color textColor, Action onClick, float radius, bool shadow)
        {
            Image hitImg = rt.GetComponent<Image>();
            if (hitImg == null) hitImg = rt.gameObject.AddComponent<Image>();
            hitImg.color = Color.clear;
            hitImg.raycastTarget = true;

            Plate(rt, fill, radius, shadow);
            var bodyRt = rt.Find("Body") as RectTransform;

            var button = rt.GetComponent<Button>();
            if (button == null) button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = hitImg;
            button.transition = Selectable.Transition.None;

            if (!string.IsNullOrEmpty(caption) && bodyRt != null)
            {
                var capHost = Stretch("CaptionHost", bodyRt, 12f, 4f, 12f, 4f);
                Label("Caption", capHost, caption, size, textColor, TextAnchor.MiddleCenter, false);
            }

            if (shadow && bodyRt != null)
            {
                var press = rt.GetComponent<UiPressAnimator>();
                if (press == null) press = rt.gameObject.AddComponent<UiPressAnimator>();
                press.Bind(bodyRt, button, ShadowDrop);
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click);
                if (onClick != null) onClick();
            });
            return button;
        }

        // ================================================================================
        //  PICTURES & RESOURCES
        // ================================================================================

        public static RawImage Picture(RectTransform rt, Texture texture, float radius)
        {
            if (rt == null) return null;

            float clipRadius = Mathf.Max(0f, radius - 1f);
            var clipRt = Stretch("Clip", rt, 1f, 1f, 1f, 1f);
            var clipImg = clipRt.gameObject.AddComponent<Image>();
            clipImg.sprite = GetPlateSprites(clipRadius).Solid;
            clipImg.type = Image.Type.Sliced;
            clipImg.color = Color.white;
            clipImg.raycastTarget = false;

            var mask = clipRt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var rawRt = Stretch("Image", clipRt);
            var raw = rawRt.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = Color.white;
            raw.raycastTarget = false;
            raw.enabled = texture != null;

            var fitter = rawRt.gameObject.AddComponent<CoverAspectFitter>();
            fitter.Bind(raw, rt);
            ApplyCoverUv(raw, rt);

            var outlineRt = Stretch("Outline", rt);
            var outlineImg = outlineRt.gameObject.AddComponent<Image>();
            outlineImg.sprite = GetPlateSprites(radius).Outline;
            outlineImg.type = Image.Type.Sliced;
            outlineImg.color = Ink;
            outlineImg.raycastTarget = false;

            return raw;
        }

        internal static void SetPictureTexture(RawImage raw, Texture texture)
        {
            if (raw == null) return;
            raw.texture = texture;
            raw.enabled = texture != null;
            if (texture != null)
            {
                var fitter = raw.GetComponent<CoverAspectFitter>();
                if (fitter != null) fitter.Refresh();
                else ApplyCoverUv(raw, raw.rectTransform);
            }
        }

        internal static void ApplyCoverUv(RawImage raw, RectTransform container)
        {
            if (raw == null || raw.texture == null) return;
            int tw = raw.texture.width;
            int th = raw.texture.height;
            if (tw <= 0 || th <= 0)
            {
                raw.uvRect = new Rect(0f, 0f, 1f, 1f);
                return;
            }

            Rect r = container != null ? container.rect : raw.rectTransform.rect;
            float rw = r.width;
            float rh = r.height;
            if (rw <= 1f || rh <= 1f)
            {
                Vector2 sd = container != null ? container.sizeDelta : raw.rectTransform.sizeDelta;
                rw = sd.x;
                rh = sd.y;
            }
            if (rw <= 1f || rh <= 1f)
            {
                raw.uvRect = new Rect(0f, 0f, 1f, 1f);
                return;
            }

            float texAspect = (float)tw / th;
            float rectAspect = rw / rh;
            if (texAspect > rectAspect)
            {
                float w = rectAspect / texAspect;
                raw.uvRect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else if (texAspect < rectAspect)
            {
                float h = texAspect / rectAspect;
                raw.uvRect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
            else
            {
                raw.uvRect = new Rect(0f, 0f, 1f, 1f);
            }
        }

        public static Texture Portrait(string riderId)
        {
            if (string.IsNullOrEmpty(riderId)) return null;
            string key = riderId.Trim().ToLowerInvariant();
            if (key.Length == 0) return null;

            if (RealLook.Enabled && LookSettings.Current != LookTier.Classic)
            {
                Texture realCached;
                if (PortraitRealCache.TryGetValue(key, out realCached)) return realCached;

                Texture realLoaded = Resources.Load<Texture>("UI/Portraits/" + key + "_real");
                if (realLoaded == null) realLoaded = LoadClassicPortrait(key);
                PortraitRealCache[key] = realLoaded;
                return realLoaded;
            }

            return LoadClassicPortrait(key);
        }

        static Texture LoadClassicPortrait(string key)
        {
            Texture cached;
            if (PortraitCache.TryGetValue(key, out cached)) return cached;

            Texture loaded = Resources.Load<Texture>("UI/Portraits/" + key);
            PortraitCache[key] = loaded;
            return loaded;
        }

        public static Texture LevelPicture(int level)
        {
            int count = Levels.All != null ? Levels.All.Length : 0;
            if (level < 0 || level >= count) return null;

            if (RealLook.Enabled && LookSettings.Current != LookTier.Classic
                && RealLook.ActiveFor(LevelTrackDef(level, count)))
            {
                if (_levelPicturesReal == null || _levelPicturesReal.Length != count)
                {
                    _levelPicturesReal = new Texture[count];
                    _levelPicturesRealLoaded = new bool[count];
                }

                if (!_levelPicturesRealLoaded[level])
                {
                    _levelPicturesRealLoaded[level] = true;
                    Texture loaded = Resources.Load<Texture>("UI/Levels/l" + LevelSuffix(level) + "_real");
                    if (loaded == null) loaded = LoadClassicLevelPicture(level, count);
                    _levelPicturesReal[level] = loaded;
                }
                return _levelPicturesReal[level];
            }

            return LoadClassicLevelPicture(level, count);
        }

        static Texture LoadClassicLevelPicture(int level, int count)
        {
            if (_levelPictures == null || _levelPictures.Length != count)
            {
                _levelPictures = new Texture[count];
                _levelPicturesLoaded = new bool[count];
            }

            if (!_levelPicturesLoaded[level])
            {
                _levelPicturesLoaded[level] = true;
                _levelPictures[level] = Resources.Load<Texture>("UI/Levels/l" + LevelSuffix(level));
            }
            return _levelPictures[level];
        }

        static TrackDefinition LevelTrackDef(int level, int count)
        {
            if (_levelDefs == null || _levelDefs.Length != count)
            {
                _levelDefs = new TrackDefinition[count];
                _levelDefsLoaded = new bool[count];
            }

            if (!_levelDefsLoaded[level])
            {
                _levelDefsLoaded[level] = true;
                LevelDef lvl = Levels.All[level];
                _levelDefs[level] = lvl != null && lvl.MakeDef != null ? lvl.MakeDef() : null;
            }
            return _levelDefs[level];
        }

        static string LevelSuffix(int level)
        {
            return level < 100
                ? TwoDigits[level]
                : level.ToString("00", CultureInfo.InvariantCulture);
        }

        internal static Texture2D LevelPlaceholderTexture(int level)
        {
            int count = Levels.All != null ? Levels.All.Length : 0;
            if (level < 0 || level >= count) return null;

            if (_levelPlaceholders == null || _levelPlaceholders.Length != count)
                _levelPlaceholders = new Texture2D[count];

            if (_levelPlaceholders[level] != null) return _levelPlaceholders[level];

            LevelDef lvl = Levels.All[level];
            TrackDefinition def = lvl.MakeDef != null ? lvl.MakeDef() : null;
            Color sky = def != null ? def.Sky : Sky;
            Color ground = def != null ? def.Ground : Green;
            Color groundAlt = def != null ? def.GroundAlt : Color.Lerp(ground, Ink, 0.22f);
            Color road = def != null ? def.Road : new Color(0.36f, 0.37f, 0.44f);
            Color edgeLine = def != null ? def.EdgeLine : White;
            Color curb = def != null ? def.Curb : Red;
            Color decorA = def != null ? def.DecorA : Yellow;
            Color decorB = def != null ? def.DecorB : Yellow;

            const int w = 192;
            const int h = 120;
            var px = new Color32[w * h];

            float skyLum = 0.299f * sky.r + 0.587f * sky.g + 0.114f * sky.b;
            bool nightSky = skyLum < 0.26f;
            Color sunCol = nightSky
                ? Color.Lerp(decorB, White, 0.35f)
                : Color.Lerp(Yellow, White, 0.20f);
            Color cloudCol = nightSky
                ? Color.Lerp(sky, White, 0.18f)
                : new Color(1f, 1f, 1f, 1f);
            Color hillBack = Color.Lerp(groundAlt, sky, 0.22f);
            Color hillFront = ground;
            Color dashCol = Color.Lerp(decorB, White, 0.45f);
            Color inkCol = Ink;

            bool isPlane = lvl.Vehicle == VehicleType.Plane;
            bool isWater = lvl.Vehicle == VehicleType.Boat || lvl.Vehicle == VehicleType.Speedboat;

            for (int y = 0; y < h; y++)
            {
                float fy = y + 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f;
                    Color c = sky;

                    // Sun or moon disc in upper-right sky.
                    float sunDx = fx - 148f;
                    float sunDy = fy - 95f;
                    float sunR = nightSky ? 12.5f : 14f;
                    if (sunDx * sunDx + sunDy * sunDy <= sunR * sunR)
                    {
                        if (!nightSky || (fx - 153f) * (fx - 153f) + (fy - 98f) * (fy - 98f) > 10.5f * 10.5f)
                            c = sunCol;
                    }

                    // Flat puffy clouds (or flat stars for dark skies).
                    if (!nightSky)
                    {
                        if (InCloud(fx, fy, 42f, 92f, 1.0f) || InCloud(fx, fy, 106f, 101f, 0.78f))
                            c = cloudCol;
                    }
                    else
                    {
                        if ((Mathf.Abs(fx - 34f) < 2f && Mathf.Abs(fy - 98f) < 2f)
                            || (Mathf.Abs(fx - 76f) < 1.8f && Mathf.Abs(fy - 104f) < 1.8f)
                            || (Mathf.Abs(fx - 114f) < 2f && Mathf.Abs(fy - 89f) < 2f)
                            || (Mathf.Abs(fx - 56f) < 1.6f && Mathf.Abs(fy - 84f) < 1.6f))
                            c = sunCol;
                    }

                    if (isPlane)
                    {
                        // Low distant hills across the bottom 30% + yellow sky ring ahead.
                        float backY = 34f + 9f * Mathf.Sin(fx * 0.042f + 0.6f);
                        float frontY = 23f + 7f * Mathf.Sin(fx * 0.055f + 2.4f);
                        if (fy <= backY) c = hillBack;
                        if (fy <= frontY) c = hillFront;

                        float rdx = fx - 96f;
                        float rdy = fy - 68f;
                        float rd = Mathf.Sqrt(rdx * rdx + rdy * rdy);
                        if (rd <= 27f && rd >= 17.5f)
                        {
                            c = (rd >= 24.5f || rd <= 20f) ? inkCol : Yellow;
                        }
                    }
                    else if (isWater)
                    {
                        // Distant island hills + flat water band + crisp wave highlights.
                        float islBack = 64f + 13f * Mathf.Sin(fx * 0.036f + 0.4f);
                        float islFront = 60f + 9f * Mathf.Sin(fx * 0.052f + 2.7f);
                        if (fy <= islBack && fy >= 57f) c = hillBack;
                        if (fy <= islFront && fy >= 57f) c = hillFront;

                        if (fy < 58f)
                        {
                            Color waterCol = Color.Lerp(road, Sky, 0.25f);
                            c = waterCol;

                            // Subtle lighter horizon band & flat cartoon wave bars.
                            if (fy >= 54.5f) c = Color.Lerp(waterCol, White, 0.35f);
                            else
                            {
                                float w1 = Mathf.Abs(fy - (42f + 1.6f * Mathf.Sin(fx * 0.14f)));
                                float w2 = Mathf.Abs(fy - (26f + 2.0f * Mathf.Sin(fx * 0.11f + 1.5f)));
                                float w3 = Mathf.Abs(fy - (11f + 2.2f * Mathf.Sin(fx * 0.09f + 3.0f)));
                                bool seg1 = ((int)(fx + 10f) % 44) < 22;
                                bool seg2 = ((int)(fx + 28f) % 52) < 26;
                                bool seg3 = ((int)(fx + 6f) % 60) < 30;
                                if ((w1 < 1.6f && seg1) || (w2 < 1.9f && seg2) || (w3 < 2.2f && seg3))
                                    c = Color.Lerp(edgeLine, White, 0.55f);
                            }

                            // Perspective course buoys flanking the lane.
                            if ((fx - 46f) * (fx - 46f) + (fy - 32f) * (fy - 32f) <= 22f
                                || (fx - 146f) * (fx - 146f) + (fy - 32f) * (fy - 32f) <= 22f)
                                c = curb;
                            if ((fx - 64f) * (fx - 64f) + (fy - 48f) * (fy - 48f) <= 11f
                                || (fx - 128f) * (fx - 128f) + (fy - 48f) * (fy - 48f) <= 11f)
                                c = decorA;
                        }
                    }
                    else
                    {
                        // Layered rolling hills + perspective curved cartoon road with curbs & dashes.
                        float backHillY = 72f + 13f * Mathf.Sin(fx * 0.036f + 0.5f);
                        float frontHillY = 63f + 8f * Mathf.Sin(fx * 0.052f + 2.6f);
                        if (fy <= backHillY) c = hillBack;
                        if (fy <= frontHillY) c = hillFront;

                        const float horizonY = 64f;
                        if (fy <= horizonY)
                        {
                            float t = (horizonY - fy) / horizonY; // 0 at horizon -> 1 at bottom
                            float curve = Mathf.Sin(t * Mathf.PI * 0.75f) * 10f;
                            float roadCenter = 96f + curve - t * 4f;
                            float halfRoad = Mathf.Lerp(7f, 76f, t * t * 0.45f + t * 0.55f);
                            float dist = Mathf.Abs(fx - roadCenter);
                            float curbW = Mathf.Lerp(2.2f, 7.5f, t);

                            if (dist <= halfRoad + curbW)
                            {
                                if (dist > halfRoad)
                                {
                                    int band = Mathf.FloorToInt(t * 10f);
                                    c = (band % 2 == 0) ? curb : White;
                                }
                                else if (dist > halfRoad - Mathf.Lerp(1.2f, 3.2f, t))
                                {
                                    c = edgeLine;
                                }
                                else
                                {
                                    c = road;
                                    float dashHalf = Mathf.Lerp(0.9f, 3.2f, t);
                                    float dashPhase = Mathf.Repeat(t * 5.2f, 1f);
                                    if (dist <= dashHalf && dashPhase > 0.25f && dashPhase < 0.78f && t > 0.08f)
                                        c = dashCol;
                                }
                            }
                        }
                    }

                    px[y * w + x] = (Color32)c;
                }
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "UiKit_LvlPh_" + level
            };
            tex.SetPixels32(px);
            tex.Apply();
            _levelPlaceholders[level] = tex;
            return tex;
        }

        static bool InCloud(float x, float y, float cx, float cy, float s)
        {
            if (y < cy - 5f * s) return false;
            float d1 = (x - (cx - 10f * s)) * (x - (cx - 10f * s)) + (y - cy) * (y - cy);
            if (d1 <= 64f * s * s) return true;
            float d2 = (x - cx) * (x - cx) + (y - (cy + 4f * s)) * (y - (cy + 4f * s));
            if (d2 <= 100f * s * s) return true;
            float d3 = (x - (cx + 11f * s)) * (x - (cx + 11f * s)) + (y - cy) * (y - cy);
            if (d3 <= 56f * s * s) return true;
            if (y <= cy + 1f * s && x >= cx - 12f * s && x <= cx + 13f * s) return true;
            return false;
        }

        internal static Color LevelThemeColor(int level)
        {
            int count = Levels.All != null ? Levels.All.Length : 0;
            if (level < 0 || level >= count) return Sky;

            if (_levelThemeColors == null || _levelThemeColors.Length != count)
            {
                _levelThemeColors = new Color[count];
                _levelThemeLoaded = new bool[count];
            }

            if (!_levelThemeLoaded[level])
            {
                _levelThemeLoaded[level] = true;
                TrackDefinition def = Levels.All[level].MakeDef != null ? Levels.All[level].MakeDef() : null;
                _levelThemeColors[level] = def != null ? Color.Lerp(def.Sky, def.Ground, 0.28f) : Sky;
            }
            return _levelThemeColors[level];
        }

        internal static Color ContrastTextOn(Color bg)
        {
            float lum = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
            return lum > 0.55f ? Ink : White;
        }

        internal static string VehicleName(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike:      return "Bike";
                case VehicleType.Boat:      return "Boat";
                case VehicleType.Speedboat: return "Speedboat";
                case VehicleType.Plane:     return "Plane";
                case VehicleType.Tank:      return "Tank";
                default:                    return "Car";
            }
        }

        internal static string WeatherWord(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Rain:  return "Rain";
                case WeatherKind.Storm: return "Storm";
                case WeatherKind.Dust:  return "Dust";
                case WeatherKind.Snow:  return "Snow";
                case WeatherKind.Fog:   return "Fog";
                default:                return "";
            }
        }

        // ================================================================================
        //  ICONS
        // ================================================================================

        public static Image Star(RectTransform rt, bool on)
        {
            if (rt == null) return null;
            var img = rt.GetComponent<Image>();
            if (img == null) img = rt.gameObject.AddComponent<Image>();
            img.sprite = GetStarSprite();
            img.color = on ? Yellow : StarOff;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Image Coin(RectTransform rt)
        {
            if (rt == null) return null;
            var img = rt.GetComponent<Image>();
            if (img == null) img = rt.gameObject.AddComponent<Image>();
            img.sprite = GetCoinSprite();
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        internal static Sprite GearSprite()
        {
            if (_gearSprite != null) return _gearSprite;

            const int size = 64;
            const float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float dy = y - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    // 8 flat-topped gear teeth around the ring.
                    float toothWave = Mathf.Cos(ang * 8f);
                    float toothProfile = Mathf.Clamp01((toothWave - 0.15f) * 3.2f);
                    float outerR = Mathf.Lerp(19.5f, 27.5f, toothProfile);
                    const float innerR = 9.5f;

                    float outerA = Mathf.Clamp01(outerR - r + 0.6f);
                    float innerA = Mathf.Clamp01(r - innerR + 0.6f);
                    float a = outerA * innerA;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            _gearSprite = CreateSprite("UiKit_Gear", px, size, Vector4.zero);
            return _gearSprite;
        }

        internal static Sprite ChevronSprite(bool right)
        {
            if (right && _chevronRightSprite != null) return _chevronRightSprite;
            if (!right && _chevronLeftSprite != null) return _chevronLeftSprite;

            const int size = 64;
            var px = new Color32[size * size];

            // Rounded V chevron pointing left or right, centred in 64x64.
            Vector2 tip = right ? new Vector2(43f, 32f) : new Vector2(21f, 32f);
            Vector2 top = right ? new Vector2(23f, 50f) : new Vector2(41f, 50f);
            Vector2 bot = right ? new Vector2(23f, 14f) : new Vector2(41f, 14f);
            const float radius = 5.4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = DistToSegment(p, tip, top);
                    float d2 = DistToSegment(p, tip, bot);
                    float d = Mathf.Min(d1, d2);
                    float a = Mathf.Clamp01(radius - d + 0.65f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            Sprite sp = CreateSprite(right ? "UiKit_ChevR" : "UiKit_ChevL", px, size, Vector4.zero);
            if (right) _chevronRightSprite = sp;
            else _chevronLeftSprite = sp;
            return sp;
        }

        internal static Sprite CloseSprite()
        {
            if (_closeSprite != null) return _closeSprite;

            const int size = 64;
            var px = new Color32[size * size];
            var a1 = new Vector2(18f, 18f);
            var b1 = new Vector2(46f, 46f);
            var a2 = new Vector2(18f, 46f);
            var b2 = new Vector2(46f, 18f);
            const float radius = 5.0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Min(DistToSegment(p, a1, b1), DistToSegment(p, a2, b2));
                    float a = Mathf.Clamp01(radius - d + 0.65f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            _closeSprite = CreateSprite("UiKit_Close", px, size, Vector4.zero);
            return _closeSprite;
        }

        internal static Sprite DiagonalStripeSprite()
        {
            if (_stripeSprite != null) return _stripeSprite;

            // Repeating subtle white diagonal band matching the Levels and Cups backdrops.
            const int size = 256;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Band slope matching ~115 deg CSS stripe angle.
                    float coord = x + y * 0.4663f;
                    float period = 256f;
                    float phase = Mathf.Repeat(coord, period);
                    bool inStripe = phase < period * 0.5f;
                    px[y * size + x] = inStripe
                        ? new Color32(255, 255, 255, 22)
                        : new Color32(255, 255, 255, 0);
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat,
                name = "UiKit_Stripes"
            };
            tex.SetPixels32(px);
            tex.Apply();
            _stripeSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            _stripeSprite.name = "UiKit_Stripes";
            return _stripeSprite;
        }

        // ================================================================================
        //  FORMATTING
        // ================================================================================

        public static string Number(int value)
        {
            if (value >= 0 && value < SmallNumberCacheLimit)
            {
                if (_smallNumbers == null) _smallNumbers = new string[SmallNumberCacheLimit];
                string cached = _smallNumbers[value];
                if (cached == null)
                {
                    cached = value.ToString("#,##0", CultureInfo.InvariantCulture);
                    _smallNumbers[value] = cached;
                }
                return cached;
            }
            return value.ToString("#,##0", CultureInfo.InvariantCulture);
        }

        public static string Clock(float seconds)
        {
            if (seconds <= 0.0001f || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds >= float.MaxValue * 0.5f)
                return "0:00.00";

            int totalCentis = Mathf.RoundToInt(seconds * 100f);
            if (totalCentis < 0) totalCentis = 0;
            if (totalCentis == _lastClockCentis) return _lastClockText;

            int mins = totalCentis / 6000;
            int rem = totalCentis - mins * 6000;
            int secs = rem / 100;
            int centis = rem - secs * 100;

            ClockSb.Length = 0;
            if (mins < 10) ClockSb.Append((char)('0' + mins));
            else if (mins < 100) ClockSb.Append(TwoDigits[mins]);
            else ClockSb.Append(mins.ToString(CultureInfo.InvariantCulture));
            ClockSb.Append(':');
            ClockSb.Append(TwoDigits[secs]);
            ClockSb.Append('.');
            ClockSb.Append(TwoDigits[centis]);

            _lastClockCentis = totalCentis;
            _lastClockText = ClockSb.ToString();
            return _lastClockText;
        }

        internal static string Ordinal(int place)
        {
            if (place >= 1 && place < Ordinals.Length) return Ordinals[place];
            if (place <= 0) return "";
            int mod100 = place % 100;
            if (mod100 >= 11 && mod100 <= 13) return Number(place) + "th";
            switch (place % 10)
            {
                case 1: return Number(place) + "st";
                case 2: return Number(place) + "nd";
                case 3: return Number(place) + "rd";
                default: return Number(place) + "th";
            }
        }

        // ================================================================================
        //  ANIMATIONS
        // ================================================================================

        public static void Pop(Transform t, float amount = 0.12f)
        {
            if (t == null) return;
            if (FinishReplay.ReducedEffects || Weather.ReducedEffects)
            {
                t.localScale = Vector3.one;
                return;
            }
            var pop = t.GetComponent<UiPopAnimator>();
            if (pop == null) pop = t.gameObject.AddComponent<UiPopAnimator>();
            pop.Play(amount);
        }

        internal static void Shake(RectTransform rt, float distance = 8f)
        {
            if (rt == null) return;
            if (FinishReplay.ReducedEffects || Weather.ReducedEffects) return;
            var shake = rt.GetComponent<UiShakeAnimator>();
            if (shake == null) shake = rt.gameObject.AddComponent<UiShakeAnimator>();
            shake.Play(distance);
        }

        // ================================================================================
        //  PROCEDURAL 9-SLICE & FLAT ICON GENERATORS
        // ================================================================================

        static PlateSpriteSet GetPlateSprites(float radius)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(radius), 0, 64);
            PlateSpriteSet set;
            if (PlateCache.TryGetValue(r, out set) && set.Solid != null && set.Fill != null && set.Outline != null)
                return set;

            int border = Mathf.Max(r + 1, 6);
            int size = border * 2 + 4;
            float half = size * 0.5f;
            float halfBox = half - 0.5f;

            var solidPx = new Color32[size * size];
            var fillPx = new Color32[size * size];
            var outlinePx = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float sd = RoundedRectSdf(px, py, halfBox, halfBox, r);

                    float outerA = Mathf.Clamp01(0.5f - sd);
                    float innerA = Mathf.Clamp01(sd + OutlineWidth + 0.5f);
                    float outlineA = outerA * innerA;
                    float fillA = Mathf.Clamp01(-sd - (OutlineWidth * 0.5f) + 0.5f);

                    int idx = y * size + x;
                    solidPx[idx] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(outerA * 255f));
                    fillPx[idx] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(fillA * 255f));
                    outlinePx[idx] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(outlineA * 255f));
                }
            }

            var b = new Vector4(border, border, border, border);
            set = new PlateSpriteSet
            {
                Solid = CreateSprite("UiKit_Solid_" + r, solidPx, size, b),
                Fill = CreateSprite("UiKit_Fill_" + r, fillPx, size, b),
                Outline = CreateSprite("UiKit_Out_" + r, outlinePx, size, b)
            };
            PlateCache[r] = set;
            return set;
        }

        static Sprite GetOutlineSprite(float radius, float thickness)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(radius), 0, 64);
            int t = Mathf.Clamp(Mathf.RoundToInt(thickness), 1, 16);
            if (t == (int)OutlineWidth) return GetPlateSprites(r).Outline;

            long key = ((long)r << 16) | (uint)t;
            Sprite cached;
            if (ThickOutlineCache.TryGetValue(key, out cached) && cached != null) return cached;

            int border = Mathf.Max(r + 1, t + 2);
            int size = border * 2 + 4;
            float half = size * 0.5f;
            float halfBox = half - 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float pxCoord = (x + 0.5f) - half;
                    float sd = RoundedRectSdf(pxCoord, py, halfBox, halfBox, r);
                    float outerA = Mathf.Clamp01(0.5f - sd);
                    float innerA = Mathf.Clamp01(sd + t + 0.5f);
                    float a = outerA * innerA;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            var sp = CreateSprite("UiKit_Ring_" + r + "_" + t, px, size, new Vector4(border, border, border, border));
            ThickOutlineCache[key] = sp;
            return sp;
        }

        internal static Sprite StarOutlineSprite()
        {
            if (_starOutlineSprite != null) return _starOutlineSprite;

            const int size = 64;
            const float half = (size - 1) * 0.5f;
            float[] vx, vy;
            BuildStarVerts(out vx, out vy);

            Color fillCol = Hex(0x232938);
            Color edgeCol = Hex(0x9CA8BE);
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = y - half;
                for (int x = 0; x < size; x++)
                {
                    float pxCoord = x - half;
                    float sd = StarSdf(pxCoord, py, vx, vy);
                    float outerA = Mathf.Clamp01(0.75f - sd);
                    if (outerA <= 0.002f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Thin crisp outline band around a dark star interior.
                    float edgeT = Mathf.Clamp01((sd + 3.4f) * 1.15f);
                    Color c = Color.Lerp(fillCol, edgeCol, edgeT);
                    px[y * size + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(outerA * 255f));
                }
            }

            _starOutlineSprite = CreateSprite("UiKit_StarOutline", px, size, Vector4.zero);
            return _starOutlineSprite;
        }

        internal static Sprite LockSprite()
        {
            if (_lockSprite != null) return _lockSprite;

            const int size = 64;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float pxCoord = x + 0.5f;

                    // Lock body (rounded rect).
                    float bodySd = RoundedRectSdf(pxCoord - 32f, py - 22f, 15.5f, 12.5f, 4.5f);

                    // U-shaped shackle arch + legs.
                    float archD = Mathf.Sqrt((pxCoord - 32f) * (pxCoord - 32f) + (py - 38f) * (py - 38f));
                    float archSd = py >= 38f ? Mathf.Abs(archD - 9.5f) - 2.6f : 99f;
                    float legL = CapsuleSdf(pxCoord, py, 22.5f, 32f, 22.5f, 38.5f, 2.6f);
                    float legR = CapsuleSdf(pxCoord, py, 41.5f, 32f, 41.5f, 38.5f, 2.6f);
                    float shackleSd = Mathf.Min(archSd, Mathf.Min(legL, legR));

                    float shapeSd = Mathf.Min(bodySd, shackleSd);

                    // Keyhole cutout inside body.
                    float keyCircle = Mathf.Sqrt((pxCoord - 32f) * (pxCoord - 32f) + (py - 25f) * (py - 25f)) - 3.3f;
                    float keyStem = CapsuleSdf(pxCoord, py, 32f, 24.5f, 32f, 16.5f, 1.8f);
                    float keySd = Mathf.Min(keyCircle, keyStem);

                    px[y * size + x] = ShadeOutlinedGlyph(shapeSd, keySd, 3.0f);
                }
            }

            _lockSprite = CreateSprite("UiKit_Lock", px, size, Vector4.zero);
            return _lockSprite;
        }

        internal static Sprite VehicleIconSprite(VehicleType vehicle)
        {
            int idx = (int)vehicle;
            if (idx < 0 || idx >= 8) idx = 0;
            if (_vehicleIcons == null) _vehicleIcons = new Sprite[8];
            if (_vehicleIcons[idx] != null) return _vehicleIcons[idx];

            const int size = 64;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float pxCoord = x + 0.5f;
                    float shapeSd = 99f;
                    float cutoutSd = 99f;

                    switch (vehicle)
                    {
                        case VehicleType.Bike:
                        {
                            float w1 = Mathf.Sqrt((pxCoord - 16f) * (pxCoord - 16f) + (py - 20f) * (py - 20f));
                            float w2 = Mathf.Sqrt((pxCoord - 48f) * (pxCoord - 48f) + (py - 20f) * (py - 20f));
                            float wheel1 = Mathf.Abs(w1 - 7.5f) - 2.3f;
                            float wheel2 = Mathf.Abs(w2 - 7.5f) - 2.3f;
                            float frame1 = CapsuleSdf(pxCoord, py, 16f, 20f, 33f, 34f, 3.0f);
                            float seat = CapsuleSdf(pxCoord, py, 20f, 31f, 34f, 34f, 3.2f);
                            float bodyBar = CapsuleSdf(pxCoord, py, 24f, 22f, 40f, 31f, 3.2f);
                            float fork = CapsuleSdf(pxCoord, py, 48f, 20f, 39f, 43f, 2.3f);
                            float bars = CapsuleSdf(pxCoord, py, 34f, 43f, 42f, 43f, 2.2f);
                            shapeSd = Mathf.Min(Mathf.Min(wheel1, wheel2),
                                Mathf.Min(Mathf.Min(frame1, seat), Mathf.Min(bodyBar, Mathf.Min(fork, bars))));
                            break;
                        }
                        case VehicleType.Boat:
                        case VehicleType.Speedboat:
                        {
                            float hull = RoundedRectSdf(pxCoord - 30f, py - 24f, 18f, 5.2f, 3.5f);
                            float bow = CapsuleSdf(pxCoord, py, 42f, 25f, 54f, 28f, 3.6f);
                            float cabin = RoundedRectSdf(pxCoord - 29f, py - 33f, 8.5f, 4.5f, 3.2f);
                            float wake1 = CapsuleSdf(pxCoord, py, 11f, 14f, 28f, 14f, 1.8f);
                            float wake2 = CapsuleSdf(pxCoord, py, 34f, 14f, 50f, 14f, 1.8f);
                            shapeSd = Mathf.Min(Mathf.Min(hull, bow), Mathf.Min(cabin, Mathf.Min(wake1, wake2)));
                            cutoutSd = RoundedRectSdf(pxCoord - 31f, py - 33.5f, 4.2f, 2.0f, 1.0f);
                            break;
                        }
                        case VehicleType.Plane:
                        {
                            float fuse = CapsuleSdf(pxCoord, py, 13f, 32f, 51f, 32f, 4.6f);
                            float wing = CapsuleSdf(pxCoord, py, 33f, 11f, 33f, 53f, 4.4f);
                            float tail = CapsuleSdf(pxCoord, py, 15f, 21f, 15f, 43f, 3.0f);
                            float prop = CapsuleSdf(pxCoord, py, 54f, 25f, 54f, 39f, 1.8f);
                            shapeSd = Mathf.Min(Mathf.Min(fuse, wing), Mathf.Min(tail, prop));
                            break;
                        }
                        case VehicleType.Tank:
                        {
                            float track = RoundedRectSdf(pxCoord - 32f, py - 18f, 21f, 6.2f, 6.0f);
                            float hull = RoundedRectSdf(pxCoord - 30f, py - 26.5f, 15.5f, 4.8f, 3.0f);
                            float turret = RoundedRectSdf(pxCoord - 28f, py - 35f, 9.0f, 5.2f, 4.5f);
                            float barrel = CapsuleSdf(pxCoord, py, 34f, 36f, 54f, 36f, 2.5f);
                            shapeSd = Mathf.Min(Mathf.Min(track, hull), Mathf.Min(turret, barrel));
                            float r1 = Mathf.Sqrt((pxCoord - 19f) * (pxCoord - 19f) + (py - 18f) * (py - 18f)) - 2.6f;
                            float r2 = Mathf.Sqrt((pxCoord - 32f) * (pxCoord - 32f) + (py - 18f) * (py - 18f)) - 2.6f;
                            float r3 = Mathf.Sqrt((pxCoord - 45f) * (pxCoord - 45f) + (py - 18f) * (py - 18f)) - 2.6f;
                            cutoutSd = Mathf.Min(r1, Mathf.Min(r2, r3));
                            break;
                        }
                        default: // Car
                        {
                            float body = RoundedRectSdf(pxCoord - 32f, py - 26f, 21f, 6.2f, 4.2f);
                            float roof = RoundedRectSdf(pxCoord - 30f, py - 35f, 11.5f, 6.0f, 5.5f);
                            float wl = Mathf.Sqrt((pxCoord - 19f) * (pxCoord - 19f) + (py - 19f) * (py - 19f)) - 6.6f;
                            float wr = Mathf.Sqrt((pxCoord - 45f) * (pxCoord - 45f) + (py - 19f) * (py - 19f)) - 6.6f;
                            shapeSd = Mathf.Min(Mathf.Min(body, roof), Mathf.Min(wl, wr));
                            float win = RoundedRectSdf(pxCoord - 31f, py - 35.5f, 6.8f, 2.8f, 1.5f);
                            float hubL = Mathf.Sqrt((pxCoord - 19f) * (pxCoord - 19f) + (py - 19f) * (py - 19f)) - 2.8f;
                            float hubR = Mathf.Sqrt((pxCoord - 45f) * (pxCoord - 45f) + (py - 19f) * (py - 19f)) - 2.8f;
                            cutoutSd = Mathf.Min(win, Mathf.Min(hubL, hubR));
                            break;
                        }
                    }

                    px[y * size + x] = ShadeOutlinedGlyph(shapeSd, cutoutSd, 2.8f);
                }
            }

            _vehicleIcons[idx] = CreateSprite("UiKit_Veh_" + vehicle, px, size, Vector4.zero);
            return _vehicleIcons[idx];
        }

        static Color32 ShadeOutlinedGlyph(float shapeSd, float cutoutSd, float outlineW)
        {
            float outerA = Mathf.Clamp01(outlineW + 0.65f - shapeSd);
            if (outerA <= 0.002f) return new Color32(0, 0, 0, 0);

            float fillT = Mathf.Clamp01(0.55f - shapeSd);
            float cutT = Mathf.Clamp01(0.55f - cutoutSd);
            float whiteFactor = fillT * (1f - cutT);
            Color c = Color.Lerp(Ink, White, whiteFactor);
            return new Color32(
                (byte)Mathf.RoundToInt(c.r * 255f),
                (byte)Mathf.RoundToInt(c.g * 255f),
                (byte)Mathf.RoundToInt(c.b * 255f),
                (byte)Mathf.RoundToInt(outerA * 255f));
        }

        static float CapsuleSdf(float px, float py, float ax, float ay, float bx, float by, float r)
        {
            float pax = px - ax, pay = py - ay;
            float bax = bx - ax, bay = by - ay;
            float lenSq = bax * bax + bay * bay;
            float h = lenSq > 1e-5f ? Mathf.Clamp01((pax * bax + pay * bay) / lenSq) : 0f;
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        static void BuildStarVerts(out float[] vx, out float[] vy)
        {
            const float outerR = 29.5f;
            const float innerR = 12.2f;
            vx = new float[10];
            vy = new float[10];
            for (int k = 0; k < 10; k++)
            {
                float a = Mathf.PI * 0.5f + k * (Mathf.PI * 2f / 10f);
                float r = (k % 2 == 0) ? outerR : innerR;
                vx[k] = Mathf.Cos(a) * r;
                vy[k] = Mathf.Sin(a) * r;
            }
        }

        static float StarSdf(float pxCoord, float py, float[] vx, float[] vy)
        {
            float minDistSq = float.MaxValue;
            bool inside = false;
            for (int k = 0; k < 10; k++)
            {
                int n = (k + 1) % 10;
                float ax = vx[k], ay = vy[k];
                float bx = vx[n], by = vy[n];

                if ((ay > py) != (by > py))
                {
                    float crossX = ax + (py - ay) * (bx - ax) / (by - ay);
                    if (pxCoord < crossX) inside = !inside;
                }

                float ex = bx - ax, ey = by - ay;
                float lenSq = ex * ex + ey * ey;
                float t = lenSq > 1e-5f
                    ? Mathf.Clamp01(((pxCoord - ax) * ex + (py - ay) * ey) / lenSq)
                    : 0f;
                float dx = pxCoord - (ax + ex * t);
                float dy = py - (ay + ey * t);
                float d2 = dx * dx + dy * dy;
                if (d2 < minDistSq) minDistSq = d2;
            }
            return inside ? -Mathf.Sqrt(minDistSq) : Mathf.Sqrt(minDistSq);
        }

        static Sprite GetStarSprite()
        {
            if (_starSprite != null) return _starSprite;

            const int size = 64;
            const float half = (size - 1) * 0.5f;
            float[] vx, vy;
            BuildStarVerts(out vx, out vy);

            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float py = y - half;
                for (int x = 0; x < size; x++)
                {
                    float pxCoord = x - half;
                    float sd = StarSdf(pxCoord, py, vx, vy);
                    float alpha = Mathf.Clamp01(0.75f - sd);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            _starSprite = CreateSprite("UiKit_Star", px, size, Vector4.zero);
            return _starSprite;
        }

        static Sprite GetCoinSprite()
        {
            if (_coinSprite != null) return _coinSprite;

            // Matches ui.html: flat #FFD028 fill with a crisp #D99A00 border.
            const int size = 64;
            const float half = (size - 1) * 0.5f;
            const float outerR = 29.5f;
            const float innerR = 20.5f;
            Color fillCol = Yellow;
            Color rimCol = Hex(0xD99A00);

            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = y - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(outerR - d + 0.6f);
                    if (alpha <= 0.002f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float rimT = Mathf.Clamp01(d - innerR + 0.5f);
                    Color c = Color.Lerp(fillCol, rimCol, rimT);
                    px[y * size + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            _coinSprite = CreateSprite("UiKit_Coin", px, size, Vector4.zero);
            return _coinSprite;
        }

        static float RoundedRectSdf(float px, float py, float halfW, float halfH, float radius)
        {
            float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
            float qx = Mathf.Abs(px) - (halfW - r);
            float qy = Mathf.Abs(py) - (halfH - r);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float t = lenSq > 1e-5f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        static Sprite CreateSprite(string spriteName, Color32[] pixels, int size, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = spriteName
            };
            tex.SetPixels32(pixels);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, border);
            sp.name = spriteName;
            return sp;
        }
    }

    // ====================================================================================
    //  INTERNAL UIKIT COMPONENTS (ZERO PER-FRAME ALLOCATIONS)
    // ====================================================================================

    /// <summary>Solid 8-direction ink outline + hard bottom drop shadow for cartoon titles.</summary>
    internal sealed class InkTextOutline : BaseMeshEffect
    {
        public Color OutlineColor = new Color(0.078f, 0.094f, 0.129f, 1f);
        public float Thickness = 4f;
        public float DropShadow = 3f;

        static readonly Vector2[] RingDirs =
        {
            new Vector2( 1f,  0f),
            new Vector2(-1f,  0f),
            new Vector2( 0f,  1f),
            new Vector2( 0f, -1f),
            new Vector2( 0.7071f,  0.7071f),
            new Vector2(-0.7071f,  0.7071f),
            new Vector2( 0.7071f, -0.7071f),
            new Vector2(-0.7071f, -0.7071f)
        };

        readonly List<UIVertex> _source = new List<UIVertex>(128);
        readonly List<UIVertex> _output = new List<UIVertex>(1280);

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            _source.Clear();
            _output.Clear();
            vh.GetUIVertexStream(_source);

            int count = _source.Count;
            if (count == 0) return;

            Color32 col32 = OutlineColor;

            // Extra hard drop underneath the outline for chunkier title contrast.
            if (DropShadow > 0.1f)
                AppendOffset(count, 0f, -(Thickness + DropShadow), col32);

            for (int d = 0; d < RingDirs.Length; d++)
                AppendOffset(count, RingDirs[d].x * Thickness, RingDirs[d].y * Thickness, col32);

            for (int i = 0; i < count; i++)
                _output.Add(_source[i]);

            vh.Clear();
            vh.AddUIVertexTriangleStream(_output);
        }

        void AppendOffset(int count, float dx, float dy, Color32 col)
        {
            for (int i = 0; i < count; i++)
            {
                UIVertex v = _source[i];
                v.position.x += dx;
                v.position.y += dy;
                Color32 c = col;
                c.a = (byte)((c.a * v.color.a) / 255);
                v.color = c;
                _output.Add(v);
            }
        }
    }

    /// <summary>Keeps a RawImage cropped to cover its container whenever the rect resizes.</summary>
    internal sealed class CoverAspectFitter : MonoBehaviour
    {
        RawImage _raw;
        RectTransform _container;

        public void Bind(RawImage raw, RectTransform container)
        {
            _raw = raw;
            _container = container;
        }

        public void Refresh()
        {
            if (_raw != null) UiKit.ApplyCoverUv(_raw, _container);
        }

        void OnEnable()
        {
            Refresh();
        }

        void OnRectTransformDimensionsChange()
        {
            Refresh();
        }
    }

    /// <summary>Presses a PlateButton's face down onto its 6-unit shadow in 80 ms (unscaled).</summary>
    internal sealed class UiPressAnimator : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Duration = 0.08f;

        RectTransform _body;
        Button _button;
        float _drop = 6f;
        float _t;
        float _target;

        public void Bind(RectTransform body, Button button, float drop)
        {
            _body = body;
            _button = button;
            _drop = drop;
            _t = 0f;
            _target = 0f;
            enabled = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            SetTarget(1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            SetTarget(0f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetTarget(0f);
        }

        void SetTarget(float target)
        {
            _target = target;
            if (FinishReplay.ReducedEffects || Weather.ReducedEffects)
            {
                _t = target;
                ApplyOffset();
                enabled = false;
                return;
            }
            enabled = true;
        }

        void Update()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Duration;
            _t = Mathf.MoveTowards(_t, _target, step);
            ApplyOffset();
            if (Mathf.Abs(_t - _target) <= 0.0001f)
            {
                _t = _target;
                ApplyOffset();
                enabled = false;
            }
        }

        void ApplyOffset()
        {
            if (_body == null) return;
            float e = 1f - (1f - _t) * (1f - _t);
            float y = -_drop * e;
            _body.offsetMin = new Vector2(0f, y);
            _body.offsetMax = new Vector2(0f, y);
        }

        void OnDisable()
        {
            _t = 0f;
            _target = 0f;
            ApplyOffset();
            enabled = false;
        }
    }

    /// <summary>Short unscaled scale bounce for buttons, coins and newly purchased upgrades.</summary>
    internal sealed class UiPopAnimator : MonoBehaviour
    {
        const float Duration = 0.18f;

        float _elapsed;
        float _amount;

        public void Play(float amount)
        {
            _amount = amount;
            _elapsed = 0f;
            enabled = true;
        }

        void Update()
        {
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float u = Mathf.Clamp01(_elapsed / Duration);
            float s;
            if (u < 0.35f)
            {
                float k = u / 0.35f;
                s = 1f + _amount * (1f - (1f - k) * (1f - k));
            }
            else
            {
                float k = (u - 0.35f) / 0.65f;
                s = 1f + _amount * (1f - k) * (1f - k);
            }
            transform.localScale = new Vector3(s, s, 1f);

            if (u >= 1f)
            {
                transform.localScale = Vector3.one;
                enabled = false;
            }
        }

        void OnDisable()
        {
            transform.localScale = Vector3.one;
            enabled = false;
        }
    }

    /// <summary>Soft horizontal shake for unaffordable prices, unscaled time.</summary>
    internal sealed class UiShakeAnimator : MonoBehaviour
    {
        const float Duration = 0.28f;

        RectTransform _rt;
        Vector2 _restPos;
        bool _hasRest;
        float _elapsed;
        float _distance;

        public void Play(float distance)
        {
            if (_rt == null) _rt = (RectTransform)transform;
            // A component that was just added is enabled already: without _hasRest the first shake
            // forgot where the button belongs and left it in the wrong place.
            if (!_hasRest || !enabled)
            {
                _restPos = _rt.anchoredPosition;
                _hasRest = true;
            }
            _distance = distance;
            _elapsed = 0f;
            enabled = true;
        }

        void Update()
        {
            if (_rt == null) { enabled = false; return; }
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float u = Mathf.Clamp01(_elapsed / Duration);
            float decay = 1f - u;
            float offset = Mathf.Sin(u * Mathf.PI * 5f) * decay * _distance;
            _rt.anchoredPosition = new Vector2(_restPos.x + offset, _restPos.y);

            if (u >= 1f)
            {
                _rt.anchoredPosition = _restPos;
                enabled = false;
            }
        }

        void OnDisable()
        {
            if (_rt != null && _hasRest)
                _rt.anchoredPosition = _restPos;
            enabled = false;
        }
    }

    /// <summary>
    /// Slides registered plates in from their screen edge in 180 ms (cubic ease-out, unscaled).
    /// Instant when fewer effects are enabled. Zero per-frame allocations.
    /// </summary>
    internal sealed class UiSlideGroup : MonoBehaviour
    {
        const float Duration = 0.18f;

        struct Entry
        {
            public RectTransform Rect;
            public Vector2 RestPos;
            public Vector2 Offset;
        }

        readonly List<Entry> _entries = new List<Entry>(16);
        float _elapsed;

        public void Clear()
        {
            SnapToRest();
            _entries.Clear();
        }

        public void Add(RectTransform rt, Vector2 slideFromOffset)
        {
            if (rt == null) return;
            _entries.Add(new Entry
            {
                Rect = rt,
                RestPos = rt.anchoredPosition,
                Offset = slideFromOffset
            });
        }

        public void UpdateRestPositions()
        {
            if (enabled) return;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry e = _entries[i];
                if (e.Rect == null) continue;
                e.RestPos = e.Rect.anchoredPosition;
                _entries[i] = e;
            }
        }

        public void Play()
        {
            if (_entries.Count == 0)
            {
                enabled = false;
                return;
            }
            if (FinishReplay.ReducedEffects || Weather.ReducedEffects)
            {
                SnapToRest();
                enabled = false;
                return;
            }
            _elapsed = 0f;
            Apply(0f);
            enabled = true;
        }

        void Update()
        {
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float u = Mathf.Clamp01(_elapsed / Duration);
            float ease = 1f - (1f - u) * (1f - u) * (1f - u);
            Apply(ease);
            if (u >= 1f)
            {
                SnapToRest();
                enabled = false;
            }
        }

        void Apply(float ease)
        {
            float remain = 1f - ease;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry e = _entries[i];
                if (e.Rect != null)
                    e.Rect.anchoredPosition = e.RestPos + e.Offset * remain;
            }
        }

        public void SnapToRest()
        {
            enabled = false;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry e = _entries[i];
                if (e.Rect != null)
                    e.Rect.anchoredPosition = e.RestPos;
            }
        }

        void OnDisable()
        {
            SnapToRest();
            enabled = false;
        }
    }

    /// <summary>Lightweight horizontal drag listener used for turning the 3D machine or swiping pages.</summary>
    internal sealed class UiDragSurface : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<float> OnDeltaX;
        public Action<float> OnSwipeX;

        Vector2 _startPos;

        public void OnBeginDrag(PointerEventData eventData)
        {
            _startPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (OnDeltaX != null)
                OnDeltaX(eventData.delta.x);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (OnSwipeX == null) return;
            Vector2 diff = eventData.position - _startPos;
            if (Mathf.Abs(diff.x) > 56f && Mathf.Abs(diff.x) > Mathf.Abs(diff.y) * 1.15f)
                OnSwipeX(diff.x);
        }
    }
}
