using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        RectTransform _stylePanel;
        readonly Text[] choices = new Text[5];
        static readonly string[,] Styles = {
            {"Rims", "Factory", "Gold", "Gunmetal"}, {"Decals", "Clean", "Twin stripe", "Slashes"},
            {"Exhaust", "Factory", "Chrome", "Hot tips"}, {"Wing", "Factory", "Sport", "GT"},
            {"Underglow", "Off", "Lagoon", "Berry"}
        };

        void BuildStylePanel(Transform body)
        {
            var button = UiKit.Box("Style", body, new Vector2(.5f,0),86,16,158,60);
            UiKit.PlateButton(button, "Style", 25, UiKit.Sky, UiKit.Ink, () => {
                _statsPanel.gameObject.SetActive(false);
                _garageUpgCaptionRt.gameObject.SetActive(false);
                _stylePanel.gameObject.SetActive(true);
            });
            _stylePanel = UiKit.Box("Workshop",_garageRoot,Vector2.one,32,118,404,544);
            UiKit.Plate(_stylePanel,UiKit.Ink,22);
            var parent = _stylePanel.Find("Body");
            var head = UiKit.Box("Head",parent,new Vector2(.5f,1),0,14,328,48);
            UiKit.Label("Title",head,"Custom shop",32,UiKit.White,TextAnchor.MiddleCenter);
            for (int i = 0; i < choices.Length; ++i)
            {
                int index = i;
                var row = UiKit.Box(Styles[i,0],parent,new Vector2(.5f,1),0,76+76*i,324,60);
                var b = UiKit.PlateButton(row, "Part",22,UiKit.Row,UiKit.Ink,() => {
                    if (_garageFamily != VehicleFamily.Car) return;
                    if (!IsAutomatedRun()) Livery.Save(_garageMachine,index,(Livery.Part(_garageMachine,index)+1)%(index == 1 && Career.Gold ? 4 : 3));
                    EnsureStage().Refit = true;
                    ShowStage(GarageStage.Scene.Garage, VehicleType.Car);
                    RefreshStyle(Machines.Info(_garageMachine));
                });
                choices[i] = b.GetComponentInChildren<Text>();
            }
            var done = UiKit.Box("Done",parent,new Vector2(.5f,0),0,16,324,60);
            UiKit.PlateButton(done,"Done",25,UiKit.Yellow,UiKit.Ink,()=>SetStats(true));
        }

        void RefreshStyle(MachineInfo m)
        {
            bool car = m.Family == VehicleFamily.Car;
            _statsPanel.Find("Body/Style").gameObject.SetActive(car);
            if (!car && _stylePanel.gameObject.activeSelf)
            {
                _stylePanel.gameObject.SetActive(false);
                _garageUpgCaptionRt.gameObject.SetActive(true);
                _statsPanel.gameObject.SetActive(true);
            }
            if (car)
                for (int i = 0; i < choices.Length; ++i)
                    choices[i].text = Styles[i,0] + "   /   " + (Livery.Part(m.Id,i)==3 ? "Gold" : Styles[i,1+Livery.Part(m.Id,i)]) + "   >";
        }
    }
}
