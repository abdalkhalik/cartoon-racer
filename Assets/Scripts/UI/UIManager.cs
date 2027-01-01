using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>Star outcome summary kept for backwards-compatible ShowResults callers.</summary>
    public struct ResultsStars
    {
        public bool Show;
        public int LevelIndex;
        public LevelGoal Goal;
        public int EarnedMask;
        public int SavedMask;
        public int NewMask;
        public int PlayerPosition;
        public float PlayerTime;
        public bool PlayerFinished;
        public int StuntScore;
        public int TotalStars;
        public int MaxStars;
    }

    /// <summary>
    /// Root UI coordinator: hosts <see cref="MenuScreens"/>, the in-race HUD (UIManager.Hud.cs),
    /// the podium results screen (UIManager.Results.cs), countdown/banners, FinishReplay overlay,
    /// and pause menu. Zero per-frame allocations; unscaled time during slow motion and pause.
    /// </summary>
    public partial class UIManager : MonoBehaviour
    {
        const float BannerPop = 1.24f; // a message starts this much larger

        public Action OnStartRace;
        public Action OnRestart;
        public Action OnBackToMenu;
        public Action OnNextLevel;
        public Action OnLookTierChanged;
        public Action<int> OnCarPicked;
        public Action<int> OnLevelPicked;
        public Action OnGoToCups;

        Canvas _canvas;
        RectTransform _safeRoot;
        MenuScreens _menus;
        RectTransform _hudPanel;
        RectTransform _resultsPanel;
        RectTransform _overlayRoot;

        // Countdown & banners (overlay layer)
        RectTransform _countdownPlate;
        CanvasGroup _countdownGroup;
        Image _countdownBase;
        Image _countdownFill;
        Image _countdownRing;
        Text _countdownLabel;
        Shadow _countdownShadow;

        RectTransform _bannerPlate;
        CanvasGroup _bannerGroup;
        Image _bannerAccent;
        Text _toastLabel;
        Image _hitIcon;

        internal void HitToast(string message, PowerUpType type)
        {
            Toast(message, PowerUpUser.DisplayColor(type), 1.2f);
            if (!_bannerPlate) return;
            if (!_hitIcon)
            {
                var icon = UIFactory.Rect("Hit", _bannerPlate, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(17, -18), new Vector2(53, 18));
                _hitIcon = icon.gameObject.AddComponent<Image>();
                _hitIcon.raycastTarget = false;
            }
            _hitIcon.sprite = PowerUpIcons.Get(type);
            _hitIcon.enabled = true;
            _toastLabel.rectTransform.anchoredPosition += Vector2.right * 16;
            _bannerPlate.sizeDelta += Vector2.right * 48;
        }

        RectTransform _wrongWayPlate;
        Text _wrongWayLabel;

        // FinishReplay minimal overlay (only place banner + "Tap to skip")
        RectTransform _replayOverlay;
        RectTransform _replayPlacePlate;
        Image _replayPlaceFill;
        Text _replayPlaceLabel;
        RectTransform _replaySkipPill;
        Action _replayOnSkip;
        bool _replayOverlayActive;
        float _replayOverlayElapsed;

        // Pause overlay
        RectTransform _pauseOverlay;
        RectTransform _pauseCard;
        RectTransform _pauseControlsRt;
        RectTransform _pauseMenuRt;
        Button _pauseRestartBtn;
        bool _paused;

        Coroutine _toastRoutine;
        Coroutine _countdownRoutine;

        GameDirector _hookedDirector;
        int _selectedCar;
        bool _forwardingMenu;

        readonly StringBuilder _timeSb = new StringBuilder(16);
        readonly StringBuilder _deltaSb = new StringBuilder(16);
        readonly StringBuilder _stuntSb = new StringBuilder(32);

        static readonly Color SilverMedal = new Color32(0xD3, 0xDC, 0xE8, 0xFF);
        static readonly Color BronzeMedal = new Color32(0xE8, 0x9C, 0x5B, 0xFF);
        static readonly Color OrangeBeat = new Color32(0xFF, 0x8A, 0x30, 0xFF);
        static readonly Color DimScrim = new Color(0.05f, 0.07f, 0.11f, 0.62f);
        static readonly Color PauseNeutralFill = new Color(0.22f, 0.26f, 0.34f, 0.92f);

        static string[] _intCache;
        static string[] _slashCache;
        static string[] _twoDigitCache;
        static string[] _ammoCache;
        static string[,] _lapCache;
        static readonly string[] PlaceLabels = { "", "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th" };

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

        static string PlaceWithSuffix(int place)
        {
            if (place >= 1 && place < PlaceLabels.Length) return PlaceLabels[place];
            if (place <= 0) return "";
            int mod100 = place % 100;
            if (mod100 >= 11 && mod100 <= 13) return place + "th";
            switch (place % 10)
            {
                case 1: return place + "st";
                case 2: return place + "nd";
                case 3: return place + "rd";
                default: return place + "th";
            }
        }

        static string ShortRiderName(string riderId, string fallback = null)
        {
            if (!string.IsNullOrEmpty(riderId))
            {
                if (string.Equals(riderId, "layla", StringComparison.OrdinalIgnoreCase)) return "Layla";
                if (string.Equals(riderId, "sami", StringComparison.OrdinalIgnoreCase)) return "Sami";
                if (string.Equals(riderId, "nuri", StringComparison.OrdinalIgnoreCase)) return "Nuri";
                if (string.Equals(riderId, "adam", StringComparison.OrdinalIgnoreCase)) return "Adam";
                if (string.Equals(riderId, "huda", StringComparison.OrdinalIgnoreCase)) return "Huda";
            }
            if (!string.IsNullOrEmpty(fallback)) return fallback;
            return "Racer";
        }

        static string FormatTargetShort(float seconds)
        {
            if (seconds <= 0f || float.IsInfinity(seconds)) return "0:00";
            int totalSec = Mathf.RoundToInt(seconds);
            int mins = totalSec / 60;
            int secs = totalSec - mins * 60;
            EnsureStringCaches();
            return mins + ":" + _twoDigitCache[secs];
        }

        static string FormatGap(float gapSeconds)
        {
            if (gapSeconds < 0f) gapSeconds = 0f;
            int totalCentis = Mathf.RoundToInt(gapSeconds * 100f);
            int mins = totalCentis / 6000;
            int rem = totalCentis - mins * 6000;
            int secs = rem / 100;
            int centis = rem - secs * 100;
            EnsureStringCaches();
            if (mins > 0)
                return "+" + mins + ":" + _twoDigitCache[secs] + "." + _twoDigitCache[centis];
            return "+" + secs + "." + _twoDigitCache[centis];
        }

        string FormatClock(float seconds)
        {
            EnsureStringCaches();
            if (seconds <= 0.001f || float.IsInfinity(seconds) || seconds >= float.MaxValue * 0.5f)
                return "0:00.00";

            int totalCentis = Mathf.FloorToInt(seconds * 100f);
            int mins = totalCentis / 6000;
            int rem = totalCentis - mins * 6000;
            int secs = rem / 100;
            int centis = rem - secs * 100;

            _timeSb.Length = 0;
            _timeSb.Append(mins);
            _timeSb.Append(':');
            _timeSb.Append(_twoDigitCache[secs]);
            _timeSb.Append('.');
            _timeSb.Append(_twoDigitCache[centis]);
            return _timeSb.ToString();
        }

        string FormatGhostDelta(int centis)
        {
            EnsureStringCaches();
            bool ahead = centis <= 0;
            int abs = ahead ? -centis : centis;
            if (abs > 9999) abs = 9999;
            int secs = abs / 100;
            int frac = abs - secs * 100;

            _deltaSb.Length = 0;
            _deltaSb.Append(ahead ? '-' : '+');
            _deltaSb.Append(secs);
            _deltaSb.Append('.');
            _deltaSb.Append(_twoDigitCache[frac]);
            return _deltaSb.ToString();
        }

        static Color PositionBadgeColor(int position)
        {
            switch (position)
            {
                case 1: return UiKit.Yellow;
                case 2: return SilverMedal;
                case 3: return BronzeMedal;
                default: return UiKit.Sky;
            }
        }

        public int SelectedCar
        {
            get { return GameDirector.Instance != null ? GameDirector.Instance.PlayerCarIndex : _selectedCar; }
        }

        public void SetSelectedCar(int index)
        {
            _selectedCar = index;
        }

        public bool AnyMenuOpen
        {
            get { return _menus != null && _menus.AnyOpen; }
        }

        public bool IsPaused
        {
            get { return _paused; }
        }

        /// <summary>
        /// Opens the Controls page. The card it was opened from would shine through the dark page,
        /// so it is hidden until the page closes.
        /// </summary>
        public void OpenControls(GameObject openedFrom = null)
        {
            if (_safeRoot == null || ControlsPage.IsOpen) return;
            if (openedFrom == null && _paused && _pauseCard != null) openedFrom = _pauseCard.gameObject;
            if (openedFrom != null) openedFrom.SetActive(false);
            ControlsPage.Show(_safeRoot, () =>
            {
                if (openedFrom != null) openedFrom.SetActive(true);
            });
        }

        public bool HandleBack()
        {
            if (_modeScreen != null)
            {
                if (_showingStandings) OnBackToMenu?.Invoke();
                else CloseModeScreen();
                return true;
            }
            if (ControlsPage.IsOpen)
            {
                ControlsPage.CloseTop();
                return true;
            }
            if (_paused)
            {
                SetPaused(false);
                return true;
            }
            if (_menus != null && _menus.AnyOpen)
                return _menus.HandleBack();
            return false;
        }

        void OnDestroy()
        {
            ControlSettings.Changed -= HandleControlSettingsChanged;
            if (_paused)
            {
                _paused = false;
                Time.timeScale = 1f;
            }
            UnhookDirectorReport();
            UnhookPlayerPower();
            UnhookStuntTracker();
        }

        void HandleControlSettingsChanged()
        {
            ApplyHudLayout(TouchControls.ShouldShow);
        }

        void HookDirectorReport()
        {
            UnhookDirectorReport();
            var dir = GameDirector.Instance;
            if (dir == null) return;
            _hookedDirector = dir;
            _hookedDirector.OnReport += HandleDirectorReport;
        }

        void UnhookDirectorReport()
        {
            if (_hookedDirector != null)
            {
                _hookedDirector.OnReport -= HandleDirectorReport;
                _hookedDirector = null;
            }
        }

        void HandleDirectorReport(RaceReport report)
        {
            if (report == null) return;
            if (report.Mode == RaceMode.Event || report.Mode == RaceMode.Knockout || report.Mode == RaceMode.Relay || report.Mode == RaceMode.Boss)
                ShowModeResults(report);
            else ShowResults(report);
        }

        // ==============================================================================
        public void BuildUI()
        {
            EnsureStringCaches();
            _canvas = UiKit.CreateCanvas("GameCanvas", transform, 10);
            UIFactory.EnsureEventSystem();

            // Everything sits inside the device safe area, clear of notches and nav bars.
            _safeRoot = UIFactory.Rect("SafeRoot", _canvas.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            _safeRoot.gameObject.AddComponent<SafeAreaFitter>();
            Transform root = _safeRoot;

            var menuRoot = UIFactory.Rect("MenuScreens", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _menus = gameObject.AddComponent<MenuScreens>();
            _menus.Build(this, menuRoot);

            BuildHud(root);
            BuildResults(root);
            BuildOverlays(root);

            ControlSettings.Changed -= HandleControlSettingsChanged;
            ControlSettings.Changed += HandleControlSettingsChanged;

            HookDirectorReport();
            ApplyHudLayout(TouchControls.ShouldShow);
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        void BuildOverlays(Transform root)
        {
            _overlayRoot = UIFactory.Rect("Overlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 1. 3, 2, 1, Go! glass disc with depleting amber ring; green lit disc on Go!
            _countdownPlate = UIFactory.Rect("Countdown", _overlayRoot, new Vector2(0.5f, 0.54f),
                new Vector2(0.5f, 0.54f), Vector2.zero, Vector2.zero);
            _countdownPlate.pivot = new Vector2(0.5f, 0.5f);
            _countdownPlate.sizeDelta = new Vector2(180f, 180f);
            _countdownGroup = _countdownPlate.gameObject.AddComponent<CanvasGroup>();
            _countdownGroup.blocksRaycasts = false;
            _countdownGroup.interactable = false;

            _countdownBase = ControlArt.Image("Base", _countdownPlate, "btn_big", Color.white);
            _countdownBase.rectTransform.localScale = new Vector3(1.1f, 1.1f, 1f);

            _countdownFill = ControlArt.Image("Fill", _countdownPlate, "fill", ControlArt.Green);
            _countdownFill.rectTransform.localScale = new Vector3(1.1f, 1.1f, 1f);
            _countdownFill.enabled = false;

            _countdownRing = ControlArt.Image("Ring", _countdownPlate, "fire_ring", ControlArt.Amber);
            _countdownRing.rectTransform.localScale = new Vector3(1.1f, 1.1f, 1f);
            _countdownRing.type = Image.Type.Filled;
            _countdownRing.fillMethod = Image.FillMethod.Radial360;
            _countdownRing.fillOrigin = (int)Image.Origin360.Top;
            _countdownRing.fillClockwise = true;
            _countdownRing.fillAmount = 1f;

            _countdownLabel = Glass.Label("Text", _countdownPlate, "", 92, Color.white, TextAnchor.MiddleCenter);
            _countdownShadow = _countdownLabel != null ? _countdownLabel.GetComponent<Shadow>() : null;
            _countdownPlate.gameObject.SetActive(false);

            // 2. Event / toast / Final lap / Return to the track glass pill with accent line underneath.
            _bannerPlate = UIFactory.Rect("Banner", _overlayRoot, new Vector2(0.5f, 0.80f),
                new Vector2(0.5f, 0.80f), Vector2.zero, Vector2.zero);
            _bannerPlate.pivot = new Vector2(0.5f, 0.5f);
            _bannerPlate.sizeDelta = new Vector2(380f, 62f);
            Glass.Plate(_bannerPlate, true);
            _bannerGroup = _bannerPlate.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;

            var bannerTextRt = UIFactory.Rect("TextHolder", _bannerPlate, Vector2.zero, Vector2.one,
                new Vector2(24f, 10f), new Vector2(-24f, -4f));
            _toastLabel = Glass.Label("Text", bannerTextRt, "", 28, Color.white, TextAnchor.MiddleCenter);

            _bannerAccent = ControlArt.Image("Accent", _bannerPlate, "bar", ControlArt.Amber);
            var accentRt = _bannerAccent.rectTransform;
            accentRt.anchorMin = new Vector2(0.5f, 0f);
            accentRt.anchorMax = new Vector2(0.5f, 0f);
            accentRt.pivot = new Vector2(0.5f, 0.5f);
            accentRt.anchoredPosition = new Vector2(0f, 10f);
            accentRt.sizeDelta = new Vector2(88f, 4f);
            _bannerPlate.gameObject.SetActive(false);

            // 3. Persistent Wrong way glass pill.
            _wrongWayPlate = UIFactory.Rect("WrongWay", _overlayRoot, new Vector2(0.5f, 0.70f),
                new Vector2(0.5f, 0.70f), Vector2.zero, Vector2.zero);
            _wrongWayPlate.pivot = new Vector2(0.5f, 0.5f);
            _wrongWayPlate.sizeDelta = new Vector2(280f, 60f);
            Glass.Plate(_wrongWayPlate, true);
            var wrongTextRt = UIFactory.Rect("TextHolder", _wrongWayPlate, Vector2.zero, Vector2.one,
                new Vector2(18f, 10f), new Vector2(-18f, -4f));
            _wrongWayLabel = Glass.Label("Text", wrongTextRt, "Wrong way!", 28, ControlArt.Red, TextAnchor.MiddleCenter);
            var wrongBar = ControlArt.Image("Accent", _wrongWayPlate, "bar", ControlArt.Red);
            var wrongBarRt = wrongBar.rectTransform;
            wrongBarRt.anchorMin = new Vector2(0.5f, 0f);
            wrongBarRt.anchorMax = new Vector2(0.5f, 0f);
            wrongBarRt.pivot = new Vector2(0.5f, 0.5f);
            wrongBarRt.anchoredPosition = new Vector2(0f, 10f);
            wrongBarRt.sizeDelta = new Vector2(78f, 4f);
            _wrongWayPlate.gameObject.SetActive(false);

            // 4. FinishReplay overlay: ONLY the place banner ("1st") and "Tap to skip".
            BuildFinishReplayOverlay(_overlayRoot);

            // 5. Pause overlay.
            BuildPauseOverlay(_overlayRoot);
        }

        void BuildFinishReplayOverlay(Transform parent)
        {
            _replayOverlay = UIFactory.Rect("FinishReplayOverlay", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // Full-screen transparent tap catcher so tapping anywhere skips after grace window.
            var skipHit = _replayOverlay.gameObject.AddComponent<Image>();
            skipHit.color = new Color(0f, 0f, 0f, 0f);
            skipHit.raycastTarget = true;
            var skipBtn = _replayOverlay.gameObject.AddComponent<Button>();
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.onClick.AddListener(HandleFinishReplaySkipTap);

            _replayPlacePlate = UIFactory.Rect("PlaceBanner", _replayOverlay, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            _replayPlacePlate.pivot = new Vector2(0.5f, 1f);
            _replayPlacePlate.anchoredPosition = new Vector2(0f, -26f);
            _replayPlacePlate.sizeDelta = new Vector2(236f, 120f);
            _replayPlaceFill = UiKit.Plate(_replayPlacePlate, UiKit.Yellow, 26f, true);
            _replayPlaceLabel = UiKit.Label("Text", _replayPlacePlate, "1st", 78, UiKit.Ink, TextAnchor.MiddleCenter);

            _replaySkipPill = UIFactory.Rect("TapToSkip", _replayOverlay, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            _replaySkipPill.pivot = new Vector2(0.5f, 0f);
            _replaySkipPill.anchoredPosition = new Vector2(0f, 28f);
            _replaySkipPill.sizeDelta = new Vector2(220f, 52f);
            UiKit.Plate(_replaySkipPill, UiKit.Ink, 26f, true);
            UiKit.Label("Text", _replaySkipPill, "Tap to skip", 22, UiKit.White, TextAnchor.MiddleCenter, true);

            _replayOverlay.gameObject.SetActive(false);
        }

        void HandleFinishReplaySkipTap()
        {
            if (!_replayOverlayActive || _replayOverlayElapsed < 0.25f) return;
            Action skip = _replayOnSkip;
            if (skip != null) skip();
        }

        void BuildPauseOverlay(Transform parent)
        {
            _pauseOverlay = UIFactory.Rect("PauseOverlay", parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // Past the safe area too, so no bright strips stay beside a camera hole.
            var scrimRt = UIFactory.Rect("Scrim", _pauseOverlay, Vector2.zero, Vector2.one,
                new Vector2(-320f, -320f), new Vector2(320f, 320f));
            var scrim = scrimRt.gameObject.AddComponent<Image>();
            scrim.color = DimScrim;
            scrim.raycastTarget = true;

            _pauseCard = UIFactory.Rect("Card", _pauseOverlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _pauseCard.pivot = new Vector2(0.5f, 0.5f);
            _pauseCard.sizeDelta = new Vector2(420f, 416f);
            Glass.Plate(_pauseCard, false);

            var titleRt = UIFactory.Rect("Title", _pauseCard, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -76f), new Vector2(-20f, -18f));
            Glass.Label("Text", titleRt, "Paused", 40, Color.white, TextAnchor.MiddleCenter);

            var shot = UiKit.Box("Photo",_pauseOverlay,new Vector2(.5f,.5f),0,-264,300,66);
            UiKit.PlateButton(shot,"Photo mode",24,UiKit.Yellow,UiKit.Ink,OpenPhoto);
            var resumeRt = UIFactory.Rect("Resume", _pauseCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            resumeRt.pivot = new Vector2(0.5f, 1f);
            resumeRt.anchoredPosition = new Vector2(0f, -90f);
            resumeRt.sizeDelta = new Vector2(352f, 64f);
            Glass.PlateButton(resumeRt, "Resume", 28, ControlArt.Amber, ControlArt.Dark, () => SetPaused(false));

            var restartRt = UIFactory.Rect("RaceAgain", _pauseCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            restartRt.pivot = new Vector2(0.5f, 1f);
            restartRt.anchoredPosition = new Vector2(0f, -166f);
            restartRt.sizeDelta = new Vector2(352f, 64f);
            _pauseRestartBtn = Glass.PlateButton(restartRt, "Race again", 26, PauseNeutralFill, Color.white, () =>
            {
                SetPaused(false);
                if (OnRestart != null) OnRestart();
            });

            _pauseControlsRt = UIFactory.Rect("Controls", _pauseCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            _pauseControlsRt.pivot = new Vector2(0.5f, 1f);
            _pauseControlsRt.anchoredPosition = new Vector2(0f, -242f);
            _pauseControlsRt.sizeDelta = new Vector2(352f, 64f);
            Glass.PlateButton(_pauseControlsRt, "Controls", 26, PauseNeutralFill, Color.white, () => OpenControls());

            _pauseMenuRt = UIFactory.Rect("Menu", _pauseCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            _pauseMenuRt.pivot = new Vector2(0.5f, 1f);
            _pauseMenuRt.anchoredPosition = new Vector2(0f, -318f);
            _pauseMenuRt.sizeDelta = new Vector2(352f, 64f);
            Glass.PlateButton(_pauseMenuRt, "Menu", 26, ControlArt.Red, Color.white, () =>
            {
                SetPaused(false);
                if (OnBackToMenu != null) OnBackToMenu();
            });

            _pauseOverlay.gameObject.SetActive(false);
        }

        // ==============================================================================
        //  SCREEN TRANSITIONS (FORWARDING MENU / GARAGE / LEVELS / CUPS TO MenuScreens)
        // ==============================================================================
        void StopOverlays()
        {
            if (_toastRoutine != null) { StopCoroutine(_toastRoutine); _toastRoutine = null; }
            if (_bannerPlate != null) _bannerPlate.gameObject.SetActive(false);
            if (_countdownRoutine != null) { StopCoroutine(_countdownRoutine); _countdownRoutine = null; }
            if (_countdownPlate != null) _countdownPlate.gameObject.SetActive(false);
        }

        public void HideMenus()
        {
            if (_menus != null) _menus.HideAll();
        }

        void PrepareMenuTransition()
        {
            CloseModeScreen();
            CloseControlsIfOpen();
            SetPaused(false);
            if (_touch != null) _touch.ReleaseAll();
            Haptics.Stop();
            HideFinishReplayOverlay();
            StopResultsAnimations();
            StopOverlays();
            HideWrongWay();
            HidePreRaceCardImmediate();
            SetHint("");
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        static void CloseControlsIfOpen()
        {
            for (int i = 0; i < 4 && ControlsPage.IsOpen; i++)
                ControlsPage.CloseTop();
        }

        public void ShowMenu()
        {
            PrepareMenuTransition();
            if (_menus != null && !_forwardingMenu)
            {
                _forwardingMenu = true;
                try { _menus.ShowMenu(); }
                finally { _forwardingMenu = false; }
            }
            else if (_menus == null && GameDirector.Instance != null)
            {
                GameDirector.Instance.ShowStage(GarageStage.Scene.Menu);
            }
        }

        public void ShowCarSelect()
        {
            PrepareMenuTransition();
            if (_menus != null && !_forwardingMenu)
            {
                _forwardingMenu = true;
                try { _menus.ShowGarage(); }
                finally { _forwardingMenu = false; }
            }
            else if (_menus == null && GameDirector.Instance != null)
            {
                GameDirector.Instance.ShowStage(GarageStage.Scene.Garage);
            }
        }

        public void ShowLevelSelect()
        {
            PrepareMenuTransition();
            if (_menus != null && !_forwardingMenu)
            {
                _forwardingMenu = true;
                try { _menus.ShowLevels(); }
                finally { _forwardingMenu = false; }
            }
        }

        public void ShowCups()
        {
            PrepareMenuTransition();
            if (_menus != null && !_forwardingMenu)
            {
                _forwardingMenu = true;
                try { _menus.ShowCups(); }
                finally { _forwardingMenu = false; }
            }
        }

        public void ShowHud()
        {
            CloseModeScreen();
            SetPaused(false);
            HideFinishReplayOverlay();
            StopResultsAnimations();
            if (_touch != null) _touch.ReleaseAll();
            ApplyHudLayout(TouchControls.ShouldShow);

            HideWrongWay();
            if (_menus != null) _menus.HideAll();
            Toggle(_hudPanel, true);
            Toggle(_resultsPanel, false);
        }

        // ==============================================================================
        //  FINISH REPLAY OVERLAY & PAUSE
        // ==============================================================================
        public void ShowFinishReplayOverlay(int position, Action onSkip)
        {
            SetPaused(false);
            HideWrongWay();
            HidePreRaceCardImmediate();
            SetHint("");
            if (_toastRoutine != null) { StopCoroutine(_toastRoutine); _toastRoutine = null; }
            if (_bannerPlate != null) _bannerPlate.gameObject.SetActive(false);
            if (_countdownRoutine != null) { StopCoroutine(_countdownRoutine); _countdownRoutine = null; }
            if (_countdownPlate != null) _countdownPlate.gameObject.SetActive(false);
            if (_stuntPlate != null) _stuntPlate.gameObject.SetActive(false);
            _stuntFeedActive = false;

            // Hide all gameplay HUD widgets so ONLY the place banner and "Tap to skip" show.
            if (_touch != null) _touch.ReleaseAll();
            Toggle(_hudPanel, false);

            _replayOnSkip = onSkip;
            _replayOverlayElapsed = 0f;
            _replayOverlayActive = true;

            if (_replayPlaceLabel != null)
                _replayPlaceLabel.text = position > 0 ? PlaceWithSuffix(position) : "Finish";
            if (_replayPlaceFill != null)
                _replayPlaceFill.color = PositionBadgeColor(position);

            if (_replayOverlay != null) _replayOverlay.gameObject.SetActive(true);
            if (_replayPlacePlate != null) UiKit.Pop(_replayPlacePlate, 0.18f);
        }

        public void HideFinishReplayOverlay()
        {
            _replayOverlayActive = false;
            _replayOnSkip = null;
            if (_replayOverlay != null && _replayOverlay.gameObject.activeSelf)
                _replayOverlay.gameObject.SetActive(false);
        }

        public void TogglePause()
        {
            if (_replayOverlayActive) return;
            if (_hudPanel == null || !_hudPanel.gameObject.activeSelf) return;
            SetPaused(!_paused);
        }

        public void SetPaused(bool paused)
        {
            if (paused)
            {
                if (_replayOverlayActive) return;
                if (_hudPanel == null || !_hudPanel.gameObject.activeSelf) return;
            }
            else
            {
                CloseControlsIfOpen();
            }

            if (!paused && photoPanel) ClosePhoto();
            if (_paused == paused)
            {
                if (!paused && _pauseOverlay != null && _pauseOverlay.gameObject.activeSelf)
                    _pauseOverlay.gameObject.SetActive(false);
                return;
            }

            _paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (_touch != null) _touch.SetTouchable(!paused && !duelHud);
            var photoButton=_pauseOverlay.Find("Photo");
            if(photoButton) photoButton.gameObject.SetActive(!duelHud);
            if(duelHud) foreach(var key in keys) key.Release();

            if (paused)
            {
                if (_touch != null) _touch.ReleaseAll();
                Haptics.Stop();

                bool canRestart = GameDirector.Instance == null || GameDirector.Instance.CanRestartCurrentRace;
                if (_pauseRestartBtn != null)
                    _pauseRestartBtn.gameObject.SetActive(canRestart);
                if (_pauseControlsRt != null)
                    _pauseControlsRt.anchoredPosition = new Vector2(0f, canRestart ? -242f : -166f);
                if (_pauseMenuRt != null)
                    _pauseMenuRt.anchoredPosition = new Vector2(0f, canRestart ? -318f : -242f);
                if (_pauseCard != null)
                    _pauseCard.sizeDelta = new Vector2(420f, canRestart ? 416f : 340f);
            }
            if (_pauseOverlay != null)
                _pauseOverlay.gameObject.SetActive(paused);
        }

        // ==============================================================================
        //  COUNTDOWN & BANNERS
        // ==============================================================================
        public void PlayCountdown(int value)
        {
            if (_countdownPlate == null) return;
            if (_countdownRoutine != null) StopCoroutine(_countdownRoutine);
            _countdownRoutine = StartCoroutine(CountdownPop(value));
        }

        IEnumerator CountdownPop(int value)
        {
            bool isGo = value <= 0;

            _countdownPlate.gameObject.SetActive(true);
            if (_countdownBase != null) _countdownBase.enabled = true;
            if (_countdownFill != null)
            {
                _countdownFill.enabled = isGo;
                if (isGo) _countdownFill.color = ControlArt.Green;
            }
            if (_countdownRing != null)
            {
                _countdownRing.enabled = !isGo;
                _countdownRing.color = ControlArt.Amber;
                _countdownRing.fillAmount = 1f;
            }
            if (_countdownLabel != null)
            {
                _countdownLabel.text = isGo ? "Go!" : CachedInt(value);
                _countdownLabel.fontSize = isGo ? 72 : 92;
                _countdownLabel.color = isGo ? ControlArt.Dark : Color.white;
            }
            if (_countdownShadow != null)
                _countdownShadow.enabled = !isGo;

            AudioManager.Play(isGo ? SfxId.GoBeep : SfxId.CountdownBeep);

            float elapsed = 0f;
            float duration = isGo ? 0.95f : 0.96f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);

                if (!isGo && _countdownRing != null)
                    _countdownRing.fillAmount = 1f - k;

                float scale;
                if (k < 0.16f)
                {
                    float u = k / 0.16f;
                    scale = Mathf.Lerp(isGo ? 1.55f : 1.32f, 0.94f, u * u);
                }
                else if (k < 0.30f)
                {
                    float u = (k - 0.16f) / 0.14f;
                    scale = Mathf.Lerp(0.94f, 1.04f, Mathf.SmoothStep(0f, 1f, u));
                }
                else if (k < 0.78f)
                {
                    float u = (k - 0.30f) / 0.48f;
                    scale = Mathf.Lerp(1.04f, 1.0f, u);
                }
                else
                {
                    float u = (k - 0.78f) / 0.22f;
                    scale = Mathf.Lerp(1.0f, isGo ? 1.08f : 0.94f, u);
                }

                _countdownPlate.localScale = new Vector3(scale, scale, 1f);
                if (_countdownGroup != null)
                {
                    float fadeStart = isGo ? 0.70f : 0.84f;
                    _countdownGroup.alpha = k > fadeStart ? Mathf.InverseLerp(1f, fadeStart, k) : 1f;
                }
                yield return null;
            }

            _countdownPlate.gameObject.SetActive(false);
            _countdownPlate.localScale = Vector3.one;
            if (_countdownGroup != null) _countdownGroup.alpha = 1f;
            _countdownRoutine = null;
        }

        public void Toast(string message, Color color, float duration = 1.6f)
        {
            ShowBannerPlate(message, color, duration, false);
        }

        /// <summary>Slides the Final lap! pill in once per race.</summary>
        public void ShowFinalLapBanner()
        {
            if (_finalLapShown) return;
            _finalLapShown = true;
            ShowBannerPlate("Final lap!", ControlArt.Amber, 2.0f, true);
        }

        /// <summary>Pops the place banner when crossing the line without FinishReplay.</summary>
        public void ShowFinishBanner(int position)
        {
            HideWrongWay();
            string text = position > 0 ? PlaceWithSuffix(position) : "Finish!";
            ShowBannerPlate(text, ControlArt.Amber, 1.8f, false);
        }

        void ShowBannerPlate(string message, Color accentColor, float duration, bool slideIn)
        {
            if (_bannerPlate == null || string.IsNullOrEmpty(message)) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(BannerRoutine(message, accentColor, duration, slideIn));
        }

        IEnumerator BannerRoutine(string message, Color accentColor, float duration, bool slideIn)
        {
            _bannerPlate.gameObject.SetActive(true);
            if (_hitIcon && _hitIcon.enabled)
            {
                _hitIcon.enabled = false;
                _toastLabel.rectTransform.anchoredPosition -= Vector2.right * 16;
            }
            if (_toastLabel != null)
            {
                _toastLabel.text = message;
                _toastLabel.color = Color.white;
            }

            float width = Mathf.Clamp(message.Length * 16.5f + 72f, 220f, 620f);
            _bannerPlate.sizeDelta = new Vector2(width, 62f);
            MakeRoomForBanner(width + 48f);

            if (_bannerAccent != null)
            {
                Color barCol = accentColor.a > 0.01f
                    ? new Color(accentColor.r, accentColor.g, accentColor.b, 1f)
                    : ControlArt.Amber;
                _bannerAccent.color = barCol;
                _bannerAccent.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(width * 0.30f, 60f, 140f), 4f);
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (slideIn)
                {
                    float slideInTime = 0.26f;
                    float slideOutStart = Mathf.Max(slideInTime + 0.2f, duration - 0.30f);
                    float xPos;
                    float alpha = 1f;
                    if (elapsed < slideInTime)
                    {
                        float u = elapsed / slideInTime;
                        float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                        xPos = Mathf.Lerp(640f, -12f, ease);
                        alpha = Mathf.Clamp01(u * 2.5f);
                    }
                    else if (elapsed < slideOutStart)
                    {
                        float settle = Mathf.Clamp01((elapsed - slideInTime) / 0.12f);
                        xPos = Mathf.Lerp(-12f, 0f, settle);
                    }
                    else
                    {
                        float u = Mathf.Clamp01((elapsed - slideOutStart) / (duration - slideOutStart));
                        xPos = Mathf.Lerp(0f, -640f, u * u);
                        alpha = 1f - u;
                    }
                    _bannerPlate.anchoredPosition = new Vector2(xPos, 0f);
                    _bannerPlate.localScale = Vector3.one;
                    _bannerGroup.alpha = alpha;
                }
                else
                {
                    _bannerPlate.anchoredPosition = Vector2.zero;
                    float pop = elapsed < 0.20f
                        ? Mathf.Lerp(BannerPop, 1f, Mathf.SmoothStep(0f, 1f, elapsed / 0.20f))
                        : 1f;
                    _bannerPlate.localScale = new Vector3(pop, pop, 1f);
                    _bannerGroup.alpha = elapsed > duration - 0.30f
                        ? Mathf.InverseLerp(duration, duration - 0.30f, elapsed)
                        : 1f;
                }
                yield return null;
            }

            _bannerPlate.gameObject.SetActive(false);
            _bannerPlate.anchoredPosition = Vector2.zero;
            _bannerPlate.localScale = Vector3.one;
            _bannerGroup.alpha = 1f;
            _toastRoutine = null;
        }

        void Toggle(RectTransform panel, bool on)
        {
            if (panel != null && panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
        }

        void Update()
        {
            if (_replayOverlayActive)
            {
                _replayOverlayElapsed += Time.unscaledDeltaTime;
                return;
            }

            if (_paused) return;

            if(duelHud) { RefreshDuel(); return; }
            UpdateResultsResponsiveLayout();
            UpdateHud();
        }
    }
}
