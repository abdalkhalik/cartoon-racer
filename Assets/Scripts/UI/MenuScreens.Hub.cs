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

        void OpenCareer()
        {
            OpenPage("Career");
            Heading(Career.Collection(),0,87,848,28,UiKit.Yellow);
            Heading(Career.Gold ? "Gold stripes unlocked in Garage" :
                "Gold stripes   /   Earn a medal or collect 12 stars   /   "+Stars.Total+" stars",0,136,820,21,UiKit.White);
            int count = RivalProfiles.All.Count;
            var r = RivalProfiles.All[driver];
            int wins = RivalProfiles.DuelsWon(r.Id);
            ActionButton("<",-384,216,86,()=>{driver=(driver+count-1)%count; OpenCareer();},UiKit.Row);
            ActionButton(">",384,216,86,()=>{driver=(driver+1)%count; OpenCareer();},UiKit.Row);
            Heading(r.DisplayName+"    /    "+wins+(wins==1 ? " duel won" : " duels won"),0,198,650,28,ControlArt.Blue);
            Heading((wins>0 ? AfterDuel : BeforeDuel)[driver],0,248,642,23,UiKit.White,94);
            int level = Career.Course(Career.Week);
            Heading("WEEKLY MEDAL     /     "+Levels.All[level].Name,0,365,842,26,UiKit.Yellow);
            Heading(Career.Target+"    /    Resets Monday UTC",0,425,826,25,UiKit.White);
            ActionButton(Career.Medal ? "Medal earned   /   Race again" : "Race for a medal",0,517,446,
                ()=>LaunchCampaignRace(level),Career.Medal ? UiKit.Green : UiKit.Yellow);
        }
    }
}
