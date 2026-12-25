using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Shared dark-glass UI helpers backed by <see cref="ControlArt"/> so the HUD, pause card
    /// and Controls page match the on-screen touch controls.
    /// </summary>
    public static class Glass
    {
        // plate and plate_pill include 14 canvas units of soft shadow on each side (24.5 px at 1.75).
        const float PlateSoftEdge = 14f;
        // slab includes 2 canvas units of soft anti-aliased edge on each side.
        const float SlabSoftEdge = 2f;
        // Native visible radius of btn_tiny before scaling.
        const float TinyVisibleRadius = 31f;
        const float MinRoundTouchRadius = 40f;

        static readonly Color LabelShadowColor = new Color(0.02f, 0.04f, 0.07f, 0.65f);
        static readonly Color DarkTextShadowColor = new Color(0.02f, 0.04f, 0.07f, 0.14f);

        /// <summary>
        /// Places a dark glass plate behind the content of <paramref name="rt"/>. The soft shadow
        /// edge reaches outside <paramref name="rt"/> so the visible glass matches <paramref name="rt"/>.
        /// </summary>
        public static Image Plate(RectTransform rt, bool pill = false)
        {
            if (rt == null) return null;

            string spriteName = pill ? "plate_pill" : "plate";
            Transform existing = rt.Find("GlassPlate");
            if (existing != null)
            {
                Image existingImg = existing.GetComponent<Image>();
                if (existingImg != null)
                {
                    existingImg.sprite = ControlArt.Get(spriteName);
                    existingImg.type = Image.Type.Sliced;
                    existingImg.color = Color.white;
                    existing.SetAsFirstSibling();
                    return existingImg;
                }
            }

            var plateRt = UIFactory.Rect("GlassPlate", rt, Vector2.zero, Vector2.one,
                new Vector2(-PlateSoftEdge, -PlateSoftEdge),
                new Vector2(PlateSoftEdge, PlateSoftEdge));
            plateRt.SetAsFirstSibling();

            var img = plateRt.gameObject.AddComponent<Image>();
            img.sprite = ControlArt.Get(spriteName);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Baloo label matching <see cref="UiKit.Label"/> with a soft dark drop shadow.
        /// </summary>
        public static Text Label(string name, Transform parent, string text, int size, Color color,
                                 TextAnchor anchor, bool semi = false)
        {
            Text label = UiKit.Label(name, parent, text, size, color, anchor, semi);
            if (label == null) return null;

            float lum = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = lum < 0.25f ? DarkTextShadowColor : LabelShadowColor;
            shadow.effectDistance = new Vector2(0f, -2f);
            shadow.useGraphicAlpha = true;
            return label;
        }

        /// <summary>
        /// Centred icon from the controls atlas. Pass the piece name without the <c>"i_"</c> prefix.
        /// </summary>
        public static Image Icon(string name, Transform parent, string icon, float size, Color color)
        {
            string key = string.IsNullOrEmpty(icon)
                ? ""
                : (icon.StartsWith("i_", StringComparison.Ordinal) ? icon : "i_" + icon);

            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size > 0f ? new Vector2(size, size) : ControlArt.Size(key);

            var img = go.AddComponent<Image>();
            img.sprite = ControlArt.Get(key);
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Round dark-glass icon button (<c>btn_tiny</c>) with a touch area of at least radius 40.
        /// </summary>
        public static Button RoundButton(string name, Transform parent, Vector2 anchor, Vector2 position,
                                         float radius, string icon, Action onClick)
        {
            float visRadius = Mathf.Max(12f, radius);
            float touchRadius = Mathf.Max(visRadius, MinRoundTouchRadius);

            var rt = UIFactory.Rect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(touchRadius * 2f, touchRadius * 2f);

            var hitImg = rt.gameObject.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            hitImg.raycastTarget = true;
            hitImg.canvasRenderer.cullTransparentMesh = false;

            var visualRt = UIFactory.Rect("Visual", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            visualRt.pivot = new Vector2(0.5f, 0.5f);
            visualRt.sizeDelta = Vector2.zero;

            Image baseImg = ControlArt.Image("Base", visualRt, "btn_tiny", Color.white);
            float baseScale = visRadius / TinyVisibleRadius;
            baseImg.rectTransform.sizeDelta = ControlArt.Size("btn_tiny") * baseScale;

            if (!string.IsNullOrEmpty(icon))
                Icon("Icon", visualRt, icon, visRadius * 1.02f, Color.white);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = hitImg;
            button.transition = Selectable.Transition.None;

            var feedback = rt.gameObject.AddComponent<GlassPressScale>();
            feedback.Bind(visualRt, button, 0.94f);

            button.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click);
                if (onClick != null) onClick();
            });

            return button;
        }

        /// <summary>
        /// Rounded button for cards and dialogs. Pass a <paramref name="fill"/> with alpha 0 for
        /// a plain dark glass button, or an opaque/tinted colour for a filled pill button.
        /// </summary>
        public static Button PlateButton(RectTransform rt, string caption, int size, Color fill,
                                         Color text, Action onClick)
        {
            if (rt == null) return null;

            Image hitImg = rt.GetComponent<Image>();
            if (hitImg == null) hitImg = rt.gameObject.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            hitImg.raycastTarget = true;
            hitImg.canvasRenderer.cullTransparentMesh = false;

            var bodyRt = UIFactory.Rect("Body", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bodyRt.pivot = new Vector2(0.5f, 0.5f);

            if (fill.a <= 0.01f)
            {
                Plate(bodyRt, false);
            }
            else
            {
                var fillRt = UIFactory.Rect("Fill", bodyRt, Vector2.zero, Vector2.one,
                    new Vector2(-SlabSoftEdge, -SlabSoftEdge),
                    new Vector2(SlabSoftEdge, SlabSoftEdge));
                var fillImg = fillRt.gameObject.AddComponent<Image>();
                fillImg.sprite = ControlArt.Get("slab");
                fillImg.type = Image.Type.Sliced;
                fillImg.color = fill;
                fillImg.raycastTarget = false;
            }

            if (!string.IsNullOrEmpty(caption))
            {
                var capHost = UIFactory.Rect("CaptionHost", bodyRt, Vector2.zero, Vector2.one,
                    new Vector2(12f, 4f), new Vector2(-12f, -4f));
                Label("Caption", capHost, caption, size, text, TextAnchor.MiddleCenter, false);
            }

            var button = rt.GetComponent<Button>();
            if (button == null) button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = hitImg;
            button.transition = Selectable.Transition.None;

            var feedback = rt.GetComponent<GlassPressScale>();
            if (feedback == null) feedback = rt.gameObject.AddComponent<GlassPressScale>();
            feedback.Bind(bodyRt, button, 0.95f);

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click);
                if (onClick != null) onClick();
            });

            return button;
        }
    }

    /// <summary>
    /// Lightweight unscaled scale-down press feedback for glass buttons. Disables itself when idle.
    /// </summary>
    internal sealed class GlassPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float ReturnDuration = 0.12f;

        RectTransform _target;
        Button _button;
        float _pressedScale = 0.94f;
        float _scale = 1f;
        float _goal = 1f;

        public void Bind(RectTransform target, Button button, float pressedScale)
        {
            _target = target;
            _button = button;
            _pressedScale = pressedScale;
            _scale = 1f;
            _goal = 1f;
            enabled = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _goal = _pressedScale;
            enabled = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _goal = 1f;
            enabled = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _goal = 1f;
            enabled = true;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float speed = (1f - _pressedScale) / ReturnDuration;
            // Pressing in feels instant; releasing eases back over 0.12 s.
            if (_goal < _scale) speed *= 2.5f;
            _scale = Mathf.MoveTowards(_scale, _goal, speed * dt);

            if (_target != null)
                _target.localScale = new Vector3(_scale, _scale, 1f);

            if (Mathf.Abs(_scale - _goal) <= 0.0005f)
            {
                _scale = _goal;
                if (_target != null)
                    _target.localScale = new Vector3(_scale, _scale, 1f);
                enabled = false;
            }
        }

        void OnDisable()
        {
            _scale = 1f;
            _goal = 1f;
            if (_target != null)
                _target.localScale = Vector3.one;
            enabled = false;
        }
    }
}
