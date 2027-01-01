#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    public partial class AutoShot
    {
        // Exercise the actual results screen, including the race timeout path.
        IEnumerator EventAudit(GameDirector director, System.Collections.Generic.IEnumerable<int> levels)
        {
            int wallet=Wallet.Points, stars=Stars.Total, medals=Career.Medals, errors=0;
            IEnumerator Race(EventRules rules, bool park=false)
            {
                UnityEngine.Random.InitState(24242+rules.Level);
                director.StartEvent(rules);
                var race=RaceManager.Instance;
                int resets=0;
                bool crossed=false;
                foreach (var r in race.Racers) r.Car.OnRespawned+=()=>resets++;
                race.OnRacerFinished+=r=>{ if (r.IsPlayer) crossed=true; };
                if (park)
                {
                    var r=race.PlayerProgress;
                    r.GetComponent<AICarController>().enabled=false;
                    r.Car.Input=default;
                }
                float deadline=Time.time+250;
                while(director.Screen!=GameScreen.Results && Time.time<deadline) yield return null;
                string verdict=director.EventVerdict;
                bool pass=director.Screen==GameScreen.Results && !string.IsNullOrEmpty(verdict)
                    && wallet==Wallet.Points && stars==Stars.Total && medals==Career.Medals
                    && (park ? !crossed && verdict=="Time ran out" :
                        rules.Kind==EventKind.Pursuit ? (crossed ? verdict=="Escaped!" : verdict=="Wrecked!" || verdict=="Time ran out") : crossed);
                if (rules.Kind==EventKind.Pass)
                    pass &= race.PlayerProgress.CheckpointsPassed==19 && race.PlayerProgress.Lap==1
                        && director.Track.Definition.FinishPoint>0 && resets==0;
                if(rules.Studio!=null)
                {
                    var active=director.Track.Root.GetComponent<StudioFeatures>();
                    pass &= active && active.Bridges==rules.Studio.Parts.Split('B').Length-1 &&
                        active.Launches>=rules.Studio.Parts.Split('J').Length-1;
                    Debug.Log($"STUDIO launch={active.Launches} bridge={active.Bridges}");
                }
                if (!pass) errors++;
                Debug.Log($"EVENT {(pass?"PASS":"FAIL")} {rules.Kind} {rules.Level} park={park} crossed={crossed} resets={resets} time={race.RaceTime:F2} verdict={verdict}");
                director.GoToMenu();
                yield return null;
                yield return null;
            }
            if(HasFlag("-studioAudit"))
            {
                foreach(var pattern in new[]{"SLJRBLSR","LLLLLLLL","RRRRRRRR","JJJJJJJJ","BBBBBBBB","LRLRLRLR","SSSSSSSS","BLRJJBSL"})
                {
                    var plan=new StudioRoute{Parts=pattern,Theme=errors==0 && pattern[0]=='B'?2:pattern[0]=='L'?1:0};
                    if(!StudioRoute.TryRead(plan.Code.ToLowerInvariant(),out var decoded) || decoded.Parts!=pattern ||
                        decoded.Theme!=plan.Theme || StudioRoute.TryRead(plan.Code.Substring(0,plan.Code.Length-1)+"!",out _) ||
                        StudioRoute.TryRead("CR8-1SSS",out _)) errors++;
                    Debug.Log("STUDIO "+pattern+" "+plan.Code);
                    yield return Race(plan.Race());
                }
                Debug.Log("STUDIO COMPLETE failures="+errors);
                yield break;
            }
            if(HasFlag("-passAudit"))
            {
                for(int i=0;i<PassRoutes.Names.Length;i++) yield return Race(PassRoutes.Race(i));
                Debug.Log("PASS ROUTES COMPLETE failures="+errors);
                yield break;
            }
            yield return Race(new EventRules { Kind=EventKind.Drag,Level=0,Opponents=1,Boxes=false,Hazards=false });
            yield return Race(new EventRules { Kind=EventKind.Pursuit,Level=23,Opponents=2,Hazards=false });
            yield return Race(new EventRules { Kind=EventKind.Flood,Level=18,Opponents=0 });
            yield return Race(new EventRules { Kind=EventKind.Lava,Level=14,Opponents=0 });
            yield return Race(new EventRules { Kind=EventKind.Flood,Level=18,Opponents=0 },true);
            foreach(int level in levels)
                yield return Race(new EventRules { Kind=EventKind.Custom,Level=level,Reverse=true,Opponents=2 });
            Debug.Log("EVENT COMPLETE failures="+errors);
        }

        // Runs only inside the isolated audit player. No purchases or preference writes.
        IEnumerator FeatureAudit(GameDirector director)
        {
            int errors=0;
            void Check(bool ok,string test)
            {
                if (!ok) errors++;
                Debug.Log("SIX "+(ok?"PASS ":"FAIL ")+test);
            }
            void Click(string name)
            {
                foreach(var b in FindObjectsByType<Button>())
                    if(b.name==name && b.isActiveAndEnabled) { b.onClick.Invoke(); return; }
                throw new InvalidOperationException("Missing button "+name);
            }
            var menu=FindAnyObjectByType<MenuScreens>();
            int coins=Wallet.Points, stars=Stars.Total, medals=Career.Medals;
            var monday=new DateTime(2026,12,28,0,0,0,DateTimeKind.Utc);
            Check(Career.WeekAt(monday.AddTicks(-1))+1==Career.WeekAt(monday),"weekly rollover");
            director.GoToMenu();
            yield return new WaitForSeconds(.8f);
            yield return CaptureProof("home.png");
            if(HasFlag("-arabicAudit"))
            {
                Check(RacerLabel.Visual("وقت 1:23.45").StartsWith("1:23.45"),"clock direction");
                foreach(var course in Levels.All)
                    Check(!string.IsNullOrEmpty(RacerLabel.Translate(course.Name)),course.Name);
                Click("SettingsButton");
                yield return new WaitForSeconds(.5f);
                yield return CaptureProof("settings.png");
                menu.HandleBack();
                yield return new WaitForSeconds(.4f);
            }
            Click("Career");
            yield return CaptureProof("career.png");
            menu.HandleBack();
            Click("Events");
            yield return CaptureProof("events.png");
            Click("Track builder");
            Click("Bridge");
            yield return CaptureProof("studio.png");
            menu.HandleBack();
            Click("Events");
            Click("World tour");
            yield return CaptureProof("world-tour.png");
            menu.HandleBack();
            Livery.Sample=true;
            Click("GarageButton");
            yield return new WaitForSeconds(.8f);
            Click("Style");
            Click("Rims");
            yield return new WaitForSeconds(.4f);
            Check(GameObject.Find("Workshop") && GameObject.Find("Rear wing"),"workshop preview");
            yield return CaptureProof("style.png");
            menu.ShowMenu();
            menu.HideAll();
            director.StartEvent(new EventRules {Kind=EventKind.Pursuit,Level=23,Opponents=2,Boxes=false,Hazards=false});
            var race=RaceManager.Instance;
            while(race.State!=RaceState.Racing) yield return null;
            yield return new WaitForSeconds(1);
            yield return CaptureProof("patrol.png");
            Check(race.Racers.Count==3 && GameObject.Find("Patrol light"),"two patrols");
            var ui=director.GetComponent<UIManager>();
            ui.SetPaused(true);
            Click("Photo");
            Click("Height");
            Click("Height");
            Click("Near");
            Click("Near");
            Click("Near");
            yield return CaptureProof("photo.png");
            Livery.Sample=false;
            Check(GameObject.Find("Viewfinder") && Time.timeScale==0,"photo pause");
            ui.SetPaused(false);
            director.GoToMenu();
            yield return null;
            menu.HideAll();
            director.StartEvent(new EventRules{Kind=EventKind.Custom,Level=0,Opponents=1,Hazards=false,Boxes=false});
            while(race.State!=RaceState.Racing) yield return null;
            var user=race.PlayerProgress.GetComponent<PowerUpUser>();
            var target=race.Racers[0].GetComponent<PowerUpUser>();
            var path=race.Track.Waypoints;
            foreach(var r in race.Racers)
            {
                r.GetComponent<AICarController>().enabled=false;
                r.Car.Input=default;
            }
            void Pose(PowerUpUser u,int i)
            {
                u.Car.Teleport(path.Point(i)+Vector3.up*.4f,Quaternion.LookRotation(path.Forward(i)));
                u.Progress.RoadIndex=i;
                u.Car.Body.linearVelocity=Vector3.zero;
                u.Car.Body.angularVelocity=Vector3.zero;
            }
            for(var kind=PowerUpType.EMP;kind<=PowerUpType.Theft;kind++)
            {
                bool trap=kind==PowerUpType.Ignition;
                Pose(user,40);
                Pose(target,kind==PowerUpType.Smoke ? 36 : trap ? 14 : kind==PowerUpType.Pulse ? 42 : 44);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.45f);
                target.Grant(PowerUpType.Shield);
                user.Grant(kind);
                Check(user.TryUse() && PowerUpIcons.Get(kind),kind+" fired");
                yield return new WaitForSeconds(.38f);
                Check(!target.Protected && (trap || target.Warned),kind+" warning");
                if(trap) Pose(target,35);
                yield return new WaitForSeconds(.61f);
                Check(target.LastImpact==kind && target.Protected,kind+" contact");
                if(kind==PowerUpType.Theft) Check(user.Held==PowerUpType.Shield && !target.HasPower,"single transfer");
                yield return new WaitForSeconds(2.7f);
                Check(!target.Protected,kind+" recovery");
            }
            Pose(user,40); Pose(target,55);
            yield return new WaitForSeconds(.45f);
            user.Grant(PowerUpType.Pulse);
            Check(!user.TryUse() && user.Held==PowerUpType.Pulse,"pulse retained beyond range");
            Pose(user,40); Pose(target,44);
            yield return new WaitForSeconds(.45f);
            user.Grant(PowerUpType.EMP);
            target.Car.ShieldTimer=3;
            user.TryUse();
            yield return new WaitForSeconds(1);
            Check(!target.Protected && !target.Car.ShieldActive,"shield blocked EMP");
            director.GoToMenu();
            Check(Wallet.Points==coins && stars==Stars.Total && medals==Career.Medals,"unchanged career");
            Debug.Log("SIX COMPLETE failures="+errors);
        }
    }
}
#endif
