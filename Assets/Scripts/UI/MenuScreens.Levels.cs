using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        const int MaxLevelSlots = 16;

        // ---- Levels screen state & widgets ---------------------------------------------
        RectTransform _levelsRoot;
        UiSlideGroup _levelsSlide;
        RectTransform _levelsBackRt;
        RectTransform _levelsTitleRt;
        RectTransform _levelsStarsPillRt;
        Text _levelsStarsLabel;
        RectTransform _levelsRemoteBadgeRt;

        RectTransform _levelsGridRt;
        RectTransform[] _levelCardRts;
        Image[] _levelCardSelYellow;
        Image[] _levelCardSelInk;
        RectTransform[] _levelCardThumbRts;
        RawImage[] _levelCardThumbRaws;
        Image[] _levelCardThumbVehIcons;
        Image[] _levelCardThumbLockIcons;
        Text[] _levelCardNumLabels;
        RectTransform[] _levelCardWeatherRts;
        Text[] _levelCardWeatherLabels;
        Text[] _levelCardNameLabels;
        Text[] _levelCardInfoLabels;
        Image[,] _levelCardStars;
        RectTransform[] _levelCardRaceBtnRts;

        RectTransform _levelsGoalBarRt;
        Image[] _levelsGoalStars;
        Text[] _levelsGoalTexts;
        Text _levelsGoalBattleText;

        RectTransform _levelsPagerRt;
        RectTransform _levelsPrevBtnRt;
        RectTransform _levelsNextBtnRt;
        Text _levelsPageLabel;

        int _levelCols = 4;
        int _levelRows = 2;
        int _levelsPerPage = 8;
        int _levelPage;
        int _selectedLevel;
        bool _levelCompactCard;

        // ================================================================================
        //  BUILD
        // ================================================================================

        void BuildLevelsScreen()
        {
            _levelsRoot = UiKit.Stretch("LevelsScreen", _root);
            _levelsSlide = _levelsRoot.gameObject.AddComponent<UiSlideGroup>();

            BuildStripedBackdrop(_levelsRoot, UiKit.Sky);
            BuildTopBackAndTitle(_levelsRoot, "Levels", ShowMenu, out _levelsBackRt, out _levelsTitleRt);
            _levelsStarsPillRt = BuildStarPill(_levelsRoot, new Vector2(1f, 1f), 32f, 28f, 170f, out _levelsStarsLabel);

            // Notice shown only when the remote review switch unlocks all levels.
            _levelsRemoteBadgeRt = UiKit.Box("RemoteUnlockBadge", _levelsRoot, new Vector2(0.5f, 1f), 0f, 30f, 224f, 48f);
            UiKit.Plate(_levelsRemoteBadgeRt, UiKit.Green, 24f, false);
            var remoteTxtRt = UiKit.Stretch("TextHost", _levelsRemoteBadgeRt.Find("Body"), 14f, 2f, 14f, 2f);
            UiKit.Label("Text", remoteTxtRt, "All levels open", 22, UiKit.White, TextAnchor.MiddleCenter, false);
            _levelsRemoteBadgeRt.gameObject.SetActive(false);

            BuildLevelsGrid();
            BuildLevelsBottomBar();

            _levelsSlide.Clear();
            _levelsSlide.Add(_levelsBackRt, new Vector2(-100f, 0f));
            _levelsSlide.Add(_levelsTitleRt, new Vector2(-100f, 0f));
            _levelsSlide.Add(_levelsStarsPillRt, new Vector2(0f, 90f));
            _levelsSlide.Add(_levelsGridRt, new Vector2(0f, -60f));
            _levelsSlide.Add(_levelsGoalBarRt, new Vector2(-100f, 0f));
            _levelsSlide.Add(_levelsPagerRt, new Vector2(100f, 0f));
        }

        void BuildLevelsGrid()
        {
            _levelsGridRt = UiKit.Box("Grid", _levelsRoot, new Vector2(0.5f, 1f), 0f, 108f, 1480f, 488f);

            // Swipe catcher behind the cards (drags started on cards also bubble up here).
            var swipeImg = _levelsGridRt.gameObject.AddComponent<Image>();
            swipeImg.color = Color.clear;
            swipeImg.raycastTarget = true;
            var drag = _levelsGridRt.gameObject.AddComponent<UiDragSurface>();
            drag.OnSwipeX = dx =>
            {
                if (dx < 0f) TurnLevelsPage(1);
                else if (dx > 0f) TurnLevelsPage(-1);
            };

            _levelCardRts = new RectTransform[MaxLevelSlots];
            _levelCardSelYellow = new Image[MaxLevelSlots];
            _levelCardSelInk = new Image[MaxLevelSlots];
            _levelCardThumbRts = new RectTransform[MaxLevelSlots];
            _levelCardThumbRaws = new RawImage[MaxLevelSlots];
            _levelCardThumbVehIcons = new Image[MaxLevelSlots];
            _levelCardThumbLockIcons = new Image[MaxLevelSlots];
            _levelCardNumLabels = new Text[MaxLevelSlots];
            _levelCardWeatherRts = new RectTransform[MaxLevelSlots];
            _levelCardWeatherLabels = new Text[MaxLevelSlots];
            _levelCardNameLabels = new Text[MaxLevelSlots];
            _levelCardInfoLabels = new Text[MaxLevelSlots];
            _levelCardStars = new Image[MaxLevelSlots, 3];
            _levelCardRaceBtnRts = new RectTransform[MaxLevelSlots];

            for (int i = 0; i < MaxLevelSlots; i++)
            {
                int slot = i;
                var cardRt = UiKit.Box("LevelSlot_" + i, _levelsGridRt, new Vector2(0f, 1f), 0f, 0f, 352f, 232f);

                var hit = cardRt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;

                UiKit.Plate(cardRt, UiKit.White, 20f, true);
                var body = cardRt.Find("Body") as RectTransform;

                // Yellow outer selection frame matching ui_levels.jpg.
                Image selYellow = UiKit.AddOutlineOverlay(cardRt, 24f, 7f, UiKit.Yellow, 4f, "SelYellow");
                Image selInk = UiKit.AddOutlineOverlay(cardRt, 27f, 4f, UiKit.Ink, 8f, "SelInk");
                selYellow.gameObject.SetActive(false);
                selInk.gameObject.SetActive(false);

                // Top level picture (~62% of card height, inset by 4px for the outer ink outline).
                var thumbRt = UiKit.Box("Thumb", body, new Vector2(0f, 1f), 4f, 4f, 344f, 148f);
                RawImage raw;
                Image vehIcon;
                Image lockIcon;
                BuildLevelThumb(thumbRt, 16f, out raw, out vehIcon, out lockIcon, 52f);
                // Hide inner thumb outline so only the outer card outline frames the top & sides cleanly.
                Transform thumbOutline = thumbRt.Find("Outline");
                if (thumbOutline != null) thumbOutline.gameObject.SetActive(false);

                // Thin ink divider line below the picture.
                var divRt = UiKit.Box("Divider", body, new Vector2(0f, 1f), 4f, 150f, 344f, 4f);
                var divImg = divRt.gameObject.AddComponent<Image>();
                divImg.color = UiKit.Ink;
                divImg.raycastTarget = false;

                // Level number badge (top-left of picture).
                var numRt = UiKit.Box("NumBadge", body, new Vector2(0f, 1f), 12f, 12f, 46f, 40f);
                UiKit.SolidRect(numRt, UiKit.Ink, 13f);
                var numLbl = UiKit.Label("Text", numRt, "1", 24, UiKit.White, TextAnchor.MiddleCenter, false);

                // Weather word pill (top-right of picture, active only when the level has weather).
                var weatherRt = UiKit.Box("WeatherPill", body, new Vector2(1f, 1f), 12f, 12f, 92f, 36f);
                UiKit.SolidRect(weatherRt, UiKit.Ink, 13f);
                var weatherLbl = UiKit.Label("Text", weatherRt, "Rain", 19, UiKit.White, TextAnchor.MiddleCenter, false);
                weatherRt.gameObject.SetActive(false);

                // Level name.
                var nameRt = UiKit.Box("Name", body, new Vector2(0f, 1f), 16f, 158f, 320f, 28f);
                var nameLbl = UiKit.Label("Text", nameRt, "Sunny Meadow", 23, UiKit.Ink, TextAnchor.MiddleLeft, false);
                nameLbl.resizeTextForBestFit = true;
                nameLbl.resizeTextMinSize = 18;
                nameLbl.resizeTextMaxSize = 23;

                // Info line (vehicle + laps, or "Finish top 2 to open" once on locked cards).
                var infoRt = UiKit.Box("Info", body, new Vector2(0f, 1f), 16f, 186f, 206f, 24f);
                var infoLbl = UiKit.Label("Text", infoRt, "Car, 2 laps", 18, UiKit.DescText, TextAnchor.MiddleLeft, true);

                // Three stars tightly tucked along the bottom-left of unlocked cards.
                for (int s = 0; s < 3; s++)
                {
                    var starRt = UiKit.Box("Star_" + s, body, new Vector2(0f, 0f), 16f + s * 26f, 10f, 22f, 22f);
                    _levelCardStars[i, s] = UiKit.Star(starRt, false);
                }

                // Keep the card's outer ink outline above the clipped picture corners.
                Transform cardOutline = body.Find("Outline");
                if (cardOutline != null) cardOutline.SetAsLastSibling();

                // Tap on card selects the level.
                var cardBtn = cardRt.gameObject.AddComponent<Button>();
                cardBtn.targetGraphic = hit;
                cardBtn.transition = Selectable.Transition.None;
                cardBtn.onClick.AddListener(() =>
                {
                    AudioManager.Play(SfxId.Click);
                    OnLevelCardTapped(slot);
                });

                // Yellow Race button on bottom-right (shown only on the selected unlocked card, >= 64 tall!).
                var raceBtnRt = UiKit.Box("RaceButton", cardRt, new Vector2(1f, 0f), 12f, 10f, 106f, 64f);
                UiKit.PlateButtonWithRadius(raceBtnRt, "Race", 26, UiKit.Yellow, UiKit.Ink, () =>
                {
                    LaunchSingleRace(_selectedLevel);
                }, 16f, true);
                raceBtnRt.gameObject.SetActive(false);

                _levelCardRts[i] = cardRt;
                _levelCardSelYellow[i] = selYellow;
                _levelCardSelInk[i] = selInk;
                _levelCardThumbRts[i] = thumbRt;
                _levelCardThumbRaws[i] = raw;
                _levelCardThumbVehIcons[i] = vehIcon;
                _levelCardThumbLockIcons[i] = lockIcon;
                _levelCardNumLabels[i] = numLbl;
                _levelCardWeatherRts[i] = weatherRt;
                _levelCardWeatherLabels[i] = weatherLbl;
                _levelCardNameLabels[i] = nameLbl;
                _levelCardInfoLabels[i] = infoLbl;
                _levelCardRaceBtnRts[i] = raceBtnRt;
            }
        }

        void BuildLevelsBottomBar()
        {
            // Bottom-left selected level three goals strip (win, target time, stunts).
            _levelsGoalBarRt = UiKit.Box("GoalBar", _levelsRoot, new Vector2(0f, 0f), 40f, 20f, 700f, 66f);
            UiKit.Plate(_levelsGoalBarRt, UiKit.White, 18f, true);
            var goalBody = _levelsGoalBarRt.Find("Body") as RectTransform;

            _levelsGoalStars = new Image[3];
            _levelsGoalTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var slotRt = UiKit.Box("Goal_" + i, goalBody, new Vector2(0f, 0.5f), 18f + i * 224f, 0f, 214f, 44f);
                var stRt = UiKit.Box("Star", slotRt, new Vector2(0f, 0.5f), 0f, 0f, 26f, 26f);
                _levelsGoalStars[i] = UiKit.Star(stRt, false);
                var txRt = UiKit.Stretch("TextHost", slotRt, 34f, 0f, 0f, 0f);
                var lbl = UiKit.Label("Text", txRt, "", 22, UiKit.Ink, TextAnchor.MiddleLeft, false);
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 18;
                lbl.resizeTextMaxSize = 22;
                _levelsGoalTexts[i] = lbl;
            }

            var battleHost = UiKit.Stretch("BattleGoal", goalBody, 22f, 4f, 22f, 4f);
            _levelsGoalBattleText = UiKit.Label("Text", battleHost, "Win the battle", 24, UiKit.Ink, TextAnchor.MiddleLeft, false);
            _levelsGoalBattleText.gameObject.SetActive(false);

            // Bottom-right page arrows + "1 of 4" counter.
            _levelsPagerRt = UiKit.Box("Pager", _levelsRoot, new Vector2(1f, 0f), 40f, 20f, 296f, 66f);

            _levelsPrevBtnRt = UiKit.Box("PrevPage", _levelsPagerRt, new Vector2(0f, 0.5f), 0f, 0f, 72f, 64f);
            UiKit.PlateButtonWithRadius(_levelsPrevBtnRt, "", 36, UiKit.White, UiKit.Ink, () => TurnLevelsPage(-1), 18f, true);
            var prevIconRt = UiKit.Box("Icon", _levelsPrevBtnRt.Find("Body"), new Vector2(0.5f, 0.5f), 0f, 0f, 28f, 28f);
            var prevIcon = prevIconRt.gameObject.AddComponent<Image>();
            prevIcon.sprite = UiKit.ChevronSprite(false);
            prevIcon.color = UiKit.Ink;
            prevIcon.raycastTarget = false;

            var pageLblRt = UiKit.Box("PageLabel", _levelsPagerRt, new Vector2(0.5f, 0.5f), 0f, 0f, 136f, 48f);
            _levelsPageLabel = UiKit.Title("Text", pageLblRt, "1 of 4", 28, UiKit.White);
            _levelsPageLabel.alignment = TextAnchor.MiddleCenter;

            _levelsNextBtnRt = UiKit.Box("NextPage", _levelsPagerRt, new Vector2(1f, 0.5f), 0f, 0f, 72f, 64f);
            UiKit.PlateButtonWithRadius(_levelsNextBtnRt, "", 36, UiKit.White, UiKit.Ink, () => TurnLevelsPage(1), 18f, true);
            var nextIconRt = UiKit.Box("Icon", _levelsNextBtnRt.Find("Body"), new Vector2(0.5f, 0.5f), 0f, 0f, 28f, 28f);
            var nextIcon = nextIconRt.gameObject.AddComponent<Image>();
            nextIcon.sprite = UiKit.ChevronSprite(true);
            nextIcon.color = UiKit.Ink;
            nextIcon.raycastTarget = false;
        }

        // ================================================================================
        //  OPEN, LAYOUT & REFRESH
        // ================================================================================

        static void ComputeLevelGridShape(float width, float height,
                                          out int cols, out int rows,
                                          out float margin, out float gapX, out float gapY,
                                          out float gridTop, out float bottomReserve,
                                          out float cardW, out float cardH)
        {
            cols = width >= 1420f ? 4 : 3;
            bool wide = cols == 4;
            margin = wide ? 44f : 32f;
            gapX = wide ? 22f : 20f;
            gridTop = 100f;
            bottomReserve = 100f;

            float availH = Mathf.Max(420f, height - gridTop - bottomReserve);
            const float minCardH = 188f;
            const float maxCardH = 246f;

            // Fit as many rows as cleanly hold readable cards (3x3 on 4:3 and 16:10; 4x2 on 20:9 phones).
            const float probeGapY = 14f;
            rows = Mathf.FloorToInt((availH + probeGapY) / (minCardH + probeGapY));
            rows = Mathf.Clamp(rows, 2, MaxLevelSlots / cols);

            if (rows >= 3 && availH < 660f)
            {
                gridTop = 96f;
                bottomReserve = 96f;
                availH = Mathf.Max(420f, height - gridTop - bottomReserve);
                gapY = 14f;
            }
            else
            {
                gapY = 20f;
            }

            cardH = Mathf.Clamp(Mathf.Floor((availH - (rows - 1) * gapY) / rows), minCardH, maxCardH);

            float gridW = width - margin * 2f;
            float maxColW = Mathf.Floor((gridW - (cols - 1) * gapX) / cols);
            // Keep card proportions consistent so 3 rows on 16:10 do not stretch overly wide.
            cardW = Mathf.Min(maxColW, Mathf.Floor(cardH * 1.72f));
        }

        void OpenLevels()
        {
            float w = _root != null && _root.rect.width > 100f ? _root.rect.width : 1280f;
            float h = _root != null && _root.rect.height > 100f ? _root.rect.height : 720f;
            int cols, rows;
            float margin, gapX, gapY, gridTop, bottomReserve, cardW, cardH;
            ComputeLevelGridShape(w, h, out cols, out rows, out margin, out gapX, out gapY,
                out gridTop, out bottomReserve, out cardW, out cardH);
            _levelCols = cols;
            _levelRows = rows;
            _levelsPerPage = cols * rows;
            _selectedLevel = ResolveNextRaceLevel();
            _levelPage = _selectedLevel / _levelsPerPage;
        }

        int LevelsPageCount
        {
            get
            {
                int total = Levels.All != null ? Levels.All.Length : 1;
                return Mathf.Max(1, Mathf.CeilToInt(total / (float)Mathf.Max(1, _levelsPerPage)));
            }
        }

        void LayoutLevels(float width, float height)
        {
            int newCols, newRows;
            float margin, gapX, gapY, gridTop, bottomReserve, cardW, cardH;
            ComputeLevelGridShape(width, height, out newCols, out newRows, out margin, out gapX, out gapY,
                out gridTop, out bottomReserve, out cardW, out cardH);

            bool shapeChanged = newCols != _levelCols || newRows != _levelRows;
            _levelCols = newCols;
            _levelRows = newRows;
            _levelsPerPage = _levelCols * _levelRows;
            if (shapeChanged)
                _levelPage = _selectedLevel / _levelsPerPage;

            _levelCompactCard = cardH < 215f;

            _levelsSlide.SnapToRest();

            _levelsBackRt.anchoredPosition = new Vector2(margin, -24f);
            _levelsTitleRt.anchoredPosition = new Vector2(margin + 86f, -24f);
            _levelsStarsPillRt.anchoredPosition = new Vector2(-margin, -28f);

            float availH = Mathf.Max(420f, height - gridTop - bottomReserve);
            float actualGridW = _levelCols * cardW + (_levelCols - 1) * gapX;
            float actualGridH = _levelRows * cardH + (_levelRows - 1) * gapY;
            float extraY = Mathf.Floor(Mathf.Max(0f, (availH - actualGridH) * 0.5f));

            _levelsGridRt.sizeDelta = new Vector2(actualGridW, actualGridH);
            _levelsGridRt.anchoredPosition = new Vector2(0f, -(gridTop + extraY));

            // Picture fills ~62% of card height (preserving room for Name + Info + Stars + 64px Race button).
            float thumbH = Mathf.Floor(Mathf.Min(cardH * 0.615f, cardH - 78f));
            float starSize = _levelCompactCard ? 20f : 22f;
            float starStep = _levelCompactCard ? 24f : 26f;
            float starBottom = _levelCompactCard ? 6f : 10f;
            float raceBtnW = _levelCompactCard ? 102f : 106f;
            float raceBtnBottom = _levelCompactCard ? 5f : 10f;

            for (int i = 0; i < MaxLevelSlots; i++)
            {
                var cardRt = _levelCardRts[i];
                if (i >= _levelsPerPage)
                {
                    cardRt.gameObject.SetActive(false);
                    continue;
                }

                int col = i % _levelCols;
                int row = i / _levelCols;
                cardRt.sizeDelta = new Vector2(cardW, cardH);
                cardRt.anchoredPosition = new Vector2(col * (cardW + gapX), -row * (cardH + gapY));

                var body = cardRt.Find("Body");
                _levelCardThumbRts[i].sizeDelta = new Vector2(cardW - 8f, thumbH);
                var divRt = body.Find("Divider") as RectTransform;
                if (divRt != null)
                {
                    divRt.sizeDelta = new Vector2(cardW - 8f, 4f);
                    divRt.anchoredPosition = new Vector2(4f, -(thumbH + 3f));
                }

                for (int s = 0; s < 3; s++)
                {
                    var stRt = body.Find("Star_" + s) as RectTransform;
                    if (stRt != null)
                    {
                        stRt.sizeDelta = new Vector2(starSize, starSize);
                        stRt.anchoredPosition = new Vector2(16f + s * starStep, starBottom);
                    }
                }

                if (_levelCardRaceBtnRts[i] != null)
                {
                    _levelCardRaceBtnRts[i].sizeDelta = new Vector2(raceBtnW, 64f);
                    _levelCardRaceBtnRts[i].anchoredPosition = new Vector2(-12f, raceBtnBottom);
                }

                var nameRt = body.Find("Name") as RectTransform;
                if (nameRt != null)
                {
                    nameRt.sizeDelta = new Vector2(cardW - 32f, _levelCompactCard ? 24f : 28f);
                    nameRt.anchoredPosition = new Vector2(16f, -(thumbH + (_levelCompactCard ? 6f : 9f)));
                }

                var infoRt = body.Find("Info") as RectTransform;
                if (infoRt != null)
                {
                    infoRt.sizeDelta = new Vector2(cardW - 32f, _levelCompactCard ? 20f : 24f);
                    infoRt.anchoredPosition = new Vector2(16f, -(thumbH + (_levelCompactCard ? 29f : 37f)));
                }
            }

            // Bottom bar: selected level goals on the left, pager on the right.
            float pagerW = 296f;
            float goalW = Mathf.Clamp(width - margin * 2f - pagerW - 24f, 560f, 760f);
            _levelsGoalBarRt.sizeDelta = new Vector2(goalW, 66f);
            _levelsGoalBarRt.anchoredPosition = new Vector2(margin, 20f);

            var goalBody = _levelsGoalBarRt.Find("Body");
            float slotSpan = (goalW - 36f) / 3f;
            for (int g = 0; g < 3; g++)
            {
                var slotRt = goalBody.Find("Goal_" + g) as RectTransform;
                if (slotRt != null)
                {
                    slotRt.sizeDelta = new Vector2(slotSpan - 10f, 44f);
                    slotRt.anchoredPosition = new Vector2(18f + g * slotSpan, 0f);
                }
            }

            _levelsPagerRt.sizeDelta = new Vector2(pagerW, 66f);
            _levelsPagerRt.anchoredPosition = new Vector2(-margin, 20f);

            _levelsSlide.UpdateRestPositions();

            if (_active == ScreenKind.Levels && _levelsRoot != null && _levelsRoot.gameObject.activeInHierarchy)
                RefreshLevels();
        }

        void TurnLevelsPage(int delta)
        {
            int count = LevelsPageCount;
            if (count <= 1) return;
            _levelPage = (_levelPage + delta + count) % count;
            RefreshLevels();
            if (_levelsSlide != null) _levelsSlide.Play();
        }

        void OnLevelCardTapped(int slot)
        {
            int levelIndex = _levelPage * _levelsPerPage + slot;
            if (Levels.All == null || levelIndex < 0 || levelIndex >= Levels.All.Length) return;

            if (!Levels.IsUnlocked(levelIndex))
            {
                UiKit.Shake(_levelCardRts[slot], 7f);
                return;
            }

            _selectedLevel = levelIndex;
            RefreshLevels();
            UiKit.Pop(_levelCardRts[slot], 0.05f);
        }

        void RefreshLevels()
        {
            if (_levelCardRts == null || Levels.All == null) return;

            int totalLevels = Levels.All.Length;
            int pageCount = LevelsPageCount;
            _levelPage = Mathf.Clamp(_levelPage, 0, pageCount - 1);

            if (_levelsStarsLabel != null)
                _levelsStarsLabel.text = UiKit.Number(Stars.Total) + " / " + UiKit.Number(Stars.MaxTotal);

            if (_levelsRemoteBadgeRt != null)
                _levelsRemoteBadgeRt.gameObject.SetActive(RemoteFlags.UnlockAllLevels);

            if (_levelsPageLabel != null)
                _levelsPageLabel.text = UiKit.Number(_levelPage + 1) + " of " + UiKit.Number(pageCount);

            for (int slot = 0; slot < MaxLevelSlots; slot++)
            {
                if (slot >= _levelsPerPage)
                {
                    _levelCardRts[slot].gameObject.SetActive(false);
                    continue;
                }

                int idx = _levelPage * _levelsPerPage + slot;
                if (idx >= totalLevels)
                {
                    _levelCardRts[slot].gameObject.SetActive(false);
                    continue;
                }

                _levelCardRts[slot].gameObject.SetActive(true);
                LevelDef level = Levels.All[idx];
                bool unlocked = Levels.IsUnlocked(idx);
                bool selected = unlocked && idx == _selectedLevel;

                ApplyLevelThumb(idx, _levelCardThumbRaws[slot], _levelCardThumbVehIcons[slot],
                    _levelCardThumbLockIcons[slot], !unlocked, showLockIcon: true);

                _levelCardNumLabels[slot].text = UiKit.Number(idx + 1);
                _levelCardNameLabels[slot].text = level.Name;
                _levelCardNameLabels[slot].color = unlocked ? UiKit.Ink : UiKit.Muted;

                WeatherKind wKind = Weather.PlannedKindFor(idx);
                string wWord = UiKit.WeatherWord(wKind);
                bool hasWeather = !string.IsNullOrEmpty(wWord);
                _levelCardWeatherRts[slot].gameObject.SetActive(hasWeather);
                if (hasWeather)
                {
                    _levelCardWeatherLabels[slot].text = wWord;
                    float ww = Mathf.Clamp(wWord.Length * 13f + 26f, 74f, 108f);
                    _levelCardWeatherRts[slot].sizeDelta = new Vector2(ww, 34f);
                }

                float cardW = _levelCardRts[slot].sizeDelta.x;
                float thumbH = _levelCardThumbRts[slot].sizeDelta.y;
                var nameRt = _levelCardNameLabels[slot].transform.parent as RectTransform;
                var infoRt = _levelCardInfoLabels[slot].transform.parent as RectTransform;

                if (unlocked)
                {
                    string vName = UiKit.VehicleName(level.Vehicle);
                    if (level.Battle)
                        _levelCardInfoLabels[slot].text = vName + ", Battle";
                    else
                        _levelCardInfoLabels[slot].text = vName + ", " + UiKit.Number(level.Laps)
                            + (level.Laps == 1 ? " lap" : " laps");
                    _levelCardInfoLabels[slot].color = UiKit.DescText;

                    int mask = Stars.Get(idx);
                    for (int s = 0; s < 3; s++)
                    {
                        Image star = _levelCardStars[slot, s];
                        star.gameObject.SetActive(!level.Battle);
                        star.color = (mask & (1 << s)) != 0 ? UiKit.Yellow : UiKit.StarOff;
                    }

                    float colW = selected ? (cardW - (_levelCompactCard ? 128f : 134f)) : (cardW - 32f);
                    if (nameRt != null)
                    {
                        nameRt.sizeDelta = new Vector2(colW, _levelCompactCard ? 24f : 28f);
                        nameRt.anchoredPosition = new Vector2(16f, -(thumbH + (_levelCompactCard ? 6f : 9f)));
                    }
                    if (infoRt != null)
                    {
                        infoRt.sizeDelta = new Vector2(colW, _levelCompactCard ? 20f : 24f);
                        infoRt.anchoredPosition = new Vector2(16f, -(thumbH + (_levelCompactCard ? 29f : 37f)));
                    }
                }
                else
                {
                    _levelCardInfoLabels[slot].text = "Finish top 2 to open";
                    _levelCardInfoLabels[slot].color = UiKit.Muted;
                    for (int s = 0; s < 3; s++)
                        _levelCardStars[slot, s].gameObject.SetActive(false);

                    // Centre Name + "Finish top 2 to open" vertically in the strip below the picture.
                    if (nameRt != null)
                    {
                        nameRt.sizeDelta = new Vector2(cardW - 32f, _levelCompactCard ? 26f : 30f);
                        nameRt.anchoredPosition = new Vector2(16f, -(thumbH + (_levelCompactCard ? 11f : 18f)));
                    }
                    if (infoRt != null)
                    {
                        infoRt.sizeDelta = new Vector2(cardW - 32f, _levelCompactCard ? 24f : 26f);
                        infoRt.anchoredPosition = new Vector2(16f, -(thumbH + (_levelCompactCard ? 39f : 50f)));
                    }
                }

                _levelCardSelYellow[slot].gameObject.SetActive(selected);
                _levelCardSelInk[slot].gameObject.SetActive(selected);
                _levelCardRaceBtnRts[slot].gameObject.SetActive(selected);
            }

            RefreshSelectedLevelGoals();
        }

        void RefreshSelectedLevelGoals()
        {
            if (Levels.All == null || _selectedLevel < 0 || _selectedLevel >= Levels.All.Length) return;

            LevelDef level = Levels.All[_selectedLevel];
            bool isBattle = level.Battle;

            if (_levelsGoalBattleText != null)
                _levelsGoalBattleText.gameObject.SetActive(isBattle);

            for (int i = 0; i < 3; i++)
            {
                if (_levelsGoalStars[i] != null)
                    _levelsGoalStars[i].transform.parent.gameObject.SetActive(!isBattle);
            }

            if (isBattle) return;

            LevelGoal goal = LevelGoals.For(_selectedLevel);
            int mask = Stars.Get(_selectedLevel);

            bool hasWin = (mask & Stars.WinBit) != 0;
            bool hasTime = (mask & Stars.TimeBit) != 0;
            bool hasStunt = (mask & Stars.StuntBit) != 0;

            SetGoalSlot(0, hasWin, "Win the race");
            SetGoalSlot(1, hasTime, "Beat " + FormatTargetMinutesSeconds(goal.TargetTime));
            SetGoalSlot(2, hasStunt, "Stunts " + UiKit.Number(goal.TargetStunts));
        }

        void SetGoalSlot(int index, bool earned, string text)
        {
            if (_levelsGoalStars[index] != null)
                _levelsGoalStars[index].color = earned ? UiKit.Yellow : UiKit.StarOff;
            if (_levelsGoalTexts[index] != null)
            {
                _levelsGoalTexts[index].text = text;
                _levelsGoalTexts[index].color = earned ? UiKit.GoodText : UiKit.Ink;
            }
        }

        static string FormatTargetMinutesSeconds(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return mins.ToString(CultureInfo.InvariantCulture) + ":"
                + (secs < 10 ? "0" : "") + secs.ToString(CultureInfo.InvariantCulture);
        }
    }
}
