using System;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class UIManager
    {
        // Top-left glass plate (position, lap, three live stars and race progress bar)
        RectTransform _topLeftPlate;
        RectTransform _posPunchRt;
        Text _posNumLabel, _posSuffixLabel, _posTotalLabel;
        Text _lapHeaderLabel, _lapLabel;

        RectTransform _liveStarsRoot;
        RectTransform[] _liveStarSlots;
        Image[] _liveStarOn;
        Image[] _liveStarOff;
        readonly int[] _liveStarStates = new int[3]; // 0 = pending, 1 = earned, 2 = missed
        LevelGoal _liveGoal;
        bool _liveStarsEnabled;

        RectTransform _battleHeartRt;
        Image _battleHeartIcon;

        RectTransform _raceProgressFillRt;
        Image _raceProgressFill;
        float _raceProgressShown;

        // Top-right glass plate (coins + clock + optional last lap) & pause button
        RectTransform _timerPlate, _timeValRt, _lastLapRt, _coinNumRt;
        Text _timeLabel, _lastLapLabel, _coinLabel;
        RectTransform _coinIconRt;
        Image _coinIcon;
        RectTransform _pauseButtonRt;
        bool _timerExpanded;

        // Ghost delta glass pill under the top-right plate
        RectTransform _ghostDeltaPlate;
        Text _ghostDeltaLabel;
        bool _ghostDeltaVisible;
        int _lastGhostDeltaCentis = int.MinValue;
        bool _lastGhostAhead;

        // Speedometer & optional desktop inner boost/reload arc
        const float SpeedBackScale = 1.12f;
        RectTransform _speedGauge;
        RectTransform _innerArcRoot;
        Image _speedFill, _boostFill;
        Text _speedLabel;

        // Primary & secondary held power-up slots + promotion slide proxy
        RectTransform _powerSlot, _powerIconRt, _powerNamePlate, _powerKeyHintPlate, _powerAmmoBadge;
        CanvasGroup _powerNameGroup;
        Image _powerTint, _powerSmile, _powerEmptyIcon, _powerIcon;
        Text _powerCaption, _powerLabel, _powerKeyHintLabel, _powerAmmoLabel;
        RectTransform _powerKeyDotsRoot;
        Image[] _powerKeyDots;
        Vector3 _powerSlotBaseScale = Vector3.one;
        RectTransform _effectPlate, _effectBar;
        Text _effectText;
        Image _effectSymbol;
        PowerUpType _shownEffect;
        bool _shownWarning;

        RectTransform _nextPowerSlot, _nextPowerIconRt, _nextPowerAmmoBadge;
        Image _nextPowerTint, _nextPowerIcon;
        Text _nextPowerAmmoLabel;

        RectTransform _promoteProxy, _promoteIconRt;
        Image _promoteTint, _promoteIcon;
        bool _promoteActive;
        float _promoteElapsed;
        PowerUpType _promoteTarget = PowerUpType.None;
        Vector2 _promoteFromPos;
        Vector2 _promoteToPos;
        float _promoteFromScale = SecondaryPowerSize / PrimaryPowerSize;
        float _promoteToScale = 1f;

        // Desktop-only Boost / Fire indicator sign beside the item slot
        RectTransform _desktopActionSign;
        Image _signTint, _signFill, _signSmile, _signMeterTrack, _signMeterFill, _signFireRing;
        Image _signFlameIcon, _signFireIcon;
        Text _signCaption;
        Shadow _signCaptionShadow;
        RectTransform _signKeyHintPlate;
        Text _signKeyHintLabel;
        RectTransform _signKeyDotsRoot;
        Image[] _signKeyDots;

        // Tank target frame (four amber corners around TankGun.Target)
        RectTransform _tankTargetFrame;
        RectTransform[] _tankCorners;
        CarController _lastTargetCar;
        Collider _lastTargetCollider;
        bool _tankTargetVisible;
        Vector2 _tankTargetPos;
        Vector2 _tankTargetSize;

        // Pre-race Duel & Cup card (left side during countdown, gone 1 s after GO)
        const float PreRaceCardRight = 418f;
        RectTransform _preRaceRoot;
        CanvasGroup _preRaceGroup;
        RectTransform _preRaceCupPlate;
        Text _preRaceCupNameLabel, _preRaceCupCountLabel;
        RectTransform _preRaceDuelPlate;
        RectTransform _preRacePortraitRt;
        RectTransform _preRacePortraitPicRt;
        RectTransform _preRacePortraitFallbackRt;
        Image _preRacePortraitFallback;
        Text _preRacePortraitInitial;
        Text _preRaceDuelNameLabel, _preRaceDuelHabitLabel, _preRaceDuelRewardLabel;
        bool _preRaceVisible;
        bool _preRaceClosing;
        float _preRaceHideDelay;
        float _preRaceFadeElapsed;

        // Stunt feed (top-centre, <= 420 units wide)
        RectTransform _stuntPlate;
        CanvasGroup _stuntGroup;
        Image _stuntMultFill, _stuntChainBar;
        RectTransform _stuntChainBarRt;
        Text _stuntNameLabel, _stuntPointsLabel, _stuntMultLabel;
        Shadow _stuntMultShadow;

        // Coaching hint pill (top-centre during countdown)
        RectTransform _hintPlate;
        Text _hintLabel;

        HudMinimap _minimap;
        TouchControls _touch;

        CarController _playerCar;
        PowerUpUser _playerPower;
        StuntTracker _playerStunt;
        TankGun _playerGun;
        RacerProgress _playerProgress;

        // Cached HUD values & animation timers (zero per-frame allocations)
        VehicleType _currentVehicle = VehicleType.Car;
        ControlDevice _lastHintDevice = ControlDevice.Keyboard;
        bool _usingTouchLayout;
        bool _itemPressShown;
        bool _battleMode;
        bool _finalLapShown;
        int _lastPos = -1;
        int _lastRacerCount = -1;
        int _lastLap = -1;
        int _lastTotalLaps = -1;
        int _lastTimeCentis = -1;
        float _lastLapShown = -1f;
        int _lastCoins = -1;
        int _lastSpeedKmh = -1;
        int _lastBattleHp = -1;
        int _lastBattleAlive = -1;
        int _lastBattleCentis = -1;
        bool _lastTankMode;

        float _posPunchTimer;
        float _coinPopTimer;
        float _speedArcDisplay;
        float _boostArcDisplay;

        float _stuntFeedTimer;
        float _stuntPopTimer;
        Vector2 _stuntBasePos;
        bool _stuntFeedActive;

        PowerUpType _lastHeldPower = PowerUpType.None;
        PowerUpType _lastNextPower = PowerUpType.None;
        bool _powerJustUsed;
        PowerUpType _rouletteTarget = PowerUpType.None;
        bool _rouletteActive;
        float _rouletteElapsed;
        float _rouletteNextTick;
        int _rouletteCursor;
        float _powerLandPopTimer;

        float _wrongWayCheckTimer;
        float _wrongWayTimer;
        bool _wrongWayVisible;

        const float PosPunchDuration = 0.36f;
        const float CoinPopDuration = 0.22f;
        const float RouletteDuration = 0.65f;
        const float PowerLandPopDuration = 0.22f;
        const float PromoteSlideDuration = 0.22f;
        const float PrimaryPowerSize = 98f;    // radius 49
        // Reserve space below both buttons for the key pill, its shadow and the 8% pickup bounce.
        const float KeyHintGap = 6f, KeyHintHeight = 26f;
        const float DesktopRowY = PrimaryPowerSize * .5f + KeyHintGap + KeyHintHeight + 29f;
        const float DesktopItemX = -108f, DesktopActionX = -224f;
        const float SecondaryPowerSize = 54f;  // radius 27
        const float SecondaryOffsetX = -50f;
        const float SecondaryOffsetY = 44f;
        const float TintScalePrimary = 49f / 78f;
        const float TintScaleSecondary = 27f / 78f;
        const float SmileScaleSecondary = 27f / 49f;
        const float TinyScaleSecondary = 27f / 31f;

        const float TimerPlateWidth = 268f;
        const float TimerCompactHeight = 54f;
        const float TimerExpandedHeight = 78f;
        const float SpeedArcSweep = 136f / 360f;
        const float SpeedArcStartRotZ = -22f;

        static readonly Color SoftWhiteHi = new Color(1f, 1f, 1f, 0.90f);
        static readonly Color SoftWhiteMid = new Color(1f, 1f, 1f, 0.72f);
        static readonly Color SoftWhiteLo = new Color(1f, 1f, 1f, 0.60f);
        static readonly Color EmptyBoxTint = new Color(1f, 1f, 1f, 0.45f);
        static readonly Color DotDimTint = new Color(1f, 1f, 1f, 0.34f);
        static readonly Color DividerWhite = new Color(1f, 1f, 1f, 0.18f);
        static readonly Color ProgressTrackColor = new Color(1f, 1f, 1f, 0.20f);
        static readonly Color StarPendingTint = new Color(1f, 1f, 1f, 0.72f);
        static readonly Color StarMissedTint = new Color(1f, 1f, 1f, 0.24f);
        static readonly Color IconShadowColor = new Color(0f, 0f, 0f, 0.45f);
        static readonly Color StuntNeutralPill = new Color(1f, 1f, 1f, 0.18f);

        static readonly PowerUpType[] RoulettePool =
        {
            PowerUpType.Turbo, PowerUpType.Shield, PowerUpType.Rocket, PowerUpType.Banana,
            PowerUpType.Oil, PowerUpType.Shockwave, PowerUpType.Freeze, PowerUpType.Magnet,
            PowerUpType.Giant, PowerUpType.Teleport, PowerUpType.Mine, PowerUpType.Tornado,
            PowerUpType.Ghost
        };

        void BuildHud(Transform root)
        {
            _hudPanel = UIFactory.Rect("HUD", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Tank targeting corners sit behind every HUD plate and control.
            BuildTankTargetFrame(_hudPanel);

            // 1. Top-left dark glass plate (292x66 at 26, 22): place, lap, stars, race progress line.
            BuildTopLeftPlate(_hudPanel);

            // 2. Top-right cluster: pause button (radius 31 at -58, -55), 268x54 plate (-102, 28),
            //    ghost delta pill and plateless minimap below.
            BuildTopRightCluster(_hudPanel);

            // 3. Bottom-centre speed arc (radius 74, middle 16 above bottom edge) + desktop inner boost arc.
            BuildSpeedGauge(_hudPanel);

            // 4. Primary + secondary held power-up slots + slide proxy + desktop boost/fire sign.
            BuildPowerSlots(_hudPanel);
            BuildDesktopActionSign(_hudPanel);
            BuildVehicleAction();
            var bottom = new Vector2(.5f, 0);
            _effectPlate = UIFactory.Rect("Power effect", _hudPanel, bottom, bottom,
                new Vector2(-141, 111), new Vector2(141, 157));
            Glass.Plate(_effectPlate, true);
            _effectPlate.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var icon = UIFactory.Rect("Icon", _effectPlate, Vector2.zero, Vector2.zero,
                new Vector2(12, 6), new Vector2(46, 40));
            _effectSymbol = icon.gameObject.AddComponent<Image>();
            var message = UIFactory.Rect("Message", _effectPlate, Vector2.zero, Vector2.one,
                new Vector2(47, 4), new Vector2(-12, 0));
            _effectText = Glass.Label("Effect", message, "", 19, Color.white, TextAnchor.MiddleCenter);
            _effectBar = UIFactory.Rect("Remaining", _effectPlate, Vector2.zero, Vector2.zero,
                new Vector2(26, 2), new Vector2(256, 5));
            _effectBar.pivot = new Vector2(0, .5f);
            _effectBar.anchoredPosition = new Vector2(26, 3.5f);
            _effectBar.gameObject.AddComponent<Image>().color = ControlArt.Amber;
            _effectPlate.gameObject.SetActive(false);

            // 5. Stunt messages under the top-centre (<= 420 units wide).
            BuildStuntFeed(_hudPanel);

            // 6. Pre-race Duel rival + Cup card on the left during countdown.
            BuildPreRaceCard(_hudPanel);

            // 7. Coaching hint glass pill (top-centre during countdown only).
            BuildHintPlate(_hudPanel);

            // 8. Touch driving controls (exact child name "TouchControls" under HUD).
            _touch = gameObject.AddComponent<TouchControls>();
            _touch.TrickPressed += UseTrick;
            _touch.BuildUI(_hudPanel);
            _touch.ItemPlaced = AfterItemPlaced;
        }

        void BuildTankTargetFrame(Transform parent)
        {
            _tankTargetFrame = UIFactory.Rect("TankTargetFrame", parent, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _tankTargetFrame.pivot = new Vector2(0.5f, 0.5f);
            _tankTargetFrame.sizeDelta = new Vector2(120f, 88f);

            _tankCorners = new RectTransform[4];
            Vector2[] anchors =
            {
                new Vector2(0f, 1f), // top-left
                new Vector2(1f, 1f), // top-right
                new Vector2(1f, 0f), // bottom-right
                new Vector2(0f, 0f)  // bottom-left
            };
            float[] rots = { 0f, -90f, 180f, 90f };

            for (int i = 0; i < 4; i++)
            {
                Image img = ControlArt.Image("Corner" + i, _tankTargetFrame, "corner", ControlArt.Amber);
                RectTransform rt = img.rectTransform;
                rt.anchorMin = anchors[i];
                rt.anchorMax = anchors[i];
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.localEulerAngles = new Vector3(0f, 0f, rots[i]);
                _tankCorners[i] = rt;
            }

            _tankTargetFrame.gameObject.SetActive(false);
            _tankTargetVisible = false;
        }

        void BuildTopLeftPlate(Transform parent)
        {
            _topLeftPlate = UIFactory.Rect("TopLeftPlate", parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _topLeftPlate.pivot = new Vector2(0f, 1f);
            _topLeftPlate.anchoredPosition = new Vector2(26f, -22f);
            _topLeftPlate.sizeDelta = new Vector2(292f, 66f);
            Glass.Plate(_topLeftPlate, false);

            // Place number (56, middle at x = 40) + suffix & /total next to it.
            _posPunchRt = UIFactory.Rect("PositionNum", _topLeftPlate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            _posPunchRt.pivot = new Vector2(0.5f, 0.5f);
            _posPunchRt.anchoredPosition = new Vector2(40f, 0f);
            _posPunchRt.sizeDelta = new Vector2(68f, 66f);
            _posNumLabel = Glass.Label("Text", _posPunchRt, "1", 56, Color.white, TextAnchor.MiddleCenter);

            var posSufRt = UIFactory.Rect("Suffix", _topLeftPlate, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, Vector2.zero);
            posSufRt.pivot = new Vector2(0f, 0f);
            posSufRt.anchoredPosition = new Vector2(68f, 32f);
            posSufRt.sizeDelta = new Vector2(34f, 26f);
            _posSuffixLabel = Glass.Label("Text", posSufRt, "st", 19, SoftWhiteHi, TextAnchor.LowerLeft);

            var posTotRt = UIFactory.Rect("Total", _topLeftPlate, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, Vector2.zero);
            posTotRt.pivot = new Vector2(0f, 0f);
            posTotRt.anchoredPosition = new Vector2(68f, 8f);
            posTotRt.sizeDelta = new Vector2(34f, 24f);
            _posTotalLabel = Glass.Label("Text", posTotRt, "/5", 18, SoftWhiteLo, TextAnchor.UpperLeft, true);

            // Thin vertical divider.
            BuildDivider(_topLeftPlate, new Vector2(102f, -33f), 38f);

            // Lap header + value.
            var lapHeadRt = UIFactory.Rect("LapHeader", _topLeftPlate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            lapHeadRt.pivot = new Vector2(0f, 1f);
            lapHeadRt.anchoredPosition = new Vector2(108f, -7f);
            lapHeadRt.sizeDelta = new Vector2(64f, 22f);
            _lapHeaderLabel = Glass.Label("Text", lapHeadRt, "Lap", 17, SoftWhiteLo, TextAnchor.MiddleCenter, true);

            var lapValRt = UIFactory.Rect("LapValue", _topLeftPlate, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, Vector2.zero);
            lapValRt.pivot = new Vector2(0f, 0f);
            lapValRt.anchoredPosition = new Vector2(108f, 8f);
            lapValRt.sizeDelta = new Vector2(64f, 32f);
            _lapLabel = Glass.Label("Text", lapValRt, "1/2", 24, Color.white, TextAnchor.MiddleCenter);

            // Three live stars in upper-right area of the plate.
            _liveStarsRoot = UIFactory.Rect("LiveStars", _topLeftPlate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _liveStarsRoot.pivot = new Vector2(0f, 1f);
            _liveStarsRoot.anchoredPosition = new Vector2(180f, -10f);
            _liveStarsRoot.sizeDelta = new Vector2(96f, 28f);

            _liveStarSlots = new RectTransform[3];
            _liveStarOn = new Image[3];
            _liveStarOff = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var slot = UIFactory.Rect("StarSlot" + i, _liveStarsRoot, new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                slot.sizeDelta = new Vector2(24f, 24f);
                slot.anchoredPosition = new Vector2((i - 1) * 30f, 0f);

                Image offImg = Glass.Icon("Off", slot, "star_off", 24f, StarPendingTint);
                Image onImg = Glass.Icon("On", slot, "star", 24f, Color.white);
                onImg.enabled = false;

                _liveStarSlots[i] = slot;
                _liveStarOn[i] = onImg;
                _liveStarOff[i] = offImg;
                _liveStarStates[i] = 0;
            }

            // Battle mode heart icon sits in place of the three stars.
            _battleHeartRt = UIFactory.Rect("BattleHeart", _topLeftPlate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _battleHeartRt.pivot = new Vector2(0.5f, 0.5f);
            _battleHeartRt.anchoredPosition = new Vector2(228f, -24f);
            _battleHeartRt.sizeDelta = new Vector2(26f, 26f);
            _battleHeartIcon = Glass.Icon("Icon", _battleHeartRt, "heart", 24f, ControlArt.Green);
            _battleHeartRt.gameObject.SetActive(false);

            // Thin race progress line in amber under the three stars (doubles as HP bar in Battle).
            var progRt = UIFactory.Rect("RaceProgress", _topLeftPlate, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, Vector2.zero);
            progRt.pivot = new Vector2(0f, 0.5f);
            progRt.anchoredPosition = new Vector2(186f, 15f);
            progRt.sizeDelta = new Vector2(84f, 5f);

            Image trackImg = ControlArt.Image("Track", progRt, "bar", ProgressTrackColor);
            StretchFill(trackImg.rectTransform);

            _raceProgressFill = ControlArt.Image("Fill", progRt, "bar", ControlArt.Amber);
            _raceProgressFillRt = _raceProgressFill.rectTransform;
            StretchFill(_raceProgressFillRt);
            _raceProgressFillRt.anchorMax = new Vector2(0f, 1f);
            _raceProgressFill.enabled = false;
        }

        void BuildTopRightCluster(Transform parent)
        {
            // Pause glass round button (radius 31, middle at -58, -55).
            Button pauseBtn = Glass.RoundButton("PauseBtn", parent, new Vector2(1f, 1f),
                new Vector2(-58f, -55f), 31f, "pause", TogglePause);
            _pauseButtonRt = pauseBtn != null ? (RectTransform)pauseBtn.transform : null;

            // Coins + clock plate (268x54, right edge at -102, top at 28; expands to 78 for Last lap).
            _timerPlate = UIFactory.Rect("TimerPlate", parent, new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            _timerPlate.pivot = new Vector2(1f, 1f);
            _timerPlate.anchoredPosition = new Vector2(-102f, -28f);
            _timerPlate.sizeDelta = new Vector2(TimerPlateWidth, TimerCompactHeight);
            Glass.Plate(_timerPlate, false);

            _coinIconRt = UIFactory.Rect("CoinIcon", _timerPlate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _coinIconRt.pivot = new Vector2(0.5f, 0.5f);
            _coinIconRt.anchoredPosition = new Vector2(28f, -27f);
            _coinIconRt.sizeDelta = new Vector2(26f, 26f);
            _coinIcon = Glass.Icon("Icon", _coinIconRt, "coin", 26f, Color.white);

            _coinNumRt = UIFactory.Rect("CoinCount", _timerPlate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _coinNumRt.pivot = new Vector2(0f, 0.5f);
            _coinNumRt.anchoredPosition = new Vector2(46f, -27f);
            _coinNumRt.sizeDelta = new Vector2(58f, 40f);
            _coinLabel = Glass.Label("Text", _coinNumRt, "0", 24, Color.white, TextAnchor.MiddleLeft);

            BuildDivider(_timerPlate, new Vector2(108f, -27f), 30f);

            _timeValRt = UIFactory.Rect("Clock", _timerPlate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _timeValRt.pivot = new Vector2(0f, 0.5f);
            _timeValRt.anchoredPosition = new Vector2(116f, -27f);
            _timeValRt.sizeDelta = new Vector2(138f, 40f);
            _timeLabel = Glass.Label("Text", _timeValRt, "0:00.00", 26, Color.white, TextAnchor.MiddleRight);

            _lastLapRt = UIFactory.Rect("LastLap", _timerPlate, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _lastLapRt.pivot = new Vector2(0f, 0.5f);
            _lastLapRt.anchoredPosition = new Vector2(116f, -60f);
            _lastLapRt.sizeDelta = new Vector2(138f, 22f);
            _lastLapLabel = Glass.Label("Text", _lastLapRt, "", 17, SoftWhiteLo, TextAnchor.MiddleRight, true);
            _lastLapRt.gameObject.SetActive(false);
            _timerExpanded = false;

            // Ghost difference glass pill under the time plate.
            _ghostDeltaPlate = UIFactory.Rect("GhostDelta", parent, new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            _ghostDeltaPlate.pivot = new Vector2(1f, 1f);
            _ghostDeltaPlate.anchoredPosition = new Vector2(-102f, -90f);
            _ghostDeltaPlate.sizeDelta = new Vector2(116f, 34f);
            Glass.Plate(_ghostDeltaPlate, true);
            _ghostDeltaLabel = Glass.Label("Text", _ghostDeltaPlate, "-0.00", 19, ControlArt.Green, TextAnchor.MiddleCenter);
            _ghostDeltaPlate.gameObject.SetActive(false);

            // Plateless minimap under the top-right cluster.
            _minimap = gameObject.AddComponent<HudMinimap>();
            _minimap.Build(parent, new Vector2(-26f, -98f), new Vector2(168f, 136f));
        }

        static void BuildDivider(Transform parent, Vector2 topLeftPos, float height)
        {
            var divRt = UIFactory.Rect("Divider", parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            divRt.pivot = new Vector2(0.5f, 0.5f);
            divRt.anchoredPosition = topLeftPos;
            divRt.sizeDelta = new Vector2(1.5f, height);
            var img = divRt.gameObject.AddComponent<Image>();
            img.color = DividerWhite;
            img.raycastTarget = false;
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void BuildSpeedGauge(Transform parent)
        {
            // Middle bottom, arc centre 16 units over the bottom edge.
            _speedGauge = UIFactory.Rect("SpeedGauge", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, Vector2.zero);
            _speedGauge.pivot = new Vector2(0.5f, 0.5f);
            _speedGauge.anchoredPosition = new Vector2(0f, 16f);
            _speedGauge.sizeDelta = ControlArt.Size("speed_track");

            // The same dark glass as the buttons, so that the number can be read on snow and clouds too.
            Image back = ControlArt.Image("Back", _speedGauge, "btn_big", Color.white);
            back.rectTransform.localScale = new Vector3(SpeedBackScale, SpeedBackScale, 1f);

            CreateSpeedArc("SpeedTrack", _speedGauge, "speed_track", Color.white, SpeedArcSweep, 1f);
            _speedFill = CreateSpeedArc("SpeedFill", _speedGauge, "speed_fill", Color.white, 0f, 1f);
            CreateSpeedArc("SpeedRail", _speedGauge, "speed_rail", Color.white, SpeedArcSweep, 1f);

            // Second thin inner arc for boost (or tank reload) when screen buttons are hidden.
            _innerArcRoot = UIFactory.Rect("InnerArc", _speedGauge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _innerArcRoot.sizeDelta = ControlArt.Size("meter_track");
            CreateSpeedArc("InnerTrack", _innerArcRoot, "meter_track", Color.white, SpeedArcSweep, 1.04f);
            _boostFill = CreateSpeedArc("InnerFill", _innerArcRoot, "meter_fill", Color.white, 0f, 1.04f);

            var spdNumRt = UIFactory.Rect("SpeedNum", _speedGauge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            spdNumRt.pivot = new Vector2(0.5f, 0.5f);
            spdNumRt.anchoredPosition = new Vector2(0f, 26f);
            spdNumRt.sizeDelta = new Vector2(124f, 56f);
            _speedLabel = Glass.Label("Text", spdNumRt, "0", 47, Color.white, TextAnchor.MiddleCenter);
        }

        static Image CreateSpeedArc(string name, Transform parent, string spriteName, Color color,
                                    float fillAmount, float scale)
        {
            Image img = ControlArt.Image(name, parent, spriteName, color);
            img.rectTransform.localEulerAngles = new Vector3(0f, 0f, SpeedArcStartRotZ);
            if (Mathf.Abs(scale - 1f) > 0.001f)
                img.rectTransform.localScale = new Vector3(scale, scale, 1f);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Left;
            img.fillClockwise = true;
            img.fillAmount = fillAmount;
            return img;
        }

        void BuildPowerSlots(Transform parent)
        {
            // Secondary held slot (radius 27, small glass disc).
            _nextPowerSlot = UIFactory.Rect("NextPowerSlot", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _nextPowerSlot.pivot = new Vector2(0.5f, 0.5f);
            _nextPowerSlot.sizeDelta = new Vector2(SecondaryPowerSize, SecondaryPowerSize);
            _nextPowerSlot.anchoredPosition = new Vector2(-134f, 128f);

            Image nextBase = ControlArt.Image("Base", _nextPowerSlot, "btn_tiny", Color.white);
            nextBase.rectTransform.localScale = new Vector3(TinyScaleSecondary, TinyScaleSecondary, 1f);

            _nextPowerTint = ControlArt.Image("Tint", _nextPowerSlot, "tint", ControlArt.Violet);
            _nextPowerTint.rectTransform.localScale = new Vector3(TintScaleSecondary, TintScaleSecondary, 1f);

            Image nextSmile = ControlArt.Image("Smile", _nextPowerSlot, "smile_small", ControlArt.Violet);
            nextSmile.rectTransform.localScale = new Vector3(SmileScaleSecondary, SmileScaleSecondary, 1f);

            _nextPowerIconRt = UIFactory.Rect("Icon", _nextPowerSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _nextPowerIconRt.sizeDelta = new Vector2(28f, 28f);
            _nextPowerIcon = _nextPowerIconRt.gameObject.AddComponent<Image>();
            _nextPowerIcon.preserveAspect = true;
            _nextPowerIcon.raycastTarget = false;
            var nextSh = _nextPowerIconRt.gameObject.AddComponent<Shadow>();
            nextSh.effectColor = IconShadowColor;
            nextSh.effectDistance = new Vector2(0f, -1.5f);

            _nextPowerAmmoBadge = BuildRoundsBadge("AmmoBadge", _nextPowerSlot, new Vector2(18f, 18f),
                new Vector2(38f, 24f), 16, out _nextPowerAmmoLabel);
            _nextPowerSlot.gameObject.SetActive(false);

            // Primary slot (exact name "PowerSlot" directly under HUD, child "KeyHint" for PromoShot).
            _powerSlot = UIFactory.Rect("PowerSlot", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _powerSlot.pivot = new Vector2(0.5f, 0.5f);
            _powerSlot.sizeDelta = new Vector2(PrimaryPowerSize, PrimaryPowerSize);
            _powerSlot.anchoredPosition = new Vector2(DesktopItemX, DesktopRowY);

            ControlArt.Image("Base", _powerSlot, "btn_small", Color.white);

            _powerTint = ControlArt.Image("Tint", _powerSlot, "tint", ControlArt.Violet);
            _powerTint.rectTransform.localScale = new Vector3(TintScalePrimary, TintScalePrimary, 1f);
            _powerTint.enabled = false;

            _powerSmile = ControlArt.Image("Smile", _powerSlot, "smile_small", ControlArt.Violet);

            // Dimmed empty box icon (45% alpha).
            var emptyHost = UIFactory.Rect("EmptyBoxHost", _powerSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            emptyHost.anchoredPosition = new Vector2(0f, 10f);
            emptyHost.sizeDelta = new Vector2(44f, 44f);
            _powerEmptyIcon = Glass.Icon("EmptyBox", emptyHost, "box", 40f, EmptyBoxTint);

            // Held item picture (52 units).
            _powerIconRt = UIFactory.Rect("PowerIcon", _powerSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _powerIconRt.anchoredPosition = new Vector2(0f, 10f);
            _powerIconRt.sizeDelta = new Vector2(52f, 52f);
            _powerIcon = _powerIconRt.gameObject.AddComponent<Image>();
            _powerIcon.raycastTarget = false;
            _powerIcon.preserveAspect = true;
            _powerIcon.enabled = false;
            var iconShadow = _powerIconRt.gameObject.AddComponent<Shadow>();
            iconShadow.effectColor = IconShadowColor;
            iconShadow.effectDistance = new Vector2(0f, -2f);

            // Word "Item" in Baloo (19, 60% alpha when empty).
            var capHost = UIFactory.Rect("CaptionHost", _powerSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            capHost.anchoredPosition = new Vector2(0f, -25f);
            capHost.sizeDelta = new Vector2(88f, 24f);
            _powerCaption = Glass.Label("Caption", capHost, "Item", 19, SoftWhiteLo, TextAnchor.MiddleCenter);

            _powerAmmoBadge = BuildRoundsBadge("AmmoBadge", _powerSlot, new Vector2(34f, 34f),
                new Vector2(44f, 26f), 18, out _powerAmmoLabel);

            // Exact child name "KeyHint" under "PowerSlot" (required by PromoShot).
            _powerKeyHintPlate = BuildKeyHintPill("KeyHint", _powerSlot, "Shift",
                out _powerKeyHintLabel, out _powerKeyDotsRoot, out _powerKeyDots);

            // Keep the resolved item name visible until it is used.
            _powerNamePlate = UIFactory.Rect("PowerName", _powerSlot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            _powerNamePlate.pivot = new Vector2(1f, 0.5f);
            _powerNamePlate.anchoredPosition = new Vector2(-10f, 0f);
            _powerNamePlate.sizeDelta = new Vector2(124f, 32f);
            Glass.Plate(_powerNamePlate, true);
            _powerNameGroup = _powerNamePlate.gameObject.AddComponent<CanvasGroup>();
            _powerNameGroup.blocksRaycasts = false;
            _powerNameGroup.interactable = false;
            _powerLabel = Glass.Label("Text", _powerNamePlate, "", 18, Color.white, TextAnchor.MiddleCenter);
            _powerNamePlate.gameObject.SetActive(false);

            // Promotion slide proxy: glides visually from _nextPowerSlot into _powerSlot.
            _promoteProxy = UIFactory.Rect("PowerPromoteProxy", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _promoteProxy.pivot = new Vector2(0.5f, 0.5f);
            _promoteProxy.sizeDelta = new Vector2(PrimaryPowerSize, PrimaryPowerSize);
            ControlArt.Image("Base", _promoteProxy, "btn_small", Color.white);
            _promoteTint = ControlArt.Image("Tint", _promoteProxy, "tint", ControlArt.Violet);
            _promoteTint.rectTransform.localScale = new Vector3(TintScalePrimary, TintScalePrimary, 1f);
            ControlArt.Image("Smile", _promoteProxy, "smile_small", ControlArt.Violet);
            _promoteIconRt = UIFactory.Rect("Icon", _promoteProxy, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _promoteIconRt.anchoredPosition = new Vector2(0f, 10f);
            _promoteIconRt.sizeDelta = new Vector2(52f, 52f);
            _promoteIcon = _promoteIconRt.gameObject.AddComponent<Image>();
            _promoteIcon.preserveAspect = true;
            _promoteIcon.raycastTarget = false;
            _promoteProxy.gameObject.SetActive(false);
        }

        static RectTransform BuildRoundsBadge(string name, Transform parent, Vector2 pos, Vector2 size,
                                              int fontSize, out Text label)
        {
            var rt = UIFactory.Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image bg = ControlArt.Image("Bg", rt, "slab", ControlArt.Red);
            StretchFill(bg.rectTransform);
            label = Glass.Label("Text", rt, "x5", fontSize, Color.white, TextAnchor.MiddleCenter);
            rt.gameObject.SetActive(false);
            return rt;
        }

        static RectTransform BuildKeyHintPill(string name, Transform parent, string defaultKey,
                                              out Text label, out RectTransform dotsRoot, out Image[] dots)
        {
            var pill = UIFactory.Rect(name, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, Vector2.zero);
            pill.pivot = new Vector2(0.5f, 1f);
            pill.anchoredPosition = new Vector2(0f, -KeyHintGap);
            pill.sizeDelta = new Vector2(74f, KeyHintHeight);
            Glass.Plate(pill, true);

            label = Glass.Label("Text", pill, defaultKey, 16, Color.white, TextAnchor.MiddleCenter, true);

            // Controller face-button diamond: 0 = top, 1 = right, 2 = bottom, 3 = left.
            dotsRoot = UIFactory.Rect("PadDots", pill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            dotsRoot.sizeDelta = new Vector2(28f, 22f);

            dots = new Image[4];
            Vector2[] offsets =
            {
                new Vector2(0f, 6.5f),   // top (North)
                new Vector2(7.5f, 0f),   // right (East)
                new Vector2(0f, -6.5f),  // bottom (South)
                new Vector2(-7.5f, 0f)   // left (West)
            };
            for (int i = 0; i < 4; i++)
            {
                Image d = ControlArt.Image("Dot" + i, dotsRoot, "disc", DotDimTint);
                d.rectTransform.anchoredPosition = offsets[i];
                d.rectTransform.localScale = new Vector3(0.20f, 0.20f, 1f);
                dots[i] = d;
            }
            dotsRoot.gameObject.SetActive(false);
            return pill;
        }

        void BuildDesktopActionSign(Transform parent)
        {
            // Shown only when screen buttons are hidden. Tanks use Fire with a reload ring.
            _desktopActionSign = UIFactory.Rect("DesktopActionSign", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _desktopActionSign.pivot = new Vector2(0.5f, 0.5f);
            _desktopActionSign.anchoredPosition = new Vector2(DesktopActionX, DesktopRowY);
            _desktopActionSign.sizeDelta = new Vector2(PrimaryPowerSize, PrimaryPowerSize);

            ControlArt.Image("Base", _desktopActionSign, "btn_small", Color.white);

            _signTint = ControlArt.Image("Tint", _desktopActionSign, "tint", ControlArt.Amber);
            _signTint.rectTransform.localScale = new Vector3(TintScalePrimary, TintScalePrimary, 1f);

            _signFill = ControlArt.Image("Fill", _desktopActionSign, "fill", ControlArt.Amber);
            _signFill.rectTransform.localScale = new Vector3(TintScalePrimary, TintScalePrimary, 1f);
            _signFill.enabled = false;

            _signSmile = ControlArt.Image("Smile", _desktopActionSign, "smile_small", ControlArt.Amber);

            _signMeterTrack = ControlArt.Image("MeterTrack", _desktopActionSign, "meter_track", Color.white);
            _signMeterFill = ControlArt.Image("MeterFill", _desktopActionSign, "meter_fill", ControlArt.Amber);
            _signMeterFill.type = Image.Type.Filled;
            _signMeterFill.fillMethod = Image.FillMethod.Radial360;
            _signMeterFill.fillOrigin = (int)Image.Origin360.Top;
            _signMeterFill.fillClockwise = true;
            _signMeterFill.fillAmount = 0f;

            _signFireRing = ControlArt.Image("FireRing", _desktopActionSign, "fire_ring", ControlArt.Amber);
            _signFireRing.rectTransform.localScale = new Vector3(55f / 78f, 55f / 78f, 1f);
            _signFireRing.type = Image.Type.Filled;
            _signFireRing.fillMethod = Image.FillMethod.Radial360;
            _signFireRing.fillOrigin = (int)Image.Origin360.Top;
            _signFireRing.fillClockwise = true;
            _signFireRing.fillAmount = 1f;
            _signFireRing.enabled = false;

            var iconHost = UIFactory.Rect("IconHost", _desktopActionSign, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            iconHost.anchoredPosition = new Vector2(0f, 10f);
            iconHost.sizeDelta = new Vector2(44f, 44f);
            _signFlameIcon = Glass.Icon("Flame", iconHost, "flame", 38f, Color.white);
            _signFireIcon = Glass.Icon("Fire", iconHost, "fire", 40f, Color.white);
            _signFireIcon.enabled = false;

            var capHost = UIFactory.Rect("CaptionHost", _desktopActionSign, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            capHost.anchoredPosition = new Vector2(0f, -25f);
            capHost.sizeDelta = new Vector2(88f, 24f);
            _signCaption = Glass.Label("Caption", capHost, "Boost", 19, Color.white, TextAnchor.MiddleCenter);
            _signCaptionShadow = _signCaption != null ? _signCaption.GetComponent<Shadow>() : null;

            _signKeyHintPlate = BuildKeyHintPill("KeyHint", _desktopActionSign, "E",
                out _signKeyHintLabel, out _signKeyDotsRoot, out _signKeyDots);
        }

        void BuildStuntFeed(Transform parent)
        {
            _stuntBasePos = new Vector2(0f, -96f);
            _stuntPlate = UIFactory.Rect("StuntFeed", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            _stuntPlate.pivot = new Vector2(0.5f, 1f);
            _stuntPlate.anchoredPosition = _stuntBasePos;
            _stuntPlate.sizeDelta = new Vector2(368f, 64f); // strictly <= 420 units wide
            Glass.Plate(_stuntPlate, false);

            _stuntGroup = _stuntPlate.gameObject.AddComponent<CanvasGroup>();
            _stuntGroup.blocksRaycasts = false;
            _stuntGroup.interactable = false;

            var nameRt = UIFactory.Rect("StuntName", _stuntPlate, new Vector2(0.05f, 0.46f), new Vector2(0.73f, 0.92f),
                Vector2.zero, Vector2.zero);
            _stuntNameLabel = Glass.Label("Text", nameRt, "", 22, Color.white, TextAnchor.MiddleLeft);

            var ptsRt = UIFactory.Rect("StuntPoints", _stuntPlate, new Vector2(0.05f, 0.14f), new Vector2(0.73f, 0.48f),
                Vector2.zero, Vector2.zero);
            _stuntPointsLabel = Glass.Label("Text", ptsRt, "", 17, SoftWhiteMid, TextAnchor.MiddleLeft, true);

            var multRt = UIFactory.Rect("StuntMult", _stuntPlate, new Vector2(0.76f, 0.20f), new Vector2(0.95f, 0.84f),
                Vector2.zero, Vector2.zero);
            _stuntMultFill = ControlArt.Image("Bg", multRt, "slab", ControlArt.Amber);
            StretchFill(_stuntMultFill.rectTransform);
            _stuntMultLabel = Glass.Label("Text", multRt, "x1", 22, ControlArt.Dark, TextAnchor.MiddleCenter);
            _stuntMultShadow = _stuntMultLabel != null ? _stuntMultLabel.GetComponent<Shadow>() : null;

            // Thin chain timer bar along the bottom inside the plate.
            var barHost = UIFactory.Rect("ChainBarHost", _stuntPlate, new Vector2(0.05f, 0.07f), new Vector2(0.95f, 0.14f),
                Vector2.zero, Vector2.zero);
            Image barTrack = ControlArt.Image("Track", barHost, "bar", ProgressTrackColor);
            StretchFill(barTrack.rectTransform);

            _stuntChainBar = ControlArt.Image("Fill", barHost, "bar", ControlArt.Amber);
            _stuntChainBarRt = _stuntChainBar.rectTransform;
            StretchFill(_stuntChainBarRt);
            _stuntChainBarRt.anchorMax = new Vector2(0f, 1f);
            _stuntChainBar.enabled = false;

            _stuntPlate.gameObject.SetActive(false);
            _stuntFeedActive = false;
        }

        void BuildPreRaceCard(Transform parent)
        {
            _preRaceRoot = UIFactory.Rect("PreRaceCard", parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _preRaceRoot.pivot = new Vector2(0f, 1f);
            _preRaceRoot.anchoredPosition = new Vector2(26f, -102f);
            _preRaceRoot.sizeDelta = new Vector2(PreRaceCardRight - 26f, 192f);
            _preRaceGroup = _preRaceRoot.gameObject.AddComponent<CanvasGroup>();
            _preRaceGroup.blocksRaycasts = false;
            _preRaceGroup.interactable = false;

            // Optional Cup strip at top of pre-race card (e.g. "Meadow Cup" | "Race 2 of 4").
            _preRaceCupPlate = UIFactory.Rect("CupBanner", _preRaceRoot, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _preRaceCupPlate.pivot = new Vector2(0f, 1f);
            _preRaceCupPlate.anchoredPosition = Vector2.zero;
            _preRaceCupPlate.sizeDelta = new Vector2(392f, 42f);
            Glass.Plate(_preRaceCupPlate, false);

            Image cupBar = ControlArt.Image("Accent", _preRaceCupPlate, "bar", ControlArt.Amber);
            var cupBarRt = cupBar.rectTransform;
            cupBarRt.anchorMin = new Vector2(0f, 0.5f);
            cupBarRt.anchorMax = new Vector2(0f, 0.5f);
            cupBarRt.pivot = new Vector2(0f, 0.5f);
            cupBarRt.anchoredPosition = new Vector2(12f, 0f);
            cupBarRt.sizeDelta = new Vector2(4f, 22f);

            var cupLeftRt = UIFactory.Rect("CupName", _preRaceCupPlate, new Vector2(0f, 0f), new Vector2(0.62f, 1f),
                new Vector2(24f, 0f), Vector2.zero);
            _preRaceCupNameLabel = Glass.Label("Text", cupLeftRt, "", 20, Color.white, TextAnchor.MiddleLeft);
            var cupRightRt = UIFactory.Rect("CupRace", _preRaceCupPlate, new Vector2(0.60f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(-16f, 0f));
            _preRaceCupCountLabel = Glass.Label("Text", cupRightRt, "", 18, ControlArt.Amber, TextAnchor.MiddleRight, true);
            _preRaceCupPlate.gameObject.SetActive(false);

            // Duel rival dark glass card.
            _preRaceDuelPlate = UIFactory.Rect("DuelCard", _preRaceRoot, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _preRaceDuelPlate.pivot = new Vector2(0f, 1f);
            _preRaceDuelPlate.anchoredPosition = new Vector2(0f, -50f);
            _preRaceDuelPlate.sizeDelta = new Vector2(392f, 136f);
            Glass.Plate(_preRaceDuelPlate, false);

            _preRacePortraitRt = UIFactory.Rect("Portrait", _preRaceDuelPlate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            _preRacePortraitRt.pivot = new Vector2(0f, 0.5f);
            _preRacePortraitRt.anchoredPosition = new Vector2(14f, 0f);
            _preRacePortraitRt.sizeDelta = new Vector2(90f, 90f);

            _preRacePortraitFallbackRt = UIFactory.Rect("Fallback", _preRacePortraitRt, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            _preRacePortraitFallback = UiKit.Plate(_preRacePortraitFallbackRt, UiKit.Sky, 14f, false);
            _preRacePortraitInitial = Glass.Label("Initial", _preRacePortraitFallbackRt, "N", 42, Color.white,
                TextAnchor.MiddleCenter);

            var nameRt = UIFactory.Rect("Name", _preRaceDuelPlate, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(118f, -40f), new Vector2(-14f, -10f));
            _preRaceDuelNameLabel = Glass.Label("Text", nameRt, "", 23, Color.white, TextAnchor.MiddleLeft);

            var habitRt = UIFactory.Rect("Habit", _preRaceDuelPlate, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(118f, 38f), new Vector2(-14f, -42f));
            _preRaceDuelHabitLabel = Glass.Label("Text", habitRt, "", 17, SoftWhiteMid, TextAnchor.UpperLeft, true);
            _preRaceDuelHabitLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _preRaceDuelHabitLabel.verticalOverflow = VerticalWrapMode.Overflow;
            _preRaceDuelHabitLabel.lineSpacing = 0.80f;

            var rewardRow = UIFactory.Rect("RewardRow", _preRaceDuelPlate, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(118f, 10f), new Vector2(-14f, 36f));
            var rwCoinRt = UIFactory.Rect("Coin", rewardRow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            rwCoinRt.pivot = new Vector2(0f, 0.5f);
            rwCoinRt.anchoredPosition = Vector2.zero;
            rwCoinRt.sizeDelta = new Vector2(22f, 22f);
            Glass.Icon("Icon", rwCoinRt, "coin", 22f, Color.white);
            var rwTextRt = UIFactory.Rect("TextHolder", rewardRow, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(28f, 0f), Vector2.zero);
            _preRaceDuelRewardLabel = Glass.Label("Text", rwTextRt, "", 18, ControlArt.Amber, TextAnchor.MiddleLeft);

            _preRaceRoot.gameObject.SetActive(false);
        }

        void BuildHintPlate(Transform parent)
        {
            _hintPlate = UIFactory.Rect("HintPlate", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            _hintPlate.pivot = new Vector2(0.5f, 1f);
            _hintPlate.anchoredPosition = new Vector2(0f, -96f);
            _hintPlate.sizeDelta = new Vector2(540f, 44f);
            Glass.Plate(_hintPlate, true);

            var hintTextRt = UIFactory.Rect("HintText", _hintPlate, Vector2.zero, Vector2.one,
                new Vector2(20f, 6f), new Vector2(-20f, -4f));
            _hintLabel = Glass.Label("Text", hintTextRt, "", 18, Color.white, TextAnchor.MiddleCenter, true);

            Image hintBar = ControlArt.Image("Accent", _hintPlate, "bar", ControlArt.Amber);
            var barRt = hintBar.rectTransform;
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.pivot = new Vector2(0.5f, 0.5f);
            barRt.anchoredPosition = new Vector2(0f, 5f);
            barRt.sizeDelta = new Vector2(54f, 3f);

            _hintPlate.gameObject.SetActive(false);
        }

        /// <summary>
        /// Places HUD elements for touch (item slot placed by TouchControls, no key signs, no inner
        /// speed arc) vs keyboard/controller (item and boost/fire signs on a shared baseline, inner
        /// boost/reload arc inside the speed gauge).
        /// </summary>
        void ApplyHudLayout(bool touchLayout)
        {
            _usingTouchLayout = touchLayout;
            if (_touch != null) _touch.SetVisible(touchLayout);
            if (_innerArcRoot != null) _innerArcRoot.gameObject.SetActive(!touchLayout);
            if (_desktopActionSign != null) _desktopActionSign.gameObject.SetActive(!touchLayout);

            if (touchLayout)
            {
                if (_powerSlot != null)
                {
                    _powerSlot.sizeDelta = new Vector2(PrimaryPowerSize, PrimaryPowerSize);
                    _powerSlot.localScale = Vector3.one;
                }
                if (_nextPowerSlot != null)
                {
                    _nextPowerSlot.sizeDelta = new Vector2(SecondaryPowerSize, SecondaryPowerSize);
                    _nextPowerSlot.localScale = Vector3.one;
                }
                if (_touch != null && _powerSlot != null)
                    _touch.PlaceItemSlot(_powerSlot, _nextPowerSlot);

                AfterItemPlaced();

                if (_powerKeyHintPlate != null) _powerKeyHintPlate.gameObject.SetActive(false);
            }
            else
            {
                // Keep the queued item aligned with the primary slot after switching devices.
                if (_powerSlot != null)
                {
                    UIFactory.SetAnchor(_powerSlot, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                        new Vector2(DesktopItemX, DesktopRowY), new Vector2(PrimaryPowerSize, PrimaryPowerSize));
                    _powerSlot.localScale = Vector3.one;
                }
                if (_nextPowerSlot != null)
                {
                    UIFactory.SetAnchor(_nextPowerSlot, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                        new Vector2(DesktopItemX + SecondaryOffsetX, DesktopRowY + SecondaryOffsetY),
                        new Vector2(SecondaryPowerSize, SecondaryPowerSize));
                    _nextPowerSlot.localScale = Vector3.one;
                }
                _powerSlotBaseScale = Vector3.one;
                PlaceItemRoundsBadge(false);

                if (_promoteProxy != null)
                {
                    _promoteProxy.anchorMin = new Vector2(1f, 0f);
                    _promoteProxy.anchorMax = new Vector2(1f, 0f);
                }

                // Place the item name pill above the item slot so it never collides with Boost/Fire.
                if (_powerNamePlate != null)
                {
                    UIFactory.SetAnchor(_powerNamePlate, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
                        new Vector2(0f, 10f), new Vector2(_powerNamePlate.sizeDelta.x, 32f));
                }

                if (_powerKeyHintPlate != null) _powerKeyHintPlate.gameObject.SetActive(true);
                RefreshDesktopActionSignVisuals();
                RefreshDesktopKeyHints();
            }
        }

        void AfterItemPlaced()
        {
            if (!_usingTouchLayout) return;

            _powerSlotBaseScale = _powerSlot != null ? _powerSlot.localScale : Vector3.one;

            if (_promoteProxy != null && _powerSlot != null)
            {
                _promoteProxy.anchorMin = _powerSlot.anchorMin;
                _promoteProxy.anchorMax = _powerSlot.anchorMax;
            }

            // Place the item name pill toward the screen centre so it stays clear of edges.
            if (_powerNamePlate != null && _powerSlot != null)
            {
                bool onLeftSide = _powerSlot.anchorMin.x < 0.5f;
                // The next item sits at the upper outer corner, so the rounds badge takes the other one.
                PlaceItemRoundsBadge(onLeftSide);
                if (onLeftSide)
                    UIFactory.SetAnchor(_powerNamePlate, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(10f, 0f), new Vector2(_powerNamePlate.sizeDelta.x, 32f));
                else
                    UIFactory.SetAnchor(_powerNamePlate, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-10f, 0f), new Vector2(_powerNamePlate.sizeDelta.x, 32f));
            }
        }

        void PlaceItemRoundsBadge(bool onLeftSide)
        {
            if (_powerAmmoBadge != null)
                _powerAmmoBadge.anchoredPosition = new Vector2(onLeftSide ? -34f : 34f, 34f);
        }

        void RefreshDesktopActionSignVisuals()
        {
            bool tank = _currentVehicle == VehicleType.Tank || _playerGun != null;
            if (_signMeterTrack != null) _signMeterTrack.enabled = !tank;
            if (_signMeterFill != null) _signMeterFill.enabled = !tank;
            if (_signFireRing != null) _signFireRing.enabled = tank;
            if (_signFlameIcon != null) _signFlameIcon.enabled = !tank;
            if (_signFireIcon != null) _signFireIcon.enabled = tank;
            if (_signCaption != null) _signCaption.text = tank ? "Fire" : "Boost";
            if (_signTint != null) _signTint.color = tank ? ControlArt.Red : ControlArt.Amber;
            if (_signSmile != null) _signSmile.color = tank ? ControlArt.Red : ControlArt.Amber;
            if (tank && _signFill != null) _signFill.enabled = false;
        }

        void RefreshDesktopKeyHints()
        {
            bool pad = ControlDevices.Last == ControlDevice.Controller;
            bool tank = _currentVehicle == VehicleType.Tank || _playerGun != null;

            // Item slot hint: Shift on keyboard, left face button (index 3) on controller.
            if (_powerKeyHintLabel != null)
            {
                _powerKeyHintLabel.gameObject.SetActive(!pad);
                if (!pad) _powerKeyHintLabel.text = "Shift";
            }
            if (_powerKeyDotsRoot != null) _powerKeyDotsRoot.gameObject.SetActive(pad);
            if (pad && _powerKeyDots != null)
            {
                for (int i = 0; i < _powerKeyDots.Length; i++)
                    if (_powerKeyDots[i] != null)
                        _powerKeyDots[i].color = i == 3 ? ControlArt.Amber : DotDimTint;
            }

            // Action sign hint: E (Boost) / Space (Tank Fire) on keyboard; right (1) / bottom (2) on controller.
            if (_signKeyHintLabel != null)
            {
                _signKeyHintLabel.gameObject.SetActive(!pad);
                if (!pad) _signKeyHintLabel.text = tank ? "Space" : "E";
            }
            if (_signKeyDotsRoot != null) _signKeyDotsRoot.gameObject.SetActive(pad);
            if (pad && _signKeyDots != null)
            {
                int lit = tank ? 2 : 1;
                for (int i = 0; i < _signKeyDots.Length; i++)
                    if (_signKeyDots[i] != null)
                        _signKeyDots[i].color = i == lit ? ControlArt.Amber : DotDimTint;
            }
        }

        // ==============================================================================
        //  PUBLIC HUD HOOKS
        // ==============================================================================
        public void SetPlayer(CarController car, PowerUpUser power, RacerProgress progress)
        {
            UnhookPlayerPower();
            UnhookStuntTracker();

            _playerCar = car;
            _playerPower = power;
            _playerProgress = progress;
            _playerGun = car != null ? car.GetComponent<TankGun>() : null;
            _playerStunt = car != null ? car.GetComponent<StuntTracker>() : null;

            ResetHudState();

            if (_playerStunt != null)
            {
                _playerStunt.OnStunt += HandleStunt;
                _playerStunt.OnChainBanked += HandleChainBanked;
                _playerStunt.OnChainLost += HandleChainLost;
            }

            if (_playerPower != null)
            {
                _playerPower.OnChanged += HandlePowersChanged;
                _playerPower.OnPowerUsed += HandlePowerUsed;
                ApplyPowerSlotImmediate(_playerPower.Current);
                ApplyNextPowerImmediate(_playerPower.Next);
            }
            else
            {
                ApplyPowerSlotImmediate(PowerUpType.None);
                ApplyNextPowerImmediate(PowerUpType.None);
            }

            UpdateRightTopStackPositions();
        }

        void UnhookPlayerPower()
        {
            if (_playerPower == null) return;
            _playerPower.OnChanged -= HandlePowersChanged;
            _playerPower.OnPowerUsed -= HandlePowerUsed;
            _playerPower = null;
        }

        void UnhookStuntTracker()
        {
            if (_playerStunt == null) return;
            _playerStunt.OnStunt -= HandleStunt;
            _playerStunt.OnChainBanked -= HandleChainBanked;
            _playerStunt.OnChainLost -= HandleChainLost;
            _playerStunt = null;
        }

        /// <summary>Builds the minimap outline once per race (pass null to hide for battle arenas).</summary>
        public void SetTrack(BuiltTrack track)
        {
            if (_minimap != null) _minimap.BuildForTrack(track);
        }

        public void SetLiveLevelGoals(int levelIndex, bool isBattle)
        {
            _liveStarsEnabled = !isBattle && levelIndex >= 0 && levelIndex < Levels.All.Length;
            _liveGoal = _liveStarsEnabled ? LevelGoals.For(levelIndex) : default(LevelGoal);

            if (_liveStarsRoot != null)
                _liveStarsRoot.gameObject.SetActive(_liveStarsEnabled);
            if (_battleHeartRt != null)
                _battleHeartRt.gameObject.SetActive(isBattle);

            for (int i = 0; i < 3; i++)
                SetLiveStarVisual(i, 0, false);
        }

        /// <summary>
        /// Shows the left-side pre-race card during countdown: duel rival (portrait, name, habit,
        /// "Beat Nuri for 40 coins") and, in a cup, the cup name and "Race X of Y".
        /// </summary>
        public void ShowPreRaceCard(string duelRivalId, string cupName, int cupRaceNumber, int cupRaceCount)
        {
            if (_preRaceRoot == null) return;

            bool hasCup = !string.IsNullOrEmpty(cupName) && cupRaceNumber > 0 && cupRaceCount > 0;
            bool hasDuel = !string.IsNullOrEmpty(duelRivalId);

            if (!hasCup && !hasDuel)
            {
                HidePreRaceCardImmediate();
                return;
            }

            if (_preRaceCupPlate != null)
            {
                _preRaceCupPlate.gameObject.SetActive(hasCup);
                if (hasCup)
                {
                    if (_preRaceCupNameLabel != null) _preRaceCupNameLabel.text = cupName;
                    if (_preRaceCupCountLabel != null)
                        _preRaceCupCountLabel.text = "Race " + cupRaceNumber + " of " + cupRaceCount;
                }
            }

            if (_preRaceDuelPlate != null)
            {
                _preRaceDuelPlate.gameObject.SetActive(hasDuel);
                _preRaceDuelPlate.anchoredPosition = new Vector2(0f, hasCup ? -50f : 0f);
                if (hasDuel)
                {
                    RivalProfile prof = RivalProfiles.For(duelRivalId);
                    string shortName = ShortRiderName(prof.Id, prof.DisplayName);

                    if (_preRaceDuelNameLabel != null) _preRaceDuelNameLabel.text = prof.DisplayName;
                    if (_preRaceDuelHabitLabel != null) _preRaceDuelHabitLabel.text = prof.Habit;
                    if (_preRaceDuelRewardLabel != null)
                        _preRaceDuelRewardLabel.text = "Beat " + shortName + " for "
                            + UiKit.Number(RivalProfiles.DuelRewardPoints) + " coins";

                    UpdatePreRacePortrait(prof);
                }
            }

            _preRaceVisible = true;
            _preRaceClosing = false;
            _preRaceHideDelay = -1f;
            _preRaceFadeElapsed = 0f;
            _preRaceRoot.anchoredPosition = new Vector2(26f, -102f);
            if (_preRaceGroup != null) _preRaceGroup.alpha = 1f;
            _preRaceRoot.gameObject.SetActive(true);
            UiKit.Pop(_preRaceRoot, 0.08f);
        }

        void UpdatePreRacePortrait(RivalProfile prof)
        {
            if (_preRacePortraitPicRt != null)
            {
                Destroy(_preRacePortraitPicRt.gameObject);
                _preRacePortraitPicRt = null;
            }

            Texture tex = UiKit.Portrait(prof.Id);
            if (tex != null)
            {
                if (_preRacePortraitFallbackRt != null) _preRacePortraitFallbackRt.gameObject.SetActive(false);

                _preRacePortraitPicRt = UIFactory.Rect("Pic", _preRacePortraitRt, Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero);
                UiKit.Picture(_preRacePortraitPicRt, tex, 14f);
            }
            else
            {
                if (_preRacePortraitFallbackRt != null) _preRacePortraitFallbackRt.gameObject.SetActive(true);
                if (_preRacePortraitFallback != null) _preRacePortraitFallback.color = prof.Color;
                if (_preRacePortraitInitial != null)
                {
                    string sn = ShortRiderName(prof.Id, prof.DisplayName);
                    _preRacePortraitInitial.text = sn.Length > 0 ? sn.Substring(0, 1) : "R";
                }
            }
        }

        /// <summary>Called when GO fires: hides hint and schedules the pre-race card to vanish 1 s later.</summary>
        public void OnRaceGo()
        {
            SetHint("");
            if (_preRaceVisible && !_preRaceClosing)
            {
                _preRaceClosing = true;
                _preRaceHideDelay = 1.0f;
                _preRaceFadeElapsed = 0f;
            }
        }

        /// <summary>
        /// A message is about to appear in the middle. The rival card had the whole countdown to be read, so it
        /// leaves at once when the message would lie on it.
        /// </summary>
        void MakeRoomForBanner(float bannerWidth)
        {
            if (!_preRaceVisible || !_preRaceClosing || _overlayRoot == null) return;
            float left = (_overlayRoot.rect.width - bannerWidth * BannerPop) * 0.5f;
            if (left < PreRaceCardRight + 12f) HidePreRaceCardImmediate();
        }

        void HidePreRaceCardImmediate()
        {
            _preRaceVisible = false;
            _preRaceClosing = false;
            _preRaceHideDelay = -1f;
            _preRaceFadeElapsed = 0f;
            if (_preRaceRoot != null && _preRaceRoot.gameObject.activeSelf)
                _preRaceRoot.gameObject.SetActive(false);
        }

        public void SetHint(string text)
        {
            bool hasText = !string.IsNullOrEmpty(text);
            if (_hintPlate != null) _hintPlate.gameObject.SetActive(hasText);
            if (_hintLabel != null && hasText)
            {
                _hintLabel.text = text;
                float w = Mathf.Clamp(text.Length * 10.2f + 46f, 260f, 680f);
                _hintPlate.sizeDelta = new Vector2(w, 44f);
            }
        }

        /// <summary>Kept for backwards compatibility; level goals live as three stars inside the top-left plate.</summary>
        public void SetGoalLine(string text)
        {
        }

        public void SetVehicle(VehicleType vehicle)
        {
            _currentVehicle = vehicle;
            if (_touch != null) _touch.SetVehicle(vehicle);
            ApplyHudLayout(TouchControls.ShouldShow);
        }

        /// <summary>Battle HUD: repurposes the race plates for health, fighters left and clock.</summary>
        public void SetBattleHud(float hp, int alive, float timeLeft)
        {
            if (!_battleMode)
            {
                _battleMode = true;
                HideWrongWay();
                SetGhostDeltaVisible(false);
                if (_liveStarsRoot != null) _liveStarsRoot.gameObject.SetActive(false);
                if (_battleHeartRt != null) _battleHeartRt.gameObject.SetActive(true);
                if (_minimap != null) _minimap.SetVisible(false);
                if (_lapHeaderLabel != null) _lapHeaderLabel.text = "Mode";
                if (_lapLabel != null)
                {
                    _lapLabel.fontSize = 21;
                    _lapLabel.text = "Battle";
                }
                if (_posNumLabel != null) _posNumLabel.fontSize = 36;
                if (_posSuffixLabel != null) _posSuffixLabel.text = "HP";
                if (_posTotalLabel != null) _posTotalLabel.text = "";
                SetTimerExpanded(true);
                if (_lastLapLabel != null)
                {
                    _lastLapLabel.text = "Time left";
                    _lastLapLabel.color = SoftWhiteLo;
                }
                if (_coinIconRt != null) _coinIconRt.gameObject.SetActive(false);
                if (_coinNumRt != null)
                {
                    _coinNumRt.anchoredPosition = new Vector2(12f, -27f);
                    _coinNumRt.sizeDelta = new Vector2(90f, 40f);
                }
                if (_coinLabel != null)
                {
                    _coinLabel.fontSize = 20;
                    _coinLabel.alignment = TextAnchor.MiddleCenter;
                }
            }

            int hpInt = Mathf.Max(0, Mathf.CeilToInt(hp));
            if (hpInt != _lastBattleHp)
            {
                _lastBattleHp = hpInt;
                Color hpCol = hp > 40f ? ControlArt.Green : ControlArt.Red;
                if (_posNumLabel != null)
                {
                    _posNumLabel.text = CachedInt(hpInt);
                    _posNumLabel.color = hpCol;
                }
                if (_posSuffixLabel != null) _posSuffixLabel.color = hpCol;
                if (_battleHeartIcon != null) _battleHeartIcon.color = hpCol;
                SetProgressBarFill(Mathf.Clamp01(hp * 0.01f), hpCol);
            }

            int centis = Mathf.Max(0, Mathf.FloorToInt(timeLeft * 100f));
            if (centis != _lastBattleCentis)
            {
                _lastBattleCentis = centis;
                if (_timeLabel != null) _timeLabel.text = FormatClock(timeLeft);
            }

            if (alive != _lastBattleAlive)
            {
                _lastBattleAlive = alive;
                if (_coinLabel != null) _coinLabel.text = "Alive " + CachedInt(alive);
            }
        }

        void ResetHudState()
        {
            _battleMode = false;
            _finalLapShown = false;
            _clockKey = -1; // the word over the lap number is set again too
            _lastPos = -1;
            _lastRacerCount = -1;
            _lastLap = -1;
            _lastTotalLaps = -1;
            _lastTimeCentis = -1;
            _lastLapShown = -1f;
            _lastCoins = -1;
            _lastSpeedKmh = -1;
            _lastBattleHp = -1;
            _lastBattleAlive = -1;
            _lastBattleCentis = -1;
            _lastGhostDeltaCentis = int.MinValue;
            SetGhostDeltaVisible(false);

            _posPunchTimer = 0f;
            _coinPopTimer = 0f;
            _speedArcDisplay = 0f;
            _boostArcDisplay = 0f;
            _raceProgressShown = 0f;
            _stuntFeedTimer = 0f;
            _stuntPopTimer = 0f;
            _stuntFeedActive = false;
            if (_stuntPlate != null) _stuntPlate.gameObject.SetActive(false);
            if (_touch != null) _touch.SetBoostMeter(0f, false, false);

            _rouletteActive = false;
            _promoteActive = false;
            if (_promoteProxy != null) _promoteProxy.gameObject.SetActive(false);
            _powerLandPopTimer = 0f;
            if (_powerNamePlate != null) _powerNamePlate.gameObject.SetActive(false);
            _lastHeldPower = PowerUpType.None;
            _lastNextPower = PowerUpType.None;
            _powerJustUsed = false;

            _wrongWayTimer = 0f;
            _wrongWayCheckTimer = 0f;
            HideWrongWay();
            HideTankTargetFrame();
            _lastTargetCar = null;
            _lastTargetCollider = null;

            if (_posPunchRt != null) _posPunchRt.localScale = Vector3.one;
            if (_posNumLabel != null)
            {
                _posNumLabel.fontSize = 56;
                _posNumLabel.color = Color.white;
            }
            if (_posSuffixLabel != null) _posSuffixLabel.color = SoftWhiteHi;
            if (_posTotalLabel != null) _posTotalLabel.color = SoftWhiteLo;
            if (_lapHeaderLabel != null) _lapHeaderLabel.text = "Lap";
            if (_lapLabel != null) _lapLabel.fontSize = 24;
            if (_battleHeartRt != null) _battleHeartRt.gameObject.SetActive(false);
            SetProgressBarFill(0f, ControlArt.Amber);

            if (_timeLabel != null) _timeLabel.text = "0:00.00";
            SetTimerExpanded(false);
            if (_lastLapLabel != null)
            {
                _lastLapLabel.text = "";
                _lastLapLabel.color = SoftWhiteLo;
            }
            if (_coinIconRt != null)
            {
                _coinIconRt.gameObject.SetActive(true);
                _coinIconRt.localScale = Vector3.one;
            }
            if (_coinNumRt != null)
            {
                _coinNumRt.anchoredPosition = new Vector2(46f, -27f);
                _coinNumRt.sizeDelta = new Vector2(58f, 40f);
            }
            if (_coinLabel != null)
            {
                _coinLabel.fontSize = 24;
                _coinLabel.alignment = TextAnchor.MiddleLeft;
                _coinLabel.text = "0";
            }
            if (_speedLabel != null)
            {
                _speedLabel.text = "0";
                _speedLabel.color = Color.white;
            }
            if (_speedFill != null)
            {
                _speedFill.fillAmount = 0f;
                _speedFill.color = Color.white;
            }
            if (_boostFill != null)
            {
                _boostFill.fillAmount = 0f;
                _boostFill.color = Color.white;
            }

            _lastTankMode = _playerGun != null;
            RefreshDesktopActionSignVisuals();
            RefreshDesktopKeyHints();
            UpdateRightTopStackPositions();
        }

        void SetProgressBarFill(float fraction01, Color color)
        {
            if (_raceProgressFill == null || _raceProgressFillRt == null) return;
            float clamped = Mathf.Clamp01(fraction01);
            _raceProgressFill.color = color;
            _raceProgressFill.enabled = clamped > 0.005f;
            _raceProgressFillRt.anchorMax = new Vector2(clamped, 1f);
        }

        // ==============================================================================
        //  DUAL POWER-UP HANDLING & SLIDE PROMOTION
        // ==============================================================================
        void HandlePowerUsed(PowerUpType used)
        {
            _powerJustUsed = true;
        }

        void HandlePowersChanged(PowerUpType current, PowerUpType next)
        {
            bool wasUsed = _powerJustUsed;
            _powerJustUsed = false;

            bool promoted = wasUsed && current != PowerUpType.None
                && _lastNextPower == current && next == PowerUpType.None;
            bool nextChanged = next != _lastNextPower;

            if (promoted && _hudPanel != null && _hudPanel.gameObject.activeInHierarchy)
            {
                _rouletteActive = false;
                _lastHeldPower = current;
                ApplyNextPowerImmediate(next);
                StartPowerPromoteSlide(current);
                return;
            }

            if (nextChanged)
            {
                bool gainedNext = next != PowerUpType.None && _lastNextPower == PowerUpType.None;
                ApplyNextPowerImmediate(next);
                if (gainedNext && _nextPowerSlot != null && _hudPanel != null && _hudPanel.gameObject.activeInHierarchy)
                    UiKit.Pop(_nextPowerIconRt, 0.24f);   // the slot itself keeps the player's button size
            }
            else if (next != PowerUpType.None)
            {
                RefreshNextPowerAmmo();
            }

            if (current == PowerUpType.None)
            {
                _rouletteActive = false;
                _promoteActive = false;
                if (_promoteProxy != null) _promoteProxy.gameObject.SetActive(false);
                _powerLandPopTimer = 0f;
                ApplyPowerSlotImmediate(PowerUpType.None);
                return;
            }

            if (current == _lastHeldPower && !_rouletteActive && !_promoteActive)
            {
                RefreshPowerAmmo();
                return;
            }

            _lastHeldPower = current;
            if (_hudPanel != null && _hudPanel.gameObject.activeInHierarchy)
                StartPowerRoulette(current);
            else
                ApplyPowerSlotImmediate(current);
        }

        void SetPowerSlotEmptyVisual(bool empty)
        {
            if (_powerTint != null) _powerTint.enabled = !empty;
            if (_powerEmptyIcon != null) _powerEmptyIcon.enabled = empty;
            if (_powerCaption != null) _powerCaption.color = empty ? SoftWhiteLo : SoftWhiteHi;
        }

        void StartPowerPromoteSlide(PowerUpType promoted)
        {
            _promoteTarget = promoted;
            _promoteActive = true;
            _promoteElapsed = 0f;
            _promoteFromPos = _nextPowerSlot != null ? _nextPowerSlot.anchoredPosition : Vector2.zero;
            _promoteToPos = _powerSlot != null ? _powerSlot.anchoredPosition : Vector2.zero;
            float nextScale = _nextPowerSlot != null ? _nextPowerSlot.localScale.x : 1f;
            _promoteFromScale = (SecondaryPowerSize / PrimaryPowerSize) * nextScale;
            _promoteToScale = _powerSlotBaseScale.x;

            SetPowerSlotEmptyVisual(true);
            if (_powerIcon != null) _powerIcon.enabled = false;
            HidePowerNamePill();
            if (_powerAmmoBadge != null) _powerAmmoBadge.gameObject.SetActive(false);

            if (_promoteProxy != null)
            {
                if (_powerSlot != null)
                {
                    _promoteProxy.anchorMin = _powerSlot.anchorMin;
                    _promoteProxy.anchorMax = _powerSlot.anchorMax;
                }
                _promoteProxy.anchoredPosition = _promoteFromPos;
                _promoteProxy.localScale = new Vector3(_promoteFromScale, _promoteFromScale, 1f);
                if (_promoteTint != null) _promoteTint.color = PowerSlotTintColor(promoted);
                if (_promoteIcon != null)
                {
                    Sprite sp = PowerUpIcons.Get(promoted);
                    _promoteIcon.sprite = sp;
                    _promoteIcon.enabled = sp != null;
                }
                _promoteProxy.gameObject.SetActive(true);
            }
        }

        void StartPowerRoulette(PowerUpType target)
        {
            _rouletteActive = true;
            _rouletteTarget = target;
            _rouletteElapsed = 0f;
            _rouletteNextTick = 0f;
            _powerLandPopTimer = 0f;

            SetPowerSlotEmptyVisual(false);
            HidePowerNamePill();
            if (_powerAmmoBadge != null) _powerAmmoBadge.gameObject.SetActive(false);
        }

        void ApplyPowerSlotImmediate(PowerUpType type)
        {
            _lastHeldPower = type;
            bool hasPower = type != PowerUpType.None;

            SetPowerSlotEmptyVisual(!hasPower);
            if (_powerTint != null && hasPower)
                _powerTint.color = PowerSlotTintColor(type);

            if (_powerIcon != null)
            {
                Sprite sprite = PowerUpIcons.Get(type);
                _powerIcon.sprite = sprite;
                _powerIcon.enabled = sprite != null;
                if (_powerIconRt != null)
                {
                    _powerIconRt.anchoredPosition = new Vector2(0f, 10f);
                    _powerIconRt.localScale = Vector3.one;
                }
            }

            if (hasPower)
                ShowPowerNamePill(PowerUpUser.DisplayName(type));
            else
                HidePowerNamePill();

            RefreshPowerAmmo();
        }

        void ShowPowerNamePill(string title)
        {
            if (_powerNamePlate == null || string.IsNullOrEmpty(title)) return;
            if (_powerLabel != null) _powerLabel.text = title;
            float w = Mathf.Clamp(title.Length * 11f + 34f, 92f, 164f);
            _powerNamePlate.sizeDelta = new Vector2(w, 32f);
            if (_powerNameGroup != null) _powerNameGroup.alpha = 1f;
            _powerNamePlate.gameObject.SetActive(true);
        }

        void HidePowerNamePill()
        {
            if (_powerNamePlate != null && _powerNamePlate.gameObject.activeSelf)
                _powerNamePlate.gameObject.SetActive(false);
            if (_powerNameGroup != null) _powerNameGroup.alpha = 1f;
        }

        void ApplyNextPowerImmediate(PowerUpType next)
        {
            _lastNextPower = next;
            if (_nextPowerSlot == null) return;

            bool hasNext = next != PowerUpType.None;
            if (_nextPowerSlot.gameObject.activeSelf != hasNext)
                _nextPowerSlot.gameObject.SetActive(hasNext);

            if (!hasNext) return;

            if (_nextPowerTint != null) _nextPowerTint.color = PowerSlotTintColor(next);
            if (_nextPowerIcon != null)
            {
                Sprite sp = PowerUpIcons.Get(next);
                _nextPowerIcon.sprite = sp;
                _nextPowerIcon.enabled = sp != null;
            }
            RefreshNextPowerAmmo();
        }

        void RefreshPowerAmmo()
        {
            if (_powerAmmoBadge == null) return;
            bool showAmmo = _lastHeldPower != PowerUpType.None && _playerPower != null && _playerPower.Rounds > 1;
            _powerAmmoBadge.gameObject.SetActive(showAmmo);
            if (showAmmo && _powerAmmoLabel != null)
                _powerAmmoLabel.text = CachedAmmo(_playerPower.Rounds);
        }

        void RefreshNextPowerAmmo()
        {
            if (_nextPowerAmmoBadge == null) return;
            bool showAmmo = _lastNextPower != PowerUpType.None && _playerPower != null && _playerPower.NextRounds > 1;
            _nextPowerAmmoBadge.gameObject.SetActive(showAmmo);
            if (showAmmo && _nextPowerAmmoLabel != null)
                _nextPowerAmmoLabel.text = CachedAmmo(_playerPower.NextRounds);
        }

        static Color PowerSlotTintColor(PowerUpType type)
        {
            Color col = PowerUpUser.DisplayColor(type);
            col.a = 1f;
            return col;
        }

        // ==============================================================================
        //  PER-FRAME ZERO-ALLOC HUD UPDATE
        // ==============================================================================
        void UpdateHud()
        {
            if (_hudPanel == null || !_hudPanel.gameObject.activeSelf) return;

            ControlDevices.Poll();
            bool shouldTouch = TouchControls.ShouldShow;
            if (shouldTouch != _usingTouchLayout)
                ApplyHudLayout(shouldTouch);

            if (!shouldTouch)
            {
                ControlDevice dev = ControlDevices.Last;
                if (dev != _lastHintDevice)
                {
                    _lastHintDevice = dev;
                    RefreshDesktopKeyHints();
                }
            }

            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            UpdateVehicleAction(shouldTouch);
            UpdateSpeedAndBoost(dt);
            UpdatePowerSlot(udt);
            UpdateTankTarget(dt);
            UpdatePositionPunch(udt);
            UpdateCoinPop(udt);
            UpdateStuntFeed(udt);
            UpdatePreRaceCard(udt);

            if (_battleMode) return;

            var manager = RaceManager.Instance;
            if (manager == null) return;

            UpdatePosition(manager);
            if (!UpdateModeDisplay(manager)) UpdateLap(manager);
            UpdateRaceProgress(manager, dt);
            UpdateLiveStars(manager);
            UpdateTimers(manager);
            UpdateGhostDelta();
            UpdateCoins();
            if (_minimap != null) _minimap.RefreshRacers(manager.Racers);
            if (!_spectating) UpdateWrongWay(manager, dt);
        }

        void UpdatePreRaceCard(float udt)
        {
            if (!_preRaceVisible || !_preRaceClosing || _preRaceRoot == null) return;

            if (_preRaceHideDelay > 0f)
            {
                _preRaceHideDelay -= udt;
                return;
            }

            const float fadeDur = 0.25f;
            _preRaceFadeElapsed += udt;
            float u = Mathf.Clamp01(_preRaceFadeElapsed / fadeDur);
            _preRaceRoot.anchoredPosition = new Vector2(Mathf.Lerp(26f, -420f, u * u), -102f);
            if (_preRaceGroup != null) _preRaceGroup.alpha = 1f - u;

            if (u >= 1f)
                HidePreRaceCardImmediate();
        }

        void UpdatePosition(RaceManager manager)
        {
            if (_playerProgress == null) return;

            if(manager.Chase!=null)
            {
                int hp=manager.Chase.Health;
                _posNumLabel.fontSize=36;
                _posNumLabel.text=CachedInt(hp);
                _posSuffixLabel.text="HP";
                _posTotalLabel.text="";
                return;
            }
            int pos = Mathf.Max(1, _playerProgress.Position);
            int total = Mathf.Max(1, manager.Racers.Count);

            if (pos != _lastPos)
            {
                if (_lastPos > 0)
                    _posPunchTimer = PosPunchDuration;

                _lastPos = pos;
                if (_posNumLabel != null) _posNumLabel.text = CachedInt(pos);
                if (_posSuffixLabel != null) _posSuffixLabel.text = manager.PositionSuffix(pos);
            }

            if (total != _lastRacerCount)
            {
                _lastRacerCount = total;
                if (_posTotalLabel != null) _posTotalLabel.text = CachedSlash(total);
            }
        }

        void UpdatePositionPunch(float udt)
        {
            if (_posPunchTimer <= 0f || _posPunchRt == null) return;

            _posPunchTimer = Mathf.Max(0f, _posPunchTimer - udt);
            float u = 1f - (_posPunchTimer / PosPunchDuration);

            float scale;
            if (u < 0.24f) scale = Mathf.Lerp(1f, 1.20f, u / 0.24f);
            else if (u < 0.62f) scale = Mathf.Lerp(1.20f, 0.96f, (u - 0.24f) / 0.38f);
            else scale = Mathf.Lerp(0.96f, 1f, (u - 0.62f) / 0.38f);

            _posPunchRt.localScale = new Vector3(scale, scale, 1f);
            if (_posPunchTimer <= 0f)
                _posPunchRt.localScale = Vector3.one;
        }

        void UpdateLap(RaceManager manager)
        {
            if (_playerProgress == null) return;

            int totalLaps = Mathf.Max(1, manager.TotalLaps);
            int currentLap = Mathf.Clamp(_playerProgress.Lap, 1, totalLaps);

            if (currentLap == _lastLap && totalLaps == _lastTotalLaps) return;

            _lastLap = currentLap;
            _lastTotalLaps = totalLaps;

            if (_lapLabel != null) _lapLabel.text = CachedLap(currentLap, totalLaps);

            if (totalLaps > 1 && currentLap == totalLaps && !_finalLapShown && manager.State == RaceState.Racing)
                ShowFinalLapBanner();
        }

        void UpdateRaceProgress(RaceManager manager, float dt)
        {
            if (_playerProgress == null || _raceProgressFill == null) return;

            float rawProgress;
            if (manager.Mode == RaceMode.Knockout)
                rawProgress = Mathf.Clamp01(manager.RaceTime / (RaceManager.CutInterval * Mathf.Max(1,manager.Racers.Count-1)));
            else if (_playerProgress.Finished)
            {
                rawProgress = 1f;
            }
            else if (manager.Track == null || manager.Track.Checkpoints == null || manager.Track.Checkpoints.Count == 0)
            {
                rawProgress = 0f;
            }
            else
            {
                var checkpoints = manager.Track.Checkpoints;
                int cpCount = checkpoints.Count;
                int totalLaps = Mathf.Max(1, manager.TotalLaps);
                int currentLap = Mathf.Clamp(_playerProgress.Lap, 1, totalLaps);

                int cpInLap = Mathf.Clamp(_playerProgress.CheckpointsPassed - (currentLap - 1) * cpCount, 0, cpCount);
                int nextIdx = Mathf.Clamp(_playerProgress.NextCheckpointIndex, 0, cpCount - 1);
                int prevIdx = (nextIdx - 1 + cpCount) % cpCount;

                float between = 0f;
                Checkpoint prevCp = checkpoints[prevIdx];
                Checkpoint nextCp = checkpoints[nextIdx];
                if (prevCp != null && nextCp != null)
                {
                    float segLen = Mathf.Max(1f, Vector3.Distance(prevCp.transform.position, nextCp.transform.position));
                    float distToNext = Vector3.Distance(_playerProgress.transform.position, nextCp.transform.position);
                    between = Mathf.Clamp01(1f - distToNext / segLen);
                }

                float lapPart = Mathf.Clamp01((cpInLap + between) / cpCount);
                rawProgress = Mathf.Clamp01(((currentLap - 1) + lapPart) / totalLaps);
            }

            // Smooth and prevent moving backwards more than a small tolerance on corner overshoots.
            float clampedTarget = Mathf.Max(rawProgress, Mathf.Max(0f, _raceProgressShown - 0.015f));
            _raceProgressShown = Mathf.Lerp(_raceProgressShown, clampedTarget, Mathf.Min(1f, 8f * dt));
            SetProgressBarFill(_raceProgressShown, ControlArt.Amber);
        }

        void UpdateLiveStars(RaceManager manager)
        {
            if (!_liveStarsEnabled || _playerProgress == null) return;

            // Star 0: Win the race (filled only when finished 1st; dimmed if someone else already won).
            if (_liveStarStates[0] == 0)
            {
                if (_playerProgress.Finished)
                {
                    SetLiveStarVisual(0, _playerProgress.Position == 1 ? 1 : 2, _playerProgress.Position == 1);
                }
                else if (manager.FinishOrder.Count > 0 && manager.FinishOrder[0] != null && !manager.FinishOrder[0].IsPlayer)
                {
                    SetLiveStarVisual(0, 2, false);
                }
            }

            // Star 1: Beat target time (dimmed as soon as the target time passes).
            if (_liveStarStates[1] == 0)
            {
                if (_playerProgress.Finished)
                {
                    bool beat = _playerProgress.FinishTime > 0.01f && _playerProgress.FinishTime <= _liveGoal.TargetTime;
                    SetLiveStarVisual(1, beat ? 1 : 2, beat);
                }
                else if (manager.State == RaceState.Racing && manager.RaceTime > _liveGoal.TargetTime)
                {
                    SetLiveStarVisual(1, 2, false);
                }
            }

            // Star 2: Stunt goal (filled for good as soon as banked score hits target).
            if (_liveStarStates[2] == 0 && _playerStunt != null)
            {
                if (_playerStunt.BankedScore >= _liveGoal.TargetStunts
                    || (_playerProgress.Finished && _playerStunt.TotalScore >= _liveGoal.TargetStunts))
                {
                    SetLiveStarVisual(2, 1, true);
                }
                else if (_playerProgress.Finished)
                {
                    SetLiveStarVisual(2, 2, false);
                }
            }
        }

        void SetLiveStarVisual(int index, int state, bool pop)
        {
            if (index < 0 || index >= 3 || _liveStarOn == null || _liveStarOff == null) return;
            _liveStarStates[index] = state;

            Image onImg = _liveStarOn[index];
            Image offImg = _liveStarOff[index];
            if (state == 1)
            {
                if (onImg != null) onImg.enabled = true;
                if (offImg != null) offImg.enabled = false;
                if (pop && _liveStarSlots != null && _liveStarSlots[index] != null)
                    UiKit.Pop(_liveStarSlots[index], 0.28f);
            }
            else if (state == 2)
            {
                if (onImg != null) onImg.enabled = false;
                if (offImg != null)
                {
                    offImg.enabled = true;
                    offImg.color = StarMissedTint;
                }
            }
            else
            {
                if (onImg != null) onImg.enabled = false;
                if (offImg != null)
                {
                    offImg.enabled = true;
                    offImg.color = StarPendingTint;
                }
            }
        }

        void SetTimerExpanded(bool expanded)
        {
            if (_timerExpanded == expanded && _timerPlate != null) return;
            _timerExpanded = expanded;
            if (_timerPlate != null)
                _timerPlate.sizeDelta = new Vector2(TimerPlateWidth, expanded ? TimerExpandedHeight : TimerCompactHeight);
            if (_lastLapRt != null)
                _lastLapRt.gameObject.SetActive(expanded);

            UpdateRightTopStackPositions();
        }

        void UpdateRightTopStackPositions()
        {
            float plateBottom = 28f + (_timerExpanded ? TimerExpandedHeight : TimerCompactHeight);
            if (_ghostDeltaPlate != null)
                _ghostDeltaPlate.anchoredPosition = new Vector2(-102f, -(plateBottom + 8f));
            if (_minimap != null)
            {
                float mapTop = _ghostDeltaVisible ? (plateBottom + 48f) : Mathf.Max(98f, plateBottom + 14f);
                _minimap.SetPosition(new Vector2(-26f, -mapTop));
            }
        }

        void UpdateTimers(RaceManager manager)
        {
            float raceTime = manager.Chase!=null ? manager.Chase.Remaining : Mathf.Max(0f, manager.RaceTime);
            if(_timeLabel) _timeLabel.color=manager.Chase==null?Color.white:raceTime<15?ControlArt.Red:UiKit.Yellow;
            int centis = Mathf.FloorToInt(raceTime * 100f);
            if (centis != _lastTimeCentis)
            {
                _lastTimeCentis = centis;
                if (_timeLabel != null) _timeLabel.text = FormatClock(raceTime);
            }

            if (_playerProgress != null && _lastLapLabel != null)
            {
                float lapTime = _playerProgress.LastLapTime;
                if (Mathf.Abs(lapTime - _lastLapShown) > 0.005f)
                {
                    _lastLapShown = lapTime;
                    if (lapTime <= 0.001f)
                    {
                        SetTimerExpanded(false);
                        _lastLapLabel.text = "";
                        _lastLapLabel.color = SoftWhiteLo;
                    }
                    else
                    {
                        SetTimerExpanded(true);
                        _lastLapLabel.text = "Last " + FormatClock(lapTime);
                        bool isBest = lapTime <= _playerProgress.BestLapTime + 0.005f;
                        _lastLapLabel.color = isBest ? ControlArt.Green : SoftWhiteMid;
                    }
                }
            }
        }

        void UpdateGhostDelta()
        {
            var dir = GameDirector.Instance;
            GhostLap ghost = dir != null ? dir.Ghost : null;
            bool show = ghost != null && ghost.HasLapDelta;

            if (!show)
            {
                SetGhostDeltaVisible(false);
                return;
            }

            SetGhostDeltaVisible(true);
            int centis = Mathf.RoundToInt(ghost.LapDelta * 100f);
            bool ahead = centis <= 0;
            if (centis != _lastGhostDeltaCentis || ahead != _lastGhostAhead)
            {
                _lastGhostDeltaCentis = centis;
                _lastGhostAhead = ahead;
                if (_ghostDeltaLabel != null)
                {
                    _ghostDeltaLabel.text = FormatGhostDelta(centis);
                    _ghostDeltaLabel.color = ahead ? ControlArt.Green : ControlArt.Red;
                }
            }
        }

        void SetGhostDeltaVisible(bool visible)
        {
            if (_ghostDeltaVisible == visible) return;
            _ghostDeltaVisible = visible;
            if (_ghostDeltaPlate != null) _ghostDeltaPlate.gameObject.SetActive(visible);
            UpdateRightTopStackPositions();
        }

        void UpdateCoins()
        {
            if (_playerPower == null || _coinLabel == null) return;
            int coins = _playerPower.Coins;
            if (coins == _lastCoins) return;

            if (_lastCoins >= 0 && coins > _lastCoins)
                _coinPopTimer = CoinPopDuration;

            _lastCoins = coins;
            _coinLabel.text = CachedInt(coins);
        }

        void UpdateCoinPop(float udt)
        {
            if (_coinPopTimer <= 0f || _coinIconRt == null) return;
            _coinPopTimer = Mathf.Max(0f, _coinPopTimer - udt);
            float u = 1f - (_coinPopTimer / CoinPopDuration);
            float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.28f;
            _coinIconRt.localScale = new Vector3(s, s, 1f);
            if (_coinPopTimer <= 0f) _coinIconRt.localScale = Vector3.one;
        }

        Button _vehicleAction;
        Text _trickLabel;
        RectTransform _scoopSplash;
        CanvasGroup _splashAlpha;
        int _trickSecond = -1;
        string _trickName;

        void BuildVehicleAction()
        {
            // For keyboard and controller. With touch the controls layer has a round button for it, beside Item and Brake.
            var right = new Vector2(1, .5f);
            var slot = UIFactory.Rect("Vehicle action", _hudPanel, right, right, new Vector2(-206,-31), new Vector2(-28,31));
            _vehicleAction = Glass.PlateButton(slot, "Horn", 22, new Color(.06f,.13f,.19f,.87f), Color.white,
                UseTrick);
            _trickLabel = slot.GetComponentInChildren<Text>();
            _trickSecond = -1;
            slot.gameObject.SetActive(false);

            var at = new Vector2(.31f,.6f);
            _scoopSplash = UIFactory.Rect("Scoop splash", _hudPanel, at, at, Vector2.zero, Vector2.zero);
            _splashAlpha = _scoopSplash.gameObject.AddComponent<CanvasGroup>();
            _splashAlpha.blocksRaycasts = false;
            for (int i = 0; i < 17; ++i)
            {
                float a = i * 2.4f;
                float r = i == 0 ? 0 : i < 9 ? 88 : 155;
                var p = new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.78f) * r;
                float radius = i == 0 ? 108 : i < 9 ? 52 : 10 + i % 3 * 5;
                var spot = UIFactory.Rect("Cream", _scoopSplash, at, at, p - Vector2.one * radius, p + Vector2.one * radius);
                var img = spot.gameObject.AddComponent<Image>();
                img.sprite = UiSprites.CircleFilled();
                img.color = new Color(1,.65f,.74f);
                img.raycastTarget = false;
            }
            _scoopSplash.gameObject.SetActive(false);
        }

        void UseTrick()
        {
            if (_playerCar) _playerCar.UseTrick();
        }

        void UpdateVehicleAction(bool touch)
        {
            if (!_vehicleAction) return;
            float remaining = _playerCar ? _playerCar.Splashed : 0;
            if (_scoopSplash.gameObject.activeSelf != (remaining > 0)) _scoopSplash.gameObject.SetActive(remaining > 0);
            if (remaining > 0)
            {
                _splashAlpha.alpha = .95f * Mathf.Clamp01(remaining * 3);
                _scoopSplash.anchoredPosition = Vector2.down * (2 - remaining) * 42;
            }
            string trick = _playerCar && RaceManager.Instance && RaceManager.Instance.State == RaceState.Racing
                ? _playerCar.TrickName : null;
            if (_touch != null) _touch.SetTrick(touch ? trick : null, trick != null ? _playerCar.TrickReady : 1);
            bool plate = trick != null && !touch;
            if (_vehicleAction.gameObject.activeSelf != plate) _vehicleAction.gameObject.SetActive(plate);
            if (trick == null) return;
            bool pad = ControlDevices.Last == ControlDevice.Controller;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var gamepad = UnityEngine.InputSystem.Gamepad.current;
            if ((kb != null && kb.hKey.wasPressedThisFrame) || (gamepad != null && gamepad.rightStickButton.wasPressedThisFrame))
                _playerCar.UseTrick();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.H)) _playerCar.UseTrick();
#endif
            int seconds = Mathf.CeilToInt(_playerCar.TrickCooldown);
            if (seconds == _trickSecond && trick == _trickName && _trickPad == pad) return;
            _trickSecond = seconds;
            _trickName = trick;
            _trickPad = pad;
            _vehicleAction.interactable = seconds == 0;
            _trickLabel.color = seconds > 0 ? SoftWhiteMid : Color.white;
            _trickLabel.text = seconds > 0 ? trick + "  " + seconds + "s" : trick + (pad ? "   R3" : "   H");
        }
        bool _trickPad;

        void UpdateSpeedAndBoost(float dt)
        {
            if (_playerCar == null) return;

            bool boosting = _playerCar.BoostTimer > 0f;
            int kmh = Mathf.Max(0, Mathf.RoundToInt(_playerCar.SpeedKmh));
            if (kmh != _lastSpeedKmh)
            {
                _lastSpeedKmh = kmh;
                if (_speedLabel != null) _speedLabel.text = CachedInt(kmh);
            }
            if (_speedLabel != null)
                _speedLabel.color = boosting ? ControlArt.Amber : Color.white;

            float speedNorm = Mathf.Clamp01(Mathf.Abs(_playerCar.SpeedFactor));
            _speedArcDisplay = Mathf.Lerp(_speedArcDisplay, speedNorm, Mathf.Min(1f, 14f * dt));
            if (_speedFill != null)
            {
                _speedFill.fillAmount = _speedArcDisplay * SpeedArcSweep;
                _speedFill.color = boosting ? ControlArt.Amber : Color.white;
            }

            if (_playerGun != null)
            {
                if (!_lastTankMode)
                {
                    _lastTankMode = true;
                    RefreshDesktopActionSignVisuals();
                    RefreshDesktopKeyHints();
                }

                float frac = Mathf.Clamp01(_playerGun.ReloadFraction);
                bool ready = _playerGun.Ready;
                _boostArcDisplay = frac;

                if (_boostFill != null)
                {
                    _boostFill.fillAmount = frac * SpeedArcSweep;
                    _boostFill.color = ready ? ControlArt.Amber : ControlArt.Red;
                }

                if (_desktopActionSign != null && _desktopActionSign.gameObject.activeSelf)
                {
                    if (_signFireRing != null)
                    {
                        _signFireRing.fillAmount = frac;
                        _signFireRing.color = ready ? ControlArt.Amber : ControlArt.Red;
                    }
                    float alpha = ready ? 1f : 0.55f;
                    if (_signFireIcon != null) _signFireIcon.color = new Color(1f, 1f, 1f, alpha);
                    if (_signCaption != null) _signCaption.color = new Color(1f, 1f, 1f, ready ? 0.92f : 0.55f);
                    if (_signCaptionShadow != null) _signCaptionShadow.enabled = true;
                    _desktopActionSign.localScale = Vector3.one;
                }

                if (_touch != null)
                {
                    _touch.SetReload(frac, ready);
                    _touch.SetBoostMeter(0f, false, false);
                }
            }
            else
            {
                if (_lastTankMode)
                {
                    _lastTankMode = false;
                    RefreshDesktopActionSignVisuals();
                    RefreshDesktopKeyHints();
                }

                float rawBar = _playerStunt != null ? _playerStunt.BoostBar : _playerCar.DriftCharge;
                bool canFire = _playerStunt != null && _playerStunt.CanFireBoost;

                float target = boosting ? 1f : Mathf.Clamp01(rawBar);
                _boostArcDisplay = Mathf.Lerp(_boostArcDisplay, target, Mathf.Min(1f, 12f * dt));

                Color meterCol = (boosting || canFire) ? ControlArt.Amber : Color.white;
                if (_boostFill != null)
                {
                    _boostFill.fillAmount = _boostArcDisplay * SpeedArcSweep;
                    _boostFill.color = meterCol;
                }

                if (_desktopActionSign != null && _desktopActionSign.gameObject.activeSelf)
                {
                    bool lit = boosting || canFire;
                    if (_signMeterFill != null)
                    {
                        _signMeterFill.fillAmount = _boostArcDisplay;
                        _signMeterFill.color = meterCol;
                    }
                    if (_signFill != null) _signFill.enabled = lit;
                    if (_signFlameIcon != null) _signFlameIcon.color = lit ? ControlArt.Dark : Color.white;
                    if (_signCaption != null) _signCaption.color = lit ? ControlArt.Dark : SoftWhiteHi;
                    if (_signCaptionShadow != null) _signCaptionShadow.enabled = !lit;

                    if (canFire && !boosting)
                    {
                        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
                        float s = Mathf.Lerp(1f, 1.04f, wave);
                        _desktopActionSign.localScale = new Vector3(s, s, 1f);
                    }
                    else
                    {
                        _desktopActionSign.localScale = Vector3.one;
                    }
                }

                if (_touch != null)
                    _touch.SetBoostMeter(_boostArcDisplay, canFire, boosting);
            }
        }

        // ---- Tank target frame (zero per-frame allocations) ----------------------------
        void UpdateTankTarget(float dt)
        {
            if (_tankTargetFrame == null) return;

            CarController target = _playerGun != null ? _playerGun.Target : null;
            Camera cam = target != null ? Camera.main : null;
            if (target == null || cam == null)
            {
                HideTankTargetFrame();
                return;
            }

            if (target != _lastTargetCar)
            {
                _lastTargetCar = target;
                _lastTargetCollider = target.GetComponent<Collider>();
                if (_lastTargetCollider == null)
                    _lastTargetCollider = target.GetComponentInChildren<Collider>();
            }

            Vector3 worldCenter;
            Vector3 worldTop;
            if (_lastTargetCollider != null)
            {
                Bounds b = _lastTargetCollider.bounds;
                worldCenter = b.center;
                worldTop = new Vector3(b.center.x, b.max.y, b.center.z);
            }
            else
            {
                worldCenter = target.transform.position + Vector3.up * 1.0f;
                worldTop = worldCenter + Vector3.up * 1.0f;
            }

            Vector3 scCenter = cam.WorldToScreenPoint(worldCenter);
            if (scCenter.z <= 0.1f)
            {
                HideTankTargetFrame();
                return;
            }

            Vector3 scTop = cam.WorldToScreenPoint(worldTop);
            Camera uiCam = (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _canvas.worldCamera
                : null;

            Vector2 localCenter;
            Vector2 localTop;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudPanel, scCenter, uiCam, out localCenter))
            {
                HideTankTargetFrame();
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudPanel, scTop, uiCam, out localTop);

            float halfH = Mathf.Abs(localTop.y - localCenter.y);
            float distW = 2600f / Mathf.Max(8f, scCenter.z);
            float targetW = Mathf.Clamp(Mathf.Max(halfH * 3.0f, distW), 70f, 240f);
            float targetH = Mathf.Clamp(targetW * 0.72f, 54f, 176f);
            Vector2 desiredSize = new Vector2(targetW, targetH);

            if (!_tankTargetVisible)
            {
                _tankTargetVisible = true;
                _tankTargetPos = localCenter;
                _tankTargetSize = desiredSize;
                _tankTargetFrame.gameObject.SetActive(true);
            }
            else
            {
                float k = 1f - Mathf.Exp(-14f * dt);
                _tankTargetPos = Vector2.Lerp(_tankTargetPos, localCenter, k);
                _tankTargetSize = Vector2.Lerp(_tankTargetSize, desiredSize, k);
            }

            _tankTargetFrame.anchoredPosition = _tankTargetPos;
            _tankTargetFrame.sizeDelta = _tankTargetSize;

            if (_tankCorners != null)
            {
                float cs = Mathf.Clamp(Mathf.Min(_tankTargetSize.x, _tankTargetSize.y) / 96f, 0.55f, 1f);
                Vector3 scaleVec = new Vector3(cs, cs, 1f);
                for (int i = 0; i < _tankCorners.Length; i++)
                    if (_tankCorners[i] != null) _tankCorners[i].localScale = scaleVec;
            }
        }

        void HideTankTargetFrame()
        {
            if (!_tankTargetVisible) return;
            _tankTargetVisible = false;
            if (_tankTargetFrame != null && _tankTargetFrame.gameObject.activeSelf)
                _tankTargetFrame.gameObject.SetActive(false);
        }

        // ---- Stunt feed (event-driven, zero per-frame allocations) ---------------------
        static string StuntDisplayName(StuntKind kind, string fallback)
        {
            switch (kind)
            {
                case StuntKind.LongDrift: return "Long drift";
                case StuntKind.BigAir: return "Big air";
                case StuntKind.Flip: return "Flip";
                case StuntKind.Spin: return "Spin";
                case StuntKind.Wheelie: return "Wheelie";
                case StuntKind.NearMiss: return "Near miss";
                case StuntKind.WaveJump: return "Wave jump";
                case StuntKind.BarrelRoll: return "Barrel roll";
                case StuntKind.Loop: return "Loop";
                case StuntKind.CleanLanding: return "Clean landing";
                default: return string.IsNullOrEmpty(fallback) ? "Stunt" : fallback;
            }
        }

        void HandleStunt(StuntEvent ev)
        {
            if (_stuntPlate == null) return;

            _stuntFeedActive = true;
            _stuntFeedTimer = 1.80f;
            _stuntPopTimer = 0.20f;

            if (!_stuntPlate.gameObject.activeSelf) _stuntPlate.gameObject.SetActive(true);
            if (_stuntNameLabel != null)
            {
                _stuntNameLabel.text = StuntDisplayName(ev.Kind, ev.Name);
                _stuntNameLabel.color = Color.white;
            }
            if (_stuntPointsLabel != null)
            {
                _stuntSb.Length = 0;
                _stuntSb.Append('+');
                _stuntSb.Append(ev.Points);
                _stuntSb.Append("  (");
                _stuntSb.Append(ev.TotalScore);
                _stuntSb.Append(')');
                _stuntPointsLabel.text = _stuntSb.ToString();
                _stuntPointsLabel.color = SoftWhiteMid;
            }

            bool highlight = ev.Multiplier >= 2;
            Color multCol = highlight ? ControlArt.Amber : StuntNeutralPill;
            if (_stuntMultFill != null) _stuntMultFill.color = multCol;
            if (_stuntMultLabel != null)
            {
                _stuntMultLabel.text = CachedAmmo(ev.Multiplier);
                _stuntMultLabel.color = highlight ? ControlArt.Dark : Color.white;
            }
            if (_stuntMultShadow != null) _stuntMultShadow.enabled = !highlight;
            if (_stuntChainBar != null) _stuntChainBar.color = ControlArt.Amber;

            AudioManager.Play(SfxId.Coin, Vector3.zero, 0.32f, 1.0f + (ev.Multiplier - 1) * 0.12f);
        }

        void HandleChainBanked(int banked)
        {
            if (_stuntPlate == null || banked <= 0) return;

            _stuntFeedActive = true;
            _stuntFeedTimer = 1.25f;
            _stuntPopTimer = 0.18f;

            if (!_stuntPlate.gameObject.activeSelf) _stuntPlate.gameObject.SetActive(true);
            if (_stuntNameLabel != null)
            {
                _stuntNameLabel.text = "Stunts banked";
                _stuntNameLabel.color = ControlArt.Green;
            }
            if (_stuntPointsLabel != null)
            {
                _stuntSb.Length = 0;
                _stuntSb.Append('+');
                _stuntSb.Append(banked);
                _stuntPointsLabel.text = _stuntSb.ToString();
                _stuntPointsLabel.color = ControlArt.Green;
            }
            if (_stuntMultLabel != null)
            {
                _stuntMultLabel.text = "Ok";
                _stuntMultLabel.color = ControlArt.Dark;
            }
            if (_stuntMultShadow != null) _stuntMultShadow.enabled = false;
            if (_stuntMultFill != null) _stuntMultFill.color = ControlArt.Green;
            SetStuntChainBar(0f);
        }

        void HandleChainLost(int lost)
        {
            if (_stuntPlate == null || lost <= 0) return;

            _stuntFeedActive = true;
            _stuntFeedTimer = 1.25f;
            _stuntPopTimer = 0.18f;

            if (!_stuntPlate.gameObject.activeSelf) _stuntPlate.gameObject.SetActive(true);
            if (_stuntNameLabel != null)
            {
                _stuntNameLabel.text = "Chain lost";
                _stuntNameLabel.color = ControlArt.Red;
            }
            if (_stuntPointsLabel != null)
            {
                _stuntSb.Length = 0;
                _stuntSb.Append('-');
                _stuntSb.Append(lost);
                _stuntPointsLabel.text = _stuntSb.ToString();
                _stuntPointsLabel.color = ControlArt.Red;
            }
            if (_stuntMultLabel != null)
            {
                _stuntMultLabel.text = "x0";
                _stuntMultLabel.color = Color.white;
            }
            if (_stuntMultShadow != null) _stuntMultShadow.enabled = true;
            if (_stuntMultFill != null) _stuntMultFill.color = ControlArt.Red;
            SetStuntChainBar(0f);
        }

        void SetStuntChainBar(float frac01)
        {
            if (_stuntChainBar == null || _stuntChainBarRt == null) return;
            float clamped = Mathf.Clamp01(frac01);
            _stuntChainBar.enabled = clamped > 0.005f;
            _stuntChainBarRt.anchorMax = new Vector2(clamped, 1f);
        }

        void UpdateStuntFeed(float udt)
        {
            if (!_stuntFeedActive || _stuntPlate == null) return;

            float chainFrac = _playerStunt != null ? _playerStunt.ChainFraction : 0f;
            SetStuntChainBar(chainFrac);

            if (_stuntPopTimer > 0f)
            {
                _stuntPopTimer = Mathf.Max(0f, _stuntPopTimer - udt);
                float u = 1f - (_stuntPopTimer / 0.20f);
                float s = Mathf.Lerp(1.14f, 1f, Mathf.SmoothStep(0f, 1f, u));
                _stuntPlate.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                _stuntPlate.localScale = Vector3.one;
            }

            if (chainFrac > 0.01f && _stuntFeedTimer < 0.55f)
                _stuntFeedTimer = 0.55f;

            _stuntFeedTimer -= udt;
            if (_stuntFeedTimer <= 0f)
            {
                _stuntFeedActive = false;
                _stuntPlate.gameObject.SetActive(false);
                _stuntPlate.anchoredPosition = _stuntBasePos;
                _stuntPlate.localScale = Vector3.one;
                if (_stuntGroup != null) _stuntGroup.alpha = 1f;
                return;
            }

            const float fadeWindow = 0.40f;
            if (_stuntFeedTimer < fadeWindow)
            {
                float k = _stuntFeedTimer / fadeWindow;
                if (_stuntGroup != null) _stuntGroup.alpha = k;
                _stuntPlate.anchoredPosition = new Vector2(_stuntBasePos.x, _stuntBasePos.y + (1f - k) * 12f);
            }
            else
            {
                if (_stuntGroup != null) _stuntGroup.alpha = 1f;
                _stuntPlate.anchoredPosition = _stuntBasePos;
            }
        }

        void UpdateEffectReadout()
        {
            var type = _playerPower ? _playerPower.Incoming : PowerUpType.None;
            bool warning = type != PowerUpType.None;
            float fraction = 1;
            if (!warning && _playerPower && _playerCar)
            {
                float elapsed = Time.time - _playerPower.ImpactStart;
                var hit = _playerPower.LastImpact;
                if (hit == PowerUpType.Tornado && _playerCar.Body.isKinematic && elapsed < 1.3f)
                {
                    type = hit;
                    fraction = 1 - elapsed / 1.3f;
                }
                else if (_playerCar.TyreFilm != PowerUpType.None)
                {
                    type = _playerCar.TyreFilm;
                    fraction = _playerCar.FilmRemaining;
                }
                else if (_playerCar.SlowTimer > 0 && hit != PowerUpType.None && elapsed < 4.2f)
                {
                    type = hit;
                    fraction = _playerCar.SlowTimer / (elapsed + _playerCar.SlowTimer);
                }
            }
            bool visible = type != PowerUpType.None;
            if (_effectPlate.gameObject.activeSelf != visible) _effectPlate.gameObject.SetActive(visible);
            if (!visible) { _shownEffect = PowerUpType.None; return; }
            _effectBar.localScale = new Vector3(Mathf.Clamp01(fraction), 1, 1);
            if (_shownEffect == type && _shownWarning == warning) return;
            _shownEffect = type;
            _shownWarning = warning;
            _effectSymbol.sprite = PowerUpIcons.Get(type);
            Color tint = !warning && type == PowerUpType.Freeze ? new Color(.48f,.93f,1f) :
                !warning && type == PowerUpType.Oil ? new Color(1,.68f,.23f) : ControlArt.Amber;
            _effectBar.GetComponent<Image>().color = tint;
            _effectSymbol.color = tint;
            _effectText.color = warning ? new Color(1, .74f, .32f) : Color.white;
            if (warning)
                _effectText.text = PowerUpUser.DisplayName(type) + (type == PowerUpType.Tornado ? "  /  Dodge!" : "  /  Incoming!");
            else switch (type)
            {
                case PowerUpType.Oil: _effectText.text = "Oil  /  Rear skid"; break;
                case PowerUpType.Freeze: _effectText.text = "Ice  /  Gliding"; break;
                case PowerUpType.Tornado: _effectText.text = "Tornado  /  Airborne"; break;
                case PowerUpType.Banana: _effectText.text = "Banana  /  Skidding"; break;
                default: _effectText.text = PowerUpUser.DisplayName(type) + "  /  Slowed"; break;
            }
        }

        void UpdatePowerSlot(float udt)
        {
            UpdateEffectReadout();

            // The slot goes down under the finger like every other button.
            float press = _touch != null && _usingTouchLayout ? _touch.ItemPress : 0f;
            if ((press > 0f || _itemPressShown) && _powerSlot != null && _powerLandPopTimer <= 0f)
            {
                _powerSlot.localScale = _powerSlotBaseScale * Mathf.Lerp(1f, ControlButton.PressScale, press);
                _itemPressShown = press > 0f;
            }

            // Sliding promotion from secondary slot into primary slot.
            if (_promoteActive)
            {
                _promoteElapsed += udt;
                float u = Mathf.Clamp01(_promoteElapsed / PromoteSlideDuration);
                float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                if (_promoteProxy != null)
                {
                    _promoteProxy.anchoredPosition = Vector2.Lerp(_promoteFromPos, _promoteToPos, ease);
                    float s = Mathf.Lerp(_promoteFromScale, _promoteToScale, ease);
                    _promoteProxy.localScale = new Vector3(s, s, 1f);
                }
                if (u >= 1f)
                {
                    _promoteActive = false;
                    if (_promoteProxy != null) _promoteProxy.gameObject.SetActive(false);
                    ApplyPowerSlotImmediate(_promoteTarget);
                    _powerLandPopTimer = PowerLandPopDuration;
                }
                return;
            }

            if (_rouletteActive)
            {
                _rouletteElapsed += udt;
                if (_rouletteElapsed >= RouletteDuration)
                {
                    _rouletteActive = false;
                    ApplyPowerSlotImmediate(_rouletteTarget);
                    _powerLandPopTimer = PowerLandPopDuration;
                }
                else
                {
                    if (_rouletteElapsed >= _rouletteNextTick)
                    {
                        float k = _rouletteElapsed / RouletteDuration;
                        float step = Mathf.Lerp(0.052f, 0.140f, k * k);
                        _rouletteNextTick = _rouletteElapsed + step;

                        _rouletteCursor = (_rouletteCursor + 1) % RoulettePool.Length;
                        PowerUpType candidate = RoulettePool[_rouletteCursor];
                        if (candidate == _rouletteTarget)
                        {
                            _rouletteCursor = (_rouletteCursor + 1) % RoulettePool.Length;
                            candidate = RoulettePool[_rouletteCursor];
                        }

                        if (_powerIcon != null)
                        {
                            _powerIcon.sprite = PowerUpIcons.Get(candidate);
                            _powerIcon.enabled = _powerIcon.sprite != null;
                        }
                        if (_powerTint != null) _powerTint.color = PowerSlotTintColor(candidate);
                        if (_powerIconRt != null) _powerIconRt.anchoredPosition = new Vector2(0f, 16f);
                    }
                    else if (_powerIconRt != null)
                    {
                        _powerIconRt.anchoredPosition = Vector2.Lerp(_powerIconRt.anchoredPosition,
                            new Vector2(0f, 10f), Mathf.Min(1f, 22f * udt));
                    }
                }
                return;
            }

            if (_powerLandPopTimer > 0f)
            {
                _powerLandPopTimer = Mathf.Max(0f, _powerLandPopTimer - udt);
                float u = 1f - (_powerLandPopTimer / PowerLandPopDuration);
                float pop = 1f + Mathf.Sin(u * Mathf.PI) * 0.20f;
                if (_powerIconRt != null) _powerIconRt.localScale = new Vector3(pop, pop, 1f);
                if (_powerSlot != null)
                {
                    float slotPop = 1f + Mathf.Sin(u * Mathf.PI) * 0.08f;
                    _powerSlot.localScale = _powerSlotBaseScale * slotPop;
                }
                if (_powerLandPopTimer <= 0f)
                {
                    if (_powerIconRt != null) _powerIconRt.localScale = Vector3.one;
                    if (_powerSlot != null) _powerSlot.localScale = _powerSlotBaseScale;
                }
            }
        }

        void UpdateWrongWay(RaceManager manager, float dt)
        {
            if (manager.State != RaceState.Racing || _playerProgress == null || _playerProgress.Finished
                || _playerCar == null || manager.Track == null || manager.Track.Waypoints == null)
            {
                _wrongWayTimer = 0f;
                HideWrongWay();
                return;
            }

            _wrongWayCheckTimer -= dt;
            if (_wrongWayCheckTimer <= 0f)
            {
                _wrongWayCheckTimer = 0.10f;
                var wp = manager.Track.Waypoints;
                int nearest = wp.NearestIndex(_playerCar.transform.position);
                float sign = _minimap != null ? _minimap.TrackForwardSign : 1f;
                Vector3 trackFwd = Vector3.Cross(wp.Right(nearest), Vector3.up) * sign;
                trackFwd.y = 0f;
                Vector3 carFwd = _playerCar.transform.forward;
                carFwd.y = 0f;

                if (trackFwd.sqrMagnitude > 0.0001f && carFwd.sqrMagnitude > 0.0001f)
                {
                    float dot = Vector3.Dot(carFwd.normalized, trackFwd.normalized);
                    if (dot < -0.50f && _playerCar.SpeedKmh > 10f)
                        _wrongWayTimer += 0.10f;
                    else if (dot < -0.68f)
                        _wrongWayTimer += 0.05f;
                    else
                        _wrongWayTimer = 0f;
                }
            }

            bool shouldShow = _wrongWayTimer >= 0.45f;
            if (shouldShow != _wrongWayVisible)
            {
                _wrongWayVisible = shouldShow;
                if (_wrongWayPlate != null) _wrongWayPlate.gameObject.SetActive(shouldShow);
            }

            if (_wrongWayVisible && _wrongWayPlate != null)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                float pulse = Mathf.Lerp(0.98f, 1.05f, wave);
                _wrongWayPlate.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        void HideWrongWay()
        {
            _wrongWayVisible = false;
            if (_wrongWayPlate != null && _wrongWayPlate.gameObject.activeSelf)
            {
                _wrongWayPlate.gameObject.SetActive(false);
                _wrongWayPlate.localScale = Vector3.one;
            }
        }
    }
}
