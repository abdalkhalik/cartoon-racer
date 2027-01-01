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
            bool measure = HasFlag("-pcFps");
            Application.targetFrameRate = measure ? 60 : -1;
            Time.captureDeltaTime = measure ? 0 : .02f;
            var levels = ResolveLevels(_levelsArg);
            int seed = 12345;
            if (TryGetArg("-auditSeed", out var seedText) && !int.TryParse(seedText, out seed))
                throw new ArgumentException("Expected an integer after -auditSeed.");
            _safetyDeadline = Time.realtimeSinceStartup + 300f * levels.Count;
            if (HasFlag("-chaseAudit"))
            {
                yield return ChaseAudit(director,levels);
                yield break;
            }
            if (HasFlag("-panelAudit"))
            {
                yield return PanelAudit(director,levels);
                yield break;
            }
            if (HasFlag("-wifiAudit"))
            {
                yield return WifiAudit();
                yield break;
            }
            if (HasFlag("-dualAudit"))
            {
                yield return DualAudit(director,levels);
                yield break;
            }
            if (HasFlag("-eventAudit"))
            {
                yield return EventAudit(director,levels);
                yield break;
            }
            if (HasFlag("-phase6Audit"))
            {
                if(HasFlag("-arabicAudit")) RacerLabel.Choose(true,false);
                yield return FeatureAudit(director);
                if(HasFlag("-arabicAudit")) RacerLabel.Choose(false,false);
                yield break;
            }
            if (HasFlag("-bossAudit"))
            {
                yield return AuditBoss(director,levels,seed);
                yield break;
            }
            if (HasFlag("-knockoutAudit") || HasFlag("-relayAudit"))
            {
                yield return AuditModes(director,levels,seed);
                yield break;
            }
            foreach (int level in levels)
            {
                UnityEngine.Random.InitState(seed + level);
                Debug.Log($"AUDIT seed {level} {seed + level}");
                if (HasFlag("-fleetAudit")) Machines.Force(FleetKey(level));
                string boosted = null;
                if (TryGetArg("-boostPictures", out var rides))
                {
                    var keys = rides.Split(',');
                    boosted = keys[_boostShots++ % keys.Length];
                    Machines.Force(boosted);
                }
                SelectLevelForShot(director, level);
                yield return null;
                bool cross = HasFlag("-crossAudit");
                MachineId extra = level == 19 && !HasFlag("-landOnly") ? MachineId.Snowmobile : MachineId.Airboat;
                if (cross)
                {
                    Machines.Force(Machines.Info(extra).Key);
                    if (HasFlag("-crossPictures"))
                    {
                        director.HideStage();
                        var ui = director.GetComponent<UIManager>();
                        ui.ChooseMode(level, id => director.StartSelectedRace(id));
                        yield return null;
                        PressModeButton(ui,"Classic","Vehicle",false);
                        yield return CaptureProof("ride-" + level + ".png");
                        PressModeButton(ui,"Classic","Race",false);
                    }
                    else director.StartSelectedRace(extra);
                }
                else if (HasFlag("-tourAudit"))
                {
                    director.StartEvent(Expedition.Route(level % 8, level >= 8));
                    Debug.Log($"TOUR {level} {director.Track.Definition.Name} reverse={level>=8}");
                }
                else director.StartRace();
                float timeout = Time.time + 15;
                while (RaceManager.Instance == null || RaceManager.Instance.State != RaceState.Racing)
                {
                    if (Time.time > timeout) throw new InvalidOperationException("Missing race start: " + level);
                    yield return null;
                }
                var rm = RaceManager.Instance;
                rm.DeferFinish();
                if (cross)
                {
                    var testCar = rm.PlayerProgress.Car;
                    if (testCar.Machine != extra || (extra == MachineId.Airboat && !testCar.LandAirboat))
                        throw new InvalidOperationException("Missing cross-class vehicle");
                    Debug.Log($"CROSS START {level} {testCar.Machine} surface={testCar.Surface.Type}");
                    if (HasFlag("-crossPictures"))
                    {
                        while (rm.RaceTime < 3f) yield return null;
                        yield return CaptureProof("race-" + level + ".png");
                    }
                }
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
                if (HasFlag("-sceneryAudit"))
                {
                    while (rm.RaceTime < 3f) yield return null;
                    var ride = rm.PlayerProgress;
                    var car = ride.Car;
                    var path = rm.Track.Waypoints;
                    var site = rm.Track.Root.GetComponent<CourseEvents>();
                    int focus = site && site.Signs.Length > 0 ? site.Signs[0] : path.Count / 3;
                    foreach (var rider in rm.Racers)
                    {
                        rider.GetComponent<AICarController>().enabled = false;
                        rider.Car.Input = default;
                    }
                    int point = focus - (level == 20 || level == 18 || level == 17 || level == 5 ? 0 : 6);
                    car.Teleport(path.PointOffset(point,level == 20 ? -3f : 0) +
                        Vector3.up * (car.Vehicle == VehicleType.Plane ? 5f : .3f),
                        Quaternion.LookRotation(path.Forward(point)));
                    ride.RoadIndex = point;
                    Physics.SyncTransforms();
                    Camera.main.GetComponent<CameraFollow>()?.SnapBehindTarget();
                    yield return new WaitForSeconds(.34f);
                    yield return CaptureProof($"scene-{level}.png");
                    Debug.Log($"SCENE {level} {layout.Name} sample={point}");
                    director.GoToMenu();
                    yield return null;
                    yield return null;
                    continue;
                }
                if (HasFlag("-slowFrames"))
                {
                    yield return ListSlowFrames(rm, level);
                    director.GoToMenu();
                    yield return null;
                    yield return null;
                    continue;
                }
                if (boosted != null)
                {
                    yield return PictureBoost(rm, boosted + "-" + level);
                    director.GoToMenu();
                    yield return null;
                    yield return null;
                    continue;
                }
                if (HasFlag("-hazePictures"))
                {
                    yield return PictureHaze(rm, level);
                    director.GoToMenu();
                    yield return null;
                    yield return null;
                    continue;
                }
                if (HasFlag("-fleetProof"))
                {
                    yield return ProveMachine(rm, level);
                    director.GoToMenu();
                    yield return null;
                    yield return null;
                    continue;
                }
                if (HasFlag("-handlingProbe"))
                {
                    yield return ProbeHit(rm,level);
                    director.GoToMenu();
                    yield return null;
                    yield return null;
                    continue;
                }
                if (HasFlag("-powerProof"))
                {
                    yield return CheckDefences(rm, level);
                    director.GoToMenu();
                    yield break;
                }
                if (HasFlag("-powerTrials"))
                {
                    if (HasFlag("-surfaceProof")) yield return DrivePatches(rm);
                    yield return MeasureImpacts();
                    director.GoToMenu();
                    yield break;
                }
                if (measure)
                {
                    yield return SampleRaceFrames(level);
                    director.GoToMenu();
                    yield return null;
                    yield return null;
                    continue;
                }
                int resets = 0, flips = 0;
                var inverted = new bool[rm.Racers.Count];
                float longest = 0;
                var stopped = new float[rm.Racers.Count];
                var samples = new string[rm.Racers.Count];
                Debug.Log($"AUDIT start {level} {Levels.All[level].Name} machine={rm.PlayerProgress.Car.Machine}");
                int drafts = 0;
                float[] previousDraft = new float[rm.Racers.Count];
                foreach (var rider in rm.Racers)
                {
                    rider.Car.OnRespawned += () => { resets++; Debug.Log($"AUDIT reset {level} {rider.GridSlot} {rider.RoadIndex} {rm.RaceTime:F2} {samples[rider.GridSlot]}"); };
                    rider.GetComponent<PowerUpUser>().OnPowerUsed += p =>
                        Debug.Log($"AUDIT use {level} {rider.GridSlot} {p} {rm.RaceTime:F2}");
                }
                bool worldPictures = HasFlag("-worldShots");
                int captures = 0;
                while (rm.FinishOrder.Count < rm.Racers.Count && rm.RaceTime < 420f)
                {
                    if (worldPictures && ShouldCaptureWorld(rm,captures))
                    {
                        yield return CaptureProof($"course-{level}-{++captures}.png");
                        if (captures >= rm.TotalLaps) worldPictures = false;
                    }
                    for (int i = 0; i < rm.Racers.Count; ++i)
                    {
                        var r = rm.Racers[i];
                        if (r.Finished) continue;
                        if (previousDraft[i] <= 0 && r.Car.DraftSeconds > 0) drafts++;
                        previousDraft[i] = r.Car.DraftSeconds;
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
                if (HasFlag("-worldAudit")) CheckWorld(rm,level);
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
                Debug.Log($"AUDIT result {level} finish={rm.FinishOrder.Count}/{rm.Racers.Count} resets={resets} stopped={longest:F2} time={rm.RaceTime:F2} drafts={drafts}");
                if (HasFlag("-worldAudit"))
                {
                    director.RestartRace();
                    yield return null;
                    CheckWorldReset(rm,level);
                    if (cross && rm.PlayerProgress.Car.Machine != extra)
                        throw new InvalidOperationException("Lost machine on retry");
                }
                director.GoToMenu();
                yield return null;
                yield return null;
            }
            Debug.Log("AUDIT complete");
        }

        /// <summary>
        /// Drives a race in real time (with -pcFps) and names every single slow frame: when it came, whether memory was
        /// cleaned up in it, which powers were used just before and which pictures, meshes, materials and sounds are new.
        /// The shaders the graphics driver had to prepare stand in the log as "Compiled shader" lines.
        /// </summary>
        IEnumerator ListSlowFrames(RaceManager rm, int level)
        {
            UnityEngine.Rendering.GraphicsSettings.logWhenShaderIsCompiled = true;
            var known = new HashSet<EntityId>();
            string NewThings()
            {
                var names = new List<string>();
                foreach (var kind in new[] { typeof(Texture), typeof(Mesh), typeof(Material), typeof(AudioClip) })
                    foreach (var thing in Resources.FindObjectsOfTypeAll(kind))
                        if (known.Add(thing.GetEntityId())) names.Add(kind.Name[0] + ":" + thing.name);
                return names.Count > 14 ? names.Count + " new, " + string.Join("|", names.GetRange(0, 14)) : string.Join("|", names);
            }
            NewThings();
            float seconds = TryGetArg("-slowFrames", out var text) && float.TryParse(text, out var given) ? given : 50f;
            string recent = "";
            float at = 0;
            foreach (var rider in rm.Racers)
            {
                var slot = rider.GridSlot;
                rider.GetComponent<PowerUpUser>().OnPowerUsed += p => { recent += $" {p}({slot})"; at = Time.realtimeSinceStartup; };
            }
            var cam = Camera.main;
            var target = RenderTexture.GetTemporary(1920, 1080, 24);
            cam.targetTexture = target;
            int slow = 0, frames = 0, collected = GC.CollectionCount(0);
            double last = Time.realtimeSinceStartupAsDouble, start = last, worst = 0;
            while (last - start < seconds && rm.State == RaceState.Racing)
            {
                yield return null;
                if (Application.isBatchMode) cam.Render();
                double now = Time.realtimeSinceStartupAsDouble, ms = (now - last) * 1000;
                last = now;
                int gc = GC.CollectionCount(0);
                frames++;
                if (ms > 24)
                {
                    slow++;
                    Debug.Log($"SLOW {level} t={rm.RaceTime:F1} ms={ms:F1} gc={gc - collected} powers={(Time.realtimeSinceStartup - at < .4f ? recent : "")} new={NewThings()}");
                    last = Time.realtimeSinceStartupAsDouble;
                }
                if (Time.realtimeSinceStartup - at > .4f) recent = "";
                collected = gc;
                worst = Math.Max(worst, ms);
            }
            Debug.Log($"SLOWSUM {level} frames={frames} slow={slow} worst={worst:F1} quality={GraphicsQuality.Applied}");
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
        }

        IEnumerator SampleRaceFrames(int level)
        {
            // A background window can be occluded. Drive the actual camera and HUD
            // into a 1080p target, counting render callbacks against wall time.
            if (Time.captureDeltaTime != 0 || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("FPS test requires graphics and a real-time clock");
            var cam = Camera.main;
            if (!cam) throw new InvalidOperationException("Missing race camera");
            var original = cam.targetTexture;
            var target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default, Mathf.Max(1, GraphicsQuality.Asset.msaaSampleCount));
            var overlay = new List<Canvas>();
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                overlay.Add(canvas);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + .1f;
            }
            cam.targetTexture = target;
            var samples = new List<float>(512);
            int renders = 0;
            void EndCamera(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
            {
                if (camera == cam) ++renders;
            }
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += EndCamera;
            try
            {
                double start = 0, last = 0, warmup = Time.realtimeSinceStartupAsDouble;
                int previous = renders;
                do
                {
                    yield return null;
                    // In batch mode there may be no automatic render at all.
                    if (renders == previous)
                    {
                        Canvas.ForceUpdateCanvases();
                        cam.Render();
                    }
                    if (renders != previous + 1) throw new InvalidOperationException($"Unexpected camera render count {renders-previous}");
                    previous = renders;
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (start == 0)
                    {
                        if (now - warmup >= 3)
                        {
                            SaveSampleFrame(target, level);
                            start = last = Time.realtimeSinceStartupAsDouble;
                        }
                        continue;
                    }
                    samples.Add((float)((now - last) * 1000));
                    last = now;
                } while (start == 0 || last - start < 6);
                samples.Sort();
                int n = samples.Count;
                float p95 = samples[Mathf.CeilToInt(.95f * n) - 1];
                float p99 = samples[Mathf.CeilToInt(.99f * n) - 1];
                Debug.Log($"FPS {level} frames={n} seconds={last - start:F3} average={n / (last - start):F2} p95ms={p95:F2} p99ms={p99:F2} worstms={samples[n-1]:F2} " +
                    $"resolution={cam.pixelWidth}x{cam.pixelHeight} scale={GraphicsQuality.Asset.renderScale:F2} quality={GraphicsQuality.Applied} pipeline={GraphicsQuality.Asset.name} cap={Application.targetFrameRate}");
            }
            finally
            {
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= EndCamera;
                cam.targetTexture = original;
                foreach (var canvas in overlay)
                    if (canvas) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
                RenderTexture.ReleaseTemporary(target);
            }
        }

        void SaveSampleFrame(RenderTexture target, int level)
        {
            var previous = RenderTexture.active;
            var copy = RenderTexture.GetTemporary(640, 360, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(target, copy);
            RenderTexture.active = copy;
            var texture = new Texture2D(640, 360, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(copy);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(_outDir, $"sample-{level}.jpg"), texture.EncodeToJPG(90));
            Destroy(texture);
        }

        int _boostShots;

        /// <summary>
        /// The speed power on one vehicle: the start, the middle and the end as the player sees them, and the middle from
        /// close by. "-boostPictures scrambler,superbike" with "-autoshotLevels 2,9": one vehicle for each level.
        /// </summary>
        IEnumerator PictureBoost(RaceManager race, string name)
        {
            var car = race.PlayerProgress.Car;
            foreach (var r in race.Racers)
            {
                r.GetComponent<AICarController>().enabled = false;
                r.Car.Input = default;
                if (r != race.PlayerProgress) r.Car.Teleport(r.Car.transform.position + Vector3.down * 400f, Quaternion.identity);
            }
            car.IsPlayer = true;
            car.Input = new CarInput { Throttle = 1f };
            yield return new WaitForSeconds(1.2f);
            car.AddBoost(2.4f);
            PowerUpEffects.SpawnBoostFlames(car);
            yield return new WaitForSeconds(.08f);
            yield return CaptureProof(name + "-start.png");
            yield return new WaitForSeconds(.8f);
            yield return CaptureProof(name + "-middle.png");
            foreach (float side in new[] { 1f, -1f })
            {
                var eye = new GameObject("Eye").AddComponent<Camera>();
                eye.CopyFrom(Camera.main);
                eye.fieldOfView = 42f;
                Transform t = car.transform;
                eye.transform.position = t.position - t.forward * 5.2f + t.right * (3.4f * side) + Vector3.up * 1.9f;
                eye.transform.LookAt(t.position - t.forward * 1.1f + Vector3.up * .7f);
                SavePicture(eye, name + (side > 0f ? "-right.png" : "-left.png"));
                Destroy(eye.gameObject);
            }
            while (car.BoostTimer > .12f) yield return null;
            yield return CaptureProof(name + "-end.png");
        }

        void SavePicture(Camera eye, string name)
        {
            var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            eye.targetTexture = target;
            eye.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            eye.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(_outDir, name), texture.EncodeToPNG());
            Destroy(texture);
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
            if (!Application.isBatchMode) yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();
            // Screen-space overlays normally ignore the garage camera's off-axis projection.
            // Compensate only while drawing a hidden menu capture through that camera.
            var menus=HasFlag("-phase6Audit") ? GameObject.Find("MenuScreens")?.GetComponent<RectTransform>() : null;
            Vector2 offset=Vector2.zero;
            if (menus)
            {
                Matrix4x4 lens=cam.projectionMatrix;
                offset=new Vector2(lens.m02*menus.rect.width,lens.m12*menus.rect.height)*.5f;
                menus.anchoredPosition+=offset;
            }
            try { cam.Render(); }
            finally { if (menus) menus.anchoredPosition-=offset; }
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

        // Measure the same side strike while each vehicle uses its normal course controller.
        IEnumerator ProbeHit(RaceManager race, int level)
        {
            var player = race.PlayerProgress;
            var car = player.Car;
            var road = car.TrackRef;
            PowerUpUser owner = null;
            int n = 0;
            foreach (var rider in race.Racers)
            {
                rider.GetComponent<AICarController>().enabled = false;
                rider.Car.Input = default;
                if (rider == player) continue;
                if (!owner) owner = rider.GetComponent<PowerUpUser>();
                int park = RaceField.Offset(road, 0, 230 + n++ * 12);
                rider.Car.Teleport(road.Point(park) + Vector3.up, Quaternion.LookRotation(road.Forward(park)));
                rider.RoadIndex = park;
            }
            PhysicsSettings.AssistOverride = .7f;
            car.IsPlayer = true;
            car.ControlsEnabled = true;
            car.Input = new CarInput { Throttle = car.Vehicle == VehicleType.Plane ? .28f : 1 };
            // Keep the measurement on the start straight, clear of the first bend.
            yield return new WaitForSeconds(2.35f);
            PowerUpType type = car.Vehicle == VehicleType.Plane ? PowerUpType.Thundercloud :
                car.Vehicle.IsWater() ? PowerUpType.Whirlpool :
                car.Vehicle == VehicleType.Tank ? PowerUpType.FoamWall :
                car.Vehicle == VehicleType.Bike ? PowerUpType.Banana : PowerUpType.Rocket;
            float start = Time.time, entry = car.SpeedKmh, low = entry, yaw = 0, roll = 0, slip = 0;
            var facing = car.transform.forward;
            car.Input = new CarInput { Throttle = car.Vehicle == VehicleType.Plane ? 0 : 1 };
            if (!HasFlag("-coastProbe"))
                player.GetComponent<PowerUpUser>().ApplyRaceHit(new RaceAttack(owner, type), 1, car.transform.right);
            while (Time.time - start < 1.2f)
            {
                yield return null;
                low = Mathf.Min(low, car.SpeedKmh);
                yaw = Mathf.Max(yaw, Mathf.Abs(Vector3.SignedAngle(Vector3.ProjectOnPlane(facing,Vector3.up),
                    Vector3.ProjectOnPlane(car.transform.forward,Vector3.up),Vector3.up)));
                roll = Mathf.Max(roll, car.Vehicle == VehicleType.Bike ? Mathf.Abs(car.LeanDeg) : Mathf.Abs(Mathf.Asin(Mathf.Clamp(car.transform.right.y,-1,1)) * Mathf.Rad2Deg));
                slip = Mathf.Max(slip, Mathf.Abs(Mathf.Atan2(car.LateralSpeed,car.ForwardSpeed)*Mathf.Rad2Deg));
            }
            Debug.Log($"RESPONSE {level} vehicle={car.Vehicle} kind={type} start={entry:F1} min={low:F1} final={car.SpeedKmh:F1} heading={yaw:F1} bank={roll:F1} slip={slip:F1}");
        }

        IEnumerator DrivePatches(RaceManager race)
        {
            var player = race.PlayerProgress;
            var car = player.Car;
            var road = car.TrackRef;
            var cam = Camera.main.GetComponent<CameraFollow>();
            PowerUpUser owner = null;
            int n = 0;
            foreach (var rider in race.Racers)
            {
                rider.GetComponent<AICarController>().enabled = false;
                rider.Car.Input = default;
                if (rider == player) continue;
                if (!owner) owner = rider.GetComponent<PowerUpUser>();
                int park = RaceField.Offset(road, 0, 190 + n++ * 12);
                rider.Car.Teleport(road.Point(park) + Vector3.up, Quaternion.LookRotation(road.Forward(park)));
                rider.RoadIndex = park;
            }
            PhysicsSettings.AssistOverride = .7f;
            foreach (var kind in new[] { PowerUpType.Oil, PowerUpType.Freeze })
            {
                int entry = RaceField.Offset(road, 0, -20);
                car.Teleport(road.PointOffset(entry, .85f) + Vector3.up * 1.1f, Quaternion.LookRotation(road.Forward(entry)));
                player.RoadIndex = entry;
                player.StallAnchor = car.transform.position;
                player.StalledTime = 0;
                car.Input = new CarInput { Throttle = 1 };
                car.Body.linearVelocity = road.Forward(entry) * 27;
                if (cam) cam.SnapBehindTarget();
                int tip = RaceField.Offset(road, entry, kind == PowerUpType.Oil ? 67 : 72);
                owner.Car.Teleport(road.PointOffset(tip, 3) + Vector3.up, Quaternion.LookRotation(road.Forward(tip)));
                owner.Progress.RoadIndex = tip;
                var shot = new RaceAttack(owner, kind);
                var strip = RaceField.Deploy(shot, owner.Progress);
                int park = RaceField.Offset(road, tip, 125);
                owner.Car.Teleport(road.Point(park) + Vector3.up, Quaternion.LookRotation(road.Forward(park)));
                owner.Progress.RoadIndex = park;
                float start = Time.time, first = -1, speed = 0, min = 999, peak = 0, slipTime = 0, last = 0;
                bool captured = false;
                while (Time.time - start < 6)
                {
                    yield return null;
                    if (car.TyreFilm != kind)
                    {
                        if (first >= 0) break;
                        continue;
                    }
                    if (first < 0) { first = Time.time; speed = car.SpeedKmh; }
                    float slip = Mathf.Abs(Mathf.Atan2(car.LateralSpeed, car.ForwardSpeed)) * Mathf.Rad2Deg;
                    peak = Mathf.Max(peak, slip);
                    min = Mathf.Min(min, car.SpeedKmh);
                    if (slip > 8) slipTime += Time.deltaTime;
                    last = Time.time;
                    if (!captured && last - first > .48f)
                    {
                        captured = true;
                        yield return CaptureProof($"patch-{kind}.png");
                    }
                }
                Debug.Log($"PATCH {kind} tier={GraphicsQuality.Applied} start={speed:F1} min={min:F1} peak={peak:F1} slide={slipTime:F2} coated={last-first:F2} ownerSafe={owner.Car.TyreFilm == PowerUpType.None}");
                if (first < 0 || min >= speed || peak < 10 || !captured || owner.Car.TyreFilm != PowerUpType.None)
                    Debug.LogError($"PATCH FAIL {kind}");
                if (strip) Destroy(strip.gameObject);
                car.Input = default;
                yield return new WaitForSeconds(1.5f);
            }
            PhysicsSettings.AssistOverride = null;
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
            var attack = new RaceAttack(rival, PowerUpType.Freeze);
            Check(!rival.Warn(attack), "No self-hit");
            Check(player.Warn(attack), "Warning accepted");
            yield return null;
            if (proof) yield return CaptureProof($"warning-{level}.png");
            yield return new WaitForSeconds(0.9f);
            Check(player.Protected && player.Car.SlowTimer > 0, "Freeze lands after warning");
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
            Place(player, 35);
            Place(rival, 50);
            yield return new WaitForSeconds(3);
            var tornado = new RaceAttack(rival, PowerUpType.Tornado);
            player.Approach(PowerUpType.Tornado);
            yield return new WaitForSeconds(.92f);
            Check(!player.Car.Body.isKinematic && player.Incoming == PowerUpType.None && !tornado.Marked(player), "Near miss never lifts");
            player.Car.ShieldTimer = 3;
            Check(!player.TouchSurface(tornado, Vector3.right) && !player.Car.ShieldActive && !player.Car.Body.isKinematic, "Shield blocks tornado");
            Check(!player.TouchSurface(tornado, Vector3.right), "Same tornado cannot hit after shield");
            var direct = new RaceAttack(rival, PowerUpType.Tornado);
            Check(!rival.TouchSurface(direct, Vector3.right), "Tornado owner safe");
            Check(player.TouchSurface(direct, Vector3.right) && player.Car.Body.isKinematic && player.Protected, "Tornado lifts on contact");
            yield return new WaitForSeconds(1.5f);
            Check(!player.Car.Body.isKinematic && player.Car.Body.detectCollisions, "Tornado releases car");
            yield return new WaitForSeconds(1.2f);
            var close = new RaceAttack(rival, PowerUpType.Rocket);
            player.Approach(close.Type);
            Check(player.Incoming == close.Type && !close.Marked(player), "Approach never reserves the hit");
            player.Car.ShieldTimer = 3;
            Check(!player.TouchSurface(close, Vector3.forward) && !player.Car.ShieldActive
                && player.Incoming == PowerUpType.None, "Rocket absorbed on contact");
            Check(!player.TouchSurface(close, Vector3.forward), "Shielded rocket cannot hit again");
            var mine = new RaceAttack(rival, PowerUpType.Mine);
            Check(player.TouchSurface(mine, Vector3.forward) && player.Car.SlowTimer > 0
                && player.LastImpact == mine.Type && player.ImpactStart == Time.time, "Mine reacts in contact tick");
            Check(!player.TouchSurface(new RaceAttack(rival, PowerUpType.Banana),Vector3.right),
                "Contact cannot bypass recovery");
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
            ground.size = new Vector3(1600, 1, 900);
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
            bool steering = HasFlag("-steerTrials");
            bool centred = HasFlag("-centreTrials");
            var response = new float[cars.Length];
            var speedAtOne = new float[cars.Length];
            var labels = new[] { "OilMirror", "OilCounter", "IcePatch", "BananaSlow" };
            for (int i = 0; i < cars.Length; i++)
            {
                // Leave room for opposite skids to recover without hitting the next test car.
                var pose = new Pose(new Vector3((i - 8) * 85, 301.1f, -135), Quaternion.identity);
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
                var from = i == 12 ? Vector3.left : centred && i < 12 && i != 3 ? Vector3.forward : Vector3.right;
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
                    if (steering && i < 12)
                        car.Input.Steer = elapsed >= .12f && elapsed < .60f ? .8f : 0;
                    if (elapsed <= 1f) speedAtOne[i] = car.SpeedKmh;
                    if (elapsed <= .72f) response[i] = Mathf.DeltaAngle(0,car.transform.eulerAngles.y);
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
                Debug.Log($"TRIAL {label} time={results[i]:F2} lost={results[i] - results[0]:F2} min={speedMin[i]:F1} slip={peakSlip[i]:F1} yaw={peakYaw[i]:F1} end={recovered[i]:F1} heading={response[i]:F1} speed1={speedAtOne[i]:F1}");
            }
            if (steering || centred)
            {
                if (playerTrial) PhysicsSettings.AssistOverride = null;
                Destroy(root);
                yield break;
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
