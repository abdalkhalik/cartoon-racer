using UnityEngine;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        readonly EventRules custom = new EventRules { Kind = EventKind.Custom };
        void OpenEvents()
        {
            OpenBoard("Events","Choose a race or play together");
            Caption(page,"Challenges",27,81,535,39,24,UiKit.Yellow);
            Caption(page,"Create & play",599,81,536,39,24,ControlArt.Blue);
            void Card(int column,int row,int level,string title,string hint,System.Action start,string icon)
            {
                var rect=UiKit.Box(title,page,Corner,24+column*571,130+row*106,557,96);
                var accent=column==0?UiKit.Yellow:ControlArt.Blue;
                UiKit.PlateButtonWithRadius(rect,"",24,HubCard,UiKit.White,start,17,false);
                var art=UiKit.Box("Scene",rect,Corner,6,6,142,84);
                UiKit.Picture(art,UiKit.LevelPicture(level),12);
                Tile(rect,"Disc",13,47,36,36,new Color32(11,20,39,239),18);
                Mark(rect,icon,19,53,24,accent);
                Caption(rect,title,164,7,334,39,27,UiKit.White);
                Caption(rect,hint,164,49,334,34,19,HubPale,true);
                Mark(rect,"i_right",514,34,26,accent);
            }

            Card(0,0,23,"Night pursuit","Escape two patrols before time runs out",
                ()=>PlayEvent(new EventRules {Kind=EventKind.Pursuit,Level=23,Opponents=2,Hazards=false}),"i_heart");
            Card(0,1,0,"300 m sprint","Beat one rival in a straight dash",
                ()=>PlayEvent(new EventRules {Kind=EventKind.Drag,Level=0,Opponents=1,Boxes=false,Hazards=false}),"i_gas");
            Card(0,2,18,"High water","Reach the line before the flood",
                ()=>PlayEvent(new EventRules {Kind=EventKind.Flood,Level=18,Opponents=0}),"i_hull");
            Card(0,3,14,"Lava rush","Outrun the rising lava",
                ()=>PlayEvent(new EventRules {Kind=EventKind.Lava,Level=14,Opponents=0}),"i_flame");
            Card(0,4,16,"Point to point","Follow the gates in a one-way race",PassMenu,"i_flag");
            Card(1,0,1,"World tour","Find shortcuts on eight routes",WorldTour,"i_move");
            Card(1,1,13,"Custom & reverse","Pick a track, laps and rivals",CustomEvent,"i_again");
            Card(1,2,19,"Track builder","Build, race and share a track",()=>OpenStudio(),"i_gear");
            Card(1,3,9,"Split screen","Two drivers on one screen",()=>DuelPicker(),"i_pad");
            Card(1,4,8,"Local Wi-Fi","Two devices on the same network",LocalRace,"i_loop");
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
