#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace CartoonRacer
{
    public partial class AutoShot
    {
        // Real grid and level selection. No saved ownership or coins change during autoshot.
        static string FleetKey(int level)
        {
            switch (Levels.All[level].Vehicle)
            {
                case VehicleType.Bike: return "snow";
                case VehicleType.Plane: return "heli";
                case VehicleType.Boat: return "airboat";
                case VehicleType.Speedboat: return "quffa";
                case VehicleType.Tank: return null;
                default:
                    if (level == 1 || level == 12 || level == 15) return "icevan";
                    if (level == 16 || level == 17 || level == 19 || level == 22) return "monster";
                    if (level == 4 || level == 13 || level == 23 || level == 14) return "kart";
                    return "tuktuk";
            }
        }

        IEnumerator ProveMachine(RaceManager race, int level)
        {
            var player = race.PlayerProgress;
            var car = player.Car;
            var road = car.TrackRef;
            var key = Machines.Info(car.Machine).Key;
            void Check(bool ok, string what) =>
                Debug.Log($"FLEET {(ok ? "PASS" : "FAIL")} {key} {what}");
            Check((key == FleetKey(level) || Machines.CanChoose(level,car.Machine)) && car.Visual && car.Visual.CraftedMachineName == key, "body");
            Check(car.Visual && car.Visual.Driver != null && car.Visual.Machine == car.Machine, "driver and rig");
            CarController rival = null;
            int n = 0;
            foreach (var r in race.Racers)
            {
                r.GetComponent<AICarController>().enabled = false;
                r.Car.Input = default;
                if (r == player) continue;
                if (!rival) rival = r.Car;
                int park = RaceField.Offset(road, 0, 230 + n++ * 12);
                r.Car.Teleport(road.Point(park) + Vector3.up, Quaternion.LookRotation(road.Forward(park)));
            }
            car.IsPlayer = true;
            car.Input = new CarInput { Throttle = car.Vehicle == VehicleType.Plane ? .25f : 1 };
            yield return new WaitForSeconds(1.65f);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                yield return CaptureProof(key + ".png");
            Check(car.SpeedKmh > 7, $"moving={car.SpeedKmh:F1}kmh");

            void Place(float distance)
            {
                var point = car.transform.position + car.transform.forward * distance;
                rival.Teleport(point,car.transform.rotation);
                rival.Body.linearVelocity = car.Body.linearVelocity;
                rival.GetComponent<RacerProgress>().RoadIndex = road.NearestIndex(point);
                rival.ControlsEnabled = true;
                rival.Input = car.Input;
                rival.ShieldTimer = rival.GhostTimer = 0;
            }

            switch (car.Machine)
            {
                case MachineId.TukTuk:
                    Place(10);
                    Check(car.UseTrick() && !car.UseTrick() && car.TrickCooldown == 12, "horn cooldown");
                    int i = road.NearestIndex(rival.transform.position);
                    float x = Vector3.Dot(rival.transform.position - road.Point(i),road.Right(i));
                    yield return new WaitForSeconds(1.25f);
                    i = road.NearestIndex(rival.transform.position);
                    float dx = Mathf.Abs(x - Vector3.Dot(rival.transform.position - road.Point(i),road.Right(i)));
                    Check(dx > 1.8f && dx < 4.2f && !road.IsOffTrack(rival.transform.position,i), $"clearance={dx:F2}m");
                    break;
                case MachineId.MonsterTruck:
                    foreach (var o in FindObjectsByType<Crushable>())
                        if (o.TryGetComponent<Collider>(out var obstacle))
                        {
                            Check(Physics.GetIgnoreCollision(car.GetComponent<Collider>(),obstacle), "obstacle immunity");
                            break;
                        }
                    Place(5.5f);
                    rival.Body.mass = 900;
                    rival.Body.linearVelocity = Vector3.zero;
                    yield return new WaitForSeconds(.3f);
                    Check(rival.SquashedUntil > Time.time && Mathf.Approximately(rival.SlowMultiplier,.6f), "light contact");
                    var shell = car.GetComponent<BoxCollider>();
                    var seen = new System.Collections.Generic.HashSet<Type>();
                    foreach (var item in FindObjectsByType<Crushable>())
                    {
                        if (!item || item.Broken) continue;
                        var core = Array.Find(item.GetComponents<Collider>(), c => !c.isTrigger && c.enabled);
                        if (!core || !seen.Add(core.GetType())) continue;
                        var velocity = car.Body.linearVelocity;
                        var target = shell.bounds.center;
                        item.transform.position += target - core.bounds.center + car.transform.forward * 10;
                        Physics.SyncTransforms();
                        bool far = !item.RollOver(car,shell);
                        item.transform.position += target - core.bounds.center;
                        Physics.SyncTransforms();
                        bool broken = item.RollOver(car,shell);
                        Check(far && broken && item.Broken && !core.gameObject.activeInHierarchy &&
                            !item.RollOver(car,shell) && car.Body.linearVelocity == velocity,
                            "crushed once " + core.GetType().Name);
                    }
                    Check(seen.Count > 0, "debris contact");
                    break;
                case MachineId.IceVan:
                    Place(-9);
                    Check(car.UseTrick() && !car.UseTrick() && car.TrickCooldown == 10, "scoop cooldown");
                    yield return new WaitForSeconds(.36f);
                    Check(rival.Splashed > 1.5f, $"splash left={rival.Splashed:F2}");
                    yield return new WaitForSeconds(2);
                    Check(rival.Splashed == 0, "splash cleared");
                    break;
                case MachineId.Kart:
                    Check(Mathf.Approximately(car.DriftChargeRate,.95f), "charge rate");
                    Place(9);
                    for (int step = 0; step < 85 && car.DraftSeconds <= 0; step++)
                    {
                        rival.Body.position = car.Body.position + car.transform.forward * 9;
                        rival.Body.rotation = car.Body.rotation;
                        rival.Body.linearVelocity = car.Body.linearVelocity;
                        yield return new WaitForFixedUpdate();
                    }
                    Check(car.DraftSeconds >= 1.95f, $"draft remaining={car.DraftSeconds:F2}");
                    if (car.DraftSeconds > 0 && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                        yield return CaptureProof("slipstream.png");
                    Place(-15);
                    yield return new WaitForSeconds(2.1f);
                    Check(car.DraftSeconds == 0, "draft expired");
                    break;
                case MachineId.Snowmobile:
                    car.TouchIce(Vector3.right);
                    car.FreezeOnImpact(Vector3.back);
                    Check(car.FilmRemaining == 0 && car.IcyUntil <= Time.time && !car.Frozen, "ice protection");
                    break;
                case MachineId.Airboat:
                    if (car.LandAirboat)
                    {
                        Check(car.SkimmingLand && car.WaterContact == 0, "fan drive on land");
                        if (level != 20) break;
                        int ford = race.Track.Root.GetComponent<CourseEvents>().Signs[0];
                        void MoveToLane(float side)
                        {
                            car.Teleport(road.PointOffset(ford,side) + Vector3.up * .28f,
                                Quaternion.LookRotation(road.Forward(ford)));
                            player.RoadIndex = ford;
                            car.Input = new CarInput { Throttle = 1 };
                            Physics.SyncTransforms();
                        }
                        MoveToLane(-3f);
                        yield return new WaitForSeconds(.35f);
                        Check(car.InFord && car.WaterContact > .9f, "wet lane");
                        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                            yield return CaptureProof("ford.png");
                        MoveToLane(3f);
                        yield return new WaitForSeconds(.35f);
                        Check(car.SkimmingLand && car.WaterContact < .1f, "dry lane");
                        break;
                    }
                    car.EnterSandBank();
                    Check(car.SkimmingLand, "dry bank");
                    yield return new WaitForSeconds(.25f);
                    Check(!car.SkimmingLand, "back in water");
                    break;
                case MachineId.Helicopter:
                    car.Input = new CarInput { Handbrake = true };
                    yield return new WaitForSeconds(4.2f);
                    Check(car.SpeedKmh < 1 && player.StalledTime < .2f, $"hover speed={car.SpeedKmh:F2}");
                    car.Input.Steer = 1;
                    yield return new WaitForSeconds(.48f);
                    Check(Mathf.Abs(car.LateralSpeed - 12) < .35f, $"strafe={car.LateralSpeed:F2}m/s");
                    car.Input = default;
                    yield return new WaitForSeconds(1);
                    Check(car.ForwardSpeed > 3, $"resume={car.ForwardSpeed:F2}m/s");
                    break;
                case MachineId.Quffa:
                    float entry = car.ForwardSpeed;
                    var tracker = car.GetComponent<StuntTracker>();
                    int before = tracker ? tracker.TotalScore : 0;
                    Check(car.UseTrick(), "spin start");
                    yield return new WaitForSeconds(1.05f);
                    Check(car.ForwardSpeed >= entry * .95f, $"spin speed={entry:F1}->{car.ForwardSpeed:F1}");
                    Check(tracker && tracker.TotalScore >= before + 400, "spin points");
                    break;
            }
            int standard = car.Visual.GetComponentsInChildren<MeshRenderer>().Length;
            UpgradeParts.Apply(car.Visual,3,3,3,3);
            int added = car.Visual.GetComponentsInChildren<MeshRenderer>().Length - standard;
            Check(added > 0, $"upgrade meshes={added}");
            car.Visual.ClearUpgradeParts();
        }
    }
}
#endif
