using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        RectTransform _statsPanel, _statsButton;
        Text _statsName, _trackTip;
        readonly RectTransform[] _ratings = new RectTransform[7];
        readonly Text[] _ratingValues = new Text[7];
        Text _terrainLabel;
        bool _showRatings;
        LevelDef _recommendedLevel;
        MachineInfo _suggested;

        void BuildMachineStats()
        {
            var topRight = new Vector2(1, 1);
            var topLeft = new Vector2(0, 1);
            _statsPanel = UiKit.Box("VehicleStats", _garageRoot, topRight, 32, 118, 404, 544);
            UiKit.Plate(_statsPanel, UiKit.White, 22, true);
            var body = _statsPanel.Find("Body");
            var name = UiKit.Box("Vehicle", body, new Vector2(.5f, 1), 0, 12, 350, 42);
            _statsName = UiKit.Label("Name", name, "", 30, UiKit.Ink, TextAnchor.MiddleCenter, false);
            string[] labels = { "Top speed", "Start", "Cornering", "Loose ground", "Braking", "Boost", "Weight" };
            for (int i = 0; i < labels.Length; ++i)
            {
                var row = UiKit.Box("Rating" + i, body, new Vector2(.5f, 1), 0, 62 + i * 43, 346, 38);
                var caption = UiKit.Box("Caption", row, topLeft, 0, 0, 151, 38);
                var label = UiKit.Label("Label", caption, labels[i], 19, UiKit.Ink, TextAnchor.MiddleLeft, false);
                if (i == 3) _terrainLabel = label;
                var rail = UiKit.Box("Rail", row, topLeft, 154, 10, 148, 18);
                UiKit.Plate(rail, UiKit.PipOff, 8, false);
                _ratings[i] = UiKit.Box("Fill", row, topLeft, 154, 10, 148, 18);
                UiKit.Plate(_ratings[i], UiKit.DailyBlue, 8, false);
                var value = UiKit.Box("Score", row, topRight, 0, 0, 40, 38);
                _ratingValues[i] = UiKit.Label("Value", value, "", 21, UiKit.Ink, TextAnchor.MiddleRight, false);
            }
            var tip = UiKit.Box("NextRace", body, new Vector2(.5f, 1), 0, 370, 346, 82);
            UiKit.Plate(tip, UiKit.Row, 16, false);
            _trackTip = UiKit.Label("Tip", tip.Find("Body"), "", 19, UiKit.Ink, TextAnchor.MiddleCenter, true);
            _trackTip.resizeTextForBestFit = true;
            _trackTip.resizeTextMinSize = 15;
            _trackTip.resizeTextMaxSize = 19;
            var upgrades = UiKit.Box("Upgrades", body, new Vector2(.5f, 0), -86, 16, 158, 60);
            UiKit.PlateButton(upgrades, "Upgrades", 25, UiKit.Yellow, UiKit.Ink, () => SetStats(false));
            BuildStylePanel(body);
            _statsButton = UiKit.Box("ShowStats", _garageRoot, topLeft, 160, 185, 218, 58);
            UiKit.PlateButton(_statsButton, "Vehicle stats", 22, UiKit.Yellow, UiKit.Ink, () => SetStats(true));
            SetStats(true);
        }

        void SetStats(bool show)
        {
            _stylePanel.gameObject.SetActive(false);
            _garageUpgCaptionRt.gameObject.SetActive(true);
            _showRatings = show;
            _garageUpgradesRt.gameObject.SetActive(!show);
            _statsPanel.gameObject.SetActive(show);
            _statsButton.gameObject.SetActive(!show);
            RefreshMachineStats(Machines.Info(_garageMachine));
        }

        void RefreshMachineStats(MachineInfo info)
        {
            if (!_statsPanel) return;
            _garageUpgCaption.text = _showRatings ? "Base ratings out of 10" : Machines.Owns(info.Id) ? info.Name + " upgrades" : "Unlock " + info.Name + " first";
            _statsName.text = info.Name;
            RefreshStyle(info);
            RefreshGaragePaints();
            _terrainLabel.text = info.Family == VehicleFamily.Boat ? "Waves" :
                info.Family == VehicleFamily.Plane ? "Wind" : "Loose ground";
            int[] scores = BaseRatings(info);
            for (int i = 0; i < scores.Length; i++)
            {
                _ratings[i].sizeDelta = new Vector2(14.8f * scores[i], 18);
                _ratingValues[i].text = scores[i].ToString();
            }
            if (_recommendedLevel != null)
            {
                MachineInfo pick = Machines.Owns(_suggested.Id) ? _suggested :
                    Machines.Info(Machines.DefaultFor(_recommendedLevel.Vehicle, 0));
                _trackTip.text = "Next up · " + _recommendedLevel.Name + "\nTry " + pick.Name;
            }
        }

        // Scores are relative to other vehicles in the same family. Weight means heavier.
        static int[] BaseRatings(MachineInfo m)
        {
            switch (m.Id)
            {
                case MachineId.TukTuk: return new[] { 6, 7, 9, 6, 8, 8, 3 };
                case MachineId.MonsterTruck: return new[] { 7, 5, 4, 10, 3, 3, 10 };
                case MachineId.Kart: return new[] { 5, 10, 10, 4, 9, 10, 2 };
                case MachineId.IceVan: return new[] { 9, 3, 5, 6, 5, 5, 9 };
                case MachineId.Snowmobile: return new[] { 5, 6, 7, 10, 6, 6, 5 };
                case MachineId.Airboat: return new[] { 6, 7, 5, 9, 6, 6, 6 };
                case MachineId.Quffa: return new[] { 5, 8, 8, 5, 9, 9, 5 };
                case MachineId.Helicopter: return new[] { 4, 8, 9, 6, 7, 9, 5 };
                case MachineId.Scrambler: return new[] { 5, 6, 6, 9, 6, 6, 3 };
                case MachineId.Superbike: return new[] { 10, 8, 7, 3, 9, 4, 4 };
                case MachineId.ClassicBoats: return new[] { 5, 6, 6, 6, 5, 5, 5 };
                case MachineId.Hydrofoil: return new[] { 10, 2, 6, 3, 5, 4, 4 };
                case MachineId.StuntPlane: return new[] { 5, 6, 9, 4, 6, 10, 3 };
                case MachineId.SportJet: return new[] { 10, 8, 3, 8, 3, 4, 6 };
                case MachineId.PaintTank: return new[] { 4, 3, 4, 9, 6, 3, 10 };
                case MachineId.RaceTank: return new[] { 9, 8, 8, 5, 5, 6, 4 };
                case MachineId.Pip: return new[] { 6, 9, 10, 8, 10, 4, 3 };
                case MachineId.Cruiser: return new[] { 7, 4, 5, 5, 5, 10, 10 };
                case MachineId.Buggy: return new[] { 5, 8, 6, 10, 7, 6, 5 };
                case MachineId.Hypercar: return new[] { 10, 8, 6, 3, 5, 4, 7 };
                default: return new[] { 6, 9, 8, 6, 9, 5, 6 };
            }
        }

        static MachineInfo Recommend(LevelDef level)
        {
            if (level.Name == "Frost Peak") return Machines.Info(MachineId.Snowmobile);
            if (level.Name == "Croc Creek") return Machines.Info(MachineId.Airboat);
            var surface = level.MakeDef().Surface;
            switch (level.Vehicle)
            {
                case VehicleType.Bike:
                    return Machines.Info(Machines.IsRoad(surface) ? MachineId.Superbike : MachineId.Scrambler);
                case VehicleType.Boat:
                case VehicleType.Speedboat:
                    return Machines.Info(level.WaveAmplitude > .3f ? MachineId.ClassicBoats : MachineId.Hydrofoil);
                case VehicleType.Plane:
                    return Machines.Info(level.AISkill >= .7f ? MachineId.SportJet : MachineId.StuntPlane);
                case VehicleType.Tank:
                    return Machines.Info(Machines.IsRoad(surface) ? MachineId.RaceTank : MachineId.PaintTank);
                default:
                    foreach (var m in Machines.All)
                        if (m.Handling != null && m.Handling.Favoured(surface, level.Name)) return m;
                    return Machines.Info(Machines.IsRoad(surface) ? MachineId.Hypercar : MachineId.Buggy);
            }
        }
    }
}
