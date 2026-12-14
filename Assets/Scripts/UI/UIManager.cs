using System;
using System.Collections;
using System.Collections.Generic;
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
        Text _countdownLabel, _toastLabel;
        Text _lapLabel, _positionLabel, _speedLabel, _timeLabel, _powerLabel, _coinLabel, _hintLabel;
        Image _powerSwatch, _powerIcon, _boostFill, _resultsBackdrop;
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

        static readonly Color Ink = new Color(0.12f, 0.10f, 0.20f, 0.92f);
        static readonly Color Accent = new Color(1f, 0.78f, 0.20f);
        static readonly Color Accent2 = new Color(0.30f, 0.72f, 1f);

        public int SelectedCar { get { return _selectedCar; } }

        // ==============================================================================
        public void BuildUI()
        {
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

            ShowMenu();
        }

        void BuildOverlays(Transform root)
        {
            var overlay = UIFactory.Rect("Overlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var countdownHolder = UIFactory.Rect("Countdown", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-400f, -200f), new Vector2(400f, 200f));
            _countdownLabel = UIFactory.ShadowLabel("Text", countdownHolder, "", 220, Accent);
            _countdownLabel.gameObject.SetActive(false);

            var toastHolder = UIFactory.Rect("Toast", overlay, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f),
                new Vector2(-500f, -70f), new Vector2(500f, 70f));
            _toastLabel = UIFactory.ShadowLabel("Text", toastHolder, "", 74, Color.white);
            _toastLabel.gameObject.SetActive(false);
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

            UIFactory.TextButton("Start", _menuPanel, "START RACE", Accent, new Vector2(0f, 80f), new Vector2(520f, 96f),
                () => { if (OnStartRace != null) OnStartRace(); });
            UIFactory.TextButton("Car", _menuPanel, "CHOOSE CAR", Accent2, new Vector2(0f, -28f), new Vector2(520f, 88f),
                ShowCarSelect);
            UIFactory.TextButton("Levels", _menuPanel, "LEVELS", new Color(0.55f, 0.85f, 0.4f), new Vector2(0f, -132f), new Vector2(520f, 88f),
                ShowLevelSelect);
            var handlingButton = UIFactory.TextButton("Handling", _menuPanel, HandlingLabel(),
                new Color(0.68f, 0.50f, 0.92f), new Vector2(0f, -236f), new Vector2(520f, 80f),
                ToggleHandling);
            _handlingButtonLabel = handlingButton.GetComponentInChildren<Text>();
            UIFactory.TextButton("Quit", _menuPanel, "QUIT", new Color(0.85f, 0.35f, 0.35f), new Vector2(0f, -332f), new Vector2(520f, 76f),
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

            var titleHolder = UIFactory.Rect("Title", _trackPanel, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f),
                new Vector2(-600f, -60f), new Vector2(600f, 60f));
            UIFactory.ShadowLabel("Text", titleHolder, "LEVELS", 90, Accent);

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

                var button = UIFactory.TextButton("Level" + i, _trackPanel, "", Accent,
                    new Vector2(x, y), new Vector2(340f, 122f), () => PickLevel(_page * PerPage + slot));

                _levelButtons[i] = button;
                _levelButtonImages[i] = button.GetComponent<Image>();
                _levelButtonLabels[i] = button.GetComponentInChildren<Text>();
                _levelButtonLabels[i].fontSize = 23;
            }

            var selHolder = UIFactory.Rect("Selected", _trackPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-600f, -452f), new Vector2(600f, -386f));
            _trackNameLabel = UIFactory.ShadowLabel("Text", selHolder, "", 38, Color.white);

            // Page controls.
            UIFactory.TextButton("PrevPage", _trackPanel, "<", Accent2, new Vector2(-820f, -416f),
                new Vector2(110f, 80f), () => TurnPage(-1));
            UIFactory.TextButton("NextPage", _trackPanel, ">", Accent2, new Vector2(-680f, -416f),
                new Vector2(110f, 80f), () => TurnPage(1));
            var pageHolder = UIFactory.Rect("PageLabel", _trackPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-620f, -446f), new Vector2(-340f, -386f));
            _pageLabel = UIFactory.ShadowLabel("Text", pageHolder, "", 30, Color.white);

            UIFactory.TextButton("Back", _trackPanel, "BACK", Accent2, new Vector2(640f, -416f), new Vector2(300f, 80f), ShowMenu);
            RefreshLevelButtons();
        }

        const int PerPage = 20;
        int _page;
        Text _pageLabel;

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

            // Top-left: lap + position.
            var lapHolder = UIFactory.Rect("Lap", _hudPanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -110f), new Vector2(560f, -30f));
            _lapLabel = UIFactory.ShadowLabel("Text", lapHolder, "LAP 1/3", 62, Color.white, TextAnchor.MiddleLeft);

            var posHolder = UIFactory.Rect("Pos", _hudPanel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -190f), new Vector2(560f, -110f));
            _positionLabel = UIFactory.ShadowLabel("Text", posHolder, "1st", 74, Accent, TextAnchor.MiddleLeft);

            // Top-right: race clock and coins.
            var timeHolder = UIFactory.Rect("Time", _hudPanel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-520f, -100f), new Vector2(-40f, -30f));
            _timeLabel = UIFactory.ShadowLabel("Text", timeHolder, "00:00.00", 52, Color.white, TextAnchor.MiddleRight);

            var coinHolder = UIFactory.Rect("Coins", _hudPanel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-520f, -170f), new Vector2(-40f, -105f));
            _coinLabel = UIFactory.ShadowLabel("Text", coinHolder, "COINS 0", 42, Palette.Gold, TextAnchor.MiddleRight);

            // Bottom-right: speedometer.
            var speedHolder = UIFactory.Rect("Speed", _hudPanel, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-520f, 40f), new Vector2(-40f, 150f));
            _speedLabel = UIFactory.ShadowLabel("Text", speedHolder, "0 km/h", 66, Color.white, TextAnchor.MiddleRight);

            // Bottom-left: held power-up and the drift/boost meter.
            _powerSwatch = UIFactory.Card("PowerSwatch", _hudPanel, Vector2.zero, new Vector2(150f, 150f),
                new Color(1f, 1f, 1f, 0.18f));
            UIFactory.SetAnchor((RectTransform)_powerSwatch.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(45f, 120f), new Vector2(150f, 150f));

            // The actual glyph for the held power, generated at runtime by PowerUpIcons.
            var iconHolder = UIFactory.Rect("PowerIcon", _powerSwatch.transform, Vector2.zero, Vector2.one,
                new Vector2(16f, 16f), new Vector2(-16f, -16f));
            _powerIcon = iconHolder.gameObject.AddComponent<Image>();
            _powerIcon.raycastTarget = false;
            _powerIcon.preserveAspect = true;
            _powerIcon.enabled = false;
            var iconShadow = iconHolder.gameObject.AddComponent<Shadow>();
            iconShadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            iconShadow.effectDistance = new Vector2(2f, -2f);

            var powerTextHolder = UIFactory.Rect("PowerName", _hudPanel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(210f, 150f), new Vector2(760f, 230f));
            _powerLabel = UIFactory.ShadowLabel("Text", powerTextHolder, "", 46, Color.white, TextAnchor.MiddleLeft);

            Image fill;
            var bar = UIFactory.Bar("BoostBar", _hudPanel, Vector2.zero, new Vector2(340f, 34f),
                new Color(0f, 0f, 0f, 0.45f), Palette.Boost, out fill);
            _boostFill = fill;
            UIFactory.SetAnchor((RectTransform)bar.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(45f, 60f), new Vector2(340f, 34f));

            var hintHolder = UIFactory.Rect("Hint", _hudPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-600f, 24f), new Vector2(600f, 74f));
            _hintLabel = UIFactory.ShadowLabel("Text", hintHolder, "", 32, new Color(1f, 1f, 1f, 0.8f));

            // Restart button, top centre — one tap restarts the race (R still works on desktop).
            var restartRt = UIFactory.Rect("RestartBtn", _hudPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            restartRt.sizeDelta = new Vector2(96f, 96f);
            restartRt.anchoredPosition = new Vector2(0f, -72f);
            var restartImage = restartRt.gameObject.AddComponent<Image>();
            restartImage.color = new Color(1f, 1f, 1f, 0.32f);
            UiSprites.Round(restartImage);
            var restartButton = restartRt.gameObject.AddComponent<Button>();
            restartButton.targetGraphic = restartImage;
            restartButton.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click);
                if (OnRestart != null) OnRestart();
            });
            var restartIconRt = UIFactory.Rect("Icon", restartRt, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f),
                Vector2.zero, Vector2.zero);
            restartIconRt.sizeDelta = new Vector2(52f, 52f);
            var restartIcon = restartIconRt.gameObject.AddComponent<Image>();
            restartIcon.sprite = UiIcons.Restart();
            restartIcon.preserveAspect = true;
            restartIcon.raycastTarget = false;
            var restartCapRt = UIFactory.Rect("Caption", restartRt, new Vector2(0f, 0f), new Vector2(1f, 0.30f),
                Vector2.zero, Vector2.zero);
            var restartCap = UIFactory.ShadowLabel("Text", restartCapRt, "RESTART", 20, Color.white);
            restartCap.raycastTarget = false;

            // On-screen driving controls for touch devices.
            _touch = gameObject.AddComponent<TouchControls>();
            _touch.BuildUI(_hudPanel);

            // Tapping the power card fires the held power — doubles as the touch fire button.
            _powerSwatch.raycastTarget = true;
            var powerTap = _powerSwatch.gameObject.AddComponent<HoldButton>();
            powerTap.OnPressed = () => { if (_touch != null) _touch.QueuePowerPress(); };

            if (TouchControls.ShouldShow) ApplyTouchLayout();
        }

        /// <summary>Shuffles HUD elements clear of the thumb zones when on-screen controls are up.</summary>
        void ApplyTouchLayout()
        {
            UIFactory.SetAnchor((RectTransform)_powerSwatch.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(120f, 0f), new Vector2(150f, 150f));

            var powerText = (RectTransform)_powerLabel.transform.parent;
            powerText.anchorMin = powerText.anchorMax = new Vector2(0f, 0.5f);
            powerText.offsetMin = new Vector2(210f, -40f);
            powerText.offsetMax = new Vector2(760f, 40f);

            var bar = (RectTransform)_boostFill.transform.parent;
            UIFactory.SetAnchor(bar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(120f, -110f), new Vector2(340f, 34f));
        }

        void BuildResults(Transform root)
        {
            _resultsPanel = UIFactory.Rect("Results", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _resultsBackdrop = UIFactory.Panel("Dim", _resultsPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.05f, 0.12f, 0.7f));

            var titleHolder = UIFactory.Rect("Title", _resultsPanel, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f),
                new Vector2(-700f, -80f), new Vector2(700f, 80f));
            _resultsTitle = UIFactory.ShadowLabel("Text", titleHolder, "FINISH!", 110, Accent);

            var pointsHolder = UIFactory.Rect("Points", _resultsPanel, new Vector2(0.5f, 0.73f), new Vector2(0.5f, 0.73f),
                new Vector2(-600f, -38f), new Vector2(600f, 38f));
            _resultsPointsLabel = UIFactory.ShadowLabel("Text", pointsHolder, "", 44, Palette.Gold);

            _resultsList = UIFactory.Rect("List", _resultsPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-520f, -260f), new Vector2(520f, 220f));

            _nextLevelButton = UIFactory.TextButton("NextLevel", _resultsPanel, "NEXT LEVEL", new Color(0.55f, 0.85f, 0.4f),
                new Vector2(-450f, -350f), new Vector2(400f, 92f),
                () => { if (OnNextLevel != null) OnNextLevel(); });
            UIFactory.TextButton("Restart", _resultsPanel, "RACE AGAIN", Accent, new Vector2(0f, -350f), new Vector2(400f, 92f),
                () => { if (OnRestart != null) OnRestart(); });
            UIFactory.TextButton("Menu", _resultsPanel, "MAIN MENU", Accent2, new Vector2(450f, -350f), new Vector2(400f, 92f),
                () => { if (OnBackToMenu != null) OnBackToMenu(); });
        }

        Text _resultsTitle;

        // ==============================================================================
        public void SetPlayer(CarController car, PowerUpUser power, RacerProgress progress)
        {
            _playerCar = car;
            _playerPower = power;
            _playerProgress = progress;
            _playerGun = car != null ? car.GetComponent<TankGun>() : null;

            if (_playerPower != null)
            {
                _playerPower.OnPowerChanged -= HandlePowerChanged;
                _playerPower.OnPowerChanged += HandlePowerChanged;
                HandlePowerChanged(_playerPower.Held);
            }
        }

        void HandlePowerChanged(PowerUpType type)
        {
            if (_powerSwatch != null)
                _powerSwatch.color = type == PowerUpType.None
                    ? new Color(1f, 1f, 1f, 0.18f)
                    : PowerUpUser.DisplayColor(type);

            if (_powerIcon != null)
            {
                Sprite sprite = PowerUpIcons.Get(type);
                _powerIcon.sprite = sprite;
                _powerIcon.enabled = sprite != null;
            }

            if (_powerLabel != null)
            {
                string hint = TouchControls.ShouldShow ? "TAP" : "[SHIFT]";
                string ammo = _playerPower != null && _playerPower.Rounds > 1
                    ? " x" + _playerPower.Rounds
                    : "";
                _powerLabel.text = type == PowerUpType.None ? "" : PowerUpUser.DisplayName(type) + ammo + "   " + hint;
            }
        }

        // ==============================================================================
        public void ShowMenu()
        {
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
            RefreshGarage();
            Toggle(_menuPanel, false);
            Toggle(_carPanel, true);
            Toggle(_trackPanel, false);
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        public void ShowLevelSelect()
        {
            RefreshLevelButtons();
            Toggle(_menuPanel, false);
            Toggle(_carPanel, false);
            Toggle(_trackPanel, true);
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, false);
        }

        public void ShowHud()
        {
            Toggle(_menuPanel, false);
            Toggle(_carPanel, false);
            Toggle(_trackPanel, false);
            Toggle(_hudPanel, true);
            Toggle(_resultsPanel, false);
        }

        public void ShowResults(List<RacerProgress> order, RacerProgress player, bool unlockedNew, bool showNext, int pointsEarned)
        {
            Toggle(_hudPanel, true);
            Toggle(_resultsPanel, true);

            if (_nextLevelButton != null) _nextLevelButton.gameObject.SetActive(showNext);
            if (unlockedNew) Toast("NEW LEVEL UNLOCKED!", Palette.Gold, 2.6f);
            if (_resultsPointsLabel != null)
                _resultsPointsLabel.text = "+" + pointsEarned + " PTS   -   TOTAL " + Wallet.Points;

            for (int i = _resultsList.childCount - 1; i >= 0; i--)
                Destroy(_resultsList.GetChild(i).gameObject);

            bool won = player != null && player.Position == 1;
            _resultsTitle.text = won ? "YOU WIN!" : (player != null ? "P" + player.Position + " - NICE TRY!" : "FINISH!");
            _resultsTitle.color = won ? Accent : new Color(1f, 0.55f, 0.45f);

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
            _countdownLabel.gameObject.SetActive(true);
            _countdownLabel.text = value > 0 ? value.ToString() : "GO!";
            _countdownLabel.color = value > 0 ? Accent : new Color(0.45f, 1f, 0.5f);

            AudioManager.Play(value > 0 ? SfxId.CountdownBeep : SfxId.GoBeep);

            var rt = (RectTransform)_countdownLabel.transform;
            float t = 0f;
            float duration = value > 0 ? 0.85f : 1.1f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = t / duration;
                rt.localScale = Vector3.one * Mathf.Lerp(1.9f, 0.85f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 2.4f)));
                var c = _countdownLabel.color;
                c.a = k > 0.7f ? Mathf.InverseLerp(1f, 0.7f, k) : 1f;
                _countdownLabel.color = c;
                yield return null;
            }
            _countdownLabel.gameObject.SetActive(false);
            rt.localScale = Vector3.one;
        }

        public void Toast(string message, Color color, float duration = 1.6f)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message, color, duration));
        }

        IEnumerator ToastRoutine(string message, Color color, float duration)
        {
            _toastLabel.gameObject.SetActive(true);
            _toastLabel.text = message;
            _toastLabel.color = color;

            var rt = (RectTransform)_toastLabel.transform;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float pop = t < 0.25f ? Mathf.Lerp(1.6f, 1f, t / 0.25f) : 1f;
                rt.localScale = Vector3.one * pop;
                var c = _toastLabel.color;
                c.a = t > duration - 0.4f ? Mathf.InverseLerp(duration, duration - 0.4f, t) : 1f;
                _toastLabel.color = c;
                yield return null;
            }
            _toastLabel.gameObject.SetActive(false);
            rt.localScale = Vector3.one;
        }

        public void SetHint(string text)
        {
            if (_hintLabel != null) _hintLabel.text = text;
        }

        public void SetTankMode(bool tank)
        {
            if (_touch != null) _touch.SetTankMode(tank);
        }

        public void SetFlightMode(bool flying)
        {
            if (_touch != null) _touch.SetFlightMode(flying);
        }

        /// <summary>Battle HUD: repurposes the race labels for health, fighters left and the clock.</summary>
        public void SetBattleHud(float hp, int alive, float timeLeft)
        {
            if (_lapLabel != null) _lapLabel.text = "BATTLE";
            if (_positionLabel != null)
            {
                _positionLabel.text = "HP " + Mathf.CeilToInt(hp);
                _positionLabel.color = hp > 40f ? new Color(0.45f, 1f, 0.5f) : new Color(1f, 0.4f, 0.3f);
            }
            if (_timeLabel != null) _timeLabel.text = RaceManager.FormatTime(Mathf.Max(0f, timeLeft));
            if (_coinLabel != null) _coinLabel.text = "ALIVE " + alive;
        }

        // ==============================================================================
        void Update()
        {
            if (_hudPanel == null || !_hudPanel.gameObject.activeSelf) return;
            var manager = RaceManager.Instance;
            if (manager == null) return;

            if (_playerProgress != null)
            {
                _lapLabel.text = "LAP " + Mathf.Min(_playerProgress.Lap, manager.TotalLaps) + "/" + manager.TotalLaps;
                _positionLabel.text = _playerProgress.Position + manager.PositionSuffix(_playerProgress.Position)
                                      + "  /  " + manager.Racers.Count;
            }

            _timeLabel.text = RaceManager.FormatTime(manager.RaceTime);

            if (_playerCar != null)
            {
                _speedLabel.text = Mathf.RoundToInt(_playerCar.SpeedKmh) + " km/h";
                if (_boostFill != null)
                {
                    // Tanks never drift-charge, so the same bar becomes their reload gauge —
                    // otherwise the player holds the trigger with no idea when the gun is ready.
                    if (_playerGun != null)
                    {
                        _boostFill.fillAmount = _playerGun.ReloadFraction;
                        _boostFill.color = _playerGun.Ready
                            ? new Color(1f, 0.82f, 0.25f)
                            : new Color(0.85f, 0.35f, 0.30f);
                    }
                    else
                    {
                        float value = _playerCar.BoostTimer > 0f ? 1f : _playerCar.DriftCharge;
                        _boostFill.fillAmount = Mathf.Lerp(_boostFill.fillAmount, value, 10f * Time.deltaTime);
                        _boostFill.color = _playerCar.BoostTimer > 0f ? new Color(1f, 0.75f, 0.2f) : Palette.Boost;
                    }
                }
            }

            if (_playerPower != null && _coinLabel != null)
                _coinLabel.text = "COINS " + _playerPower.Coins;
        }
    }
}
