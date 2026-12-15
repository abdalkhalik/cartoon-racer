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
    /// Builds the whole interface from code with uGUI. Legacy <see cref="Text"/> is used on purpose:
    /// it renders with Unity's built-in font, so the project needs no TMP essentials import.
    /// </summary>
    public static class UIFactory
    {
        static Font _font;

        public static Font UiFont
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (_font == null) _font = UnityEngine.Font.CreateDynamicFontFromOSFont("Arial", 32);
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
            // Phones get a smaller reference size, so the HUD, menus and touch pads draw about 20%
            // larger than on desktop and stay readable on a 6-inch screen.
            scaler.referenceResolution = TouchControls.ShouldShow
                ? new Vector2(1600f, 900f)
                : new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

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
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = UiFont;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.fontStyle = FontStyle.Bold;
            return label;
        }

        /// <summary>Label plus a hard drop shadow — reads well over a bright cartoon scene.</summary>
        public static Text ShadowLabel(string name, Transform parent, string text, int size, Color color,
                                       TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Label(name, parent, text, size, color, alignment);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(3f, -3f);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.55f);
            outline.effectDistance = new Vector2(2f, -2f);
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
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            var label = Label("Text", rt, caption, 40, Color.white);
            label.fontStyle = FontStyle.Bold;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(2f, -2f);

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

        /// <summary>Rounded cartoon card used by the menus, HUD and the results table.</summary>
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

        /// <summary>Bold HUD label with a strong dark outline and drop shadow for all 14 worlds.</summary>
        public static Text HudText(string name, Transform parent, string text, int size, Color color,
                                   TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Label(name, parent, text, size, color, alignment);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.05f, 0.12f, 0.92f);
            outline.effectDistance = new Vector2(2.2f, -2.2f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            shadow.effectDistance = new Vector2(2.5f, -3f);
            return label;
        }

        /// <summary>
        /// Shared cartoon HUD plate: soft drop shadow, dark translucent fill, optional top bright
        /// accent bar, and a crisp 3-4px light rim with dark outer hairline.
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
                new Vector2(-8f, -12f), new Vector2(10f, 4f));
            var shadowImg = shadowRt.gameObject.AddComponent<Image>();
            shadowImg.sprite = UiSprites.HudSoftShadow();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(0.02f, 0.03f, 0.08f, 0.48f);
            shadowImg.raycastTarget = false;

            var fillRt = Rect("Fill", plate, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fillImage = fillRt.gameObject.AddComponent<Image>();
            fillImage.sprite = UiSprites.HudPlateFill();
            fillImage.type = Image.Type.Sliced;
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            if (accentColor.a > 0.01f)
            {
                var accentRt = Rect("Accent", plate, new Vector2(0.07f, 1f), new Vector2(0.93f, 1f),
                    new Vector2(0f, -10.5f), new Vector2(0f, -5.5f));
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
