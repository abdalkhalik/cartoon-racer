using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// A UI button that reports being held down, for driving controls. Tracks the pointer directly
    /// and presses its visual face down onto its ink shadow while held.
    /// </summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held { get; private set; }
        public System.Action OnPressed;
        public RectTransform PressFace;
        public Image FaceImage;

        Image _image;
        Color _idleColor;
        Color _heldColor;
        Vector2 _restPos;
        bool _hasFace;

        void Awake()
        {
            CacheVisuals();
        }

        public void CacheVisuals()
        {
            _image = FaceImage != null ? FaceImage : GetComponent<Image>();
            if (_image != null)
            {
                _idleColor = _image.color;
                _heldColor = _idleColor.a > 0.01f
                    ? Palette.Lighter(_idleColor, 0.18f)
                    : _idleColor;
                if (_idleColor.a > 0.01f)
                    _heldColor.a = Mathf.Min(1f, _idleColor.a + 0.14f);
            }
            if (PressFace != null)
            {
                _restPos = PressFace.anchoredPosition;
                _hasFace = true;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            Held = true;
            ApplyVisual(true);
            if (OnPressed != null) OnPressed();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Held = false;
            ApplyVisual(false);
        }

        void OnDisable()
        {
            Held = false;
            ApplyVisual(false);
        }

        void ApplyVisual(bool pressed)
        {
            if (_image != null && _idleColor.a > 0.01f)
                _image.color = pressed ? _heldColor : _idleColor;
            if (_hasFace && PressFace != null)
                PressFace.anchoredPosition = pressed ? _restPos + new Vector2(0f, -5f) : _restPos;
        }
    }

    /// <summary>
    /// On-screen driving controls for phones and tablets at the 1280 x 720 (Expand) canvas scale:
    /// steering arrows under the left thumb (leaving room for the 132-unit speed dial to their right
    /// and keeping the middle third of the lower half completely empty), gas/brake/drift under the
    /// right thumb, and the boost ring around Gas (or Slow in flight).
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Instance { get; private set; }

        /// <summary>Shown automatically on mobile; can be forced on for testing in the editor.</summary>
        public static bool ForceShow = false;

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

        public const float DoubleTapWindow = 0.28f;

        static readonly Color BoostFlameA = new Color(1f, 0.54f, 0.14f, 1f);

        HoldButton _left, _right, _gas, _brake, _drift;
        Text _gasCaption, _brakeCaption, _driftCaption;
        Image _brakeIcon, _driftIcon;
        bool _powerQueued;
        bool _boostQueued;
        bool _loopQueued;
        bool _rollLeftQueued;
        bool _rollRightQueued;
        float _lastGasTap = -10f;
        float _lastDriftTap = -10f;
        float _lastLeftTap = -10f;
        float _lastRightTap = -10f;

        RectTransform _root;
        RectTransform _boostRingRoot;
        Image _boostRingFill;
        RectTransform _boostReadyBadge;
        bool _lastRingShown;
        bool _lastBadgeShown;

        bool _flying;
        bool _tank;

        /// <summary>Tanks trade the drift pedal for the gun trigger.</summary>
        public void SetTankMode(bool tank)
        {
            _tank = tank;
            RefreshPedals();
        }

        /// <summary>Plane levels repurpose the pedals: Gas/Brake become Up/Down (auto-cruise).</summary>
        public void SetFlightMode(bool flying)
        {
            _flying = flying;
            RefreshPedals();
        }

        void RefreshPedals()
        {
            if (_gasCaption != null) _gasCaption.text = _flying ? "Up" : "Gas";
            if (_brakeCaption != null) _brakeCaption.text = _flying ? "Down" : "Brake";
            if (_brakeIcon != null) _brakeIcon.sprite = _flying ? UiIcons.Down() : UiIcons.Brake();

            string third = _tank ? "Fire" : _flying ? "Slow" : "Drift";
            if (_driftCaption != null) _driftCaption.text = third;
            if (_driftIcon != null)
                _driftIcon.sprite = _tank ? UiIcons.Cannon()
                                  : _flying ? UiIcons.Brake()
                                  : UiIcons.Drift();

            ResetDoubleTaps();
            RefreshBoostRingLayout();
        }

        void RefreshBoostRingLayout()
        {
            if (_boostRingRoot == null) return;

            if (_tank)
            {
                _boostRingRoot.gameObject.SetActive(false);
                _lastRingShown = false;
                if (_boostReadyBadge != null)
                {
                    _boostReadyBadge.gameObject.SetActive(false);
                    _lastBadgeShown = false;
                }
                return;
            }

            // On plane levels boost lives on Slow; everywhere else it wraps Gas.
            Vector2 center = _flying ? new Vector2(-114f, 280f) : new Vector2(-114f, 118f);
            float ringSize = _flying ? 168f : 188f;
            float badgeY = _flying ? 358f : 208f;

            _boostRingRoot.anchoredPosition = center;
            _boostRingRoot.sizeDelta = new Vector2(ringSize, ringSize);
            if (_boostReadyBadge != null)
                _boostReadyBadge.anchoredPosition = new Vector2(center.x, badgeY);

            _boostRingRoot.gameObject.SetActive(true);
            _lastRingShown = true;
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

        /// <summary>One-shot: true once per double-tap boost request.</summary>
        public bool ConsumeBoostPress()
        {
            if (!_boostQueued) return false;
            _boostQueued = false;
            return true;
        }

        /// <summary>One-shot: true once per plane UP double-tap loop request.</summary>
        public bool ConsumeLoopPress()
        {
            if (!_loopQueued) return false;
            _loopQueued = false;
            return true;
        }

        /// <summary>One-shot: true once per plane left-arrow double-tap roll request.</summary>
        public bool ConsumeRollLeftPress()
        {
            if (!_rollLeftQueued) return false;
            _rollLeftQueued = false;
            return true;
        }

        /// <summary>One-shot: true once per plane right-arrow double-tap roll request.</summary>
        public bool ConsumeRollRightPress()
        {
            if (!_rollRightQueued) return false;
            _rollRightQueued = false;
            return true;
        }

        public void ResetDoubleTaps()
        {
            _boostQueued = false;
            _loopQueued = false;
            _rollLeftQueued = false;
            _rollRightQueued = false;
            _lastGasTap = -10f;
            _lastDriftTap = -10f;
            _lastLeftTap = -10f;
            _lastRightTap = -10f;
        }

        /// <summary>Updates the radial boost ring around Gas (or Slow on plane levels). Zero allocations.</summary>
        public void SetBoostMeter(float fill01, bool ready, bool boosting)
        {
            if (_boostRingRoot == null) return;

            if (_tank)
            {
                if (_lastRingShown)
                {
                    _boostRingRoot.gameObject.SetActive(false);
                    _lastRingShown = false;
                }
                if (_boostReadyBadge != null && _lastBadgeShown)
                {
                    _boostReadyBadge.gameObject.SetActive(false);
                    _lastBadgeShown = false;
                }
                return;
            }

            if (!_lastRingShown)
            {
                _boostRingRoot.gameObject.SetActive(true);
                _lastRingShown = true;
            }

            float shownFill = boosting ? 1f : Mathf.Clamp01(fill01);
            if (_boostRingFill != null) _boostRingFill.fillAmount = shownFill;

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (boosting ? 11f : 7f));
            if (boosting)
            {
                if (_boostRingFill != null)
                    _boostRingFill.color = Color.Lerp(BoostFlameA, UiKit.Yellow, wave);
                float scale = 1f + 0.035f * wave;
                _boostRingRoot.localScale = new Vector3(scale, scale, 1f);
            }
            else if (ready)
            {
                if (_boostRingFill != null)
                    _boostRingFill.color = Color.Lerp(UiKit.Sky, UiKit.Yellow, 0.45f + 0.55f * wave);
                float scale = 1f + 0.03f * wave;
                _boostRingRoot.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                if (_boostRingFill != null) _boostRingFill.color = UiKit.Sky;
                _boostRingRoot.localScale = Vector3.one;
            }

            bool showBadge = ready;
            if (_boostReadyBadge != null)
            {
                if (showBadge != _lastBadgeShown)
                {
                    _boostReadyBadge.gameObject.SetActive(showBadge);
                    _lastBadgeShown = showBadge;
                }
                if (showBadge)
                {
                    float bScale = Mathf.Lerp(1.00f, 1.10f, wave);
                    _boostReadyBadge.localScale = new Vector3(bScale, bScale, 1f);
                }
            }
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
            if (!visible) ResetDoubleTaps();
        }

        /// <summary>Builds the control overlay inside the given HUD panel (1280 x 720 Expand).</summary>
        public void BuildUI(RectTransform hudPanel)
        {
            _root = UIFactory.Rect("TouchControls", hudPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Color steerFill = new Color(UiKit.White.r, UiKit.White.g, UiKit.White.b, 0.88f);
            Color gasFill = new Color(UiKit.Green.r, UiKit.Green.g, UiKit.Green.b, 0.90f);
            Color brakeFill = new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, 0.90f);
            Color driftFill = new Color(UiKit.Sky.r, UiKit.Sky.g, UiKit.Sky.b, 0.90f);

            // Radial boost ring sits behind the right-hand pedals so it frames Gas (or Slow in flight).
            BuildBoostRing();

            // Left thumb: steering arrows (x: 20..270, leaving room for the 132-unit dial at 286..418).
            Text unusedCap;
            Image unusedIcon;
            _left = MakeButton("SteerLeft", new Vector2(0f, 0f), new Vector2(79f, 79f), new Vector2(118f, 118f),
                steerFill, UiKit.Ink, "<", null, out unusedCap, out unusedIcon);
            _right = MakeButton("SteerRight", new Vector2(0f, 0f), new Vector2(211f, 79f), new Vector2(118f, 118f),
                steerFill, UiKit.Ink, ">", null, out unusedCap, out unusedIcon);

            // Right thumb: Gas outside, Brake inboard, Drift above Gas (all x >= -320 from right).
            _gas = MakeButton("Gas", new Vector2(1f, 0f), new Vector2(-114f, 118f), new Vector2(136f, 136f),
                gasFill, UiKit.Ink, "Gas", UiIcons.Gas(), out _gasCaption, out unusedIcon);
            _brake = MakeButton("Brake", new Vector2(1f, 0f), new Vector2(-264f, 100f), new Vector2(112f, 106f),
                brakeFill, UiKit.White, "Brake", UiIcons.Brake(), out _brakeCaption, out _brakeIcon);
            _drift = MakeButton("Drift", new Vector2(1f, 0f), new Vector2(-114f, 280f), new Vector2(120f, 100f),
                driftFill, UiKit.Ink, "Drift", UiIcons.Drift(), out _driftCaption, out _driftIcon);

            BuildBoostReadyBadge();

            _gas.OnPressed = HandleGasPressed;
            _drift.OnPressed = HandleDriftPressed;
            _left.OnPressed = HandleLeftPressed;
            _right.OnPressed = HandleRightPressed;

            RefreshBoostRingLayout();
            _root.gameObject.SetActive(ShouldShow);
        }

        void BuildBoostRing()
        {
            _boostRingRoot = UIFactory.Rect("BoostRing", _root, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _boostRingRoot.pivot = new Vector2(0.5f, 0.5f);
            _boostRingRoot.anchoredPosition = new Vector2(-114f, 118f);
            _boostRingRoot.sizeDelta = new Vector2(188f, 188f);

            var trackRt = UIFactory.Rect("Track", _boostRingRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var trackImg = trackRt.gameObject.AddComponent<Image>();
            trackImg.sprite = UiSprites.ArcRingThick();
            trackImg.color = UiKit.Ink;
            trackImg.raycastTarget = false;

            var fillRt = UIFactory.Rect("Fill", _boostRingRoot, Vector2.zero, Vector2.one,
                new Vector2(3f, 3f), new Vector2(-3f, -3f));
            _boostRingFill = fillRt.gameObject.AddComponent<Image>();
            _boostRingFill.sprite = UiSprites.ArcRingThick();
            _boostRingFill.color = UiKit.Sky;
            _boostRingFill.type = Image.Type.Filled;
            _boostRingFill.fillMethod = Image.FillMethod.Radial360;
            _boostRingFill.fillOrigin = (int)Image.Origin360.Top;
            _boostRingFill.fillClockwise = true;
            _boostRingFill.fillAmount = 0f;
            _boostRingFill.raycastTarget = false;
        }

        void BuildBoostReadyBadge()
        {
            _boostReadyBadge = UIFactory.Rect("BoostReadyBadge", _root, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _boostReadyBadge.pivot = new Vector2(0.5f, 0.5f);
            _boostReadyBadge.anchoredPosition = new Vector2(-114f, 208f);
            _boostReadyBadge.sizeDelta = new Vector2(58f, 30f);

            UiKit.Plate(_boostReadyBadge, UiKit.Yellow, 14f, true);
            UiKit.Label("Text", _boostReadyBadge, "x2", 18, UiKit.Ink, TextAnchor.MiddleCenter);

            _boostReadyBadge.gameObject.SetActive(false);
            _lastBadgeShown = false;
        }

        void HandleGasPressed()
        {
            float now = Time.unscaledTime;
            if (now - _lastGasTap <= DoubleTapWindow)
            {
                _lastGasTap = -10f;
                if (_flying) _loopQueued = true;
                else if (!_tank) _boostQueued = true;
            }
            else
            {
                _lastGasTap = now;
            }
        }

        void HandleDriftPressed()
        {
            if (!_flying) return;
            float now = Time.unscaledTime;
            if (now - _lastDriftTap <= DoubleTapWindow)
            {
                _lastDriftTap = -10f;
                _boostQueued = true;
            }
            else
            {
                _lastDriftTap = now;
            }
        }

        void HandleLeftPressed()
        {
            if (!_flying) return;
            float now = Time.unscaledTime;
            if (now - _lastLeftTap <= DoubleTapWindow)
            {
                _lastLeftTap = -10f;
                _rollLeftQueued = true;
            }
            else
            {
                _lastLeftTap = now;
            }
        }

        void HandleRightPressed()
        {
            if (!_flying) return;
            float now = Time.unscaledTime;
            if (now - _lastRightTap <= DoubleTapWindow)
            {
                _lastRightTap = -10f;
                _rollRightQueued = true;
            }
            else
            {
                _lastRightTap = now;
            }
        }

        HoldButton MakeButton(string name, Vector2 anchor, Vector2 pos, Vector2 size,
                              Color fillColor, Color fgColor, string caption, Sprite icon,
                              out Text captionLabel, out Image iconImage)
        {
            var rt = UIFactory.Rect(name, _root, anchor, anchor, Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            // Transparent root hit area so pressing the face down never shifts the hit target.
            var hitImg = rt.gameObject.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            hitImg.raycastTarget = true;

            // Hard 6-unit ink shadow below.
            var shadowRt = UIFactory.Rect("Shadow", rt, Vector2.zero, Vector2.one,
                new Vector2(0f, -6f), new Vector2(0f, -6f));
            var shadowImg = shadowRt.gameObject.AddComponent<Image>();
            shadowImg.sprite = UiSprites.HudPlateFill();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = UiKit.Ink;
            shadowImg.raycastTarget = false;

            // Movable button face with flat fill and crisp 4-unit ink outline.
            var faceRt = UIFactory.Rect("Face", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillImg = faceRt.gameObject.AddComponent<Image>();
            fillImg.sprite = UiSprites.HudPlateFill();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            var rimRt = UIFactory.Rect("Rim", faceRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var rimImg = rimRt.gameObject.AddComponent<Image>();
            rimImg.sprite = UiSprites.HudPlateRim();
            rimImg.type = Image.Type.Sliced;
            rimImg.color = UiKit.Ink;
            rimImg.raycastTarget = false;

            if (icon != null)
            {
                var iconRt = UIFactory.Rect("Icon", faceRt, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f),
                    Vector2.zero, Vector2.zero);
                float iconDim = Mathf.Min(size.x, size.y) * 0.44f;
                iconRt.sizeDelta = new Vector2(iconDim, iconDim);
                iconImage = iconRt.gameObject.AddComponent<Image>();
                iconImage.sprite = icon;
                iconImage.color = fgColor;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;

                var capRt = UIFactory.Rect("Caption", faceRt, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.36f),
                    Vector2.zero, Vector2.zero);
                captionLabel = UiKit.Label("Text", capRt, caption, 20, fgColor, TextAnchor.MiddleCenter);
            }
            else
            {
                iconImage = null;
                captionLabel = UiKit.Label("Text", faceRt, caption, caption.Length <= 1 ? 62 : 28,
                    fgColor, TextAnchor.MiddleCenter);
            }

            var hold = rt.gameObject.AddComponent<HoldButton>();
            hold.PressFace = faceRt;
            hold.FaceImage = fillImg;
            hold.CacheVisuals();
            return hold;
        }
    }
}
