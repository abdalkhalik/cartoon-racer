using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Full-screen Controls settings page and interactive layout editor.
    /// Built once under the given root, runs on unscaled time so it works while paused,
    /// and allocates zero garbage per frame.
    /// </summary>
    public static class ControlsPage
    {
        static ControlsPageView _view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _view = null;
        }

        public static bool IsOpen
        {
            get { return _view != null && _view.IsVisible; }
        }

        public static void Show(RectTransform root, Action onClosed)
        {
            if (root == null) return;

            if (_view == null)
            {
                var go = new GameObject("ControlsPage", typeof(RectTransform));
                go.transform.SetParent(root, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                _view = go.AddComponent<ControlsPageView>();
                _view.Build(root);
            }
            else if (_view.ParentRoot != root)
            {
                _view.AttachToRoot(root);
            }

            _view.Open(onClosed);
        }

        public static void CloseTop()
        {
            if (_view == null || !_view.IsVisible) return;
            _view.CloseTop();
        }

        // ================================================================================
        //  PAGE VIEW
        // ================================================================================

        sealed class ControlsPageView : MonoBehaviour
        {
            const float MaxContentWidth = 1468f;
            const float SideMarginTotal = 96f;
            const float ContentHeight = 640f;
            const float HeaderHeight = 66f;
            const float CardsTop = 84f;
            const float CardHeight = 226f;
            const float CardGap = 22f;
            const float BigCardTop = 328f;
            const float BigCardHeight = 312f;
            const float BigCardPadX = 26f;
            const float BigCardPadY = 12f;
            const float CenterGap = 44f;
            const float RowHeight = 72f;
            const float SwitchWidth = 92f;
            const float SwitchHeight = 46f;
            const float SwitchTravel = 23f;
            const float ActionBtnWidth = 140f;
            const float ActionBtnHeight = 50f;
            const float OpenDuration = 0.18f;
            const float OpenRiseDistance = 24f;
            const float SwitchDuration = 0.12f;
            const float ControllerPollInterval = 0.5f;

            static readonly Color ScrimColor = new Color(0.03f, 0.045f, 0.07f, 0.86f);
            static readonly Color EditorScrimColor = new Color(0.03f, 0.045f, 0.07f, 0.80f);
            static readonly Color SubTextColor = new Color(1f, 1f, 1f, 0.72f);
            static readonly Color DividerColor = new Color(1f, 1f, 1f, 0.12f);
            static readonly Color SwitchOffColor = new Color32(0x39, 0x41, 0x4D, 0xFF);
            static readonly Color SecondaryBtnColor = new Color32(0x39, 0x41, 0x4D, 0xF0);

            static readonly VehicleType[] EditorVehicles =
            {
                VehicleType.Car,
                VehicleType.Bike,
                VehicleType.Boat,
                VehicleType.Plane,
                VehicleType.Tank
            };

            static readonly string[] EditorVehicleNames = { "Car", "Bike", "Boat", "Plane", "Tank" };

            static string[] _percentCache;

            struct SchemeCard
            {
                public ControlScheme Scheme;
                public RectTransform Root;
                public CanvasGroup Group;
                public Button Button;
                public Image SelectedRim;
                public GameObject CheckBadge;
                public Text SubLabel;
                public string DefaultSub;
            }

            struct SwitchRow
            {
                public RectTransform Row;
                public RectTransform TextBox;
                public Text SubLabel;
                public Image Track;
                public RectTransform Knob;
                public Func<bool> Getter;
                public Action<bool> Setter;
                public float Current;
                public float Target;
            }

            struct SliderRow
            {
                public RectTransform Row;
                public RectTransform TextBox;
                public Text SubLabel;
                public RectTransform PercentBox;
                public Text PercentLabel;
                public RectTransform HitBox;
                public SliderControl Control;
                public Func<float> Getter;
                public Action<float> Setter;
                public bool ShowButtonScalePercent;
            }

            struct ActionRow
            {
                public RectTransform Row;
                public RectTransform TextBox;
                public Text SubLabel;
            }

            struct EditorVehButton
            {
                public VehicleType Vehicle;
                public Image AmberFill;
                public Text Label;
            }

            public RectTransform ParentRoot { get; private set; }
            public bool IsVisible { get; private set; }

            Action _onClosed;
            CanvasGroup _pageGroup;
            RectTransform _contentRt;
            RectTransform _headerRt;
            RectTransform _controllerPillRt;
            RectTransform _bigCardRt;
            RectTransform _leftColRt;
            RectTransform _rightColRt;

            SchemeCard[] _cards;
            SwitchRow[] _switches;
            SliderRow[] _sliders;
            ActionRow[] _actions;

            // Layout editor overlay
            RectTransform _editorRoot;
            RectTransform _editorPanelHost;
            ControlPanel _editorPanel;
            EditorVehButton[] _editorVehButtons;
            VehicleType _editorVehicle = VehicleType.Car;
            bool _editorOpen;

            // Animation & responsive layout state
            bool _opening;
            float _openElapsed;
            bool _switchesAnimating;
            float _controllerPollTimer;
            bool _lastControllerConnected;
            Vector2 _lastRootSize = new Vector2(-1f, -1f);
            bool _subscribed;

            static string CachedPercent(int percent)
            {
                if (_percentCache == null)
                {
                    _percentCache = new string[201];
                    for (int i = 0; i < _percentCache.Length; i++)
                        _percentCache[i] = i + "%";
                }
                if (percent >= 0 && percent < _percentCache.Length)
                    return _percentCache[percent];
                return percent + "%";
            }

            static int ValueToPercent(float value01, bool buttonScale)
            {
                float v = Mathf.Clamp01(value01);
                if (!buttonScale)
                    return Mathf.RoundToInt(v * 100f);

                // Matches ControlSettings.ButtonScale: 0 -> 0.80, 0.5 -> 1.00, 1 -> 1.25.
                float scale = v <= 0.5f
                    ? Mathf.Lerp(0.80f, 1.00f, v * 2f)
                    : Mathf.Lerp(1.00f, 1.25f, (v - 0.5f) * 2f);
                return Mathf.RoundToInt(scale * 100f);
            }

            public void AttachToRoot(RectTransform root)
            {
                ParentRoot = root;
                var rt = (RectTransform)transform;
                rt.SetParent(root, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _lastRootSize = new Vector2(-1f, -1f);
            }

            public void Build(RectTransform root)
            {
                ParentRoot = root;
                _pageGroup = gameObject.AddComponent<CanvasGroup>();

                // Oversized dark scrim catches all taps and covers notched areas past root.
                var scrimRt = CreateStretch("Scrim", transform, -320f, -320f, -320f, -320f);
                var scrimImg = scrimRt.gameObject.AddComponent<Image>();
                scrimImg.color = ScrimColor;
                scrimImg.raycastTarget = true;

                // Centred content box (640 high, width computed from root width).
                _contentRt = CreateCenteredBox("Content", transform, 1184f, ContentHeight);

                BuildHeader();
                BuildSchemeCards();
                BuildBigCard();
                BuildEditorShell();

                SubscribeSettings();
                gameObject.SetActive(false);
            }

            void BuildHeader()
            {
                _headerRt = CreateTopBar("Header", _contentRt, 0f, HeaderHeight);

                Glass.RoundButton("Back", _headerRt, new Vector2(0f, 0.5f), new Vector2(31f, 0f), 31f, "back", ClosePage);

                var titleRt = CreateRect("Title", _headerRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(82f, 0f), new Vector2(380f, HeaderHeight));
                Glass.Label("Text", titleRt, "Controls", 50, Color.white, TextAnchor.MiddleLeft, false);

                // Controller ready pill on the right, shown only while a controller is connected.
                _controllerPillRt = CreateRect("ControllerReady", _headerRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), Vector2.zero, new Vector2(278f, 48f));
                Glass.Plate(_controllerPillRt, pill: true);

                var padHost = CreateRect("PadHost", _controllerPillRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(36f, 0f), new Vector2(36f, 36f));
                Glass.Icon("Pad", padHost, "pad", 32f, ControlArt.Green);

                var pillTextHost = CreateStretch("TextHost", _controllerPillRt, 62f, 0f, 18f, 0f);
                Glass.Label("Text", pillTextHost, "Controller ready", 21, Color.white, TextAnchor.MiddleLeft, false);

                _controllerPillRt.gameObject.SetActive(false);
            }

            void BuildSchemeCards()
            {
                _cards = new SchemeCard[3];
                _cards[0] = CreateSchemeCard(ControlScheme.Stick, "Stick", "Fits every vehicle", "art_stick");
                _cards[1] = CreateSchemeCard(ControlScheme.Tilt, "Tilt", "Turn the phone", "art_tilt");
                _cards[2] = CreateSchemeCard(ControlScheme.Buttons, "Buttons", "Arrow buttons", "art_buttons");
            }

            SchemeCard CreateSchemeCard(ControlScheme scheme, string title, string subtitle, string artSprite)
            {
                var cardRt = CreateRect("Card_" + title, _contentRt, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, -CardsTop), new Vector2(360f, CardHeight));
                var group = cardRt.gameObject.AddComponent<CanvasGroup>();

                var hit = cardRt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;

                var bg = ControlArt.Image("Bg", cardRt, "card", Color.white);
                StretchRect(bg.rectTransform, 0f, 0f, 0f, 0f);

                // card_on includes 4 canvas units of soft outer amber glow past the card edge.
                var rim = ControlArt.Image("SelectedRim", cardRt, "card_on", ControlArt.Amber);
                StretchRect(rim.rectTransform, -4f, -4f, -4f, -4f);
                rim.enabled = false;

                var art = ControlArt.Image("Art", cardRt, artSprite, Color.white);
                var artRt = art.rectTransform;
                artRt.anchorMin = new Vector2(0.5f, 1f);
                artRt.anchorMax = new Vector2(0.5f, 1f);
                artRt.pivot = new Vector2(0.5f, 0.5f);
                artRt.anchoredPosition = new Vector2(0f, -76f);

                var nameHost = CreateRect("Name", cardRt, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(-24f, 36f));
                Glass.Label("Text", nameHost, title, 28, Color.white, TextAnchor.MiddleCenter, false);

                var subHost = CreateRect("Sub", cardRt, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(-24f, 30f));
                Text subLabel = Glass.Label("Text", subHost, subtitle, 18, SubTextColor, TextAnchor.MiddleCenter, true);

                // Amber disc with a dark check in the top-right corner when chosen.
                var badgeRt = CreateRect("CheckBadge", cardRt, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(-24f, -24f), new Vector2(36f, 36f));
                ControlArt.Image("Disc", badgeRt, "disc", ControlArt.Amber);
                Glass.Icon("Check", badgeRt, "check", 20f, ControlArt.Dark);
                badgeRt.gameObject.SetActive(false);

                var btn = cardRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectScheme(scheme));

                return new SchemeCard
                {
                    Scheme = scheme,
                    Root = cardRt,
                    Group = group,
                    Button = btn,
                    SelectedRim = rim,
                    CheckBadge = badgeRt.gameObject,
                    SubLabel = subLabel,
                    DefaultSub = subtitle
                };
            }

            void BuildBigCard()
            {
                _bigCardRt = CreateTopBar("SettingsCard", _contentRt, BigCardTop, BigCardHeight);
                Glass.Plate(_bigCardRt, pill: false);

                // Thin vertical divider between the two columns.
                var dividerRt = CreateRect("Divider", _bigCardRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, -40f));
                var dividerImg = dividerRt.gameObject.AddComponent<Image>();
                dividerImg.color = DividerColor;
                dividerImg.raycastTarget = false;

                _leftColRt = CreateRect("LeftColumn", _bigCardRt, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, 1f), new Vector2(BigCardPadX, -BigCardPadY),
                    new Vector2(500f, BigCardHeight - BigCardPadY * 2f));

                _rightColRt = CreateRect("RightColumn", _bigCardRt, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(1f, 1f), new Vector2(-BigCardPadX, -BigCardPadY),
                    new Vector2(500f, BigCardHeight - BigCardPadY * 2f));

                // Left column: four switch rows.
                _switches = new SwitchRow[4];
                _switches[0] = CreateSwitchRow(0, "Automatic gas",
                    "Drives by itself, you steer and brake",
                    () => ControlSettings.AutoGas,
                    v => ControlSettings.AutoGas = v);
                _switches[1] = CreateSwitchRow(1, "Left-handed",
                    "Swaps the two sides",
                    () => ControlSettings.LeftHanded,
                    v => ControlSettings.LeftHanded = v);
                _switches[2] = CreateSwitchRow(2, "Vibration",
                    "A tick at full lock, a hum while drifting",
                    () => ControlSettings.Vibration,
                    v => ControlSettings.Vibration = v);
                _switches[3] = CreateSwitchRow(3, "Pull back to climb",
                    "Planes: like a real control stick",
                    () => ControlSettings.PullToClimb,
                    v => ControlSettings.PullToClimb = v);

                // Right column: two sliders and two action buttons.
                _sliders = new SliderRow[2];
                _sliders[0] = CreateSliderRow(0, "Button size", "Small to large", true,
                    () => ControlSettings.ButtonSize,
                    v => ControlSettings.ButtonSize = v);
                _sliders[1] = CreateSliderRow(1, "Steering", "Soft to sharp", false,
                    () => ControlSettings.Steering,
                    v => ControlSettings.Steering = v);

                _actions = new ActionRow[2];
                _actions[0] = CreateActionRow(2, "Your own layout", "Drag every button where you want it",
                    "Move", Color.white, ControlArt.Dark, OpenLayoutEditor);
                _actions[1] = CreateActionRow(3, "Standard settings", "Puts everything back",
                    "Reset", SecondaryBtnColor, Color.white, HandleResetAll);
            }

            SwitchRow CreateSwitchRow(int index, string title, string subtitle, Func<bool> getter, Action<bool> setter)
            {
                var rowRt = CreateRect("SwitchRow_" + index, _leftColRt, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, -index * RowHeight), new Vector2(0f, RowHeight));

                // Whole row is the touch area (72 high >= 60).
                var hit = rowRt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;

                RectTransform textBox;
                Text subLabel;
                BuildRowLabels(rowRt, title, subtitle, out textBox, out subLabel);

                var trackRt = CreateRect("Track", rowRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), Vector2.zero, new Vector2(SwitchWidth, SwitchHeight));
                var trackImg = ControlArt.Image("Slab", trackRt, "slab", SwitchOffColor);
                StretchRect(trackImg.rectTransform, 0f, 0f, 0f, 0f);

                var knobImg = ControlArt.Image("Knob", trackRt, "knob", Color.white);
                var knobRt = knobImg.rectTransform;
                knobRt.anchorMin = new Vector2(0.5f, 0.5f);
                knobRt.anchorMax = new Vector2(0.5f, 0.5f);
                knobRt.pivot = new Vector2(0.5f, 0.5f);
                knobRt.anchoredPosition = new Vector2(-SwitchTravel, 0f);

                int captured = index;
                var btn = rowRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => ToggleSwitch(captured));

                return new SwitchRow
                {
                    Row = rowRt,
                    TextBox = textBox,
                    SubLabel = subLabel,
                    Track = trackImg,
                    Knob = knobRt,
                    Getter = getter,
                    Setter = setter,
                    Current = 0f,
                    Target = 0f
                };
            }

            SliderRow CreateSliderRow(int index, string title, string subtitle, bool showButtonScalePercent,
                                      Func<float> getter, Action<float> setter)
            {
                var rowRt = CreateRect("SliderRow_" + index, _rightColRt, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, -index * RowHeight), new Vector2(0f, RowHeight));

                RectTransform textBox;
                Text subLabel;
                BuildRowLabels(rowRt, title, subtitle, out textBox, out subLabel);

                // Small percent readout shown while dragging the knob.
                var pctBox = CreateRect("Percent", rowRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), new Vector2(-260f, 0f), new Vector2(60f, 30f));
                Text pctLabel = Glass.Label("Text", pctBox, "100%", 18, ControlArt.Amber, TextAnchor.MiddleRight, true);
                pctBox.gameObject.SetActive(false);

                // Touch area 64 high with 12 units horizontal grab margin on each end.
                var hitBox = CreateRect("SliderHit", rowRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), new Vector2(12f, 0f), new Vector2(280f, 64f));
                var hitImg = hitBox.gameObject.AddComponent<Image>();
                hitImg.color = Color.clear;
                hitImg.raycastTarget = true;

                var trackRt = CreateRect("Track", hitBox, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, 10f));

                var bgBar = ControlArt.Image("BarBg", trackRt, "bar", SwitchOffColor);
                StretchRect(bgBar.rectTransform, 0f, 0f, 0f, 0f);

                var fillBar = ControlArt.Image("BarFill", trackRt, "bar", ControlArt.Amber);
                var fillRt = fillBar.rectTransform;
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = new Vector2(0.5f, 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;

                var knobImg = ControlArt.Image("Knob", trackRt, "knob", Color.white);
                var knobRt = knobImg.rectTransform;
                knobRt.anchorMin = new Vector2(0.5f, 0.5f);
                knobRt.anchorMax = new Vector2(0.5f, 0.5f);
                knobRt.pivot = new Vector2(0.5f, 0.5f);
                knobRt.anchoredPosition = Vector2.zero;

                var ctrl = hitBox.gameObject.AddComponent<SliderControl>();
                int captured = index;
                ctrl.Bind(trackRt, fillBar, knobRt,
                    (val, dragging) => HandleSliderPreview(captured, val, dragging),
                    val => HandleSliderCommit(captured, val));

                return new SliderRow
                {
                    Row = rowRt,
                    TextBox = textBox,
                    SubLabel = subLabel,
                    PercentBox = pctBox,
                    PercentLabel = pctLabel,
                    HitBox = hitBox,
                    Control = ctrl,
                    Getter = getter,
                    Setter = setter,
                    ShowButtonScalePercent = showButtonScalePercent
                };
            }

            ActionRow CreateActionRow(int index, string title, string subtitle, string buttonText,
                                      Color fill, Color textColor, Action onClick)
            {
                var rowRt = CreateRect("ActionRow_" + index, _rightColRt, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, -index * RowHeight), new Vector2(0f, RowHeight));

                RectTransform textBox;
                Text subLabel;
                BuildRowLabels(rowRt, title, subtitle, out textBox, out subLabel);

                var btnRt = CreateRect("Btn_" + buttonText, rowRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), Vector2.zero, new Vector2(ActionBtnWidth, ActionBtnHeight));
                Glass.PlateButton(btnRt, buttonText, 24, fill, textColor, onClick);

                return new ActionRow
                {
                    Row = rowRt,
                    TextBox = textBox,
                    SubLabel = subLabel
                };
            }

            static void BuildRowLabels(Transform rowParent, string title, string subtitle,
                                       out RectTransform textBox, out Text subLabel)
            {
                textBox = CreateRect("Labels", rowParent, new Vector2(0f, 0f), new Vector2(0f, 1f),
                    new Vector2(0f, 0.5f), Vector2.zero, new Vector2(300f, 0f));

                var nameHost = CreateRect("Name", textBox, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, -8f), new Vector2(0f, 34f));
                Glass.Label("Text", nameHost, title, 26, Color.white, TextAnchor.MiddleLeft, false);

                var subHost = CreateRect("Sub", textBox, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, -40f), new Vector2(0f, 24f));
                subLabel = Glass.Label("Text", subHost, subtitle, 17, SubTextColor, TextAnchor.MiddleLeft, true);
            }

            void BuildEditorShell()
            {
                _editorRoot = CreateStretch("LayoutEditor", transform, 0f, 0f, 0f, 0f);

                // Dark backdrop catches taps behind the editor panel.
                var bgRt = CreateStretch("EditorScrim", _editorRoot, -320f, -320f, -320f, -320f);
                var bgImg = bgRt.gameObject.AddComponent<Image>();
                bgImg.color = EditorScrimColor;
                bgImg.raycastTarget = true;

                // Panel host sits below the top vehicle bar and bottom action buttons.
                _editorPanelHost = CreateStretch("PanelHost", _editorRoot, 0f, 0f, 0f, 0f);

                // Top and bottom controls sit in their own nested Canvas after PanelHost so
                // they stay above the panel's touch zone even if ControlPanel has its own Canvas.
                var chromeRt = CreateStretch("EditorChrome", _editorRoot, 0f, 0f, 0f, 0f);
                chromeRt.gameObject.AddComponent<Canvas>();
                chromeRt.gameObject.AddComponent<GraphicRaycaster>();

                // Top bar: five vehicle glass buttons + short instruction line.
                const float vehW = 104f;
                const float vehH = 44f;
                const float vehGap = 10f;
                float barW = EditorVehicles.Length * vehW + (EditorVehicles.Length - 1) * vehGap;

                var topBar = CreateRect("TopBar", chromeRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(barW, 82f));

                _editorVehButtons = new EditorVehButton[EditorVehicles.Length];
                for (int i = 0; i < EditorVehicles.Length; i++)
                {
                    VehicleType veh = EditorVehicles[i];
                    float x = i * (vehW + vehGap);
                    var btnRt = CreateRect("Veh_" + EditorVehicleNames[i], topBar, new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(vehW, vehH));

                    var hit = btnRt.gameObject.AddComponent<Image>();
                    hit.color = Color.clear;
                    hit.raycastTarget = true;

                    Glass.Plate(btnRt, pill: true);

                    var amber = ControlArt.Image("ActiveFill", btnRt, "slab", ControlArt.Amber);
                    StretchRect(amber.rectTransform, 0f, 0f, 0f, 0f);
                    amber.enabled = false;

                    var lblHost = CreateStretch("LabelHost", btnRt, 6f, 0f, 6f, 0f);
                    Text lbl = Glass.Label("Text", lblHost, EditorVehicleNames[i], 20, Color.white, TextAnchor.MiddleCenter, false);

                    var btn = btnRt.gameObject.AddComponent<Button>();
                    btn.targetGraphic = hit;
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => SelectEditorVehicle(veh, playSound: true));

                    _editorVehButtons[i] = new EditorVehButton
                    {
                        Vehicle = veh,
                        AmberFill = amber,
                        Label = lbl
                    };
                }

                var hintHost = CreateRect("Hint", topBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(560f, 28f));
                Glass.Label("Text", hintHost, "Drag the buttons where you want them", 19,
                    new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, true);

                // Bottom bar: Reset and Done, centred above the panel touch zone.
                const float botBtnW = 148f;
                const float botBtnH = 54f;
                const float botGap = 16f;
                var bottomBar = CreateRect("BottomBar", chromeRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(botBtnW * 2f + botGap, botBtnH));

                var resetRt = CreateRect("ResetLayout", bottomBar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), Vector2.zero, new Vector2(botBtnW, botBtnH));
                Glass.PlateButton(resetRt, "Reset", 24, SecondaryBtnColor, Color.white, HandleResetLayout);

                var doneRt = CreateRect("DoneLayout", bottomBar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), Vector2.zero, new Vector2(botBtnW, botBtnH));
                Glass.PlateButton(doneRt, "Done", 24, ControlArt.Amber, ControlArt.Dark, CloseLayoutEditor);

                _editorRoot.gameObject.SetActive(false);
            }

            // ================================================================================
            //  LIFECYCLE & EVENTS
            // ================================================================================

            void SubscribeSettings()
            {
                if (_subscribed) return;
                _subscribed = true;
                ControlSettings.Changed += HandleSettingsChanged;
            }

            void OnDestroy()
            {
                if (_subscribed)
                {
                    _subscribed = false;
                    ControlSettings.Changed -= HandleSettingsChanged;
                }
            }

            void HandleSettingsChanged()
            {
                if (!IsVisible) return;
                RefreshFromSettings(animateSwitches: true);
            }

            public void Open(Action onClosed)
            {
                _onClosed = onClosed;
                IsVisible = true;
                CloseLayoutEditorImmediate();

                gameObject.SetActive(true);
                transform.SetAsLastSibling();

                ApplyResponsiveLayout(force: true);
                RefreshFromSettings(animateSwitches: false);
                _controllerPollTimer = 0f;
                PollControllerPill(force: true);

                _opening = true;
                _openElapsed = 0f;
                ApplyOpenProgress(0f);
            }

            public void CloseTop()
            {
                if (_editorOpen)
                {
                    CloseLayoutEditor();
                    return;
                }
                ClosePage();
            }

            void ClosePage()
            {
                if (!IsVisible) return;

                CloseLayoutEditorImmediate();
                _opening = false;
                _switchesAnimating = false;
                IsVisible = false;
                gameObject.SetActive(false);

                Action cb = _onClosed;
                _onClosed = null;
                if (cb != null) cb();
            }

            void Update()
            {
                if (!IsVisible) return;

                ApplyResponsiveLayout(force: false);

                float unscaledDt = Time.unscaledDeltaTime;

                if (_opening)
                {
                    _openElapsed += Mathf.Min(unscaledDt, 0.05f);
                    float u = Mathf.Clamp01(_openElapsed / OpenDuration);
                    ApplyOpenProgress(u);
                    if (u >= 1f)
                        _opening = false;
                }

                if (_switchesAnimating)
                {
                    float step = Mathf.Min(unscaledDt, 0.05f) / SwitchDuration;
                    bool anyMoving = false;
                    for (int i = 0; i < _switches.Length; i++)
                    {
                        SwitchRow sw = _switches[i];
                        if (Mathf.Abs(sw.Current - sw.Target) > 0.0001f)
                        {
                            sw.Current = Mathf.MoveTowards(sw.Current, sw.Target, step);
                            ApplySwitchVisual(sw);
                            _switches[i] = sw;
                            if (Mathf.Abs(sw.Current - sw.Target) > 0.0001f)
                                anyMoving = true;
                        }
                    }
                    _switchesAnimating = anyMoving;
                }

                _controllerPollTimer += unscaledDt;
                if (_controllerPollTimer >= ControllerPollInterval)
                {
                    _controllerPollTimer = 0f;
                    PollControllerPill(force: false);
                }
            }

            void ApplyOpenProgress(float u)
            {
                float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                if (_pageGroup != null) _pageGroup.alpha = ease;
                if (_contentRt != null)
                    _contentRt.anchoredPosition = new Vector2(0f, -OpenRiseDistance * (1f - ease));
            }

            void PollControllerPill(bool force)
            {
                ControlDevices.Poll();
                bool connected = ControlDevices.ControllerConnected;
                if (!force && connected == _lastControllerConnected) return;
                _lastControllerConnected = connected;
                if (_controllerPillRt != null)
                    _controllerPillRt.gameObject.SetActive(connected);
            }

            // ================================================================================
            //  RESPONSIVE LAYOUT (1180 TO 1600 WIDE, 720 TO 960 HIGH)
            // ================================================================================

            void ApplyResponsiveLayout(bool force)
            {
                Vector2 sz = ParentRoot != null ? ParentRoot.rect.size : Vector2.zero;
                if (sz.x < 100f || sz.y < 100f)
                    sz = new Vector2(1280f, 720f);

                if (!force && Mathf.Abs(sz.x - _lastRootSize.x) < 1f && Mathf.Abs(sz.y - _lastRootSize.y) < 1f)
                    return;

                _lastRootSize = sz;

                float contentW = Mathf.Clamp(sz.x - SideMarginTotal, 600f, MaxContentWidth);
                _contentRt.sizeDelta = new Vector2(contentW, ContentHeight);

                // Keep the 640-high content centred on 4:3 tablets and scale down only if a screen is shorter.
                float scale = sz.y < ContentHeight ? Mathf.Max(0.5f, sz.y / ContentHeight) : 1f;
                _contentRt.localScale = new Vector3(scale, scale, 1f);

                // Three equal-width scheme cards with a 22-unit gap.
                float cardW = (contentW - CardGap * 2f) * (1f / 3f);
                for (int i = 0; i < _cards.Length; i++)
                {
                    RectTransform rt = _cards[i].Root;
                    rt.sizeDelta = new Vector2(cardW, CardHeight);
                    rt.anchoredPosition = new Vector2(i * (cardW + CardGap), -CardsTop);
                    FitSingleLine(_cards[i].SubLabel, cardW - 28f, 18, 14);
                }

                // Two equal columns inside the big settings card.
                float colW = (contentW - BigCardPadX * 2f - CenterGap) * 0.5f;
                float colH = BigCardHeight - BigCardPadY * 2f;
                _leftColRt.sizeDelta = new Vector2(colW, colH);
                _rightColRt.sizeDelta = new Vector2(colW, colH);

                float switchTextW = Mathf.Max(140f, colW - SwitchWidth - 14f);
                for (int i = 0; i < _switches.Length; i++)
                {
                    _switches[i].TextBox.sizeDelta = new Vector2(switchTextW, 0f);
                    FitSingleLine(_switches[i].SubLabel, switchTextW, 17, 13);
                }

                float sliderTrackW = Mathf.Clamp(colW - 256f, 180f, 380f);
                float sliderTextW = Mathf.Max(110f, colW - sliderTrackW - 92f);
                for (int i = 0; i < _sliders.Length; i++)
                {
                    _sliders[i].TextBox.sizeDelta = new Vector2(sliderTextW, 0f);
                    FitSingleLine(_sliders[i].SubLabel, sliderTextW, 17, 13);
                    _sliders[i].HitBox.sizeDelta = new Vector2(sliderTrackW + 24f, 64f);
                    _sliders[i].PercentBox.anchoredPosition = new Vector2(-(sliderTrackW + 26f), 0f);
                }

                float actionTextW = Mathf.Max(140f, colW - ActionBtnWidth - 16f);
                for (int i = 0; i < _actions.Length; i++)
                {
                    _actions[i].TextBox.sizeDelta = new Vector2(actionTextW, 0f);
                    FitSingleLine(_actions[i].SubLabel, actionTextW, 17, 13);
                }
            }

            static void FitSingleLine(Text label, float maxWidth, int maxSize, int minSize)
            {
                if (label == null) return;
                string text = label.text;
                Font font = label.font;
                if (font == null || string.IsNullOrEmpty(text) || maxWidth <= 10f)
                {
                    label.fontSize = maxSize;
                    return;
                }

                int size = maxSize;
                while (size > minSize && MeasureWidth(font, text, size) > maxWidth)
                    size--;
                label.fontSize = size;
            }

            static float MeasureWidth(Font font, string text, int size)
            {
                font.RequestCharactersInTexture(text, size, FontStyle.Normal);
                float total = 0f;
                CharacterInfo ci;
                for (int i = 0; i < text.Length; i++)
                {
                    total += (font.GetCharacterInfo(text[i], out ci, size, FontStyle.Normal) && ci.advance > 0)
                        ? (float)ci.advance
                        : size * 0.52f;
                }
                return total;
            }

            // ================================================================================
            //  SETTINGS SYNC & INTERACTIONS
            // ================================================================================

            void RefreshFromSettings(bool animateSwitches)
            {
                bool hasTilt = TiltSteer.Available;
                ControlScheme activeScheme = ControlSettings.Scheme;
                if (activeScheme == ControlScheme.Tilt && !hasTilt)
                    activeScheme = ControlScheme.Stick;

                for (int i = 0; i < _cards.Length; i++)
                {
                    SchemeCard card = _cards[i];
                    bool unavailable = card.Scheme == ControlScheme.Tilt && !hasTilt;
                    bool chosen = !unavailable && card.Scheme == activeScheme;

                    card.Group.alpha = unavailable ? 0.45f : 1f;
                    card.Button.interactable = !unavailable;
                    card.SelectedRim.enabled = chosen;
                    card.CheckBadge.SetActive(chosen);

                    string wantedSub = unavailable ? "This device has no tilt sensor" : card.DefaultSub;
                    if (card.SubLabel.text != wantedSub)
                    {
                        card.SubLabel.text = wantedSub;
                        FitSingleLine(card.SubLabel, card.Root.sizeDelta.x - 28f, 18, 14);
                    }
                }

                bool anySwitchMoving = false;
                for (int i = 0; i < _switches.Length; i++)
                {
                    SwitchRow sw = _switches[i];
                    float nextTarget = sw.Getter() ? 1f : 0f;
                    sw.Target = nextTarget;
                    if (!animateSwitches)
                    {
                        sw.Current = nextTarget;
                        ApplySwitchVisual(sw);
                    }
                    else if (Mathf.Abs(sw.Current - sw.Target) > 0.0001f)
                    {
                        anySwitchMoving = true;
                    }
                    _switches[i] = sw;
                }
                if (anySwitchMoving) _switchesAnimating = true;

                for (int i = 0; i < _sliders.Length; i++)
                    _sliders[i].Control.SetValue(_sliders[i].Getter());
            }

            static void ApplySwitchVisual(SwitchRow sw)
            {
                float t = sw.Current;
                float ease = t * t * (3f - 2f * t);
                sw.Track.color = Color.Lerp(SwitchOffColor, ControlArt.Amber, ease);
                sw.Knob.anchoredPosition = new Vector2(Mathf.Lerp(-SwitchTravel, SwitchTravel, ease), 0f);
            }

            void SelectScheme(ControlScheme scheme)
            {
                if (scheme == ControlScheme.Tilt && !TiltSteer.Available) return;
                AudioManager.Play(SfxId.Click);
                if (ControlSettings.Scheme != scheme)
                    ControlSettings.Scheme = scheme;
                RefreshFromSettings(animateSwitches: true);
            }

            void ToggleSwitch(int index)
            {
                if (index < 0 || index >= _switches.Length) return;
                AudioManager.Play(SfxId.Click);
                bool next = !_switches[index].Getter();
                _switches[index].Setter(next);
                RefreshFromSettings(animateSwitches: true);
            }

            void HandleSliderPreview(int index, float value01, bool dragging)
            {
                if (index < 0 || index >= _sliders.Length) return;
                SliderRow row = _sliders[index];
                row.PercentBox.gameObject.SetActive(dragging);
                if (dragging)
                {
                    int pct = ValueToPercent(value01, row.ShowButtonScalePercent);
                    row.PercentLabel.text = CachedPercent(pct);
                }
            }

            void HandleSliderCommit(int index, float value01)
            {
                if (index < 0 || index >= _sliders.Length) return;
                SliderRow row = _sliders[index];
                row.PercentBox.gameObject.SetActive(false);
                row.Setter(value01);
                RefreshFromSettings(animateSwitches: true);
            }

            void HandleResetAll()
            {
                ControlSettings.ResetAll();
                RefreshFromSettings(animateSwitches: true);
            }

            // ================================================================================
            //  LAYOUT EDITOR
            // ================================================================================

            void OpenLayoutEditor()
            {
                _editorOpen = true;
                _contentRt.gameObject.SetActive(false);   // the page would shine through the editor
                _editorRoot.gameObject.SetActive(true);
                _editorRoot.SetAsLastSibling();

                if (_editorPanel == null)
                    _editorPanel = ControlPanel.Create(_editorPanelHost, "LayoutPreview", true);

                VehicleType initial = ResolveInitialEditorVehicle();
                SelectEditorVehicle(initial, playSound: false);
            }

            void CloseLayoutEditor()
            {
                if (_editorOpen) CloseLayoutEditorImmediate();
            }

            void CloseLayoutEditorImmediate()
            {
                _editorOpen = false;
                if (_contentRt != null)
                    _contentRt.gameObject.SetActive(true);
                if (_editorRoot != null)
                    _editorRoot.gameObject.SetActive(false);
            }

            void SelectEditorVehicle(VehicleType vehicle, bool playSound)
            {
                if (playSound) AudioManager.Play(SfxId.Click);
                _editorVehicle = vehicle;

                for (int i = 0; i < _editorVehButtons.Length; i++)
                {
                    bool active = _editorVehButtons[i].Vehicle == vehicle;
                    _editorVehButtons[i].AmberFill.enabled = active;
                    _editorVehButtons[i].Label.color = active ? ControlArt.Dark : Color.white;
                }

                if (_editorPanel != null)
                    _editorPanel.SetVehicle(vehicle);
            }

            void HandleResetLayout()
            {
                ControlSettings.ResetLayout();
                if (_editorPanel != null)
                    _editorPanel.SetVehicle(_editorVehicle);
            }

            static VehicleType ResolveInitialEditorVehicle()
            {
                var dir = GameDirector.Instance;
                if (dir != null && dir.PlayerCar != null && Levels.All != null)
                {
                    int idx = dir.CurrentLevel;
                    if (idx >= 0 && idx < Levels.All.Length)
                    {
                        VehicleType v = Levels.All[idx].Vehicle;
                        return v == VehicleType.Speedboat ? VehicleType.Boat : v;
                    }
                }
                return VehicleType.Car;
            }

            // ================================================================================
            //  RECT HELPERS
            // ================================================================================

            static RectTransform CreateStretch(string name, Transform parent,
                                               float left, float bottom, float right, float top)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rt = (RectTransform)go.transform;
                StretchRect(rt, left, bottom, right, top);
                return rt;
            }

            static void StretchRect(RectTransform rt, float left, float bottom, float right, float top)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(left, bottom);
                rt.offsetMax = new Vector2(-right, -top);
            }

            static RectTransform CreateCenteredBox(string name, Transform parent, float w, float h)
            {
                return CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            }

            static RectTransform CreateTopBar(string name, Transform parent, float topY, float height)
            {
                return CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -topY), new Vector2(0f, height));
            }

            static RectTransform CreateRect(string name, Transform parent,
                                            Vector2 anchorMin, Vector2 anchorMax,
                                            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = anchorMin;
                rt.anchorMax = anchorMax;
                rt.pivot = pivot;
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = sizeDelta;
                return rt;
            }
        }

        // ================================================================================
        //  SLIDER INTERACTION (LIVE PREVIEW WHILE DRAGGING, SINGLE SAVE ON RELEASE)
        // ================================================================================

        sealed class SliderControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            const float CenterSnapRadius = 0.03f;

            RectTransform _track;
            Image _fill;
            RectTransform _knob;
            Action<float, bool> _onPreview;
            Action<float> _onCommit;

            float _value = 0.5f;
            bool _dragging;
            int _pointerId = -1;

            public void Bind(RectTransform track, Image fill, RectTransform knob,
                             Action<float, bool> onPreview, Action<float> onCommit)
            {
                _track = track;
                _fill = fill;
                _knob = knob;
                _onPreview = onPreview;
                _onCommit = onCommit;
                ApplyVisual();
            }

            public void SetValue(float value01)
            {
                if (_dragging) return;
                _value = Mathf.Clamp01(value01);
                ApplyVisual();
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_dragging) return;
                _dragging = true;
                _pointerId = eventData.pointerId;
                UpdateFromPointer(eventData);
                if (_onPreview != null) _onPreview(_value, true);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (!_dragging || eventData.pointerId != _pointerId) return;
                UpdateFromPointer(eventData);
                if (_onPreview != null) _onPreview(_value, true);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (!_dragging || eventData.pointerId != _pointerId) return;
                UpdateFromPointer(eventData);
                _dragging = false;
                _pointerId = -1;
                if (_onPreview != null) _onPreview(_value, false);
                if (_onCommit != null) _onCommit(_value);
            }

            void OnDisable()
            {
                if (!_dragging) return;
                _dragging = false;
                _pointerId = -1;
                if (_onPreview != null) _onPreview(_value, false);
            }

            void UpdateFromPointer(PointerEventData eventData)
            {
                if (_track == null) return;
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        _track, eventData.position, eventData.pressEventCamera, out local))
                    return;

                Rect r = _track.rect;
                if (r.width <= 1f) return;

                float t = Mathf.Clamp01((local.x - r.xMin) / r.width);
                if (Mathf.Abs(t - 0.5f) <= CenterSnapRadius)
                    t = 0.5f;

                _value = t;
                ApplyVisual();
            }

            void ApplyVisual()
            {
                if (_fill != null)
                {
                    RectTransform frt = _fill.rectTransform;
                    frt.anchorMin = Vector2.zero;
                    frt.anchorMax = new Vector2(_value, 1f);
                    frt.offsetMin = Vector2.zero;
                    frt.offsetMax = Vector2.zero;
                    _fill.enabled = _value > 0.005f;
                }
                if (_knob != null)
                {
                    _knob.anchorMin = new Vector2(_value, 0.5f);
                    _knob.anchorMax = new Vector2(_value, 0.5f);
                    _knob.anchoredPosition = Vector2.zero;
                }
            }
        }
    }
}
