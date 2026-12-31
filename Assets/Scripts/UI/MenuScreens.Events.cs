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
            Heading("Practice events have their own standings.",0,487,820,23,UiKit.White);
            Heading("Pause during a race to open Photo mode.",0,531,820,21,UiKit.Yellow);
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
