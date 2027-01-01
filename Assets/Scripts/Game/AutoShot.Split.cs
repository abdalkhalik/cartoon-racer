#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CartoonRacer
{
    public partial class AutoShot
    {
        IEnumerator DualAudit(GameDirector director,IEnumerable<int> levels)
        {
            int errors=0;
            var ui=director.GetComponent<UIManager>();
            foreach(int track in levels)
            {
                if(Levels.All[track].Vehicle!=VehicleType.Car) continue;
                var frame=Camera.main.rect;
                director.StartEvent(new EventRules { Kind=EventKind.Split, Level=track, Opponents=1, Boxes=false, Hazards=false });
                var race=RaceManager.Instance;
                while(race.State!=RaceState.Racing) yield return null;
                var right=GameObject.Find("Player 2 view").GetComponent<Camera>();
                bool ok=right.rect.x==.5f && Camera.main.rect.width==.5f && race.Racers.Count==2
                    && race.PlayerProgress.Car.Machine==race.Racers[0].Car.Machine;
                var touch1=new PointerEventData(EventSystem.current){pointerId=12};
                var touch2=new PointerEventData(EventSystem.current){pointerId=19};
                var a=GameObject.Find("Dual controls/Player 1/<").GetComponent<DuelKey>();
                var b=GameObject.Find("Dual controls/Player 2/>").GetComponent<DuelKey>();
                a.OnPointerDown(touch1); b.OnPointerDown(touch2);
                a.OnPointerUp(touch2);
                ok &= ui.DuelInput(0).Steer==-1 && ui.DuelInput(1).Steer==1;
                ui.SetPaused(true);
                ok &= !a.Held && !b.Held;
                ui.SetPaused(false);
                float until=Time.time+280;
                while(director.Screen!=GameScreen.Results && Time.time<until) yield return null;
                ok &= director.Screen==GameScreen.Results && director.DuelBothFinished
                    && Camera.main.rect==frame && !GameObject.Find("Dual controls");
                if(!ok) errors++;
                Debug.Log($"DUAL {(ok?"PASS":"FAIL")} {track} t={race.RaceTime:F2} {director.EventVerdict}");
                director.GoToMenu();
                yield return null;
            }
            Debug.Log("DUAL COMPLETE failures="+errors);
        }
    }
}
#endif
