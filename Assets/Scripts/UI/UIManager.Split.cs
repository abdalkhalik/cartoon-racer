using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    public partial class UIManager
    {
        RectTransform duelHud;
        CanvasGroup soloHud;
        readonly DuelKey[,] keys=new DuelKey[2,4];
        readonly Text[] scores=new Text[2];
        float refreshScores;

        internal void StartDuelHud()
        {
            if(!soloHud && !_hudPanel.TryGetComponent(out soloHud))
                soloHud=_hudPanel.gameObject.AddComponent<CanvasGroup>();
            soloHud.blocksRaycasts=false;
            soloHud.alpha=0;
            _touch?.SetTouchable(false);
            duelHud=UiKit.Stretch("Dual controls",_safeRoot);
            duelHud.SetSiblingIndex(_hudPanel.GetSiblingIndex()+1);
            var divider=UIFactory.Rect("Divider",duelHud,new Vector2(.5f,0),new Vector2(.5f,1),
                new Vector2(-2,0),new Vector2(2,0));
            divider.gameObject.AddComponent<Image>().color=UiKit.Ink;
            var top=new Vector2(.5f,1);
            for(int i=0;i<2;i++)
            {
                var side=UIFactory.Rect(i==0?"Player 1":"Player 2",duelHud,new Vector2(i*.5f,0),
                    new Vector2((i+1)*.5f,1),Vector2.zero,Vector2.zero);
                var info=UiKit.Box("Timer",side,top,0,22,356,58);
                UiKit.Plate(info,UiKit.Ink,21);
                scores[i]=UiKit.Label("Score",info,i==0?"Player 1":"Player 2",23,i==0?UiKit.Yellow:UiKit.Sky,TextAnchor.MiddleCenter);
                for(int k=0;k<4;k++)
                {
                    string name=k==0?"<":k==1?">":k==2?"Brake":"Drift";
                    var pad=UiKit.Box(name,side,new Vector2(.5f,0),(k-1.5f)*105,24,94,83);
                    var button=UiKit.PlateButton(pad,name,k<2?41:21,k==2?UiKit.White:i==0?UiKit.Yellow:UiKit.Sky,UiKit.Ink,()=>{});
                    button.navigation=new Navigation{mode=Navigation.Mode.None};
                    keys[i,k]=button.gameObject.AddComponent<DuelKey>();
                }
            }
            var pause=UiKit.Box("Pause duel",duelHud,top,0,18,70,68);
            UiKit.PlateButton(pause,"II",25,UiKit.White,UiKit.Ink,()=>SetPaused(true));
            refreshScores=0;
        }

        internal void StopDuelHud()
        {
            if(!duelHud) return;
            duelHud.gameObject.SetActive(false);
            Destroy(duelHud.gameObject);
            duelHud=null;
            soloHud.alpha=1;
            soloHud.blocksRaycasts=true;
            _touch?.SetTouchable(true);
        }

        internal static CarInput Drive(bool left,bool right,bool brake,bool drift) => new CarInput {
            Throttle=brake?-1:1, Steer=(right?1:0)-(left?1:0), Handbrake=drift
        };

        internal CarInput DuelInput(int index)
        {
            bool l=keys[index,0].Held, r=keys[index,1].Held, brake=keys[index,2].Held, drift=keys[index,3].Held;
#if ENABLE_INPUT_SYSTEM
            var kb=Keyboard.current;
            if(kb!=null)
            {
                bool first=index==0;
                l|=(first?kb.leftArrowKey:kb.aKey).isPressed;
                r|=(first?kb.rightArrowKey:kb.dKey).isPressed;
                brake|=(first?kb.downArrowKey:kb.sKey).isPressed;
                drift|=(first?kb.upArrowKey:kb.wKey).isPressed;
            }
#else
            bool first=index==0;
            l|=Input.GetKey(first?KeyCode.LeftArrow:KeyCode.A);
            r|=Input.GetKey(first?KeyCode.RightArrow:KeyCode.D);
            brake|=Input.GetKey(first?KeyCode.DownArrow:KeyCode.S);
            drift|=Input.GetKey(first?KeyCode.UpArrow:KeyCode.W);
#endif
            return Drive(l,r,brake,drift);
        }

        void RefreshDuel()
        {
            var race=RaceManager.Instance;
            if(!race || race.Racers.Count!=2 || Time.unscaledTime<refreshScores) return;
            refreshScores=Time.unscaledTime+.1f;
            for(int i=0;i<2;i++)
            {
                var r=i==0?race.PlayerProgress:race.Racers[0];
                scores[i].text=(i==0?"P1":"P2")+"   /   "+r.Position+"   /   "+
                    (r.Finished?"Finish!":Mathf.RoundToInt(r.Car.SpeedKmh)+" km/h")+"   /   "+
                    UiKit.Clock(r.Finished?r.FinishTime:race.RaceTime);
            }
        }
    }
}
