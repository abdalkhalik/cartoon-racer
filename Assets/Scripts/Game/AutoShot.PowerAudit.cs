#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public partial class AutoShot
    {
        // A full player simulation with normal pickups, AI and checkpoints. Unlike a
        // timed editor smoke test this never ranks unfinished cars as finishers.
        IEnumerator AuditRaces(GameDirector director)
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Time.captureDeltaTime = 0.02f;
            var levels = ResolveLevels(_levelsArg);
            int seed = 12345;
            if (TryGetArg("-auditSeed", out var seedText) && !int.TryParse(seedText, out seed))
                throw new ArgumentException("Expected an integer after -auditSeed.");
            _safetyDeadline = Time.realtimeSinceStartup + 300f * levels.Count;
            foreach (int level in levels)
            {
                UnityEngine.Random.InitState(seed + level);
                Debug.Log($"AUDIT seed {level} {seed + level}");
                SelectLevelForShot(director, level);
                yield return null;
                director.StartRace();
                float timeout = Time.time + 15;
                while (RaceManager.Instance == null || RaceManager.Instance.State != RaceState.Racing)
                {
                    if (Time.time > timeout) throw new InvalidOperationException("Missing race start: " + level);
                    yield return null;
                }
                var rm = RaceManager.Instance;
                rm.DeferFinish();
                var layout = rm.Track.Definition;
                Debug.Log($"AUDIT course {level} length={rm.Track.Length:F1} width={layout.Width:F1} points={layout.ControlPoints.Length} start={Vector3.Distance(layout.ControlPoints[0], rm.Track.Waypoints.Point(0)):F2}");
                if (HasFlag("-auditRoute"))
                {
                    var route = new System.Text.StringBuilder($"AUDIT route {level} ");
                    foreach (var point in rm.Track.Waypoints.Points)
                        route.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                            "{0:F2},{1:F2},{2:F2} ", point.x, point.y, point.z);
                    Debug.Log(route.ToString());
                    int stacks = 0;
                    var gates = rm.Track.Root.Find("Factory towers");
                    if (gates != null) stacks = gates.childCount;
                    float span = Vector3.Distance(rm.Track.StartGrid[0].position,
                        rm.Track.StartGrid[rm.Track.StartGrid.Count - 1].position);
                    Debug.Log($"AUDIT variant {level} towers={stacks} night={(layout.NightFactory ? 1 : 0)} grid={span:F1} bridge={(layout.HasOverpass ? 1 : 0)}");
                }
                if (layout.Vehicle.IsWater())
                {
                    int logs = 0;
                    foreach (var mover in FindObjectsByType<MovingObstacle>())
                    {
                        if (mover.name != "FloatingLog") continue;
                        logs++;
                        float scale = mover.transform.lossyScale.x;
                        var boxes = mover.GetComponents<BoxCollider>();
                        if (boxes.Length != 2 || Mathf.Abs(scale - .5f) > .001f)
                            throw new InvalidOperationException("Unexpected floating log dimensions");
                        foreach (var box in boxes)
                        {
                            float expected = layout.Width * .25f * (box.isTrigger ? .9f : .78f);
                            if (Mathf.Abs(box.size.x * scale - expected) > .001f)
                                throw new InvalidOperationException("Unexpected floating log collision width");
                        }
                    }
                    Debug.Log($"AUDIT logs {level} count={logs} scale=0.5");
                }
                if (HasFlag("-powerProof"))
                {
                    yield return CheckDefences(rm, level);
                    director.GoToMenu();
                    yield break;
                }
                if (HasFlag("-powerTrials"))
                {
                    yield return MeasureImpacts();
                    director.GoToMenu();
                    yield break;
                }
                int resets = 0, flips = 0;
                var inverted = new bool[rm.Racers.Count];
                float longest = 0;
                var stopped = new float[rm.Racers.Count];
                var samples = new string[rm.Racers.Count];
                Debug.Log($"AUDIT start {level} {Levels.All[level].Name}");
                foreach (var rider in rm.Racers)
                {
                    rider.Car.OnRespawned += () => { resets++; Debug.Log($"AUDIT reset {level} {rider.GridSlot} {rider.RoadIndex} {rm.RaceTime:F2} {samples[rider.GridSlot]}"); };
                    rider.GetComponent<PowerUpUser>().OnPowerUsed += p =>
                        Debug.Log($"AUDIT use {level} {rider.GridSlot} {p} {rm.RaceTime:F2}");
                }
                while (rm.FinishOrder.Count < rm.Racers.Count && rm.RaceTime < 420f)
                {
                    for (int i = 0; i < rm.Racers.Count; ++i)
                    {
                        var r = rm.Racers[i];
                        if (r.Finished) continue;
                        if (r.Car.Vehicle == VehicleType.Car)
                        {
                            bool upsideDown = r.transform.up.y < 0f;
                            if (upsideDown && !inverted[i]) flips++;
                            inverted[i] = upsideDown;
                        }
                        if (Time.frameCount % 12 == 0)
                        {
                            var road = r.Car.TrackRef;
                            float side = Vector3.Dot(r.transform.position - road.Point(r.RoadIndex), road.Right(r.RoadIndex));
                            float angle = Vector3.SignedAngle(road.Forward(r.RoadIndex), r.transform.forward, Vector3.up);
                            samples[r.GridSlot] = $"side={side:F1} heading={angle:F0} speed={r.Car.SpeedKmh:F0} stall={r.StalledTime:F1} outside={r.OutOfBoundsTime:F1} up={r.transform.up.y:F1}";
                        }
                        stopped[i] = r.Car.SpeedKmh < 7.2f ? stopped[i] + Time.deltaTime : 0;
                        longest = Mathf.Max(longest, stopped[i]);
                        if (!float.IsFinite(r.Car.SpeedKmh)) throw new InvalidOperationException("Invalid speed");
                    }
                    yield return null;
                }
                foreach (var r in rm.Racers)
                    Debug.Log($"AUDIT racer {level} {r.GridSlot} {r.Finished} {r.FinishTime:F2} lap={r.Lap} wp={r.RoadIndex}");
                var events = rm.Track.Root.GetComponent<CourseEvents>();
                if (events != null && HasFlag("-auditRoute"))
                    Debug.Log($"AUDIT event {level} {events.Caption} lapsSeen={events.LapMask} triggers={events.TriggerMask} effects={events.Steps} openSteps={events.Choices} branches={events.CheckBranches()}");
                var flow = rm.Track.Root.GetComponent<VariantFeatures>();
                if (flow != null)
                    Debug.Log($"AUDIT flow {level} belts={flow.BeltCount} steps={flow.PushSteps} reverse={flow.ReverseSteps}");
                int aligned = 0, timedOut = 0;
                foreach (var r in rm.Racers)
                    if (r.TryGetComponent<AICarController>(out var ai))
                    {
                        aligned += ai.TankTurnsCompleted;
                        timedOut += ai.TankTurnsTimedOut;
                    }
                Debug.Log($"AUDIT handling {level} flips={flips} aligned={aligned} timeouts={timedOut}");
                Debug.Log($"AUDIT result {level} finish={rm.FinishOrder.Count}/{rm.Racers.Count} resets={resets} stopped={longest:F2} time={rm.RaceTime:F2}");
                director.GoToMenu();
                yield return null;
                yield return null;
            }
            Debug.Log("AUDIT complete");
        }

        IEnumerator CaptureProof(string name)
        {
            // A hidden player may have no swap chain to read from. Give the
            // live camera and HUD a render target for exactly one frame.
            Camera cam = Camera.main;
            var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var overlay = new List<Canvas>();
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                overlay.Add(canvas);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 0.1f;
            }
            var original = cam.targetTexture;
            cam.targetTexture = target;
            yield return null;
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = original;
            foreach (var canvas in overlay)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
            RenderTexture.ReleaseTemporary(target);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(_outDir, name), texture.EncodeToPNG());
            Destroy(texture);
        }

        IEnumerator CheckDefences(RaceManager race, int level)
        {
            var player = race.PlayerProgress.GetComponent<PowerUpUser>();
            PowerUpUser rival = null;
            foreach (var r in race.Racers)
            {
                r.GetComponent<AICarController>().enabled = false;
                r.Car.Input = new CarInput { Throttle = 0 };
                if (r != race.PlayerProgress && !rival) rival = r.GetComponent<PowerUpUser>();
            }
            bool proof = !Application.isBatchMode;
            int failures = 0;
            void Check(bool ok, string name)
            {
                if (!ok) failures++;
                Debug.Log($"PROOF {(ok ? "PASS" : "FAIL")} {name}");
            }
            var attack = new RaceAttack(rival, PowerUpType.Rocket);
            Check(!rival.Warn(attack), "No self-hit");
            Check(player.Warn(attack), "Warning accepted");
            yield return null;
            if (proof) yield return CaptureProof($"warning-{level}.png");
            yield return new WaitForSeconds(0.9f);
            Check(player.Protected && player.Car.SlowTimer > 0, "Rocket lands");
            Check(!player.Warn(new RaceAttack(rival, PowerUpType.Freeze)), "Repeat hit blocked");
            if (proof) yield return CaptureProof($"impact-{level}.png");
            yield return new WaitForSeconds(2.6f);
            Check(!player.Protected, "Protection expires");
            player.Warn(new RaceAttack(rival, PowerUpType.Freeze));
            yield return new WaitForSeconds(0.3f);
            player.Grant(PowerUpType.Shield);
            player.TryUse();
            yield return new WaitForSeconds(0.6f);
            Check(!player.Car.Frozen && !player.Car.ShieldActive, "Last-second shield");
            player.Warn(new RaceAttack(rival, PowerUpType.Freeze));
            player.Grant(PowerUpType.Ghost);
            player.TryUse();
            yield return new WaitForSeconds(0.9f);
            Check(!player.Car.Frozen && !player.Protected, "Ghost evades");
            player.Grant(PowerUpType.Tornado);
            player.TryUse();
            yield return new WaitForSeconds(0.24f);
            if (proof) yield return CaptureProof($"twister-{level}.png");
            // Keep the screenshot setup separate from these close-quarters cases.
            var road = player.Car.TrackRef;
            void Place(PowerUpUser user, int index, float side = 0)
            {
                user.Car.Teleport(road.PointOffset(index, side) + Vector3.up * 1.1f,
                    Quaternion.LookRotation(road.Forward(index)));
                user.Progress.RoadIndex = road.Wrap(index);
            }
            void Fire(PowerUpUser user, PowerUpType type, bool forward = false)
            {
                user.Grant(type);
                if (!user.TryUse(forward)) throw new InvalidOperationException("Could not use " + type);
            }
            Place(player, 52);
            Place(rival, 52, 1);
            rival.Grant(PowerUpType.Turbo);
            yield return new WaitForSeconds(0.12f);
            Check(player.Held == PowerUpType.Turbo && !rival.HasPower, "Ghost steals once");
            Fire(player, PowerUpType.Turbo);
            Check(player.Car.BoostTimer > 2.3f, "Turbo duration");
            player.Car.BoostTimer = 0;
            Place(rival, 60);
            Fire(player, PowerUpType.Magnet);
            yield return new WaitForSeconds(0.1f);
            Check(player.Car.MagnetDraft, "Magnet draft in range");
            Place(rival, 85);
            yield return new WaitForSeconds(0.1f);
            Check(!player.Car.MagnetDraft, "Magnet draft ends outside range");
            Place(player, 51);
            Place(rival, 51, 1);
            Fire(player, PowerUpType.Teleport);
            yield return new WaitForSeconds(0.1f);
            Check(road.NearestIndex(player.transform.position) == 78, "Warp 27 waypoints");
            Check(road.NearestIndex(rival.transform.position) == 78, "Following racer uses portal");
            Place(player, 93);
            Place(rival, 110);
            Fire(player, PowerUpType.Mine);
            Fire(player, PowerUpType.Oil);
            Fire(player, PowerUpType.Banana);
            Fire(player, PowerUpType.Shockwave);
            yield return new WaitForSeconds(0.5f);
            bool clear = true;
            foreach (var field in road.GetComponentsInChildren<RaceField>())
                if (field.name == "Oil" || field.name == "Mine" || field.name == "BananaPeel") clear = false;
            Check(clear, "Shockwave clears nearby traps");
            Fire(player, PowerUpType.Banana, true);
            yield return new WaitForSeconds(0.52f);
            int peels = 0;
            foreach (var field in road.GetComponentsInChildren<RaceField>())
                if (field.name == "BananaPeel" && Vector3.Distance(player.transform.position, field.transform.position) > 19) peels++;
            Check(peels == 3, "Three peels thrown forward");
            Place(player, 140);
            Fire(player, PowerUpType.FoamWall);
            foreach (var field in road.GetComponentsInChildren<RaceField>())
                if (field.name == "FoamWall")
                {
                    var collider = field.GetComponent<BoxCollider>();
                    Check(collider && !collider.isTrigger, "Foam blocks passage");
                    TankShell.Spawn(field.transform.position + Vector3.up * 2 - field.transform.forward * 4,
                        field.transform.forward, rival.Car);
                }
            yield return new WaitForSeconds(0.28f);
            Check(!road.transform.Find("FoamWall"), "Paint opens foam");
            Debug.Log($"PROOF COMPLETE failures={failures}");
        }

        // Paired runs on a private, flat strip away from race traffic. The unhit
        // and hit Roadsters start together, at full throttle, on identical surfaces.
        IEnumerator MeasureImpacts()
        {
            if (HasFlag("-classicTrials")) PhysicsSettings.TyreModelOverride = false;
            bool playerTrial = HasFlag("-playerTrials") || HasFlag("-noAssistTrials");
            if (playerTrial) PhysicsSettings.AssistOverride = HasFlag("-noAssistTrials") ? 0 : .7f;
            var root = new GameObject("ImpactTrials");
            var ground = root.AddComponent<BoxCollider>();
            ground.center = new Vector3(0, 299.5f, 0);
            ground.size = new Vector3(600, 1, 900);
            var road = root.AddComponent<WaypointTrack>();
            for (int z = -300; z < 300; z++) road.Points.Add(new Vector3(0, 300, z));
            road.Rebuild();
            var powers = new[] { PowerUpType.None, PowerUpType.Rocket, PowerUpType.Banana,
                PowerUpType.Oil, PowerUpType.Mine, PowerUpType.Freeze, PowerUpType.Shockwave,
                PowerUpType.Giant, PowerUpType.Tornado, PowerUpType.Whirlpool,
                PowerUpType.FoamWall, PowerUpType.Thundercloud, PowerUpType.Oil,
                PowerUpType.Oil, PowerUpType.Freeze, PowerUpType.Banana };
            var cars = new CarController[powers.Length];
            var results = new float[powers.Length];
            var peakSlip = new float[cars.Length];
            var speedMin = new float[cars.Length];
            var peakYaw = new float[cars.Length];
            var recovered = new float[cars.Length];
            var labels = new[] { "OilMirror", "OilCounter", "IcePatch", "BananaSlow" };
            for (int i = 0; i < cars.Length; i++)
            {
                var pose = new Pose(new Vector3((i - 8) * 30, 301.1f, -135), Quaternion.identity);
                var go = CarFactory.Spawn(0, "Trial", true, AIPersonality.Beginner, pose, root.transform, VehicleType.Car);
                go.GetComponent<AICarController>().enabled = false;
                var car = cars[i] = go.GetComponent<CarController>();
                car.ControlsEnabled = true;
                if (playerTrial) car.IsPlayer = true;
                car.TrackRef = road;
                car.Surface = SurfaceProfile.For(SurfaceType.Asphalt);
                car.Input = new CarInput { Throttle = 1 };
            }
            float start = Time.time;
            while (cars[0].transform.position.z < 0 && Time.time - start < 15) yield return null;
            var owner = cars[0].GetComponent<PowerUpUser>();
            Debug.Log($"TRIAL speed {cars[0].SpeedKmh:F2}");
            for (int i = 1; i < cars.Length; i++)
            {
                var user = cars[i].GetComponent<PowerUpUser>();
                user.Progress.RoadIndex = 300;
                var from = i == 12 ? Vector3.left : Vector3.right;
                if (i == 15) cars[i].Body.linearVelocity *= .5f;
                if (i == 14) cars[i].TouchIce(from);
                else user.ApplyRaceHit(new RaceAttack(owner, powers[i]), 1, from);
            }
            for (int i = 0; i < cars.Length; i++) speedMin[i] = cars[i].SpeedKmh;
            start = Time.time;
            while (Time.time - start < 12)
            {
                bool done = true;
                for (int i = 0; i < cars.Length; i++)
                {
                    if (results[i] > 0) continue;
                    done = false;
                    var car = cars[i];
                    float elapsed = Time.time - start;
                    if (i == 13) car.Input.Steer = elapsed > .08f && elapsed < .48f ? 1 : 0;
                    if (i == 14 && elapsed < 1.7f) car.TouchIce(Vector3.right);
                    float slip = Mathf.Atan2(car.LateralSpeed, car.ForwardSpeed) * Mathf.Rad2Deg;
                    if (Mathf.Abs(slip) > Mathf.Abs(peakSlip[i])) peakSlip[i] = slip;
                    speedMin[i] = Mathf.Min(speedMin[i], car.SpeedKmh);
                    peakYaw[i] = Mathf.Max(peakYaw[i], Mathf.Abs(car.Body.angularVelocity.y) * Mathf.Rad2Deg);
                    recovered[i] = slip;
                    if (cars[i].transform.position.z >= 130) results[i] = Time.time - start;
                }
                if (done) break;
                yield return null;
            }
            for (int i = 0; i < cars.Length; i++)
            {
                string label = i < 12 ? powers[i].ToString() : labels[i - 12];
                Debug.Log($"TRIAL {label} time={results[i]:F2} lost={results[i] - results[0]:F2} min={speedMin[i]:F1} slip={peakSlip[i]:F1} yaw={peakYaw[i]:F1} end={recovered[i]:F1}");
            }
            if (peakSlip[3] * peakSlip[12] >= 0 || Mathf.Abs(peakSlip[13]) >= Mathf.Abs(peakSlip[3])
                || Mathf.Abs(peakSlip[15]) >= Mathf.Abs(peakSlip[2]) || speedMin[3] > 70
                || speedMin[5] > 70 || speedMin[14] > 80 || Mathf.Abs(peakSlip[14]) < 10)
                Debug.LogError("TRIAL FAIL: side, countersteer, speed response or traction");
            for (int i = 0; i < cars.Length; i++)
                if (!(results[i] > 0) || Mathf.Abs(recovered[i]) > 5)
                    Debug.LogError($"TRIAL FAIL: recovery {i}");
            if (playerTrial) PhysicsSettings.AssistOverride = null;
            Destroy(root);
        }
    }
}
#endif
