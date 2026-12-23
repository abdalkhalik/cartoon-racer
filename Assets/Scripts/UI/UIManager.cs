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
        public Action OnStartRace;
        public Action OnRestart;
        public Action OnBackToMenu;
        public Action OnNextLevel;
        public Action OnLookTierChanged;
        public Action<int> OnCarPicked;
        public Action<int> OnLevelPicked;
        public Action OnGoToCups;

        Canvas _canvas;
        MenuScreens _menus;
        RectTransform _hudPanel;
        RectTransform _resultsPanel;
        RectTransform _overlayRoot;

        // Countdown & banners (overlay layer)
        RectTransform _countdownPlate;
        CanvasGroup _countdownGroup;
        Image _countdownFill;
        Text _countdownLabel;

        RectTransform _bannerPlate;
        CanvasGroup _bannerGroup;
        Image _bannerFill;
        Text _toastLabel;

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
        static readonly Color DimScrim = new Color(0.08f, 0.09f, 0.13f, 0.56f);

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

        public bool HandleBack()
        {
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
            if (_paused)
            {
                _paused = false;
                Time.timeScale = 1f;
            }
            UnhookDirectorReport();
            UnhookPlayerPower();
            UnhookStuntTracker();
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
            if (report != null) ShowResults(report);
        }

        // ==============================================================================
        public void BuildUI()
        {
            EnsureStringCaches();
            _canvas = UiKit.CreateCanvas("GameCanvas", transform, 10);
            UIFactory.EnsureEventSystem();

            // Everything sits inside the device safe area, clear of notches and nav bars.
            var safeRoot = UIFactory.Rect("SafeRoot", _canvas.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            safeRoot.gameObject.AddComponent<SafeAreaFitter>();
            Transform root = safeRoot;

            var menuRoot = UIFactory.Rect("MenuScreens", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _menus = gameObject.AddComponent<MenuScreens>();
            _menus.Build(this, menuRoot);

            BuildHud(root);
            BuildResults(root);
            BuildOverlays(root);

            HookDirectorReport();
            ApplyHudLayout(TouchControls.ShouldShow);
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        void BuildOverlays(Transform root)
        {
            _overlayRoot = UIFactory.Rect("Overlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 1. 3, 2, 1, Go! badge.
            _countdownPlate = UIFactory.Rect("Countdown", _overlayRoot, new Vector2(0.5f, 0.54f),
                new Vector2(0.5f, 0.54f), Vector2.zero, Vector2.zero);
            _countdownPlate.pivot = new Vector2(0.5f, 0.5f);
            _countdownPlate.sizeDelta = new Vector2(168f, 168f);
            _countdownFill = UiKit.Plate(_countdownPlate, UiKit.Red, 28f, true);
            _countdownGroup = _countdownPlate.gameObject.AddComponent<CanvasGroup>();
            _countdownGroup.blocksRaycasts = false;
            _countdownGroup.interactable = false;
            _countdownLabel = UiKit.Label("Text", _countdownPlate, "", 96, UiKit.White, TextAnchor.MiddleCenter);
            _countdownPlate.gameObject.SetActive(false);

            // 2. Event / toast / Final lap / Return to the track banner plate.
            _bannerPlate = UIFactory.Rect("Banner", _overlayRoot, new Vector2(0.5f, 0.80f),
                new Vector2(0.5f, 0.80f), Vector2.zero, Vector2.zero);
            _bannerPlate.pivot = new Vector2(0.5f, 0.5f);
            _bannerPlate.sizeDelta = new Vector2(380f, 62f);
            _bannerFill = UiKit.Plate(_bannerPlate, UiKit.White, 20f, true);
            _bannerGroup = _bannerPlate.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
            var bannerTextRt = UIFactory.Rect("TextHolder", _bannerPlate, Vector2.zero, Vector2.one,
                new Vector2(22f, 4f), new Vector2(-22f, -4f));
            _toastLabel = UiKit.Label("Text", bannerTextRt, "", 30, UiKit.Ink, TextAnchor.MiddleCenter);
            _bannerPlate.gameObject.SetActive(false);

            // 3. Persistent Wrong way plate.
            _wrongWayPlate = UIFactory.Rect("WrongWay", _overlayRoot, new Vector2(0.5f, 0.70f),
                new Vector2(0.5f, 0.70f), Vector2.zero, Vector2.zero);
            _wrongWayPlate.pivot = new Vector2(0.5f, 0.5f);
            _wrongWayPlate.sizeDelta = new Vector2(280f, 60f);
            UiKit.Plate(_wrongWayPlate, UiKit.Red, 20f, true);
            _wrongWayLabel = UiKit.Label("Text", _wrongWayPlate, "Wrong way!", 30, UiKit.White, TextAnchor.MiddleCenter);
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

            var scrim = _pauseOverlay.gameObject.AddComponent<Image>();
            scrim.color = DimScrim;
            scrim.raycastTarget = true;

            var card = UIFactory.Rect("Card", _pauseOverlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(400f, 344f);
            UiKit.Plate(card, UiKit.White, 26f, true);

            var titleRt = UIFactory.Rect("Title", card, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -76f), new Vector2(-20f, -16f));
            UiKit.Label("Text", titleRt, "Paused", 42, UiKit.Ink, TextAnchor.MiddleCenter);

            var resumeRt = UIFactory.Rect("Resume", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            resumeRt.pivot = new Vector2(0.5f, 1f);
            resumeRt.anchoredPosition = new Vector2(0f, -92f);
            resumeRt.sizeDelta = new Vector2(332f, 68f);
            UiKit.PlateButton(resumeRt, "Resume", 30, UiKit.Yellow, UiKit.Ink, () => SetPaused(false));

            var restartRt = UIFactory.Rect("RaceAgain", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            restartRt.pivot = new Vector2(0.5f, 1f);
            restartRt.anchoredPosition = new Vector2(0f, -174f);
            restartRt.sizeDelta = new Vector2(332f, 68f);
            _pauseRestartBtn = UiKit.PlateButton(restartRt, "Race again", 28, UiKit.White, UiKit.Ink, () =>
            {
                SetPaused(false);
                if (OnRestart != null) OnRestart();
            });

            var menuRt = UIFactory.Rect("Menu", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            menuRt.pivot = new Vector2(0.5f, 1f);
            menuRt.anchoredPosition = new Vector2(0f, -256f);
            menuRt.sizeDelta = new Vector2(332f, 68f);
            UiKit.PlateButton(menuRt, "Menu", 28, UiKit.Red, UiKit.White, () =>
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
            SetPaused(false);
            HideFinishReplayOverlay();
            StopResultsAnimations();
            StopOverlays();
            HideWrongWay();
            HidePreRaceCardImmediate();
            SetHint("");
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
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
            SetPaused(false);
            HideFinishReplayOverlay();
            StopResultsAnimations();
            if (TouchControls.ShouldShow != _usingTouchLayout)
                ApplyHudLayout(TouchControls.ShouldShow);

            HideWrongWay();
            if (_menus != null) _menus.HideAll();
            Toggle(_hudPanel, true);
            Toggle(_resultsPanel, false);
            RefreshRestartButtonState();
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

            if (_paused == paused)
            {
                if (!paused && _pauseOverlay != null && _pauseOverlay.gameObject.activeSelf)
                    _pauseOverlay.gameObject.SetActive(false);
                return;
            }

            _paused = paused;
            Time.timeScale = paused ? 0f : 1f;

            if (_pauseRestartBtn != null)
            {
                bool canRestart = GameDirector.Instance == null || GameDirector.Instance.CanRestartCurrentRace;
                _pauseRestartBtn.gameObject.SetActive(canRestart);
            }
            if (_pauseOverlay != null)
                _pauseOverlay.gameObject.SetActive(paused);
        }

        // ==============================================================================
        //  COUNTDOWN & BANNERS
        // ==============================================================================
        public void PlayCountdown(int value)
        {
            if (_countdownRoutine != null) StopCoroutine(_countdownRoutine);
            _countdownRoutine = StartCoroutine(CountdownPop(value));
        }

        IEnumerator CountdownPop(int value)
        {
            bool isGo = value <= 0;
            Color fillCol;
            Color txtCol;
            if (isGo) { fillCol = UiKit.Green; txtCol = UiKit.Ink; }
            else if (value == 1) { fillCol = UiKit.Yellow; txtCol = UiKit.Ink; }
            else if (value == 2) { fillCol = OrangeBeat; txtCol = UiKit.Ink; }
            else { fillCol = UiKit.Red; txtCol = UiKit.White; }

            _countdownPlate.gameObject.SetActive(true);
            _countdownPlate.sizeDelta = isGo ? new Vector2(244f, 138f) : new Vector2(168f, 168f);
            _countdownLabel.text = isGo ? "Go!" : CachedInt(value);
            _countdownLabel.fontSize = isGo ? 86 : 100;
            _countdownLabel.color = txtCol;
            if (_countdownFill != null) _countdownFill.color = fillCol;

            AudioManager.Play(isGo ? SfxId.GoBeep : SfxId.CountdownBeep);

            float elapsed = 0f;
            float duration = isGo ? 0.95f : 0.85f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);

                float scale;
                if (k < 0.18f)
                {
                    float u = k / 0.18f;
                    scale = Mathf.Lerp(1.85f, 0.92f, u * u);
                }
                else if (k < 0.34f)
                {
                    float u = (k - 0.18f) / 0.16f;
                    scale = Mathf.Lerp(0.92f, 1.06f, Mathf.SmoothStep(0f, 1f, u));
                }
                else if (k < 0.72f)
                {
                    float u = (k - 0.34f) / 0.38f;
                    scale = Mathf.Lerp(1.06f, 1.0f, u);
                }
                else
                {
                    float u = (k - 0.72f) / 0.28f;
                    scale = Mathf.Lerp(1.0f, 1.10f, u);
                }

                _countdownPlate.localScale = new Vector3(scale, scale, 1f);
                _countdownGroup.alpha = k > 0.70f ? Mathf.InverseLerp(1f, 0.70f, k) : 1f;
                yield return null;
            }

            _countdownPlate.gameObject.SetActive(false);
            _countdownPlate.localScale = Vector3.one;
            _countdownGroup.alpha = 1f;
            _countdownRoutine = null;
        }

        public void Toast(string message, Color color, float duration = 1.6f)
        {
            ShowBannerPlate(message, color, duration, false);
        }

        /// <summary>Slides the Final lap! plate in once per race.</summary>
        public void ShowFinalLapBanner()
        {
            if (_finalLapShown) return;
            _finalLapShown = true;
            ShowBannerPlate("Final lap!", UiKit.Yellow, 2.0f, true);
        }

        /// <summary>Pops the place banner when crossing the line without FinishReplay.</summary>
        public void ShowFinishBanner(int position)
        {
            HideWrongWay();
            string text = position > 0 ? PlaceWithSuffix(position) : "Finish!";
            ShowBannerPlate(text, PositionBadgeColor(position), 1.8f, false);
        }

        void ShowBannerPlate(string message, Color fillColor, float duration, bool slideIn)
        {
            if (_bannerPlate == null || string.IsNullOrEmpty(message)) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(BannerRoutine(message, fillColor, duration, slideIn));
        }

        IEnumerator BannerRoutine(string message, Color fillColor, float duration, bool slideIn)
        {
            _bannerPlate.gameObject.SetActive(true);
            _toastLabel.text = message;

            // Choose dark ink text on bright fills, white text on saturated dark/red fills.
            float luma = fillColor.r * 0.299f + fillColor.g * 0.587f + fillColor.b * 0.114f;
            _toastLabel.color = luma < 0.45f ? UiKit.White : UiKit.Ink;
            if (_bannerFill != null) _bannerFill.color = new Color(fillColor.r, fillColor.g, fillColor.b, 1f);

            float width = Mathf.Clamp(message.Length * 18f + 72f, 240f, 620f);
            _bannerPlate.sizeDelta = new Vector2(width, 62f);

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
                        ? Mathf.Lerp(1.24f, 1f, Mathf.SmoothStep(0f, 1f, elapsed / 0.20f))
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

            UpdateResultsResponsiveLayout();
            UpdateHud();
        }
    }
}
