using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        const int CupStandingRows = 5;

        // ---- Cups screen state & widgets -----------------------------------------------
        RectTransform _cupsRoot;
        UiSlideGroup _cupsSlide;
        RectTransform _cupsBackRt;
        RectTransform _cupsTitleRt;
        RectTransform _cupsStarsPillRt;
        Text _cupsStarsLabel;

        RectTransform _cupsListRt;
        RectTransform[] _cupListItemRts;
        Image[] _cupListItemFills;
        Text[] _cupListNameLabels;
        Text[] _cupListRightLabels;
        Image[] _cupListStarIcons;

        RectTransform _cupDetailRt;
        Text _cupDetailTitleLabel;
        Text _cupDetailBestLabel;

        RectTransform _cupRacesRowRt;
        RectTransform[] _cupRaceCardRts;
        RectTransform[] _cupRacePicRts;
        RawImage[] _cupRaceRaws;
        Image[] _cupRaceVehIcons;
        Image[] _cupRaceLockIcons;
        Image[] _cupRaceSelYellow;
        Image[] _cupRaceSelInk;
        RectTransform[] _cupRacePlaceBadges;
        Text[] _cupRacePlaceLabels;
        Text[] _cupRaceNameLabels;

        RectTransform _cupStandingsRt;
        RectTransform[] _cupRowRts;
        Image[] _cupRowBgs;
        Text[] _cupRowRankLabels;
        RawImage[] _cupRowPortraitRaws;
        Image[] _cupRowPortraitFbBgs;
        Text[] _cupRowPortraitFbTexts;
        Text[] _cupRowNameLabels;
        Text[] _cupRowPointsLabels;

        RectTransform _cupActionAreaRt;
        readonly Text[] _cupTimers=new Text[Cups.RacesPerCup];
        Text _cupPrizeLabel;
        RectTransform _cupStartBtnRt;
        Image _cupStartBtnFill;
        Text _cupStartBtnLabel;

        RectTransform _cupConfirmAreaRt;
        Text _cupConfirmPromptLabel;
        RectTransform _cupConfirmGiveUpRt;
        RectTransform _cupConfirmKeepRt;

        int _selectedCup;
        bool _cupConfirmOpen;

        // ================================================================================
        //  BUILD
        // ================================================================================

        void BuildCupsScreen()
        {
            _cupsRoot = UiKit.Stretch("CupsScreen", _root);
            _cupsSlide = _cupsRoot.gameObject.AddComponent<UiSlideGroup>();

            BuildStripedBackdrop(_cupsRoot, UiKit.CupBg);
            BuildTopBackAndTitle(_cupsRoot, "Cups", ShowMenu, out _cupsBackRt, out _cupsTitleRt);
            _cupsStarsPillRt = BuildStarPill(_cupsRoot, new Vector2(1f, 1f), 32f, 28f, 170f, out _cupsStarsLabel);

            BuildCupsList();
            BuildCupDetailPanel();

            _cupsSlide.Clear();
            _cupsSlide.Add(_cupsBackRt, new Vector2(-100f, 0f));
            _cupsSlide.Add(_cupsTitleRt, new Vector2(-100f, 0f));
            _cupsSlide.Add(_cupsStarsPillRt, new Vector2(0f, 90f));
            _cupsSlide.Add(_cupsListRt, new Vector2(-140f, 0f));
            _cupsSlide.Add(_cupDetailRt, new Vector2(140f, 0f));
        }

        void BuildCupsList()
        {
            int count = Cups.All.Length;
            _cupsListRt = UiKit.Box("CupList", _cupsRoot, new Vector2(0f, 1f), 32f, 114f, 430f, 580f);

            _cupListItemRts = new RectTransform[count];
            _cupListItemFills = new Image[count];
            _cupListNameLabels = new Text[count];
            _cupListRightLabels = new Text[count];
            _cupListStarIcons = new Image[count];

            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var rt = UiKit.Box("CupItem_" + i, _cupsListRt, new Vector2(0f, 1f), 0f, i * 82f, 430f, 74f);

                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;

                Image fill = UiKit.Plate(rt, UiKit.White, 18f, false);
                var body = rt.Find("Body") as RectTransform;

                var nameRt = UiKit.Box("Name", body, new Vector2(0f, 0.5f), 20f, 0f, 270f, 52f);
                var nameLbl = UiKit.Label("Text", nameRt, Cups.All[i].Name, 28, UiKit.Ink, TextAnchor.MiddleLeft, false);
                nameLbl.resizeTextForBestFit = true;
                nameLbl.resizeTextMinSize = 20;
                nameLbl.resizeTextMaxSize = 28;

                var starRt = UiKit.Box("Star", body, new Vector2(1f, 0.5f), 58f, 0f, 24f, 24f);
                Image starImg = UiKit.Star(starRt, true);
                starRt.gameObject.SetActive(false);

                var rightRt = UiKit.Box("Right", body, new Vector2(1f, 0.5f), 18f, 0f, 96f, 48f);
                var rightLbl = UiKit.Label("Text", rightRt, "", 24, UiKit.Ink, TextAnchor.MiddleRight, false);

                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Play(SfxId.Click);
                    SelectCup(idx);
                });

                _cupListItemRts[i] = rt;
                _cupListItemFills[i] = fill;
                _cupListNameLabels[i] = nameLbl;
                _cupListRightLabels[i] = rightLbl;
                _cupListStarIcons[i] = starImg;
            }
        }

        void BuildCupDetailPanel()
        {
            _cupDetailRt = UiKit.Box("CupDetail", _cupsRoot, new Vector2(1f, 1f), 32f, 114f, 1060f, 574f);
            UiKit.Plate(_cupDetailRt, UiKit.White, 28f, true);
            var body = _cupDetailRt.Find("Body") as RectTransform;

            // Header: Cup name + Best place.
            var titleRt = UiKit.Box("CupName", body, new Vector2(0f, 1f), 28f, 20f, 520f, 56f);
            _cupDetailTitleLabel = UiKit.Label("Text", titleRt, "Meadow Cup", 44, UiKit.Ink, TextAnchor.MiddleLeft, false);
            _cupDetailTitleLabel.resizeTextForBestFit = true;
            _cupDetailTitleLabel.resizeTextMinSize = 30;
            _cupDetailTitleLabel.resizeTextMaxSize = 44;

            var bestRt = UiKit.Box("BestPlace", body, new Vector2(1f, 1f), 28f, 30f, 360f, 38f);
            _cupDetailBestLabel = UiKit.Label("Text", bestRt, "", 24, UiKit.Muted, TextAnchor.MiddleRight, false);

            // 4 Race cards row.
            _cupRacesRowRt = UiKit.Box("RacesRow", body, new Vector2(0f, 1f), 28f, 92f, 1004f, 168f);
            _cupRaceCardRts = new RectTransform[Cups.RacesPerCup];
            _cupRacePicRts = new RectTransform[Cups.RacesPerCup];
            _cupRaceRaws = new RawImage[Cups.RacesPerCup];
            _cupRaceVehIcons = new Image[Cups.RacesPerCup];
            _cupRaceLockIcons = new Image[Cups.RacesPerCup];
            _cupRaceSelYellow = new Image[Cups.RacesPerCup];
            _cupRaceSelInk = new Image[Cups.RacesPerCup];
            _cupRacePlaceBadges = new RectTransform[Cups.RacesPerCup];
            _cupRacePlaceLabels = new Text[Cups.RacesPerCup];
            _cupRaceNameLabels = new Text[Cups.RacesPerCup];

            for (int r = 0; r < Cups.RacesPerCup; r++)
            {
                var cardRt = UiKit.Box("Race_" + r, _cupRacesRowRt, new Vector2(0f, 1f), r * 255f, 0f, 238f, 166f);
                var picRt = UiKit.Box("Pic", cardRt, new Vector2(0f, 1f), 0f, 0f, 238f, 122f);
                RawImage raw;
                Image vehIcon;
                Image lockIcon;
                BuildLevelThumb(picRt, 18f, out raw, out vehIcon, out lockIcon, 46f);

                Image selYellow = UiKit.AddOutlineOverlay(picRt, 20f, 7f, UiKit.Yellow, 2f, "SelYellow");
                Image selInk = UiKit.AddOutlineOverlay(picRt, 23f, 4f, UiKit.Ink, 5f, "SelInk");
                selYellow.gameObject.SetActive(false);
                selInk.gameObject.SetActive(false);

                var timer = UiKit.Box("Deadline",picRt,new Vector2(0f,0f),8,8,73,31);
                UiKit.SolidRect(timer,new Color(.03f,.06f,.11f,.90f),10);
                _cupTimers[r]=UiKit.Label("Limit",timer,"",19,UiKit.Yellow,TextAnchor.MiddleCenter);
                var placeBadgeRt = UiKit.Box("PlaceBadge", picRt, new Vector2(1f, 1f), 10f, 10f, 62f, 36f);
                UiKit.SolidRect(placeBadgeRt, UiKit.Ink, 12f);
                var placeLbl = UiKit.Label("Text", placeBadgeRt, "1st", 21, UiKit.White, TextAnchor.MiddleCenter, false);
                placeBadgeRt.gameObject.SetActive(false);

                var nameRt = UiKit.Box("Name", cardRt, new Vector2(0f, 1f), 2f, 130f, 234f, 32f);
                var nameLbl = UiKit.Label("Text", nameRt, "", 22, UiKit.Ink, TextAnchor.MiddleLeft, false);
                nameLbl.resizeTextForBestFit = true;
                nameLbl.resizeTextMinSize = 18;
                nameLbl.resizeTextMaxSize = 22;

                _cupRaceCardRts[r] = cardRt;
                _cupRacePicRts[r] = picRt;
                _cupRaceRaws[r] = raw;
                _cupRaceVehIcons[r] = vehIcon;
                _cupRaceLockIcons[r] = lockIcon;
                _cupRaceSelYellow[r] = selYellow;
                _cupRaceSelInk[r] = selInk;
                _cupRacePlaceBadges[r] = placeBadgeRt;
                _cupRacePlaceLabels[r] = placeLbl;
                _cupRaceNameLabels[r] = nameLbl;
            }

            // Bottom-left standings table (5 rows).
            _cupStandingsRt = UiKit.Box("Standings", body, new Vector2(0f, 0f), 28f, 24f, 540f, 246f);
            _cupRowRts = new RectTransform[CupStandingRows];
            _cupRowBgs = new Image[CupStandingRows];
            _cupRowRankLabels = new Text[CupStandingRows];
            _cupRowPortraitRaws = new RawImage[CupStandingRows];
            _cupRowPortraitFbBgs = new Image[CupStandingRows];
            _cupRowPortraitFbTexts = new Text[CupStandingRows];
            _cupRowNameLabels = new Text[CupStandingRows];
            _cupRowPointsLabels = new Text[CupStandingRows];

            for (int i = 0; i < CupStandingRows; i++)
            {
                var rowRt = UiKit.Box("Row_" + i, _cupStandingsRt, new Vector2(0f, 1f), 0f, i * 50f, 540f, 44f);
                Image rowBg = UiKit.SolidRect(rowRt, i == 0 ? UiKit.RowYou : UiKit.Row, 14f);

                var rankRt = UiKit.Box("Rank", rowRt, new Vector2(0f, 0.5f), 8f, 0f, 32f, 38f);
                var rankLbl = UiKit.Label("Text", rankRt, UiKit.Number(i + 1), 24, UiKit.Ink, TextAnchor.MiddleCenter, false);

                var picRt = UiKit.Box("Portrait", rowRt, new Vector2(0f, 0.5f), 46f, 0f, 36f, 36f);
                RawImage pRaw;
                Image pFbBg;
                Text pFbTxt;
                BuildPortraitThumb(picRt, 10f, out pRaw, out pFbBg, out pFbTxt);
                Transform pOutline = picRt.Find("Outline");
                if (pOutline != null) pOutline.gameObject.SetActive(false);

                var nameRt = UiKit.Box("Name", rowRt, new Vector2(0f, 0.5f), 94f, 0f, 320f, 38f);
                var nameLbl = UiKit.Label("Text", nameRt, "", 24, UiKit.Ink, TextAnchor.MiddleLeft, false);

                var ptsRt = UiKit.Box("Points", rowRt, new Vector2(1f, 0.5f), 16f, 0f, 80f, 38f);
                var ptsLbl = UiKit.Label("Text", ptsRt, "0", 24, UiKit.Ink, TextAnchor.MiddleRight, false);

                _cupRowRts[i] = rowRt;
                _cupRowBgs[i] = rowBg;
                _cupRowRankLabels[i] = rankLbl;
                _cupRowPortraitRaws[i] = pRaw;
                _cupRowPortraitFbBgs[i] = pFbBg;
                _cupRowPortraitFbTexts[i] = pFbTxt;
                _cupRowNameLabels[i] = nameLbl;
                _cupRowPointsLabels[i] = ptsLbl;
            }

            // Bottom-right normal action block (prize caption + Start/Continue button).
            _cupActionAreaRt = UiKit.Box("ActionArea", body, new Vector2(1f, 0f), 28f, 28f, 360f, 180f);

            var prizeRt = UiKit.Box("Prize", _cupActionAreaRt, new Vector2(0.5f, 1f), 0f, 8f, 360f, 38f);
            _cupPrizeLabel = UiKit.Label("Text", prizeRt, "", 24, UiKit.Muted, TextAnchor.MiddleCenter, false);
            _cupPrizeLabel.resizeTextForBestFit = true;
            _cupPrizeLabel.resizeTextMinSize = 18;
            _cupPrizeLabel.resizeTextMaxSize = 24;

            _cupStartBtnRt = UiKit.Box("StartButton", _cupActionAreaRt, new Vector2(0.5f, 0f), 0f, 4f, 360f, 108f);
            UiKit.PlateButtonWithRadius(_cupStartBtnRt, "Start cup", 44, UiKit.Yellow, UiKit.Ink, OnCupPrimaryClicked, 22f, true);
            var startBody = _cupStartBtnRt.Find("Body");
            _cupStartBtnFill = startBody.GetComponent<Image>();
            _cupStartBtnLabel = startBody.GetComponentInChildren<Text>();

            // Bottom-right inline confirmation panel when starting a new cup while another runs.
            _cupConfirmAreaRt = UiKit.Box("ConfirmArea", body, new Vector2(1f, 0f), 28f, 28f, 360f, 180f);
            UiKit.Plate(_cupConfirmAreaRt, UiKit.Row, 20f, false);
            var confBody = _cupConfirmAreaRt.Find("Body") as RectTransform;

            var promptRt = UiKit.Box("Prompt", confBody, new Vector2(0.5f, 1f), 0f, 16f, 328f, 68f);
            _cupConfirmPromptLabel = UiKit.Label("Text", promptRt, "Give up Meadow Cup?", 26, UiKit.Ink, TextAnchor.MiddleCenter, false);
            _cupConfirmPromptLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _cupConfirmPromptLabel.resizeTextForBestFit = true;
            _cupConfirmPromptLabel.resizeTextMinSize = 18;
            _cupConfirmPromptLabel.resizeTextMaxSize = 26;

            _cupConfirmGiveUpRt = UiKit.Box("GiveUp", confBody, new Vector2(0f, 0f), 14f, 16f, 160f, 68f);
            UiKit.PlateButtonWithRadius(_cupConfirmGiveUpRt, "Give up", 25, UiKit.Red, UiKit.White, ConfirmGiveUpAndStartCup, 16f, true);

            _cupConfirmKeepRt = UiKit.Box("KeepIt", confBody, new Vector2(1f, 0f), 14f, 16f, 160f, 68f);
            UiKit.PlateButtonWithRadius(_cupConfirmKeepRt, "Keep it", 25, UiKit.White, UiKit.Ink, CloseCupConfirm, 16f, true);

            _cupConfirmAreaRt.gameObject.SetActive(false);
        }

        // ================================================================================
        //  OPEN, LAYOUT & REFRESH
        // ================================================================================

        void OpenCups()
        {
            _cupConfirmOpen = false;
            if (Cups.Active && Cups.ActiveCupIndex >= 0 && Cups.ActiveCupIndex < Cups.All.Length)
                _selectedCup = Cups.ActiveCupIndex;
            else if (_selectedCup < 0 || _selectedCup >= Cups.All.Length)
                _selectedCup = 0;
        }

        void LayoutCups(float width, float height)
        {
            bool wide = width >= 1420f;
            float margin = wide ? 32f : 24f;
            float listW = wide ? 426f : Mathf.Clamp(width * 0.265f, 320f, 356f);
            float colGap = wide ? 28f : 22f;
            float detailW = Mathf.Max(680f, width - margin * 2f - listW - colGap);
            float topY = 114f;
            float availH = Mathf.Max(540f, height - topY - 24f);
            bool tall = availH > 620f;

            _cupsSlide.SnapToRest();

            _cupsBackRt.anchoredPosition = new Vector2(margin, -24f);
            _cupsTitleRt.anchoredPosition = new Vector2(margin + 86f, -24f);
            _cupsStarsPillRt.anchoredPosition = new Vector2(-margin, -28f);

            // Left cup list: fills the full vertical height on 16:10 / 4:3 tablets, unchanged on 20:9 phones.
            int cupCount = Cups.All.Length;
            float itemGap = tall ? 12f : 8f;
            float maxItemH = tall ? 104f : 76f;
            float itemH = Mathf.Clamp(Mathf.Floor((availH - (cupCount - 1) * itemGap) / cupCount), 66f, maxItemH);
            float listH = cupCount * itemH + (cupCount - 1) * itemGap;
            _cupsListRt.sizeDelta = new Vector2(listW, listH);
            _cupsListRt.anchoredPosition = new Vector2(margin, -topY);

            for (int i = 0; i < cupCount; i++)
            {
                var rt = _cupListItemRts[i];
                rt.sizeDelta = new Vector2(listW, itemH);
                rt.anchoredPosition = new Vector2(0f, -i * (itemH + itemGap));

                var body = rt.Find("Body");
                var nameRt = body.Find("Name") as RectTransform;
                if (nameRt != null) nameRt.sizeDelta = new Vector2(listW - 116f, itemH - 12f);
            }

            // Right detail panel matches the cup list height on tablets so no lower void remains.
            float detailH = tall ? listH : availH;
            _cupDetailRt.sizeDelta = new Vector2(detailW, detailH);
            _cupDetailRt.anchoredPosition = new Vector2(-margin, -topY);

            float pad = wide ? 28f : 24f;
            float innerW = detailW - pad * 2f;

            // 4 Race cards row (keeps card proportions across widths & heights).
            float raceGap = wide ? 18f : 14f;
            float raceW = Mathf.Floor((innerW - 3f * raceGap) / 4f);
            float racePicH = tall
                ? Mathf.Clamp(Mathf.Floor(raceW * 0.64f), 118f, 152f)
                : (wide ? 124f : 112f);
            _cupRacesRowRt.sizeDelta = new Vector2(innerW, racePicH + 42f);
            _cupRacesRowRt.anchoredPosition = new Vector2(pad, -90f);

            for (int r = 0; r < Cups.RacesPerCup; r++)
            {
                _cupRaceCardRts[r].sizeDelta = new Vector2(raceW, racePicH + 40f);
                _cupRaceCardRts[r].anchoredPosition = new Vector2(r * (raceW + raceGap), 0f);
                _cupRacePicRts[r].sizeDelta = new Vector2(raceW, racePicH);

                var nameRt = _cupRaceCardRts[r].Find("Name") as RectTransform;
                if (nameRt != null)
                {
                    nameRt.sizeDelta = new Vector2(raceW - 4f, 32f);
                    nameRt.anchoredPosition = new Vector2(2f, -(racePicH + 8f));
                }
            }

            // Bottom-left standings & bottom-right action/confirm area.
            float actionW = wide ? 360f : Mathf.Clamp(innerW * 0.39f, 300f, 336f);
            float standW = Mathf.Max(340f, innerW - actionW - 22f);
            float rowGap = tall ? 10f : 6f;
            float lowerTop = 90f + racePicH + 42f + 22f;
            float lowerAvail = Mathf.Max(250f, detailH - lowerTop - 28f);
            float rowH = tall
                ? Mathf.Clamp(Mathf.Floor((lowerAvail - (CupStandingRows - 1) * rowGap) / CupStandingRows), 48f, 76f)
                : 44f;
            float standH = CupStandingRows * rowH + (CupStandingRows - 1) * rowGap;
            float portraitSize = tall ? Mathf.Clamp(rowH - 12f, 36f, 54f) : 36f;
            float nameX = 46f + portraitSize + 12f;
            float standBottom = tall ? (28f + Mathf.Floor(Mathf.Max(0f, (lowerAvail - standH) * 0.5f))) : 24f;

            _cupStandingsRt.sizeDelta = new Vector2(standW, standH);
            _cupStandingsRt.anchoredPosition = new Vector2(pad, standBottom);
            for (int i = 0; i < CupStandingRows; i++)
            {
                var rowRt = _cupRowRts[i];
                rowRt.sizeDelta = new Vector2(standW, rowH);
                rowRt.anchoredPosition = new Vector2(0f, -i * (rowH + rowGap));
                var picRt = rowRt.Find("Portrait") as RectTransform;
                if (picRt != null) picRt.sizeDelta = new Vector2(portraitSize, portraitSize);
                var nameRt = rowRt.Find("Name") as RectTransform;
                if (nameRt != null)
                {
                    nameRt.anchoredPosition = new Vector2(nameX, 0f);
                    nameRt.sizeDelta = new Vector2(Mathf.Max(120f, standW - nameX - 86f), 38f);
                }
            }

            float actionBottom = tall ? (28f + Mathf.Floor(Mathf.Max(0f, (lowerAvail - 180f) * 0.5f))) : 26f;
            _cupActionAreaRt.sizeDelta = new Vector2(actionW, 180f);
            _cupActionAreaRt.anchoredPosition = new Vector2(-pad, actionBottom);
            var prizeRt = _cupActionAreaRt.Find("Prize") as RectTransform;
            if (prizeRt != null) prizeRt.sizeDelta = new Vector2(actionW, 38f);
            _cupStartBtnRt.sizeDelta = new Vector2(actionW, 108f);

            _cupConfirmAreaRt.sizeDelta = new Vector2(actionW, 180f);
            _cupConfirmAreaRt.anchoredPosition = new Vector2(-pad, actionBottom);
            var confBody = _cupConfirmAreaRt.Find("Body");
            var promptRt = confBody.Find("Prompt") as RectTransform;
            if (promptRt != null) promptRt.sizeDelta = new Vector2(actionW - 24f, 68f);
            float halfBtn = Mathf.Floor((actionW - 40f) * 0.5f);
            _cupConfirmGiveUpRt.sizeDelta = new Vector2(halfBtn, 68f);
            _cupConfirmKeepRt.sizeDelta = new Vector2(halfBtn, 68f);

            _cupsSlide.UpdateRestPositions();
        }

        void SelectCup(int cupIndex)
        {
            if (cupIndex < 0 || cupIndex >= Cups.All.Length) return;
            _selectedCup = cupIndex;
            _cupConfirmOpen = false;
            RefreshCups();
        }

        void CloseCupConfirm()
        {
            _cupConfirmOpen = false;
            RefreshCupActionBlock();
        }

        void OnCupPrimaryClicked()
        {
            if (_selectedCup < 0 || _selectedCup >= Cups.All.Length) return;
            if (!Cups.IsOpen(_selectedCup))
            {
                UiKit.Shake(_cupStartBtnRt, 8f);
                return;
            }

            bool isThisRunning = Cups.Active && !Cups.IsFinished && Cups.ActiveCupIndex == _selectedCup;
            if (isThisRunning)
            {
                HideAll();
                if (GameDirector.Instance != null)
                    GameDirector.Instance.ContinueCup();
                return;
            }

            bool otherRunning = Cups.Active && !Cups.IsFinished && Cups.ActiveCupIndex != _selectedCup;
            if (otherRunning)
            {
                _cupConfirmOpen = true;
                RefreshCupActionBlock();
                UiKit.Pop(_cupConfirmAreaRt, 0.06f);
                return;
            }

            StartSelectedCup();
        }

        void ConfirmGiveUpAndStartCup()
        {
            _cupConfirmOpen = false;
            if (GameDirector.Instance != null)
                GameDirector.Instance.AbandonCup();
            else
                Cups.Abandon();

            StartSelectedCup();
        }

        void StartSelectedCup()
        {
            if (GameDirector.Instance != null)
            {
                HideAll();
                GameDirector.Instance.StartCup(_selectedCup);
            }
            else
            {
                Cups.Start(_selectedCup);
                RefreshCups();
            }
        }

        void RefreshCups()
        {
            int totalStars = Stars.Total;
            if (_cupsStarsLabel != null)
                _cupsStarsLabel.text = UiKit.Number(totalStars) + " / " + UiKit.Number(Stars.MaxTotal);

            bool activeCup = Cups.Active && !Cups.IsFinished;
            int activeIdx = activeCup ? Cups.ActiveCupIndex : -1;

            // Left cup list.
            for (int i = 0; i < Cups.All.Length; i++)
            {
                CupDef cup = Cups.All[i];
                bool open = Cups.IsOpen(i, totalStars);
                bool selected = i == _selectedCup;

                Color fillCol = selected ? UiKit.Yellow : (open ? UiKit.White : UiKit.CupLockedBg);
                Color textCol = (selected || open) ? UiKit.Ink : UiKit.CupLockedText;

                _cupListItemFills[i].color = fillCol;
                _cupListNameLabels[i].color = textCol;
                _cupListRightLabels[i].color = textCol;

                if (!open)
                {
                    _cupListStarIcons[i].transform.gameObject.SetActive(true);
                    _cupListRightLabels[i].text = UiKit.Number(cup.StarsRequired);
                }
                else
                {
                    _cupListStarIcons[i].transform.gameObject.SetActive(false);
                    int best = Cups.BestPlace(i);
                    if (best > 0)
                        _cupListRightLabels[i].text = UiKit.Ordinal(best);
                    else if (i == activeIdx)
                        _cupListRightLabels[i].text = UiKit.Number(Cups.CurrentRaceIndex + 1) + "/" + UiKit.Number(Cups.RacesPerCup);
                    else
                        _cupListRightLabels[i].text = "";
                }
            }

            if (_selectedCup < 0 || _selectedCup >= Cups.All.Length) return;

            CupDef selCup = Cups.All[_selectedCup];
            bool selOpen = Cups.IsOpen(_selectedCup, totalStars);
            bool selRunning = activeCup && activeIdx == _selectedCup;

            _cupDetailTitleLabel.text = selCup.Name;
            if (!selOpen)
            {
                _cupDetailBestLabel.text = "Earn " + UiKit.Number(selCup.StarsRequired) + " stars to open";
            }
            else
            {
                int best = Cups.BestPlace(_selectedCup);
                _cupDetailBestLabel.text = best > 0 ? "Best place: " + UiKit.Ordinal(best) : "No finish yet";
            }

            // Resolve player's per-race places if this cup is running.
            CupStanding playerStanding = default(CupStanding);
            bool hasPlayerStanding = false;
            IReadOnlyList<CupStanding> standings = selRunning ? Cups.Standings() : null;
            if (standings != null)
            {
                for (int i = 0; i < standings.Count; i++)
                {
                    if (standings[i].IsPlayer)
                    {
                        playerStanding = standings[i];
                        hasPlayerStanding = true;
                        break;
                    }
                }
            }

            // 4 Race cards.
            for (int r = 0; r < Cups.RacesPerCup; r++)
            {
                int lvlIdx = selCup.LevelAt(r);
                ApplyLevelThumb(lvlIdx, _cupRaceRaws[r], _cupRaceVehIcons[r], _cupRaceLockIcons[r],
                    !selOpen, showLockIcon: true);

                string lvlName = (Levels.All != null && lvlIdx >= 0 && lvlIdx < Levels.All.Length)
                    ? Levels.All[lvlIdx].Name
                    : "";
                int seconds=PursuitRun.CupLimit(lvlIdx);
                _cupTimers[r].text=$"{seconds/60}:{seconds%60:00}";
                _cupRaceNameLabels[r].text = lvlName;
                _cupRaceNameLabels[r].color = selOpen ? UiKit.Ink : UiKit.Muted;

                bool isNextRace = selRunning && r == Cups.CurrentRaceIndex;
                _cupRaceSelYellow[r].gameObject.SetActive(isNextRace);
                _cupRaceSelInk[r].gameObject.SetActive(isNextRace);

                int racePlace = (selRunning && hasPlayerStanding) ? playerStanding.PlaceInRace(r) : 0;
                bool showPlace = racePlace > 0;
                _cupRacePlaceBadges[r].gameObject.SetActive(showPlace);
                if (showPlace)
                    _cupRacePlaceLabels[r].text = UiKit.Ordinal(racePlace);
            }

            // Standings table (live standings when running; roster preview at 0 points otherwise).
            if (standings != null && standings.Count > 0)
            {
                for (int i = 0; i < CupStandingRows; i++)
                {
                    bool active = i < standings.Count;
                    _cupRowRts[i].gameObject.SetActive(active);
                    if (!active) continue;

                    CupStanding s = standings[i];
                    _cupRowBgs[i].color = s.IsPlayer ? UiKit.RowYou : UiKit.Row;
                    _cupRowRankLabels[i].text = UiKit.Number(s.Place);
                    ApplyPortraitThumb(s.RacerId, _cupRowPortraitRaws[i], _cupRowPortraitFbBgs[i], _cupRowPortraitFbTexts[i], false);
                    _cupRowNameLabels[i].text = s.IsPlayer ? "You" : RivalProfiles.For(s.RacerId).DisplayName;
                    _cupRowPointsLabels[i].text = UiKit.Number(s.Points);
                }
            }
            else
            {
                string playerId = RiderCatalog.Selected;
                IReadOnlyList<string> rivals = RivalProfiles.Grid(playerId);
                for (int i = 0; i < CupStandingRows; i++)
                {
                    _cupRowRts[i].gameObject.SetActive(true);
                    bool isPlayer = i == 0;
                    string id = isPlayer ? playerId : rivals[(i - 1) % rivals.Count];
                    _cupRowBgs[i].color = isPlayer ? UiKit.RowYou : UiKit.Row;
                    _cupRowRankLabels[i].text = UiKit.Number(i + 1);
                    ApplyPortraitThumb(id, _cupRowPortraitRaws[i], _cupRowPortraitFbBgs[i], _cupRowPortraitFbTexts[i], false);
                    _cupRowNameLabels[i].text = isPlayer ? "You" : RivalProfiles.For(id).DisplayName;
                    _cupRowPointsLabels[i].text = "0";
                }
            }

            RefreshCupActionBlock();
        }

        void RefreshCupActionBlock()
        {
            if (_selectedCup < 0 || _selectedCup >= Cups.All.Length) return;

            bool open = Cups.IsOpen(_selectedCup);
            bool activeCup = Cups.Active && !Cups.IsFinished;
            bool isThisRunning = activeCup && Cups.ActiveCupIndex == _selectedCup;
            bool otherRunning = activeCup && Cups.ActiveCupIndex != _selectedCup && Cups.ActiveCupIndex >= 0 && Cups.ActiveCupIndex < Cups.All.Length;

            if (!otherRunning) _cupConfirmOpen = false;

            _cupActionAreaRt.gameObject.SetActive(!_cupConfirmOpen);
            _cupConfirmAreaRt.gameObject.SetActive(_cupConfirmOpen);

            if (_cupConfirmOpen && otherRunning)
            {
                _cupConfirmPromptLabel.text = "Give up " + Cups.All[Cups.ActiveCupIndex].Name + "?";
                return;
            }

            _cupPrizeLabel.text = "1st place wins " + UiKit.Number(Cups.RewardForPlace(1)) + " coins";

            if (!open)
            {
                _cupStartBtnFill.color = UiKit.Row;
                _cupStartBtnLabel.color = UiKit.Muted;
                _cupStartBtnLabel.fontSize = 30;
                _cupStartBtnLabel.text = "Need " + UiKit.Number(Cups.All[_selectedCup].StarsRequired) + " stars";
            }
            else if (isThisRunning)
            {
                _cupStartBtnFill.color = UiKit.Yellow;
                _cupStartBtnLabel.color = UiKit.Ink;
                _cupStartBtnLabel.fontSize = 44;
                _cupStartBtnLabel.text = "Race " + UiKit.Number(Cups.CurrentRaceIndex + 1);
            }
            else
            {
                _cupStartBtnFill.color = UiKit.Yellow;
                _cupStartBtnLabel.color = UiKit.Ink;
                _cupStartBtnLabel.fontSize = 42;
                _cupStartBtnLabel.text = "Start cup";
            }
        }
    }
}
