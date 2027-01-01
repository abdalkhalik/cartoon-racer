using UnityEngine;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        readonly EventRules custom = new EventRules { Kind = EventKind.Custom };
        void OpenEvents()
        {
            OpenPage("Events");
            ActionButton("Night pursuit",-207,112,380,()=>PlayEvent(new EventRules {
                Kind=EventKind.Pursuit,Level=23,Opponents=2,Hazards=false}),UiKit.Sky);
            ActionButton("300 m sprint",207,112,380,()=>PlayEvent(new EventRules {
                Kind=EventKind.Drag,Level=0,Opponents=1,Boxes=false,Hazards=false}),UiKit.Yellow);
            ActionButton("High water",-207,202,380,()=>PlayEvent(new EventRules {
                Kind=EventKind.Flood,Level=18,Opponents=0}),ControlArt.Blue);
            ActionButton("Lava rush",207,202,380,()=>PlayEvent(new EventRules {
                Kind=EventKind.Lava,Level=14,Opponents=0}),ControlArt.Amber);
            ActionButton("Custom & reverse",-207,292,380,CustomEvent,UiKit.White);
            ActionButton("World tour",207,292,380,WorldTour,UiKit.Green);
            ActionButton("Point to point",-207,382,380,PassMenu,UiKit.Sky);
            ActionButton("Local Wi-Fi",207,382,380,LocalRace,UiKit.Yellow);
            ActionButton("Split screen",-207,470,380,()=>DuelPicker(),UiKit.Green);
            ActionButton("Track builder",207,470,380,()=>OpenStudio(),UiKit.Sky);
            Heading("Pause during a race to open Photo mode.",0,531,820,21,UiKit.Yellow);
        }

        int splitCourse;
        void DuelPicker()
        {
            OpenPage("Split screen");
            void Move(int dir)
            {
                do splitCourse=(splitCourse+dir+Levels.All.Length)%Levels.All.Length;
                while(Levels.All[splitCourse].Vehicle!=VehicleType.Car || !Levels.IsUnlocked(splitCourse));
                DuelPicker();
            }
            ActionButton("<",-370,131,90,()=>Move(-1),UiKit.White);
            ActionButton(">",370,131,90,()=>Move(1),UiKit.White);
            Heading(Levels.All[splitCourse].Name,0,132,600,34,UiKit.Yellow);
            Heading("P1 arrows / P2 WASD. Touch either half to steer.",0,247,840,25,UiKit.White,92);
            Heading("Same track and stock vehicle for both drivers",0,360,840,23,UiKit.Sky);
            ActionButton("Start duel",0,470,454,()=>PlayEvent(new EventRules
                {Kind=EventKind.Split,Level=splitCourse,Opponents=1,Hazards=false,Boxes=false}),UiKit.Yellow);
        }

        void PassMenu()
        {
            OpenPage("Point to point");
            Heading("Race to the last gate. No laps.",0,105,820,24,UiKit.Yellow);
            for(int i=0;i<PassRoutes.Names.Length;i++)
            {
                int route=i;
                ActionButton(PassRoutes.Names[i],0,200+99*i,630,()=>PlayEvent(PassRoutes.Race(route)),
                    i==0?UiKit.Sky:i==1?UiKit.Yellow:UiKit.Green);
            }
        }

        bool returnRoute;
        void WorldTour()
        {
            OpenPage("World tour");
            for (int i=0;i<Expedition.Names.Length;i++)
            {
                int route=i;
                ActionButton(Expedition.Names[i],i%2==0?-206:206,108+87*(i/2),385,
                    ()=>PlayEvent(Expedition.Route(route,returnRoute)),i%2==0?UiKit.White:UiKit.Sky);
            }
            ActionButton(returnRoute ? "Reverse" : "Forward",0,477,360,()=>{returnRoute=!returnRoute;WorldTour();},UiKit.Yellow);
            Heading("Cut inside the green markers for a boost",0,550,792,22,UiKit.White);
        }

        void PlayEvent(EventRules rules)
        {
            HideAll();
            GameDirector.Instance.StartEvent(rules);
        }

        void StepCourse(int direction)
        {
            do custom.Level = (custom.Level+direction+Levels.All.Length)%Levels.All.Length;
            while (Levels.All[custom.Level].Battle || !Levels.IsUnlocked(custom.Level));
            CustomEvent();
        }

        void CustomEvent()
        {
            OpenPage("Custom race");
            ActionButton("<",-376,111,90,()=>StepCourse(-1),UiKit.White);
            ActionButton(">",376,111,90,()=>StepCourse(1),UiKit.White);
            Heading(Levels.All[custom.Level].Name,0,110,617,36,UiKit.Yellow);
            ActionButton("Laps    "+custom.Laps,-198,210,357,()=>{custom.Laps=custom.Laps%5+1;CustomEvent();},UiKit.Row);
            ActionButton("Rivals    "+custom.Opponents,198,210,357,()=>{custom.Opponents=(custom.Opponents+1)%5;CustomEvent();},UiKit.Row);
            ActionButton(custom.Boxes?"Mystery boxes on":"Mystery boxes off",-198,296,357,()=>{custom.Boxes=!custom.Boxes;CustomEvent();},UiKit.Row);
            ActionButton(custom.Hazards?"Hazards on":"Hazards off",198,296,357,()=>{custom.Hazards=!custom.Hazards;CustomEvent();},UiKit.Row);
            ActionButton(custom.Reverse?"Reverse":"Forward",0,382,374,()=>{custom.Reverse=!custom.Reverse;CustomEvent();},UiKit.Sky);
            ActionButton("Start race",0,501,514,()=>PlayEvent(custom),UiKit.Yellow);
        }
    }
}
