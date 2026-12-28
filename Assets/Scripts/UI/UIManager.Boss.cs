using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class UIManager
    {
        static readonly Color BossLilac = new Color(.81f,.66f,1);

        void BossPrizePanel(RectTransform panel, RaceReport report)
        {
            var prize = BossBattles.Prize(report.LevelIndex);
            var vehicle = Machines.Info(prize);
            bool won = report.PlayerPlace == 1 && report.PlayerFinished;
            var reward = ModeBox(panel,"Reward",0,49,650,144);
            UiKit.Plate(reward,new Color(.18f,.14f,.29f),20,false);
            var icon = ModeBox(reward,"Machine",-251,0,87,76).gameObject.AddComponent<Image>();
            icon.sprite = UiKit.VehicleIconSprite(Levels.All[report.LevelIndex].Vehicle);
            icon.preserveAspect = true;
            icon.color = BossLilac;
            string label = report.BossVehicleWon ? "VEHICLE UNLOCKED" :
                won ? "IN YOUR GARAGE" : "BOSS VEHICLE";
            ModeText(reward,label,15,BossLilac,-37,320,-25,TextAnchor.MiddleLeft,true);
            ModeText(reward,vehicle.Name,28,UiKit.White,0,320,-25,TextAnchor.MiddleLeft);
            string tip = report.Points.Boss > 0 ? "First win   +" + report.Points.Boss + " points" :
                won ? "Ready for your next race" : "Hit the boss while charging to stop the boost";
            ModeText(reward,tip,16,ModeMuted,39,won ? 336 : 496,won ? -17 : 63,TextAnchor.MiddleLeft,true);
            if (!won || !Machines.Owns(prize)) return;
            var equip = ModeBox(reward,"Equip",208,0,184,54);
            void Equipped()
            {
                UiKit.Plate(equip,ModeNavy,18,false);
                ModeText(equip,"Equipped",19,Color.white,0,170);
            }
            if (Machines.Selected(vehicle.Family) == prize) { Equipped(); return; }
            UiKit.PlateButton(equip,"Equip",20,BossLilac,UiKit.Ink,() =>
            {
                if (!Machines.Select(prize)) return;
                equip.gameObject.SetActive(false);
                equip = ModeBox(reward,"Selected",208,0,184,54);
                Equipped();
            });
        }

        void ShowDuelClock(BossDuel duel, float now)
        {
            int left = Mathf.Max(0,Mathf.CeilToInt(duel.Until-now));
            int key = duel.Rival.Finished ? 4100 : 4000 + 10*(int)duel.State + left;
            if (_clockKey == key) return;
            _clockKey = key;
            _modeChip.gameObject.SetActive(true);
            _modeChip.sizeDelta = new Vector2(Mathf.Clamp(_hudPanel.rect.width-670,235,340),50);
            _modeClock.resizeTextForBestFit = true;
            _modeClock.resizeTextMinSize = 13;
            _modeClock.resizeTextMaxSize = 21;
            _modeClock.color = BossLilac;
            string name = duel.Champion.Name;
            if (duel.Rival.Finished) _modeClock.text = name + " finished";
            else switch (duel.State)
            {
                case BossDuel.Phase.Charging:
                    _modeClock.text = "Hit " + name + "   /   Boost in " + left + "s";
                    _modeClock.color = UiKit.Yellow;
                    break;
                case BossDuel.Phase.Boosting:
                    _modeClock.text = name + " boosting";
                    _modeClock.color = new Color(1,.53f,.38f);
                    break;
                case BossDuel.Phase.Interrupted:
                    _modeClock.text = "Boost stopped!";
                    _modeClock.color = new Color(.36f,1,.74f);
                    break;
                default:
                    _modeClock.text = "Boss   /   " + name;
                    break;
            }
        }
    }
}
