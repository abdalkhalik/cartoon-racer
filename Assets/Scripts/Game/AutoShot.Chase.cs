#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public partial class GameDirector
    {
        // Exercise the real cup grid without opening or recording a saved championship.
        internal void AuditCup(int level)
        {
            if (!AutoShot.Active || !AutoShot.SuppressSaves) throw new System.InvalidOperationException();
            Mode=RaceMode.Cup;
            _cupRaceRecorded=false;
            LoadLevelForMode(level);
            LaunchCurrentLevel();
        }
    }

    public partial class AutoShot
    {
        IEnumerator ChaseAudit(GameDirector director,IEnumerable<int> levels)
        {
            int errors=0;
            int wallet=Wallet.Points,stars=Stars.Total,medals=Career.Medals;
            void Check(bool ok,string test)
            {
                Debug.Log("CHASE "+(ok?"PASS ":"FAIL ")+test);
                if(!ok) errors++;
            }
            IEnumerator Run(int level,bool cup,string test)
            {
                Random.InitState(43301+level);
                if(cup) director.AuditCup(level);
                else director.StartEvent(new EventRules {Kind=EventKind.Pursuit,Level=23,Opponents=2,Hazards=false,Boxes=false});
                var rm=RaceManager.Instance;
                var runner=rm.PlayerProgress;
                var run=rm.Chase;
                int resets=0;
                foreach(var r in rm.Racers) r.Car.OnRespawned+=()=>resets++;
                bool win=false;
                rm.OnRacerFinished+=r=>{if(r.IsPlayer)win=true;};
                while(rm.State!=RaceState.Racing) yield return null;
                yield return new WaitForSeconds(1);
                bool held=runner.Car.ControlsEnabled && run.Health==100 && run.Remaining>0;
                foreach(var r in rm.Racers) if(!r.IsPlayer)
                    held &= !r.Car.ControlsEnabled && r.Car.Patrol==run;
                Check(held && rm.Racers.Count==(cup?5:3),"head start "+level);
                if(test=="impacts")
                {
                    var ui=director.GetComponent<UIManager>();
                    ui.SetPaused(true);
                    float left=run.Remaining;
                    yield return null;
                    yield return null;
                    Check(run.Remaining==left,"pause holds time");
                    ui.SetPaused(false);
                }
                while(rm.RaceTime<PursuitRun.Lead+.1f) yield return null;
                Check(run.Released && rm.Racers[0].Car.ControlsEnabled,"pursuers released "+level);
                if(test=="impacts")
                {
                    run.Impact(0,15,true);
                    run.Impact(0,.3f,false);
                    Check(run.Health==100,"shield and low speed");
                    run.Impact(0,10,false);
                    run.Impact(0,10,false);
                    Check(run.Health==75,"one impact per cooldown");
                    if(HasFlag("-chasePictures")) yield return CaptureProof("hit.png");
                    for(int i=0;i<3 && run.Health>0;i++)
                    {
                        yield return new WaitForSeconds(1.6f);
                        run.Impact(0,25,false);
                    }
                }
                if(test=="timeout")
                {
                    // Keep the player stopped and protected. Leave the chasers free to drive.
                    runner.Car.ControlsEnabled=false;
                    runner.Car.Body.isKinematic=true;
                    runner.GetComponent<AICarController>().enabled=false;
                    runner.Car.Input=default;
                    runner.Car.ShieldTimer=200;
                }
                if(test=="contact")
                {
                    runner.Car.ControlsEnabled=false;
                    float until=rm.RaceTime+30;
                    while(run.Health==100 && rm.RaceTime<until) yield return null;
                    Check(run.Health<100,"real patrol contact hp="+run.Health);
                    director.GoToMenu();
                    yield return null;
                    yield break;
                }
                if(test=="gates")
                {
                    var patrol=rm.Racers[0];
                    for(int i=0;i<rm.Track.Checkpoints.Count*rm.TotalLaps+1;i++)
                        rm.OnCheckpointPassed(patrol,rm.Track.Checkpoints[patrol.NextCheckpointIndex]);
                    Check(!patrol.Finished && rm.FinishOrder.Count==0,"patrol cannot win");
                    for(int i=0;i<rm.Track.Checkpoints.Count*rm.TotalLaps+1 && !runner.Finished;i++)
                        rm.OnCheckpointPassed(runner,rm.Track.Checkpoints[runner.NextCheckpointIndex]);
                }
                float deadline=Time.time+run.Limit+12;
                while(director.Screen!=GameScreen.Results && Time.time<deadline) yield return null;
                bool valid=director.Screen==GameScreen.Results && rm.FinishOrder.Count==rm.Racers.Count &&
                    (win ? runner.Position==1 && run.Health>0 && run.Verdict=="Escaped!" :
                    runner.Position==rm.Racers.Count && (run.Health==0 || run.Remaining==0));
                if(test=="impacts") valid &= !win && run.Verdict=="Wrecked!";
                if(test=="timeout") valid &= !win && run.Verdict=="Time ran out";
                if(test=="gates") valid &= win;
                Check(valid,$"outcome {test} cup={cup} track={level} t={rm.RaceTime:F1} limit={run.Limit} hp={run.Health} resets={resets} verdict={run.Verdict}");
                director.GoToMenu();
                yield return null;
                yield return null;
            }

            if(HasFlag("-chaseRules"))
            {
                yield return Run(23,false,"impacts");
                yield return Run(23,false,"timeout");
                yield return Run(23,false,"contact");
                yield return Run(0,true,"gates");
                yield return Run(0,true,"impacts");
                yield return Run(23,false,"drive");
            }
            else foreach(int level in levels) yield return Run(level,true,"drive");
            Check(wallet==Wallet.Points && stars==Stars.Total && medals==Career.Medals,"unchanged progress");
            Debug.Log("CHASE COMPLETE failures="+errors);
        }
    }
}
#endif
