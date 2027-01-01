using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Builds the interface from code with uGUI. Uses the Baloo ExtraBold dynamic font when
    /// present in Resources so all labels share the chunky cartoon look with zero TMP dependency.
    /// Never sets FontStyle.Bold on dynamic fonts.
    /// </summary>
    public static class UIFactory
    {
        static readonly Color InkColor = new Color32(0x14, 0x18, 0x21, 0xFF);
        static Font _font;
        static bool _fontIsBaloo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _font = null;
            _fontIsBaloo = false;
        }

        public static Font UiFont
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("UI/Fonts/Baloo-ExtraBold");
                    if (_font == null) _font = Resources.Load<Font>("UI/Fonts/Baloo-SemiBold");
                    _fontIsBaloo = _font != null;
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (_font == null) _font = UnityEngine.Font.CreateDynamicFontFromOSFont("Arial", 32);
                }
                return _font;
            }
        }

        public static Canvas CreateCanvas(string name, Transform parent, int sortOrder = 0)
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

            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Rect(string name, Transform parent,
                                         Vector2 anchorMin, Vector2 anchorMax,
                                         Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image Panel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                  Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var rt = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color,
                                 TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            Font font = UiFont;
            // Baloo sits high in its line box; shift downward to match UiKit.Label centring.
            float shift = UiKit.BalooShift(size, alignment, _fontIsBaloo);
            var rt = Rect(name, parent, Vector2.zero, Vector2.one,
                new Vector2(0f, -shift), new Vector2(0f, -shift));
            var label = rt.gameObject.AddComponent<RacerLabel>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.fontStyle = FontStyle.Normal;
            return label;
        }

        /// <summary>Label with a crisp ink outline and hard drop shadow for reading over scenes.</summary>
        public static Text ShadowLabel(string name, Transform parent, string text, int size, Color color,
                                       TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Label(name, parent, text, size, color, alignment);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = InkColor;
            outline.effectDistance = new Vector2(2f, -2f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = InkColor;
            shadow.effectDistance = new Vector2(0f, -3f);
            return label;
        }

        public static Button TextButton(string name, Transform parent, string caption, Color color,
                                        Vector2 anchoredPosition, Vector2 size, Action onClick)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPosition;

            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            UiSprites.Round(image);

            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            var label = Label("Text", rt, caption, 34, Color.white);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = InkColor;
            shadow.effectDistance = new Vector2(0f, -2.5f);

            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    AudioManager.Play(SfxId.Click);
                    onClick();
                });
            }
            return button;
        }

        /// <summary>Rounded cartoon card used by legacy callers.</summary>
        public static Image Card(string name, Transform parent, Vector2 anchoredPosition, Vector2 size, Color color)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPosition;
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            UiSprites.Round(image);
            return image;
        }

        public static Image Bar(string name, Transform parent, Vector2 anchoredPosition, Vector2 size,
                                Color background, Color fill, out Image fillImage)
        {
            var back = Card(name, parent, anchoredPosition, size, background);
            var fillRect = Rect("Fill", back.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(4f, 4f), new Vector2(-4f, -4f));
            fillImage = fillRect.gameObject.AddComponent<Image>();
            fillImage.color = fill;
            fillImage.sprite = UiSprites.RoundedPanel();
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 0f;
            fillImage.raycastTarget = false;
            return back;
        }

        public static void SetAnchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
        }

        /// <summary>Heavy HUD label with a crisp ink outline and hard drop shadow.</summary>
        public static Text HudText(string name, Transform parent, string text, int size, Color color,
                                   TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Label(name, parent, text, size, color, alignment);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = InkColor;
            outline.effectDistance = new Vector2(2.2f, -2.2f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = InkColor;
            shadow.effectDistance = new Vector2(0f, -3f);
            return label;
        }

        /// <summary>
        /// Flat cartoon HUD plate: hard 6-unit ink drop shadow below, solid fill, and crisp 4-unit
        /// outline rim (no glass, no gradients, no glow).
        /// </summary>
        public static RectTransform HudPlate(string name, Transform parent, Vector2 anchor, Vector2 pivot,
                                             Vector2 anchoredPos, Vector2 size, Color fillColor, Color rimColor,
                                             Color accentColor, out Image fillImage, out Image rimImage)
        {
            var plate = Rect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            plate.pivot = pivot;
            plate.sizeDelta = size;
            plate.anchoredPosition = anchoredPos;

            var shadowRt = Rect("Shadow", plate, Vector2.zero, Vector2.one,
                new Vector2(0f, -6f), new Vector2(0f, -6f));
            var shadowImg = shadowRt.gameObject.AddComponent<Image>();
            shadowImg.sprite = UiSprites.HudPlateFill();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = InkColor;
            shadowImg.raycastTarget = false;

            var fillRt = Rect("Fill", plate, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fillImage = fillRt.gameObject.AddComponent<Image>();
            fillImage.sprite = UiSprites.HudPlateFill();
            fillImage.type = Image.Type.Sliced;
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            if (accentColor.a > 0.01f)
            {
                var accentRt = Rect("Accent", plate, new Vector2(0.08f, 1f), new Vector2(0.92f, 1f),
                    new Vector2(0f, -10f), new Vector2(0f, -5f));
                var accentImg = accentRt.gameObject.AddComponent<Image>();
                accentImg.sprite = UiSprites.HudPillFill();
                accentImg.type = Image.Type.Sliced;
                accentImg.color = accentColor;
                accentImg.raycastTarget = false;
            }

            var rimRt = Rect("Rim", plate, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rimImage = rimRt.gameObject.AddComponent<Image>();
            rimImage.sprite = UiSprites.HudPlateRim();
            rimImage.type = Image.Type.Sliced;
            rimImage.color = rimColor;
            rimImage.raycastTarget = false;

            return plate;
        }
    }
}
