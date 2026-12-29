using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Owns the entire on-screen controls layer on its own nested <see cref="Canvas"/> and
    /// <see cref="GraphicRaycaster"/> so thumb motion does not rebuild the rest of the HUD.
    /// Builds every control once and shows the set needed for the active vehicle and scheme.
    /// </summary>
    public class ControlPanel : MonoBehaviour
    {
        // Standard places in right-handed canvas units from bottom-right (buttons) or bottom-left (stick).
        static readonly Vector2 StdMainPos      = new Vector2(-130f, 130f);
        static readonly Vector2 StdBrakePos     = new Vector2(-294f, 139f);
        static readonly Vector2 StdItemPos      = new Vector2(-244f, 248f);
        static readonly Vector2 StdBoostPos     = new Vector2(-130f, 298f);

        static readonly Vector2 StdGasPos       = new Vector2(-130f, 130f);
        static readonly Vector2 StdManBrakePos  = new Vector2(-295f, 147f);
        static readonly Vector2 StdManDriftPos  = new Vector2(-253f, 241f);
        static readonly Vector2 StdManItemPos   = new Vector2(-165f, 292f);
        static readonly Vector2 StdManBoostPos  = new Vector2(-62f, 282f);

        static readonly Vector2 StdFirePadPos   = new Vector2(-130f, 130f);
        static readonly Vector2 StdTankItemPos  = new Vector2(-303f, 214f);

        // The vehicle's own button (Horn, Scoops, Spin) stands outside Item and Brake. The other places are for
        // players who have moved a button of their own there.
        static readonly Vector2[] TrickPlaces =
        {
            new Vector2(-360f, 243f), new Vector2(-404f, 128f), new Vector2(-330f, 345f), new Vector2(-470f, 243f), new Vector2(-404f, 46f)
        };
        const float TrickRadius = 40f;
        const float TrickSpace = 4f;

        static readonly Vector2 StdStickCar     = new Vector2(216f, 154f);
        static readonly Vector2 StdStickCross   = new Vector2(216f, 164f);
        static readonly Vector2 StdStickRound   = new Vector2(186f, 168f);

        // Arrow button group centres and fixed per-button offsets so Left always stays left of Right.
        static readonly Vector2 StdArrows2Center = new Vector2(187f, 126f);
        static readonly Vector2 StdArrows4Center = new Vector2(190f, 168f);
        static readonly Vector2 Arrow2LeftOff    = new Vector2(-75f, 0f);
        static readonly Vector2 Arrow2RightOff   = new Vector2(75f, 0f);
        static readonly Vector2 Arrow4LeftOff    = new Vector2(-98f, 0f);
        static readonly Vector2 Arrow4RightOff   = new Vector2(98f, 0f);
        static readonly Vector2 Arrow4UpOff      = new Vector2(0f, 88f);
        static readonly Vector2 Arrow4DownOff    = new Vector2(0f, -88f);

        static readonly Vector2 NextItemRelOffset = new Vector2(-50f, 44f);
        const float HudItemNativeRadius = 49f;

        // Upper edge of the button group at size 1, and the room the minimap with its two lines takes.
        const float ButtonsTop = 353f;
        const float TopCornerReserve = 296f;
        const float MinCappedScale = 0.65f;

        struct PointerRoute
        {
            public bool Active;
            public int PointerId;
            public ControlButton Current;
        }

        readonly PointerRoute[] _routes = new PointerRoute[8];

        RectTransform _root;
        RectTransform _parent;
        RectTransform _safeArea;
        Canvas _layerCanvas;
        Canvas _rootCanvas;

        ControlStick _stick;
        ControlButton _mainBtn;       // Drift / Slide / Stunt (AutoGas or Plane)
        ControlButton _gasBtn;        // Gas (manual gas)
        ControlButton _driftSideBtn;  // Drift / Slide (manual gas)
        ControlButton _brakeBtn;      // Brake / Slow
        ControlButton _boostBtn;      // Boost with meter ring
        ControlButton _firePad;       // Tank Fire aiming pad
        ControlButton _trickBtn;      // The vehicle's own button, only for vehicles that have one; no sliding onto it by accident
        ControlButton _itemBtn;       // Item: touch area only while racing (the HUD draws the slot), full button in the editor

        ControlButton _arrowLeft;
        ControlButton _arrowRight;
        ControlButton _arrowUp;
        ControlButton _arrowDown;

        ControlButton[] _allButtons;
        ControlButton[] _slideButtons;

        VehicleType _vehicle = VehicleType.Car;
        string _trick;
        bool _editing;
        bool _leftHanded;
        float _scale = 1f;

        // Cached layout state for item placement & editor drag inverse math
        Vector2 _itemPosInSafe;
        float _itemRadius = 49f;
        Vector2 _arrowGroupPosInSafe;
        Vector2 _arrowGroupStdCenter;
        bool _arrowsFourWay;

        // Screen/safe-area change detection (zero allocations in LateUpdate)
        Vector2 _lastParentSize = new Vector2(-1f, -1f);
        Rect _lastSafeArea;
        int _lastScreenW = -1;
        int _lastScreenH = -1;
        float _lastDpi = -1f;
        float _lastCanvasScale = -1f;

        internal event Action OnLayoutChanged;
        internal event Action OnBoostPressed;
        internal event Action OnItemPressed;
        internal event Action OnStuntPressed;
        internal event Action OnTrickPressed;

        internal Vector2 StickValue { get { return _stick != null ? _stick.Value : Vector2.zero; } }
        internal bool GasHeld { get { return _gasBtn != null && _gasBtn.gameObject.activeSelf && _gasBtn.Held; } }
        internal bool BrakeHeld { get { return _brakeBtn != null && _brakeBtn.gameObject.activeSelf && _brakeBtn.Held; } }
        internal bool DriftHeld
        {
            get
            {
                if (_mainBtn != null && _mainBtn.gameObject.activeSelf && _mainBtn.Held) return true;
                if (_driftSideBtn != null && _driftSideBtn.gameObject.activeSelf && _driftSideBtn.Held) return true;
                return false;
            }
        }

        internal Vector2 ArrowValue
        {
            get
            {
                float x = 0f;
                float y = 0f;
                if (_arrowLeft != null && _arrowLeft.gameObject.activeSelf && _arrowLeft.Held) x -= 1f;
                if (_arrowRight != null && _arrowRight.gameObject.activeSelf && _arrowRight.Held) x += 1f;
                if (_arrowUp != null && _arrowUp.gameObject.activeSelf && _arrowUp.Held) y += 1f;
                if (_arrowDown != null && _arrowDown.gameObject.activeSelf && _arrowDown.Held) y -= 1f;
                return new Vector2(x, y);
            }
        }

        /// <summary>
        /// Creates a full-screen controls layer under <paramref name="parent"/> with its own
        /// nested <see cref="Canvas"/> (<c>overrideSorting = false</c>) and <see cref="GraphicRaycaster"/>.
        /// </summary>
        public static ControlPanel Create(RectTransform parent, string name, bool editing)
        {
            var rt = UIFactory.Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var canvas = rt.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = false;
            rt.gameObject.AddComponent<GraphicRaycaster>();

            var panel = rt.gameObject.AddComponent<ControlPanel>();
            panel.Initialize(rt, parent, canvas, editing);
            return panel;
        }

        void Initialize(RectTransform root, RectTransform parent, Canvas layerCanvas, bool editing)
        {
            _root = root;
            _parent = parent;
            _layerCanvas = layerCanvas;
            _editing = editing;
            _rootCanvas = root != null && root.parent != null
                ? root.parent.GetComponentInParent<Canvas>()
                : null;
            if (_rootCanvas != null) _rootCanvas = _rootCanvas.rootCanvas;

            _safeArea = UIFactory.Rect("SafeArea", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            BuildPieces();
            ApplySafeArea();
            RefreshLayout();
        }

        void BuildPieces()
        {
            // Stick (its touch zone is inserted first inside _safeArea so buttons always layer above it).
            _stick = ControlStick.Create(_safeArea, _editing);

            // Right-side action buttons.
            _mainBtn = ControlButton.Create(this, _safeArea, "MainBtn", 78f, ControlArt.Blue, "drift", "Drift", _editing);
            _gasBtn = ControlButton.Create(this, _safeArea, "GasBtn", 78f, ControlArt.Green, "gas", "Gas", _editing);
            _driftSideBtn = ControlButton.Create(this, _safeArea, "DriftBtn", 48f, ControlArt.Blue, "drift", "Drift", _editing);
            _brakeBtn = ControlButton.Create(this, _safeArea, "BrakeBtn", 49f, ControlArt.Red, "brake", "Brake", _editing);
            _boostBtn = ControlButton.Create(this, _safeArea, "BoostBtn", 47f, ControlArt.Amber, "flame", "Boost", _editing, isBoost: true);
            _firePad = ControlButton.Create(this, _safeArea, "FirePad", 70f, ControlArt.Red, "fire", "Fire", _editing, isFirePad: true);

            _trickBtn = ControlButton.Create(this, _safeArea, "TrickBtn", TrickRadius, ControlArt.Pink, "horn", "Horn", _editing, isBoost: true);
            _trickBtn.SetRecharge(1f);

            // Directional buttons for the Buttons scheme.
            _arrowLeft = ControlButton.Create(this, _safeArea, "ArrowLeft", 66f, ControlArt.Amber, "left", "", _editing);
            _arrowRight = ControlButton.Create(this, _safeArea, "ArrowRight", 66f, ControlArt.Amber, "right", "", _editing);
            _arrowUp = ControlButton.Create(this, _safeArea, "ArrowUp", 54f, ControlArt.Amber, "up", "", _editing);
            _arrowDown = ControlButton.Create(this, _safeArea, "ArrowDown", 54f, ControlArt.Amber, "down", "", _editing);

            _itemBtn = ControlButton.Create(this, _safeArea, "ItemBtn", 49f, ControlArt.Violet, "box", "Item",
                _editing, touchOnly: !_editing);

            if (_editing)
            {
                AttachEditHandles();
            }
            else
            {
                _boostBtn.OnPressed = HandleBoostButtonPressed;
                _mainBtn.OnPressed = HandleMainButtonPressed;
                _itemBtn.OnPressed = HandleItemButtonPressed;
                _trickBtn.OnPressed = HandleTrickButtonPressed;
            }

            _allButtons = new[]
            {
                _mainBtn, _gasBtn, _driftSideBtn, _brakeBtn, _boostBtn, _firePad,
                _itemBtn, _trickBtn, _arrowLeft, _arrowRight, _arrowUp, _arrowDown
            };

            // Sliding handover applies to every button except the Tank Fire pad and the vehicle's own button.
            _slideButtons = new[]
            {
                _mainBtn, _gasBtn, _driftSideBtn, _brakeBtn, _boostBtn, _itemBtn,
                _arrowLeft, _arrowRight, _arrowUp, _arrowDown
            };
        }

        void AttachEditHandles()
        {
            AddEditHandle(_stick.StickRect, "Stick", true, false);
            AddEditHandle(_mainBtn.Rect, "Main", false, false);
            AddEditHandle(_firePad.Rect, "Main", false, false);
            AddEditHandle(_gasBtn.Rect, "Gas", false, false);
            AddEditHandle(_driftSideBtn.Rect, "Drift", false, false);
            AddEditHandle(_brakeBtn.Rect, "Brake", false, false);
            AddEditHandle(_boostBtn.Rect, "Boost", false, false);
            AddEditHandle(_itemBtn.Rect, "Item", false, false);

            AddEditHandle(_arrowLeft.Rect, "Stick", true, true);
            AddEditHandle(_arrowRight.Rect, "Stick", true, true);
            AddEditHandle(_arrowUp.Rect, "Stick", true, true);
            AddEditHandle(_arrowDown.Rect, "Stick", true, true);
        }

        void AddEditHandle(RectTransform target, string id, bool isLeftSide, bool isArrowGroup)
        {
            if (target == null) return;
            var handle = target.gameObject.AddComponent<EditPieceDrag>();
            handle.Bind(this, target, id, isLeftSide, isArrowGroup);
        }

        void HandleBoostButtonPressed()
        {
            if (OnBoostPressed != null) OnBoostPressed();
        }

        void HandleItemButtonPressed()
        {
            if (OnItemPressed != null) OnItemPressed();
        }

        void HandleTrickButtonPressed()
        {
            if (OnTrickPressed != null) OnTrickPressed();
        }

        void HandleMainButtonPressed()
        {
            if (_vehicle == VehicleType.Plane && OnStuntPressed != null)
                OnStuntPressed();
        }

        void OnEnable()
        {
            ControlSettings.Changed += HandleSettingsChanged;
            ApplySafeArea();
            RefreshLayout();
        }

        void OnDisable()
        {
            ControlSettings.Changed -= HandleSettingsChanged;
            ReleaseAll();
        }

        void OnDestroy()
        {
            ControlSettings.Changed -= HandleSettingsChanged;
        }

        void HandleSettingsChanged()
        {
            RefreshLayout();
        }

        public void SetVehicle(VehicleType vehicle)
        {
            _vehicle = vehicle;
            if (_stick != null) _stick.SetVehicle(vehicle);
            RefreshLayout();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_stick != null && _stick.gameObject.activeSelf)
                _stick.Step(dt);

            if (_allButtons != null)
            {
                for (int i = 0; i < _allButtons.Length; i++)
                {
                    ControlButton btn = _allButtons[i];
                    if (btn != null && btn.gameObject.activeSelf)
                        btn.Step(dt);
                }
            }
        }

        void LateUpdate()
        {
            if (_rootCanvas == null && _root != null && _root.parent != null)
            {
                Canvas c = _root.parent.GetComponentInParent<Canvas>();
                if (c != null) _rootCanvas = c.rootCanvas;
            }

            Vector2 parentSize = _parent != null ? _parent.rect.size : Vector2.zero;
            Rect safe = Screen.safeArea;
            int sw = Screen.width;
            int sh = Screen.height;
            float dpi = Screen.dpi;
            float canvasScale = _rootCanvas != null ? _rootCanvas.scaleFactor : 1f;

            if (parentSize != _lastParentSize
                || safe != _lastSafeArea
                || sw != _lastScreenW
                || sh != _lastScreenH
                || Mathf.Abs(dpi - _lastDpi) > 0.5f
                || Mathf.Abs(canvasScale - _lastCanvasScale) > 0.002f)
            {
                _lastParentSize = parentSize;
                _lastSafeArea = safe;
                _lastScreenW = sw;
                _lastScreenH = sh;
                _lastDpi = dpi;
                _lastCanvasScale = canvasScale;

                ApplySafeArea();
                RefreshLayout();
            }
        }

        void ApplySafeArea()
        {
            if (_safeArea == null) return;
            int sw = Screen.width;
            int sh = Screen.height;
            Rect safe = Screen.safeArea;

            // The whole HUD already sits inside a SafeAreaFitter. Taking the camera hole off a second
            // time here would push every button towards the middle of the screen.
            bool alreadyFitted = GetComponentInParent<SafeAreaFitter>(true) != null;

            if (!alreadyFitted && sw > 0 && sh > 0 && safe.width > 1f && safe.height > 1f)
            {
                _safeArea.anchorMin = new Vector2(Mathf.Clamp01(safe.xMin / sw), Mathf.Clamp01(safe.yMin / sh));
                _safeArea.anchorMax = new Vector2(Mathf.Clamp01(safe.xMax / sw), Mathf.Clamp01(safe.yMax / sh));
            }
            else
            {
                _safeArea.anchorMin = Vector2.zero;
                _safeArea.anchorMax = Vector2.one;
            }
            _safeArea.offsetMin = Vector2.zero;
            _safeArea.offsetMax = Vector2.zero;
        }

        float ComputeScale()
        {
            float dpi = Screen.dpi;
            float dpiFactor = 1f;
            if (dpi >= 90f && dpi <= 700f)
            {
                float canvasScale = _rootCanvas != null && _rootCanvas.scaleFactor > 0.01f
                    ? _rootCanvas.scaleFactor
                    : 1f;
                float mmPerUnit = (25.4f / dpi) * canvasScale;
                if (mmPerUnit > 0.0001f)
                    dpiFactor = Mathf.Clamp(0.095f / mmPerUnit, 0.66f, 1.12f);
            }
            float scale = ControlSettings.ButtonScale * dpiFactor;

            // The largest size on a low screen must not reach the minimap in the upper corner.
            float height = _safeArea != null ? _safeArea.rect.height : 0f;
            if (height > 320f)
                scale = Mathf.Min(scale, Mathf.Max(MinCappedScale, (height - TopCornerReserve) / ButtonsTop));
            return scale;
        }

        internal void RefreshLayout()
        {
            if (_safeArea == null) return;

            _leftHanded = ControlSettings.LeftHanded;
            _scale = ComputeScale();

            bool isPlane = _vehicle == VehicleType.Plane;
            bool isTank = _vehicle == VehicleType.Tank;
            bool isBike = _vehicle == VehicleType.Bike;
            bool isBoat = _vehicle == VehicleType.Boat || _vehicle == VehicleType.Speedboat;
            bool manualGas = !isPlane && !isTank && !ControlSettings.AutoGas;

            ControlScheme scheme = ControlSettings.Scheme;
            bool useTilt = scheme == ControlScheme.Tilt && TiltSteer.Available && !isPlane && !isTank;
            bool useButtons = scheme == ControlScheme.Buttons;
            bool useStick = !useTilt && !useButtons;

            // ---- Left side: Stick or Arrow Buttons -----------------------------------------
            if (_stick != null)
            {
                _stick.SetVehicle(_vehicle);
                _stick.SetShown(useStick);
                if (useStick)
                {
                    Vector2 stdStick = GetStandardStickPos(_vehicle);
                    Vector2 stickPos = ComputeClampedPos("Stick", stdStick, true, _stick.VisualHalfSize);
                    _stick.ApplyLayout(_leftHanded, stickPos, _scale);
                }
            }

            _arrowsFourWay = isPlane || isTank;
            SetButtonActive(_arrowLeft, useButtons);
            SetButtonActive(_arrowRight, useButtons);
            SetButtonActive(_arrowUp, useButtons && _arrowsFourWay);
            SetButtonActive(_arrowDown, useButtons && _arrowsFourWay);

            if (useButtons)
            {
                float arrowR = _arrowsFourWay ? 54f : 66f;
                _arrowLeft.Configure(arrowR, ControlArt.Amber, "left", "");
                _arrowRight.Configure(arrowR, ControlArt.Amber, "right", "");
                if (_arrowsFourWay)
                {
                    _arrowUp.Configure(arrowR, ControlArt.Amber, "up", "");
                    _arrowDown.Configure(arrowR, ControlArt.Amber, "down", "");
                }

                _arrowGroupStdCenter = _arrowsFourWay ? StdArrows4Center : StdArrows2Center;
                Vector2 groupHalf = _arrowsFourWay
                    ? new Vector2(98f + arrowR, 88f + arrowR)
                    : new Vector2(75f + arrowR, arrowR);
                _arrowGroupPosInSafe = ComputeClampedPos("Stick", _arrowGroupStdCenter, true, groupHalf);
                ApplyArrowPositions(_arrowGroupPosInSafe);
            }

            // ---- Right side: Action Buttons ------------------------------------------------
            bool showFire = isTank;
            bool showMain = !isTank && !manualGas;
            bool showGas = manualGas;
            bool showDriftSide = manualGas;
            bool showBrake = !isTank;
            bool showBoost = !isTank;

            SetButtonActive(_firePad, showFire);
            SetButtonActive(_mainBtn, showMain);
            SetButtonActive(_gasBtn, showGas);
            SetButtonActive(_driftSideBtn, showDriftSide);
            SetButtonActive(_brakeBtn, showBrake);
            SetButtonActive(_boostBtn, showBoost);

            if (showFire)
            {
                PlaceButton(_firePad, "Main", StdFirePadPos, false);
            }

            if (showMain)
            {
                if (isPlane)
                    _mainBtn.Configure(78f, ControlArt.Green, "loop", "Stunt");
                else if (isBike)
                    _mainBtn.Configure(78f, ControlArt.Blue, "slide", "Slide");
                else if (isBoat)
                    _mainBtn.Configure(78f, ControlArt.Blue, "carve", "Drift");
                else
                    _mainBtn.Configure(78f, ControlArt.Blue, "drift", "Drift");

                PlaceButton(_mainBtn, "Main", StdMainPos, false);
            }

            if (showGas)
            {
                _gasBtn.Configure(78f, ControlArt.Green, "gas", "Gas");
                PlaceButton(_gasBtn, "Gas", StdGasPos, false);
            }

            if (showDriftSide)
            {
                if (isBike)
                    _driftSideBtn.Configure(48f, ControlArt.Blue, "slide", "Slide");
                else if (isBoat)
                    _driftSideBtn.Configure(48f, ControlArt.Blue, "carve", "Drift");
                else
                    _driftSideBtn.Configure(48f, ControlArt.Blue, "drift", "Drift");

                PlaceButton(_driftSideBtn, "Drift", StdManDriftPos, false);
            }

            if (showBrake)
            {
                float brakeR = manualGas ? 48f : 49f;
                if (isPlane)
                    _brakeBtn.Configure(brakeR, ControlArt.Red, "slow", "Slow");
                else
                    _brakeBtn.Configure(brakeR, ControlArt.Red, "brake", "Brake");

                PlaceButton(_brakeBtn, "Brake", manualGas ? StdManBrakePos : StdBrakePos, false);
            }

            if (showBoost)
            {
                float boostR = manualGas ? 44f : 47f;
                _boostBtn.Configure(boostR, ControlArt.Amber, "flame", "Boost");
                PlaceButton(_boostBtn, "Boost", manualGas ? StdManBoostPos : StdBoostPos, false);
            }

            // Item place: the touch area here and the slot the HUD draws share it.
            _itemRadius = manualGas ? 48f : 49f;
            Vector2 stdItem = isTank ? StdTankItemPos : (manualGas ? StdManItemPos : StdItemPos);
            _itemPosInSafe = ComputeClampedPos("Item", stdItem, false, new Vector2(_itemRadius, _itemRadius));

            if (_itemBtn != null)
            {
                _itemBtn.Configure(_itemRadius, ControlArt.Violet, "box", "Item");
                SetButtonTransform(_itemBtn, _itemPosInSafe, false);
            }

            // Last, because it goes where the others leave room.
            SetButtonActive(_trickBtn, _trick != null && !_editing);
            if (_trick != null && !_editing)
            {
                _trickBtn.Configure(TrickRadius, ControlArt.Pink, _trick.ToLowerInvariant(), _trick);
                SetButtonTransform(_trickBtn, FreeTrickPlace(), false);
            }

            if (OnLayoutChanged != null)
                OnLayoutChanged();
        }

        Vector2 FreeTrickPlace()
        {
            float r = _trickBtn.OuterRadius;
            for (int i = 0; i < TrickPlaces.Length; i++)
            {
                Vector2 pos = ComputeClampedPos("Trick", TrickPlaces[i], false, new Vector2(r, r));
                if (Clear(pos, r, _mainBtn) && Clear(pos, r, _gasBtn) && Clear(pos, r, _driftSideBtn)
                    && Clear(pos, r, _brakeBtn) && Clear(pos, r, _boostBtn) && Clear(pos, r, _itemBtn))
                    return pos;
            }
            return ComputeClampedPos("Trick", TrickPlaces[0], false, new Vector2(r, r));
        }

        /// <summary>True when a round button at this place does not touch another one on the same side of the screen.</summary>
        bool Clear(Vector2 pos, float radius, ControlButton other)
        {
            if (other == null || !other.gameObject.activeSelf) return true;
            float apart = (radius + other.OuterRadius + TrickSpace) * _scale;
            return (other.Rect.anchoredPosition - pos).sqrMagnitude >= apart * apart;
        }

        static void SetButtonActive(ControlButton btn, bool active)
        {
            if (btn == null) return;
            if (btn.gameObject.activeSelf != active)
            {
                if (!active) btn.ReleaseImmediate();
                btn.gameObject.SetActive(active);
            }
        }

        void PlaceButton(ControlButton btn, string offsetId, Vector2 stdPos, bool isLeftSide)
        {
            if (btn == null) return;
            float r = btn.OuterRadius;
            Vector2 pos = ComputeClampedPos(offsetId, stdPos, isLeftSide, new Vector2(r, r));
            SetButtonTransform(btn, pos, isLeftSide);
        }

        void SetButtonTransform(ControlButton btn, Vector2 pos, bool isLeftSide)
        {
            if (btn == null) return;
            Vector2 anchor = GetSideAnchor(isLeftSide);
            RectTransform rt = btn.Rect;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.localScale = new Vector3(_scale, _scale, 1f);
        }

        void ApplyArrowPositions(Vector2 groupCenter)
        {
            if (_arrowsFourWay)
            {
                SetButtonTransform(_arrowLeft, groupCenter + Arrow4LeftOff * _scale, true);
                SetButtonTransform(_arrowRight, groupCenter + Arrow4RightOff * _scale, true);
                SetButtonTransform(_arrowUp, groupCenter + Arrow4UpOff * _scale, true);
                SetButtonTransform(_arrowDown, groupCenter + Arrow4DownOff * _scale, true);
            }
            else
            {
                SetButtonTransform(_arrowLeft, groupCenter + Arrow2LeftOff * _scale, true);
                SetButtonTransform(_arrowRight, groupCenter + Arrow2RightOff * _scale, true);
            }
        }

        Vector2 GetSideAnchor(bool isLeftSide)
        {
            bool atRight = _leftHanded ? isLeftSide : !isLeftSide;
            return atRight ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
        }

        Vector2 GetStandardPos(string id)
        {
            bool isPlane = _vehicle == VehicleType.Plane;
            bool isTank = _vehicle == VehicleType.Tank;
            bool manualGas = !isPlane && !isTank && !ControlSettings.AutoGas;

            if (string.Equals(id, "Stick", StringComparison.Ordinal))
            {
                if (ControlSettings.Scheme == ControlScheme.Buttons)
                    return _arrowsFourWay ? StdArrows4Center : StdArrows2Center;
                return GetStandardStickPos(_vehicle);
            }
            if (string.Equals(id, "Main", StringComparison.Ordinal))
                return isTank ? StdFirePadPos : StdMainPos;
            if (string.Equals(id, "Gas", StringComparison.Ordinal))
                return StdGasPos;
            if (string.Equals(id, "Drift", StringComparison.Ordinal))
                return StdManDriftPos;
            if (string.Equals(id, "Brake", StringComparison.Ordinal))
                return manualGas ? StdManBrakePos : StdBrakePos;
            if (string.Equals(id, "Boost", StringComparison.Ordinal))
                return manualGas ? StdManBoostPos : StdBoostPos;
            if (string.Equals(id, "Item", StringComparison.Ordinal))
                return isTank ? StdTankItemPos : (manualGas ? StdManItemPos : StdItemPos);

            return Vector2.zero;
        }

        static Vector2 GetStandardStickPos(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Bike:
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    return StdStickCross;
                case VehicleType.Plane:
                case VehicleType.Tank:
                    return StdStickRound;
                default:
                    return StdStickCar;
            }
        }

        Vector2 ComputeClampedPos(string offsetId, Vector2 stdPos, bool isLeftSide, Vector2 halfSizeUnscaled)
        {
            Vector2 pos1 = stdPos + ControlSettings.GetOffset(offsetId);
            if (_leftHanded) pos1.x = -pos1.x;
            Vector2 scaled = pos1 * _scale;
            return ClampAnchoredToSafeArea(scaled, isLeftSide, halfSizeUnscaled * _scale);
        }

        Vector2 ClampAnchoredToSafeArea(Vector2 anchoredPos, bool isLeftSide, Vector2 halfSizeScaled)
        {
            if (_safeArea == null) return anchoredPos;
            Rect r = _safeArea.rect;
            if (r.width <= 1f || r.height <= 1f) return anchoredPos;

            bool atRight = _leftHanded ? isLeftSide : !isLeftSide;
            float originX = atRight ? r.xMax : r.xMin;
            float originY = r.yMin;

            float localX = originX + anchoredPos.x;
            float localY = originY + anchoredPos.y;

            float minX = r.xMin + halfSizeScaled.x;
            float maxX = r.xMax - halfSizeScaled.x;
            float minY = r.yMin + halfSizeScaled.y;
            float maxY = r.yMax - halfSizeScaled.y;

            localX = minX <= maxX ? Mathf.Clamp(localX, minX, maxX) : (minX + maxX) * 0.5f;
            localY = minY <= maxY ? Mathf.Clamp(localY, minY, maxY) : (minY + maxY) * 0.5f;

            return new Vector2(localX - originX, localY - originY);
        }

        // ---- Editing mode drag helpers -----------------------------------------------------
        internal Vector2 GetPieceAnchoredPos(RectTransform piece, bool isArrowGroup)
        {
            if (isArrowGroup) return _arrowGroupPosInSafe;
            return piece != null ? piece.anchoredPosition : Vector2.zero;
        }

        internal void DragPieceTo(RectTransform piece, string id, bool isLeftSide, bool isArrowGroup, Vector2 wantedPos)
        {
            Vector2 half = GetPieceHalfSize(piece, id, isArrowGroup);
            Vector2 clamped = ClampAnchoredToSafeArea(wantedPos, isLeftSide, half * _scale);

            if (isArrowGroup)
            {
                _arrowGroupPosInSafe = clamped;
                ApplyArrowPositions(clamped);
            }
            else if (piece != null)
            {
                piece.anchoredPosition = clamped;
            }
        }

        internal void CommitPieceDrag(RectTransform piece, string id, bool isArrowGroup)
        {
            Vector2 finalPos = isArrowGroup
                ? _arrowGroupPosInSafe
                : (piece != null ? piece.anchoredPosition : Vector2.zero);

            float invScale = _scale > 0.01f ? (1f / _scale) : 1f;
            Vector2 pos1 = finalPos * invScale;
            if (_leftHanded) pos1.x = -pos1.x;

            Vector2 offset = pos1 - GetStandardPos(id);
            ControlSettings.SetOffset(id, offset);
        }

        Vector2 GetPieceHalfSize(RectTransform piece, string id, bool isArrowGroup)
        {
            if (isArrowGroup)
            {
                float arrowR = _arrowsFourWay ? 54f : 66f;
                return _arrowsFourWay
                    ? new Vector2(98f + arrowR, 88f + arrowR)
                    : new Vector2(75f + arrowR, arrowR);
            }
            if (string.Equals(id, "Stick", StringComparison.Ordinal) && _stick != null)
                return _stick.VisualHalfSize;
            if (piece != null)
            {
                ControlButton btn = piece.GetComponent<ControlButton>();
                if (btn != null)
                    return new Vector2(btn.OuterRadius, btn.OuterRadius);
            }
            return new Vector2(49f, 49f);
        }

        internal bool ScreenToSafeLocal(Vector2 screenPos, Camera cam, out Vector2 local)
        {
            if (_safeArea == null)
            {
                local = Vector2.zero;
                return false;
            }
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_safeArea, screenPos, cam, out local);
        }

        // ---- Which button does a touch belong to? ------------------------------------------
        /// <summary>
        /// True when another button is nearer to this point. Touch circles are larger than the drawn
        /// buttons and overlap a little; there the nearer button gets the finger.
        /// </summary>
        internal bool HasNearerButton(ControlButton self, Vector2 screenPos, Camera cam)
        {
            if (_allButtons == null) return false;
            float own = self.NormalizedDistanceFromCenter(screenPos, cam);
            for (int i = 0; i < _allButtons.Length; i++)
            {
                ControlButton btn = _allButtons[i];
                if (btn != null && btn != self && btn.NormalizedDistanceFromCenter(screenPos, cam) < own)
                    return true;
            }
            return false;
        }

        // ---- Sliding finger handover between buttons ---------------------------------------
        internal void BeginButtonPointer(ControlButton button, PointerEventData eventData)
        {
            int pid = eventData.pointerId;
            int slot = FindRouteSlot(pid);
            if (slot < 0) slot = FindFreeRouteSlot();
            if (slot < 0) return;   // more fingers than a hand has: a press nobody follows would never be let go

            if (_routes[slot].Active && _routes[slot].Current != null && _routes[slot].Current != button)
                LetGo(_routes[slot].Current, pid);

            _routes[slot].Active = true;
            _routes[slot].PointerId = pid;
            _routes[slot].Current = button;
            if (button != null) button.PressBy(pid);
        }

        internal void MoveButtonPointer(PointerEventData eventData)
        {
            int pid = eventData.pointerId;
            int slot = FindRouteSlot(pid);
            if (slot < 0) return;

            ControlButton prev = _routes[slot].Current;
            // Keep the current button as long as the finger stays inside its touch circle.
            if (prev != null && prev.Slideable && prev.ContainsScreenPoint(eventData.position, eventData.pressEventCamera))
                return;

            ControlButton target = FindSlideButtonAt(eventData.position, eventData.pressEventCamera);
            if (target == prev) return;

            LetGo(prev, pid);
            _routes[slot].Current = target;
            if (target != null) target.PressBy(pid);
        }

        internal void EndButtonPointer(PointerEventData eventData)
        {
            int pid = eventData.pointerId;
            int slot = FindRouteSlot(pid);
            if (slot < 0) return;

            LetGo(_routes[slot].Current, pid);

            _routes[slot].Active = false;
            _routes[slot].PointerId = int.MinValue;
            _routes[slot].Current = null;
        }

        /// <summary>One finger leaves a button. A second finger still resting on it keeps it pressed.</summary>
        void LetGo(ControlButton button, int pointerId)
        {
            if (button == null) return;
            for (int i = 0; i < _routes.Length; i++)
            {
                if (_routes[i].Active && _routes[i].PointerId != pointerId && _routes[i].Current == button)
                {
                    button.PressBy(_routes[i].PointerId);
                    return;
                }
            }
            button.ReleaseBy(pointerId);
        }

        int FindRouteSlot(int pointerId)
        {
            for (int i = 0; i < _routes.Length; i++)
                if (_routes[i].Active && _routes[i].PointerId == pointerId)
                    return i;
            return -1;
        }

        int FindFreeRouteSlot()
        {
            for (int i = 0; i < _routes.Length; i++)
                if (!_routes[i].Active)
                    return i;
            return -1;
        }

        ControlButton FindSlideButtonAt(Vector2 screenPos, Camera cam)
        {
            if (_slideButtons == null) return null;
            ControlButton best = null;
            float bestNorm = float.MaxValue;
            for (int i = 0; i < _slideButtons.Length; i++)
            {
                ControlButton btn = _slideButtons[i];
                if (btn == null || !btn.Slideable) continue;
                float norm = btn.NormalizedDistanceFromCenter(screenPos, cam);
                if (norm < bestNorm)
                {
                    bestNorm = norm;
                    best = btn;
                }
            }
            return best;
        }

        // ---- Meters, visuals & release -----------------------------------------------------
        internal void SetBoostMeter(float fill01, bool ready, bool boosting)
        {
            if (_boostBtn != null)
                _boostBtn.SetBoostMeter(fill01, ready, boosting);
        }

        /// <summary>Shows the vehicle's own button under this name (null: it has none) and how far it is ready again.</summary>
        internal void SetTrick(string trick, float ready01)
        {
            if (trick != _trick)
            {
                _trick = trick;
                RefreshLayout();
            }
            if (trick != null && _trickBtn != null) _trickBtn.SetRecharge(ready01);
        }

        internal void SetReload(float fraction01, bool ready)
        {
            if (_firePad != null)
                _firePad.SetReload(fraction01, ready);
        }

        internal void SetHorizon(float bankDeg, float climbNormalized)
        {
            if (_stick != null)
                _stick.SetHorizon(bankDeg, climbNormalized);
        }

        internal void SetDriftGlow(bool on)
        {
            if (_mainBtn != null)
                _mainBtn.SetDriftGlow(on && _vehicle != VehicleType.Plane && _mainBtn.gameObject.activeSelf);
            if (_driftSideBtn != null)
                _driftSideBtn.SetDriftGlow(on && _driftSideBtn.gameObject.activeSelf);
        }

        /// <summary>0 = Item button at rest, 1 = pressed. The HUD moves its item slot with it.</summary>
        internal bool ItemHeld => _itemBtn != null && _itemBtn.Held;
        internal float ItemPress { get { return _itemBtn != null ? _itemBtn.PressBlend : 0f; } }

        /// <summary>Lets touches through to the panel or keeps them out (pause card on top).</summary>
        internal void SetTouchable(bool on)
        {
            var caster = GetComponent<GraphicRaycaster>();
            if (caster != null) caster.enabled = on;
        }

        internal bool ConsumeFireInput(out bool hasAim, out float aimAngle)
        {
            if (_firePad != null && _firePad.gameObject.activeSelf)
                return _firePad.ConsumeFireInput(out hasAim, out aimAngle);

            hasAim = false;
            aimAngle = 0f;
            return false;
        }

        internal void ReleaseAll()
        {
            for (int i = 0; i < _routes.Length; i++)
            {
                _routes[i].Active = false;
                _routes[i].PointerId = int.MinValue;
                _routes[i].Current = null;
            }

            if (_stick != null) _stick.ReleaseAll();
            if (_allButtons != null)
            {
                for (int i = 0; i < _allButtons.Length; i++)
                    if (_allButtons[i] != null) _allButtons[i].ReleaseImmediate();
            }
        }

        // ---- HUD item slot placement -------------------------------------------------------
        internal void PlaceItemSlot(RectTransform slot, RectTransform nextSlot)
        {
            if (slot == null) return;

            Vector2 anchor = GetSideAnchor(false);
            float itemScale = _scale * (_itemRadius / HudItemNativeRadius);
            Vector2 slotPos = ConvertSafeAnchorPosToParent(_itemPosInSafe, false, slot.parent as RectTransform);

            slot.anchorMin = anchor;
            slot.anchorMax = anchor;
            slot.anchoredPosition = slotPos;
            slot.localScale = new Vector3(itemScale, itemScale, 1f);

            if (nextSlot != null)
            {
                Vector2 nextOff = _leftHanded
                    ? new Vector2(-NextItemRelOffset.x, NextItemRelOffset.y)
                    : NextItemRelOffset;
                nextSlot.anchorMin = anchor;
                nextSlot.anchorMax = anchor;
                nextSlot.anchoredPosition = slotPos + nextOff * itemScale;
                nextSlot.localScale = new Vector3(itemScale, itemScale, 1f);
            }
        }

        Vector2 ConvertSafeAnchorPosToParent(Vector2 safeAnchoredPos, bool isLeftSide, RectTransform targetParent)
        {
            if (_safeArea == null || targetParent == null)
                return safeAnchoredPos;

            Rect sr = _safeArea.rect;
            Rect pr = targetParent.rect;
            if (sr.width <= 1f || sr.height <= 1f || pr.width <= 1f || pr.height <= 1f)
                return safeAnchoredPos;

            bool atRight = _leftHanded ? isLeftSide : !isLeftSide;
            float safeOriginX = atRight ? sr.xMax : sr.xMin;
            float safeOriginY = sr.yMin;
            Vector3 world = _safeArea.TransformPoint(new Vector3(
                safeOriginX + safeAnchoredPos.x,
                safeOriginY + safeAnchoredPos.y,
                0f));
            Vector3 localInTarget = targetParent.InverseTransformPoint(world);

            float targetOriginX = atRight ? pr.xMax : pr.xMin;
            float targetOriginY = pr.yMin;
            return new Vector2(localInTarget.x - targetOriginX, localInTarget.y - targetOriginY);
        }

        // ---- Test hooks for automated thumb driving ----------------------------------------
        internal Vector2 StickScreenPosition(Vector2 value)
        {
            if (_stick == null) return Vector2.zero;
            return _stick.GetScreenPosition(value, GetCanvasCamera());
        }

        internal Vector2 ButtonScreenPosition(string id)
        {
            if (string.IsNullOrEmpty(id)) return Vector2.zero;
            Camera cam = GetCanvasCamera();

            if (string.Equals(id, "Stick", StringComparison.OrdinalIgnoreCase))
                return StickScreenPosition(Vector2.zero);

            ControlButton btn = ResolveButtonById(id);
            return btn != null ? btn.GetScreenCenter(cam) : Vector2.zero;
        }

        ControlButton ResolveButtonById(string id)
        {
            if (string.Equals(id, "Main", StringComparison.OrdinalIgnoreCase))
            {
                if (_firePad != null && _firePad.gameObject.activeSelf) return _firePad;
                if (_gasBtn != null && _gasBtn.gameObject.activeSelf) return _gasBtn;
                return _mainBtn;
            }
            if (string.Equals(id, "Drift", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "Slide", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "Stunt", StringComparison.OrdinalIgnoreCase))
            {
                if (_driftSideBtn != null && _driftSideBtn.gameObject.activeSelf) return _driftSideBtn;
                return _mainBtn;
            }
            if (string.Equals(id, "Fire", StringComparison.OrdinalIgnoreCase)) return _firePad;
            if (string.Equals(id, "Gas", StringComparison.OrdinalIgnoreCase)) return _gasBtn;
            if (string.Equals(id, "Brake", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "Slow", StringComparison.OrdinalIgnoreCase)) return _brakeBtn;
            if (string.Equals(id, "Boost", StringComparison.OrdinalIgnoreCase)) return _boostBtn;
            if (string.Equals(id, "Item", StringComparison.OrdinalIgnoreCase)) return _itemBtn;
            if (string.Equals(id, "Trick", StringComparison.OrdinalIgnoreCase)) return _trickBtn;
            if (string.Equals(id, "Left", StringComparison.OrdinalIgnoreCase)) return _arrowLeft;
            if (string.Equals(id, "Right", StringComparison.OrdinalIgnoreCase)) return _arrowRight;
            if (string.Equals(id, "Up", StringComparison.OrdinalIgnoreCase)) return _arrowUp;
            if (string.Equals(id, "Down", StringComparison.OrdinalIgnoreCase)) return _arrowDown;
            return null;
        }

        Camera GetCanvasCamera()
        {
            Canvas c = _rootCanvas != null ? _rootCanvas : _layerCanvas;
            if (c == null || c.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return c.worldCamera;
        }
    }

    /// <summary>
    /// Drag handle used exclusively in the layout editor to reposition controls and save offsets.
    /// </summary>
    internal sealed class EditPieceDrag : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        ControlPanel _panel;
        RectTransform _target;
        string _id;
        bool _isLeftSide;
        bool _isArrowGroup;

        bool _dragging;
        int _pointerId = int.MinValue;
        Vector2 _pointerDownLocal;
        Vector2 _startAnchoredPos;

        public void Bind(ControlPanel panel, RectTransform target, string id, bool isLeftSide, bool isArrowGroup)
        {
            _panel = panel;
            _target = target;
            _id = id;
            _isLeftSide = isLeftSide;
            _isArrowGroup = isArrowGroup;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_panel == null || _dragging) return;
            Vector2 local;
            if (!_panel.ScreenToSafeLocal(eventData.position, eventData.pressEventCamera, out local))
                return;

            _dragging = true;
            _pointerId = eventData.pointerId;
            _pointerDownLocal = local;
            _startAnchoredPos = _panel.GetPieceAnchoredPos(_target, _isArrowGroup);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || eventData.pointerId != _pointerId || _panel == null) return;
            Vector2 local;
            if (!_panel.ScreenToSafeLocal(eventData.position, eventData.pressEventCamera, out local))
                return;

            Vector2 delta = local - _pointerDownLocal;
            _panel.DragPieceTo(_target, _id, _isLeftSide, _isArrowGroup, _startAnchoredPos + delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_dragging || eventData.pointerId != _pointerId) return;
            _dragging = false;
            _pointerId = int.MinValue;

            if (_panel != null)
                _panel.CommitPieceDrag(_target, _id, _isArrowGroup);
        }

        void OnDisable()
        {
            _dragging = false;
            _pointerId = int.MinValue;
        }
    }
}
