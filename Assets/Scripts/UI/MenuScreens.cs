using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Builds and drives the new flat-cartoon menu screens: Main Menu, Garage, Levels, Cups
    /// and the Settings overlay. Split across partial files per screen for readability.
    /// Zero per-frame allocations; all plates slide in on unscaled time (instant with fewer effects).
    /// </summary>
    public partial class MenuScreens : MonoBehaviour
    {
        const string PrefPaint = "cr_paint";
        const string PrefLastLevel = "cr_last_level";
        const string PrefSound = "cr_sound";
        const float DefaultSfxVolume = 0.55f;

        enum ScreenKind
        {
            None = 0,
            Menu = 1,
            Garage = 2,
            Levels = 3,
            Cups = 4
        }

        UIManager _ui;
        RectTransform _root;
        GarageStage _stage;
        bool _stageCameraApplied;

        ScreenKind _active = ScreenKind.None;
        bool _settingsOpen;
        int _paintIndex;
        Vector2 _lastRootSize = new Vector2(-1f, -1f);

        // ---- Main Menu widgets ---------------------------------------------------------
        RectTransform _menuRoot;
        UiSlideGroup _menuSlide;
        RectTransform _menuTitleRt;
        RectTransform _menuTopRightRt;
        Text _menuStarsLabel;
        Text _menuCoinsLabel;

        RectTransform _menuRaceRt;
        RectTransform _menuRaceSubRt;
        Text _menuRaceSubLabel;
        string _menuRaceSubFullText = "Level 1, Sunny Meadow";
        RawImage _menuRaceThumbRaw;
        Image _menuRaceThumbVehIcon;
        Image _menuRaceThumbLockIcon;

        RectTransform _menuGarageRt;
        RectTransform _menuLevelsRt;
        RectTransform _menuCupsRt;
        Text _menuCupsLeftLabel;
        Text _menuCupsRightLabel;
        Text _menuCupsCenterLabel;

        RectTransform _menuDailyRt;
        Text _menuDailyHeaderLabel;
        Text _menuDailyBodyLabel;
        RectTransform _menuDailyBadgeRt;
        Text _menuDailyBadgeLabel;
        int _lastDailyMinutes = -1;
        bool _lastDailyClaimed;
        int _lastDailyDateKey = -1;

        // ---- Settings overlay widgets --------------------------------------------------
        RectTransform _settingsRoot;
        UiSlideGroup _settingsSlide;
        RectTransform _settingsPlateRt;
        Image[] _gfxBtnFills;
        Text[] _gfxBtnLabels;
        static readonly string[] GfxNames = { "Auto", "Low", "Medium", "High", "Ultra" }; // GraphicsChoice + 1
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly Image[] _rateFills = new Image[2];
        readonly Text[] _rateLabels = new Text[2];
#endif
        Image[] _driveBtnFills;
        Text[] _driveBtnLabels;
        Image _ghostToggleFill;
        Text _ghostToggleLabel;
        Image _effectsToggleFill;
        Text _effectsToggleLabel;
        Image _soundToggleFill;
        Text _soundToggleLabel;
        bool _soundEnabled = true;

        public bool AnyOpen { get { return _active != ScreenKind.None; } }

        // ================================================================================
        //  PUBLIC LIFECYCLE API (CALLED BY UIMANAGER)
        // ================================================================================

        public void Build(UIManager ui, Transform parent)
        {
            _ui = ui;
            _root = UiKit.Stretch("MenuScreens", parent);

            LoadSavedPrefs();

            BuildMenuScreen();
            BuildGarageScreen();
            BuildLevelsScreen();
            BuildCupsScreen();
            BuildSettingsOverlay();

            HideAll();
        }

        public void ShowMenu()
        {
            if (_menuRoot == null) return;
            CloseSettingsImmediate();
            SetActiveScreen(ScreenKind.Menu);
            ApplyResponsiveLayout(true);
            RefreshMenu();
            ShowMenuStage();
            if (_menuSlide != null) _menuSlide.Play();
        }

        public void ShowGarage()
        {
            if (_garageRoot == null) return;
            CloseSettingsImmediate();
            SetActiveScreen(ScreenKind.Garage);
            OpenGarage();
            ApplyResponsiveLayout(true);
            if (_garageSlide != null) _garageSlide.Play();
        }

        public void ShowLevels()
        {
            if (_levelsRoot == null) return;
            CloseSettingsImmediate();
            HideStage();
            SetActiveScreen(ScreenKind.Levels);
            OpenLevels();
            ApplyResponsiveLayout(true);
            RefreshLevels();
            if (_levelsSlide != null) _levelsSlide.Play();
        }

        public void ShowCups()
        {
            if (_cupsRoot == null) return;
            CloseSettingsImmediate();
            HideStage();
            SetActiveScreen(ScreenKind.Cups);
            OpenCups();
            ApplyResponsiveLayout(true);
            RefreshCups();
            if (_cupsSlide != null) _cupsSlide.Play();
        }

        public void HideAll()
        {
            CloseHub();
            CloseSettingsImmediate();
            HideStage();
            SetActiveScreen(ScreenKind.None);
        }

        /// <summary>Android / Escape back navigation. Returns true when this screen consumed the press.</summary>
        public bool HandleBack()
        {
            if (hub) { CloseHub(); return true; }
            if (_settingsOpen)
            {
                CloseSettings();
                return true;
            }
            if (_active == ScreenKind.Cups && _cupConfirmOpen)
            {
                CloseCupConfirm();
                return true;
            }
            if (_active == ScreenKind.Garage || _active == ScreenKind.Levels || _active == ScreenKind.Cups)
            {
                ShowMenu();
                return true;
            }
            return false;
        }

        // ================================================================================
        //  UNITY EVENTS & PER-FRAME UPDATES (ZERO ALLOCATIONS)
        // ================================================================================

        void OnEnable()
        {
            RemoteFlags.Changed -= HandleRemoteFlagsChanged;
            RemoteFlags.Changed += HandleRemoteFlagsChanged;
        }

        void OnDisable()
        {
            RemoteFlags.Changed -= HandleRemoteFlagsChanged;
            HideStage();
        }

        void OnDestroy()
        {
            pending?.Dispose();
            RemoteFlags.Changed -= HandleRemoteFlagsChanged;
            HideStage();
        }

        void HandleRemoteFlagsChanged()
        {
            if (_active == ScreenKind.Levels)
                RefreshLevels();
            else if (_active == ScreenKind.Menu)
                RefreshMenu();
        }

        void Update()
        {
            LobbyTick();
            if (_active == ScreenKind.None) return;

            ApplyResponsiveLayout(false);

            if (_active == ScreenKind.Menu)
                UpdateMenuDailyClock();
            else if (_active == ScreenKind.Garage)
                UpdateGarage();
        }

        void SetActiveScreen(ScreenKind kind)
        {
            _active = kind;
            if (_menuRoot != null) _menuRoot.gameObject.SetActive(kind == ScreenKind.Menu);
            if (_garageRoot != null) _garageRoot.gameObject.SetActive(kind == ScreenKind.Garage);
            if (_levelsRoot != null) _levelsRoot.gameObject.SetActive(kind == ScreenKind.Levels);
            if (_cupsRoot != null) _cupsRoot.gameObject.SetActive(kind == ScreenKind.Cups);
        }

        void ApplyResponsiveLayout(bool force)
        {
            if (_root == null) return;
            Vector2 sz = _root.rect.size;
            if (sz.x < 100f || sz.y < 100f)
                sz = new Vector2(1280f, 720f);

            if (!force && Mathf.Abs(sz.x - _lastRootSize.x) < 1f && Mathf.Abs(sz.y - _lastRootSize.y) < 1f)
                return;

            _lastRootSize = sz;

            if (_active == ScreenKind.Menu)
                LayoutMenu(sz.x, sz.y);
            else if (_active == ScreenKind.Garage)
                LayoutGarage(sz.x, sz.y);
            else if (_active == ScreenKind.Levels)
                LayoutLevels(sz.x, sz.y);
            else if (_active == ScreenKind.Cups)
                LayoutCups(sz.x, sz.y);
        }

        void LoadSavedPrefs()
        {
            int savedPaint = PlayerPrefs.GetInt(PrefPaint, _ui != null ? _ui.SelectedCar : 0);
            int maxPaints = Palette.CarBody != null ? Palette.CarBody.Length : 1;
            savedPaint = Mathf.Clamp(savedPaint, 0, Mathf.Max(0, maxPaints - 1));
            if (!Garage.Owns(savedPaint)) savedPaint = 0;
            _paintIndex = savedPaint;
            if (_ui != null && _ui.OnCarPicked != null)
                _ui.OnCarPicked(_paintIndex);

            _soundEnabled = PlayerPrefs.GetInt(PrefSound, 1) != 0;
            ApplySoundSetting(_soundEnabled, save: false);
        }

        void SavePaintIndex(int index)
        {
            _paintIndex = index;
            if (!IsAutomatedRun())
            {
                PlayerPrefs.SetInt(PrefPaint, index);
                PlayerPrefs.Save();
            }
            if (_ui != null && _ui.OnCarPicked != null)
                _ui.OnCarPicked(index);
        }

        void SaveLastPlayedLevel(int levelIndex)
        {
            if (IsAutomatedRun()) return;
            PlayerPrefs.SetInt(PrefLastLevel, levelIndex);
            PlayerPrefs.Save();
        }

        static bool IsAutomatedRun()
        {
            if (AutoShot.Active) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return true;
#endif
            return Application.isBatchMode;
        }

        // ================================================================================
        //  3D GARAGE STAGE COORDINATION
        // ================================================================================

        GarageStage EnsureStage()
        {
            if (_stage != null) return _stage;
            _stage = FindAnyObjectByType<GarageStage>();
            if (_stage == null)
            {
                GameObject host = GameDirector.Instance != null ? GameDirector.Instance.gameObject : gameObject;
                _stage = host.AddComponent<GarageStage>();
            }
            return _stage;
        }

        void ShowStage(GarageStage.Scene scene, VehicleType vehicle)
        {
            GarageStage stage = EnsureStage();
            if (stage == null) return;

            // The garage may show a vehicle that is not bought yet; the menu shows the picked one.
            MachineId machine = scene == GarageStage.Scene.Garage
                ? _garageMachine
                : Machines.ForPlayer(vehicle, _paintIndex);
            int eng = Upgrades.Level(machine, UpgradeKind.Engine);
            int tyr = Upgrades.Level(machine, UpgradeKind.Tyres);
            int spr = Upgrades.Level(machine, UpgradeKind.Springs);
            int bod = Upgrades.Level(machine, UpgradeKind.Body);

            stage.Show(scene, vehicle, machine, _paintIndex, RiderCatalog.Selected, eng, tyr, spr, bod);

            if (!_stageCameraApplied)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    stage.ApplyToCamera(cam, cam.GetComponent<CameraFollow>());
                    _stageCameraApplied = true;
                }
            }
        }

        void ShowMenuStage()
        {
            int next = ResolveNextRaceLevel();
            VehicleType vehicle = (Levels.All != null && next >= 0 && next < Levels.All.Length)
                ? Levels.All[next].Vehicle
                : VehicleType.Car;
            ShowStage(GarageStage.Scene.Menu, vehicle);
        }

        void HideStage()
        {
            _stageCameraApplied = false;
            if (_stage != null && _stage.IsVisible)
                _stage.Hide();
        }

        void HandleStageDrag(float deltaX)
        {
            if (_stage != null && _stage.IsVisible)
                _stage.Turn(-deltaX * 0.45f);
        }

        // ================================================================================
        //  GAME LAUNCH HELPERS
        // ================================================================================

        int ResolveNextRaceLevel()
        {
            int count = Levels.All != null ? Levels.All.Length : 0;
            if (count <= 0) return 0;

            for (int i = 0; i < count; i++)
            {
                if (Levels.IsUnlocked(i) && !Stars.HasWin(i))
                    return i;
            }

            int fallback = GameDirector.Instance != null ? GameDirector.Instance.CurrentLevel : 0;
            int last = PlayerPrefs.GetInt(PrefLastLevel, fallback);
            last = Mathf.Clamp(last, 0, count - 1);
            if (!Levels.IsUnlocked(last)) last = Levels.HighestUnlocked;
            return last;
        }

        void LaunchSingleRace(int levelIndex)
        {
            if (_ui == null) { LaunchCampaignRace(levelIndex); return; }
            _ui.ChooseMode(levelIndex, pick => LaunchCampaignRace(levelIndex,pick));
        }

        void LaunchCampaignRace(int levelIndex,MachineId? pick = null)
        {
            if (Levels.All == null || levelIndex < 0 || levelIndex >= Levels.All.Length) return;
            if (!Levels.IsUnlocked(levelIndex)) return;

            SaveLastPlayedLevel(levelIndex);
            HideAll();

            var director = GameDirector.Instance;
            if (director != null)
            {
                if (director.CurrentLevel != levelIndex)
                {
                    if (_ui != null && _ui.OnLevelPicked != null) _ui.OnLevelPicked(levelIndex);
                    else director.SelectLevel(levelIndex);
                }

                if (pick.HasValue) director.StartSelectedRace(pick);
                else if (_ui != null && _ui.OnStartRace != null) _ui.OnStartRace();
                else director.StartRace();
            }
            else if (_ui != null)
            {
                if (_ui.OnLevelPicked != null) _ui.OnLevelPicked(levelIndex);
                if (_ui.OnStartRace != null) _ui.OnStartRace();
            }
        }

        void LaunchDailyRace()
        {
            if (DailyChallenge.Claimed) return;
            HideAll();
            if (GameDirector.Instance != null)
                GameDirector.Instance.StartDaily();
        }

        // ================================================================================
        //  MAIN MENU SCREEN
        // ================================================================================

        void BuildMenuScreen()
        {
            _menuRoot = UiKit.Stretch("MainMenuScreen", _root);
            _menuSlide = _menuRoot.gameObject.AddComponent<UiSlideGroup>();

            // Full-screen transparent drag catcher behind plates to spin the 3D machine.
            BuildStageDragCatcher(_menuRoot);
            BuildHub();

            // Top-left stacked game title: two separate labels so Baloo's tall line height never
            // pushes "Racer" onto the Race card, keeping clear separation above the card.
            _menuTitleRt = UiKit.Box("GameTitle", _menuRoot, new Vector2(0f, 1f), 40f, 20f, 440f, 182f);
            var line1Rt = UiKit.Box("Line1", _menuTitleRt, new Vector2(0f, 1f), 0f, 0f, 440f, 96f);
            UiKit.Title("Text", line1Rt, "Cartoon", 92, UiKit.Yellow);
            var line2Rt = UiKit.Box("Line2", _menuTitleRt, new Vector2(0f, 1f), 0f, 84f, 440f, 96f);
            UiKit.Title("Text", line2Rt, "Racer", 92, UiKit.Yellow);

            // Top-right cluster: stars pill, coins pill, settings gear (>= 64 touch target).
            _menuTopRightRt = UiKit.Box("TopRight", _menuRoot, new Vector2(1f, 1f), 32f, 26f, 424f, 64f);
            BuildStarPill(_menuTopRightRt, new Vector2(1f, 0.5f), 252f, 0f, 168f, out _menuStarsLabel);
            BuildCoinPill(_menuTopRightRt, new Vector2(1f, 0.5f), 78f, 0f, 162f, out _menuCoinsLabel);
            BuildGearButton(_menuTopRightRt, new Vector2(1f, 0.5f), 0f, 0f, OpenSettings);

            // Bottom-left action stack: Race, Garage + Levels, Cups.
            _menuRaceRt = UiKit.Box("RaceButton", _menuRoot, new Vector2(0f, 0f), 40f, 262f, 520f, 176f);
            UiKit.PlateButtonWithRadius(_menuRaceRt, "", 80, UiKit.Yellow, UiKit.Ink, () =>
            {
                LaunchSingleRace(ResolveNextRaceLevel());
            }, 28f, true);
            var raceBody = _menuRaceRt.Find("Body") as RectTransform;

            var raceWordRt = UiKit.Box("RaceWord", raceBody, new Vector2(0f, 1f), 24f, 14f, 270f, 92f);
            UiKit.Label("Text", raceWordRt, "Race", 82, UiKit.Ink, TextAnchor.MiddleLeft, false);

            _menuRaceSubRt = UiKit.Box("RaceSub", raceBody, new Vector2(0f, 0f), 24f, 20f, 276f, 44f);
            _menuRaceSubLabel = UiKit.Label("Text", _menuRaceSubRt, _menuRaceSubFullText, 26, UiKit.Ink, TextAnchor.MiddleLeft, false);
            _menuRaceSubLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _menuRaceSubLabel.verticalOverflow = VerticalWrapMode.Overflow;

            var racePicRt = UiKit.Box("LevelPic", raceBody, new Vector2(1f, 0.5f), 16f, 0f, 192f, 136f);
            BuildLevelThumb(racePicRt, 16f, out _menuRaceThumbRaw, out _menuRaceThumbVehIcon,
                out _menuRaceThumbLockIcon, 58f);

            _menuGarageRt = UiKit.Box("GarageButton", _menuRoot, new Vector2(0f, 0f), 40f, 142f, 252f, 102f);
            UiKit.PlateButton(_menuGarageRt, "Garage", 38, UiKit.Red, UiKit.White, ShowGarage);

            _menuLevelsRt = UiKit.Box("LevelsButton", _menuRoot, new Vector2(0f, 0f), 308f, 142f, 252f, 102f);
            UiKit.PlateButton(_menuLevelsRt, "Levels", 38, UiKit.White, UiKit.Ink, ShowLevels);

            _menuCupsRt = UiKit.Box("CupsButton", _menuRoot, new Vector2(0f, 0f), 40f, 34f, 520f, 90f);
            UiKit.PlateButton(_menuCupsRt, "", 36, UiKit.Sky, UiKit.Ink, ShowCups);
            var cupsBody = _menuCupsRt.Find("Body") as RectTransform;
            var cupsLeftRt = UiKit.Box("CupName", cupsBody, new Vector2(0f, 0.5f), 26f, 0f, 300f, 64f);
            _menuCupsLeftLabel = UiKit.Label("Text", cupsLeftRt, "", 34, UiKit.Ink, TextAnchor.MiddleLeft, false);
            var cupsRightRt = UiKit.Box("CupStep", cupsBody, new Vector2(1f, 0.5f), 26f, 0f, 180f, 64f);
            _menuCupsRightLabel = UiKit.Label("Text", cupsRightRt, "", 25, UiKit.Ink, TextAnchor.MiddleRight, false);
            var cupsCenterRt = UiKit.Stretch("CupCenter", cupsBody, 20f, 6f, 20f, 6f);
            _menuCupsCenterLabel = UiKit.Label("Text", cupsCenterRt, "Cups", 38, UiKit.Ink, TextAnchor.MiddleCenter, false);

            // Bottom-right Today's race card.
            _menuDailyRt = UiKit.Box("DailyCard", _menuRoot, new Vector2(1f, 0f), 32f, 34f, 420f, 152f);
            UiKit.PlateButtonWithRadius(_menuDailyRt, "", 28, UiKit.White, UiKit.Ink, () =>
            {
                if (DailyChallenge.Claimed)
                    UiKit.Pop(_menuDailyRt, 0.05f);
                else
                    LaunchDailyRace();
            }, 20f, true);
            var dailyBody = _menuDailyRt.Find("Body") as RectTransform;

            var dailyHeaderRt = UiKit.Box("DailyHeader", dailyBody, new Vector2(0f, 1f), 22f, 24f, 360f, 30f);
            _menuDailyHeaderLabel = UiKit.Label("Text", dailyHeaderRt, "Today's race", 22, UiKit.DailyBlue, TextAnchor.MiddleLeft, false);

            var dailyBodyTextRt = UiKit.Stretch("DailyText", dailyBody, 22f, 16f, 22f, 58f);
            _menuDailyBodyLabel = UiKit.Label("Text", dailyBodyTextRt, "", 26, UiKit.Ink, TextAnchor.UpperLeft, false);
            _menuDailyBodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _menuDailyBodyLabel.verticalOverflow = VerticalWrapMode.Truncate;
            _menuDailyBodyLabel.lineSpacing = 0.72f;
            _menuDailyBodyLabel.resizeTextForBestFit = true;
            _menuDailyBodyLabel.resizeTextMinSize = 18;
            _menuDailyBodyLabel.resizeTextMaxSize = 26;

            // Floating yellow coin pill overlapping the top-right corner of the daily card.
            _menuDailyBadgeRt = UiKit.Box("RewardBadge", dailyBody, new Vector2(1f, 1f), -8f, -34f, 134f, 52f);
            UiKit.Plate(_menuDailyBadgeRt, UiKit.Yellow, 26f, false);
            var badgeBody = _menuDailyBadgeRt.Find("Body") as RectTransform;
            var badgeCoinRt = UiKit.Box("Coin", badgeBody, new Vector2(0f, 0.5f), 14f, 0f, 26f, 26f);
            UiKit.Coin(badgeCoinRt);
            var badgeTxtRt = UiKit.Stretch("Value", badgeBody, 46f, 4f, 12f, 4f);
            _menuDailyBadgeLabel = UiKit.Label("Text", badgeTxtRt, "+150", 25, UiKit.Ink, TextAnchor.MiddleLeft, false);

            RegisterMenuSlideTargets();
        }

        void RegisterMenuSlideTargets()
        {
            _menuSlide.Clear();
            _menuSlide.Add(_menuTitleRt, new Vector2(0f, 80f));
            _menuSlide.Add(_menuTopRightRt, new Vector2(0f, 80f));
            _menuSlide.Add(_menuRaceRt, new Vector2(-120f, 0f));
            _menuSlide.Add(_menuGarageRt, new Vector2(-120f, 0f));
            _menuSlide.Add(_menuLevelsRt, new Vector2(-120f, 0f));
            _menuSlide.Add(_menuCupsRt, new Vector2(-120f, 0f));
            _menuSlide.Add(_menuDailyRt, new Vector2(120f, 0f));
        }

        void LayoutMenu(float width, float height)
        {
            bool wide = width >= 1420f;
            float leftMargin = wide ? 44f : 32f;
            float rightMargin = wide ? 36f : 28f;
            float stackW = wide ? 520f : Mathf.Clamp(width * 0.37f, 436f, 480f);
            float halfW = Mathf.Floor((stackW - 16f) * 0.5f);
            float dailyW = wide ? 420f : Mathf.Clamp(width * 0.305f, 360f, 392f);

            _menuSlide.SnapToRest();

            // Guarantee at least 18 units between logo bottom and Race card top on every aspect.
            const float raceBottom = 258f;
            const float raceH = 176f;
            const float titleH = 182f;
            float raceTopFromTop = height - (raceBottom + raceH);
            float titleTopY = Mathf.Min(20f, Mathf.Max(8f, raceTopFromTop - titleH - 22f));
            _menuTitleRt.anchoredPosition = new Vector2(leftMargin, -titleTopY);
            _menuTopRightRt.anchoredPosition = new Vector2(-rightMargin, -26f);

            _menuRaceRt.sizeDelta = new Vector2(stackW, raceH);
            _menuRaceRt.anchoredPosition = new Vector2(leftMargin, raceBottom);

            _menuGarageRt.sizeDelta = new Vector2(halfW, 100f);
            _menuGarageRt.anchoredPosition = new Vector2(leftMargin, 140f);

            _menuLevelsRt.sizeDelta = new Vector2(stackW - halfW - 16f, 100f);
            _menuLevelsRt.anchoredPosition = new Vector2(leftMargin + halfW + 16f, 140f);

            _menuCupsRt.sizeDelta = new Vector2(stackW, 90f);
            _menuCupsRt.anchoredPosition = new Vector2(leftMargin, 34f);

            _menuDailyRt.sizeDelta = new Vector2(dailyW, 152f);
            _menuDailyRt.anchoredPosition = new Vector2(-rightMargin, 34f);

            // Keep the Race card's picture & subtitle balanced for narrower stack widths.
            var raceBody = _menuRaceRt.Find("Body") as RectTransform;
            if (raceBody != null)
            {
                float picW = wide ? 194f : 168f;
                var picRt = raceBody.Find("LevelPic") as RectTransform;
                if (picRt != null) picRt.sizeDelta = new Vector2(picW, 136f);
                float subW = stackW - picW - (wide ? 56f : 52f);
                if (_menuRaceSubRt != null) _menuRaceSubRt.sizeDelta = new Vector2(subW, 44f);
                FitMenuRaceSubtitle(subW);
            }

            _menuSlide.UpdateRestPositions();
        }

        void FitMenuRaceSubtitle(float maxWidth)
        {
            if (_menuRaceSubLabel == null) return;
            float w = maxWidth > 10f ? maxWidth : (_menuRaceSubRt != null ? _menuRaceSubRt.sizeDelta.x : 250f);
            UiKit.FitSingleLineWithEllipsis(_menuRaceSubLabel, _menuRaceSubFullText, w, 26, 16);
        }

        void RefreshMenu()
        {
            if (_menuStarsLabel != null)
                _menuStarsLabel.text = UiKit.Number(Stars.Total) + " / " + UiKit.Number(Stars.MaxTotal);

            if (_menuCoinsLabel != null)
                _menuCoinsLabel.text = UiKit.Number(Wallet.Points);

            int next = ResolveNextRaceLevel();
            if (Levels.All != null && next >= 0 && next < Levels.All.Length)
            {
                _menuRaceSubFullText = "Level " + UiKit.Number(next + 1) + ", " + Levels.All[next].Name;
                FitMenuRaceSubtitle(_menuRaceSubRt != null ? _menuRaceSubRt.sizeDelta.x : 250f);
                ApplyLevelThumb(next, _menuRaceThumbRaw, _menuRaceThumbVehIcon, _menuRaceThumbLockIcon,
                    locked: false, showLockIcon: false);
            }

            bool cupRunning = Cups.Active && !Cups.IsFinished
                && Cups.ActiveCupIndex >= 0 && Cups.ActiveCupIndex < Cups.All.Length;
            if (_menuCupsCenterLabel != null) _menuCupsCenterLabel.gameObject.SetActive(!cupRunning);
            if (_menuCupsLeftLabel != null)
            {
                _menuCupsLeftLabel.gameObject.SetActive(cupRunning);
                if (cupRunning) _menuCupsLeftLabel.text = Cups.All[Cups.ActiveCupIndex].Name;
            }
            if (_menuCupsRightLabel != null)
            {
                _menuCupsRightLabel.gameObject.SetActive(cupRunning);
                if (cupRunning)
                    _menuCupsRightLabel.text = "Race " + UiKit.Number(Cups.CurrentRaceIndex + 1) + " of " + UiKit.Number(Cups.RacesPerCup);
            }

            _lastDailyMinutes = -1;
            _lastDailyDateKey = -1;
            UpdateMenuDailyClock();
        }

        void UpdateMenuDailyClock()
        {
            if (_menuDailyHeaderLabel == null || _menuDailyBodyLabel == null) return;

            DailyChallengeInfo today = DailyChallenge.Today;
            bool claimed = DailyChallenge.Claimed;
            TimeSpan left = DailyChallenge.TimeUntilNext;
            int totalMins = Mathf.Max(1, (int)Math.Ceiling(left.TotalMinutes));

            if (totalMins == _lastDailyMinutes && claimed == _lastDailyClaimed && today.DateKey == _lastDailyDateKey)
                return;

            _lastDailyMinutes = totalMins;
            _lastDailyClaimed = claimed;
            _lastDailyDateKey = today.DateKey;

            string timeStr = FormatHoursMinutes(totalMins);
            if (claimed)
            {
                _menuDailyHeaderLabel.text = "Today's race";
                _menuDailyHeaderLabel.color = UiKit.GoodText;
                _menuDailyBodyLabel.text = "Done. Next one in " + timeStr;
                _menuDailyBodyLabel.color = UiKit.Muted;
                if (_menuDailyBadgeRt != null) _menuDailyBadgeRt.gameObject.SetActive(false);
            }
            else
            {
                _menuDailyHeaderLabel.text = "Today's race, " + timeStr + " left";
                _menuDailyHeaderLabel.color = UiKit.DailyBlue;
                _menuDailyBodyLabel.text = today.CardText;
                _menuDailyBodyLabel.color = UiKit.Ink;
                if (_menuDailyBadgeRt != null) _menuDailyBadgeRt.gameObject.SetActive(true);
                if (_menuDailyBadgeLabel != null)
                    _menuDailyBadgeLabel.text = "+" + UiKit.Number(today.RewardPoints);
            }
        }

        static string FormatHoursMinutes(int totalMinutes)
        {
            int hours = totalMinutes / 60;
            int mins = totalMinutes % 60;
            if (hours > 0)
                return hours.ToString(CultureInfo.InvariantCulture) + " h " + mins.ToString(CultureInfo.InvariantCulture) + " m";
            return Mathf.Max(1, mins).ToString(CultureInfo.InvariantCulture) + " m";
        }

        // ================================================================================
        //  SETTINGS OVERLAY (PLATE OVER MENU)
        // ================================================================================

        void BuildSettingsOverlay()
        {
            bool showQuit = ShowQuitButton();
            const float rowStep = 76f;
            float plateH = (showQuit ? 576f : 494f) + rowStep;
#if UNITY_ANDROID && !UNITY_EDITOR
            plateH += rowStep;
#endif
            const float plateW = 740f;

            _settingsRoot = UiKit.Stretch("SettingsOverlay", _root);
            _settingsSlide = _settingsRoot.gameObject.AddComponent<UiSlideGroup>();

            // Oversized dim scrim covers notched areas beyond SafeAreaFitter; tapping outside closes Settings.
            var scrimRt = UiKit.Stretch("Scrim", _settingsRoot, -320f, -320f, -320f, -320f);
            var scrimImg = scrimRt.gameObject.AddComponent<Image>();
            scrimImg.color = new Color(0.08f, 0.10f, 0.14f, 0.56f);
            scrimImg.raycastTarget = true;
            var scrimBtn = scrimRt.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseSettings);

            _settingsPlateRt = UiKit.Box("Plate", _settingsRoot, new Vector2(0.5f, 0.5f), 0f, 0f, plateW, plateH);
            UiKit.Plate(_settingsPlateRt, UiKit.White, 28f, true);
            var body = _settingsPlateRt.Find("Body") as RectTransform;

            // Block click-through on plate background.
            var plateHit = body.GetComponent<Image>();
            if (plateHit != null) plateHit.raycastTarget = true;

            var headerRt = UiKit.Box("Header", body, new Vector2(0f, 1f), 30f, 20f, 340f, 56f);
            UiKit.Label("Text", headerRt, "Settings", 44, UiKit.Ink, TextAnchor.MiddleLeft, false);

            var language = UiKit.Box("Language", body, new Vector2(1f,1f), 110f, 16f, 210f, 64f);
            UiKit.PlateButton(language,"Language",26,UiKit.Yellow,UiKit.Ink,
                ()=>RacerLabel.Choose(!RacerLabel.Enabled));
            var closeRt = UiKit.Box("Close", body, new Vector2(1f, 1f), 20f, 16f, 64f, 64f);
            UiKit.PlateButtonWithRadius(closeRt, "", 28, UiKit.Row, UiKit.Ink, CloseSettings, 18f, true);
            var closeIconRt = UiKit.Box("X", closeRt.Find("Body"), new Vector2(0.5f, 0.5f), 0f, 0f, 28f, 28f);
            var closeIcon = closeIconRt.gameObject.AddComponent<Image>();
            closeIcon.sprite = UiKit.CloseSprite();
            closeIcon.color = UiKit.Ink;
            closeIcon.raycastTarget = false;

            float y = 96f;

            // Row 1: Graphics (Auto, Low, Medium, High, Ultra)
            var gfxLabelRt = UiKit.Box("Label_Graphics", body, new Vector2(0f, 1f), 30f, y, 148f, 64f);
            UiKit.Label("Text", gfxLabelRt, "Graphics", 28, UiKit.Ink, TextAnchor.MiddleLeft, false);

            float[] gfxWidths = { 118f, 80f, 116f, 84f, 88f };
            const float gfxGap = 9f;

            _gfxBtnFills = new Image[GfxNames.Length];
            _gfxBtnLabels = new Text[GfxNames.Length];

            float rightCursor = 26f;
            for (int i = GfxNames.Length - 1; i >= 0; i--)
            {
                var choice = (GraphicsChoice)(i - 1);
                float w = gfxWidths[i];
                var rt = UiKit.Box("Gfx_" + i, body, new Vector2(1f, 1f), rightCursor, y, w, 64f);
                UiKit.PlateButtonWithRadius(rt, GfxNames[i], 20, UiKit.Row, UiKit.Ink, () =>
                {
                    SetGraphicsChoice(choice);
                }, 16f, true);
                var b = rt.Find("Body");
                _gfxBtnFills[i] = b.GetComponent<Image>();
                Text lbl = b.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.resizeTextForBestFit = true;
                    lbl.resizeTextMinSize = 18;
                    lbl.resizeTextMaxSize = 20;
                }
                _gfxBtnLabels[i] = lbl;
                rightCursor += w + gfxGap;
            }
            y += rowStep;

#if UNITY_ANDROID && !UNITY_EDITOR
            AddSettingsRowLabel(body, y, "Frame rate");
            for (int i = 0; i < 2; i++)
            {
                int fps = i == 0 ? 30 : 60;
                var rt = UiKit.Box("FrameRate" + fps, body, new Vector2(1f, 1f), 26f + (1 - i) * 196f, y, 188f, 64f);
                UiKit.PlateButtonWithRadius(rt, i == 0 ? "Steady 30 FPS" : "Up to 60 FPS", 22, UiKit.Row, UiKit.Ink, () =>
                {
                    GameDirector.SetFrameRate(fps);
                    RefreshSettings();
                }, 16f, true);
                var button = rt.Find("Body");
                _rateFills[i] = button.GetComponent<Image>();
                _rateLabels[i] = button.GetComponentInChildren<Text>();
            }
            y += rowStep;
#endif

            // Row 2: Driving (New, Classic)
            AddSettingsRowLabel(body, y, "Driving");
            string[] driveNames = { "New", "Classic" };
            _driveBtnFills = new Image[2];
            _driveBtnLabels = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                bool useNew = i == 0;
                var rt = UiKit.Box("Drive_" + i, body, new Vector2(1f, 1f), 26f + (1 - i) * 192f, y, 184f, 64f);
                UiKit.PlateButtonWithRadius(rt, driveNames[i], 24, UiKit.Row, UiKit.Ink, () =>
                {
                    PhysicsSettings.UseTyreModel = useNew;
                    RefreshSettings();
                }, 16f, true);
                var b = rt.Find("Body");
                _driveBtnFills[i] = b.GetComponent<Image>();
                _driveBtnLabels[i] = b.GetComponentInChildren<Text>();
            }
            y += rowStep;

            // Row 3: Controls
            AddSettingsRowLabel(body, y, "Controls");
            var controlsRt = UiKit.Box("ControlsOpen", body, new Vector2(1f, 1f), 26f, y, 152f, 64f);
            UiKit.PlateButtonWithRadius(controlsRt, "Open", 26, UiKit.Yellow, UiKit.Ink, () =>
            {
                if (_ui != null) _ui.OpenControls(_settingsPlateRt != null ? _settingsPlateRt.gameObject : null);
            }, 16f, true);
            y += rowStep;

            // Row 4: Ghost lap
            AddSettingsRowLabel(body, y, "Ghost lap");
            BuildSettingsToggle(body, "GhostToggle", y, () =>
            {
                GhostLap.Enabled = !GhostLap.Enabled;
                RefreshSettings();
            }, out _ghostToggleFill, out _ghostToggleLabel);
            y += rowStep;

            // Row 5: Fewer effects (sets both FinishReplay.ReducedEffects and Weather.ReducedEffects)
            AddSettingsRowLabel(body, y, "Fewer effects");
            BuildSettingsToggle(body, "EffectsToggle", y, () =>
            {
                bool next = !(FinishReplay.ReducedEffects || Weather.ReducedEffects);
                FinishReplay.ReducedEffects = next;
                Weather.ReducedEffects = next;
                RefreshSettings();
            }, out _effectsToggleFill, out _effectsToggleLabel);
            y += rowStep;

            // Row 6: Sound
            AddSettingsRowLabel(body, y, "Sound");
            BuildSettingsToggle(body, "SoundToggle", y, () =>
            {
                ApplySoundSetting(!_soundEnabled, save: true);
                RefreshSettings();
            }, out _soundToggleFill, out _soundToggleLabel);
            y += rowStep;

            // Row 7: Quit (desktop only)
            if (showQuit)
            {
                var quitRt = UiKit.Box("QuitButton", body, new Vector2(0.5f, 0f), 0f, 22f, 260f, 64f);
                UiKit.PlateButtonWithRadius(quitRt, "Quit", 30, UiKit.Red, UiKit.White, QuitGame, 18f, true);
            }

            _settingsSlide.Add(_settingsPlateRt, new Vector2(0f, -90f));
            _settingsRoot.gameObject.SetActive(false);
        }

        static void AddSettingsRowLabel(Transform parent, float topY, string caption)
        {
            var rt = UiKit.Box("Label_" + caption, parent, new Vector2(0f, 1f), 30f, topY, 220f, 64f);
            UiKit.Label("Text", rt, caption, 28, UiKit.Ink, TextAnchor.MiddleLeft, false);
        }

        static void BuildSettingsToggle(Transform parent, string name, float topY, Action onToggle,
                                        out Image fillImg, out Text label)
        {
            var rt = UiKit.Box(name, parent, new Vector2(1f, 1f), 26f, topY, 152f, 64f);
            UiKit.PlateButtonWithRadius(rt, "On", 26, UiKit.Green, UiKit.White, onToggle, 16f, true);
            var b = rt.Find("Body");
            fillImg = b.GetComponent<Image>();
            label = b.GetComponentInChildren<Text>();
        }

        void OpenSettings()
        {
            if (_settingsRoot == null) return;
            _settingsOpen = true;
            _settingsRoot.gameObject.SetActive(true);
            _settingsRoot.SetAsLastSibling();
            RefreshSettings();
            if (_settingsSlide != null) _settingsSlide.Play();
        }

        void CloseSettings()
        {
            _settingsOpen = false;
            if (_settingsRoot != null) _settingsRoot.gameObject.SetActive(false);
        }

        void CloseSettingsImmediate()
        {
            _settingsOpen = false;
            if (_settingsRoot != null) _settingsRoot.gameObject.SetActive(false);
        }

        void RefreshSettings()
        {
            int selectedIdx = (int)LookSettings.Choice + 1;
            for (int i = 0; i < _gfxBtnFills.Length; i++)
            {
                bool on = i == selectedIdx;
                if (_gfxBtnFills[i] != null) _gfxBtnFills[i].color = on ? UiKit.Yellow : UiKit.Row;
                if (_gfxBtnLabels[i] != null) _gfxBtnLabels[i].color = on ? UiKit.Ink : UiKit.Muted;
            }
            // Below "Auto" stands the level it picked for this device.
            if (_gfxBtnLabels[0] != null)
                _gfxBtnLabels[0].text = LookSettings.IsAutomatic
                    ? "Auto\n<size=16>" + GfxNames[(int)LookSettings.Level + 1] + "</size>"
                    : "Auto";

#if UNITY_ANDROID && !UNITY_EDITOR
            for (int i = 0; i < 2; i++)
            {
                bool selected = Application.targetFrameRate == (i == 0 ? 30 : 60);
                _rateFills[i].color = selected ? UiKit.Yellow : UiKit.Row;
                _rateLabels[i].color = selected ? UiKit.Ink : UiKit.Muted;
            }
#endif
            bool newDriving = PhysicsSettings.UseTyreModel;
            for (int i = 0; i < 2; i++)
            {
                bool on = (i == 0) == newDriving;
                if (_driveBtnFills[i] != null) _driveBtnFills[i].color = on ? UiKit.Yellow : UiKit.Row;
                if (_driveBtnLabels[i] != null) _driveBtnLabels[i].color = on ? UiKit.Ink : UiKit.Muted;
            }

            ApplyToggleVisual(_ghostToggleFill, _ghostToggleLabel, GhostLap.Enabled);
            ApplyToggleVisual(_effectsToggleFill, _effectsToggleLabel, FinishReplay.ReducedEffects || Weather.ReducedEffects);
            ApplyToggleVisual(_soundToggleFill, _soundToggleLabel, _soundEnabled);
        }

        static void ApplyToggleVisual(Image fill, Text label, bool on)
        {
            if (fill != null) fill.color = on ? UiKit.Green : UiKit.Row;
            if (label != null)
            {
                label.text = on ? "On" : "Off";
                label.color = on ? UiKit.White : UiKit.Muted;
            }
        }

        void SetGraphicsChoice(GraphicsChoice choice)
        {
            // Auto again is a real choice too: the device is looked at afresh.
            if (LookSettings.Choice == choice && choice != GraphicsChoice.Automatic) return;
            LookSettings.Choice = choice;
            if (_ui != null && _ui.OnLookTierChanged != null)
                _ui.OnLookTierChanged();
            else if (GameDirector.Instance != null)
                GameDirector.Instance.ApplyLook();

            if (_active == ScreenKind.Menu)
                ShowMenuStage();
            RefreshSettings();
        }

        void ApplySoundSetting(bool on, bool save)
        {
            _soundEnabled = on;
            AudioListener.volume = on ? 1f : 0f;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SfxVolume = on ? DefaultSfxVolume : 0f;
            if (save && !IsAutomatedRun())
            {
                PlayerPrefs.SetInt(PrefSound, on ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        static bool ShowQuitButton()
        {
            return !Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================================================================================
        //  SHARED WIDGET BUILDERS
        // ================================================================================

        void BuildStageDragCatcher(Transform parent)
        {
            var catcher = UiKit.Stretch("StageDragArea", parent, -320f, -320f, -320f, -320f);
            var img = catcher.gameObject.AddComponent<Image>();
            img.color = Color.clear;
            img.raycastTarget = true;
            var drag = catcher.gameObject.AddComponent<UiDragSurface>();
            drag.OnDeltaX = HandleStageDrag;
        }

        static void BuildStripedBackdrop(Transform parent, Color baseColor)
        {
            // Bleed 320 units beyond SafeAreaFitter so notches and rounded edges never expose the track behind.
            var bgRt = UiKit.Stretch("Backdrop", parent, -320f, -320f, -320f, -320f);
            var bgImg = bgRt.gameObject.AddComponent<Image>();
            bgImg.color = baseColor;
            bgImg.raycastTarget = false;

            var stripeRt = UiKit.Stretch("Stripes", bgRt);
            var stripeImg = stripeRt.gameObject.AddComponent<Image>();
            stripeImg.sprite = UiKit.DiagonalStripeSprite();
            stripeImg.type = Image.Type.Tiled;
            stripeImg.color = Color.white;
            stripeImg.raycastTarget = false;
        }

        static void BuildTopBackAndTitle(Transform parent, string titleText, Action onBack,
                                         out RectTransform backRt, out RectTransform titleRt)
        {
            backRt = UiKit.Box("BackButton", parent, new Vector2(0f, 1f), 32f, 24f, 68f, 64f);
            UiKit.PlateButtonWithRadius(backRt, "", 36, UiKit.White, UiKit.Ink, onBack, 18f, true);
            var iconRt = UiKit.Box("Chevron", backRt.Find("Body"), new Vector2(0.5f, 0.5f), 0f, 0f, 30f, 30f);
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = UiKit.ChevronSprite(false);
            iconImg.color = UiKit.Ink;
            iconImg.raycastTarget = false;

            titleRt = UiKit.Box("Title", parent, new Vector2(0f, 1f), 118f, 24f, 320f, 64f);
            UiKit.Title("Text", titleRt, titleText, 52, UiKit.White);
        }

        static RectTransform BuildStarPill(Transform parent, Vector2 anchor, float x, float y, float w, out Text valueLabel)
        {
            var pill = UiKit.Box("StarPill", parent, anchor, x, y, w, 54f);
            UiKit.SolidRect(pill, UiKit.Ink, 27f);
            var starRt = UiKit.Box("Icon", pill, new Vector2(0f, 0.5f), 18f, 0f, 26f, 26f);
            UiKit.Star(starRt, true);
            var txtRt = UiKit.Stretch("Value", pill, 52f, 2f, 16f, 2f);
            valueLabel = UiKit.Label("Text", txtRt, "0 / 84", 26, UiKit.White, TextAnchor.MiddleLeft, false);
            return pill;
        }

        static RectTransform BuildCoinPill(Transform parent, Vector2 anchor, float x, float y, float w, out Text valueLabel)
        {
            var pill = UiKit.Box("CoinPill", parent, anchor, x, y, w, 54f);
            UiKit.SolidRect(pill, UiKit.Ink, 27f);
            var coinRt = UiKit.Box("Icon", pill, new Vector2(0f, 0.5f), 18f, 0f, 26f, 26f);
            UiKit.Coin(coinRt);
            var txtRt = UiKit.Stretch("Value", pill, 52f, 2f, 16f, 2f);
            valueLabel = UiKit.Label("Text", txtRt, "0", 26, UiKit.White, TextAnchor.MiddleLeft, false);
            return pill;
        }

        static RectTransform BuildGearButton(Transform parent, Vector2 anchor, float x, float y, Action onClick)
        {
            var rt = UiKit.Box("SettingsButton", parent, anchor, x, y, 64f, 64f);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var bodyRt = UiKit.Box("Body", rt, new Vector2(0.5f, 0.5f), 0f, 0f, 56f, 56f);
            UiKit.SolidRect(bodyRt, UiKit.Ink, 28f);

            var gearRt = UiKit.Box("Gear", bodyRt, new Vector2(0.5f, 0.5f), 0f, 0f, 30f, 30f);
            var gearImg = gearRt.gameObject.AddComponent<Image>();
            gearImg.sprite = UiKit.GearSprite();
            gearImg.color = UiKit.White;
            gearImg.raycastTarget = false;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click);
                UiKit.Pop(bodyRt, 0.12f);
                if (onClick != null) onClick();
            });
            return rt;
        }

        /// <summary>
        /// Creates a rounded cover-cropped level picture with a flat cartoon scene placeholder
        /// (sky, hill, road in the level's theme colours), a vehicle icon when unlocked, and a
        /// centred lock icon when closed.
        /// </summary>
        static void BuildLevelThumb(RectTransform host, float radius, out RawImage raw,
                                    out Image vehicleIcon, out Image lockIcon, float iconSize = 54f)
        {
            raw = UiKit.Picture(host, null, radius);
            var clipRt = host.Find("Clip") as RectTransform;

            var vehRt = UiKit.Box("VehicleIcon", clipRt, new Vector2(0.5f, 0.5f), 0f, 0f, iconSize, iconSize);
            vehicleIcon = vehRt.gameObject.AddComponent<Image>();
            vehicleIcon.preserveAspect = true;
            vehicleIcon.raycastTarget = false;
            vehRt.gameObject.SetActive(false);

            var lockRt = UiKit.Box("LockIcon", clipRt, new Vector2(0.5f, 0.5f), 0f, 0f, iconSize, iconSize);
            lockIcon = lockRt.gameObject.AddComponent<Image>();
            lockIcon.sprite = UiKit.LockSprite();
            lockIcon.color = UiKit.White;
            lockIcon.preserveAspect = true;
            lockIcon.raycastTarget = false;
            lockRt.gameObject.SetActive(false);
        }

        static void ApplyLevelThumb(int levelIndex, RawImage raw, Image vehicleIcon, Image lockIcon,
                                    bool locked, bool showLockIcon = true)
        {
            Texture realTex = UiKit.LevelPicture(levelIndex);
            bool isPlaceholder = realTex == null;
            Texture tex = isPlaceholder ? (Texture)UiKit.LevelPlaceholderTexture(levelIndex) : realTex;
            Color tint = locked ? new Color(0.36f, 0.38f, 0.44f, 1f) : Color.white;

            UiKit.SetPictureTexture(raw, tex);
            if (raw != null) raw.color = tint;

            bool showVeh = isPlaceholder && !locked
                && Levels.All != null && levelIndex >= 0 && levelIndex < Levels.All.Length;
            if (vehicleIcon != null)
            {
                vehicleIcon.gameObject.SetActive(showVeh);
                if (showVeh)
                {
                    vehicleIcon.sprite = UiKit.VehicleIconSprite(Levels.All[levelIndex].Vehicle);
                    vehicleIcon.color = UiKit.White;
                }
            }

            if (lockIcon != null)
                lockIcon.gameObject.SetActive(locked && showLockIcon);
        }

        static void BuildPortraitThumb(RectTransform host, float radius, out RawImage raw,
                                       out Image fallbackBg, out Text fallbackText)
        {
            raw = UiKit.Picture(host, null, radius);
            var clipRt = host.Find("Clip") as RectTransform;

            var fbRt = UiKit.Stretch("Fallback", clipRt);
            fbRt.SetAsFirstSibling();
            fallbackBg = fbRt.gameObject.AddComponent<Image>();
            fallbackBg.color = UiKit.Row;
            fallbackBg.raycastTarget = false;

            fallbackText = UiKit.Label("Initial", fbRt, "", 32, UiKit.White, TextAnchor.MiddleCenter, false);
        }

        static void ApplyPortraitThumb(string riderId, RawImage raw, Image fallbackBg, Text fallbackText, bool locked)
        {
            Texture tex = UiKit.Portrait(riderId);
            Color tint = locked ? new Color(0.36f, 0.38f, 0.44f, 1f) : Color.white;

            if (tex != null)
            {
                UiKit.SetPictureTexture(raw, tex);
                raw.color = tint;
                if (fallbackBg != null) fallbackBg.gameObject.SetActive(false);
                return;
            }

            UiKit.SetPictureTexture(raw, null);
            if (fallbackBg != null)
            {
                fallbackBg.gameObject.SetActive(true);
                RivalProfile prof = RivalProfiles.For(riderId);
                Color col = locked ? Color.Lerp(prof.Color, UiKit.Ink, 0.65f) : prof.Color;
                fallbackBg.color = col;
                if (fallbackText != null)
                {
                    string name = prof.DisplayName;
                    fallbackText.text = !string.IsNullOrEmpty(name) ? name.Substring(0, 1) : "?";
                    fallbackText.color = UiKit.ContrastTextOn(col);
                }
            }
        }
    }
}
