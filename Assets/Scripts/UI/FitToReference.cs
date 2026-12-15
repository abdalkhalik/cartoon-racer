using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Keeps a fixed-size layout (laid out for the 1920x1080 desktop canvas) inside its parent by
    /// scaling it down uniformly when the parent is smaller, as on phones where the canvas uses a
    /// larger UI scale. Never scales up.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class FitToReference : MonoBehaviour
    {
        public Vector2 Size = new Vector2(1920f, 1080f);

        RectTransform _rt;
        Vector2 _lastParentSize = new Vector2(-1f, -1f);

        void Awake() { _rt = (RectTransform)transform; }

        void LateUpdate()
        {
            var parent = _rt.parent as RectTransform;
            if (parent == null) return;
            Vector2 p = parent.rect.size;
            if (p == _lastParentSize) return;
            _lastParentSize = p;
            float s = Mathf.Min(1f, p.x / Size.x, p.y / Size.y);
            _rt.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>Creates a centred child of the given size that fits itself into the parent.</summary>
        public static RectTransform Create(string name, Transform parent, Vector2 size)
        {
            var rt = UIFactory.Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                -size * 0.5f, size * 0.5f);
            rt.gameObject.AddComponent<FitToReference>().Size = size;
            return rt;
        }
    }
}
