using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// The vehicle plate of the garage: arrows go round the vehicles of the open tab. An owned one is
    /// picked at once; one that is not owned can be looked at and bought here.
    /// </summary>
    public partial class MenuScreens
    {
        const float GarageBarY = 24f;
        const float GarageBarH = 92f;
        const float GarageVehicleGap = 12f;
        const float GarageVehicleH = 104f;

        /// <summary>Canvas units from the lower edge that the garage plates cover; the camera frames above them.</summary>
        internal const float GarageBottomUi = GarageBarY + GarageBarH + GarageVehicleGap + GarageVehicleH;

        const float VehicleArrowW = 64f;
        const float VehicleBuyW = 142f;
        const float VehicleLineH = 52f;       // two lines of 18; the font has much air above and below
        const float MinVehicleLineW = 150f;   // narrower than this only the name is shown
        const int MaxVehicleDots = 8;

        RectTransform _vehiclePlateRt;
        RectTransform _vehiclePrevRt;
        RectTransform _vehicleNextRt;
        RectTransform _vehicleTextRt;
        Text _vehicleNameLabel;
        Text _vehicleLineLabel;
        RectTransform _vehicleLockRt;
        RectTransform[] _vehicleDotRts;
        Image[] _vehicleDots;
        RectTransform _vehicleBuyRt;
        Image _vehicleBuyFill;
        Text _vehicleBuyWord;
        Text _vehiclePriceLabel;
        RectTransform _garageUpgCaptionRt;
        Text _garageUpgCaption;

        // The vehicle on the turntable. It may be one the player does not own yet.
        MachineId _garageMachine;

        void BuildGarageVehiclePlate()
        {
            _vehiclePlateRt = UiKit.Box("VehiclePlate", _garageRoot, new Vector2(0.5f, 0f),
                0f, GarageBarY + GarageBarH + GarageVehicleGap, 560f, GarageVehicleH);
            UiKit.Plate(_vehiclePlateRt, UiKit.White, 22f, true);
            var body = _vehiclePlateRt.Find("Body") as RectTransform;

            _vehiclePrevRt = BuildVehicleArrow(body, false);
            _vehicleNextRt = BuildVehicleArrow(body, true);

            _vehicleTextRt = UiKit.Box("Texts", body, new Vector2(0f, 0.5f), 90f, 0f, 380f, GarageVehicleH);
            var nameRt = UiKit.Box("Name", _vehicleTextRt, new Vector2(0.5f, 1f), 0f, 3f, 380f, 36f);
            _vehicleNameLabel = UiKit.Label("Text", nameRt, "", 30, UiKit.Ink, TextAnchor.MiddleCenter, false);
            _vehicleLockRt = UiKit.Box("Lock", nameRt, new Vector2(0.5f, 0.5f), 0f, 0f, 26f, 26f);
            var lockImg = _vehicleLockRt.gameObject.AddComponent<Image>();
            lockImg.sprite = UiKit.LockSprite();
            lockImg.color = UiKit.Ink;
            lockImg.raycastTarget = false;

            var lineRt = UiKit.Box("Line", _vehicleTextRt, new Vector2(0.5f, 1f), 0f, 34f, 380f, VehicleLineH);
            _vehicleLineLabel = UiKit.Label("Text", lineRt, "", 18, UiKit.DescText, TextAnchor.UpperCenter, true);
            _vehicleLineLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _vehicleLineLabel.verticalOverflow = VerticalWrapMode.Truncate;
            _vehicleLineLabel.resizeTextForBestFit = true;   // two lines, a little smaller on narrow screens
            _vehicleLineLabel.resizeTextMinSize = 14;
            _vehicleLineLabel.resizeTextMaxSize = 18;
            _vehicleLineLabel.lineSpacing = 0.78f;

            _vehicleDotRts = new RectTransform[MaxVehicleDots];
            _vehicleDots = new Image[MaxVehicleDots];
            for (int i = 0; i < MaxVehicleDots; i++)
            {
                _vehicleDotRts[i] = UiKit.Box("Dot_" + i, _vehicleTextRt, new Vector2(0.5f, 0f), 0f, 7f, 10f, 10f);
                _vehicleDots[i] = UiKit.SolidRect(_vehicleDotRts[i], UiKit.PipOff, 5f);
            }

            _vehicleBuyRt = UiKit.Box("BuyVehicle", body, new Vector2(1f, 0.5f), 86f, 0f, VehicleBuyW, 72f);
            UiKit.PlateButtonWithRadius(_vehicleBuyRt, "", 26, UiKit.Yellow, UiKit.Ink, BuyGarageVehicle, 18f, true);
            var buyBody = _vehicleBuyRt.Find("Body") as RectTransform;
            _vehicleBuyFill = buyBody.GetComponent<Image>();
            var wordRt = UiKit.Box("Word", buyBody, new Vector2(0.5f, 1f), 0f, 5f, VehicleBuyW - 16f, 30f);
            _vehicleBuyWord = UiKit.Label("Text", wordRt, "Buy", 25, UiKit.Ink, TextAnchor.MiddleCenter, false);
            var coinRt = UiKit.Box("Coin", buyBody, new Vector2(0f, 0f), 27f, 10f, 22f, 22f);
            UiKit.Coin(coinRt);
            var priceRt = UiKit.Box("Price", buyBody, new Vector2(0f, 0f), 54f, 8f, VehicleBuyW - 62f, 26f);
            _vehiclePriceLabel = UiKit.Label("Text", priceRt, "", 23, UiKit.Ink, TextAnchor.MiddleLeft, false);

            _garageUpgCaptionRt = UiKit.Box("UpgradesCaption", _garageRoot, new Vector2(1f, 1f), 32f, 86f, 424f, 26f);
            _garageUpgCaption = UiKit.Title("Text", _garageUpgCaptionRt, "", 20, UiKit.White);
        }

        RectTransform BuildVehicleArrow(RectTransform body, bool right)
        {
            var rt = UiKit.Box(right ? "NextVehicle" : "PrevVehicle", body, new Vector2(right ? 1f : 0f, 0.5f),
                12f, 0f, VehicleArrowW, 72f);
            UiKit.PlateButtonWithRadius(rt, "", 30, UiKit.Yellow, UiKit.Ink, () => StepGarageVehicle(right ? 1 : -1), 18f, true);
            var iconRt = UiKit.Box("Icon", rt.Find("Body"), new Vector2(0.5f, 0.5f), 0f, 0f, 28f, 28f);
            var icon = iconRt.gameObject.AddComponent<Image>();
            icon.sprite = UiKit.ChevronSprite(right);
            icon.color = UiKit.Ink;
            icon.raycastTarget = false;
            return rt;
        }

        void LayoutGarageVehiclePlate(float barW, float barCenterOffset, float margin, float upgradesW)
        {
            _vehiclePlateRt.sizeDelta = new Vector2(barW, GarageVehicleH);
            _vehiclePlateRt.anchoredPosition = new Vector2(barCenterOffset, GarageBarY + GarageBarH + GarageVehicleGap);
            _garageUpgCaptionRt.anchoredPosition = new Vector2(-margin, -92f);
            _garageUpgCaptionRt.sizeDelta = new Vector2(upgradesW - 4f, 24f);
            LayoutGarageVehicleTexts();
        }

        /// <summary>The texts use the room between the arrows, or between the arrow and the Buy button.</summary>
        void LayoutGarageVehicleTexts()
        {
            bool owned = Machines.Owns(_garageMachine);
            float left = 12f + VehicleArrowW + 10f;
            float right = left + (owned ? 0f : VehicleBuyW + 8f);
            float w = Mathf.Max(60f, _vehiclePlateRt.sizeDelta.x - left - right);
            _vehicleTextRt.anchoredPosition = new Vector2(left, 0f);
            _vehicleTextRt.sizeDelta = new Vector2(w, GarageVehicleH);

            var nameRt = _vehicleNameLabel.rectTransform.parent as RectTransform;
            var lineRt = _vehicleLineLabel.rectTransform.parent as RectTransform;
            float lockRoom = owned ? 0f : 32f;
            nameRt.sizeDelta = new Vector2(Mathf.Max(40f, w - lockRoom), 36f);
            lineRt.sizeDelta = new Vector2(w, VehicleLineH);
            lineRt.gameObject.SetActive(w >= MinVehicleLineW);
            UiKit.FitSingleLineWithEllipsis(_vehicleNameLabel, Machines.Info(_garageMachine).Name, nameRt.sizeDelta.x, 30, 18);

            _vehicleLockRt.gameObject.SetActive(!owned);
            nameRt.anchoredPosition = new Vector2(lockRoom * 0.5f, nameRt.anchoredPosition.y);
            if (!owned)
                _vehicleLockRt.anchoredPosition = new Vector2(-_vehicleNameLabel.preferredWidth * 0.5f - 20f, 1f);
        }

        void RefreshGarageVehicle()
        {
            MachineInfo info = Machines.Info(_garageMachine);
            bool owned = Machines.Owns(info.Id);
            int coins = Wallet.Points;

            _vehicleLineLabel.text = info.Line;
            _vehicleBuyRt.gameObject.SetActive(!owned);
            if (!owned)
            {
                bool enough = coins >= info.Price;
                _vehiclePriceLabel.text = UiKit.Number(info.Price);
                _vehiclePriceLabel.color = enough ? UiKit.Ink : UiKit.Muted;
                _vehicleBuyWord.color = enough ? UiKit.Ink : UiKit.Muted;
                _vehicleBuyFill.color = enough ? UiKit.Yellow : UiKit.Row;
            }

            int count = Mathf.Min(Machines.CountIn(_garageFamily), MaxVehicleDots);
            int at = Machines.IndexInFamily(info.Id);
            for (int i = 0; i < MaxVehicleDots; i++)
            {
                bool used = i < count;
                _vehicleDotRts[i].gameObject.SetActive(used);
                if (!used) continue;
                bool here = i == at;
                _vehicleDotRts[i].sizeDelta = new Vector2(here ? 24f : 10f, 10f);
                float x = 0f;
                for (int k = 0; k < i; k++) x += (k == at ? 24f : 10f) + 7f;
                float total = 24f + (count - 1) * 17f;
                _vehicleDotRts[i].anchoredPosition = new Vector2(x + (here ? 12f : 5f) - total * 0.5f, _vehicleDotRts[i].anchoredPosition.y);
                _vehicleDots[i].color = here ? UiKit.Ink : UiKit.StarOff;
            }

            _garageUpgCaption.text = "Upgrades for all " + GarageFamilyPlural(_garageFamily);
            LayoutGarageVehicleTexts();
        }

        /// <summary>Fewer coins than before: what is too dear now turns grey.</summary>
        void RefreshGarageCoinsLeft()
        {
            RefreshGarageVehicle();
            RefreshGarageUpgrades();
            RefreshGaragePaints();
        }

        static string GarageFamilyPlural(VehicleFamily family)
        {
            switch (family)
            {
                case VehicleFamily.Bike: return "bikes";
                case VehicleFamily.Boat: return "boats";
                case VehicleFamily.Plane: return "planes";
                case VehicleFamily.Tank: return "tanks";
                default: return "cars";
            }
        }

        /// <summary>Shows the vehicle the player drives in this family; also puts away one that was only looked at.</summary>
        void ShowPickedGarageVehicle()
        {
            _garageMachine = Machines.ForPlayer(RepresentativeVehicle(_garageFamily), _paintIndex);
        }

        void StepGarageVehicle(int step)
        {
            int next = Machines.IndexInFamily(_garageMachine) + step;
            _garageMachine = Machines.At(_garageFamily, next).Id;
            if (Machines.Owns(_garageMachine)) Machines.Select(_garageMachine);
            ClearGarageNote();
            RefreshGarageVehicle();
            UiKit.Pop(_vehicleNameLabel.transform.parent, 0.10f);
            ShowStage(GarageStage.Scene.Garage, RepresentativeVehicle(_garageFamily));
        }

        void BuyGarageVehicle()
        {
            MachineInfo info = Machines.Info(_garageMachine);
            if (Machines.Owns(info.Id)) return;

            int have = Wallet.Points;
            if (have < info.Price)
            {
                UiKit.Shake(_vehicleBuyRt, 8f);
                ShowMissingCoins(info.Price - have);
                return;
            }
            if (!Machines.TryBuy(info.Id)) return;

            AudioManager.Play(SfxId.Coin);
            StartCoinCountDown(have, Wallet.Points);
            ShowGarageNote(info.Name + " is yours", UiKit.GoodText);
            RefreshGarageCoinsLeft();
            UiKit.Pop(_vehiclePlateRt, 0.06f);
            if (_stage != null) _stage.Cheer();
        }
    }
}
