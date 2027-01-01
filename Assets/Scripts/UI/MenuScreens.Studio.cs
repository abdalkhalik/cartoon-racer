using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class MenuScreens
    {
        const string StudioKey="cr_studio_v1";
        StudioRoute draft;
        int selectedTile;
        void OpenStudio(string note=null)
        {
            if(draft==null && !StudioRoute.TryRead(PlayerPrefs.GetString(StudioKey,""),out draft))
                draft=new StudioRoute();
            OpenPage("Track builder");
            void Save()
            {
                if(!IsAutomatedRun()) { PlayerPrefs.SetString(StudioKey,draft.Code); PlayerPrefs.Save(); }
                OpenStudio();
            }
            ActionButton(Levels.All[draft.Level].Name,311,23,232,()=>{
                draft.Theme=(draft.Theme+1)%StudioRoute.Themes.Length;
                Save();
            },UiKit.Green);
            var map=UiKit.Box("Route",page,Top,0,103,836,137);
            UiKit.Plate(map,new Color(.12f,.18f,.26f),16,false);
            var path=draft.Path();
            float min=0,max=0;
            foreach(var v in path){min=Mathf.Min(min,v.x);max=Mathf.Max(max,v.x);}
            float factor=Mathf.Min(.76f,96/Mathf.Max(1,max-min));
            Vector2 At(int index)=>new Vector2((path[index].z-435)*1.11f,((min+max)*.5f-path[index].x)*factor);
            var center=new Vector2(.5f,.5f);
            for(int i=1;i<path.Length;i++)
            {
                Vector2 a=At(i-1),b=At(i),delta=b-a,mid=(a+b)*.5f;
                int tile=(i-1)/StudioRoute.Steps;
                var line=UiKit.Box("Road",map,center,mid.x,-mid.y,delta.magnitude+3,7);
                line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                UiKit.SolidRect(line,tile==selectedTile?UiKit.Yellow:UiKit.White,3);
            }
            for(int i=0;i<StudioRoute.Count;i++)
            {
                int slot=i;
                char c=draft.Parts[i];
                if(c=='J'||c=='B')
                {
                    var at=At(i*StudioRoute.Steps+3);
                    var flag=UiKit.Box("Marker",map,center,at.x,-at.y,31,31);
                    UiKit.SolidRect(flag,c=='J'?UiKit.Yellow:UiKit.Sky,14);
                    UiKit.Label("Piece",flag,c.ToString(),19,UiKit.Ink,TextAnchor.MiddleCenter,false);
                }
                ActionButton((i+1)+"  "+c,101*(i-3.5f),256,91,()=>{selectedTile=slot;OpenStudio();},i==selectedTile?UiKit.Yellow:UiKit.Row);
            }
            for(int i=0;i<StudioRoute.Keys.Length;i++)
            {
                int piece=i;
                ActionButton(StudioRoute.Labels[i],162*(i-2),340,152,()=>{
                    draft.Put(selectedTile,StudioRoute.Keys[piece]);
                    selectedTile=(selectedTile+1)%StudioRoute.Count;
                    Save();
                },UiKit.Sky);
            }
            var frame=UiKit.Box("Track code",page,Top,-193,429,420,63);
            var bg=frame.gameObject.AddComponent<Image>();
            bg.color=UiKit.White;
            var field=frame.gameObject.AddComponent<InputField>();
            field.targetGraphic=bg;
            field.textComponent=UiKit.Label("Value",UiKit.Stretch("Entry",frame,12,4,12,4),"",25,UiKit.Ink,TextAnchor.MiddleCenter,false);
            field.characterLimit=32;
            field.text=draft.Code;
            var status=Heading(note??"Pick a section, then choose a piece.",-135,517,560,23,UiKit.White,78);
            ActionButton("Copy code",123,429,183,()=>{
                field.text=draft.Code;
                GUIUtility.systemCopyBuffer=draft.Code;
                status.text="Code copied";
            },UiKit.Row);
            ActionButton("Load code",322,429,184,()=>{
                if(!StudioRoute.TryRead(field.text,out var next)) { status.text="Check the track code";return; }
                draft=next;selectedTile=0;Save();
            },UiKit.Row);
            ActionButton("Race track",277,520,266,()=>PlayEvent(draft.Race()),UiKit.Yellow);
        }
    }
}
