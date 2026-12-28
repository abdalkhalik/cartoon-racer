#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public partial class AutoShot
    {
        IEnumerator AuditBoss(GameDirector director, List<int> levels, int seed)
        {
            bool pictures = HasFlag("-modePictures");
            int failures = 0;
            foreach (int i in levels)
            {
                UnityEngine.Random.InitState(seed+i);
                int original = director.CurrentLevel, points = Wallet.Points, campaign = Levels.HighestUnlocked;
                var prize = BossBattles.Prize(i);
                bool owned = Machines.Owns(prize), cleared = BossBattles.Cleared(i);
                int errors = 0, playerResets = 0, rivalResets = 0;
                void Check(bool ok, string why)
                {
                    if (ok) return;
                    errors++;
                    Debug.LogError($"BOSS CHECK {i} {why}");
                }
                var ui = director.GetComponent<UIManager>();
                bool cross = pictures && HasFlag("-crossAudit");
                var extra = i == 19 ? MachineId.Snowmobile : MachineId.Airboat;
                if (cross) Machines.Force(Machines.Info(extra).Key);
                director.HideStage();
                if (pictures)
                {
                    ui.ChooseMode((i+Levels.All.Length-1)%Levels.All.Length, _ => {});
                    yield return null;
                    PressModeButton(ui,"Boss Battle","Cycle",true);
                    if (cross) PressModeButton(ui,"Boss Battle","Vehicle",false);
                    yield return CaptureProof("selector.png");
                    PressModeButton(ui,"Boss Battle","Race",false);
                }
                else director.StartBoss(i);
                var rm = RaceManager.Instance;
                float deadline = Time.time + 16;
                while (rm.State != RaceState.Racing && Time.time < deadline) yield return null;
                if (rm.State != RaceState.Racing) throw new InvalidOperationException("Missing boss start");
                // Do not credit a trailing driver with a finish by timeout.
                rm.DeferFinish();
                if (cross)
                {
                    if (rm.PlayerProgress.Car.Machine != extra) throw new InvalidOperationException("Vehicle selection failed");
                    Debug.Log($"CROSS START {i} {extra} mode={rm.Mode}");
                }
                var duel = rm.Duel;
                var p = rm.PlayerProgress;
                var r = duel.Rival;
                int gates = rm.Track.Checkpoints.Count*rm.TotalLaps;
                Check(rm.Mode == RaceMode.Boss && director.CurrentLevel == i && rm.Racers.Count == 2 &&
                    p.IsPlayer && !r.IsPlayer && r.Car.Machine == prize && r.RacerName == BossBattles.For(i).Name &&
                    Machines.Info(prize).Price>0 && Machines.Fits(prize,rm.Track.Definition.Vehicle),"grid");
                Debug.Log($"BOSS START {i} {rm.Track.Definition.Name} theme={rm.Track.Definition.Theme} rival={r.RacerName} prize={Machines.Info(prize).Key}");
                p.Car.OnRespawned += () => playerResets++;
                r.Car.OnRespawned += () => rivalResets++;
                bool start = false, charge = false, burst = false;
                while (rm.State == RaceState.Racing && rm.RaceTime < 720)
                {
                    if (rm.FinishOrder.Count == 2)
                    {
                        rm.CompleteDeferredFinish();
                        break;
                    }
                    if (pictures)
                    {
                        if (!start && rm.RaceTime > 2.2f)
                        {
                            start = true;
                            yield return CaptureProof("duel.png");
                        }
                        if (!charge && duel.State == BossDuel.Phase.Charging && duel.Until-rm.RaceTime < 2.55f)
                        {
                            charge = true;
                            yield return CaptureProof("charge.png");
                        }
                        if (!burst && duel.State == BossDuel.Phase.Boosting && duel.Until-rm.RaceTime < 1.15f)
                        {
                            burst = true;
                            yield return CaptureProof("burst.png");
                        }
                    }
                    yield return null;
                }
                var report = director.LastReport;
                float rTime = r.FinishTime;
                bool win = p.Position == 1;
                CheckWorld(rm,i);
                Check(rm.State == RaceState.Finished && rm.FinishOrder.Count == 2 &&
                    p.CheckpointsPassed == gates && r.CheckpointsPassed == gates && p.Position+r.Position==3 &&
                    rm.FinishOrder[0] == (win ? p : r) && rm.FinishOrder[1] == (win ? r : p),"finish");
                Check(duel.Charges == rm.TotalLaps && duel.Boosts+duel.Stops==duel.Charges,"charge count");
                Check(report != null && report.Mode == RaceMode.Boss && report.LevelIndex == i &&
                    report.Order.Count==2 && report.PlayerFinished && report.BossRunnerUpFinished && report.PlayerPlace==p.Position &&
                    report.BossVehicleWon==win && report.Points.Total==Wallet.RaceReward(p.Position,report.CoinsCollected,false) +
                    (win ? BossBattles.FirstWinPoints : 0) && !report.UnlockedNextLevel,"result");

                // Exhaust all existing ownership and first-win combinations in memory.
                for (int mask = 0; mask < 16; ++mask)
                {
                    var score = new RaceReport { Mode = RaceMode.Boss, PlayerPlace = 1+(mask&1), PlayerFinished = (mask&2)==0 };
                    BossBattles.Score(score,(mask&4)!=0,(mask&8)!=0);
                    Check(score.BossVehicleWon == ((mask&11)==0) &&
                        score.Points.Boss == ((mask&7)==0 ? BossBattles.FirstWinPoints : 0),"payout");
                }
                if (pictures)
                {
                    yield return null;
                    yield return CaptureProof("results.png");
                    PressModeButton(ui,"Content","Retry",false);
                }
                else director.RestartRace();
                yield return null;
                CheckWorldReset(rm,i);
                Check(rm.Mode==RaceMode.Boss && rm.ActiveCount==2 && rm.RaceTime==0 && rm.Duel!=duel &&
                    rm.Duel.Charges==0 && rm.Duel.Rival.Car.Machine==prize,"restart");
                // Controlled hit while charging, plus a second hit which must not count twice.
                var test = rm.Duel;
                test.Rival.CheckpointsPassed = rm.Track.Checkpoints.Count-1;
                test.Step(0);
                director.ShowRaceHit(rm.PlayerProgress,test.Rival,PowerUpType.Rocket);
                test.Hit(2);
                test.Step(5);
                Check(test.Stops==1 && test.Charges==1 && test.Boosts==0,"interrupt");
                director.GoToMenu();
                yield return null;
                Check(director.CurrentLevel==original && director.Mode==RaceMode.Single && Wallet.Points==points &&
                    Levels.HighestUnlocked==campaign && Machines.Owns(prize)==owned && BossBattles.Cleared(i)==cleared,"menu or saves");
                if (errors>0) failures++;
                Debug.Log($"BOSS {(errors>0?"FAIL":"PASS")} {i} player={report?.PlayerTime:F2} rival={rTime:F2} win={win} playerResets={playerResets} bossResets={rivalResets} charges={duel.Charges} boosts={duel.Boosts} stops={duel.Stops} payoutChecks=16");
                yield return null;
            }
            Debug.Log($"BOSS COMPLETE tests={levels.Count} failures={failures}");
        }
    }
}
#endif
