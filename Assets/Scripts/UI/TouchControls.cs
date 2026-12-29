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
    /// Thin game-facing facade for the on-screen touch controls. Owns a <see cref="ControlPanel"/>
    /// child named <c>"TouchControls"</c>, translates thumb input into <see cref="DriverIntent"/>
    /// through <see cref="ControlMap"/>, and feeds meters and vehicle attitude back to the UI.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Instance;
        internal bool ItemHeld => _panel != null && _panel.ItemHeld;

        /// <summary>Shown automatically on mobile; can be forced on with <c>-touchui</c>.</summary>
        public static bool ForceShow;

        /// <summary>Fired after the HUD item slot is re-placed following a panel layout change.</summary>
        public System.Action ItemPlaced;

        const float PlaneRollStickThreshold = 0.4f;
        const float PlaneHorizonMaxPitchDeg = 28f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            ForceShow = false;
        }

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
            get
            {
                return (Application.isMobilePlatform || ForceShow)
                    && ControlDevices.Last != ControlDevice.Controller;
            }
        }

        public bool Visible
        {
            get { return _panel != null && _panel.gameObject.activeInHierarchy; }
        }

        public VehicleType Vehicle
        {
            get { return _vehicle; }
        }

        ControlPanel _panel;
        VehicleType _vehicle = VehicleType.Car;

        bool _powerQueued;
        bool _boostQueued;
        bool _stuntQueued;
        bool _reversing;
        bool _tiltActive;
        bool _touchable = true;

        // Cached HUD item slot refs so settings/screen changes re-place them automatically.
        RectTransform _hudItemSlot;
        RectTransform _hudNextItemSlot;

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            ControlSettings.Changed += HandleSettingsChanged;
            SyncTiltActive();
        }

        void OnDisable()
        {
            ControlSettings.Changed -= HandleSettingsChanged;
            ReleaseAll();
            SetTilt(false);
            EdgeSwipes.KeepForDriving(false);
        }

        void OnDestroy()
        {
            ControlSettings.Changed -= HandleSettingsChanged;
            if (_panel != null)
            {
                _panel.OnBoostPressed -= HandleBoostPressed;
                _panel.OnItemPressed -= QueuePowerPress;
                _panel.OnStuntPressed -= HandleStuntPressed;
                _panel.OnTrickPressed -= HandleTrickPressed;
                _panel.OnLayoutChanged -= HandlePanelLayoutChanged;
            }
            SetTilt(false);
            if (Instance == this) Instance = null;
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseAll();
                SetTilt(false);
            }
            else
            {
                SyncTiltActive();
            }
        }

        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ReleaseAll();
                SetTilt(false);
            }
            else
            {
                SyncTiltActive();
            }
        }

        void Update()
        {
            // Poll devices every frame so a touch brings screen controls back after controller use.
            ControlDevices.Poll();
            SyncTiltActive();
            EdgeSwipes.KeepForDriving(Visible && _touchable);
        }

        /// <summary>Builds a child named exactly <c>"TouchControls"</c> inside <paramref name="hudPanel"/>.</summary>
        public void BuildUI(RectTransform hudPanel)
        {
            if (hudPanel == null) return;

            if (_panel != null)
            {
                _panel.OnBoostPressed -= HandleBoostPressed;
                _panel.OnItemPressed -= QueuePowerPress;
                _panel.OnStuntPressed -= HandleStuntPressed;
                _panel.OnTrickPressed -= HandleTrickPressed;
                _panel.OnLayoutChanged -= HandlePanelLayoutChanged;
            }

            _panel = ControlPanel.Create(hudPanel, "TouchControls", false);
            _panel.OnBoostPressed += HandleBoostPressed;
            _panel.OnItemPressed += QueuePowerPress;
            _panel.OnStuntPressed += HandleStuntPressed;
            _panel.OnTrickPressed += HandleTrickPressed;
            _panel.OnLayoutChanged += HandlePanelLayoutChanged;
            _panel.SetVehicle(_vehicle);
            _panel.gameObject.SetActive(ShouldShow);

            SyncTiltActive();
        }

        public void SetVehicle(VehicleType vehicle)
        {
            _vehicle = vehicle;
            _reversing = false;
            if (_panel != null)
                _panel.SetVehicle(vehicle);
            SyncTiltActive();
        }

        public void SetVisible(bool visible)
        {
            if (!visible)
                ReleaseAll();

            if (_panel != null)
                _panel.gameObject.SetActive(visible);

            SyncTiltActive();
        }

        /// <summary>The vehicle's own button (Horn, Scoops, Spin) was pressed.</summary>
        public event System.Action TrickPressed;

        void HandleTrickPressed()
        {
            if (TrickPressed != null) TrickPressed();
        }

        /// <summary>Shows the vehicle's own button under this name (null: it has none), 1 = ready.</summary>
        public void SetTrick(string trick, float ready01)
        {
            if (_panel != null) _panel.SetTrick(trick, ready01);
        }

        void QueuePowerPress()
        {
            _powerQueued = true;
        }

        /// <summary>0 = Item button at rest, 1 = pressed; the HUD presses its item slot down with it.</summary>
        public float ItemPress { get { return _panel != null ? _panel.ItemPress : 0f; } }

        /// <summary>False while a card lies on top (pause): the driving controls take no touches then.</summary>
        public void SetTouchable(bool on)
        {
            _touchable = on;
            if (_panel != null) _panel.SetTouchable(on);
        }

        public void SetBoostMeter(float fill01, bool ready, bool boosting)
        {
            if (_panel != null)
                _panel.SetBoostMeter(fill01, ready, boosting);
        }

        public void SetReload(float fraction01, bool ready)
        {
            if (_panel != null)
                _panel.SetReload(fraction01, ready);
        }

        public void PlaceItemSlot(RectTransform slot, RectTransform nextSlot)
        {
            _hudItemSlot = slot;
            _hudNextItemSlot = nextSlot;
            if (_panel != null)
                _panel.PlaceItemSlot(slot, nextSlot);
        }

        public void ReleaseAll()
        {
            _powerQueued = false;
            _boostQueued = false;
            _stuntQueued = false;
            _reversing = false;
            if (_panel != null)
                _panel.ReleaseAll();
        }

        /// <summary>
        /// Adds what the thumbs want into <paramref name="intent"/>, clears one-press buttons,
        /// and updates the plane horizon and drift glow visuals from <paramref name="car"/>.
        /// </summary>
        public void Read(CarController car, ref DriverIntent intent)
        {
            bool power = _powerQueued;
            bool boost = _boostQueued;
            bool stunt = _stuntQueued;
            _powerQueued = false;
            _boostQueued = false;
            _stuntQueued = false;

            if (!Visible || _panel == null)
                return;

            VehicleType veh = car != null ? car.Vehicle : _vehicle;
            bool isPlane = veh == VehicleType.Plane;
            bool isTank = veh == VehicleType.Tank;
            bool isBike = veh == VehicleType.Bike;
            bool isBoat = veh == VehicleType.Boat || veh == VehicleType.Speedboat;

            ControlScheme scheme = ControlSettings.Scheme;
            bool useTilt = scheme == ControlScheme.Tilt && TiltSteer.Available && !isPlane && !isTank;
            bool useButtons = scheme == ControlScheme.Buttons;
            bool useStick = !useTilt && !useButtons;

            SetTilt(useTilt);

            float tSteer = 0f;
            float tThrottle = 0f;
            float tLean = 0f;
            bool tUseLean = false;
            bool tHandbrake = false;
            bool tFire = false;
            bool tHasAim = false;
            float tAimAngle = 0f;
            bool tLoop = false;
            bool tRollLeft = false;
            bool tRollRight = false;

            if (isTank)
            {
                Vector2 stickVec = useButtons ? _panel.ArrowValue : _panel.StickValue;
                if (stickVec.sqrMagnitude > 1f) stickVec.Normalize();
                float fwdSpeed = car != null ? car.ForwardSpeed : 0f;
                ControlMap.Tank(stickVec, fwdSpeed, ref _reversing, out tThrottle, out tSteer);
                tFire = _panel.ConsumeFireInput(out tHasAim, out tAimAngle);
            }
            else if (isPlane)
            {
                Vector2 stickVec = useButtons ? _panel.ArrowValue : _panel.StickValue;
                tSteer = ControlMap.Steer(stickVec.x);
                tThrottle = ControlMap.Climb(stickVec.y);
                tHandbrake = _panel.BrakeHeld;

                if (stunt)
                {
                    if (stickVec.x < -PlaneRollStickThreshold) tRollLeft = true;
                    else if (stickVec.x > PlaneRollStickThreshold) tRollRight = true;
                    else tLoop = true;
                }
            }
            else
            {
                if (useTilt)
                    tSteer = TiltSteer.Read();
                else if (useButtons)
                    tSteer = ControlMap.Steer(_panel.ArrowValue.x);
                else
                    tSteer = ControlMap.Steer(_panel.StickValue.x);

                if (useStick && (isBike || isBoat))
                {
                    tLean = ControlMap.Lean(_panel.StickValue.y);
                    tUseLean = true;
                }

                bool autoGas = ControlSettings.AutoGas;
                bool gasHeld = !autoGas && _panel.GasHeld;
                bool brakeHeld = _panel.BrakeHeld;
                tThrottle = ControlMap.Pedals(autoGas, gasHeld, brakeHeld);
                tHandbrake = _panel.DriftHeld;
            }

            // Merge touch intent with keyboard/controller intent per section 4 rules.
            if (Mathf.Abs(tSteer) > Mathf.Abs(intent.Steer))
                intent.Steer = tSteer;

            if (tUseLean)
            {
                intent.UseLean = true;
                if (Mathf.Abs(tLean) > Mathf.Abs(intent.Lean))
                    intent.Lean = tLean;
            }

            if (isPlane)
            {
                if (Mathf.Abs(tThrottle) > Mathf.Abs(intent.Throttle))
                    intent.Throttle = tThrottle;
            }
            else
            {
                if (tThrottle < -0.05f || intent.Throttle < -0.05f)
                    intent.Throttle = Mathf.Min(intent.Throttle, tThrottle);
                else
                    intent.Throttle = Mathf.Max(intent.Throttle, tThrottle);
            }

            intent.Handbrake |= tHandbrake;
            intent.Fire |= tFire;
            intent.UsePower |= power;
            intent.Boost |= !isTank && boost;
            intent.Loop |= tLoop;
            intent.RollLeft |= tRollLeft;
            intent.RollRight |= tRollRight;

            if (tHasAim)
            {
                intent.HasAim = true;
                intent.AimAngle = tAimAngle;
            }

            // Feed live vehicle visuals back into the stick and drift button.
            if (car != null)
            {
                if (isPlane)
                {
                    float climbNorm = Mathf.Clamp(car.PitchDeg / PlaneHorizonMaxPitchDeg, -1f, 1f);
                    _panel.SetHorizon(car.LeanDeg, climbNorm);
                }
                _panel.SetDriftGlow(car.IsDrifting);
            }
        }

        /// <summary>Test hook: screen position where a finger must be for <paramref name="value"/> from rest.</summary>
        public Vector2 StickScreenPosition(Vector2 value)
        {
            return _panel != null ? _panel.StickScreenPosition(value) : Vector2.zero;
        }

        /// <summary>Test hook: screen centre of the named button or control piece.</summary>
        public Vector2 ButtonScreenPosition(string id)
        {
            return _panel != null ? _panel.ButtonScreenPosition(id) : Vector2.zero;
        }

        void HandleBoostPressed()
        {
            _boostQueued = true;
        }

        void HandleStuntPressed()
        {
            _stuntQueued = true;
        }

        void HandleSettingsChanged()
        {
            SyncTiltActive();
        }

        void HandlePanelLayoutChanged()
        {
            if (_hudItemSlot != null && _panel != null)
            {
                _panel.PlaceItemSlot(_hudItemSlot, _hudNextItemSlot);
                if (ItemPlaced != null) ItemPlaced();
            }
        }

        void SyncTiltActive()
        {
            bool need = Visible
                && ControlSettings.Scheme == ControlScheme.Tilt
                && TiltSteer.Available
                && _vehicle != VehicleType.Plane
                && _vehicle != VehicleType.Tank;
            SetTilt(need);
        }

        void SetTilt(bool on)
        {
            if (_tiltActive == on) return;
            _tiltActive = on;
            TiltSteer.SetActive(on);
        }
    }
}
