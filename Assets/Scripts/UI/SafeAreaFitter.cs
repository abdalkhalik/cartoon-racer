using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Keeps a full-stretch RectTransform inside the device's safe area, so no HUD element hides
    /// under a notch, rounded corner or navigation bar. Re-applies itself when the safe area
    /// changes (rotation, fold, bar visibility).
    /// </summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        RectTransform _rect;
        Rect _applied = new Rect(0f, 0f, -1f, -1f);

        void Awake()
        {
            _rect = (RectTransform)transform;
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != _applied) Apply();
        }

        void Apply()
        {
            if (_rect == null || Screen.width <= 0 || Screen.height <= 0) return;

            _applied = Screen.safeArea;
            Vector2 min = _applied.position;
            Vector2 max = _applied.position + _applied.size;

#if UNITY_ANDROID && !UNITY_EDITOR
            // MIUI's 3-button navigation bar overlays the right edge in landscape and is never
            // reported in Screen.safeArea. Reserve its width permanently so the HUD can't hide
            // under it when the system decides to show it.
            const float NavReserve = 132f;
            if (max.x >= Screen.width - 2f)
                max.x = Screen.width - NavReserve;
#endif

            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
