using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Cuts sprites on demand from the single controls atlas (<c>Resources/UI/Controls/atlas.png</c>
    /// and <c>atlas.txt</c>) so the whole touch layer and glass HUD share one texture.
    /// </summary>
    public static class ControlArt
    {
        public static readonly Color Amber  = new Color32(0xFF, 0xB7, 0x34, 0xFF);
        public static readonly Color Red    = new Color32(0xFF, 0x5A, 0x4F, 0xFF);
        public static readonly Color Blue   = new Color32(0x4C, 0xB8, 0xFF, 0xFF);
        public static readonly Color Green  = new Color32(0x6B, 0xE0, 0x8F, 0xFF);
        public static readonly Color Violet = new Color32(0xB7, 0x9B, 0xFF, 0xFF);
        public static readonly Color Pink   = new Color32(0xFF, 0x8C, 0xC6, 0xFF);
        public static readonly Color Dark   = new Color32(0x0B, 0x10, 0x17, 0xFF);

        const string AtlasResourcePath = "UI/Controls/atlas";
        const float DefaultScale = 1.75f;

        struct Entry
        {
            public float X;
            public float Y;       // Unity bottom-up pixel Y
            public float W;
            public float H;
            public float Border;
        }

        static bool _loaded;
        static Texture2D _texture;
        static float _scale = DefaultScale;
        static int _texW = 2048;
        static int _texH = 2048;

        static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>(96, StringComparer.Ordinal);
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>(96, StringComparer.Ordinal);
        static readonly HashSet<string> LoggedMissing = new HashSet<string>(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _texture = null;
            _scale = DefaultScale;
            _texW = 2048;
            _texH = 2048;
            Entries.Clear();
            Sprites.Clear();
            LoggedMissing.Clear();
        }

        internal static Texture2D AtlasTexture
        {
            get
            {
                EnsureLoaded();
                return _texture;
            }
        }

        internal static float Scale
        {
            get
            {
                EnsureLoaded();
                return _scale;
            }
        }

        internal static bool TryGetPixelRect(string name, out Rect pixelRect, out Vector2 texSize)
        {
            EnsureLoaded();
            Entry e;
            if (!string.IsNullOrEmpty(name) && Entries.TryGetValue(name, out e))
            {
                pixelRect = new Rect(e.X, e.Y, e.W, e.H);
                texSize = new Vector2(_texW, _texH);
                return true;
            }
            pixelRect = default(Rect);
            texSize = new Vector2(_texW, _texH);
            return false;
        }

        internal static bool IsSliced(string name)
        {
            EnsureLoaded();
            Entry e;
            return !string.IsNullOrEmpty(name) && Entries.TryGetValue(name, out e) && e.Border > 0f;
        }

        /// <summary>
        /// Returns the named sprite from the atlas. Never null: falls back to
        /// <see cref="UiSprites.CircleFilled"/> and logs the missing name once.
        /// </summary>
        public static Sprite Get(string name)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(name))
                return Fallback("<empty>");

            Sprite cached;
            if (Sprites.TryGetValue(name, out cached) && cached != null)
                return cached;

            Entry e;
            if (_texture == null || !Entries.TryGetValue(name, out e))
                return Fallback(name);

            // Clamp rect inside the loaded texture in case an import reduced max size.
            float x = Mathf.Clamp(e.X, 0f, Mathf.Max(0f, _texture.width - 1));
            float y = Mathf.Clamp(e.Y, 0f, Mathf.Max(0f, _texture.height - 1));
            float w = Mathf.Clamp(e.W, 1f, _texture.width - x);
            float h = Mathf.Clamp(e.H, 1f, _texture.height - y);
            Vector4 border = e.Border > 0f
                ? new Vector4(e.Border, e.Border, e.Border, e.Border)
                : Vector4.zero;

            // pixelsPerUnit = scale * 100 (175 at 1.75) pairs with CanvasScaler referencePixelsPerUnit 100.
            Sprite sp = Sprite.Create(
                _texture,
                new Rect(x, y, w, h),
                new Vector2(0.5f, 0.5f),
                _scale * 100f,
                0,
                SpriteMeshType.FullRect,
                border);
            sp.name = name;
            Sprites[name] = sp;
            return sp;
        }

        /// <summary>Size of a piece in canvas units, including its soft shadow edge.</summary>
        public static Vector2 Size(string name)
        {
            EnsureLoaded();
            Entry e;
            if (!string.IsNullOrEmpty(name) && Entries.TryGetValue(name, out e))
                return new Vector2(e.W / _scale, e.H / _scale);

            LogMissingOnce(string.IsNullOrEmpty(name) ? "<empty>" : name);
            return new Vector2(64f, 64f);
        }

        /// <summary>
        /// Creates a centred child <see cref="Image"/> at native canvas size with
        /// <c>raycastTarget = false</c>. Nine-slice pieces automatically use <see cref="Image.Type.Sliced"/>.
        /// </summary>
        public static Image Image(string child, Transform parent, string sprite, Color color)
        {
            var go = new GameObject(child, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Size(sprite);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = Get(sprite);
            img.color = color;
            img.raycastTarget = false;
            if (IsSliced(sprite))
                img.type = UnityEngine.UI.Image.Type.Sliced;

            return img;
        }

        static Sprite Fallback(string name)
        {
            LogMissingOnce(name);
            return UiSprites.CircleFilled();
        }

        static void LogMissingOnce(string name)
        {
            if (LoggedMissing.Add(name))
                Debug.LogWarning("[ControlArt] Missing sprite piece: " + name);
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _texture = Resources.Load<Texture2D>(AtlasResourcePath);
            if (_texture != null)
            {
                _texW = _texture.width;
                _texH = _texture.height;
            }

            TextAsset manifest = Resources.Load<TextAsset>(AtlasResourcePath);
            if (manifest == null || string.IsNullOrEmpty(manifest.text))
            {
                if (LoggedMissing.Add(AtlasResourcePath))
                    Debug.LogWarning("[ControlArt] Missing manifest Resources/" + AtlasResourcePath + ".txt");
                return;
            }

            ParseManifest(manifest.text);
        }

        static void ParseManifest(string text)
        {
            Entries.Clear();
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            // First pass picks up scale and declared sheet size before converting top-down y.
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && string.Equals(parts[0], "scale", StringComparison.Ordinal))
                {
                    float s;
                    if (float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out s) && s > 0.01f)
                        _scale = s;
                }
                else if (parts.Length == 3 && string.Equals(parts[0], "size", StringComparison.Ordinal))
                {
                    int w, h;
                    if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out w)
                        && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)
                        && w > 0 && h > 0)
                    {
                        if (_texture == null)
                        {
                            _texW = w;
                            _texH = h;
                        }
                    }
                }
            }

            int sheetH = _texture != null ? _texture.height : _texH;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 6) continue;

                float x, yTop, w, h, border;
                if (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x)) continue;
                if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out yTop)) continue;
                if (!float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out w)) continue;
                if (!float.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out h)) continue;
                if (!float.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out border)) continue;

                Entries[parts[0]] = new Entry
                {
                    X = x,
                    Y = sheetH - yTop - h,
                    W = w,
                    H = h,
                    Border = border
                };
            }
        }
    }
}
