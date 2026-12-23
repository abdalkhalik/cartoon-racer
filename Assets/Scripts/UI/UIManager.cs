using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Every screen in the game: main menu, car picker, track picker, in-race HUD, the 3-2-1-GO
    /// countdown and the results board. Built entirely from code at start-up.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public Action OnStartRace;
        public Action OnRestart;
        public Action OnBackToMenu;
        public Action OnNextLevel;
        public Action OnLookTierChanged;
        public Action<int> OnCarPicked;
        public Action<int> OnLevelPicked;

        Canvas _canvas;
        RectTransform _menuPanel, _carPanel, _trackPanel, _hudPanel, _resultsPanel;

        // Countdown & banners (overlay layer)
        RectTransform _countdownPlate;
        CanvasGroup _countdownGroup;
        Image _countdownFill, _countdownRim, _countdownBurstRing;
        Text _countdownLabel;

        RectTransform _bannerPlate;
        CanvasGroup _bannerGroup;
        Image _bannerFill, _bannerRim, _bannerLeftAccent, _bannerRightAccent;
        Text _toastLabel;

        RectTransform _wrongWayPlate;
        CanvasGroup _wrongWayGroup;
        Image _wrongWayRim;
        Text _wrongWayLabel;

        // HUD widgets
        RectTransform _posBadge;
        Image _posFill, _posRim, _posFlash;
        Text _posNumLabel, _posSuffixLabel, _posTotalLabel;

        RectTransform _lapPlate;
        Text _lapHeaderLabel, _lapLabel;
        Image[] _lapPips;

        RectTransform _timerPlate, _coinsPlate;
        Text _timeLabel, _lastLapLabel, _coinLabel;
        RectTransform _coinIconRt;
        Image _coinIcon;

        RectTransform _speedGauge;
        Image _speedFill, _boostFill, _boostGlow;
        Text _speedLabel, _speedUnitLabel, _boostCaptionLabel;

        RectTransform _powerSlot, _powerIconRt, _powerNamePlate, _powerKeyHintPlate, _powerAmmoBadge;
        Image _powerSwatch, _powerRim, _powerGlowRing, _powerIcon, _powerNameRim;
        Text _powerLabel, _powerEmptyMark, _powerKeyHintLabel, _powerAmmoLabel;

        RectTransform _hintPlate;
        Text _hintLabel;
        RectTransform _restartButtonRt;

        HudMinimap _minimap;
        Image _resultsBackdrop, _resultsTitleFill, _resultsTitleRim;
        RectTransform _carSwatchRow, _resultsList;
        Text _carNameLabel, _trackNameLabel;

        CarController _playerCar;
        PowerUpUser _playerPower;
        TankGun _playerGun;
        RacerProgress _playerProgress;
        TouchControls _touch;

        int _selectedCar;
        int _selectedLevel;
        Button[] _levelButtons;
        Text[] _levelButtonLabels;
        Image[] _levelButtonImages;
        Text[] _carButtonLabels;
        Text _menuPointsLabel, _carPointsLabel, _resultsPointsLabel;
        Text _handlingButtonLabel;
        Text _lookButtonLabel;
        Button _nextLevelButton;
        Coroutine _toastRoutine;
        Coroutine _countdownRoutine;

        // Cached HUD values & animation timers (no per-frame allocations)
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

        float _posPunchTimer;
        bool _posPunchGain;
        Color _posPunchColor;
        float _coinPopTimer;
        float _speedArcDisplay;
        float _boostArcDisplay;

        PowerUpType _lastHeldPower = PowerUpType.None;
        PowerUpType _rouletteTarget = PowerUpType.None;
        bool _rouletteActive;
        float _rouletteElapsed;
        float _rouletteNextTick;
        int _rouletteCursor;
        float _powerLandPopTimer;

        float _wrongWayCheckTimer;
        float _wrongWayTimer;
        bool _wrongWayVisible;

        readonly StringBuilder _timeSb = new StringBuilder(16);

        const int MaxLapPips = 8;
        const float PosBadgeTilt = -5f;
        const float PosPunchDuration = 0.48f;
        const float CoinPopDuration = 0.22f;
        const float RouletteDuration = 0.72f;
        const float PowerLandPopDuration = 0.26f;

        static readonly PowerUpType[] RoulettePool =
        {
            PowerUpType.Turbo, PowerUpType.Shield, PowerUpType.Rocket, PowerUpType.Banana,
            PowerUpType.Oil, PowerUpType.Shockwave, PowerUpType.Freeze, PowerUpType.Magnet,
            PowerUpType.Giant, PowerUpType.Teleport, PowerUpType.Mine, PowerUpType.Tornado,
            PowerUpType.Ghost
        };

        static readonly Color Ink = new Color(0.12f, 0.10f, 0.20f, 0.92f);
        static readonly Color Accent = new Color(1f, 0.78f, 0.20f);
        static readonly Color Accent2 = new Color(0.30f, 0.72f, 1f);
        static readonly Color HudDarkFill = new Color(0.07f, 0.09f, 0.16f, 0.62f);
        static readonly Color HudRimLight = new Color(0.95f, 0.97f, 1f, 0.88f);
        static readonly Color HudShadowCol = new Color(0.02f, 0.03f, 0.08f, 0.48f);
        static readonly Color PosGold = new Color(0.95f, 0.72f, 0.12f, 0.92f);
        static readonly Color PosSilver = new Color(0.64f, 0.72f, 0.83f, 0.92f);
        static readonly Color PosBronze = new Color(0.78f, 0.44f, 0.20f, 0.92f);
        static readonly Color PosBlue = new Color(0.18f, 0.38f, 0.74f, 0.88f);
        static readonly Color GainGreen = new Color(0.24f, 0.98f, 0.44f, 1f);
        static readonly Color LossRed = new Color(1f, 0.28f, 0.24f, 1f);

        static string[] _intCache;
        static string[] _slashCache;
        static string[] _twoDigitCache;
        static string[] _ammoCache;
        static string[,] _lapCache;

        static void EnsureStringCaches()
        {
            if (_intCache != null) return;

            _intCache = new string[400];
            for (int i = 0; i < _intCache.Length; i++)
                _intCache[i] = i.ToString();

            _slashCache = new string[20];
            for (int i = 0; i < _slashCache.Length; i++)
                _slashCache[i] = "/" + i;

            _twoDigitCache = new string[100];
            for (int i = 0; i < _twoDigitCache.Length; i++)
                _twoDigitCache[i] = i < 10 ? "0" + i : i.ToString();

            _ammoCache = new string[20];
            for (int i = 0; i < _ammoCache.Length; i++)
                _ammoCache[i] = "x" + i;

            _lapCache = new string[10, 10];
            for (int a = 0; a < 10; a++)
                for (int b = 0; b < 10; b++)
                    _lapCache[a, b] = a + "/" + b;
        }

        static string CachedInt(int value)
        {
            EnsureStringCaches();
            if (value >= 0 && value < _intCache.Length) return _intCache[value];
            return value.ToString();
        }

        static string CachedSlash(int value)
        {
            EnsureStringCaches();
            if (value >= 0 && value < _slashCache.Length) return _slashCache[value];
            return "/" + value;
        }

        static string CachedAmmo(int rounds)
        {
            EnsureStringCaches();
            if (rounds >= 0 && rounds < _ammoCache.Length) return _ammoCache[rounds];
            return "x" + rounds;
        }

        static string CachedLap(int lap, int total)
        {
            EnsureStringCaches();
            if (lap >= 0 && lap < 10 && total >= 0 && total < 10) return _lapCache[lap, total];
            return lap + "/" + total;
        }

        string FormatClock(float seconds)
        {
            EnsureStringCaches();
            if (seconds <= 0.001f || float.IsInfinity(seconds) || seconds >= float.MaxValue * 0.5f)
                return "00:00.00";

            int totalCentis = Mathf.FloorToInt(seconds * 100f);
            int mins = totalCentis / 6000;
            int rem = totalCentis - mins * 6000;
            int secs = rem / 100;
            int centis = rem - secs * 100;

            _timeSb.Length = 0;
            if (mins < 100) _timeSb.Append(_twoDigitCache[mins]);
            else _timeSb.Append(mins);
            _timeSb.Append(':');
            _timeSb.Append(_twoDigitCache[secs]);
            _timeSb.Append('.');
            _timeSb.Append(_twoDigitCache[centis]);
            return _timeSb.ToString();
        }

        public int SelectedCar { get { return _selectedCar; } }

        void OnEnable()
        {
            RemoteFlags.Changed -= HandleRemoteFlagsChanged;
            RemoteFlags.Changed += HandleRemoteFlagsChanged;
        }

        void OnDisable()
        {
            RemoteFlags.Changed -= HandleRemoteFlagsChanged;
        }

        void HandleRemoteFlagsChanged()
        {
            if (_trackPanel != null && _trackPanel.gameObject.activeInHierarchy)
                RefreshLevelButtons();
        }

        // ==============================================================================
        public void BuildUI()
        {
            EnsureStringCaches();
            _canvas = UIFactory.CreateCanvas("GameCanvas", transform, 10);

            // Everything lives inside the device safe area, clear of notches and nav bars.
            var safeRoot = UIFactory.Rect("SafeRoot", _canvas.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            safeRoot.gameObject.AddComponent<SafeAreaFitter>();
            var root = (Transform)safeRoot;

            BuildMenu(root);
            BuildCarSelect(root);
            BuildTrackSelect(root);
            BuildHud(root);
            BuildResults(root);
            BuildOverlays(root);

            ApplyHudLayout(TouchControls.ShouldShow);
            ShowMenu();
        }

        void BuildOverlays(Transform root)
        {
            var overlay = UIFactory.Rect("Overlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 3, 2, 1, GO! punchy badge + expanding shockwave ring.
            _countdownPlate = UIFactory.HudPlate("Countdown", overlay, new Vector2(0.5f, 0.54f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(236f, 236f),
                new Color(0.07f, 0.09f, 0.16f, 0.78f), Accent, Color.clear,
                out _countdownFill, out _countdownRim);
            _countdownGroup = _countdownPlate.gameObject.AddComponent<CanvasGroup>();
            _countdownGroup.blocksRaycasts = false;
            _countdownGroup.interactable = false;

            var burstRt = UIFactory.Rect("BurstRing", _countdownPlate, Vector2.zero, Vector2.one,
                new Vector2(-28f, -28f), new Vector2(28f, 28f));
            burstRt.SetAsFirstSibling();
            _countdownBurstRing = burstRt.gameObject.AddComponent<Image>();
            _countdownBurstRing.sprite = UiSprites.RingGlow();
            _countdownBurstRing.color = Accent;
            _countdownBurstRing.raycastTarget = false;

            _countdownLabel = UIFactory.HudText("Text", _countdownPlate, "", 150, Color.white);
            _countdownPlate.gameObject.SetActive(false);

            // Event / toast / FINAL LAP / RETURN TO THE TRACK / FINISH banner plate.
            _bannerPlate = UIFactory.HudPlate("Banner", overlay, new Vector2(0.5f, 0.76f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 82f),
                new Color(0.07f, 0.09f, 0.16f, 0.78f), HudRimLight, Color.clear,
                out _bannerFill, out _bannerRim);
            _bannerGroup = _bannerPlate.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;

            var leftAccRt = UIFactory.Rect("LeftAccent", _bannerPlate, new Vector2(0f, 0.18f), new Vector2(0f, 0.82f),
                new Vector2(10f, 0f), new Vector2(20f, 0f));
            _bannerLeftAccent = leftAccRt.gameObject.AddComponent<Image>();
            _bannerLeftAccent.sprite = UiSprites.HudPillFill();
            _bannerLeftAccent.type = Image.Type.Sliced;
            _bannerLeftAccent.color = Accent;
            _bannerLeftAccent.raycastTarget = false;

            var rightAccRt = UIFactory.Rect("RightAccent", _bannerPlate, new Vector2(1f, 0.18f), new Vector2(1f, 0.82f),
                new Vector2(-20f, 0f), new Vector2(-10f, 0f));
            _bannerRightAccent = rightAccRt.gameObject.AddComponent<Image>();
            _bannerRightAccent.sprite = UiSprites.HudPillFill();
            _bannerRightAccent.type = Image.Type.Sliced;
            _bannerRightAccent.color = Accent;
            _bannerRightAccent.raycastTarget = false;

            var bannerTextRt = UIFactory.Rect("TextHolder", _bannerPlate, Vector2.zero, Vector2.one,
                new Vector2(32f, 8f), new Vector2(-32f, -8f));
            _toastLabel = UIFactory.HudText("Text", bannerTextRt, "", 44, Color.white);
            _bannerPlate.gameObject.SetActive(false);

            // Persistent WRONG WAY warning plate.
            Image wrongFill;
            _wrongWayPlate = UIFactory.HudPlate("WrongWay", overlay, new Vector2(0.5f, 0.67f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430f, 78f),
                new Color(0.32f, 0.06f, 0.08f, 0.82f), LossRed, LossRed,
                out wrongFill, out _wrongWayRim);
            _wrongWayGroup = _wrongWayPlate.gameObject.AddComponent<CanvasGroup>();
            _wrongWayGroup.blocksRaycasts = false;
            _wrongWayGroup.interactable = false;
            _wrongWayLabel = UIFactory.HudText("Text", _wrongWayPlate, "WRONG WAY!", 44, Color.white);
            _wrongWayPlate.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------------------
        void BuildMenu(Transform root)
        {
            _menuPanel = UIFactory.Rect("MainMenu", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.Panel("Dim", _menuPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.12f, 0.45f));

            var titleHolder = UIFactory.Rect("Title", _menuPanel, new Vector2(0.5f, 0.80f), new Vector2(0.5f, 0.80f),
                new Vector2(-700f, -110f), new Vector2(700f, 110f));
            UIFactory.ShadowLabel("Text", titleHolder, "CARTOON RACER", 130, Accent);

            var subHolder = UIFactory.Rect("Sub", _menuPanel, new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f),
                new Vector2(-700f, -40f), new Vector2(700f, 40f));
            UIFactory.ShadowLabel("Text", subHolder, "Three laps. Four rivals. Ten power-ups.", 44, Color.white);

            // Phones use a larger UI scale, so the five buttons pack into a tighter stack that
            // stays between the subtitle and the help line.
            bool compactMenu = TouchControls.ShouldShow;
            float[] menuY = compactMenu ? new[] { 75f, -11f, -97f, -183f, -269f } : new[] { 80f, -28f, -132f, -236f, -332f };
            float[] menuH = compactMenu ? new[] { 74f, 74f, 74f, 74f, 74f } : new[] { 96f, 88f, 88f, 80f, 76f };
            UIFactory.TextButton("Start", _menuPanel, "START RACE", Accent, new Vector2(0f, menuY[0]), new Vector2(520f, menuH[0]),
                () => { if (OnStartRace != null) OnStartRace(); });
            UIFactory.TextButton("Car", _menuPanel, "CHOOSE CAR", Accent2, new Vector2(0f, menuY[1]), new Vector2(520f, menuH[1]),
                ShowCarSelect);
            UIFactory.TextButton("Levels", _menuPanel, "LEVELS", new Color(0.55f, 0.85f, 0.4f), new Vector2(0f, menuY[2]), new Vector2(520f, menuH[2]),
                ShowLevelSelect);
            var handlingButton = UIFactory.TextButton("Handling", _menuPanel, HandlingLabel(),
                new Color(0.68f, 0.50f, 0.92f), new Vector2(0f, menuY[3]), new Vector2(520f, menuH[3]),
                ToggleHandling);
            _handlingButtonLabel = handlingButton.GetComponentInChildren<Text>();
            UIFactory.TextButton("Quit", _menuPanel, "QUIT", new Color(0.85f, 0.35f, 0.35f), new Vector2(0f, menuY[4]), new Vector2(520f, menuH[4]),
                QuitGame);

            var pointsHolder = UIFactory.Rect("Points", _menuPanel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-460f, -110f), new Vector2(-40f, -40f));
            _menuPointsLabel = UIFactory.ShadowLabel("Text", pointsHolder, "", 44, Palette.Gold, TextAnchor.MiddleRight);

            var lookButton = UIFactory.TextButton("LookTier", _menuPanel, LookSettings.Label(LookSettings.Current),
                new Color(0.28f, 0.56f, 0.72f), Vector2.zero, new Vector2(280f, 60f), CycleLookTier);
            UIFactory.SetAnchor((RectTransform)lookButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(36f, -36f), new Vector2(280f, 60f));
            _lookButtonLabel = lookButton.GetComponentInChildren<Text>();
            if (_lookButtonLabel != null) _lookButtonLabel.fontSize = 26;

            var help = UIFactory.Rect("Help", _menuPanel, new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f),
                new Vector2(-800f, -60f), new Vector2(800f, 60f));
            string helpText = TouchControls.ShouldShow
                ? "Arrows to steer    -    GAS / BRAKE pedals    -    DRIFT to slide    -    Tap your power to fire it"
                : "WASD / Arrows to drive    -    SPACE to drift    -    SHIFT to fire a power-up    -    R to restart";
            UIFactory.ShadowLabel("Text", help, helpText, 34, new Color(1f, 1f, 1f, 0.85f));
        }

        void BuildCarSelect(Transform root)
        {
            _carPanel = UIFactory.Rect("CarSelect", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.Panel("Dim", _carPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.12f, 0.6f));

            var titleHolder = UIFactory.Rect("Title", _carPanel, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f),
                new Vector2(-600f, -70f), new Vector2(600f, 70f));
            UIFactory.ShadowLabel("Text", titleHolder, "PICK YOUR RIDE", 90, Accent);

            _carSwatchRow = UIFactory.Rect("Swatches", _carPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-720f, -120f), new Vector2(720f, 120f));

            int count = Palette.CarBody.Length;
            float spacing = 1440f / count;
            _carButtonLabels = new Text[count];
            for (int i = 0; i < count; i++)
            {
                int index = i;
                float x = -720f + spacing * (i + 0.5f);
                var button = UIFactory.TextButton("Car" + i, _carSwatchRow, "", Palette.BodyColor(i),
                    new Vector2(x, 0f), new Vector2(spacing - 24f, 180f), () => PickCar(index));
                _carButtonLabels[i] = button.GetComponentInChildren<Text>();
                _carButtonLabels[i].fontSize = 30;
            }

            var nameHolder = UIFactory.Rect("Name", _carPanel, new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.30f),
                new Vector2(-600f, -50f), new Vector2(600f, 50f));
            _carNameLabel = UIFactory.ShadowLabel("Text", nameHolder, Palette.CarName(0), 64, Color.white);

            var walletHolder = UIFactory.Rect("Points", _carPanel, new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f),
                new Vector2(-600f, -40f), new Vector2(600f, 40f));
            _carPointsLabel = UIFactory.ShadowLabel("Text", walletHolder, "", 42, Palette.Gold);

            UIFactory.TextButton("Back", _carPanel, "BACK", Accent2, new Vector2(0f, -300f), new Vector2(360f, 84f), ShowMenu);
        }

        void BuildTrackSelect(Transform root)
        {
            _trackPanel = UIFactory.Rect("LevelSelect", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIFactory.Panel("Dim", _trackPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.12f, 0.6f));
            var trackContent = FitToReference.Create("Content", _trackPanel, new Vector2(1920f, 1080f));

            var titleHolder = UIFactory.Rect("Title", trackContent, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f),
                new Vector2(-600f, -60f), new Vector2(600f, 60f));
            UIFactory.ShadowLabel("Text", titleHolder, "LEVELS", 90, Accent);

            var remoteNoticeHolder = UIFactory.Rect("RemoteUnlockNotice", trackContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-400f, 294f), new Vector2(400f, 338f));
            _remoteUnlockLabel = UIFactory.ShadowLabel("Text", remoteNoticeHolder, "All levels open", 26,
                new Color(0.78f, 0.96f, 0.72f, 0.92f));

            // The campaign outgrew one screen, so the grid pages. PerPage cards fill five columns
            // and four rows, which is the most that clears the footer and the BACK button.
            _levelButtons = new Button[PerPage];
            _levelButtonLabels = new Text[PerPage];
            _levelButtonImages = new Image[PerPage];

            for (int i = 0; i < PerPage; i++)
            {
                int slot = i;
                float x = -720f + (i % 5) * 360f;
                float y = 210f - (i / 5) * 145f;

                var button = UIFactory.TextButton("Level" + i, trackContent, "", Accent,
                    new Vector2(x, y), new Vector2(340f, 122f), () => PickLevel(_page * PerPage + slot));

                _levelButtons[i] = button;
                _levelButtonImages[i] = button.GetComponent<Image>();
                _levelButtonLabels[i] = button.GetComponentInChildren<Text>();
                _levelButtonLabels[i].fontSize = 23;
            }

            var selHolder = UIFactory.Rect("Selected", trackContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-600f, -452f), new Vector2(600f, -386f));
            _trackNameLabel = UIFactory.ShadowLabel("Text", selHolder, "", 38, Color.white);

            // Page controls.
            UIFactory.TextButton("PrevPage", trackContent, "<", Accent2, new Vector2(-820f, -416f),
                new Vector2(110f, 80f), () => TurnPage(-1));
            UIFactory.TextButton("NextPage", trackContent, ">", Accent2, new Vector2(-680f, -416f),
                new Vector2(110f, 80f), () => TurnPage(1));
            var pageHolder = UIFactory.Rect("PageLabel", trackContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-620f, -446f), new Vector2(-340f, -386f));
            _pageLabel = UIFactory.ShadowLabel("Text", pageHolder, "", 30, Color.white);

            UIFactory.TextButton("Back", trackContent, "BACK", Accent2, new Vector2(640f, -416f), new Vector2(300f, 80f), ShowMenu);
            RefreshLevelButtons();
        }

        const int PerPage = 20;
        int _page;
        Text _pageLabel;
        Text _remoteUnlockLabel;

        int PageCount { get { return Mathf.Max(1, Mathf.CeilToInt(Levels.All.Length / (float)PerPage)); } }

        void TurnPage(int delta)
        {
            _page = (_page + delta + PageCount) % PageCount;
            RefreshLevelButtons();
        }

        void RefreshLevelButtons()
        {
            if (_levelButtons == null) return;
            _page = Mathf.Clamp(_page, 0, PageCount - 1);

            for (int slot = 0; slot < _levelButtons.Length; slot++)
            {
                int i = _page * PerPage + slot;
                if (i >= Levels.All.Length)
                {
                    // Trailing slots on the last page just disappear.
                    _levelButtons[slot].gameObject.SetActive(false);
                    continue;
                }
                _levelButtons[slot].gameObject.SetActive(true);

                var level = Levels.All[i];
                bool unlocked = Levels.IsUnlocked(i);
                var def = level.MakeDef();
                string tag = level.Vehicle.ToString().ToUpperInvariant();

                _levelButtons[slot].interactable = unlocked;
                _levelButtonImages[slot].color = unlocked ? def.Curb : new Color(0.35f, 0.35f, 0.4f, 0.85f);
                string detail = level.Battle
                    ? "BATTLE - " + tag
                    : level.DifficultyName + " - " + level.Laps + "L - " + tag + " - " +
                      SurfaceProfile.For(def.Surface).Label;
                _levelButtonLabels[slot].text = unlocked
                    ? (i + 1) + ". " + level.Name + "\n" + detail
                    : (i + 1) + ". " + level.Name + "\nLOCKED - FINISH TOP 2";
            }

            if (_remoteUnlockLabel != null)
                _remoteUnlockLabel.gameObject.SetActive(RemoteFlags.UnlockAllLevels);

            if (_pageLabel != null)
                _pageLabel.text = "PAGE " + (_page + 1) + "/" + PageCount;

            var director = GameDirector.Instance;
            if (_trackNameLabel != null && director != null)
                _trackNameLabel.text = "Selected: " + Levels.All[director.CurrentLevel].Name;
        }

        void PickLevel(int index)
        {
            if (index < 0 || index >= Levels.All.Length) return;
            if (!Levels.IsUnlocked(index))
            {
                Toast("FINISH TOP 2 TO UNLOCK", new Color(1f, 0.5f, 0.4f));
                return;
            }
            _selectedLevel = index;
            if (OnLevelPicked != null) OnLevelPicked(index);
            RefreshLevelButtons();
            Toast(Levels.All[index].Name.ToUpperInvariant(), Accent);
        }

        void BuildHud(Transform root)
        {
            _hudPanel = UIFactory.Rect("HUD", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 1. Top-left: big tilted POSITION badge (gold/silver/bronze/blue).
            _posBadge = UIFactory.HudPlate("PositionBadge", _hudPanel, new Vector2(0f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(112f, -84f), new Vector2(166f, 118f),
                PosGold, HudRimLight, Color.clear, out _posFill, out _posRim);
            _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt);

            // Subtle upper gloss sheen inside the medal badge.
            var sheenRt = UIFactory.Rect("Sheen", _posBadge, new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.94f),
                Vector2.zero, Vector2.zero);
            var sheenImg = sheenRt.gameObject.AddComponent<Image>();
            sheenImg.sprite = UiSprites.HudPillFill();
            sheenImg.type = Image.Type.Sliced;
            sheenImg.color = new Color(1f, 1f, 1f, 0.16f);
            sheenImg.raycastTarget = false;

            // Gain/loss flash overlay inside the badge.
            var flashRt = UIFactory.Rect("Flash", _posBadge, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _posFlash = flashRt.gameObject.AddComponent<Image>();
            _posFlash.sprite = UiSprites.HudPlateFill();
            _posFlash.type = Image.Type.Sliced;
            _posFlash.color = new Color(1f, 1f, 1f, 0f);
            _posFlash.raycastTarget = false;

            var posNumRt = UIFactory.Rect("Num", _posBadge, new Vector2(0.02f, 0.04f), new Vector2(0.58f, 0.96f),
                Vector2.zero, Vector2.zero);
            _posNumLabel = UIFactory.HudText("Text", posNumRt, "1", 80, Color.white, TextAnchor.MiddleRight);

            var posSufRt = UIFactory.Rect("Suffix", _posBadge, new Vector2(0.60f, 0.48f), new Vector2(0.96f, 0.90f),
                Vector2.zero, Vector2.zero);
            _posSuffixLabel = UIFactory.HudText("Text", posSufRt, "st", 30, Color.white, TextAnchor.LowerLeft);

            var posTotRt = UIFactory.Rect("Total", _posBadge, new Vector2(0.60f, 0.10f), new Vector2(0.96f, 0.50f),
                Vector2.zero, Vector2.zero);
            _posTotalLabel = UIFactory.HudText("Text", posTotRt, "/5", 26, new Color(1f, 1f, 1f, 0.90f),
                TextAnchor.UpperLeft);

            // 2. Top-left (beside position): LAP plate with small header, large fraction and lap pips.
            Image lapFill, lapRim;
            _lapPlate = UIFactory.HudPlate("LapPlate", _hudPanel, new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(212f, -24f), new Vector2(176f, 118f),
                HudDarkFill, HudRimLight, Accent, out lapFill, out lapRim);

            var lapHeadRt = UIFactory.Rect("Header", _lapPlate, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.92f),
                Vector2.zero, Vector2.zero);
            _lapHeaderLabel = UIFactory.HudText("Text", lapHeadRt, "LAP", 19, Accent);

            var lapValRt = UIFactory.Rect("Value", _lapPlate, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.72f),
                Vector2.zero, Vector2.zero);
            _lapLabel = UIFactory.HudText("Text", lapValRt, "1/3", 48, Color.white);

            var pipRowRt = UIFactory.Rect("Pips", _lapPlate, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.22f),
                Vector2.zero, Vector2.zero);
            _lapPips = new Image[MaxLapPips];
            for (int i = 0; i < MaxLapPips; i++)
            {
                var pipRt = UIFactory.Rect("Pip" + i, pipRowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
                var pipImg = pipRt.gameObject.AddComponent<Image>();
                pipImg.sprite = UiSprites.HudPillFill();
                pipImg.type = Image.Type.Sliced;
                pipImg.color = new Color(1f, 1f, 1f, 0.24f);
                pipImg.raycastTarget = false;
                pipRt.gameObject.SetActive(false);
                _lapPips[i] = pipImg;
            }

            // 3. Top-right: compact TIMER + LAST LAP plate, COINS plate beside it, and MINIMAP beneath.
            Image timerFill, timerRim;
            _timerPlate = UIFactory.HudPlate("TimerPlate", _hudPanel, new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-28f, -22f), new Vector2(240f, 92f),
                HudDarkFill, HudRimLight, Accent2, out timerFill, out timerRim);

            var timeValRt = UIFactory.Rect("Clock", _timerPlate, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.88f),
                Vector2.zero, Vector2.zero);
            _timeLabel = UIFactory.HudText("Text", timeValRt, "00:00.00", 38, Color.white, TextAnchor.MiddleRight);

            var lastLapRt = UIFactory.Rect("LastLap", _timerPlate, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.36f),
                Vector2.zero, Vector2.zero);
            _lastLapLabel = UIFactory.HudText("Text", lastLapRt, "LAST --:--.--", 18,
                new Color(0.76f, 0.90f, 1f, 0.94f), TextAnchor.MiddleRight);

            Image coinFill, coinRim;
            _coinsPlate = UIFactory.HudPlate("CoinsPlate", _hudPanel, new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-280f, -22f), new Vector2(132f, 62f),
                HudDarkFill, HudRimLight, Palette.Gold, out coinFill, out coinRim);

            _coinIconRt = UIFactory.Rect("CoinIcon", _coinsPlate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            _coinIconRt.sizeDelta = new Vector2(38f, 38f);
            _coinIconRt.anchoredPosition = new Vector2(30f, -2f);
            _coinIcon = _coinIconRt.gameObject.AddComponent<Image>();
            _coinIcon.sprite = UiIcons.Coin();
            _coinIcon.preserveAspect = true;
            _coinIcon.raycastTarget = false;

            var coinNumRt = UIFactory.Rect("CoinCount", _coinsPlate, new Vector2(0.42f, 0.08f), new Vector2(0.88f, 0.88f),
                Vector2.zero, Vector2.zero);
            _coinLabel = UIFactory.HudText("Text", coinNumRt, "0", 34, new Color(1f, 0.92f, 0.45f),
                TextAnchor.MiddleRight);

            _minimap = gameObject.AddComponent<HudMinimap>();
            _minimap.Build(_hudPanel, new Vector2(-28f, -124f), new Vector2(212f, 182f));

            // 4. SPEEDOMETER & BOOST arc gauge (bottom-right desktop / bottom-centre phone).
            BuildSpeedGauge(_hudPanel);

            // 5. POWER-UP round slot (bottom-left desktop / top-centre phone).
            BuildPowerSlot(_hudPanel);

            // 6. Small round RESTART icon button top-centre-right, clear of other plates.
            BuildRestartButton(_hudPanel);

            // 7. Coaching hint pill (visible only during pre-race countdown).
            Image hintFill, hintRim;
            _hintPlate = UIFactory.HudPlate("HintPlate", _hudPanel, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(680f, 48f),
                new Color(0.07f, 0.09f, 0.16f, 0.68f), new Color(0.95f, 0.97f, 1f, 0.65f), Color.clear,
                out hintFill, out hintRim);
            var hintTextRt = UIFactory.Rect("HintText", _hintPlate, Vector2.zero, Vector2.one,
                new Vector2(22f, 4f), new Vector2(-22f, -4f));
            _hintLabel = UIFactory.HudText("Text", hintTextRt, "", 26, new Color(1f, 1f, 1f, 0.95f));
            _hintPlate.gameObject.SetActive(false);

            // 8. On-screen driving controls for touch devices (rendered cleanly in the bottom corners).
            _touch = gameObject.AddComponent<TouchControls>();
            _touch.BuildUI(_hudPanel);
        }

        void BuildSpeedGauge(Transform parent)
        {
            _speedGauge = UIFactory.Rect("SpeedGauge", parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _speedGauge.pivot = new Vector2(1f, 0f);
            _speedGauge.sizeDelta = new Vector2(216f, 216f);
            _speedGauge.anchoredPosition = new Vector2(-30f, 28f);

            var dialShadowRt = UIFactory.Rect("Shadow", _speedGauge, Vector2.zero, Vector2.one,
                new Vector2(-10f, -14f), new Vector2(10f, 6f));
            var dialShadow = dialShadowRt.gameObject.AddComponent<Image>();
            dialShadow.sprite = UiSprites.CircleSoftShadow();
            dialShadow.color = HudShadowCol;
            dialShadow.raycastTarget = false;

            var dialBackRt = UIFactory.Rect("Back", _speedGauge, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dialBack = dialBackRt.gameObject.AddComponent<Image>();
            dialBack.sprite = UiSprites.CircleFilled();
            dialBack.color = HudDarkFill;
            dialBack.raycastTarget = false;

            var dialRimRt = UIFactory.Rect("Rim", _speedGauge, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dialRim = dialRimRt.gameObject.AddComponent<Image>();
            dialRim.sprite = UiSprites.RingRim();
            dialRim.color = HudRimLight;
            dialRim.raycastTarget = false;

            // Outer 270-degree speedometer track & fill (starts bottom-left 7:30, sweeps CW to 4:30).
            CreateArcImage("SpeedTrack", _speedGauge, UiSprites.ArcRingThick(),
                new Color(0.03f, 0.05f, 0.11f, 0.74f), 0.75f);
            _speedFill = CreateArcImage("SpeedFill", _speedGauge, UiSprites.ArcRingThick(), Color.white, 0f);

            // Concentric thinner inner arc for boost / tank reload + soft glow when full.
            CreateArcImage("BoostTrack", _speedGauge, UiSprites.ArcRingThin(),
                new Color(0.03f, 0.05f, 0.11f, 0.65f), 0.75f);
            _boostGlow = CreateArcImage("BoostGlow", _speedGauge, UiSprites.ArcRingThinGlow(),
                new Color(0.35f, 0.90f, 1f, 0f), 0f);
            _boostFill = CreateArcImage("BoostFill", _speedGauge, UiSprites.ArcRingThin(), Palette.Boost, 0f);

            var spdNumRt = UIFactory.Rect("SpeedNum", _speedGauge, new Vector2(0.12f, 0.35f), new Vector2(0.88f, 0.75f),
                Vector2.zero, Vector2.zero);
            _speedLabel = UIFactory.HudText("Text", spdNumRt, "0", 58, Color.white);

            var spdUnitRt = UIFactory.Rect("SpeedUnit", _speedGauge, new Vector2(0.20f, 0.21f), new Vector2(0.80f, 0.36f),
                Vector2.zero, Vector2.zero);
            _speedUnitLabel = UIFactory.HudText("Text", spdUnitRt, "km/h", 19, new Color(0.84f, 0.91f, 1f, 0.90f));

            var boostCapRt = UIFactory.Rect("BoostCaption", _speedGauge, new Vector2(0.22f, 0.05f),
                new Vector2(0.78f, 0.18f), Vector2.zero, Vector2.zero);
            _boostCaptionLabel = UIFactory.HudText("Text", boostCapRt, "BOOST", 15,
                new Color(0.75f, 0.92f, 1f, 0.80f));
        }

        static Image CreateArcImage(string name, Transform parent, Sprite sprite, Color color, float fillAmount)
        {
            var rt = UIFactory.Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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

        void BuildPowerSlot(Transform parent)
        {
            _powerSlot = UIFactory.Rect("PowerSlot", parent, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, Vector2.zero);
            _powerSlot.pivot = new Vector2(0.5f, 0.5f);
            _powerSlot.sizeDelta = new Vector2(138f, 138f);
            _powerSlot.anchoredPosition = new Vector2(108f, 114f);

            var shadowRt = UIFactory.Rect("Shadow", _powerSlot, Vector2.zero, Vector2.one,
                new Vector2(-12f, -16f), new Vector2(12f, 8f));
            var shadowImg = shadowRt.gameObject.AddComponent<Image>();
            shadowImg.sprite = UiSprites.CircleSoftShadow();
            shadowImg.color = HudShadowCol;
            shadowImg.raycastTarget = false;

            // Pulsing glow halo around the slot while a power-up is held.
            var glowRt = UIFactory.Rect("GlowRing", _powerSlot, Vector2.zero, Vector2.one,
                new Vector2(-22f, -22f), new Vector2(22f, 22f));
            _powerGlowRing = glowRt.gameObject.AddComponent<Image>();
            _powerGlowRing.sprite = UiSprites.RingGlow();
            _powerGlowRing.color = new Color(1f, 0.85f, 0.25f, 0f);
            _powerGlowRing.raycastTarget = false;
            _powerGlowRing.enabled = false;

            var swatchRt = UIFactory.Rect("Fill", _powerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _powerSwatch = swatchRt.gameObject.AddComponent<Image>();
            _powerSwatch.sprite = UiSprites.CircleFilled();
            _powerSwatch.color = HudDarkFill;
            _powerSwatch.raycastTarget = false;

            var rimRt = UIFactory.Rect("Rim", _powerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _powerRim = rimRt.gameObject.AddComponent<Image>();
            _powerRim.sprite = UiSprites.RingRim();
            _powerRim.color = HudRimLight;
            _powerRim.raycastTarget = false;

            _powerEmptyMark = UIFactory.HudText("EmptyMark", _powerSlot, "?", 48, new Color(1f, 1f, 1f, 0.24f));

            // Held / roulette-spinning glyph icon.
            _powerIconRt = UIFactory.Rect("PowerIcon", _powerSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _powerIconRt.sizeDelta = new Vector2(82f, 82f);
            _powerIcon = _powerIconRt.gameObject.AddComponent<Image>();
            _powerIcon.raycastTarget = false;
            _powerIcon.preserveAspect = true;
            _powerIcon.enabled = false;
            var iconOutline = _powerIconRt.gameObject.AddComponent<Outline>();
            iconOutline.effectColor = new Color(0.05f, 0.05f, 0.12f, 0.85f);
            iconOutline.effectDistance = new Vector2(2f, -2f);
            var iconShadow = _powerIconRt.gameObject.AddComponent<Shadow>();
            iconShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            iconShadow.effectDistance = new Vector2(2.5f, -3f);

            // Multi-round ammo badge (shown when battle weapons have > 1 round).
            Image ammoFill, ammoRim;
            _powerAmmoBadge = UIFactory.HudPlate("AmmoBadge", _powerSlot, new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(-12f, -14f), new Vector2(52f, 34f),
                new Color(0.88f, 0.22f, 0.22f, 0.95f), HudRimLight, Color.clear,
                out ammoFill, out ammoRim);
            _powerAmmoLabel = UIFactory.HudText("Text", _powerAmmoBadge, "x5", 20, Color.white);
            _powerAmmoBadge.gameObject.SetActive(false);

            // Small desktop key hint ("SHIFT") / phone "TAP" badge tucked onto the lower rim.
            Image keyFill, keyRim;
            _powerKeyHintPlate = UIFactory.HudPlate("KeyHint", _powerSlot, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(82f, 28f),
                new Color(0.06f, 0.08f, 0.15f, 0.85f), HudRimLight, Color.clear,
                out keyFill, out keyRim);
            _powerKeyHintLabel = UIFactory.HudText("Text", _powerKeyHintPlate, "SHIFT", 16, Color.white);

            // Compact item name pill (right of slot on desktop, above slot on phone; hidden when empty).
            Image nameFill;
            _powerNamePlate = UIFactory.HudPlate("PowerName", _powerSlot, new Vector2(1f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(188f, 40f),
                HudDarkFill, HudRimLight, Color.clear, out nameFill, out _powerNameRim);
            _powerLabel = UIFactory.HudText("Text", _powerNamePlate, "", 22, Color.white);
            _powerNamePlate.gameObject.SetActive(false);

            // Transparent circular hit target so tapping the whole round slot fires the power on phones
            // without HoldButton overwriting _powerSwatch.color on pointer release.
            var tapRt = UIFactory.Rect("TapTarget", _powerSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tapImg = tapRt.gameObject.AddComponent<Image>();
            tapImg.sprite = UiSprites.CircleFilled();
            tapImg.color = new Color(1f, 1f, 1f, 0f);
            tapImg.raycastTarget = true;
            var powerTap = tapRt.gameObject.AddComponent<HoldButton>();
            powerTap.OnPressed = () => { if (_touch != null) _touch.QueuePowerPress(); };
        }

        void BuildRestartButton(Transform parent)
        {
            // Small round icon button top-centre-right — never crowds power slot or timer/coins.
            _restartButtonRt = UIFactory.Rect("RestartBtn", parent, new Vector2(0.64f, 1f), new Vector2(0.64f, 1f),
                Vector2.zero, Vector2.zero);
            _restartButtonRt.pivot = new Vector2(0.5f, 0.5f);
            _restartButtonRt.sizeDelta = new Vector2(72f, 72f);
            _restartButtonRt.anchoredPosition = new Vector2(0f, -58f);

            var rShadowRt = UIFactory.Rect("Shadow", _restartButtonRt, Vector2.zero, Vector2.one,
                new Vector2(-7f, -10f), new Vector2(7f, 4f));
            var rShadow = rShadowRt.gameObject.AddComponent<Image>();
            rShadow.sprite = UiSprites.CircleSoftShadow();
            rShadow.color = HudShadowCol;
            rShadow.raycastTarget = false;

            var rFillRt = UIFactory.Rect("Fill", _restartButtonRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var rFill = rFillRt.gameObject.AddComponent<Image>();
            rFill.sprite = UiSprites.CircleFilled();
            rFill.color = HudDarkFill;
            rFill.raycastTarget = true;

            var rRimRt = UIFactory.Rect("Rim", _restartButtonRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var rRim = rRimRt.gameObject.AddComponent<Image>();
            rRim.sprite = UiSprites.RingRim();
            rRim.color = HudRimLight;
            rRim.raycastTarget = false;

            var rIconRt = UIFactory.Rect("Icon", _restartButtonRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            rIconRt.sizeDelta = new Vector2(38f, 38f);
            var rIcon = rIconRt.gameObject.AddComponent<Image>();
            rIcon.sprite = UiIcons.Restart();
            rIcon.color = Color.white;
            rIcon.preserveAspect = true;
            rIcon.raycastTarget = false;
            var rIconShadow = rIconRt.gameObject.AddComponent<Shadow>();
            rIconShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            rIconShadow.effectDistance = new Vector2(2f, -2f);

            var restartButton = rFillRt.gameObject.AddComponent<Button>();
            restartButton.targetGraphic = rFill;
            var btnColors = restartButton.colors;
            btnColors.normalColor = Color.white;
            btnColors.highlightedColor = new Color(1.25f, 1.25f, 1.35f, 1f);
            btnColors.pressedColor = new Color(0.8f, 0.8f, 0.85f, 1f);
            btnColors.selectedColor = Color.white;
            btnColors.fadeDuration = 0.08f;
            restartButton.colors = btnColors;
            restartButton.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click);
                if (OnRestart != null) OnRestart();
            });
        }

        /// <summary>
        /// Places HUD widgets for phone (touch controls clear in bottom corners by >40px) vs desktop.
        /// </summary>
        void ApplyHudLayout(bool touchLayout)
        {
            _usingTouchLayout = touchLayout;
            if (_touch != null) _touch.SetVisible(touchLayout);

            if (touchLayout)
            {
                // Phone: speedometer bottom-centre clear of Steer/Brake/Gas; power-up slot in the pocket next to GAS under the right thumb.
                UIFactory.SetAnchor(_speedGauge, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 18f), new Vector2(204f, 204f));
                if (_speedLabel != null) _speedLabel.fontSize = 54;

                UIFactory.SetAnchor(_powerSlot, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(-368f, 398f), new Vector2(164f, 164f));
                if (_powerIconRt != null) _powerIconRt.sizeDelta = new Vector2(100f, 100f);

                UIFactory.SetAnchor(_powerNamePlate, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 14f), new Vector2(190f, 36f));
                if (_powerLabel != null) _powerLabel.fontSize = 20;

                // On phones the round slot itself is the tap target; hide the desktop key hint.
                if (_powerKeyHintPlate != null) _powerKeyHintPlate.gameObject.SetActive(false);

                // Keep banners & hint clear of the top HUD and bottom touch pads (+40px).
                if (_bannerPlate != null)
                    UIFactory.SetAnchor(_bannerPlate, new Vector2(0.5f, 0.69f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, _bannerPlate.sizeDelta);
                if (_wrongWayPlate != null)
                    UIFactory.SetAnchor(_wrongWayPlate, new Vector2(0.5f, 0.61f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, _wrongWayPlate.sizeDelta);
                if (_hintPlate != null)
                    UIFactory.SetAnchor(_hintPlate, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                        new Vector2(0f, 360f), new Vector2(640f, 46f));
            }
            else
            {
                // Desktop: speedometer bottom-right, power-up slot bottom-left with [SHIFT] hint.
                UIFactory.SetAnchor(_speedGauge, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-30f, 28f), new Vector2(216f, 216f));
                if (_speedLabel != null) _speedLabel.fontSize = 58;

                UIFactory.SetAnchor(_powerSlot, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(108f, 114f), new Vector2(138f, 138f));
                if (_powerIconRt != null) _powerIconRt.sizeDelta = new Vector2(82f, 82f);

                UIFactory.SetAnchor(_powerNamePlate, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(16f, 0f), new Vector2(192f, 40f));
                if (_powerLabel != null) _powerLabel.fontSize = 22;

                if (_powerKeyHintLabel != null) _powerKeyHintLabel.text = "SHIFT";
                if (_powerKeyHintPlate != null) _powerKeyHintPlate.gameObject.SetActive(true);

                if (_bannerPlate != null)
                    UIFactory.SetAnchor(_bannerPlate, new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, _bannerPlate.sizeDelta);
                if (_wrongWayPlate != null)
                    UIFactory.SetAnchor(_wrongWayPlate, new Vector2(0.5f, 0.67f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, _wrongWayPlate.sizeDelta);
                if (_hintPlate != null)
                    UIFactory.SetAnchor(_hintPlate, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                        new Vector2(0f, 50f), new Vector2(680f, 48f));
            }
        }

        void BuildResults(Transform root)
        {
            _resultsPanel = UIFactory.Rect("Results", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _resultsBackdrop = UIFactory.Panel("Dim", _resultsPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.05f, 0.12f, 0.7f));
            var resultsContent = FitToReference.Create("Content", _resultsPanel, new Vector2(1920f, 1080f));

            var titlePlate = UIFactory.HudPlate("TitlePlate", resultsContent, new Vector2(0.5f, 0.86f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 124f),
                new Color(0.07f, 0.09f, 0.16f, 0.80f), Accent, Color.clear,
                out _resultsTitleFill, out _resultsTitleRim);
            _resultsTitle = UIFactory.HudText("Text", titlePlate, "FINISH!", 92, Accent);

            var pointsHolder = UIFactory.Rect("Points", resultsContent, new Vector2(0.5f, 0.73f), new Vector2(0.5f, 0.73f),
                new Vector2(-600f, -38f), new Vector2(600f, 38f));
            _resultsPointsLabel = UIFactory.ShadowLabel("Text", pointsHolder, "", 44, Palette.Gold);

            _resultsList = UIFactory.Rect("List", resultsContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-520f, -260f), new Vector2(520f, 220f));

            _nextLevelButton = UIFactory.TextButton("NextLevel", resultsContent, "NEXT LEVEL", new Color(0.55f, 0.85f, 0.4f),
                new Vector2(-450f, -350f), new Vector2(400f, 92f),
                () => { if (OnNextLevel != null) OnNextLevel(); });
            UIFactory.TextButton("Restart", resultsContent, "RACE AGAIN", Accent, new Vector2(0f, -350f), new Vector2(400f, 92f),
                () => { if (OnRestart != null) OnRestart(); });
            UIFactory.TextButton("Menu", resultsContent, "MAIN MENU", Accent2, new Vector2(450f, -350f), new Vector2(400f, 92f),
                () => { if (OnBackToMenu != null) OnBackToMenu(); });
        }

        Text _resultsTitle;

        // ==============================================================================
        public void SetPlayer(CarController car, PowerUpUser power, RacerProgress progress)
        {
            if (_playerPower != null)
                _playerPower.OnPowerChanged -= HandlePowerChanged;

            _playerCar = car;
            _playerPower = power;
            _playerProgress = progress;
            _playerGun = car != null ? car.GetComponent<TankGun>() : null;

            ResetHudState();

            if (_playerPower != null)
            {
                _playerPower.OnPowerChanged += HandlePowerChanged;
                ApplyPowerSlotImmediate(_playerPower.Held);
            }
            else
            {
                ApplyPowerSlotImmediate(PowerUpType.None);
            }
        }

        /// <summary>Builds the minimap outline once per race (pass null to hide for battle arenas).</summary>
        public void SetTrack(BuiltTrack track)
        {
            if (_minimap != null) _minimap.BuildForTrack(track);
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

            _posPunchTimer = 0f;
            _coinPopTimer = 0f;
            _speedArcDisplay = 0f;
            _boostArcDisplay = 0f;
            _rouletteActive = false;
            _powerLandPopTimer = 0f;
            _lastHeldPower = PowerUpType.None;
            _wrongWayTimer = 0f;
            _wrongWayCheckTimer = 0f;
            HideWrongWay();

            if (_posBadge != null)
            {
                _posBadge.localScale = Vector3.one;
                _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt);
            }
            if (_posFlash != null) _posFlash.color = new Color(1f, 1f, 1f, 0f);
            if (_posRim != null) _posRim.color = HudRimLight;
            if (_posNumLabel != null) _posNumLabel.fontSize = 80;
            if (_lapHeaderLabel != null) _lapHeaderLabel.text = "LAP";
            if (_lapLabel != null) _lapLabel.fontSize = 48;
            if (_timeLabel != null) _timeLabel.text = "00:00.00";
            if (_lastLapLabel != null)
            {
                _lastLapLabel.text = "LAST --:--.--";
                _lastLapLabel.color = new Color(0.76f, 0.90f, 1f, 0.94f);
            }
            if (_coinIcon != null) _coinIcon.enabled = true;
            if (_coinIconRt != null) _coinIconRt.localScale = Vector3.one;
            if (_coinLabel != null)
            {
                _coinLabel.fontSize = 34;
                _coinLabel.text = "0";
            }
            if (_speedLabel != null) _speedLabel.text = "0";
            if (_speedFill != null) _speedFill.fillAmount = 0f;
            if (_boostFill != null) _boostFill.fillAmount = 0f;
            if (_boostGlow != null) _boostGlow.color = new Color(0.35f, 0.90f, 1f, 0f);

            _lastTankMode = _playerGun != null;
            _lastTankReady = false;
            if (_boostCaptionLabel != null)
                _boostCaptionLabel.text = _lastTankMode ? "RELOAD" : "BOOST";
        }

        void HandlePowerChanged(PowerUpType type)
        {
            if (type == PowerUpType.None)
            {
                _rouletteActive = false;
                _powerLandPopTimer = 0f;
                ApplyPowerSlotImmediate(PowerUpType.None);
                return;
            }

            // Same weapon held with decremented rounds (battle mode): update ammo without re-spinning.
            if (type == _lastHeldPower && !_rouletteActive)
            {
                RefreshPowerAmmo();
                return;
            }

            _lastHeldPower = type;
            if (_hudPanel != null && _hudPanel.gameObject.activeInHierarchy)
            {
                StartPowerRoulette(type);
            }
            else
            {
                ApplyPowerSlotImmediate(type);
            }
        }

        void StartPowerRoulette(PowerUpType target)
        {
            _rouletteActive = true;
            _rouletteTarget = target;
            _rouletteElapsed = 0f;
            _rouletteNextTick = 0f;
            _powerLandPopTimer = 0f;

            if (_powerEmptyMark != null) _powerEmptyMark.enabled = false;
            if (_powerGlowRing != null) _powerGlowRing.enabled = false;
            if (_powerNamePlate != null) _powerNamePlate.gameObject.SetActive(false);
            if (_powerAmmoBadge != null) _powerAmmoBadge.gameObject.SetActive(false);
        }

        void ApplyPowerSlotImmediate(PowerUpType type)
        {
            _lastHeldPower = type;
            bool hasPower = type != PowerUpType.None;

            if (_powerSwatch != null)
                _powerSwatch.color = hasPower ? PowerSlotFillColor(type) : HudDarkFill;

            if (_powerRim != null)
                _powerRim.color = hasPower
                    ? Color.Lerp(HudRimLight, PowerUpUser.DisplayColor(type), 0.35f)
                    : HudRimLight;

            if (_powerEmptyMark != null) _powerEmptyMark.enabled = !hasPower;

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

            if (_powerGlowRing != null)
            {
                _powerGlowRing.enabled = hasPower;
                if (hasPower)
                {
                    Color glow = Palette.Lighter(PowerUpUser.DisplayColor(type), 0.30f);
                    glow.a = 0.72f;
                    _powerGlowRing.color = glow;
                }
            }

            if (_powerNamePlate != null)
            {
                _powerNamePlate.gameObject.SetActive(hasPower);
                if (hasPower)
                {
                    if (_powerLabel != null) _powerLabel.text = PowerUpUser.DisplayName(type);
                    if (_powerNameRim != null)
                        _powerNameRim.color = Color.Lerp(HudRimLight, PowerUpUser.DisplayColor(type), 0.45f);
                }
            }

            RefreshPowerAmmo();
        }

        void RefreshPowerAmmo()
        {
            if (_powerAmmoBadge == null) return;
            bool showAmmo = _lastHeldPower != PowerUpType.None && _playerPower != null && _playerPower.Rounds > 1;
            _powerAmmoBadge.gameObject.SetActive(showAmmo);
            if (showAmmo && _powerAmmoLabel != null)
                _powerAmmoLabel.text = CachedAmmo(_playerPower.Rounds);
        }

        static Color PowerSlotFillColor(PowerUpType type)
        {
            Color baseCol = PowerUpUser.DisplayColor(type);
            // Blend slightly with deep slate so pure-white power icons stay high-contrast for every item.
            Color mixed = Color.Lerp(baseCol, new Color(0.08f, 0.10f, 0.18f, 1f), 0.28f);
            mixed.a = 0.88f;
            return mixed;
        }

        // ==============================================================================
        public void ShowMenu()
        {
            HideWrongWay();
            RefreshGarage();
            if (_handlingButtonLabel != null) _handlingButtonLabel.text = HandlingLabel();
            if (_lookButtonLabel != null) _lookButtonLabel.text = LookSettings.Label(LookSettings.Current);
            Toggle(_menuPanel, true);
            Toggle(_carPanel, false);
            Toggle(_trackPanel, false);
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        public void ShowCarSelect()
        {
            HideWrongWay();
            RefreshGarage();
            Toggle(_menuPanel, false);
            Toggle(_carPanel, true);
            Toggle(_trackPanel, false);
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        public void ShowLevelSelect()
        {
            HideWrongWay();
            RefreshLevelButtons();
            Toggle(_menuPanel, false);
            Toggle(_carPanel, false);
            Toggle(_trackPanel, true);
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        public void ShowHud()
        {
            if (TouchControls.ShouldShow != _usingTouchLayout)
                ApplyHudLayout(TouchControls.ShouldShow);

            HideWrongWay();
            Toggle(_menuPanel, false);
            Toggle(_carPanel, false);
            Toggle(_trackPanel, false);
            Toggle(_hudPanel, true);
            Toggle(_resultsPanel, false);
        }

        public void ShowResults(List<RacerProgress> order, RacerProgress player, bool unlockedNew, bool showNext, int pointsEarned)
        {
            HideWrongWay();
            Toggle(_hudPanel, true);
            Toggle(_resultsPanel, true);

            if (_nextLevelButton != null) _nextLevelButton.gameObject.SetActive(showNext);
            if (unlockedNew) Toast("NEW LEVEL UNLOCKED!", Palette.Gold, 2.6f);
            if (_resultsPointsLabel != null)
                _resultsPointsLabel.text = "+" + pointsEarned + " PTS   -   TOTAL " + Wallet.Points;

            for (int i = _resultsList.childCount - 1; i >= 0; i--)
                Destroy(_resultsList.GetChild(i).gameObject);

            bool won = player != null && player.Position == 1;
            Color titleCol = won ? Accent : new Color(1f, 0.55f, 0.45f);
            _resultsTitle.text = won ? "YOU WIN!" : (player != null ? "P" + player.Position + " - NICE TRY!" : "FINISH!");
            _resultsTitle.color = titleCol;
            if (_resultsTitleRim != null) _resultsTitleRim.color = titleCol;

            for (int i = 0; i < order.Count; i++)
            {
                var racer = order[i];
                float y = 190f - i * 84f;

                var row = UIFactory.Card("Row" + i, _resultsList, new Vector2(0f, y), new Vector2(1000f, 72f),
                    racer.IsPlayer ? new Color(1f, 0.78f, 0.2f, 0.28f) : new Color(1f, 1f, 1f, 0.10f));

                var placeHolder = UIFactory.Rect("Place", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(24f, -30f), new Vector2(190f, 30f));
                UIFactory.ShadowLabel("Text", placeHolder,
                    (i + 1) + RaceManager.Instance.PositionSuffix(i + 1), 44,
                    i == 0 ? Accent : Color.white, TextAnchor.MiddleLeft);

                var nameHolder = UIFactory.Rect("Name", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(200f, -30f), new Vector2(700f, 30f));
                UIFactory.ShadowLabel("Text", nameHolder, racer.RacerName + (racer.IsPlayer ? "  (YOU)" : ""), 38,
                    Color.white, TextAnchor.MiddleLeft);

                var timeHolder = UIFactory.Rect("Time", row.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-360f, -30f), new Vector2(-24f, 30f));
                UIFactory.ShadowLabel("Text", timeHolder, RaceManager.FormatTime(racer.FinishTime), 36,
                    new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleRight);
            }
        }

        void Toggle(RectTransform panel, bool on)
        {
            if (panel != null && panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
        }

        // ==============================================================================
        /// <summary>Select an owned look, or try to buy a locked one with points.</summary>
        void PickCar(int index)
        {
            if (!Garage.Owns(index))
            {
                if (Garage.TryBuy(index))
                {
                    AudioManager.Play(SfxId.Coin);
                    Toast(Palette.CarName(index) + " PURCHASED!", Palette.Gold, 2.2f);
                }
                else
                {
                    Toast("NEED " + Garage.Price(index) + " PTS - RACE TO EARN MORE", new Color(1f, 0.5f, 0.4f), 2.2f);
                    RefreshGarage();
                    return;
                }
            }

            _selectedCar = index;
            if (_carNameLabel != null) _carNameLabel.text = Palette.CarName(index);
            if (OnCarPicked != null) OnCarPicked(index);
            RefreshGarage();
            Toast(Palette.CarName(index) + " READY", Palette.BodyColor(index));
        }

        void RefreshGarage()
        {
            if (_carButtonLabels != null)
            {
                for (int i = 0; i < _carButtonLabels.Length; i++)
                {
                    if (_carButtonLabels[i] == null) continue;
                    if (Garage.Owns(i))
                        _carButtonLabels[i].text = i == _selectedCar ? "PICKED" : "";
                    else
                        _carButtonLabels[i].text = Garage.Price(i) + " PTS";
                }
            }
            if (_carPointsLabel != null) _carPointsLabel.text = "YOUR POINTS: " + Wallet.Points;
            if (_menuPointsLabel != null) _menuPointsLabel.text = "PTS " + Wallet.Points;
        }

        static string HandlingLabel()
        {
            return PhysicsSettings.UseTyreModel ? "HANDLING: NEW" : "HANDLING: CLASSIC";
        }

        void ToggleHandling()
        {
            PhysicsSettings.UseTyreModel = !PhysicsSettings.UseTyreModel;
            if (_handlingButtonLabel != null) _handlingButtonLabel.text = HandlingLabel();
        }

        void CycleLookTier()
        {
            var next = LookSettings.Cycle();
            if (_lookButtonLabel != null) _lookButtonLabel.text = LookSettings.Label(next);
            if (OnLookTierChanged != null) OnLookTierChanged();
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ==============================================================================
        public void PlayCountdown(int value)
        {
            if (_countdownRoutine != null) StopCoroutine(_countdownRoutine);
            _countdownRoutine = StartCoroutine(CountdownPop(value));
        }

        IEnumerator CountdownPop(int value)
        {
            bool isGo = value <= 0;
            Color beatColor;
            if (isGo) beatColor = new Color(0.28f, 0.98f, 0.45f);
            else if (value == 1) beatColor = new Color(1f, 0.88f, 0.22f);
            else if (value == 2) beatColor = new Color(1f, 0.62f, 0.16f);
            else beatColor = new Color(1f, 0.30f, 0.26f);

            _countdownPlate.gameObject.SetActive(true);
            _countdownPlate.sizeDelta = isGo ? new Vector2(360f, 188f) : new Vector2(236f, 236f);
            _countdownLabel.text = isGo ? "GO!" : CachedInt(value);
            _countdownLabel.fontSize = isGo ? 138 : 154;
            _countdownLabel.color = Color.Lerp(Color.white, beatColor, 0.22f);
            _countdownRim.color = beatColor;
            _countdownFill.color = Color.Lerp(new Color(0.07f, 0.09f, 0.16f, 0.82f),
                new Color(beatColor.r, beatColor.g, beatColor.b, 0.82f), 0.24f);

            AudioManager.Play(isGo ? SfxId.GoBeep : SfxId.CountdownBeep);

            var burstRt = (RectTransform)_countdownBurstRing.transform;
            float elapsed = 0f;
            float duration = isGo ? 1.05f : 0.88f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);

                // Punchy slam-in, overshoot bounce, then crisp settle & fade.
                float scale;
                if (k < 0.20f)
                {
                    float u = k / 0.20f;
                    scale = Mathf.Lerp(2.15f, 0.90f, u * u);
                }
                else if (k < 0.34f)
                {
                    float u = (k - 0.20f) / 0.14f;
                    scale = Mathf.Lerp(0.90f, 1.07f, Mathf.SmoothStep(0f, 1f, u));
                }
                else if (k < 0.70f)
                {
                    float u = (k - 0.34f) / 0.36f;
                    scale = Mathf.Lerp(1.07f, 1.0f, u);
                }
                else
                {
                    float u = (k - 0.70f) / 0.30f;
                    scale = Mathf.Lerp(1.0f, 1.14f, u);
                }

                _countdownPlate.localScale = new Vector3(scale, scale, 1f);
                _countdownGroup.alpha = k > 0.68f ? Mathf.InverseLerp(1f, 0.68f, k) : 1f;

                float burstK = Mathf.Clamp01(k * 1.9f);
                float burstScale = Mathf.Lerp(0.85f, 1.85f, burstK);
                burstRt.localScale = new Vector3(burstScale, burstScale, 1f);
                _countdownBurstRing.color = new Color(beatColor.r, beatColor.g, beatColor.b, (1f - burstK) * 0.85f);

                yield return null;
            }

            _countdownPlate.gameObject.SetActive(false);
            _countdownPlate.localScale = Vector3.one;
            _countdownGroup.alpha = 1f;
            burstRt.localScale = Vector3.one;
        }

        public void Toast(string message, Color color, float duration = 1.6f)
        {
            ShowBannerPlate(message, color, duration, false);
        }

        /// <summary>Slides the FINAL LAP! plate in once per race.</summary>
        public void ShowFinalLapBanner()
        {
            if (_finalLapShown) return;
            _finalLapShown = true;
            ShowBannerPlate("FINAL LAP!", new Color(1f, 0.44f, 0.18f), 2.2f, true);
        }

        /// <summary>Pops the styled FINISH! banner plate when the player crosses the line.</summary>
        public void ShowFinishBanner(int position)
        {
            HideWrongWay();
            Color col = PositionBadgeColor(position);
            col.a = 1f;
            ShowBannerPlate("FINISH!", col, 1.9f, false);
        }

        void ShowBannerPlate(string message, Color accentColor, float duration, bool slideIn)
        {
            if (_bannerPlate == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(BannerRoutine(message, accentColor, duration, slideIn));
        }

        IEnumerator BannerRoutine(string message, Color accentColor, float duration, bool slideIn)
        {
            _bannerPlate.gameObject.SetActive(true);
            _toastLabel.text = message;
            _toastLabel.color = Color.white;

            float width = Mathf.Clamp(message.Length * 25f + 110f, 360f, 880f);
            _bannerPlate.sizeDelta = new Vector2(width, 82f);

            Color rimCol = Color.Lerp(HudRimLight, accentColor, 0.65f);
            rimCol.a = 0.96f;
            _bannerRim.color = rimCol;
            _bannerLeftAccent.color = accentColor;
            _bannerRightAccent.color = accentColor;
            _bannerFill.color = Color.Lerp(new Color(0.07f, 0.09f, 0.16f, 0.82f),
                new Color(accentColor.r, accentColor.g, accentColor.b, 0.82f), 0.18f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (slideIn)
                {
                    float slideInTime = 0.30f;
                    float slideOutStart = Mathf.Max(slideInTime + 0.2f, duration - 0.34f);
                    float xPos;
                    float alpha = 1f;
                    if (elapsed < slideInTime)
                    {
                        float u = elapsed / slideInTime;
                        float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                        xPos = Mathf.Lerp(920f, -18f, ease);
                        alpha = Mathf.Clamp01(u * 2.5f);
                    }
                    else if (elapsed < slideOutStart)
                    {
                        float settle = Mathf.Clamp01((elapsed - slideInTime) / 0.14f);
                        xPos = Mathf.Lerp(-18f, 0f, settle);
                        float pulse = 1f + 0.035f * Mathf.Sin((elapsed - slideInTime) * 10f);
                        _bannerPlate.localScale = new Vector3(pulse, pulse, 1f);
                    }
                    else
                    {
                        float u = Mathf.Clamp01((elapsed - slideOutStart) / (duration - slideOutStart));
                        xPos = Mathf.Lerp(0f, -920f, u * u);
                        alpha = 1f - u;
                        _bannerPlate.localScale = Vector3.one;
                    }
                    _bannerPlate.anchoredPosition = new Vector2(xPos, 0f);
                    _bannerGroup.alpha = alpha;
                }
                else
                {
                    _bannerPlate.anchoredPosition = Vector2.zero;
                    float pop = elapsed < 0.22f
                        ? Mathf.Lerp(1.38f, 1f, Mathf.SmoothStep(0f, 1f, elapsed / 0.22f))
                        : 1f;
                    _bannerPlate.localScale = new Vector3(pop, pop, 1f);
                    _bannerGroup.alpha = elapsed > duration - 0.35f
                        ? Mathf.InverseLerp(duration, duration - 0.35f, elapsed)
                        : 1f;
                }
                yield return null;
            }

            _bannerPlate.gameObject.SetActive(false);
            _bannerPlate.anchoredPosition = Vector2.zero;
            _bannerPlate.localScale = Vector3.one;
            _bannerGroup.alpha = 1f;
        }

        public void SetHint(string text)
        {
            bool hasText = !string.IsNullOrEmpty(text);
            if (_hintPlate != null) _hintPlate.gameObject.SetActive(hasText);
            if (_hintLabel != null && hasText)
            {
                _hintLabel.text = text;
                float maxW = _usingTouchLayout ? 660f : 820f;
                float w = Mathf.Clamp(text.Length * 14f + 64f, 300f, maxW);
                _hintPlate.sizeDelta = new Vector2(w, _usingTouchLayout ? 46f : 48f);
            }
        }

        public void SetTankMode(bool tank)
        {
            if (_touch != null) _touch.SetTankMode(tank);
        }

        public void SetFlightMode(bool flying)
        {
            if (_touch != null) _touch.SetFlightMode(flying);
        }

        /// <summary>Battle HUD: repurposes the race plates for health, fighters left and the clock.</summary>
        public void SetBattleHud(float hp, int alive, float timeLeft)
        {
            if (!_battleMode)
            {
                _battleMode = true;
                HideWrongWay();
                if (_minimap != null) _minimap.SetVisible(false);
                if (_lapHeaderLabel != null) _lapHeaderLabel.text = "MODE";
                if (_lapLabel != null)
                {
                    _lapLabel.fontSize = 32;
                    _lapLabel.text = "BATTLE";
                }
                if (_lapPips != null)
                {
                    for (int i = 0; i < _lapPips.Length; i++)
                        if (_lapPips[i] != null) _lapPips[i].gameObject.SetActive(false);
                }
                if (_posNumLabel != null) _posNumLabel.fontSize = 48;
                if (_posSuffixLabel != null) _posSuffixLabel.text = "HP";
                if (_posTotalLabel != null) _posTotalLabel.text = "";
                if (_lastLapLabel != null) _lastLapLabel.text = "TIME LEFT";
                if (_coinIcon != null) _coinIcon.enabled = false;
                if (_coinLabel != null) _coinLabel.fontSize = 24;
            }

            int hpInt = Mathf.Max(0, Mathf.CeilToInt(hp));
            if (hpInt != _lastBattleHp)
            {
                _lastBattleHp = hpInt;
                if (_posNumLabel != null) _posNumLabel.text = CachedInt(hpInt);
                if (_posFill != null)
                    _posFill.color = hp > 40f
                        ? new Color(0.22f, 0.68f, 0.34f, 0.90f)
                        : new Color(0.84f, 0.22f, 0.20f, 0.92f);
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
                if (_coinLabel != null) _coinLabel.text = "ALIVE " + CachedInt(alive);
            }
        }

        // ==============================================================================
        void Update()
        {
            if (_hudPanel == null || !_hudPanel.gameObject.activeSelf) return;

            float dt = Time.deltaTime;
            UpdateSpeedAndBoost(dt);
            UpdatePowerSlot(dt);
            UpdatePositionPunch(dt);
            UpdateCoinPop(dt);

            if (_battleMode) return;

            var manager = RaceManager.Instance;
            if (manager == null) return;

            UpdatePosition(manager);
            UpdateLap(manager);
            UpdateTimers(manager);
            UpdateCoins();
            if (_minimap != null) _minimap.RefreshRacers(manager.Racers);
            UpdateWrongWay(manager, dt);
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
                    _posPunchColor = _posPunchGain ? GainGreen : LossRed;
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

        void UpdatePositionPunch(float dt)
        {
            if (_posPunchTimer <= 0f || _posBadge == null) return;

            _posPunchTimer = Mathf.Max(0f, _posPunchTimer - dt);
            float u = 1f - (_posPunchTimer / PosPunchDuration);

            float scale;
            if (u < 0.22f)
                scale = Mathf.Lerp(1f, 1.28f, u / 0.22f);
            else if (u < 0.60f)
                scale = Mathf.Lerp(1.28f, 0.96f, (u - 0.22f) / 0.38f);
            else
                scale = Mathf.Lerp(0.96f, 1f, (u - 0.60f) / 0.40f);

            _posBadge.localScale = new Vector3(scale, scale, 1f);

            float tiltKick = Mathf.Sin(u * Mathf.PI) * (_posPunchGain ? 4.5f : -4.5f);
            _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt + tiltKick);

            float flash = (1f - u) * (1f - u);
            if (_posFlash != null)
                _posFlash.color = new Color(_posPunchColor.r, _posPunchColor.g, _posPunchColor.b, flash * 0.65f);
            if (_posRim != null)
                _posRim.color = Color.Lerp(HudRimLight, _posPunchColor, flash);

            if (_posPunchTimer <= 0f)
            {
                _posBadge.localScale = Vector3.one;
                _posBadge.localEulerAngles = new Vector3(0f, 0f, PosBadgeTilt);
                if (_posFlash != null) _posFlash.color = new Color(1f, 1f, 1f, 0f);
                if (_posRim != null) _posRim.color = HudRimLight;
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
            const float rowWidth = 136f;
            const float gap = 6f;
            float pipWidth = Mathf.Clamp((rowWidth - gap * (shown - 1)) / shown, 10f, 34f);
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
                rt.sizeDelta = new Vector2(pipWidth, 11f);
                rt.anchoredPosition = new Vector2(startX + i * (pipWidth + gap), 0f);

                if (i < currentLap - 1)
                    pip.color = new Color(0.42f, 0.96f, 0.48f, 1f);
                else if (i == currentLap - 1)
                    pip.color = isFinal ? new Color(1f, 0.42f, 0.18f, 1f) : Accent;
                else
                    pip.color = new Color(1f, 1f, 1f, 0.24f);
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
                        _lastLapLabel.text = "LAST --:--.--";
                        _lastLapLabel.color = new Color(0.76f, 0.90f, 1f, 0.94f);
                    }
                    else
                    {
                        _lastLapLabel.text = "LAST " + FormatClock(lapTime);
                        bool isBest = lapTime <= _playerProgress.BestLapTime + 0.005f;
                        _lastLapLabel.color = isBest ? Accent : new Color(0.76f, 0.90f, 1f, 0.94f);
                    }
                }
            }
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

        void UpdateCoinPop(float dt)
        {
            if (_coinPopTimer <= 0f || _coinIconRt == null) return;
            _coinPopTimer = Mathf.Max(0f, _coinPopTimer - dt);
            float u = 1f - (_coinPopTimer / CoinPopDuration);
            float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.30f;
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

            // Tanks never drift-charge, so the inner arc becomes their reload gauge.
            if (_playerGun != null)
            {
                float frac = Mathf.Clamp01(_playerGun.ReloadFraction);
                bool ready = _playerGun.Ready;
                _boostArcDisplay = frac;
                _boostFill.fillAmount = frac * 0.75f;
                _boostFill.color = ready ? new Color(1f, 0.86f, 0.25f) : new Color(0.92f, 0.36f, 0.28f);

                if (_boostGlow != null)
                {
                    _boostGlow.fillAmount = frac * 0.75f;
                    float glowA = ready ? (0.48f + 0.44f * Mathf.Sin(Time.time * 9f)) : 0f;
                    _boostGlow.color = new Color(1f, 0.88f, 0.30f, glowA);
                }

                if (!_lastTankMode || ready != _lastTankReady)
                {
                    _lastTankMode = true;
                    _lastTankReady = ready;
                    if (_boostCaptionLabel != null)
                    {
                        _boostCaptionLabel.text = ready ? "READY" : "RELOAD";
                        _boostCaptionLabel.color = ready ? Accent : new Color(1f, 0.65f, 0.55f, 0.90f);
                    }
                }
            }
            else
            {
                if (_lastTankMode)
                {
                    _lastTankMode = false;
                    if (_boostCaptionLabel != null) _boostCaptionLabel.text = "BOOST";
                }

                bool boosting = _playerCar.BoostTimer > 0f;
                float target = boosting ? 1f : Mathf.Clamp01(_playerCar.DriftCharge);
                _boostArcDisplay = Mathf.Lerp(_boostArcDisplay, target, Mathf.Min(1f, 12f * dt));
                _boostFill.fillAmount = _boostArcDisplay * 0.75f;

                bool fullGlow = boosting || _boostArcDisplay >= 0.94f;
                if (boosting)
                    _boostFill.color = new Color(1f, 0.76f, 0.18f);
                else if (fullGlow)
                    _boostFill.color = new Color(0.58f, 0.98f, 1f);
                else
                    _boostFill.color = Palette.Boost;

                if (_boostGlow != null)
                {
                    _boostGlow.fillAmount = _boostArcDisplay * 0.75f;
                    float glowA = fullGlow ? (0.50f + 0.45f * Mathf.Sin(Time.time * 10f)) : 0f;
                    Color glowCol = boosting ? new Color(1f, 0.74f, 0.18f) : new Color(0.42f, 0.95f, 1f);
                    _boostGlow.color = new Color(glowCol.r, glowCol.g, glowCol.b, glowA);
                }

                if (_boostCaptionLabel != null)
                    _boostCaptionLabel.color = fullGlow ? Color.white : new Color(0.75f, 0.92f, 1f, 0.72f);
            }
        }

        static Color SpeedArcColor(float norm, bool boosting)
        {
            if (boosting)
                return new Color(1f, 0.56f, 0.12f);
            if (norm < 0.55f)
                return Color.Lerp(Color.white, new Color(1f, 0.96f, 0.74f), norm / 0.55f);
            if (norm < 0.85f)
                return Color.Lerp(new Color(1f, 0.96f, 0.74f), new Color(1f, 0.70f, 0.16f), (norm - 0.55f) / 0.30f);
            return Color.Lerp(new Color(1f, 0.70f, 0.16f), new Color(1f, 0.34f, 0.10f), (norm - 0.85f) / 0.15f);
        }

        void UpdatePowerSlot(float dt)
        {
            if (_rouletteActive)
            {
                _rouletteElapsed += dt;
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
                        float step = Mathf.Lerp(0.052f, 0.145f, k * k);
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
                        if (_powerRim != null) _powerRim.color = Color.Lerp(HudRimLight, PowerUpUser.DisplayColor(candidate), 0.55f);
                        if (_powerIconRt != null) _powerIconRt.anchoredPosition = new Vector2(0f, 10f);
                    }
                    else if (_powerIconRt != null)
                    {
                        _powerIconRt.anchoredPosition = Vector2.Lerp(_powerIconRt.anchoredPosition, Vector2.zero,
                            Mathf.Min(1f, 22f * dt));
                    }
                }
                return;
            }

            // Land scale pop after the roulette settles.
            if (_powerLandPopTimer > 0f)
            {
                _powerLandPopTimer = Mathf.Max(0f, _powerLandPopTimer - dt);
                float u = 1f - (_powerLandPopTimer / PowerLandPopDuration);
                float pop = 1f + Mathf.Sin(u * Mathf.PI) * 0.24f;
                if (_powerIconRt != null) _powerIconRt.localScale = new Vector3(pop, pop, 1f);
                if (_powerSlot != null)
                {
                    float slotPop = 1f + Mathf.Sin(u * Mathf.PI) * 0.10f;
                    _powerSlot.localScale = new Vector3(slotPop, slotPop, 1f);
                }
                if (_powerLandPopTimer <= 0f)
                {
                    if (_powerIconRt != null) _powerIconRt.localScale = Vector3.one;
                    if (_powerSlot != null) _powerSlot.localScale = Vector3.one;
                }
            }

            // Pulsing glow ring while a power-up is held.
            if (_powerGlowRing != null && _powerGlowRing.enabled)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f);
                float ringScale = Mathf.Lerp(0.97f, 1.10f, wave);
                _powerGlowRing.transform.localScale = new Vector3(ringScale, ringScale, 1f);
                Color glow = _powerGlowRing.color;
                glow.a = Mathf.Lerp(0.42f, 0.94f, wave);
                _powerGlowRing.color = glow;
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
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 8.5f);
                float pulse = Mathf.Lerp(0.98f, 1.05f, wave);
                _wrongWayPlate.localScale = new Vector3(pulse, pulse, 1f);
                if (_wrongWayRim != null)
                    _wrongWayRim.color = Color.Lerp(LossRed, Color.white, wave * 0.45f);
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

        static Color PositionBadgeColor(int position)
        {
            switch (position)
            {
                case 1: return PosGold;
                case 2: return PosSilver;
                case 3: return PosBronze;
                default: return PosBlue;
            }
        }
    }
}
