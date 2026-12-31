using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        // ---- Garage screen state & widgets ---------------------------------------------
        RectTransform _garageRoot;
        UiSlideGroup _garageSlide;
        RectTransform _garageBackRt;
        RectTransform _garageTitleRt;
        RectTransform _garageCoinsPillRt;
        Text _garageCoinsLabel;

        RectTransform _garageTabsRt;
        RectTransform[] _garageTabRts;
        Image[] _garageTabFills;
        Text[] _garageTabLabels;

        RectTransform _garageRidersRt;
        RectTransform[] _garageRiderRts;
        RawImage[] _garageRiderRaws;
        Image[] _garageRiderFallbackBgs;
        Text[] _garageRiderFallbackTexts;
        Image[] _garageRiderSelYellow;
        Image[] _garageRiderSelInk;
        RectTransform[] _garageRiderLockBadges;
        Text[] _garageRiderLockLabels;

        RectTransform _garageRiderNameRt;
        Text _garageRiderNameLabel;
        RectTransform _garageNoteRt;
        Image _garageNoteBg;
        Text _garageNoteLabel;
        float _garageNoteTimer;

        RectTransform _garagePaintBarRt;
        RectTransform[] _garagePaintRts;
        Image[] _garagePaintFills;
        Image[] _garagePaintSelRings;
        Text[] _garagePaintPriceLabels;

        RectTransform _garageUpgradesRt;
        RectTransform[] _garageUpgCardRts;
        Text[] _garageUpgNameLabels;
        Text[] _garageUpgDescLabels;
        Image[,] _garageUpgPips;
        RectTransform[] _garageUpgBuyRts;
        Text[] _garageUpgPriceLabels;
        Text[] _garageUpgFullLabels;

        VehicleFamily _garageFamily = VehicleFamily.Car;

        // Coin count-down animation state (zero allocations)
        bool _coinAnimActive;
        float _coinAnimFrom;
        float _coinAnimTo;
        float _coinAnimElapsed;
        int _coinAnimLastShown = -1;
        const float CoinAnimDuration = 0.36f;

        static readonly VehicleFamily[] GarageFamilies =
        {
            VehicleFamily.Car,
            VehicleFamily.Bike,
            VehicleFamily.Boat,
            VehicleFamily.Plane,
            VehicleFamily.Tank
        };

        static readonly UpgradeKind[] GarageKinds =
        {
            UpgradeKind.Engine,
            UpgradeKind.Tyres,
            UpgradeKind.Springs,
            UpgradeKind.Body
        };

        static string GarageUpgradeSummary(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Engine:  return "More punch and top speed";
                case UpgradeKind.Tyres:   return "Sharper, tighter corners";
                case UpgradeKind.Springs: return "Softer landings, more boost";
                case UpgradeKind.Body:    return "Shrugs off knocks";
                default:                  return "";
            }
        }

        static VehicleType RepresentativeVehicle(VehicleFamily family)
        {
            switch (family)
            {
                case VehicleFamily.Bike:  return VehicleType.Bike;
                case VehicleFamily.Boat:  return VehicleType.Boat;
                case VehicleFamily.Plane: return VehicleType.Plane;
                case VehicleFamily.Tank:  return VehicleType.Tank;
                default:                  return VehicleType.Car;
            }
        }

        // ================================================================================
        //  BUILD
        // ================================================================================

        void BuildGarageScreen()
        {
            _garageRoot = UiKit.Stretch("GarageScreen", _root);
            _garageSlide = _garageRoot.gameObject.AddComponent<UiSlideGroup>();

            BuildStageDragCatcher(_garageRoot);

            BuildTopBackAndTitle(_garageRoot, "Garage", ShowMenu, out _garageBackRt, out _garageTitleRt);
            _garageCoinsPillRt = BuildCoinPill(_garageRoot, new Vector2(1f, 1f), 32f, 28f, 170f, out _garageCoinsLabel);

            BuildGarageVehicleTabs();
            BuildGarageRiders();
            BuildGaragePaintBar();
            BuildGarageVehiclePlate();
            BuildGarageUpgrades();
            BuildMachineStats();

            _garageSlide.Clear();
            _garageSlide.Add(_garageBackRt, new Vector2(-100f, 0f));
            _garageSlide.Add(_garageTitleRt, new Vector2(-100f, 0f));
            _garageSlide.Add(_garageTabsRt, new Vector2(0f, 90f));
            _garageSlide.Add(_garageCoinsPillRt, new Vector2(0f, 90f));
            _garageSlide.Add(_garageRidersRt, new Vector2(-140f, 0f));
            _garageSlide.Add(_garageRiderNameRt, new Vector2(-100f, 0f));
            _garageSlide.Add(_garagePaintBarRt, new Vector2(0f, -120f));
            _garageSlide.Add(_vehiclePlateRt, new Vector2(0f, -120f));
            _garageSlide.Add(_statsPanel, new Vector2(150f, 0f));
            _garageSlide.Add(_garageUpgradesRt, new Vector2(150f, 0f));
            _garageSlide.Add(_garageUpgCaptionRt, new Vector2(150f, 0f));
        }

        void BuildGarageVehicleTabs()
        {
            _garageTabsRt = UiKit.Box("VehicleTabs", _garageRoot, new Vector2(0.5f, 1f), 0f, 22f, 576f, 68f);
            UiKit.SolidRect(_garageTabsRt, UiKit.Ink, 34f);

            int count = GarageFamilies.Length;
            _garageTabRts = new RectTransform[count];
            _garageTabFills = new Image[count];
            _garageTabLabels = new Text[count];

            for (int i = 0; i < count; i++)
            {
                VehicleFamily fam = GarageFamilies[i];
                var rt = UiKit.Box("Tab_" + fam, _garageTabsRt, new Vector2(0f, 0.5f), 6f + i * 112f, 0f, 110f, 64f);

                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;

                var fillRt = UiKit.Stretch("Fill", rt, 0f, 4f, 0f, 4f);
                var fillImg = UiKit.SolidRect(fillRt, Color.clear, 28f);

                var lbl = UiKit.Label("Text", rt, Upgrades.FamilyName(fam), 26, UiKit.White, TextAnchor.MiddleCenter, false);

                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Play(SfxId.Click);
                    PickGarageFamily(fam);
                });

                _garageTabRts[i] = rt;
                _garageTabFills[i] = fillImg;
                _garageTabLabels[i] = lbl;
            }
        }

        void BuildGarageRiders()
        {
            int count = RiderCatalog.All.Length;
            _garageRidersRt = UiKit.Box("Riders", _garageRoot, new Vector2(0f, 1f), 32f, 116f, 112f, count * 116f);

            _garageRiderRts = new RectTransform[count];
            _garageRiderRaws = new RawImage[count];
            _garageRiderFallbackBgs = new Image[count];
            _garageRiderFallbackTexts = new Text[count];
            _garageRiderSelYellow = new Image[count];
            _garageRiderSelInk = new Image[count];
            _garageRiderLockBadges = new RectTransform[count];
            _garageRiderLockLabels = new Text[count];

            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var rt = UiKit.Box("Rider_" + i, _garageRidersRt, new Vector2(0f, 1f), 0f, i * 116f, 104f, 104f);

                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;

                RawImage raw;
                Image fbBg;
                Text fbTxt;
                BuildPortraitThumb(rt, 22f, out raw, out fbBg, out fbTxt);

                // Thick yellow selection frame + ink outer outline (matches ui_garage.jpg).
                Image selYellow = UiKit.AddOutlineOverlay(rt, 23f, 7f, UiKit.Yellow, 2f, "SelYellow");
                Image selInk = UiKit.AddOutlineOverlay(rt, 26f, 4f, UiKit.Ink, 5f, "SelInk");
                selYellow.gameObject.SetActive(false);
                selInk.gameObject.SetActive(false);

                // Star-cost lock badge sitting cleanly along the bottom of locked portraits.
                var badgeRt = UiKit.Box("LockBadge", rt, new Vector2(0.5f, 0f), 0f, 6f, 76f, 30f);
                UiKit.SolidRect(badgeRt, UiKit.Ink, 15f);
                var badgeStar = UiKit.Box("Star", badgeRt, new Vector2(0f, 0.5f), 10f, 0f, 18f, 18f);
                UiKit.Star(badgeStar, true);
                var badgeTxtRt = UiKit.Stretch("Val", badgeRt, 30f, 1f, 6f, 1f);
                var badgeLbl = UiKit.Label("Text", badgeTxtRt, "12", 19, UiKit.White, TextAnchor.MiddleCenter, false);
                badgeRt.gameObject.SetActive(false);

                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Play(SfxId.Click);
                    PickGarageRider(idx);
                });

                _garageRiderRts[i] = rt;
                _garageRiderRaws[i] = raw;
                _garageRiderFallbackBgs[i] = fbBg;
                _garageRiderFallbackTexts[i] = fbTxt;
                _garageRiderSelYellow[i] = selYellow;
                _garageRiderSelInk[i] = selInk;
                _garageRiderLockBadges[i] = badgeRt;
                _garageRiderLockLabels[i] = badgeLbl;
            }

            // Rider display name beside the top portrait.
            _garageRiderNameRt = UiKit.Box("RiderName", _garageRoot, new Vector2(0f, 1f), 156f, 124f, 300f, 54f);
            _garageRiderNameLabel = UiKit.Title("Text", _garageRiderNameRt, "Layla", 42, UiKit.White);

            // Temporary feedback pill (locked rider hint or missing coins message).
            _garageNoteRt = UiKit.Box("FeedbackNote", _garageRoot, new Vector2(0f, 1f), 156f, 184f, 330f, 46f);
            _garageNoteBg = UiKit.Plate(_garageNoteRt, UiKit.Ink, 16f, false);
            var noteTxtRt = UiKit.Stretch("TextHost", _garageNoteRt.Find("Body"), 16f, 2f, 16f, 2f);
            _garageNoteLabel = UiKit.Label("Text", noteTxtRt, "", 20, UiKit.White, TextAnchor.MiddleLeft, true);
            _garageNoteRt.gameObject.SetActive(false);
        }

        void BuildGaragePaintBar()
        {
            int count = Palette.CarBody.Length;
            _garagePaintBarRt = UiKit.Box("PaintBar", _garageRoot, new Vector2(0.5f, 0f), 0f, GarageBarY, 560f, GarageBarH);
            UiKit.Plate(_garagePaintBarRt, UiKit.White, 22f, true);
            var body = _garagePaintBarRt.Find("Body") as RectTransform;

            _garagePaintRts = new RectTransform[count];
            _garagePaintFills = new Image[count];
            _garagePaintSelRings = new Image[count];
            _garagePaintPriceLabels = new Text[count];

            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var rt = UiKit.Box("Paint_" + i, body, new Vector2(0f, 0.5f), 20f + i * 86f, 0f, 68f, 68f);

                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;

                Image selRing = UiKit.AddOutlineOverlay(rt, 44f, 6f, UiKit.Yellow, 5f, "SelRing");
                selRing.gameObject.SetActive(false);

                Image fill = UiKit.Plate(rt, Palette.BodyColor(i), 39f, false);
                var priceLbl = UiKit.Label("Price", rt.Find("Body"), "", 19, UiKit.Ink, TextAnchor.MiddleCenter, false);

                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Play(SfxId.Click);
                    PickGaragePaint(idx);
                });

                _garagePaintRts[i] = rt;
                _garagePaintFills[i] = fill;
                _garagePaintSelRings[i] = selRing;
                _garagePaintPriceLabels[i] = priceLbl;
            }
        }

        void BuildGarageUpgrades()
        {
            int count = GarageKinds.Length;
            _garageUpgradesRt = UiKit.Box("Upgrades", _garageRoot, new Vector2(1f, 1f), 32f, 112f, 424f, 580f);

            _garageUpgCardRts = new RectTransform[count];
            _garageUpgNameLabels = new Text[count];
            _garageUpgDescLabels = new Text[count];
            _garageUpgPips = new Image[count, Upgrades.MaxStep];
            _garageUpgBuyRts = new RectTransform[count];
            _garageUpgPriceLabels = new Text[count];
            _garageUpgFullLabels = new Text[count];

            for (int i = 0; i < count; i++)
            {
                int rowIdx = i;
                UpgradeKind kind = GarageKinds[i];
                var cardRt = UiKit.Box("Upg_" + kind, _garageUpgradesRt, new Vector2(1f, 1f), 0f, i * 146f, 424f, 134f);
                UiKit.Plate(cardRt, UiKit.White, 20f, true);
                var body = cardRt.Find("Body") as RectTransform;

                var nameRt = UiKit.Box("Name", body, new Vector2(0f, 1f), 18f, 10f, 250f, 34f);
                var nameLbl = UiKit.Label("Text", nameRt, "Engine", 30, UiKit.Ink, TextAnchor.MiddleLeft, false);

                var descRt = UiKit.Box("Desc", body, new Vector2(0f, 1f), 18f, 44f, 250f, 42f);
                var descLbl = UiKit.Label("Text", descRt, "", 18, UiKit.DescText, TextAnchor.UpperLeft, true);
                descLbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                descLbl.verticalOverflow = VerticalWrapMode.Overflow;
                descLbl.lineSpacing = 0.78f;

                for (int s = 0; s < Upgrades.MaxStep; s++)
                {
                    var pipRt = UiKit.Box("Pip_" + s, body, new Vector2(0f, 0f), 18f + s * 60f, 16f, 52f, 18f);
                    Image pipFill = UiKit.Plate(pipRt, UiKit.PipOff, 8f, false);
                    _garageUpgPips[i, s] = pipFill;
                }

                // Price buy button vertically centred on the right, fully inside the card (>= 64 touch height).
                var buyRt = UiKit.Box("BuyButton", body, new Vector2(1f, 0.5f), 16f, -3f, 128f, 64f);
                UiKit.PlateButtonWithRadius(buyRt, "", 26, UiKit.Yellow, UiKit.Ink, () =>
                {
                    TryBuyGarageUpgrade(rowIdx);
                }, 18f, true);
                var buyBody = buyRt.Find("Body") as RectTransform;
                var coinRt = UiKit.Box("Coin", buyBody, new Vector2(0f, 0.5f), 14f, 0f, 26f, 26f);
                UiKit.Coin(coinRt);
                var priceTxtRt = UiKit.Stretch("Price", buyBody, 44f, 2f, 10f, 2f);
                var priceLbl = UiKit.Label("Text", priceTxtRt, "150", 25, UiKit.Ink, TextAnchor.MiddleCenter, false);

                var fullRt = UiKit.Box("FullLabel", body, new Vector2(1f, 0.5f), 16f, 0f, 128f, 64f);
                var fullLbl = UiKit.Label("Text", fullRt, "Full", 28, UiKit.GoodText, TextAnchor.MiddleCenter, false);
                fullRt.gameObject.SetActive(false);

                _garageUpgCardRts[i] = cardRt;
                _garageUpgNameLabels[i] = nameLbl;
                _garageUpgDescLabels[i] = descLbl;
                _garageUpgBuyRts[i] = buyRt;
                _garageUpgPriceLabels[i] = priceLbl;
                _garageUpgFullLabels[i] = fullLbl;
            }
        }

        // ================================================================================
        //  OPEN, LAYOUT & UPDATE
        // ================================================================================

        void OpenGarage()
        {
            int next = ResolveNextRaceLevel();
            if (Levels.All != null && next >= 0 && next < Levels.All.Length)
                _garageFamily = Upgrades.FamilyOf(Levels.All[next].Vehicle);
            ShowPickedGarageVehicle();
            _recommendedLevel = Levels.All[Mathf.Clamp(next, 0, Levels.All.Length - 1)];
            _suggested = Recommend(_recommendedLevel);
            SetStats(true);

            _coinAnimActive = false;
            _coinAnimLastShown = Wallet.Points;
            ClearGarageNote();

            RefreshGarageAll();
            ShowStage(GarageStage.Scene.Garage, RepresentativeVehicle(_garageFamily));
        }

        void LayoutGarage(float width, float height)
        {
            bool wide = width >= 1420f;
            float margin = wide ? 32f : 24f;
            float upgW = wide ? 432f : Mathf.Clamp(width * 0.315f, 386f, 408f);

            _garageSlide.SnapToRest();

            _garageBackRt.anchoredPosition = new Vector2(margin, -24f);
            _garageTitleRt.anchoredPosition = new Vector2(margin + 84f, -24f);
            _garageCoinsPillRt.anchoredPosition = new Vector2(-margin, -28f);

            // Fit 5 vehicle tabs cleanly between title and coin pill.
            float tabsW = wide ? 576f : Mathf.Clamp(width - 540f, 470f, 540f);
            float tabPad = 6f;
            float tabW = (tabsW - tabPad * 2f) / GarageFamilies.Length;
            _garageTabsRt.sizeDelta = new Vector2(tabsW, 68f);
            _garageTabsRt.anchoredPosition = new Vector2(wide ? -10f : 12f, -22f);
            for (int i = 0; i < _garageTabRts.Length; i++)
            {
                _garageTabRts[i].sizeDelta = new Vector2(tabW, 64f);
                _garageTabRts[i].anchoredPosition = new Vector2(tabPad + i * tabW, 0f);
            }

            // Left riders column.
            float riderGap = 12f;
            float riderSize = Mathf.Clamp(Mathf.Floor((height - 144f - 4f * riderGap) / 5f), 84f, 104f);
            _garageRidersRt.anchoredPosition = new Vector2(margin, -114f);
            _garageRidersRt.sizeDelta = new Vector2(riderSize + 8f, 5f * riderSize + 4f * riderGap);
            for (int i = 0; i < _garageRiderRts.Length; i++)
            {
                _garageRiderRts[i].sizeDelta = new Vector2(riderSize, riderSize);
                _garageRiderRts[i].anchoredPosition = new Vector2(0f, -i * (riderSize + riderGap));
            }

            float riderRightEdge = margin + riderSize;
            _garageRiderNameRt.anchoredPosition = new Vector2(riderRightEdge + 22f, -120f);
            _statsButton.anchoredPosition = new Vector2(riderRightEdge + 22f, -184f);
            _garageNoteRt.anchoredPosition = new Vector2(riderRightEdge + 22f, -252f);

            // Right upgrade cards column: text + pips end cleanly before the right-hand coin button.
            float cardGap = 12f;
            float cardH = Mathf.Clamp(Mathf.Floor((height - 144f - 3f * cardGap) / 4f), 124f, 136f);
            _garageUpgradesRt.anchoredPosition = new Vector2(-margin, -118f);
            _garageUpgradesRt.sizeDelta = new Vector2(upgW, 4f * cardH + 3f * cardGap);
            _statsPanel.anchoredPosition = _garageUpgradesRt.anchoredPosition;
            _statsPanel.sizeDelta = _garageUpgradesRt.sizeDelta;
            _stylePanel.anchoredPosition = _statsPanel.anchoredPosition;
            _stylePanel.sizeDelta = _statsPanel.sizeDelta;
            float textColW = Mathf.Max(184f, upgW - 18f - 156f);
            float pipGap = 8f;
            float pipW = Mathf.Clamp(Mathf.Floor((textColW - pipGap * 2f) / 3f), 44f, 56f);
            float pipStep = pipW + pipGap;
            for (int i = 0; i < _garageUpgCardRts.Length; i++)
            {
                var cardRt = _garageUpgCardRts[i];
                cardRt.sizeDelta = new Vector2(upgW, cardH);
                cardRt.anchoredPosition = new Vector2(0f, -i * (cardH + cardGap));

                var body = cardRt.Find("Body");
                var nameRt = body.Find("Name") as RectTransform;
                if (nameRt != null) nameRt.sizeDelta = new Vector2(textColW, 34f);
                var descRt = body.Find("Desc") as RectTransform;
                if (descRt != null) descRt.sizeDelta = new Vector2(textColW, 42f);

                for (int s = 0; s < Upgrades.MaxStep; s++)
                {
                    var pipRt = body.Find("Pip_" + s) as RectTransform;
                    if (pipRt != null)
                    {
                        pipRt.sizeDelta = new Vector2(pipW, 18f);
                        pipRt.anchoredPosition = new Vector2(18f + s * pipStep, 16f);
                    }
                }
            }

            // Bottom paint bar centred in the free horizontal corridor between riders and upgrades.
            float freeLeft = riderRightEdge + 20f;
            float freeRight = width - margin - upgW - 20f;
            float freeW = Mathf.Max(320f, freeRight - freeLeft);
            float barW = Mathf.Min(580f, freeW - 12f);
            float barCenterOffset = ((freeLeft + freeRight) * 0.5f) - (width * 0.5f);
            _garagePaintBarRt.sizeDelta = new Vector2(barW, GarageBarH);
            _garagePaintBarRt.anchoredPosition = new Vector2(barCenterOffset, GarageBarY);
            LayoutGarageVehiclePlate(barW, barCenterOffset, margin, upgW);

            LayoutGaragePaintSwatches(barW);

            _garageSlide.UpdateRestPositions();
        }

        void LayoutGaragePaintSwatches(float barW)
        {
            if (_garagePaintRts == null) return;
            int pCount = _garagePaintRts.Length;
            float innerW = barW - 28f;
            float slotStep = innerW / pCount;
            for (int i = 0; i < pCount; i++)
            {
                bool sel = i == _paintIndex;
                float d = sel ? Mathf.Min(78f, slotStep - 6f) : Mathf.Min(66f, slotStep - 10f);
                d = Mathf.Max(64f, d);
                float cx = 14f + slotStep * (i + 0.5f) - d * 0.5f;
                _garagePaintRts[i].sizeDelta = new Vector2(d, d);
                _garagePaintRts[i].anchoredPosition = new Vector2(cx, 0f);
            }
        }

        void UpdateGarage()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (_coinAnimActive)
            {
                _coinAnimElapsed += udt;
                float u = Mathf.Clamp01(_coinAnimElapsed / CoinAnimDuration);
                float ease = 1f - (1f - u) * (1f - u);
                int shown = Mathf.RoundToInt(Mathf.Lerp(_coinAnimFrom, _coinAnimTo, ease));
                if (shown != _coinAnimLastShown)
                {
                    _coinAnimLastShown = shown;
                    if (_garageCoinsLabel != null)
                        _garageCoinsLabel.text = UiKit.Number(shown);
                }
                if (u >= 1f)
                {
                    _coinAnimActive = false;
                    _coinAnimLastShown = Wallet.Points;
                    if (_garageCoinsLabel != null)
                        _garageCoinsLabel.text = UiKit.Number(Wallet.Points);
                }
            }

            if (_garageNoteTimer > 0f)
            {
                _garageNoteTimer -= udt;
                if (_garageNoteTimer <= 0f)
                    ClearGarageNote();
            }
        }

        // ================================================================================
        //  GARAGE ACTIONS & REFRESH
        // ================================================================================

        void PickGarageFamily(VehicleFamily family)
        {
            if (_garageFamily == family) return;
            _garageFamily = family;
            ShowPickedGarageVehicle();
            RefreshGarageTabs();
            RefreshGarageVehicle();
            RefreshGarageUpgrades();
            ShowStage(GarageStage.Scene.Garage, RepresentativeVehicle(_garageFamily));
        }

        void PickGarageRider(int index)
        {
            if (index < 0 || index >= RiderCatalog.All.Length) return;
            RiderInfo info = RiderCatalog.All[index];
            int earned = Stars.Total;
            if (!RiderCatalog.IsUnlocked(info.Id, earned))
            {
                UiKit.Shake(_garageRiderRts[index], 7f);
                int need = Mathf.Max(1, info.StarPrice - earned);
                ShowGarageNote(info.DisplayName + " opens at " + UiKit.Number(info.StarPrice)
                    + " stars, " + UiKit.Number(need) + " more", UiKit.Ink);
                return;
            }

            RiderCatalog.Selected = info.Id;
            UiKit.Pop(_garageRiderRts[index], 0.10f);
            ClearGarageNote();
            RefreshGarageRiders();
            ShowStage(GarageStage.Scene.Garage, RepresentativeVehicle(_garageFamily));
        }

        void PickGaragePaint(int index)
        {
            if (index < 0 || index >= Palette.CarBody.Length) return;

            if (!Garage.Owns(index))
            {
                int price = Garage.Price(index);
                int have = Wallet.Points;
                if (have < price)
                {
                    UiKit.Shake(_garagePaintRts[index], 7f);
                    ShowMissingCoins(price - have);
                    return;
                }

                if (!Garage.TryBuy(index)) return;
                AudioManager.Play(SfxId.Coin);
                StartCoinCountDown(have, Wallet.Points);
                ClearGarageNote();
            }

            if (!IsAutomatedRun()) Livery.Save(_garageMachine, 5, index);
            SavePaintIndex(index);
            UiKit.Pop(_garagePaintRts[index], 0.12f);
            RefreshGarageCoinsLeft();
            LayoutGaragePaintSwatches(_garagePaintBarRt.sizeDelta.x);
            ShowStage(GarageStage.Scene.Garage, RepresentativeVehicle(_garageFamily));
        }

        void TryBuyGarageUpgrade(int rowIdx)
        {
            if (rowIdx < 0 || rowIdx >= GarageKinds.Length) return;
            UpgradeKind kind = GarageKinds[rowIdx];
            if (!Machines.Owns(_garageMachine))
            {
                ShowGarageNote("Unlock this vehicle first", UiKit.GoodText);
                return;
            }
            int price = Upgrades.Price(_garageMachine, kind);
            if (price < 0) return;

            int have = Wallet.Points;
            if (have < price)
            {
                UiKit.Shake(_garageUpgBuyRts[rowIdx], 8f);
                ShowMissingCoins(price - have);
                return;
            }

            if (!Upgrades.TryBuy(_garageMachine, kind)) return;

            int newStep = Upgrades.Level(_garageMachine, kind);
            AudioManager.Play(SfxId.Coin);
            StartCoinCountDown(have, Wallet.Points);
            ClearGarageNote();
            RefreshGarageCoinsLeft();

            // Pop the newly filled bar pip and preview the live upgrade part on the 3D machine.
            if (newStep >= 1 && newStep <= Upgrades.MaxStep)
            {
                Image pip = _garageUpgPips[rowIdx, newStep - 1];
                if (pip != null) UiKit.Pop(pip.transform.parent, 0.22f);
            }

            if (_stage != null && _stage.IsVisible)
                _stage.PreviewUpgrade(kind, newStep);
        }

        void StartCoinCountDown(int fromCoins, int toCoins)
        {
            if (FinishReplay.ReducedEffects || Weather.ReducedEffects)
            {
                _coinAnimActive = false;
                _coinAnimLastShown = toCoins;
                if (_garageCoinsLabel != null) _garageCoinsLabel.text = UiKit.Number(toCoins);
                return;
            }

            // Bought twice in a row: go on from the number that is on the screen.
            int from = _coinAnimActive && _coinAnimLastShown >= 0 ? _coinAnimLastShown : fromCoins;
            _coinAnimFrom = from;
            _coinAnimTo = toCoins;
            _coinAnimElapsed = 0f;
            _coinAnimLastShown = from;
            _coinAnimActive = true;
            if (_garageCoinsPillRt != null) UiKit.Pop(_garageCoinsPillRt, 0.10f);
        }

        void ShowMissingCoins(int missing)
        {
            int amt = Mathf.Max(1, missing);
            ShowGarageNote("Need " + UiKit.Number(amt) + " more coins", UiKit.Red);
        }

        void ShowGarageNote(string message, Color bg)
        {
            if (_garageNoteRt == null || _garageNoteLabel == null) return;
            _garageNoteLabel.text = message;
            if (_garageNoteBg != null) _garageNoteBg.color = bg;
            float w = Mathf.Clamp(message.Length * 11.5f + 42f, 220f, 410f);
            _garageNoteRt.sizeDelta = new Vector2(w, 46f);
            _garageNoteRt.gameObject.SetActive(true);
            UiKit.Pop(_garageNoteRt, 0.08f);
            _garageNoteTimer = 2.8f;
        }

        void ClearGarageNote()
        {
            _garageNoteTimer = 0f;
            if (_garageNoteRt != null) _garageNoteRt.gameObject.SetActive(false);
        }

        void RefreshGarageAll()
        {
            if (_garageCoinsLabel != null)
                _garageCoinsLabel.text = UiKit.Number(Wallet.Points);
            RefreshGarageTabs();
            RefreshGarageRiders();
            RefreshGaragePaints();
            RefreshGarageVehicle();
            RefreshGarageUpgrades();
        }

        void RefreshGarageTabs()
        {
            for (int i = 0; i < GarageFamilies.Length; i++)
            {
                bool active = GarageFamilies[i] == _garageFamily;
                if (_garageTabFills[i] != null) _garageTabFills[i].color = active ? UiKit.Yellow : Color.clear;
                if (_garageTabLabels[i] != null) _garageTabLabels[i].color = active ? UiKit.Ink : UiKit.White;
            }
        }

        void RefreshGarageRiders()
        {
            string selected = RiderCatalog.Selected;
            int stars = Stars.Total;

            for (int i = 0; i < RiderCatalog.All.Length; i++)
            {
                RiderInfo info = RiderCatalog.All[i];
                bool unlocked = RiderCatalog.IsUnlocked(info.Id, stars);
                bool isSelected = string.Equals(info.Id, selected, System.StringComparison.OrdinalIgnoreCase);

                ApplyPortraitThumb(info.Id, _garageRiderRaws[i], _garageRiderFallbackBgs[i], _garageRiderFallbackTexts[i], !unlocked);

                if (_garageRiderSelYellow[i] != null) _garageRiderSelYellow[i].gameObject.SetActive(isSelected);
                if (_garageRiderSelInk[i] != null) _garageRiderSelInk[i].gameObject.SetActive(isSelected);
                if (_garageRiderLockBadges[i] != null) _garageRiderLockBadges[i].gameObject.SetActive(!unlocked);
                if (!unlocked && _garageRiderLockLabels[i] != null)
                    _garageRiderLockLabels[i].text = UiKit.Number(info.StarPrice);
            }

            if (_garageRiderNameLabel != null)
                _garageRiderNameLabel.text = RiderCatalog.SelectedInfo.DisplayName;
        }

        void RefreshGaragePaints()
        {
            for (int i = 0; i < Palette.CarBody.Length; i++)
            {
                bool owned = Garage.Owns(i);
                bool selected = i == Livery.Paint(_garageMachine, _paintIndex);
                Color bodyCol = Palette.BodyColor(i);

                if (_garagePaintFills[i] != null) _garagePaintFills[i].color = bodyCol;
                if (_garagePaintSelRings[i] != null) _garagePaintSelRings[i].gameObject.SetActive(selected);
                if (_garagePaintPriceLabels[i] != null)
                {
                    if (owned)
                    {
                        _garagePaintPriceLabels[i].text = "";
                    }
                    else
                    {
                        _garagePaintPriceLabels[i].text = UiKit.Number(Garage.Price(i));
                        _garagePaintPriceLabels[i].color = UiKit.ContrastTextOn(bodyCol);
                    }
                }
            }
        }

        void RefreshGarageUpgrades()
        {
            int coins = Wallet.Points;
            for (int i = 0; i < GarageKinds.Length; i++)
            {
                UpgradeKind kind = GarageKinds[i];
                int step = Upgrades.Level(_garageMachine, kind);
                int price = Upgrades.Price(_garageMachine, kind);
                bool full = price < 0;
                bool owned = Machines.Owns(_garageMachine);

                if (_garageUpgNameLabels[i] != null)
                    _garageUpgNameLabels[i].text = Upgrades.Name(_garageMachine, kind);
                if (_garageUpgDescLabels[i] != null)
                    _garageUpgDescLabels[i].text = GarageUpgradeSummary(kind);

                for (int s = 0; s < Upgrades.MaxStep; s++)
                {
                    Image pip = _garageUpgPips[i, s];
                    if (pip != null) pip.color = s < step ? UiKit.Green : UiKit.PipOff;
                }

                if (_garageUpgBuyRts[i] != null) _garageUpgBuyRts[i].gameObject.SetActive(owned && !full);
                if (_garageUpgFullLabels[i] != null) _garageUpgFullLabels[i].transform.parent.gameObject.SetActive(full);

                if (!full)
                {
                    if (_garageUpgPriceLabels[i] != null)
                    {
                        _garageUpgPriceLabels[i].text = UiKit.Number(price);
                        _garageUpgPriceLabels[i].color = coins >= price ? UiKit.Ink : UiKit.Muted;
                    }
                    var buyBody = _garageUpgBuyRts[i].Find("Body");
                    if (buyBody != null)
                    {
                        var fill = buyBody.GetComponent<Image>();
                        if (fill != null) fill.color = coins >= price ? UiKit.Yellow : UiKit.Row;
                    }
                }
            }
        }
    }
}
