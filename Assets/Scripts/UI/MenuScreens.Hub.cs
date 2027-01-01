using System;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        RectTransform hub, page;
        int driver;
        static readonly Vector2 Top = new Vector2(.5f,1);
        static readonly string[] BeforeDuel = {
            "Layla learned to race in narrow streets. Leave a gap at the apex and she will take it.",
            "Sami grew up on dirt ovals. Take the shorter line while he throws the tail out.",
            "Nuri reads bends like a river pilot. Brake a little later and beat him to the exit.",
            "Adam first raced at the lights outside his workshop. Catch his slipstream off the line.",
            "Huda has won more last laps than anyone here. Keep a shield for the final straight."
        };
        static readonly string[] AfterDuel = {
            "Layla gives you the inside line at practice. Now she wants a rematch on the outside.",
            "Sami paints a pair of skid marks on your trophy. Next time he wants to race in the rain.",
            "Nuri marks his favourite crossing on your map and hands you the helm.",
            "Adam hands you his old stopwatch. Your name is scratched beside his best start.",
            "Huda shares her notebook of finish-line tricks. The last page is yours to write."
        };

        void BuildHub()
        {
            var events = UiKit.Box("Events",_menuRoot,Vector2.one,244,108,206,68);
            UiKit.PlateButton(events,"Events",28,UiKit.Yellow,UiKit.Ink,OpenEvents);
            var career = UiKit.Box("Career",_menuRoot,Vector2.one,32,108,198,68);
            UiKit.PlateButton(career,"Career",28,UiKit.White,UiKit.Ink,OpenCareer);
        }

        void CloseHub()
        {
            pending?.Dispose();
            pending=null;
            if (!hub) return;
            hub.gameObject.SetActive(false);
            Destroy(hub.gameObject);
            hub = page = null;
        }

        void OpenPage(string title)
        {
            CloseHub();
            hub = UiKit.Stretch("RaceHub",_menuRoot);
            hub.gameObject.AddComponent<Image>().color = new Color(.015f,.025f,.055f,.77f);
            page = UiKit.Box("Sheet",hub,new Vector2(.5f,.5f),0,0,924,630);
            UiKit.Plate(page,UiKit.Ink,30);
            Heading(title,0,20,620,44,UiKit.White);
            ActionButton("Back",-361,24,150,CloseHub,UiKit.Row);
        }

        Text Heading(string title,float x,float y,float width,int font,Color color,int height=54)
        {
            var box = UiKit.Box("Line",page,Top,x,y,width,height);
            var t = UiKit.Label("Value",box,title,font,color,TextAnchor.MiddleCenter,true);
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = font;
            return t;
        }

        Text ActionButton(string title,float x,float y,float width,Action hit,Color fill)
        {
            var b = UiKit.Box(title,page,Top,x,y,width,64);
            UiKit.PlateButton(b,title,24,fill,UiKit.Ink,hit);
            return b.GetComponentInChildren<Text>();
        }

        // Use the same click targets and back navigation as the other event pages.
        static readonly Color HubCard = new Color32(34,48,75,255);
        static readonly Color HubPale = new Color32(196,211,234,255);
        static readonly Vector2 Corner = new Vector2(0,1);

        static RectTransform Tile(Transform parent,string id,float x,float y,float w,float h,Color fill,float radius=16)
        {
            var box=UiKit.Box(id,parent,Corner,x,y,w,h);
            UiKit.SolidRect(box,fill,radius);
            return box;
        }

        static Text Caption(Transform parent,string value,float x,float y,float w,float h,int size,Color ink,
                            bool light=false,bool multiline=false)
        {
            var box=UiKit.Box("Copy",parent,Corner,x,y,w,h);
            // RacerLabel mirrors body copy itself. Large headings keep their assigned anchor.
            var align=RacerLabel.Enabled && size>=38 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            var label=UiKit.Label("Value",box,value,size,ink,align,light);
            label.horizontalOverflow=HorizontalWrapMode.Wrap;
            label.verticalOverflow=VerticalWrapMode.Truncate;
            label.resizeTextForBestFit=true;
            label.resizeTextMaxSize=size;
            label.resizeTextMinSize=multiline ? 15:14;
            return label;
        }

        static Image Mark(Transform parent,string icon,float x,float y,float size,Color color)
        {
            var img=UiKit.Box("Symbol",parent,Corner,x,y,size,size).gameObject.AddComponent<Image>();
            img.sprite=ControlArt.Get(icon);
            img.preserveAspect=true;
            img.color=color;
            img.raycastTarget=false;
            return img;
        }

        void OpenBoard(string title,string hint)
        {
            CloseHub();
            hub=UiKit.Stretch("RaceHub",_menuRoot,-320,-320,-320,-320);
            hub.gameObject.AddComponent<Image>().color=new Color(.016f,.032f,.08f,.82f);
            page=UiKit.Box("Sheet",hub,new Vector2(.5f,.5f),0,0,1176,674);
            var area=_menuRoot.rect;
            if(area.width>0 && area.height>0)
                page.localScale=Vector3.one*Mathf.Min(1f,(area.width-12)/1176,(area.height-12)/674);
            UiKit.SolidRect(page,new Color32(14,24,43,255),28);
            var back=UiKit.Box("Back",page,Corner,24,18,122,56);
            UiKit.PlateButtonWithRadius(back,"",20,HubCard,UiKit.White,CloseHub,16,false);
            Mark(back,"i_back",13,14,28,UiKit.White);
            Caption(back,"Back",48,6,62,42,22,UiKit.White);
            Caption(page,title,170,14,268,58,42,UiKit.White);
            var tip=Caption(page,hint,480,22,666,39,21,HubPale,true);
            tip.alignment=RacerLabel.Enabled ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        }

        void OpenCareer()
        {
            OpenBoard("Career",Career.Gold?"Gold stripes unlocked in Garage":"Win a weekly medal to unlock gold stripes");
            var stats=Career.Counts();
            void Stat(int index,string name,int value,string icon,Color color)
            {
                var box=Tile(page,name,24+284*index,90,275,79,HubCard);
                Tile(box,"Disc",14,12,55,55,new Color(color.r,color.g,color.b,.16f),27);
                Mark(box,icon,23,21,37,color);
                Caption(box,name,83,15,115,46,22,HubPale,true);
                var number=Caption(box,value.ToString(),199,9,56,56,35,color);
                number.alignment=TextAnchor.MiddleRight;
            }
            Stat(0,"Wins",stats.wins,"i_flag",ControlArt.Green);
            Stat(1,"Bosses",stats.bosses,"i_fire",ControlArt.Red);
            Stat(2,"Cups",stats.cups,"i_star",ControlArt.Blue);
            Stat(3,"Medals",Career.Medals,"i_check",UiKit.Yellow);

            int level=Career.Course(Career.Week);
            var mission=Tile(page,"Weekly challenge",24,186,550,465,HubCard,21);
            UiKit.Picture(UiKit.Box("Course",mission,Corner,10,10,530,200),UiKit.LevelPicture(level),16);
            var badge=Tile(mission,"Weekly",22,22,212,39,new Color32(12,21,38,244),12);
            Mark(badge,"i_star",9,6,26,UiKit.Yellow);
            Caption(badge,"Weekly medal",43,0,157,36,21,UiKit.Yellow);
            Caption(mission,Levels.All[level].Name,24,220,502,48,35,UiKit.White);
            Caption(mission,Career.Target,24,272,502,41,26,ControlArt.Green);
            Caption(mission,"Resets Monday UTC",24,317,502,34,20,HubPale,true);
            string action=Career.Medal?"Medal earned   /   Race again":"Race for a medal";
            UiKit.PlateButton(UiKit.Box(action,mission,Corner,21,373,508,65),action,26,
                Career.Medal?UiKit.Green:UiKit.Yellow,UiKit.Ink,()=>LaunchCampaignRace(level));

            int count=RivalProfiles.All.Count;
            var r=RivalProfiles.All[driver];
            int wins=RivalProfiles.DuelsWon(r.Id);
            var rival=Tile(page,"Rival guide",590,186,562,286,HubCard,21);
            Caption(rival,"Meet your rivals",22,10,354,42,23,ControlArt.Blue);
            void Browse(int delta,int x)
            {
                var b=UiKit.Box(delta<0?"Previous rival":"Next rival",rival,Corner,x,12,64,51);
                UiKit.PlateButtonWithRadius(b,"",20,new Color32(52,72,107,255),UiKit.White,
                    ()=>{driver=(driver+delta+count)%count; OpenCareer();},14,false);
                Mark(b,delta<0?"i_left":"i_right",18,12,28,UiKit.White);
            }
            Browse(-1,401);
            Browse(1,477);
            var photo=Tile(rival,"Rider",20,74,150,150,ControlArt.Blue);
            UiKit.Picture(UiKit.Box("Portrait",photo,Corner,0,0,150,150),UiKit.Portrait(r.Id),15);
            Caption(rival,r.DisplayName,189,68,351,48,34,UiKit.White);
            Caption(rival,wins+(wins==1?" duel won":" duels won"),189,115,351,32,21,ControlArt.Green,true);
            Caption(rival,(wins>0?AfterDuel:BeforeDuel)[driver],189,153,352,115,21,HubPale,true,true);
            for(int i=0;i<count;i++) Tile(rival,"Page",41+i*23,244,16,6,driver==i?ControlArt.Blue:HubPale,3);

            var gold=Tile(page,"Gold stripes",590,487,562,164,new Color32(50,47,48,255),20);
            Mark(gold,"i_star",19,20,38,UiKit.Yellow);
            Caption(gold,"Gold stripes",68,10,323,48,26,UiKit.Yellow);
            var total=Caption(gold,Stars.Total>=12 ? Stars.Total+" stars" : Stars.Total+" / 12",388,15,147,38,21,UiKit.White);
            total.alignment=TextAnchor.MiddleRight;
            Caption(gold,Career.Gold?"Gold stripes unlocked in Garage":"Earn a medal or collect 12 stars",22,64,519,37,22,UiKit.White,true);
            for(int i=0;i<12;i++) Tile(gold,"Star",22+i*43.5f,120,39,15,i<Stars.Total?UiKit.Yellow:HubCard,5);
        }
    }
}
