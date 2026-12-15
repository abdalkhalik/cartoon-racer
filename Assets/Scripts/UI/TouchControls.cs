using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// A UI button that reports being held down, for driving controls. uGUI's Button only fires
    /// on release, which is useless for steering — this tracks the pointer directly.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held { get; private set; }
        public System.Action OnPressed;

        Image _image;
        Color _idleColor;
        Color _heldColor;

        void Awake()
        {
            _image = GetComponent<Image>();
            if (_image != null)
            {
                _idleColor = _image.color;
                _heldColor = Palette.Lighter(_idleColor, 0.35f);
                _heldColor.a = Mathf.Min(1f, _idleColor.a + 0.25f);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            Held = true;
            if (_image != null) _image.color = _heldColor;
            if (OnPressed != null) OnPressed();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Held = false;
            if (_image != null) _image.color = _idleColor;
        }

        void OnDisable()
        {
            Held = false;
            if (_image != null) _image.color = _idleColor;
        }
    }

    /// <summary>
    /// On-screen driving controls for phones and tablets: steering arrows under the left thumb,
    /// gas/brake/drift under the right, and the HUD's power card doubles as the fire button.
    /// Feeds the same <see cref="CarInput"/> values the keyboard does via PlayerCarController.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Instance { get; private set; }

        /// <summary>Shown automatically on mobile; can be forced on for testing in the editor.</summary>
        public static bool ForceShow = false;

        /// <summary>
        /// Honours "-touchui" before scene objects run Awake(), so GameDirector/UIManager build
        /// the phone layout and touch overlay from the very first frame (e.g. during AutoShot).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyCommandLineSwitch()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            if (args == null) return;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-touchui", System.StringComparison.OrdinalIgnoreCase))
                {
                    ForceShow = true;
                    break;
                }
            }
        }

        public static bool ShouldShow
        {
            get { return Application.isMobilePlatform || ForceShow; }
        }

        HoldButton _left, _right, _gas, _brake, _drift;
        Text _gasCaption, _brakeCaption, _driftCaption;
        Image _brakeIcon, _driftIcon;
        bool _powerQueued;
        RectTransform _root;

        bool _flying;
        bool _tank;

        /// <summary>Tanks trade the drift pedal for the gun trigger.</summary>
        public void SetTankMode(bool tank)
        {
            _tank = tank;
            RefreshPedals();
        }

        /// <summary>Plane levels repurpose the pedals: GAS/BRAKE become UP/DOWN (auto-cruise).</summary>
        public void SetFlightMode(bool flying)
        {
            _flying = flying;
            RefreshPedals();
        }

        /// <summary>
        /// Both modes write the third pedal, so they are resolved together — setting one used to
        /// silently undo the other, which relabelled the plane's SLOW pedal back to DRIFT.
        /// </summary>
        void RefreshPedals()
        {
            if (_gasCaption != null) _gasCaption.text = _flying ? "UP" : "GAS";
            if (_brakeCaption != null) _brakeCaption.text = _flying ? "DOWN" : "BRAKE";
            if (_brakeIcon != null) _brakeIcon.sprite = _flying ? UiIcons.Down() : UiIcons.Brake();

            string third = _tank ? "FIRE" : _flying ? "SLOW" : "DRIFT";
            if (_driftCaption != null) _driftCaption.text = third;
            if (_driftIcon != null)
                _driftIcon.sprite = _tank ? UiIcons.Cannon()
                                  : _flying ? UiIcons.Brake()
                                  : UiIcons.Drift();
        }

        public bool Visible { get { return _root != null && _root.gameObject.activeInHierarchy; } }

        public float Steer
        {
            get
            {
                if (!Visible) return 0f;
                float s = 0f;
                if (_left != null && _left.Held) s -= 1f;
                if (_right != null && _right.Held) s += 1f;
                return s;
            }
        }

        public float Throttle
        {
            get
            {
                if (!Visible) return 0f;
                float t = 0f;
                if (_gas != null && _gas.Held) t += 1f;
                if (_brake != null && _brake.Held) t -= 1f;
                return t;
            }
        }

        public bool Drift { get { return Visible && _drift != null && _drift.Held; } }

        /// <summary>One-shot: true once per queued power tap.</summary>
        public bool ConsumePowerPress()
        {
            if (!_powerQueued) return false;
            _powerQueued = false;
            return true;
        }

        public void QueuePowerPress()
        {
            _powerQueued = true;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetVisible(bool visible)
        {
            if (_root != null) _root.gameObject.SetActive(visible);
        }

        /// <summary>Builds the control overlay inside the given HUD panel.</summary>
        public void BuildUI(RectTransform hudPanel)
        {
            _root = UIFactory.Rect("TouchControls", hudPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Color pad = new Color(1f, 1f, 1f, 0.34f);
            Color go = new Color(0.35f, 0.85f, 0.45f, 0.42f);
            Color stop = new Color(0.95f, 0.35f, 0.30f, 0.42f);
            Color slide = new Color(0.35f, 0.75f, 1f, 0.42f);

            // Left thumb: steering arrows.
            _left = MakeButton("SteerLeft", new Vector2(0f, 0f), new Vector2(150f, 200f), new Vector2(190f, 190f), pad, "<", null);
            _right = MakeButton("SteerRight", new Vector2(0f, 0f), new Vector2(360f, 200f), new Vector2(190f, 190f), pad, ">", null);

            // Right thumb: gas on the outside, brake inboard, drift above the gas.
            _gas = MakeButton("Gas", new Vector2(1f, 0f), new Vector2(-160f, 200f), new Vector2(200f, 200f), go, "GAS", UiIcons.Gas());
            _brake = MakeButton("Brake", new Vector2(1f, 0f), new Vector2(-380f, 180f), new Vector2(170f, 160f), stop, "BRAKE", UiIcons.Brake());
            _drift = MakeButton("Drift", new Vector2(1f, 0f), new Vector2(-160f, 430f), new Vector2(180f, 150f), slide, "DRIFT", UiIcons.Drift());

            _gasCaption = _gas.transform.Find("Caption").GetComponentInChildren<Text>();
            _brakeCaption = _brake.transform.Find("Caption").GetComponentInChildren<Text>();
            _brakeIcon = _brake.transform.Find("Icon").GetComponent<Image>();
            _driftCaption = _drift.transform.Find("Caption").GetComponentInChildren<Text>();
            _driftIcon = _drift.transform.Find("Icon").GetComponent<Image>();

            _root.gameObject.SetActive(ShouldShow);
        }

        HoldButton MakeButton(string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color, string caption, Sprite icon)
        {
            var rt = UIFactory.Rect(name, _root, anchor, anchor, Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            UiSprites.Round(image);

            if (icon != null)
            {
                // Glyph on top, small caption underneath.
                var iconRt = UIFactory.Rect("Icon", rt, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f),
                    Vector2.zero, Vector2.zero);
                iconRt.sizeDelta = new Vector2(size.x * 0.48f, size.y * 0.48f);
                var iconImage = iconRt.gameObject.AddComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                var iconShadow = iconRt.gameObject.AddComponent<UnityEngine.UI.Shadow>();
                iconShadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
                iconShadow.effectDistance = new Vector2(2f, -2f);

                var capRt = UIFactory.Rect("Caption", rt, new Vector2(0f, 0f), new Vector2(1f, 0.34f),
                    Vector2.zero, Vector2.zero);
                var cap = UIFactory.ShadowLabel("Text", capRt, caption, 26, Color.white);
                cap.raycastTarget = false;
            }
            else
            {
                var label = UIFactory.ShadowLabel("Text", rt, caption, caption.Length <= 1 ? 96 : 40, Color.white);
                label.raycastTarget = false;
            }

            return rt.gameObject.AddComponent<HoldButton>();
        }
    }
}
