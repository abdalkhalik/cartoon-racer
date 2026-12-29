#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public partial class AutoShot
    {
        static void PressModeButton(UIManager ui,string panel,string control,bool right)
        {
            foreach (var button in ui.GetComponentsInChildren<UnityEngine.UI.Button>())
            {
                if (button.name != control || button.transform.parent.name != panel) continue;
                if (right && button.transform.localPosition.x <= 0) continue;
                button.onClick.Invoke();
                return;
            }
            throw new InvalidOperationException($"Missing {panel} {control}");
        }

        IEnumerator AuditModes(GameDirector director, List<int> levels, int seed)
        {
            bool relay = HasFlag("-relayAudit");
            bool pictures = HasFlag("-modePictures");
            string mode = relay ? "Relay" : "Knockout";
            int failures = 0;
            foreach (int i in levels)
            {
                UnityEngine.Random.InitState(seed+i);
                int original = director.CurrentLevel;
                director.HideStage();
                var ui = director.GetComponent<UIManager>();
                bool cross = pictures && !relay && HasFlag("-crossAudit");
                var extra = i == 19 ? MachineId.Snowmobile : MachineId.Airboat;
                if (cross) Machines.Force(Machines.Info(extra).Key);
                if (pictures)
                {
                    ui.ChooseMode(0, _ => {});
                    yield return null;
                    for (int step=0; step<i; step++) PressModeButton(ui,mode,"Cycle",true);
                    if (cross) PressModeButton(ui,mode,"Vehicle",false);
                    yield return CaptureProof("selector.png");
                    PressModeButton(ui,mode,"Race",false);
                }
                else if (relay) director.StartRelay(i);
                else director.StartKnockout(i);
                var rm = RaceManager.Instance;
                float deadline = Time.time + 16;
                while (rm.State != RaceState.Racing && Time.time < deadline) yield return null;
                if (rm.State != RaceState.Racing) throw new InvalidOperationException("Missing mode start");
                if (relay) rm.DeferFinish();
                if (cross)
                {
                    if (rm.PlayerProgress.Car.Machine != extra) throw new InvalidOperationException("Vehicle selection failed");
                    Debug.Log($"CROSS START {i} {extra} mode={rm.Mode}");
                }
                int changes = 0, cuts = 0, resets = 0, shots = 0, errors = 0;
                int count = rm.Racers.Count;
                var clocks = new List<string>();
                void ResetCount()
                {
                    resets++;
                    Debug.Log($"MODE RESET {i} t={rm.RaceTime:F2} leg={rm.PlayerProgress.RelayLeg}");
                }
                void Check(bool value,string detail)
                {
                    if (value) return;
                    errors++;
                    Debug.LogError($"MODE CHECK {mode} {i} {detail}");
                }
                void Cut(RacerProgress r)
                {
                    ++cuts;
                    clocks.Add(r.FinishTime.ToString("F2"));
                    Check(r.Position == count-cuts+1 && r.Finished && !r.gameObject.activeSelf &&
                        rm.ActiveCount == count-cuts && PowerUpUser.ActiveRacers().Count == count-cuts && Mathf.Abs(rm.RaceTime - 30*cuts)<.05f, "cut");
                }
                void Swap(RacerProgress old,RacerProgress next)
                {
                    changes++;
                    Debug.Log($"SWAP {i} slot={old.GridSlot} leg={next.RelayLeg} time={rm.RaceTime:F2} speed={old.Car.SpeedKmh:F1}");
                    var before = old.GetComponent<PowerUpUser>();
                    var after = next.GetComponent<PowerUpUser>();
                    Check(next.RelayLeg == old.RelayLeg+1 && next.Car.Vehicle == (next.RelayLeg == 1 ?
                        rm.Track.Definition.Vehicle : VehicleType.Plane) && next.RiderId == old.RiderId &&
                        next.Position == old.Position && next.CheckpointsPassed == old.CheckpointsPassed &&
                        next.CheckpointsPassed == RelayCourse.Gate*next.RelayLeg &&
                        before.Coins == after.Coins && PowerUpTable.Suited(before.Current, next.Car.Vehicle) == after.Current &&
                        PowerUpTable.Suited(before.Next, next.Car.Vehicle) == after.Next &&
                        before.Rounds == after.Rounds && before.NextRounds == after.NextRounds, "handoff");
                    if (next.IsPlayer)
                        Check(next == rm.PlayerProgress && director.PlayerCar == next.Car &&
                            Mathf.Approximately(director.PlayerStunt.BoostBar,old.GetComponent<StuntTracker>().BoostBar),
                            "player handoff");
                    next.Car.OnRespawned += ResetCount;
                }
                director.OnRelaySwitch += Swap;
                rm.OnEliminated += Cut;
                foreach (var r in rm.Racers)
                {
                    r.Car.OnRespawned += ResetCount;
                    if (relay) Check(r.Car.Vehicle == VehicleType.Car, "start");
                }
                Debug.Log($"MODE START {mode} {i} {rm.Track.Definition.Name} length={rm.Track.Length:F0} racers={count}");
                float nextPicture = relay ? 3 : 26;
                int lastLeg = 0;
                float sample = 5;
                while (rm.State == RaceState.Racing && rm.RaceTime < (relay ? 260f : 125f))
                {
                    if (relay && rm.RaceTime > sample)
                    {
                        var p = rm.PlayerProgress;
                        Debug.Log($"LEG t={sample:F0} g={p.CheckpointsPassed} at={p.RoadIndex} spd={p.Car.SpeedKmh:F1} y={p.transform.position.y:F2} gas={p.Car.Input.Throttle:F2} aim={p.GetComponent<AICarController>().TargetSpeed:F1} brake={p.Car.Input.Handbrake} wheels={p.Car.GroundedWheels} off={p.Car.IsOffRoad} top={p.Car.TopSpeed}");
                        sample += 10;
                    }
                    if (relay && rm.FinishOrder.Count == count)
                    {
                        rm.CompleteDeferredFinish();
                        break;
                    }
                    if (pictures)
                    {
                        if (lastLeg != rm.PlayerProgress.RelayLeg)
                        {
                            lastLeg = rm.PlayerProgress.RelayLeg;
                            nextPicture = rm.RaceTime + 2.7f;
                        }
                        if (rm.RaceTime >= nextPicture)
                        {
                            yield return CaptureProof($"{mode}-{i}-{shots++}.png");
                            nextPicture = relay || shots >= 2 ? 999 : 33;
                        }
                    }
                    yield return null;
                }
                if (HasFlag("-worldAudit")) CheckWorld(rm,i);
                director.OnRelaySwitch -= Swap;
                rm.OnEliminated -= Cut;
                var report = director.LastReport;
                Check(relay ? rm.Track.Definition.RelayIndex == i : director.CurrentLevel == i,"selected course");
                Check(count==5 && rm.State == RaceState.Finished && rm.FinishOrder.Count == count &&
                    report != null && report.Mode == rm.Mode && report.Order.Count == count &&
                    report.PlayerPlace == rm.PlayerProgress.Position && report.CourseName == rm.Track.Definition.Name &&
                    report.Points.Total == Wallet.RaceReward(report.PlayerPlace,report.CoinsCollected,false),"result");
                Check(relay ? changes == 2*count : cuts == count-1, "event count");
                var positions = new HashSet<int>();
                foreach (var r in rm.Racers)
                {
                    Check(r.Finished && positions.Add(r.Position) && r.Position>=1 && r.Position<=count &&
                        rm.FinishOrder.Count>=r.Position && rm.FinishOrder[r.Position-1]==r, "order");
                    if (relay)
                    {
                        Check(r.RelayLeg==2 && r.CheckpointsPassed==rm.Track.Checkpoints.Count &&
                            r.Car.Vehicle==VehicleType.Plane, "finish");
                        clocks.Add(r.FinishTime.ToString("F2"));
                    }
                    if (errors>0) Debug.Log($"MODE DETAIL grid={r.GridSlot} gates={r.CheckpointsPassed} leg={r.RelayLeg} pos={r.Position} road={r.RoadIndex} time={r.FinishTime:F2}");
                }
                if (pictures)
                {
                    yield return null;
                    yield return CaptureProof($"{mode}-{i}-results.png");
                }
                string details = $"{mode} {i} time={rm.RaceTime:F2} changes={changes} cuts={cuts} resets={resets} place={rm.PlayerProgress.Position} times={string.Join(",",clocks)}";
                if (HasFlag("-modeRestart"))
                {
                    if (pictures) PressModeButton(ui,"Content","Retry",false);
                    else director.RestartRace();
                    yield return null;
                    if (HasFlag("-worldAudit")) CheckWorldReset(rm,i);
                    Check(rm.FinishOrder.Count == 0 && rm.ActiveCount == count && rm.RaceTime == 0 &&
                        rm.PlayerProgress.RelayLeg == 0 && !rm.PlayerProgress.Finished &&
                        rm.Mode == (relay ? RaceMode.Relay : RaceMode.Knockout), "restart");
                }
                director.GoToMenu();
                yield return null;
                Check(director.CurrentLevel == original && director.Mode==RaceMode.Single,"menu");
                if (errors>0) failures++;
                Debug.Log($"MODE {(errors>0 ? "FAIL" : "PASS")} {details}");
                yield return null;
            }
            Debug.Log($"MODE COMPLETE {mode} tests={levels.Count} failures={failures}");
        }
    }
}
#endif
