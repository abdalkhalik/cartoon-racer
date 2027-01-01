using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class UIManager
    {
        // Results screen layout (over the 3D podium: open centre, left card, right card, bottom coins bar & buttons)
        RectTransform _resLeftCard;
        RectTransform _resPlaceRt;
        RectTransform _resSubRt;
        Text _resPlaceLabel;
        Text _resSubLabel;
        RectTransform _resLeftBody;

        RectTransform _resRightCard;
        RectTransform _resRightBody;

        RectTransform _resCoinsBar;
        RectTransform _resBreakdownRow;
        Text _resTotalCoinsLabel;

        RectTransform _resButtonsRoot;

        RaceReport _shownReport;
        Vector2 _lastResultsSize = new Vector2(-1f, -1f);
        bool _resNarrowLayout;
        float _resAppliedCardW = -1f;
        float _resAppliedMargin = -1f;
        Coroutine _resultsAnimRoutine;
        Coroutine _cupStandingsRoutine;
        Coroutine _coinsCountRoutine;

        // Animated refs created per ShowResults call (cleaned up on next ShowResults)
        readonly RectTransform[] _resStarSlots = new RectTransform[3];
        readonly Image[] _resStarOn = new Image[3];
        readonly Image[] _resStarOff = new Image[3];
        readonly Text[] _resStarNameLabels = new Text[3];
        readonly Text[] _resStarValLabels = new Text[3];

        struct CupAnimRow
        {
            public string RiderId;
            public RectTransform Rect;
            public Text RankLabel;
            public Text DeltaLabel;
            public Text PointsLabel;
            public int BeforePoints;
            public int AfterPoints;
            public int DeltaPoints;
            public float StartY;
            public float EndY;
            public int BeforePlace;
            public int AfterPlace;
        }

        static readonly Color BreakdownCaptionCol = new Color32(0xB9, 0xC4, 0xD6, 0xFF);

        void BuildResults(Transform root)
        {
            _resultsPanel = UIFactory.Rect("Results", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Left card: place, subtitle, goals/stars (or battle info), mode outcome, total stars.
            _resLeftCard = UiKit.Box("LeftCard", _resultsPanel, new Vector2(0f, 1f), 24f, 24f, 376f, 494f);
            UiKit.Plate(_resLeftCard, UiKit.White, 26f, true);

            _resPlaceRt = UIFactory.Rect("Place", _resLeftCard, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -118f), new Vector2(-24f, -14f));
            _resPlaceLabel = UiKit.Label("Text", _resPlaceRt, "1st", 92, UiKit.Ink, TextAnchor.MiddleLeft);

            _resSubRt = UIFactory.Rect("Subtitle", _resLeftCard, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -152f), new Vector2(-24f, -116f));
            _resSubLabel = UiKit.Label("Text", _resSubRt, "", 22, UiKit.Muted, TextAnchor.MiddleLeft, true);

            _resLeftBody = UIFactory.Rect("LeftBody", _resLeftCard, Vector2.zero, Vector2.one,
                new Vector2(22f, 18f), new Vector2(-22f, -162f));

            // Right card: finishing order with portraits & gaps, or cup standings animation.
            _resRightCard = UiKit.Box("RightCard", _resultsPanel, new Vector2(1f, 1f), 24f, 24f, 376f, 494f);
            UiKit.Plate(_resRightCard, UiKit.White, 26f, true);

            _resRightBody = UIFactory.Rect("RightBody", _resRightCard, Vector2.zero, Vector2.one,
                new Vector2(18f, 18f), new Vector2(-18f, -18f));

            // Bottom dark ink coins breakdown bar (stretches horizontally to clear the action buttons).
            _resCoinsBar = UIFactory.Rect("CoinsBar", _resultsPanel, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(24f, 26f), new Vector2(-580f, 144f));
            UiKit.Plate(_resCoinsBar, UiKit.Ink, 22f, true);

            _resBreakdownRow = UIFactory.Rect("Breakdown", _resCoinsBar, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(22f, 14f), new Vector2(-190f, -14f));

            var totalWrap = UIFactory.Rect("TotalWrap", _resCoinsBar, new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-186f, 10f), new Vector2(-20f, -10f));
            _resTotalCoinsLabel = UiKit.Label("Text", totalWrap, "+0", 48, UiKit.Yellow, TextAnchor.MiddleRight);
            _resTotalCoinsLabel.resizeTextForBestFit = true;
            _resTotalCoinsLabel.resizeTextMinSize = 30;
            _resTotalCoinsLabel.resizeTextMaxSize = 48;

            // Bottom-right action buttons container (rebuilt per mode for Menu / Race again / Next / Race X / Cups).
            _resButtonsRoot = UIFactory.Rect("ActionButtons", _resultsPanel, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            _resButtonsRoot.pivot = new Vector2(1f, 0f);
            _resButtonsRoot.anchoredPosition = new Vector2(-24f, 40f);
            _resButtonsRoot.sizeDelta = new Vector2(560f, 90f);

            _resultsPanel.gameObject.SetActive(false);
        }

        public bool IsShowingReport(RaceReport report)
        {
            return report != null
                && ReferenceEquals(_shownReport, report)
                && _resultsPanel != null
                && _resultsPanel.gameObject.activeSelf;
        }

        /// <summary>Primary results entry point driven by <see cref="GameDirector.OnReport"/>.</summary>
        public void ShowResults(RaceReport report)
        {
            if (report == null) return;

            StopResultsAnimations();
            StopOverlays();
            SetPaused(false);
            HideFinishReplayOverlay();
            HideWrongWay();
            HidePreRaceCardImmediate();
            SetHint("");
            if (_stuntPlate != null) _stuntPlate.gameObject.SetActive(false);
            _stuntFeedActive = false;

            _shownReport = report;
            if (_menus != null) _menus.HideAll();
            if (_touch != null) _touch.ReleaseAll();
            Toggle(_hudPanel, false);
            Toggle(_resultsPanel, true);

            if (report.UnlockedNextLevel)
                Toast("New level open!", UiKit.Yellow, 2.4f);

            ApplyResultsLayoutAndContent(report, animate: true);
        }

        void ResolveResultsMetrics(out bool narrow, out float cardW, out float margin)
        {
            Vector2 sz = _resultsPanel != null ? _resultsPanel.rect.size : Vector2.zero;
            if (sz.x < 100f || sz.y < 100f)
            {
                float sw = Mathf.Max(1f, UnityEngine.Screen.width);
                float sh = Mathf.Max(1f, UnityEngine.Screen.height);
                float a = sw / sh;
                sz = a >= (1280f / 720f)
                    ? new Vector2(720f * a, 720f)
                    : new Vector2(1280f, 1280f / a);
            }

            float aspect = sz.y > 1f ? (sz.x / sz.y) : (16f / 9f);
            narrow = aspect < 1.6f;

            if (!narrow)
            {
                margin = 24f;
                cardW = 376f;
                return;
            }

            // Below 1.6 aspect (e.g. 4:3 tablet): keep at least 38% of the middle width free for podium riders.
            margin = 20f;
            float maxSideW = Mathf.Floor(sz.x * 0.31f - margin);
            cardW = Mathf.Clamp(maxSideW, 280f, 370f);
        }

        void UpdateResultsResponsiveLayout()
        {
            if (_resultsPanel == null || !_resultsPanel.gameObject.activeSelf || _shownReport == null) return;
            Vector2 sz = _resultsPanel.rect.size;
            if (sz.x < 100f || sz.y < 100f) return;
            if (Mathf.Abs(sz.x - _lastResultsSize.x) < 1f && Mathf.Abs(sz.y - _lastResultsSize.y) < 1f) return;

            _lastResultsSize = sz;
            bool narrow;
            float cardW;
            float margin;
            ResolveResultsMetrics(out narrow, out cardW, out margin);
            if (narrow == _resNarrowLayout
                && Mathf.Abs(cardW - _resAppliedCardW) < 1f
                && Mathf.Abs(margin - _resAppliedMargin) < 1f)
            {
                return;
            }

            ApplyResultsLayoutAndContent(_shownReport, animate: false);
        }

        void ApplyResultsLayoutAndContent(RaceReport report, bool animate)
        {
            if (report == null) return;
            if (_resultsPanel != null) _lastResultsSize = _resultsPanel.rect.size;

            bool narrow;
            float cardW;
            float margin;
            ResolveResultsMetrics(out narrow, out cardW, out margin);
            _resNarrowLayout = narrow;
            _resAppliedCardW = cardW;
            _resAppliedMargin = margin;

            // Configure card headers & horizontal framing before populating bodies.
            if (_resPlaceRt != null)
            {
                _resPlaceRt.offsetMin = narrow ? new Vector2(20f, -100f) : new Vector2(24f, -118f);
                _resPlaceRt.offsetMax = narrow ? new Vector2(-20f, -10f) : new Vector2(-24f, -14f);
            }
            if (_resPlaceLabel != null) _resPlaceLabel.fontSize = narrow ? 84 : 92;
            if (_resSubRt != null)
            {
                _resSubRt.offsetMin = narrow ? new Vector2(20f, -132f) : new Vector2(24f, -152f);
                _resSubRt.offsetMax = narrow ? new Vector2(-20f, -100f) : new Vector2(-24f, -116f);
            }
            if (_resLeftBody != null)
            {
                _resLeftBody.offsetMin = narrow ? new Vector2(20f, 16f) : new Vector2(22f, 18f);
                _resLeftBody.offsetMax = narrow ? new Vector2(-20f, -140f) : new Vector2(-22f, -162f);
            }
            if (_resRightBody != null)
            {
                float rp = narrow ? 16f : 18f;
                _resRightBody.offsetMin = new Vector2(rp, rp);
                _resRightBody.offsetMax = new Vector2(-rp, -rp);
            }

            if (_resLeftCard != null)
                _resLeftCard.anchoredPosition = new Vector2(margin, -margin);
            if (_resRightCard != null)
                _resRightCard.anchoredPosition = new Vector2(-margin, -margin);

            float leftContentH = PopulateResultsLeftCard(report, narrow, animate);
            float rightContentH = PopulateResultsRightCard(report, narrow, animate);

            if (_resLeftCard != null)
            {
                float leftH = narrow ? (140f + leftContentH + 16f) : 494f;
                _resLeftCard.sizeDelta = new Vector2(cardW, leftH);
            }
            if (_resRightCard != null)
            {
                float rightH = narrow ? (rightContentH + 32f) : 494f;
                _resRightCard.sizeDelta = new Vector2(cardW, rightH);
            }

            float buttonsWidth = PopulateResultsButtons(report);
            PopulateResultsCoinsBar(report, buttonsWidth, animate);
        }

        // ---- Thin backwards-compatible wrappers for legacy ShowResults callers ----------
        public void ShowResults(List<RacerProgress> order, RacerProgress player, bool unlockedNew,
                                bool showNext, int pointsEarned)
        {
            ShowResults(order, player, unlockedNew, showNext, pointsEarned, default(ResultsStars));
        }

        public void ShowResults(List<RacerProgress> order, RacerProgress player, bool unlockedNew,
                                bool showNext, int pointsEarned, ResultsStars stars)
        {
            var dir = GameDirector.Instance;
            if (dir != null && dir.LastReport != null)
            {
                if (IsShowingReport(dir.LastReport)) return;
                ShowResults(dir.LastReport);
                return;
            }

            // Fallback synthetic report when called directly without GameDirector.LastReport.
            int lvl = stars.Show ? stars.LevelIndex : (dir != null ? dir.CurrentLevel : 0);
            var synth = new RaceReport
            {
                Mode = RaceMode.Single,
                LevelIndex = lvl,
                IsBattle = !stars.Show && lvl >= 0 && lvl < Levels.All.Length && Levels.All[lvl].Battle,
                PlayerPlace = player != null ? player.Position : stars.PlayerPosition,
                PlayerFinished = stars.Show ? stars.PlayerFinished : (player != null && player.Finished),
                PlayerTime = stars.Show ? stars.PlayerTime : (player != null ? player.FinishTime : 0f),
                UnlockedNextLevel = unlockedNew,
                CanAdvanceLevel = showNext,
                Goal = stars.Show ? stars.Goal : LevelGoals.For(lvl),
                StarsEarnedMask = stars.EarnedMask,
                StarsAfterMask = stars.SavedMask,
                StarsNewMask = stars.NewMask,
                StarsEarnedCount = Stars.CountBits(stars.EarnedMask),
                StarsNewCount = Stars.CountBits(stars.NewMask),
                TotalStars = stars.Show ? stars.TotalStars : Stars.Total,
                MaxStars = stars.Show ? stars.MaxStars : Stars.MaxTotal,
                StuntScore = stars.StuntScore,
                Points = new RacePointsBreakdown { Place = pointsEarned }
            };

            if (order != null)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    var r = order[i];
                    if (r == null) continue;
                    synth.Order.Add(new RaceFinishEntry
                    {
                        Place = r.Position > 0 ? r.Position : (i + 1),
                        RiderId = r.RiderId,
                        Name = r.RacerName,
                        Time = r.FinishTime,
                        IsPlayer = r.IsPlayer,
                        PaintIndex = r.CarIndex
                    });
                }
            }

            ShowResults(synth);
        }

        void StopResultsAnimations()
        {
            if (_resultsAnimRoutine != null) { StopCoroutine(_resultsAnimRoutine); _resultsAnimRoutine = null; }
            if (_cupStandingsRoutine != null) { StopCoroutine(_cupStandingsRoutine); _cupStandingsRoutine = null; }
            if (_coinsCountRoutine != null) { StopCoroutine(_coinsCountRoutine); _coinsCountRoutine = null; }
        }

        static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }

        // ==============================================================================
        //  LEFT CARD: PLACE, GOALS/STARS (OR BATTLE INFO), MODE OUTCOME & TOTAL STARS
        // ==============================================================================
        static int ResolveDisplayedTotalStars(RaceReport report)
        {
            int total = report.TotalStars;
            if (report.StarsNewCount > 0)
            {
                int savedMask = (Levels.All != null && report.LevelIndex >= 0 && report.LevelIndex < Levels.All.Length)
                    ? Stars.Get(report.LevelIndex)
                    : report.StarsAfterMask;
                int unpersistedNew = Stars.CountBits(report.StarsNewMask & ~savedMask);
                total += unpersistedNew;
                if (total < report.StarsNewCount)
                    total = report.StarsNewCount;
            }
            if (report.MaxStars > 0 && total > report.MaxStars)
                total = report.MaxStars;
            return total;
        }

        float PopulateResultsLeftCard(RaceReport report, bool compact, bool animate)
        {
            if (_resultsAnimRoutine != null) { StopCoroutine(_resultsAnimRoutine); _resultsAnimRoutine = null; }

            ClearChildren(_resLeftBody);
            for (int i = 0; i < 3; i++)
            {
                _resStarSlots[i] = null;
                _resStarOn[i] = null;
                _resStarOff[i] = null;
                _resStarNameLabels[i] = null;
                _resStarValLabels[i] = null;
            }

            string levelName = (report.LevelIndex >= 0 && report.LevelIndex < Levels.All.Length)
                ? Levels.All[report.LevelIndex].Name
                : "Race";

            if (GameDirector.Instance && GameDirector.Instance.Mode==RaceMode.Event &&
                GameDirector.Instance.Rules?.Kind==EventKind.Pass)
                levelName=GameDirector.Instance.Rules.Title;
            int headlinePlace = (report.IsCupRace && report.CupFinished && report.CupResult.Place > 0)
                ? report.CupResult.Place
                : report.PlayerPlace;

            if (_resPlaceLabel != null)
                _resPlaceLabel.text = headlinePlace > 0 ? PlaceWithSuffix(headlinePlace) : "Finish";

            if (_resSubLabel != null)
            {
                if (report.IsCupRace && RaceManager.Instance?.Chase!=null)
                    _resSubLabel.text=RaceManager.Instance.Chase.Verdict+"   "+report.CupName;
                else if (report.IsCupRace && report.CupFinished)
                    _resSubLabel.text = report.CupName;
                else if (report.IsCupRace)
                    _resSubLabel.text = report.CupName + ", Race " + (report.CupRaceIndex + 1)
                        + " of " + report.CupRaceCount;
                else if (report.Mode == RaceMode.Daily)
                    _resSubLabel.text = "Today's race, " + levelName;
                else
                    _resSubLabel.text = levelName;
            }

            float cursorY;
            if (report.IsBattle)
            {
                cursorY = BuildBattleLeftBody(report, compact);
            }
            else
            {
                cursorY = BuildRaceStarsLeftBody(report, compact);
                if (animate)
                    _resultsAnimRoutine = StartCoroutine(AnimateResultStars(report));
                else
                    ApplyResultStarsImmediate(report);
            }

            return BuildLeftModeFooter(report, compact, cursorY);
        }

        void ApplyResultStarsImmediate(RaceReport report)
        {
            for (int i = 0; i < 3; i++)
            {
                bool earned = (report.StarsEarnedMask & (1 << i)) != 0;
                if (_resStarOn[i] != null) _resStarOn[i].enabled = earned;
                if (_resStarOff[i] != null) _resStarOff[i].enabled = !earned;
                if (_resStarNameLabels[i] != null) _resStarNameLabels[i].color = earned ? UiKit.Ink : UiKit.Muted;
                if (_resStarValLabels[i] != null) _resStarValLabels[i].color = earned ? UiKit.GoodText : UiKit.Muted;
            }
        }

        float BuildRaceStarsLeftBody(RaceReport report, bool compact)
        {
            string placeVal = report.PlayerPlace > 0 ? PlaceWithSuffix(report.PlayerPlace) : "DNF";
            string timeVal = report.PlayerFinished ? UiKit.Clock(report.PlayerTime) : "No finish";
            string stuntVal = UiKit.Number(report.StuntScore);

            string[] goalTitles =
            {
                "Win the race",
                "Beat " + FormatTargetShort(report.Goal.TargetTime),
                "Stunts " + UiKit.Number(report.Goal.TargetStunts)
            };
            string[] goalValues = { placeVal, timeVal, stuntVal };

            float rowH = compact ? 42f : 48f;
            float rowStep = compact ? 46f : 58f;
            float starSize = compact ? 38f : 42f;
            int fontSize = compact ? 20 : 22;

            for (int i = 0; i < 3; i++)
            {
                float topY = -(i * rowStep);
                var row = UIFactory.Rect("GoalRow" + i, _resLeftBody, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, topY - rowH), new Vector2(0f, topY));

                var starSlot = UIFactory.Rect("Star", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                starSlot.pivot = new Vector2(0.5f, 0.5f);
                starSlot.anchoredPosition = new Vector2(starSize * 0.5f + 1f, 0f);
                starSlot.sizeDelta = new Vector2(starSize, starSize);

                var offRt = UIFactory.Rect("Off", starSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var offImg = UiKit.Star(offRt, false);

                var onRt = UIFactory.Rect("On", starSlot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var onImg = UiKit.Star(onRt, true);
                onImg.enabled = false;

                var titleRt = UIFactory.Rect("Title", row, new Vector2(0f, 0f), new Vector2(0.66f, 1f),
                    new Vector2(starSize + 12f, 0f), Vector2.zero);
                var titleLbl = UiKit.Label("Text", titleRt, goalTitles[i], fontSize, UiKit.Muted, TextAnchor.MiddleLeft);

                var valRt = UIFactory.Rect("Val", row, new Vector2(0.62f, 0f), new Vector2(1f, 1f),
                    Vector2.zero, Vector2.zero);
                var valLbl = UiKit.Label("Text", valRt, goalValues[i], fontSize, UiKit.Muted, TextAnchor.MiddleRight);

                _resStarSlots[i] = starSlot;
                _resStarOn[i] = onImg;
                _resStarOff[i] = offImg;
                _resStarNameLabels[i] = titleLbl;
                _resStarValLabels[i] = valLbl;
            }

            return 2f * rowStep + rowH;
        }

        float BuildBattleLeftBody(RaceReport report, bool compact)
        {
            var pill = UIFactory.Rect("BattleTag", _resLeftBody, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            pill.pivot = new Vector2(0f, 1f);
            pill.anchoredPosition = Vector2.zero;
            pill.sizeDelta = new Vector2(174f, 40f);
            UiKit.Plate(pill, UiKit.Red, 14f, false);
            UiKit.Label("Text", pill, "Battle arena", 20, UiKit.White, TextAnchor.MiddleCenter);

            string summary = report.PlayerPlace == 1
                ? "Last one standing!"
                : "Finished " + PlaceWithSuffix(report.PlayerPlace) + " in the arena";
            var sumRt = UIFactory.Rect("Summary", _resLeftBody, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, compact ? -86f : -94f), new Vector2(0f, compact ? -48f : -52f));
            UiKit.Label("Text", sumRt, summary, compact ? 20 : 22, UiKit.Ink, TextAnchor.MiddleLeft);

            var timeRt = UIFactory.Rect("Time", _resLeftBody, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, compact ? -122f : -134f), new Vector2(0f, compact ? -90f : -98f));
            UiKit.Label("Text", timeRt, "Time " + UiKit.Clock(report.PlayerTime), 20, UiKit.Muted,
                TextAnchor.MiddleLeft, true);

            float usedY = compact ? 122f : 134f;
            if (report.UnlockedNextLevel)
            {
                float topU = compact ? -126f : -138f;
                float botU = compact ? -158f : -172f;
                var unlRt = UIFactory.Rect("Unlocked", _resLeftBody, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, botU), new Vector2(0f, topU));
                UiKit.Label("Text", unlRt, "Next level unlocked!", 20, UiKit.GoodText, TextAnchor.MiddleLeft);
                usedY = -botU;
            }
            return usedY;
        }

        RectTransform CreateLeftFooterBox(string name, float height, bool topDown, float yPos)
        {
            if (topDown)
            {
                return UIFactory.Rect(name, _resLeftBody, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, -(yPos + height)), new Vector2(0f, -yPos));
            }
            return UIFactory.Rect(name, _resLeftBody, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, yPos), new Vector2(0f, yPos + height));
        }

        float BuildLeftModeFooter(RaceReport report, bool compact, float cursorY)
        {
            // Mode-specific banner (Daily outcome, Cup trophy, or Rival duel).
            float bottomOffset = report.IsBattle ? 6f : 38f;

            if (report.HasDailyEvaluation)
            {
                if (compact) cursorY += 10f;
                BuildDailyBanner(report, compact, compact ? cursorY : bottomOffset);
                if (compact) cursorY += 94f;
            }
            else if (report.IsCupRace && report.CupFinished)
            {
                if (compact) cursorY += 10f;
                BuildCupTrophyBanner(report, compact, compact ? cursorY : bottomOffset);
                if (compact) cursorY += 84f;
            }
            else if (report.HasDuel)
            {
                float duelH = compact ? 48f : 54f;
                if (compact) cursorY += 10f;
                BuildDuelBanner(report, compact, compact ? cursorY : bottomOffset, duelH);
                if (compact) cursorY += duelH;
            }

            // Total campaign stars line tucked cleanly at the bottom of the left card.
            if (!report.IsBattle)
            {
                float footH = compact ? 28f : 30f;
                if (compact) cursorY += 10f;
                var footRt = CreateLeftFooterBox("StarsFooter", footH, compact, compact ? cursorY : 0f);
                if (compact) cursorY += footH;

                var sIconRt = UIFactory.Rect("Star", footRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                sIconRt.pivot = new Vector2(0f, 0.5f);
                sIconRt.sizeDelta = new Vector2(22f, 22f);
                UiKit.Star(sIconRt, true);

                int shownTotal = ResolveDisplayedTotalStars(report);
                string starLine = "Stars " + UiKit.Number(shownTotal) + " / " + UiKit.Number(report.MaxStars);
                if (report.StarsNewCount > 0)
                    starLine += " (+" + UiKit.Number(report.StarsNewCount) + " new)";
                var sTextRt = UIFactory.Rect("TextHolder", footRt, new Vector2(0f, 0f), new Vector2(1f, 1f),
                    new Vector2(30f, 0f), Vector2.zero);
                UiKit.Label("Text", sTextRt, starLine, 18, UiKit.Muted, TextAnchor.MiddleLeft, true);
            }

            return cursorY;
        }

        void BuildDailyBanner(RaceReport report, bool topDown, float yPos)
        {
            DailyEvaluation eval = report.DailyEvaluation;
            bool ok = eval.GoalMet;
            Color bg = ok ? UiKit.RowYou : UiKit.Row;

            var box = CreateLeftFooterBox("DailyBox", 94f, topDown, yPos);
            UiKit.Plate(box, bg, 16f, false);

            string headline;
            Color headCol;
            if (eval.NewlyClaimed)
            {
                headline = "Done, +" + UiKit.Number(eval.RewardPoints);
                headCol = UiKit.GoodText;
            }
            else if (eval.GoalMet && eval.AlreadyClaimed)
            {
                headline = "Done today";
                headCol = UiKit.GoodText;
            }
            else
            {
                headline = DailyMissingReason(report);
                headCol = UiKit.Red;
            }

            var topRt = UIFactory.Rect("Top", box, new Vector2(0f, 0.52f), new Vector2(1f, 0.94f),
                new Vector2(14f, 0f), new Vector2(-14f, 0f));
            UiKit.Label("Text", topRt, headline, 22, headCol, TextAnchor.MiddleLeft);

            string sub = eval.NewlyClaimed && eval.Streak > 1
                ? eval.Streak + " day streak"
                : report.DailyChallenge.CardText;
            var botRt = UIFactory.Rect("Sub", box, new Vector2(0f, 0.06f), new Vector2(1f, 0.54f),
                new Vector2(14f, 0f), new Vector2(-14f, 0f));
            var subLbl = UiKit.Label("Text", botRt, sub, 18, UiKit.Muted, TextAnchor.UpperLeft, true);
            subLbl.horizontalOverflow = HorizontalWrapMode.Wrap;
            subLbl.lineSpacing = 0.78f;
        }

        static string DailyMissingReason(RaceReport report)
        {
            DailyChallengeInfo info = report.DailyChallenge;
            if (!report.PlayerFinished) return "Did not finish";

            switch (info.Goal)
            {
                case DailyGoalKind.TopTwoNoPowerUps:
                    if (report.PlayerPlace > 2)
                        return "Need top 2, got " + PlaceWithSuffix(report.PlayerPlace);
                    return "Used a power-up";

                case DailyGoalKind.CollectCoins:
                    return "Got " + report.CoinsCollected + " of " + info.TargetInt + " coins";

                case DailyGoalKind.ReachStuntScore:
                    return "Stunts " + UiKit.Number(report.StuntScore) + " of " + UiKit.Number(info.TargetInt);

                case DailyGoalKind.NoRespawn:
                    return "Had a respawn";

                case DailyGoalKind.BeatTargetTime:
                    return "Need " + FormatTargetShort(info.TargetTime) + ", got " + UiKit.Clock(report.PlayerTime);

                case DailyGoalKind.WinWithFastRival:
                    return "Need 1st, got " + PlaceWithSuffix(report.PlayerPlace);

                default:
                    return "Goal not met";
            }
        }

        void BuildCupTrophyBanner(RaceReport report, bool topDown, float yPos)
        {
            CupFinishResult res = report.CupResult;
            Color bg;
            string trophyLine;
            switch (res.Place)
            {
                case 1: bg = UiKit.Yellow; trophyLine = "Gold trophy!"; break;
                case 2: bg = SilverMedal; trophyLine = "Silver trophy!"; break;
                case 3: bg = BronzeMedal; trophyLine = "Bronze trophy!"; break;
                default: bg = UiKit.Row; trophyLine = PlaceWithSuffix(res.Place) + " overall"; break;
            }

            var box = CreateLeftFooterBox("CupTrophy", 84f, topDown, yPos);
            UiKit.Plate(box, bg, 16f, false);

            var topRt = UIFactory.Rect("Top", box, new Vector2(0f, 0.48f), new Vector2(1f, 0.94f),
                new Vector2(14f, 0f), new Vector2(-14f, 0f));
            UiKit.Label("Text", topRt, trophyLine, 24, UiKit.Ink, TextAnchor.MiddleLeft);

            string detail = "+" + UiKit.Number(res.RewardPoints) + " coins";
            if (res.IsNewTrophy) detail = "New trophy, " + detail;
            var botRt = UIFactory.Rect("Sub", box, new Vector2(0f, 0.08f), new Vector2(1f, 0.50f),
                new Vector2(14f, 0f), new Vector2(-14f, 0f));
            UiKit.Label("Text", botRt, detail, 18, UiKit.Ink, TextAnchor.MiddleLeft, true);
        }

        void BuildDuelBanner(RaceReport report, bool topDown, float yPos, float height)
        {
            string shortName = ShortRiderName(report.DuelRivalId, report.DuelRivalName);
            Color bg = report.DuelWon ? UiKit.RowYou : UiKit.Row;

            var box = CreateLeftFooterBox("DuelResult", height, topDown, yPos);
            UiKit.Plate(box, bg, 14f, false);

            string line = report.DuelWon
                ? "Beat " + shortName + ", +" + UiKit.Number(report.DuelRewardPoints) + " coins"
                : shortName + " finished " + PlaceWithSuffix(report.DuelRivalPlace);
            Color col = report.DuelWon ? UiKit.GoodText : UiKit.Muted;

            var txtRt = UIFactory.Rect("TextHolder", box, Vector2.zero, Vector2.one,
                new Vector2(14f, 4f), new Vector2(-14f, -4f));
            UiKit.Label("Text", txtRt, line, 19, col, TextAnchor.MiddleLeft);
        }

        IEnumerator AnimateResultStars(RaceReport report)
        {
            yield return new WaitForSecondsRealtime(0.28f);

            for (int i = 0; i < 3; i++)
            {
                bool earned = (report.StarsEarnedMask & (1 << i)) != 0;
                if (earned)
                {
                    if (_resStarOn[i] != null) _resStarOn[i].enabled = true;
                    if (_resStarOff[i] != null) _resStarOff[i].enabled = false;
                    if (_resStarNameLabels[i] != null) _resStarNameLabels[i].color = UiKit.Ink;
                    if (_resStarValLabels[i] != null) _resStarValLabels[i].color = UiKit.GoodText;
                    if (_resStarSlots[i] != null) UiKit.Pop(_resStarSlots[i], 0.28f);

                    AudioManager.Play(i == 2 ? SfxId.Lap : SfxId.Coin, Vector3.zero, 0.85f, 1.0f + i * 0.14f);
                }
                else
                {
                    if (_resStarSlots[i] != null) UiKit.Pop(_resStarSlots[i], 0.06f);
                }

                if (i < 2) yield return new WaitForSecondsRealtime(0.26f);
            }

            _resultsAnimRoutine = null;
        }

        // ==============================================================================
        //  RIGHT CARD: ORDER WITH PORTRAITS & GAPS, OR ANIMATED CUP STANDINGS
        // ==============================================================================
        float PopulateResultsRightCard(RaceReport report, bool compact, bool animate)
        {
            if (_cupStandingsRoutine != null) { StopCoroutine(_cupStandingsRoutine); _cupStandingsRoutine = null; }
            ClearChildren(_resRightBody);

            if (report.IsCupRace && report.CupStandingsAfter.Count > 0)
                return BuildCupStandingsRightBody(report, compact, animate);

            return BuildOrderRightBody(report, compact);
        }

        float BuildOrderRightBody(RaceReport report, bool compact)
        {
            float leaderTime = 0f;
            for (int i = 0; i < report.Order.Count; i++)
            {
                if (report.Order[i].Time > 0.001f)
                {
                    leaderTime = report.Order[i].Time;
                    break;
                }
            }

            int count = Mathf.Min(5, report.Order.Count);
            float rowH = compact ? 68f : 82f;
            float gap = compact ? 8f : 10f;
            float picDim = compact ? 50f : 56f;
            float nameLeft = compact ? 104f : 114f;

            for (int i = 0; i < count; i++)
            {
                RaceFinishEntry entry = report.Order[i];
                float topY = -(i * (rowH + gap));

                var row = UIFactory.Rect("OrderRow" + i, _resRightBody, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, topY - rowH), new Vector2(0f, topY));
                var bgImg = row.gameObject.AddComponent<Image>();
                bgImg.sprite = UiSprites.HudPlateFill();
                bgImg.type = Image.Type.Sliced;
                bgImg.color = entry.IsPlayer ? UiKit.RowYou : UiKit.Row;
                bgImg.raycastTarget = false;

                var rankRt = UIFactory.Rect("Rank", row, new Vector2(0f, 0f), new Vector2(0f, 1f),
                    new Vector2(10f, 0f), new Vector2(40f, 0f));
                UiKit.Label("Text", rankRt, CachedInt(entry.Place > 0 ? entry.Place : i + 1), 26, UiKit.Ink,
                    TextAnchor.MiddleCenter);

                var picRt = UIFactory.Rect("Portrait", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                picRt.pivot = new Vector2(0f, 0.5f);
                picRt.anchoredPosition = new Vector2(44f, 0f);
                picRt.sizeDelta = new Vector2(picDim, picDim);
                BuildPortraitThumb(picRt, entry.RiderId, Palette.BodyColor(entry.PaintIndex), entry.Name);

                string dispName = entry.IsPlayer ? "You" : ShortRiderName(entry.RiderId, entry.Name);
                var nameRt = UIFactory.Rect("Name", row, new Vector2(0f, 0f), new Vector2(0.60f, 1f),
                    new Vector2(nameLeft, 0f), Vector2.zero);
                UiKit.Label("Text", nameRt, dispName, compact ? 24 : 26, UiKit.Ink, TextAnchor.MiddleLeft);

                string timeStr;
                if (report.IsBattle)
                {
                    timeStr = entry.Place == 1 ? "Winner"
                        : (entry.Time > 0.001f ? UiKit.Clock(entry.Time) : "Out");
                }
                else if (i == 0 || leaderTime <= 0.001f || entry.Time <= 0.001f)
                {
                    timeStr = entry.Time > 0.001f ? UiKit.Clock(entry.Time) : "DNF";
                }
                else
                {
                    timeStr = FormatGap(entry.Time - leaderTime);
                }

                var timeRt = UIFactory.Rect("Time", row, new Vector2(0.60f, 0f), new Vector2(1f, 1f),
                    Vector2.zero, new Vector2(-12f, 0f));
                UiKit.Label("Text", timeRt, timeStr, 22, UiKit.Ink, TextAnchor.MiddleRight);
            }

            return count > 0 ? (count * rowH + (count - 1) * gap) : rowH;
        }

        float BuildCupStandingsRightBody(RaceReport report, bool compact, bool animate)
        {
            float headH = compact ? 36f : 38f;
            float listTop = compact ? 44f : 48f;
            var headRt = UIFactory.Rect("Header", _resRightBody, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(4f, -headH), new Vector2(-4f, 0f));
            UiKit.Label("Title", headRt, "Cup standings", 24, UiKit.Ink, TextAnchor.MiddleLeft);
            UiKit.Label("Race", headRt, "Race " + (report.CupRaceIndex + 1) + " of " + report.CupRaceCount,
                18, UiKit.Muted, TextAnchor.MiddleRight, true);

            var listArea = UIFactory.Rect("StandingsList", _resRightBody, Vector2.zero, Vector2.one,
                new Vector2(0f, 0f), new Vector2(0f, -listTop));

            var after = report.CupStandingsAfter;
            var before = report.CupStandingsBefore;
            int count = Mathf.Min(5, after.Count);
            float rowH = compact ? 66f : 74f;
            float gap = 8f;
            float picDim = compact ? 46f : 50f;
            float nameLeft = compact ? 98f : 104f;

            var animRows = new List<CupAnimRow>(count);

            for (int a = 0; a < count; a++)
            {
                CupStanding stAfter = after[a];
                int beforeIdx = a;
                int beforePts = stAfter.Points;
                int beforePlace = stAfter.Place;

                if (before != null && before.Count > 0)
                {
                    for (int b = 0; b < before.Count; b++)
                    {
                        if (string.Equals(before[b].RacerId, stAfter.RacerId, StringComparison.OrdinalIgnoreCase))
                        {
                            beforeIdx = b;
                            beforePts = before[b].Points;
                            beforePlace = before[b].Place > 0 ? before[b].Place : (b + 1);
                            break;
                        }
                    }
                }
                else
                {
                    int racePlace = stAfter.LastPlace;
                    beforePts = Mathf.Max(0, stAfter.Points - Cups.PointsForPlace(racePlace));
                }

                int deltaPts = Mathf.Max(0, stAfter.Points - beforePts);
                float startY = -(beforeIdx * (rowH + gap));
                float endY = -(a * (rowH + gap));
                int afterPlace = stAfter.Place > 0 ? stAfter.Place : (a + 1);

                var row = UIFactory.Rect("CupRow_" + stAfter.RacerId, listArea, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    Vector2.zero, Vector2.zero);
                row.pivot = new Vector2(0.5f, 1f);
                row.sizeDelta = new Vector2(0f, rowH);
                row.anchoredPosition = new Vector2(0f, animate ? startY : endY);

                var bgImg = row.gameObject.AddComponent<Image>();
                bgImg.sprite = UiSprites.HudPlateFill();
                bgImg.type = Image.Type.Sliced;
                bgImg.color = stAfter.IsPlayer ? UiKit.RowYou : UiKit.Row;
                bgImg.raycastTarget = false;

                var rankRt = UIFactory.Rect("Rank", row, new Vector2(0f, 0f), new Vector2(0f, 1f),
                    new Vector2(8f, 0f), new Vector2(38f, 0f));
                var rankLbl = UiKit.Label("Text", rankRt, CachedInt(animate ? beforePlace : afterPlace), 24, UiKit.Ink,
                    TextAnchor.MiddleCenter);

                var picRt = UIFactory.Rect("Portrait", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                picRt.pivot = new Vector2(0f, 0.5f);
                picRt.anchoredPosition = new Vector2(44f, 0f);
                picRt.sizeDelta = new Vector2(picDim, picDim);
                RivalProfile prof = RivalProfiles.For(stAfter.RacerId);
                BuildPortraitThumb(picRt, stAfter.RacerId, prof.Color, prof.DisplayName);

                string dispName = stAfter.IsPlayer ? "You" : ShortRiderName(stAfter.RacerId, prof.DisplayName);
                var nameRt = UIFactory.Rect("Name", row, new Vector2(0f, 0f), new Vector2(0.58f, 1f),
                    new Vector2(nameLeft, 0f), Vector2.zero);
                UiKit.Label("Text", nameRt, dispName, 24, UiKit.Ink, TextAnchor.MiddleLeft);

                var deltaRt = UIFactory.Rect("Delta", row, new Vector2(0.58f, 0f), new Vector2(0.78f, 1f),
                    Vector2.zero, Vector2.zero);
                var deltaLbl = UiKit.Label("Text", deltaRt, deltaPts > 0 ? "+" + deltaPts : "", 20, UiKit.GoodText,
                    TextAnchor.MiddleRight);
                deltaLbl.enabled = !animate && deltaPts > 0;

                var ptsRt = UIFactory.Rect("Pts", row, new Vector2(0.78f, 0f), new Vector2(1f, 1f),
                    Vector2.zero, new Vector2(-12f, 0f));
                var ptsLbl = UiKit.Label("Text", ptsRt, CachedInt(animate ? beforePts : stAfter.Points), 26, UiKit.Ink,
                    TextAnchor.MiddleRight);

                animRows.Add(new CupAnimRow
                {
                    RiderId = stAfter.RacerId,
                    Rect = row,
                    RankLabel = rankLbl,
                    DeltaLabel = deltaLbl,
                    PointsLabel = ptsLbl,
                    BeforePoints = beforePts,
                    AfterPoints = stAfter.Points,
                    DeltaPoints = deltaPts,
                    StartY = startY,
                    EndY = endY,
                    BeforePlace = beforePlace,
                    AfterPlace = afterPlace
                });
            }

            if (animate)
                _cupStandingsRoutine = StartCoroutine(AnimateCupStandings(animRows));

            return listTop + (count > 0 ? (count * rowH + (count - 1) * gap) : rowH);
        }

        IEnumerator AnimateCupStandings(List<CupAnimRow> rows)
        {
            yield return new WaitForSecondsRealtime(0.35f);

            // Phase 1: reveal "+10 / +8 / ..." points earned in this race and count totals up.
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].DeltaLabel != null && rows[i].DeltaPoints > 0)
                    rows[i].DeltaLabel.enabled = true;
            }

            float countDur = 0.55f;
            float elapsed = 0f;
            while (elapsed < countDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / countDur);
                float ease = 1f - (1f - u) * (1f - u);
                for (int i = 0; i < rows.Count; i++)
                {
                    int val = Mathf.RoundToInt(Mathf.Lerp(rows[i].BeforePoints, rows[i].AfterPoints, ease));
                    if (rows[i].PointsLabel != null)
                        rows[i].PointsLabel.text = CachedInt(val);
                }
                yield return null;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].PointsLabel != null)
                    rows[i].PointsLabel.text = CachedInt(rows[i].AfterPoints);
            }

            yield return new WaitForSecondsRealtime(0.18f);

            // Phase 2: smoothly slide rows vertically as places change.
            bool anyMoved = false;
            for (int i = 0; i < rows.Count; i++)
                if (Mathf.Abs(rows[i].StartY - rows[i].EndY) > 0.5f) { anyMoved = true; break; }

            if (anyMoved)
            {
                float moveDur = 0.48f;
                elapsed = 0f;
                while (elapsed < moveDur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(elapsed / moveDur);
                    float ease = u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) * 0.5f;
                    for (int i = 0; i < rows.Count; i++)
                    {
                        if (rows[i].Rect != null)
                            rows[i].Rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(rows[i].StartY, rows[i].EndY, ease));
                    }
                    yield return null;
                }
            }

            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Rect != null)
                    rows[i].Rect.anchoredPosition = new Vector2(0f, rows[i].EndY);
                if (rows[i].RankLabel != null)
                    rows[i].RankLabel.text = CachedInt(rows[i].AfterPlace);
                if (rows[i].AfterPlace < rows[i].BeforePlace && rows[i].Rect != null)
                    UiKit.Pop(rows[i].Rect, 0.08f);
            }

            _cupStandingsRoutine = null;
        }

        static void BuildPortraitThumb(RectTransform rt, string riderId, Color fallbackColor, string fallbackName)
        {
            Texture tex = UiKit.Portrait(riderId);
            if (tex != null)
            {
                UiKit.Picture(rt, tex, 12f);
                return;
            }

            UiKit.Plate(rt, fallbackColor, 12f, false);
            string sn = ShortRiderName(riderId, fallbackName);
            string initial = sn.Length > 0 ? sn.Substring(0, 1) : "R";
            UiKit.Label("Initial", rt, initial, 28, UiKit.White, TextAnchor.MiddleCenter);
        }

        // ==============================================================================
        //  BOTTOM-RIGHT BUTTONS
        // ==============================================================================
        float PopulateResultsButtons(RaceReport report)
        {
            ClearChildren(_resButtonsRoot);

            const float btnH = 90f;
            const float gap = 14f;
            float cursorRight = 0f;

            if (report.IsCupRace && report.CupFinished)
            {
                // Cup final: Menu (primary yellow) + Cups (white).
                cursorRight = AddActionButton("Menu", 184f, btnH, cursorRight, UiKit.Yellow, UiKit.Ink, 34,
                    () => { if (OnBackToMenu != null) OnBackToMenu(); });
                cursorRight += gap;
                cursorRight = AddActionButton("Cups", 156f, btnH, cursorRight, UiKit.White, UiKit.Ink, 32,
                    () =>
                    {
                        if (OnGoToCups != null) OnGoToCups();
                        else ShowCups();
                    });
            }
            else if (report.IsCupRace)
            {
                // Mid-cup race: "Race 2"/"Race 3"/"Race 4" (primary yellow) + Menu (white).
                string nextCupLabel = "Race " + (report.CupRaceIndex + 2);
                cursorRight = AddActionButton(nextCupLabel, 220f, btnH, cursorRight, UiKit.Yellow, UiKit.Ink, 36,
                    () => { if (OnNextLevel != null) OnNextLevel(); });
                cursorRight += gap;
                cursorRight = AddActionButton("Menu", 138f, btnH, cursorRight, UiKit.White, UiKit.Ink, 30,
                    () => { if (OnBackToMenu != null) OnBackToMenu(); });
            }
            else
            {
                // Single race / Battle / Daily: Next level (if open & not daily), Race again, Menu.
                bool showNext = report.CanAdvanceLevel && report.Mode != RaceMode.Daily;
                if (showNext)
                {
                    cursorRight = AddActionButton("Next level", 214f, btnH, cursorRight, UiKit.Yellow, UiKit.Ink, 32,
                        () => { if (OnNextLevel != null) OnNextLevel(); });
                    cursorRight += gap;
                }

                Color againFill = showNext ? UiKit.White : UiKit.Yellow;
                cursorRight = AddActionButton("Race again", 188f, btnH, cursorRight, againFill, UiKit.Ink, 28,
                    () => { if (OnRestart != null) OnRestart(); });
                cursorRight += gap;

                cursorRight = AddActionButton("Menu", 124f, btnH, cursorRight, UiKit.White, UiKit.Ink, 28,
                    () => { if (OnBackToMenu != null) OnBackToMenu(); });
            }

            _resButtonsRoot.sizeDelta = new Vector2(cursorRight, btnH);
            return cursorRight;
        }

        float AddActionButton(string caption, float width, float height, float rightOffset,
                              Color fill, Color textColor, int fontSize, Action onClick)
        {
            var rt = UIFactory.Rect("Btn_" + caption, _resButtonsRoot, new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-rightOffset, 0f);
            rt.sizeDelta = new Vector2(width, height);
            UiKit.PlateButton(rt, caption, fontSize, fill, textColor, onClick);
            return rightOffset + width;
        }

        // ==============================================================================
        //  BOTTOM COINS BREAKDOWN BAR (ONLY NON-ZERO LINES + COUNT-UP)
        // ==============================================================================
        void PopulateResultsCoinsBar(RaceReport report, float buttonsWidth, bool animate)
        {
            if (_coinsCountRoutine != null) { StopCoroutine(_coinsCountRoutine); _coinsCountRoutine = null; }
            ClearChildren(_resBreakdownRow);

            // Resize coins bar so it always fits cleanly beside the bottom-right buttons at 1280 & 1600 wide.
            _resCoinsBar.offsetMin = new Vector2(24f, 26f);
            _resCoinsBar.offsetMax = new Vector2(-(buttonsWidth + 44f), 144f);

            var entries = new List<KeyValuePair<string, int>>(7);
            RacePointsBreakdown pts = report.Points;

            if (pts.Place > 0)
            {
                string placeCap = report.PlayerPlace > 0 ? PlaceWithSuffix(report.PlayerPlace) + " place" : "Place";
                entries.Add(new KeyValuePair<string, int>(placeCap, pts.Place));
            }
            if (pts.Coins > 0)
                entries.Add(new KeyValuePair<string, int>("Coins", pts.Coins));
            if (pts.Duel > 0)
                entries.Add(new KeyValuePair<string, int>("Beat " + ShortRiderName(report.DuelRivalId, report.DuelRivalName), pts.Duel));
            if (pts.Unlock > 0)
                entries.Add(new KeyValuePair<string, int>("New level", pts.Unlock));
            if (pts.Stars > 0)
                entries.Add(new KeyValuePair<string, int>("Stars", pts.Stars));
            if (pts.Daily > 0)
                entries.Add(new KeyValuePair<string, int>("Today's race", pts.Daily));
            if (pts.Cup > 0)
                entries.Add(new KeyValuePair<string, int>("Cup prize", pts.Cup));

            int count = entries.Count;
            if (count >= 5)
            {
                // Shorten captions slightly when 5+ lines are non-zero so 18-unit text never clips.
                for (int i = 0; i < count; i++)
                {
                    string k = entries[i].Key;
                    if (k.EndsWith(" place", StringComparison.Ordinal))
                        k = k.Substring(0, k.Length - 6);
                    else if (k.StartsWith("Beat ", StringComparison.Ordinal))
                        k = k.Substring(5);
                    else if (k == "New level")
                        k = "Unlock";
                    else if (k == "Today's race")
                        k = "Daily";
                    else if (k == "Cup prize")
                        k = "Cup";
                    entries[i] = new KeyValuePair<string, int>(k, entries[i].Value);
                }
            }

            int numSize = count >= 5 ? 26 : (count == 4 ? 30 : 34);

            for (int i = 0; i < count; i++)
            {
                float x0 = i / (float)count;
                float x1 = (i + 1) / (float)count;
                var colRt = UIFactory.Rect("Item" + i, _resBreakdownRow, new Vector2(x0, 0f), new Vector2(x1, 1f),
                    Vector2.zero, new Vector2(-6f, 0f));

                var numRt = UIFactory.Rect("Val", colRt, new Vector2(0f, 0.42f), new Vector2(1f, 1f),
                    Vector2.zero, Vector2.zero);
                var numLbl = UiKit.Label("Text", numRt, UiKit.Number(entries[i].Value), numSize, UiKit.White,
                    TextAnchor.MiddleLeft);
                numLbl.resizeTextForBestFit = true;
                numLbl.resizeTextMinSize = 18;
                numLbl.resizeTextMaxSize = numSize;

                var capRt = UIFactory.Rect("Cap", colRt, new Vector2(0f, 0f), new Vector2(1f, 0.44f),
                    Vector2.zero, Vector2.zero);
                UiKit.Label("Text", capRt, entries[i].Key, 18, BreakdownCaptionCol,
                    TextAnchor.MiddleLeft, true);
            }

            if (_resTotalCoinsLabel != null)
                _resTotalCoinsLabel.text = animate ? "+0" : ("+" + UiKit.Number(pts.Total));
            if (animate)
                _coinsCountRoutine = StartCoroutine(AnimateCoinsTotal(pts.Total));
        }

        IEnumerator AnimateCoinsTotal(int total)
        {
            if (_resTotalCoinsLabel == null) yield break;
            if (total <= 0)
            {
                _resTotalCoinsLabel.text = "+0";
                _coinsCountRoutine = null;
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.18f);

            const float duration = 0.80f;
            float elapsed = 0f;
            int lastShown = -1;
            float nextTickAt = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                int val = Mathf.RoundToInt(total * ease);
                if (val != lastShown)
                {
                    lastShown = val;
                    _resTotalCoinsLabel.text = "+" + UiKit.Number(val);
                    if (elapsed >= nextTickAt)
                    {
                        nextTickAt = elapsed + 0.11f;
                        AudioManager.Play(SfxId.Coin, Vector3.zero, 0.25f, 0.95f + u * 0.25f);
                    }
                }
                yield return null;
            }

            _resTotalCoinsLabel.text = "+" + UiKit.Number(total);
            UiKit.Pop(_resTotalCoinsLabel.transform, 0.16f);
            _coinsCountRoutine = null;
        }
    }
}
