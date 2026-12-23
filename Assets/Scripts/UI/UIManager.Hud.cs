using System;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class UIManager
    {
        // HUD widgets
        RectTransform _posBadge;
        Image _posFill;
        Text _posNumLabel, _posSuffixLabel, _posTotalLabel;

        RectTransform _lapPlate;
        Text _lapHeaderLabel, _lapLabel;
        Image[] _lapPips;

        // Three small live star goals under the lap plate
        RectTransform _liveStarsRoot;
        RectTransform[] _liveStarSlots;
        Image[] _liveStarOn;
        Image[] _liveStarOff;
        readonly int[] _liveStarStates = new int[3]; // 0 = pending, 1 = earned for good, 2 = missed/grey
        LevelGoal _liveGoal;
        bool _liveStarsEnabled;

        RectTransform _timerPlate, _timeValRt, _lastLapRt, _coinsPlate, _coinNumRt;
        Text _timeLabel, _lastLapLabel, _coinLabel;
        RectTransform _coinIconRt;
        Image _coinIcon;
        bool _timerExpanded;

        // Ghost delta pill directly under the time
        RectTransform _ghostDeltaPlate;
        Text _ghostDeltaLabel;
        bool _ghostDeltaVisible;
        int _lastGhostDeltaCentis = int.MinValue;
        bool _lastGhostAhead;

        // Speedometer & boost dial (speed digits + boost/gun icon; zero sub-18 text)
        RectTransform _speedGauge, _dialModeIconRt;
        Image _speedFill, _boostFill, _dialModeIcon;
        Text _speedLabel;

        // Primary & secondary held power-up slots + promotion slide proxy
        RectTransform _powerSlot, _powerIconRt, _powerNamePlate, _powerKeyHintPlate, _powerAmmoBadge;
        Image _powerShadow, _powerSwatch, _powerRim, _powerIcon;
        Text _powerLabel, _powerKeyHintLabel, _powerAmmoLabel;

        RectTransform _nextPowerSlot, _nextPowerIconRt, _nextPowerAmmoBadge;
        Image _nextPowerSwatch, _nextPowerIcon;
        Text _nextPowerAmmoLabel;

        RectTransform _promoteProxy, _promoteIconRt;
        Image _promoteSwatch, _promoteIcon;
        bool _promoteActive;
        float _promoteElapsed;
        PowerUpType _promoteTarget = PowerUpType.None;
        Vector2 _promoteFromPos;
        Vector2 _promoteToPos;
        float _promoteFromScale = 84f / 116f;

        // Pre-race Duel & Cup card (left side during countdown, gone 1 s after GO)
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
        Text _stuntNameLabel, _stuntPointsLabel, _stuntMultLabel;

        // Top-right Pause & Restart buttons + coaching hint
        RectTransform _restartButtonRt;
        RectTransform _pauseButtonRt;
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
        bool _usingTouchLayout;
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
        bool _lastTankReady;
        bool _lastCanFireBoost;

        float _posPunchTimer;
        bool _posPunchGain;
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

        const int MaxLapPips = 8;
        const float PosBadgeTilt = -4f;
        const float PosPunchDuration = 0.40f;
        const float CoinPopDuration = 0.22f;
        const float RouletteDuration = 0.65f;
        const float PowerLandPopDuration = 0.22f;
        const float PromoteSlideDuration = 0.22f;
        const float PrimaryPowerSize = 116f;
        const float SecondaryPowerSize = 84f;
        const float SecondaryOffsetX = -68f;
        const float SecondaryOffsetY = 68f;
        const float TimerCompactHeight = 58f;
        const float TimerExpandedHeight = 88f;

        static readonly Color DialFaceDark = new Color32(0x1B, 0x21, 0x30, 0xFF);
        static readonly Color DialTrackDark = new Color32(0x2F, 0x38, 0x4E, 0xFF);
        static readonly Color StarMissedTint = new Color(0.55f, 0.58f, 0.64f, 0.36f);
        static readonly Color EmptyRingInk = new Color(0.078f, 0.094f, 0.129f, 0.45f);
        static readonly Color LapPipEmpty = new Color32(0xD8, 0xDF, 0xEA, 0xFF);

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

            // 1. Top-left: tilted POSITION badge.
            _posBadge = UIFactory.Rect("PositionBadge", _hudPanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            _posBadge.pivot = new Vector2(0.5f, 0.5f);
            _posBadge.anchoredPosition = new Vector2(82f, -62f);
            _posBadge.sizeDelta = new Vector2(124f, 88f);
            _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt);
            _posFill = UiKit.Plate(_posBadge, UiKit.Yellow, 20f, true);

            var posNumRt = UIFactory.Rect("Num", _posBadge, new Vector2(0.04f, 0.04f), new Vector2(0.58f, 0.96f),
                Vector2.zero, Vector2.zero);
            _posNumLabel = UiKit.Label("Text", posNumRt, "1", 58, UiKit.Ink, TextAnchor.MiddleRight);

            var posSufRt = UIFactory.Rect("Suffix", _posBadge, new Vector2(0.60f, 0.48f), new Vector2(0.96f, 0.90f),
                Vector2.zero, Vector2.zero);
            _posSuffixLabel = UiKit.Label("Text", posSufRt, "st", 24, UiKit.Ink, TextAnchor.LowerLeft);

            var posTotRt = UIFactory.Rect("Total", _posBadge, new Vector2(0.60f, 0.08f), new Vector2(0.96f, 0.48f),
                Vector2.zero, Vector2.zero);
            _posTotalLabel = UiKit.Label("Text", posTotRt, "/5", 20, UiKit.Ink, TextAnchor.UpperLeft, true);

            // 2. Top-left (beside position): LAP plate + three small level stars beneath it.
            _lapPlate = UiKit.Box("LapPlate", _hudPanel, new Vector2(0f, 1f), 158f, 18f, 132f, 92f);
            UiKit.Plate(_lapPlate, UiKit.White, 18f, true);

            var lapHeadRt = UIFactory.Rect("Header", _lapPlate, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.96f),
                Vector2.zero, Vector2.zero);
            _lapHeaderLabel = UiKit.Label("Text", lapHeadRt, "Lap", 18, UiKit.Muted, TextAnchor.MiddleCenter, true);

            var lapValRt = UIFactory.Rect("Value", _lapPlate, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.70f),
                Vector2.zero, Vector2.zero);
            _lapLabel = UiKit.Label("Text", lapValRt, "1/3", 34, UiKit.Ink, TextAnchor.MiddleCenter);

            var pipRowRt = UIFactory.Rect("Pips", _lapPlate, new Vector2(0.10f, 0.07f), new Vector2(0.90f, 0.20f),
                Vector2.zero, Vector2.zero);
            _lapPips = new Image[MaxLapPips];
            for (int i = 0; i < MaxLapPips; i++)
            {
                var pipRt = UIFactory.Rect("Pip" + i, pipRowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
                var pipImg = pipRt.gameObject.AddComponent<Image>();
                pipImg.sprite = UiSprites.HudPillFill();
                pipImg.type = Image.Type.Sliced;
                pipImg.color = LapPipEmpty;
                pipImg.raycastTarget = false;
                pipRt.gameObject.SetActive(false);
                _lapPips[i] = pipImg;
            }

            BuildLiveStars(_hudPanel);

            // 3. Top-right: TIMER plate (centred; grows only when a last-lap line exists),
            //    GHOST DELTA underneath, COINS pill beside it, MINIMAP below.
            _timerPlate = UiKit.Box("TimerPlate", _hudPanel, new Vector2(1f, 1f), 18f, 18f, 186f, TimerCompactHeight);
            UiKit.Plate(_timerPlate, UiKit.White, 18f, true);

            _timeValRt = UIFactory.Rect("Clock", _timerPlate, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f),
                Vector2.zero, Vector2.zero);
            _timeLabel = UiKit.Label("Text", _timeValRt, "0:00.00", 30, UiKit.Ink, TextAnchor.MiddleCenter);

            _lastLapRt = UIFactory.Rect("LastLap", _timerPlate, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.40f),
                Vector2.zero, Vector2.zero);
            _lastLapLabel = UiKit.Label("Text", _lastLapRt, "", 18, UiKit.Muted,
                TextAnchor.MiddleCenter, true);
            _lastLapRt.gameObject.SetActive(false);
            _timerExpanded = false;

            // Ghost difference pill under the timer ("-0.42" green, "+0.42" red) while HasLapDelta.
            _ghostDeltaPlate = UiKit.Box("GhostDelta", _hudPanel, new Vector2(1f, 1f), 18f, 84f, 122f, 36f);
            UiKit.Plate(_ghostDeltaPlate, UiKit.White, 14f, true);
            _ghostDeltaLabel = UiKit.Label("Text", _ghostDeltaPlate, "-0.00", 20, UiKit.GoodText, TextAnchor.MiddleCenter);
            _ghostDeltaPlate.gameObject.SetActive(false);

            _coinsPlate = UiKit.Box("CoinsPlate", _hudPanel, new Vector2(1f, 1f), 216f, 18f, 118f, 54f);
            UiKit.Plate(_coinsPlate, UiKit.Ink, 27f, true);

            _coinIconRt = UIFactory.Rect("CoinIcon", _coinsPlate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            _coinIconRt.pivot = new Vector2(0f, 0.5f);
            _coinIconRt.sizeDelta = new Vector2(28f, 28f);
            _coinIconRt.anchoredPosition = new Vector2(14f, 0f);
            _coinIcon = UiKit.Coin(_coinIconRt);

            _coinNumRt = UIFactory.Rect("CoinCount", _coinsPlate, Vector2.zero, Vector2.one,
                new Vector2(50f, 0f), new Vector2(-12f, 0f));
            _coinLabel = UiKit.Label("Text", _coinNumRt, "0", 26, UiKit.White, TextAnchor.MiddleLeft);

            _minimap = gameObject.AddComponent<HudMinimap>();
            _minimap.Build(_hudPanel, new Vector2(-18f, -86f), new Vector2(156f, 134f));

            // 4. Pause & Restart buttons (64 x 64 touch targets, top-right next to coins).
            BuildTopActionButtons(_hudPanel);

            // 5. Speedometer & boost dial (132 units right of steering arrows on touch; 152 bottom-right desktop).
            BuildSpeedGauge(_hudPanel);

            // 6. Primary + secondary held power-up slots + promotion slide proxy.
            BuildPowerSlots(_hudPanel);

            // 7. Stunt messages under the map-free middle top (380 <= 420 units wide).
            BuildStuntFeed(_hudPanel);

            // 8. Pre-race Duel rival + Cup card at the left (shown during countdown, gone 1 s after GO).
            BuildPreRaceCard(_hudPanel);

            // 9. Coaching hint pill (top-centre during countdown only; never enters bottom middle third).
            _hintPlate = UIFactory.Rect("HintPlate", _hudPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            _hintPlate.pivot = new Vector2(0.5f, 1f);
            _hintPlate.anchoredPosition = new Vector2(0f, -96f);
            _hintPlate.sizeDelta = new Vector2(540f, 42f);
            UiKit.Plate(_hintPlate, UiKit.Ink, 16f, true);
            var hintTextRt = UIFactory.Rect("HintText", _hintPlate, Vector2.zero, Vector2.one,
                new Vector2(18f, 4f), new Vector2(-18f, -4f));
            _hintLabel = UiKit.Label("Text", hintTextRt, "", 18, UiKit.White, TextAnchor.MiddleCenter, true);
            _hintPlate.gameObject.SetActive(false);

            // 10. Touch driving controls (exact child name "TouchControls" under HUD).
            _touch = gameObject.AddComponent<TouchControls>();
            _touch.BuildUI(_hudPanel);
        }

        void BuildLiveStars(Transform parent)
        {
            _liveStarsRoot = UiKit.Box("LiveStars", parent, new Vector2(0f, 1f), 158f, 118f, 132f, 38f);
            UiKit.Plate(_liveStarsRoot, UiKit.Ink, 14f, true);

            _liveStarSlots = new RectTransform[3];
            _liveStarOn = new Image[3];
            _liveStarOff = new Image[3];

            for (int i = 0; i < 3; i++)
            {
                var slot = UIFactory.Rect("StarSlot" + i, _liveStarsRoot, new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                slot.sizeDelta = new Vector2(26f, 26f);
                slot.anchoredPosition = new Vector2((i - 1) * 36f, 0f);

                // Before earned: dark star interior with a crisp thin outline.
                var offRt = UIFactory.Rect("Off", slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var offImg = offRt.gameObject.AddComponent<Image>();
                offImg.sprite = UiKit.StarOutlineSprite();
                offImg.color = Color.white;
                offImg.preserveAspect = true;
                offImg.raycastTarget = false;

                // Earned for good: solid bright yellow star.
                var onRt = UIFactory.Rect("On", slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var onImg = UiKit.Star(onRt, true);
                onImg.enabled = false;

                _liveStarSlots[i] = slot;
                _liveStarOn[i] = onImg;
                _liveStarOff[i] = offImg;
                _liveStarStates[i] = 0;
            }
        }

        void BuildTopActionButtons(Transform parent)
        {
            // Exact name "RestartBtn" directly under HUD (required by PromoShot).
            _restartButtonRt = BuildCircleIconButton("RestartBtn", parent, new Vector2(-346f, -18f),
                UiIcons.Restart(), () =>
                {
                    if (GameDirector.Instance != null && !GameDirector.Instance.CanRestartCurrentRace) return;
                    if (OnRestart != null) OnRestart();
                });

            _pauseButtonRt = BuildCircleIconButton("PauseBtn", parent, new Vector2(-420f, -18f),
                UiIcons.Pause(), TogglePause);
        }

        RectTransform BuildCircleIconButton(string name, Transform parent, Vector2 anchoredPos,
                                            Sprite icon, Action onClick)
        {
            var rt = UIFactory.Rect(name, parent, new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(64f, 64f);

            UiKit.PlateButton(rt, "", 18, UiKit.White, UiKit.Ink, onClick);
            var iconRt = UIFactory.Rect("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            iconRt.sizeDelta = new Vector2(30f, 30f);
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = icon;
            iconImg.color = UiKit.Ink;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            Transform body = rt.Find("Body");
            if (body != null) iconRt.SetParent(body, false);

            return rt;
        }

        void RefreshRestartButtonState()
        {
            if (_restartButtonRt == null) return;
            bool canRestart = GameDirector.Instance == null || GameDirector.Instance.CanRestartCurrentRace;
            if (_restartButtonRt.gameObject.activeSelf != canRestart)
                _restartButtonRt.gameObject.SetActive(canRestart);
        }

        void BuildSpeedGauge(Transform parent)
        {
            _speedGauge = UIFactory.Rect("SpeedGauge", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _speedGauge.pivot = new Vector2(1f, 0f);
            _speedGauge.sizeDelta = new Vector2(152f, 152f);
            _speedGauge.anchoredPosition = new Vector2(-24f, 24f);

            var dialShadowRt = UIFactory.Rect("Shadow", _speedGauge, Vector2.zero, Vector2.one,
                new Vector2(0f, -6f), new Vector2(0f, -6f));
            var dialShadow = dialShadowRt.gameObject.AddComponent<Image>();
            dialShadow.sprite = UiSprites.CircleFilled();
            dialShadow.color = UiKit.Ink;
            dialShadow.raycastTarget = false;

            var dialBackRt = UIFactory.Rect("Back", _speedGauge, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dialBack = dialBackRt.gameObject.AddComponent<Image>();
            dialBack.sprite = UiSprites.CircleFilled();
            dialBack.color = DialFaceDark;
            dialBack.raycastTarget = false;

            // Outer 270-degree speedometer track & fill (7:30 CW to 4:30).
            CreateArcImage("SpeedTrack", _speedGauge, UiSprites.ArcRingThick(), DialTrackDark, 0.75f);
            _speedFill = CreateArcImage("SpeedFill", _speedGauge, UiSprites.ArcRingThick(), UiKit.White, 0f);

            // Inner 270-degree boost / tank reload arc.
            CreateArcImage("BoostTrack", _speedGauge, UiSprites.ArcRingThin(), DialTrackDark, 0.75f);
            _boostFill = CreateArcImage("BoostFill", _speedGauge, UiSprites.ArcRingThin(), UiKit.Sky, 0f);

            var dialRimRt = UIFactory.Rect("Rim", _speedGauge, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dialRim = dialRimRt.gameObject.AddComponent<Image>();
            dialRim.sprite = UiSprites.RingRim();
            dialRim.color = UiKit.Ink;
            dialRim.raycastTarget = false;

            var spdNumRt = UIFactory.Rect("SpeedNum", _speedGauge, new Vector2(0.14f, 0.34f), new Vector2(0.86f, 0.80f),
                Vector2.zero, Vector2.zero);
            _speedLabel = UiKit.Label("Text", spdNumRt, "0", 40, UiKit.White, TextAnchor.MiddleCenter);

            // Boost / cannon icon below the speed digits (no tiny sub-18 text inside the dial).
            _dialModeIconRt = UIFactory.Rect("ModeIcon", _speedGauge, new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f),
                Vector2.zero, Vector2.zero);
            _dialModeIconRt.sizeDelta = new Vector2(24f, 24f);
            _dialModeIcon = _dialModeIconRt.gameObject.AddComponent<Image>();
            _dialModeIcon.sprite = UiIcons.Flame();
            _dialModeIcon.color = UiKit.Sky;
            _dialModeIcon.preserveAspect = true;
            _dialModeIcon.raycastTarget = false;
        }

        static Image CreateArcImage(string name, Transform parent, Sprite sprite, Color color, float fillAmount)
        {
            var rt = UIFactory.Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            rt.localEulerAngles = new Vector3(0f, 0f, -45f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Bottom;
            img.fillClockwise = true;
            img.fillAmount = fillAmount;
            img.raycastTarget = false;
            return img;
        }

        void BuildPowerSlots(Transform parent)
        {
            // Secondary held slot (84 units, touching upper-left of primary slot).
            _nextPowerSlot = UIFactory.Rect("NextPowerSlot", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _nextPowerSlot.pivot = new Vector2(0.5f, 0.5f);
            _nextPowerSlot.sizeDelta = new Vector2(SecondaryPowerSize, SecondaryPowerSize);
            _nextPowerSlot.anchoredPosition = new Vector2(-332f, 318f);

            var nextShadowRt = UIFactory.Rect("Shadow", _nextPowerSlot, Vector2.zero, Vector2.one,
                new Vector2(0f, -5f), new Vector2(0f, -5f));
            var nextShadow = nextShadowRt.gameObject.AddComponent<Image>();
            nextShadow.sprite = UiSprites.CircleFilled();
            nextShadow.color = UiKit.Ink;
            nextShadow.raycastTarget = false;

            var nextFillRt = UIFactory.Rect("Fill", _nextPowerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _nextPowerSwatch = nextFillRt.gameObject.AddComponent<Image>();
            _nextPowerSwatch.sprite = UiSprites.CircleFilled();
            _nextPowerSwatch.color = DialFaceDark;
            _nextPowerSwatch.raycastTarget = false;

            var nextRimRt = UIFactory.Rect("Rim", _nextPowerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var nextRim = nextRimRt.gameObject.AddComponent<Image>();
            nextRim.sprite = UiSprites.RingRim();
            nextRim.color = UiKit.Ink;
            nextRim.raycastTarget = false;

            _nextPowerIconRt = UIFactory.Rect("Icon", _nextPowerSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _nextPowerIconRt.sizeDelta = new Vector2(46f, 46f);
            _nextPowerIcon = _nextPowerIconRt.gameObject.AddComponent<Image>();
            _nextPowerIcon.preserveAspect = true;
            _nextPowerIcon.raycastTarget = false;
            var nextOut = _nextPowerIconRt.gameObject.AddComponent<Outline>();
            nextOut.effectColor = UiKit.Ink;
            nextOut.effectDistance = new Vector2(1.8f, -1.8f);

            _nextPowerAmmoBadge = UIFactory.Rect("AmmoBadge", _nextPowerSlot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            _nextPowerAmmoBadge.pivot = new Vector2(0.5f, 0.5f);
            _nextPowerAmmoBadge.anchoredPosition = new Vector2(-8f, -8f);
            _nextPowerAmmoBadge.sizeDelta = new Vector2(44f, 28f);
            UiKit.Plate(_nextPowerAmmoBadge, UiKit.Red, 10f, false);
            _nextPowerAmmoLabel = UiKit.Label("Text", _nextPowerAmmoBadge, "x5", 18, UiKit.White, TextAnchor.MiddleCenter);
            _nextPowerAmmoBadge.gameObject.SetActive(false);

            _nextPowerSlot.gameObject.SetActive(false);

            // Primary slot (exact name "PowerSlot" directly under HUD, child "KeyHint" for PromoShot).
            // Drawn at 45% opacity with only the ring when nothing is held so scenery stays clear.
            _powerSlot = UIFactory.Rect("PowerSlot", parent, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, Vector2.zero);
            _powerSlot.pivot = new Vector2(0.5f, 0.5f);
            _powerSlot.sizeDelta = new Vector2(PrimaryPowerSize, PrimaryPowerSize);
            _powerSlot.anchoredPosition = new Vector2(126f, 86f);

            var shadowRt = UIFactory.Rect("Shadow", _powerSlot, Vector2.zero, Vector2.one,
                new Vector2(0f, -6f), new Vector2(0f, -6f));
            _powerShadow = shadowRt.gameObject.AddComponent<Image>();
            _powerShadow.sprite = UiSprites.CircleFilled();
            _powerShadow.color = UiKit.Ink;
            _powerShadow.raycastTarget = false;
            _powerShadow.enabled = false;

            var swatchRt = UIFactory.Rect("Fill", _powerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _powerSwatch = swatchRt.gameObject.AddComponent<Image>();
            _powerSwatch.sprite = UiSprites.CircleFilled();
            _powerSwatch.color = DialFaceDark;
            _powerSwatch.raycastTarget = false;
            _powerSwatch.enabled = false;

            var rimRt = UIFactory.Rect("Rim", _powerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _powerRim = rimRt.gameObject.AddComponent<Image>();
            _powerRim.sprite = UiSprites.RingRim();
            _powerRim.color = EmptyRingInk;
            _powerRim.raycastTarget = false;

            _powerIconRt = UIFactory.Rect("PowerIcon", _powerSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _powerIconRt.sizeDelta = new Vector2(66f, 66f);
            _powerIcon = _powerIconRt.gameObject.AddComponent<Image>();
            _powerIcon.raycastTarget = false;
            _powerIcon.preserveAspect = true;
            _powerIcon.enabled = false;
            var iconOutline = _powerIconRt.gameObject.AddComponent<Outline>();
            iconOutline.effectColor = UiKit.Ink;
            iconOutline.effectDistance = new Vector2(2f, -2f);

            _powerAmmoBadge = UIFactory.Rect("AmmoBadge", _powerSlot, new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            _powerAmmoBadge.pivot = new Vector2(0.5f, 0.5f);
            _powerAmmoBadge.anchoredPosition = new Vector2(-10f, -10f);
            _powerAmmoBadge.sizeDelta = new Vector2(48f, 30f);
            UiKit.Plate(_powerAmmoBadge, UiKit.Red, 12f, false);
            _powerAmmoLabel = UiKit.Label("Text", _powerAmmoBadge, "x5", 18, UiKit.White, TextAnchor.MiddleCenter);
            _powerAmmoBadge.gameObject.SetActive(false);

            // Exact child name "KeyHint" under "PowerSlot" (required by PromoShot).
            _powerKeyHintPlate = UIFactory.Rect("KeyHint", _powerSlot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, Vector2.zero);
            _powerKeyHintPlate.pivot = new Vector2(0.5f, 0.5f);
            _powerKeyHintPlate.anchoredPosition = new Vector2(0f, 2f);
            _powerKeyHintPlate.sizeDelta = new Vector2(84f, 30f);
            UiKit.Plate(_powerKeyHintPlate, UiKit.Ink, 12f, false);
            _powerKeyHintLabel = UiKit.Label("Text", _powerKeyHintPlate, "Shift", 18, UiKit.White,
                TextAnchor.MiddleCenter, true);

            // Compact item name pill.
            _powerNamePlate = UIFactory.Rect("PowerName", _powerSlot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, Vector2.zero);
            _powerNamePlate.pivot = new Vector2(0f, 0.5f);
            _powerNamePlate.anchoredPosition = new Vector2(12f, 0f);
            _powerNamePlate.sizeDelta = new Vector2(142f, 34f);
            UiKit.Plate(_powerNamePlate, UiKit.White, 14f, true);
            _powerLabel = UiKit.Label("Text", _powerNamePlate, "", 18, UiKit.Ink, TextAnchor.MiddleCenter);
            _powerNamePlate.gameObject.SetActive(false);

            // Transparent hit area so tapping the round slot fires the held power on touchscreens.
            var tapRt = UIFactory.Rect("TapTarget", _powerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tapImg = tapRt.gameObject.AddComponent<Image>();
            tapImg.sprite = UiSprites.CircleFilled();
            tapImg.color = new Color(1f, 1f, 1f, 0f);
            tapImg.raycastTarget = true;
            var powerTap = tapRt.gameObject.AddComponent<HoldButton>();
            powerTap.OnPressed = () => { if (_touch != null) _touch.QueuePowerPress(); };

            // Promotion slide proxy: slides visually from _nextPowerSlot into _powerSlot when slot 1 fires.
            _promoteProxy = UIFactory.Rect("PowerPromoteProxy", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _promoteProxy.pivot = new Vector2(0.5f, 0.5f);
            _promoteProxy.sizeDelta = new Vector2(PrimaryPowerSize, PrimaryPowerSize);
            var pFillRt = UIFactory.Rect("Fill", _promoteProxy, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _promoteSwatch = pFillRt.gameObject.AddComponent<Image>();
            _promoteSwatch.sprite = UiSprites.CircleFilled();
            _promoteSwatch.raycastTarget = false;
            var pRimRt = UIFactory.Rect("Rim", _promoteProxy, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var pRim = pRimRt.gameObject.AddComponent<Image>();
            pRim.sprite = UiSprites.RingRim();
            pRim.color = UiKit.Ink;
            pRim.raycastTarget = false;
            _promoteIconRt = UIFactory.Rect("Icon", _promoteProxy, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _promoteIconRt.sizeDelta = new Vector2(66f, 66f);
            _promoteIcon = _promoteIconRt.gameObject.AddComponent<Image>();
            _promoteIcon.preserveAspect = true;
            _promoteIcon.raycastTarget = false;
            _promoteProxy.gameObject.SetActive(false);
        }

        void BuildStuntFeed(Transform parent)
        {
            _stuntBasePos = new Vector2(0f, -96f);
            _stuntPlate = UIFactory.Rect("StuntFeed", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            _stuntPlate.pivot = new Vector2(0.5f, 1f);
            _stuntPlate.anchoredPosition = _stuntBasePos;
            _stuntPlate.sizeDelta = new Vector2(380f, 64f); // strictly <= 420 units wide
            UiKit.Plate(_stuntPlate, UiKit.White, 16f, true);

            _stuntGroup = _stuntPlate.gameObject.AddComponent<CanvasGroup>();
            _stuntGroup.blocksRaycasts = false;
            _stuntGroup.interactable = false;

            var nameRt = UIFactory.Rect("StuntName", _stuntPlate, new Vector2(0.05f, 0.48f), new Vector2(0.73f, 0.92f),
                Vector2.zero, Vector2.zero);
            _stuntNameLabel = UiKit.Label("Text", nameRt, "", 22, UiKit.Ink, TextAnchor.MiddleLeft);

            var ptsRt = UIFactory.Rect("StuntPoints", _stuntPlate, new Vector2(0.05f, 0.14f), new Vector2(0.73f, 0.50f),
                Vector2.zero, Vector2.zero);
            _stuntPointsLabel = UiKit.Label("Text", ptsRt, "", 18, UiKit.Muted, TextAnchor.MiddleLeft, true);

            var multRt = UIFactory.Rect("StuntMult", _stuntPlate, new Vector2(0.75f, 0.18f), new Vector2(0.95f, 0.84f),
                Vector2.zero, Vector2.zero);
            _stuntMultFill = UiKit.Plate(multRt, UiKit.Yellow, 12f, false);
            _stuntMultLabel = UiKit.Label("Text", multRt, "x1", 22, UiKit.Ink, TextAnchor.MiddleCenter);

            // Thin chain timer bar along the bottom inside the plate.
            var barRt = UIFactory.Rect("ChainBar", _stuntPlate, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.13f),
                Vector2.zero, Vector2.zero);
            _stuntChainBar = barRt.gameObject.AddComponent<Image>();
            _stuntChainBar.sprite = UiSprites.HudPillFill();
            _stuntChainBar.type = Image.Type.Filled;
            _stuntChainBar.fillMethod = Image.FillMethod.Horizontal;
            _stuntChainBar.fillAmount = 0f;
            _stuntChainBar.color = UiKit.Sky;
            _stuntChainBar.raycastTarget = false;

            _stuntPlate.gameObject.SetActive(false);
            _stuntFeedActive = false;
        }

        void BuildPreRaceCard(Transform parent)
        {
            _preRaceRoot = UiKit.Box("PreRaceCard", parent, new Vector2(0f, 1f), 20f, 168f, 404f, 204f);
            _preRaceGroup = _preRaceRoot.gameObject.AddComponent<CanvasGroup>();
            _preRaceGroup.blocksRaycasts = false;
            _preRaceGroup.interactable = false;

            // Optional Cup strip at top of pre-race card (e.g. "Meadow Cup" | "Race 2 of 4").
            _preRaceCupPlate = UiKit.Box("CupBanner", _preRaceRoot, new Vector2(0f, 1f), 0f, 0f, 404f, 44f);
            UiKit.Plate(_preRaceCupPlate, UiKit.Sky, 16f, true);
            var cupLeftRt = UIFactory.Rect("CupName", _preRaceCupPlate, new Vector2(0f, 0f), new Vector2(0.62f, 1f),
                new Vector2(16f, 0f), Vector2.zero);
            _preRaceCupNameLabel = UiKit.Label("Text", cupLeftRt, "", 20, UiKit.Ink, TextAnchor.MiddleLeft);
            var cupRightRt = UIFactory.Rect("CupRace", _preRaceCupPlate, new Vector2(0.60f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(-16f, 0f));
            _preRaceCupCountLabel = UiKit.Label("Text", cupRightRt, "", 18, UiKit.Ink, TextAnchor.MiddleRight, true);
            _preRaceCupPlate.gameObject.SetActive(false);

            // Duel rival card.
            _preRaceDuelPlate = UiKit.Box("DuelCard", _preRaceRoot, new Vector2(0f, 1f), 0f, 54f, 404f, 146f);
            UiKit.Plate(_preRaceDuelPlate, UiKit.White, 20f, true);

            _preRacePortraitRt = UIFactory.Rect("Portrait", _preRaceDuelPlate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            _preRacePortraitRt.pivot = new Vector2(0f, 0.5f);
            _preRacePortraitRt.anchoredPosition = new Vector2(16f, 0f);
            _preRacePortraitRt.sizeDelta = new Vector2(96f, 96f);

            // Fallback plate if portrait resource is missing (own child so its outline hides cleanly).
            _preRacePortraitFallbackRt = UIFactory.Rect("Fallback", _preRacePortraitRt, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            _preRacePortraitFallback = UiKit.Plate(_preRacePortraitFallbackRt, UiKit.Sky, 14f, false);
            _preRacePortraitInitial = UiKit.Label("Initial", _preRacePortraitFallbackRt, "N", 44, UiKit.White,
                TextAnchor.MiddleCenter);

            var nameRt = UIFactory.Rect("Name", _preRaceDuelPlate, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(126f, -42f), new Vector2(-14f, -10f));
            _preRaceDuelNameLabel = UiKit.Label("Text", nameRt, "", 24, UiKit.Ink, TextAnchor.MiddleLeft);

            var habitRt = UIFactory.Rect("Habit", _preRaceDuelPlate, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(126f, 40f), new Vector2(-14f, -44f));
            _preRaceDuelHabitLabel = UiKit.Label("Text", habitRt, "", 18, UiKit.Muted, TextAnchor.UpperLeft, true);
            _preRaceDuelHabitLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _preRaceDuelHabitLabel.verticalOverflow = VerticalWrapMode.Overflow;
            _preRaceDuelHabitLabel.lineSpacing = 0.78f;

            var rewardRow = UIFactory.Rect("RewardRow", _preRaceDuelPlate, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(126f, 10f), new Vector2(-14f, 38f));
            var rwCoinRt = UIFactory.Rect("Coin", rewardRow, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            rwCoinRt.pivot = new Vector2(0f, 0.5f);
            rwCoinRt.anchoredPosition = Vector2.zero;
            rwCoinRt.sizeDelta = new Vector2(22f, 22f);
            UiKit.Coin(rwCoinRt);
            var rwTextRt = UIFactory.Rect("TextHolder", rewardRow, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(28f, 0f), Vector2.zero);
            _preRaceDuelRewardLabel = UiKit.Label("Text", rwTextRt, "", 18, UiKit.GoodText, TextAnchor.MiddleLeft);

            _preRaceRoot.gameObject.SetActive(false);
        }

        /// <summary>
        /// Places HUD widgets for touch (132-unit dial right of steer arrows, middle third of lower
        /// half completely empty, 84-unit next power circle touching upper-left of main power slot)
        /// vs desktop.
        /// </summary>
        void ApplyHudLayout(bool touchLayout)
        {
            _usingTouchLayout = touchLayout;
            if (_touch != null) _touch.SetVisible(touchLayout);

            if (touchLayout)
            {
                // Speed dial right of the steering arrows (SteerRight ends at x=270 -> dial spans 286..418 < 426.7).
                UIFactory.SetAnchor(_speedGauge, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(352f, 82f), new Vector2(132f, 132f));
                if (_speedLabel != null) _speedLabel.fontSize = 40;
                if (_dialModeIconRt != null) _dialModeIconRt.sizeDelta = new Vector2(24f, 24f);

                // Power-up slot stays in the pocket next to Gas/Drift; secondary 84-unit circle touches upper-left.
                UIFactory.SetAnchor(_powerSlot, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(-264f, 250f), new Vector2(PrimaryPowerSize, PrimaryPowerSize));
                UIFactory.SetAnchor(_nextPowerSlot, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(-264f + SecondaryOffsetX, 250f + SecondaryOffsetY),
                    new Vector2(SecondaryPowerSize, SecondaryPowerSize));
                if (_promoteProxy != null)
                {
                    _promoteProxy.anchorMin = new Vector2(1f, 0f);
                    _promoteProxy.anchorMax = new Vector2(1f, 0f);
                }

                UIFactory.SetAnchor(_powerNamePlate, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -6f), new Vector2(136f, 32f));
                if (_powerLabel != null) _powerLabel.fontSize = 18;

                if (_powerKeyHintPlate != null) _powerKeyHintPlate.gameObject.SetActive(false);
            }
            else
            {
                // Desktop: speed dial bottom-right, power-up slot bottom-left with Shift hint.
                UIFactory.SetAnchor(_speedGauge, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-24f, 24f), new Vector2(152f, 152f));
                if (_speedLabel != null) _speedLabel.fontSize = 46;
                if (_dialModeIconRt != null) _dialModeIconRt.sizeDelta = new Vector2(28f, 28f);

                UIFactory.SetAnchor(_powerSlot, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(126f, 86f), new Vector2(PrimaryPowerSize, PrimaryPowerSize));
                UIFactory.SetAnchor(_nextPowerSlot, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(126f + SecondaryOffsetX, 86f + SecondaryOffsetY),
                    new Vector2(SecondaryPowerSize, SecondaryPowerSize));
                if (_promoteProxy != null)
                {
                    _promoteProxy.anchorMin = new Vector2(0f, 0f);
                    _promoteProxy.anchorMax = new Vector2(0f, 0f);
                }

                UIFactory.SetAnchor(_powerNamePlate, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f, 0f), new Vector2(142f, 34f));
                if (_powerLabel != null) _powerLabel.fontSize = 18;

                if (_powerKeyHintLabel != null) _powerKeyHintLabel.text = "Shift";
                if (_powerKeyHintPlate != null) _powerKeyHintPlate.gameObject.SetActive(true);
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
                _preRaceDuelPlate.anchoredPosition = new Vector2(0f, hasCup ? -54f : 0f);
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
            _preRaceRoot.anchoredPosition = new Vector2(20f, -168f);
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
                float w = Mathf.Clamp(text.Length * 10.5f + 44f, 260f, 620f);
                _hintPlate.sizeDelta = new Vector2(w, 42f);
            }
        }

        /// <summary>Kept for backwards compatibility; level goals now live as three stars under the lap plate.</summary>
        public void SetGoalLine(string text)
        {
            // Live star indicators under the lap plate replaced the old uppercase text strip.
        }

        public void SetTankMode(bool tank)
        {
            if (_touch != null) _touch.SetTankMode(tank);
        }

        public void SetFlightMode(bool flying)
        {
            if (_touch != null) _touch.SetFlightMode(flying);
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
                if (_minimap != null) _minimap.SetVisible(false);
                if (_lapHeaderLabel != null) _lapHeaderLabel.text = "Mode";
                if (_lapLabel != null)
                {
                    _lapLabel.fontSize = 26;
                    _lapLabel.text = "Battle";
                }
                if (_lapPips != null)
                {
                    for (int i = 0; i < _lapPips.Length; i++)
                        if (_lapPips[i] != null) _lapPips[i].gameObject.SetActive(false);
                }
                if (_posNumLabel != null) _posNumLabel.fontSize = 38;
                if (_posSuffixLabel != null) _posSuffixLabel.text = "HP";
                if (_posTotalLabel != null) _posTotalLabel.text = "";
                SetTimerExpanded(true);
                if (_lastLapLabel != null) _lastLapLabel.text = "Time left";
                if (_coinIcon != null) _coinIcon.enabled = false;
                if (_coinsPlate != null) _coinsPlate.sizeDelta = new Vector2(138f, 54f);
                if (_coinNumRt != null) _coinNumRt.offsetMin = new Vector2(12f, 0f);
                if (_coinLabel != null)
                {
                    _coinLabel.fontSize = 22;
                    _coinLabel.alignment = TextAnchor.MiddleCenter;
                }
            }

            int hpInt = Mathf.Max(0, Mathf.CeilToInt(hp));
            if (hpInt != _lastBattleHp)
            {
                _lastBattleHp = hpInt;
                if (_posNumLabel != null) _posNumLabel.text = CachedInt(hpInt);
                if (_posFill != null) _posFill.color = hp > 40f ? UiKit.Green : UiKit.Red;
                if (_posNumLabel != null) _posNumLabel.color = hp > 40f ? UiKit.Ink : UiKit.White;
                if (_posSuffixLabel != null) _posSuffixLabel.color = hp > 40f ? UiKit.Ink : UiKit.White;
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
            _lastCanFireBoost = false;
            _stuntFeedTimer = 0f;
            _stuntPopTimer = 0f;
            _stuntFeedActive = false;
            if (_stuntPlate != null) _stuntPlate.gameObject.SetActive(false);
            if (_touch != null) _touch.SetBoostMeter(0f, false, false);

            _rouletteActive = false;
            _promoteActive = false;
            if (_promoteProxy != null) _promoteProxy.gameObject.SetActive(false);
            _powerLandPopTimer = 0f;
            _lastHeldPower = PowerUpType.None;
            _lastNextPower = PowerUpType.None;
            _powerJustUsed = false;

            _wrongWayTimer = 0f;
            _wrongWayCheckTimer = 0f;
            HideWrongWay();

            if (_posBadge != null)
            {
                _posBadge.localScale = Vector3.one;
                _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt);
            }
            if (_posNumLabel != null)
            {
                _posNumLabel.fontSize = 58;
                _posNumLabel.color = UiKit.Ink;
            }
            if (_posSuffixLabel != null) _posSuffixLabel.color = UiKit.Ink;
            if (_posTotalLabel != null) _posTotalLabel.color = UiKit.Ink;
            if (_lapHeaderLabel != null) _lapHeaderLabel.text = "Lap";
            if (_lapLabel != null) _lapLabel.fontSize = 34;
            if (_timeLabel != null) _timeLabel.text = "0:00.00";
            SetTimerExpanded(false);
            if (_lastLapLabel != null)
            {
                _lastLapLabel.text = "";
                _lastLapLabel.color = UiKit.Muted;
            }
            if (_coinsPlate != null) _coinsPlate.sizeDelta = new Vector2(118f, 54f);
            if (_coinIcon != null) _coinIcon.enabled = true;
            if (_coinIconRt != null) _coinIconRt.localScale = Vector3.one;
            if (_coinNumRt != null) _coinNumRt.offsetMin = new Vector2(50f, 0f);
            if (_coinLabel != null)
            {
                _coinLabel.fontSize = 26;
                _coinLabel.alignment = TextAnchor.MiddleLeft;
                _coinLabel.text = "0";
            }
            if (_speedLabel != null) _speedLabel.text = "0";
            if (_speedFill != null) _speedFill.fillAmount = 0f;
            if (_boostFill != null) _boostFill.fillAmount = 0f;

            _lastTankMode = _playerGun != null;
            _lastTankReady = false;
            if (_dialModeIcon != null)
            {
                _dialModeIcon.sprite = _lastTankMode ? UiIcons.Cannon() : UiIcons.Flame();
                _dialModeIcon.color = _lastTankMode ? UiKit.Red : UiKit.Sky;
            }

            UpdateRightTopStackPositions();
            RefreshRestartButtonState();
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
                    UiKit.Pop(_nextPowerSlot, 0.16f);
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
            if (_powerShadow != null) _powerShadow.enabled = !empty;
            if (_powerSwatch != null) _powerSwatch.enabled = !empty;
            if (_powerRim != null) _powerRim.color = empty ? EmptyRingInk : UiKit.Ink;
        }

        void StartPowerPromoteSlide(PowerUpType promoted)
        {
            _promoteTarget = promoted;
            _promoteActive = true;
            _promoteElapsed = 0f;
            _promoteFromPos = _nextPowerSlot != null ? _nextPowerSlot.anchoredPosition : Vector2.zero;
            _promoteToPos = _powerSlot != null ? _powerSlot.anchoredPosition : Vector2.zero;
            _promoteFromScale = SecondaryPowerSize / PrimaryPowerSize;

            // Keep only the faint ring underneath while the second circle glides into its spot.
            SetPowerSlotEmptyVisual(true);
            if (_powerIcon != null) _powerIcon.enabled = false;
            if (_powerNamePlate != null) _powerNamePlate.gameObject.SetActive(false);
            if (_powerAmmoBadge != null) _powerAmmoBadge.gameObject.SetActive(false);

            if (_promoteProxy != null)
            {
                _promoteProxy.anchoredPosition = _promoteFromPos;
                _promoteProxy.localScale = new Vector3(_promoteFromScale, _promoteFromScale, 1f);
                if (_promoteSwatch != null) _promoteSwatch.color = PowerSlotFillColor(promoted);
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
            if (_powerNamePlate != null) _powerNamePlate.gameObject.SetActive(false);
            if (_powerAmmoBadge != null) _powerAmmoBadge.gameObject.SetActive(false);
        }

        void ApplyPowerSlotImmediate(PowerUpType type)
        {
            _lastHeldPower = type;
            bool hasPower = type != PowerUpType.None;

            SetPowerSlotEmptyVisual(!hasPower);
            if (_powerSwatch != null && hasPower)
                _powerSwatch.color = PowerSlotFillColor(type);

            if (_powerIcon != null)
            {
                Sprite sprite = PowerUpIcons.Get(type);
                _powerIcon.sprite = sprite;
                _powerIcon.enabled = sprite != null;
                if (_powerIconRt != null)
                {
                    _powerIconRt.anchoredPosition = Vector2.zero;
                    _powerIconRt.localScale = Vector3.one;
                }
            }

            if (_powerNamePlate != null)
            {
                _powerNamePlate.gameObject.SetActive(hasPower);
                if (hasPower && _powerLabel != null)
                    _powerLabel.text = PowerDisplayTitle(type);
            }

            RefreshPowerAmmo();
        }

        void ApplyNextPowerImmediate(PowerUpType next)
        {
            _lastNextPower = next;
            if (_nextPowerSlot == null) return;

            bool hasNext = next != PowerUpType.None;
            if (_nextPowerSlot.gameObject.activeSelf != hasNext)
                _nextPowerSlot.gameObject.SetActive(hasNext);

            if (!hasNext) return;

            if (_nextPowerSwatch != null) _nextPowerSwatch.color = PowerSlotFillColor(next);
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

        static Color PowerSlotFillColor(PowerUpType type)
        {
            Color baseCol = PowerUpUser.DisplayColor(type);
            Color mixed = Color.Lerp(baseCol, DialFaceDark, 0.14f);
            mixed.a = 1f;
            return mixed;
        }

        static string PowerDisplayTitle(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Turbo: return "Turbo";
                case PowerUpType.Shield: return "Shield";
                case PowerUpType.Rocket: return "Rocket";
                case PowerUpType.Banana: return "Banana";
                case PowerUpType.Oil: return "Oil slick";
                case PowerUpType.Shockwave: return "Shockwave";
                case PowerUpType.Freeze: return "Freeze";
                case PowerUpType.Magnet: return "Magnet";
                case PowerUpType.Giant: return "Giant";
                case PowerUpType.Teleport: return "Warp";
                case PowerUpType.Mine: return "Mine";
                case PowerUpType.Tornado: return "Twister";
                case PowerUpType.Ghost: return "Ghost";
                case PowerUpType.Bullets: return "Bullets";
                case PowerUpType.GuidedMissile: return "Missile";
                case PowerUpType.Arrow: return "Arrow";
                case PowerUpType.SwordGuard: return "Swords";
                default: return "";
            }
        }

        // ==============================================================================
        //  PER-FRAME ZERO-ALLOC HUD UPDATE
        // ==============================================================================
        void UpdateHud()
        {
            if (_hudPanel == null || !_hudPanel.gameObject.activeSelf) return;

            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            UpdateSpeedAndBoost(dt);
            UpdatePowerSlot(udt);
            UpdatePositionPunch(udt);
            UpdateCoinPop(udt);
            UpdateStuntFeed(udt);
            UpdatePreRaceCard(udt);

            if (_battleMode) return;

            var manager = RaceManager.Instance;
            if (manager == null) return;

            UpdatePosition(manager);
            UpdateLap(manager);
            UpdateLiveStars(manager);
            UpdateTimers(manager);
            UpdateGhostDelta();
            UpdateCoins();
            if (_minimap != null) _minimap.RefreshRacers(manager.Racers);
            UpdateWrongWay(manager, dt);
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
            _preRaceRoot.anchoredPosition = new Vector2(Mathf.Lerp(20f, -420f, u * u), -168f);
            if (_preRaceGroup != null) _preRaceGroup.alpha = 1f - u;

            if (u >= 1f)
                HidePreRaceCardImmediate();
        }

        void UpdatePosition(RaceManager manager)
        {
            if (_playerProgress == null) return;

            int pos = Mathf.Max(1, _playerProgress.Position);
            int total = Mathf.Max(1, manager.Racers.Count);

            if (pos != _lastPos)
            {
                if (_lastPos > 0)
                {
                    _posPunchGain = pos < _lastPos;
                    _posPunchTimer = PosPunchDuration;
                }

                _lastPos = pos;
                if (_posNumLabel != null) _posNumLabel.text = CachedInt(pos);
                if (_posSuffixLabel != null) _posSuffixLabel.text = manager.PositionSuffix(pos);
                if (_posFill != null) _posFill.color = PositionBadgeColor(pos);
            }

            if (total != _lastRacerCount)
            {
                _lastRacerCount = total;
                if (_posTotalLabel != null) _posTotalLabel.text = CachedSlash(total);
            }
        }

        void UpdatePositionPunch(float udt)
        {
            if (_posPunchTimer <= 0f || _posBadge == null) return;

            _posPunchTimer = Mathf.Max(0f, _posPunchTimer - udt);
            float u = 1f - (_posPunchTimer / PosPunchDuration);

            float scale;
            if (u < 0.24f) scale = Mathf.Lerp(1f, 1.22f, u / 0.24f);
            else if (u < 0.62f) scale = Mathf.Lerp(1.22f, 0.96f, (u - 0.24f) / 0.38f);
            else scale = Mathf.Lerp(0.96f, 1f, (u - 0.62f) / 0.38f);

            _posBadge.localScale = new Vector3(scale, scale, 1f);
            float tiltKick = Mathf.Sin(u * Mathf.PI) * (_posPunchGain ? 4f : -4f);
            _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt + tiltKick);

            if (_posPunchTimer <= 0f)
            {
                _posBadge.localScale = Vector3.one;
                _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt);
            }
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
            RefreshLapPips(currentLap, totalLaps);

            if (totalLaps > 1 && currentLap == totalLaps && !_finalLapShown && manager.State == RaceState.Racing)
                ShowFinalLapBanner();
        }

        void RefreshLapPips(int currentLap, int totalLaps)
        {
            if (_lapPips == null) return;

            int shown = Mathf.Clamp(totalLaps, 1, MaxLapPips);
            const float rowWidth = 96f;
            const float gap = 5f;
            float pipWidth = Mathf.Clamp((rowWidth - gap * (shown - 1)) / shown, 8f, 26f);
            float totalSpan = shown * pipWidth + (shown - 1) * gap;
            float startX = -totalSpan * 0.5f + pipWidth * 0.5f;
            bool isFinal = totalLaps > 1 && currentLap >= totalLaps;

            for (int i = 0; i < MaxLapPips; i++)
            {
                Image pip = _lapPips[i];
                if (pip == null) continue;
                bool active = i < shown;
                if (pip.gameObject.activeSelf != active) pip.gameObject.SetActive(active);
                if (!active) continue;

                var rt = (RectTransform)pip.transform;
                rt.sizeDelta = new Vector2(pipWidth, 9f);
                rt.anchoredPosition = new Vector2(startX + i * (pipWidth + gap), 0f);

                if (i < currentLap - 1) pip.color = UiKit.Green;
                else if (i == currentLap - 1) pip.color = isFinal ? UiKit.Red : UiKit.Yellow;
                else pip.color = LapPipEmpty;
            }
        }

        void UpdateLiveStars(RaceManager manager)
        {
            if (!_liveStarsEnabled || _playerProgress == null) return;

            // Star 0: Win the race (filled only when finished 1st; grey if someone else already won).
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

            // Star 1: Beat target time (goes grey as soon as the target time is over).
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
                    offImg.color = Color.white;
                }
            }
        }

        void SetTimerExpanded(bool expanded)
        {
            if (_timerExpanded == expanded && _timerPlate != null) return;
            _timerExpanded = expanded;
            if (_timerPlate != null)
                _timerPlate.sizeDelta = new Vector2(186f, expanded ? TimerExpandedHeight : TimerCompactHeight);
            if (_timeValRt != null)
            {
                _timeValRt.anchorMin = new Vector2(0.06f, expanded ? 0.38f : 0.06f);
                _timeValRt.anchorMax = new Vector2(0.94f, 0.94f);
            }
            if (_lastLapRt != null)
                _lastLapRt.gameObject.SetActive(expanded);

            UpdateRightTopStackPositions();
        }

        void UpdateRightTopStackPositions()
        {
            float timerBottom = 18f + (_timerExpanded ? TimerExpandedHeight : TimerCompactHeight);
            if (_ghostDeltaPlate != null)
                _ghostDeltaPlate.anchoredPosition = new Vector2(-18f, -(timerBottom + 8f));
            if (_minimap != null)
            {
                float mapTop = _ghostDeltaVisible ? (timerBottom + 50f) : (timerBottom + 10f);
                _minimap.SetPosition(new Vector2(-18f, -mapTop));
            }
        }

        void UpdateTimers(RaceManager manager)
        {
            float raceTime = Mathf.Max(0f, manager.RaceTime);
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
                        _lastLapLabel.color = UiKit.Muted;
                    }
                    else
                    {
                        SetTimerExpanded(true);
                        _lastLapLabel.text = "Last " + FormatClock(lapTime);
                        bool isBest = lapTime <= _playerProgress.BestLapTime + 0.005f;
                        _lastLapLabel.color = isBest ? UiKit.GoodText : UiKit.Muted;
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
                    _ghostDeltaLabel.color = ahead ? UiKit.GoodText : UiKit.Red;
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

        void UpdateSpeedAndBoost(float dt)
        {
            if (_playerCar == null) return;

            int kmh = Mathf.Max(0, Mathf.RoundToInt(_playerCar.SpeedKmh));
            if (kmh != _lastSpeedKmh)
            {
                _lastSpeedKmh = kmh;
                if (_speedLabel != null) _speedLabel.text = CachedInt(kmh);
            }

            float speedNorm = Mathf.Clamp01(Mathf.Abs(_playerCar.SpeedFactor));
            _speedArcDisplay = Mathf.Lerp(_speedArcDisplay, speedNorm, Mathf.Min(1f, 14f * dt));
            if (_speedFill != null)
            {
                _speedFill.fillAmount = _speedArcDisplay * 0.75f;
                _speedFill.color = SpeedArcColor(_speedArcDisplay, _playerCar.BoostTimer > 0f);
            }

            if (_boostFill == null) return;

            if (_playerGun != null)
            {
                float frac = Mathf.Clamp01(_playerGun.ReloadFraction);
                bool ready = _playerGun.Ready;
                _boostArcDisplay = frac;
                _boostFill.fillAmount = frac * 0.75f;
                _boostFill.color = ready ? UiKit.Yellow : UiKit.Red;

                if (!_lastTankMode || ready != _lastTankReady)
                {
                    _lastTankMode = true;
                    _lastTankReady = ready;
                    if (_dialModeIcon != null)
                    {
                        _dialModeIcon.sprite = UiIcons.Cannon();
                        _dialModeIcon.color = ready ? UiKit.Yellow : UiKit.Red;
                    }
                }

                if (_touch != null) _touch.SetBoostMeter(0f, false, false);
            }
            else
            {
                if (_lastTankMode)
                {
                    _lastTankMode = false;
                    _lastCanFireBoost = false;
                    if (_dialModeIcon != null) _dialModeIcon.sprite = UiIcons.Flame();
                }

                bool boosting = _playerCar.BoostTimer > 0f;
                float rawBar = _playerStunt != null ? _playerStunt.BoostBar : _playerCar.DriftCharge;
                bool canFire = _playerStunt != null && _playerStunt.CanFireBoost;

                float target = boosting ? 1f : Mathf.Clamp01(rawBar);
                _boostArcDisplay = Mathf.Lerp(_boostArcDisplay, target, Mathf.Min(1f, 12f * dt));
                _boostFill.fillAmount = _boostArcDisplay * 0.75f;

                Color innerCol = boosting ? OrangeBeat : (canFire ? UiKit.Yellow : UiKit.Sky);
                _boostFill.color = innerCol;

                if (canFire != _lastCanFireBoost)
                    _lastCanFireBoost = canFire;

                if (_dialModeIcon != null)
                    _dialModeIcon.color = innerCol;

                if (_touch != null)
                    _touch.SetBoostMeter(_boostArcDisplay, canFire, boosting);
            }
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
                _stuntNameLabel.color = UiKit.Ink;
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
                _stuntPointsLabel.color = UiKit.Muted;
            }
            if (_stuntMultLabel != null)
            {
                _stuntMultLabel.text = CachedAmmo(ev.Multiplier);
                _stuntMultLabel.color = ev.Multiplier >= 4 ? UiKit.White : UiKit.Ink;
            }

            Color multCol = ev.Multiplier >= 4 ? UiKit.Red
                          : ev.Multiplier >= 2 ? UiKit.Yellow
                          : UiKit.Sky;
            if (_stuntMultFill != null) _stuntMultFill.color = multCol;
            if (_stuntChainBar != null) _stuntChainBar.color = multCol;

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
                _stuntNameLabel.color = UiKit.GoodText;
            }
            if (_stuntPointsLabel != null)
            {
                _stuntSb.Length = 0;
                _stuntSb.Append('+');
                _stuntSb.Append(banked);
                _stuntPointsLabel.text = _stuntSb.ToString();
                _stuntPointsLabel.color = UiKit.GoodText;
            }
            if (_stuntMultLabel != null)
            {
                _stuntMultLabel.text = "OK";
                _stuntMultLabel.color = UiKit.Ink;
            }
            if (_stuntMultFill != null) _stuntMultFill.color = UiKit.Green;
            if (_stuntChainBar != null) _stuntChainBar.fillAmount = 0f;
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
                _stuntNameLabel.color = UiKit.Red;
            }
            if (_stuntPointsLabel != null)
            {
                _stuntSb.Length = 0;
                _stuntSb.Append('-');
                _stuntSb.Append(lost);
                _stuntPointsLabel.text = _stuntSb.ToString();
                _stuntPointsLabel.color = UiKit.Red;
            }
            if (_stuntMultLabel != null)
            {
                _stuntMultLabel.text = "X";
                _stuntMultLabel.color = UiKit.White;
            }
            if (_stuntMultFill != null) _stuntMultFill.color = UiKit.Red;
            if (_stuntChainBar != null) _stuntChainBar.fillAmount = 0f;
        }

        void UpdateStuntFeed(float udt)
        {
            if (!_stuntFeedActive || _stuntPlate == null) return;

            float chainFrac = _playerStunt != null ? _playerStunt.ChainFraction : 0f;
            if (_stuntChainBar != null) _stuntChainBar.fillAmount = chainFrac;

            if (_stuntPopTimer > 0f)
            {
                _stuntPopTimer = Mathf.Max(0f, _stuntPopTimer - udt);
                float u = 1f - (_stuntPopTimer / 0.20f);
                float s = Mathf.Lerp(1.18f, 1f, Mathf.SmoothStep(0f, 1f, u));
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

        static Color SpeedArcColor(float norm, bool boosting)
        {
            if (boosting) return OrangeBeat;
            if (norm < 0.60f) return UiKit.White;
            if (norm < 0.85f) return UiKit.Yellow;
            return OrangeBeat;
        }

        void UpdatePowerSlot(float udt)
        {
            // Sliding promotion from secondary slot into primary slot.
            if (_promoteActive)
            {
                _promoteElapsed += udt;
                float u = Mathf.Clamp01(_promoteElapsed / PromoteSlideDuration);
                float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                if (_promoteProxy != null)
                {
                    _promoteProxy.anchoredPosition = Vector2.Lerp(_promoteFromPos, _promoteToPos, ease);
                    float s = Mathf.Lerp(_promoteFromScale, 1f, ease);
                    _promoteProxy.localScale = new Vector3(s, s, 1f);
                }
                if (u >= 1f)
                {
                    _promoteActive = false;
                    if (_promoteProxy != null) _promoteProxy.gameObject.SetActive(false);
                    ApplyPowerSlotImmediate(_promoteTarget);
                    if (_powerSlot != null) UiKit.Pop(_powerSlot, 0.14f);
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
                        if (_powerSwatch != null) _powerSwatch.color = PowerSlotFillColor(candidate);
                        if (_powerIconRt != null) _powerIconRt.anchoredPosition = new Vector2(0f, 8f);
                    }
                    else if (_powerIconRt != null)
                    {
                        _powerIconRt.anchoredPosition = Vector2.Lerp(_powerIconRt.anchoredPosition, Vector2.zero,
                            Mathf.Min(1f, 22f * udt));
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
                    _powerSlot.localScale = new Vector3(slotPop, slotPop, 1f);
                }
                if (_powerLandPopTimer <= 0f)
                {
                    if (_powerIconRt != null) _powerIconRt.localScale = Vector3.one;
                    if (_powerSlot != null) _powerSlot.localScale = Vector3.one;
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
