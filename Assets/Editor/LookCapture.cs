using System;
using System.Collections.Generic;
using System.IO;
using CartoonRacer;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Edit-mode before/after screenshot tool, run via:
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod CartoonRacerEditor.LookCapture.Run
    ///           [-lookOut Builds/LookShots]
    /// or from "Cartoon Racer/Capture Look Shots".
    /// Builds the first non-battle level for each TrackTheme, spawns 5 racers and renders a
    /// 1280x720 chase-view PNG for Classic, Balanced and Best tiers under the Mobile quality level.
    /// Ensures look assets via LookSetup.EnsureAssets() and never saves scenes.
    /// </summary>
    public static class LookCapture
    {
        const int Width = 1280;
        const int Height = 720;
        const int ChaseWaypoint = 12;
        const string MobileQualityName = "Mobile";

        static readonly LookTier[] ClassicTierOnly = { LookTier.Classic };
        static readonly LookTier[] StylizedTiers = { LookTier.Balanced, LookTier.Best };
        static readonly int[] SceneryChaseWaypoints = { 12, 60, 110 };

        struct SavedRenderState
        {
            public AmbientMode AmbientMode;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public bool Fog;
            public FogMode FogMode;
            public Color FogColor;
            public float FogStart;
            public float FogEnd;
            public Material Skybox;
            public Light Sun;
            public DefaultReflectionMode ReflectionMode;
        }

        [MenuItem("Cartoon Racer/Capture Look Shots", false, 12)]
        public static void Run()
        {
            LookSetup.EnsureAssets();

            string outDir = GetOutputDir();
            Directory.CreateDirectory(outDir);

            int savedQualityLevel = QualitySettings.GetQualityLevel();
            bool switchedQuality = false;

            SavedRenderState savedState = SaveRenderState();
            UnityEngine.Random.State savedRandomState = UnityEngine.Random.state;
            var disabledLights = DisableExistingDirectionalLights();

            RenderTexture rt = null;
            Texture2D tex = null;
            Camera activeCaptureCam = null;

            // URP's SingleCameraRequest bypasses UpdateVolumeFramework; refresh VolumeManager
            // inside beginCameraRendering so every tier picks up our global Volume cleanly.
            Action<ScriptableRenderContext, Camera> onBeginCamera = (ctx, cam) =>
            {
                if (cam != activeCaptureCam) return;
                if (!VolumeManager.instance.isInitialized) return;
                VolumeManager.instance.ResetMainStack();
                var data = cam.GetUniversalAdditionalCameraData();
                LayerMask mask = data != null ? data.volumeLayerMask : (LayerMask)1;
                VolumeManager.instance.Update(cam.transform, mask);
            };

            int imageCount = 0;

            try
            {
                int mobileQualityIndex = FindQualityLevelIndex(MobileQualityName);
                if (mobileQualityIndex >= 0)
                {
                    QualitySettings.SetQualityLevel(mobileQualityIndex, true);
                    switchedQuality = true;
                }
                else
                {
                    Debug.LogWarning("[LookCapture] Quality level '" + MobileQualityName + "' not found; using current quality level.");
                }

                int activeLevel = QualitySettings.GetQualityLevel();
                string[] qualityNames = QualitySettings.names;
                string activeQualityName = (qualityNames != null && activeLevel >= 0 && activeLevel < qualityNames.Length)
                    ? qualityNames[activeLevel]
                    : activeLevel.ToString();
                RenderPipelineAsset activeRp = GraphicsSettings.currentRenderPipeline;
                string activeRpName = activeRp != null ? activeRp.name : "<none>";
                Debug.Log("[LookCapture] Active quality level: " + activeQualityName + ", render pipeline: " + activeRpName);

                var rtDesc = new RenderTextureDescriptor(Width, Height, RenderTextureFormat.ARGB32, 24)
                {
                    sRGB = true,
                    msaaSamples = 1
                };
                rt = new RenderTexture(rtDesc);
                rt.Create();

                tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
                RenderPipelineManager.beginCameraRendering += onBeginCamera;

                var themes = (TrackTheme[])Enum.GetValues(typeof(TrackTheme));
                int themeNum = 0;

                for (int t = 0; t < themes.Length; t++)
                {
                    TrackTheme theme = themes[t];
                    LevelDef level = FindFirstLevelForTheme(theme);
                    if (level == null) continue;

                    themeNum++;

                    // Rebuild Classic separately from Balanced/Best so Classic captures keep the
                    // original slab, primitive scenery and cars while Balanced/Best capture the
                    // stylized terrain, scenery kit and car kit.
                    CaptureThemeTierGroup(level, theme, themeNum, LookTier.Classic, ClassicTierOnly,
                        outDir, rt, tex, c => activeCaptureCam = c, ref imageCount);
                    CaptureThemeTierGroup(level, theme, themeNum, LookTier.Balanced, StylizedTiers,
                        outDir, rt, tex, c => activeCaptureCam = c, ref imageCount);
                }
            }
            finally
            {
                RenderPipelineManager.beginCameraRendering -= onBeginCamera;
                LookSettings.Override = null;
                WorldLook.Cleanup();

                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (tex != null)
                    UnityEngine.Object.DestroyImmediate(tex);

                RestoreDirectionalLights(disabledLights);
                RestoreRenderState(savedState);
                UnityEngine.Random.state = savedRandomState;

                if (switchedQuality)
                    QualitySettings.SetQualityLevel(savedQualityLevel, true);
            }

            Debug.Log("LOOK CAPTURE DONE: " + imageCount + " images");
        }

        static void CaptureThemeTierGroup(LevelDef level, TrackTheme theme, int themeNum,
                                          LookTier buildTier, LookTier[] renderTiers,
                                          string outDir, RenderTexture rt, Texture2D tex,
                                          Action<Camera> setActiveCam, ref int imageCount)
        {
            GameObject root = new GameObject("LookCapture_" + theme + "_" + buildTier);
            try
            {
                LookSettings.Override = buildTier;
                UnityEngine.Random.InitState(10007 + (int)theme * 997);

                TrackDefinition def = level.MakeDef();
                BuiltTrack track = TrackBuilder.Generate(def, root.transform);
                var obstacles = root.AddComponent<ObstacleManager>();
                obstacles.BuildFor(track);

                GameObject heroCar = SpawnCaptureGrid(track, level, root.transform);

                Vector3 carPos, camPos, camTarget;
                Quaternion carRot;
                ComputeChasePose(track, def, ChaseWaypoint, out carPos, out carRot, out camPos, out camTarget);

                var sunGo = new GameObject("CaptureSun");
                sunGo.transform.SetParent(root.transform, false);
                var sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;

                var camGo = new GameObject("CaptureCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 62f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 750f;
                cam.allowHDR = true;
                cam.GetUniversalAdditionalCameraData();
                setActiveCam(cam);

                FrameHeroCar(heroCar, carPos, carRot, cam, camPos, camTarget);
                Bounds worldBounds = WorldLook.ComputeWorldBounds(track.Root, track.Waypoints);

                // Warm-up render so URP shaders, shadows and render-target state settle cleanly.
                LookSettings.Override = renderTiers[0];
                WorldLook.Apply(def, cam, sun, worldBounds);
                RefreshVolumeStack(cam);
                RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });

                for (int k = 0; k < renderTiers.Length; k++)
                {
                    LookTier tier = renderTiers[k];
                    FrameHeroCar(heroCar, carPos, carRot, cam, camPos, camTarget);

                    LookSettings.Override = tier;
                    WorldLook.Apply(def, cam, sun, worldBounds);
                    string fileName = string.Format("{0:00}-{1}-{2}.png", themeNum, theme, tier);
                    CaptureShowroomShot(cam, rt, tex, Path.Combine(outDir, fileName));
                    imageCount++;
                }
            }
            finally
            {
                setActiveCam(null);
                WorldLook.Cleanup();
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [MenuItem("Cartoon Racer/Capture Scenery", false, 14)]
        public static void RunScenery()
        {
            LookSetup.EnsureAssets();

            string outDir = GetOutputDir();
            Directory.CreateDirectory(outDir);

            int savedQualityLevel = QualitySettings.GetQualityLevel();
            bool switchedQuality = false;

            SavedRenderState savedState = SaveRenderState();
            UnityEngine.Random.State savedRandomState = UnityEngine.Random.state;
            var disabledLights = DisableExistingDirectionalLights();

            RenderTexture rt = null;
            Texture2D tex = null;
            Camera activeCaptureCam = null;
            GameObject root = null;

            Action<ScriptableRenderContext, Camera> onBeginCamera = (ctx, cam) =>
            {
                if (cam != activeCaptureCam) return;
                if (!VolumeManager.instance.isInitialized) return;
                VolumeManager.instance.ResetMainStack();
                var data = cam.GetUniversalAdditionalCameraData();
                LayerMask mask = data != null ? data.volumeLayerMask : (LayerMask)1;
                VolumeManager.instance.Update(cam.transform, mask);
            };

            int imageCount = 0;

            try
            {
                int mobileQualityIndex = FindQualityLevelIndex(MobileQualityName);
                if (mobileQualityIndex >= 0)
                {
                    QualitySettings.SetQualityLevel(mobileQualityIndex, true);
                    switchedQuality = true;
                }
                else
                {
                    Debug.LogWarning("[LookCapture] Quality level '" + MobileQualityName + "' not found; using current quality level.");
                }

                var rtDesc = new RenderTextureDescriptor(Width, Height, RenderTextureFormat.ARGB32, 24)
                {
                    sRGB = true,
                    msaaSamples = 1
                };
                rt = new RenderTexture(rtDesc);
                rt.Create();

                tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
                RenderPipelineManager.beginCameraRendering += onBeginCamera;

                List<TrackTheme> themes = GetSceneryThemes();
                for (int tIdx = 0; tIdx < themes.Count; tIdx++)
                {
                    TrackTheme theme = themes[tIdx];
                    LevelDef level = FindFirstLevelForTheme(theme);
                    if (level == null)
                    {
                        Debug.LogError("[LookCapture] No non-battle level found for TrackTheme." + theme + ".");
                        continue;
                    }

                    root = new GameObject("LookCapture_Scenery_" + theme);
                    try
                    {
                        LookSettings.Override = LookTier.Balanced;
                        UnityEngine.Random.InitState(10007 + (int)theme * 997);

                        TrackDefinition def = level.MakeDef();
                        BuiltTrack track = TrackBuilder.Generate(def, root.transform);
                        var obstacles = root.AddComponent<ObstacleManager>();
                        obstacles.BuildFor(track);

                        GameObject heroCar = SpawnCaptureGrid(track, level, root.transform);

                        var sunGo = new GameObject("ScenerySun");
                        sunGo.transform.SetParent(root.transform, false);
                        var sun = sunGo.AddComponent<Light>();
                        sun.type = LightType.Directional;

                        var camGo = new GameObject("SceneryCamera");
                        camGo.transform.SetParent(root.transform, false);
                        var cam = camGo.AddComponent<Camera>();
                        cam.fieldOfView = 62f;
                        cam.nearClipPlane = 0.3f;
                        cam.farClipPlane = 950f;
                        cam.allowHDR = true;
                        cam.GetUniversalAdditionalCameraData();
                        activeCaptureCam = cam;

                        Bounds worldBounds = WorldLook.ComputeWorldBounds(track.Root, track.Waypoints);
                        WorldLook.Apply(def, cam, sun, worldBounds);

                        // Warm-up render at waypoint 12 before saving views.
                        Vector3 carPos, camPos, camTarget;
                        Quaternion carRot;
                        ComputeChasePose(track, def, SceneryChaseWaypoints[0], out carPos, out carRot, out camPos, out camTarget);
                        FrameHeroCar(heroCar, carPos, carRot, cam, camPos, camTarget);
                        RefreshVolumeStack(cam);
                        RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });

                        // Views 1-3: race chase views spread along the track (waypoints 12, 60, 110).
                        for (int i = 0; i < SceneryChaseWaypoints.Length; i++)
                        {
                            ComputeChasePose(track, def, SceneryChaseWaypoints[i], out carPos, out carRot, out camPos, out camTarget);
                            FrameHeroCar(heroCar, carPos, carRot, cam, camPos, camTarget);
                            string filePath = Path.Combine(outDir, string.Format("scenery-{0}-{1}.png", theme, i + 1));
                            CaptureShowroomShot(cam, rt, tex, filePath);
                            imageCount++;
                        }

                        // View 4: high wide overview shot of the whole world.
                        int wideWp = FindSoutheastWaypoint(track.Waypoints);
                        Vector3 wideOrigin = theme == TrackTheme.Riverside
                            ? track.Waypoints.Point(wideWp) + new Vector3(55f, 68f, -155f)
                            : track.Waypoints.Point(wideWp) + Vector3.up * 60f;
                        Vector3 wideTarget = theme == TrackTheme.Riverside
                            ? track.Center + new Vector3(15f, 4f, -45f)
                            : track.Center + Vector3.up * 6f;

                        ComputeChasePose(track, def, SceneryChaseWaypoints[0], out carPos, out carRot, out camPos, out camTarget);
                        cam.fieldOfView = 56f;
                        FrameHeroCar(heroCar, carPos, carRot, cam, wideOrigin, wideTarget);
                        CaptureShowroomShot(cam, rt, tex, Path.Combine(outDir, string.Format("scenery-{0}-4.png", theme)));
                        imageCount++;
                    }
                    finally
                    {
                        activeCaptureCam = null;
                        WorldLook.Cleanup();
                        if (root != null)
                        {
                            UnityEngine.Object.DestroyImmediate(root);
                            root = null;
                        }
                    }
                }
            }
            finally
            {
                activeCaptureCam = null;
                RenderPipelineManager.beginCameraRendering -= onBeginCamera;
                LookSettings.Override = null;
                WorldLook.Cleanup();

                if (root != null)
                    UnityEngine.Object.DestroyImmediate(root);

                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (tex != null)
                    UnityEngine.Object.DestroyImmediate(tex);

                RestoreDirectionalLights(disabledLights);
                RestoreRenderState(savedState);
                UnityEngine.Random.state = savedRandomState;

                if (switchedQuality)
                    QualitySettings.SetQualityLevel(savedQualityLevel, true);
            }

            Debug.Log("SCENERY CAPTURE DONE: " + imageCount + " images");
        }

        static GameObject SpawnCaptureGrid(BuiltTrack track, LevelDef level, Transform parent)
        {
            int spawnCount = Mathf.Min(5, track.StartGrid.Count);
            GameObject heroCar = null;
            for (int slot = 0; slot < spawnCount; slot++)
            {
                Pose pose = track.StartGrid[slot];
                var carGo = CarFactory.Spawn(
                    slot % Palette.CarBody.Length,
                    "CaptureRacer" + slot,
                    slot == 0,
                    AIPersonality.Speedy,
                    pose,
                    parent,
                    level.Vehicle);

                var controller = carGo.GetComponent<CarController>();
                if (controller != null)
                {
                    controller.Init();
                    controller.ConfigureVehicle(level.Vehicle);
                }

                if (slot == 0) heroCar = carGo;
            }
            return heroCar;
        }

        static void ComputeChasePose(BuiltTrack track, TrackDefinition def, int waypointIndex,
                                     out Vector3 carPos, out Quaternion carRot,
                                     out Vector3 camPos, out Vector3 camTarget)
        {
            int wpIdx = track.Waypoints.Wrap(waypointIndex);
            Vector3 wpPos = track.Waypoints.Point(wpIdx);
            Vector3 wpFwd = track.Waypoints.Forward(wpIdx);
            wpFwd.y = 0f;
            if (wpFwd.sqrMagnitude < 0.0001f) wpFwd = Vector3.forward;
            wpFwd.Normalize();

            float rideY = def.Vehicle == VehicleType.Plane ? 4.6f : 0.4f;
            carPos = wpPos + Vector3.up * rideY;
            carRot = Quaternion.LookRotation(wpFwd, Vector3.up);
            camPos = carPos - wpFwd * 7f + Vector3.up * 3f;
            camTarget = carPos + wpFwd * 12f;
        }

        static int FindSoutheastWaypoint(WaypointTrack waypoints)
        {
            if (waypoints == null || waypoints.Count == 0) return 0;
            int best = 0;
            float bestScore = float.MinValue;
            for (int i = 0; i < waypoints.Count; i++)
            {
                Vector3 p = waypoints.Point(i);
                float score = p.x - p.z;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        [MenuItem("Cartoon Racer/Capture Showroom", false, 13)]
        public static void RunShowroom()
        {
            LookSetup.EnsureAssets();

            string outDir = GetOutputDir();
            Directory.CreateDirectory(outDir);

            int savedQualityLevel = QualitySettings.GetQualityLevel();
            bool switchedQuality = false;

            SavedRenderState savedState = SaveRenderState();
            UnityEngine.Random.State savedRandomState = UnityEngine.Random.state;
            var disabledLights = DisableExistingDirectionalLights();

            RenderTexture rt = null;
            Texture2D tex = null;
            Camera activeCaptureCam = null;
            GameObject root = null;

            Action<ScriptableRenderContext, Camera> onBeginCamera = (ctx, cam) =>
            {
                if (cam != activeCaptureCam) return;
                if (!VolumeManager.instance.isInitialized) return;
                VolumeManager.instance.ResetMainStack();
                var data = cam.GetUniversalAdditionalCameraData();
                LayerMask mask = data != null ? data.volumeLayerMask : (LayerMask)1;
                VolumeManager.instance.Update(cam.transform, mask);
            };

            int imageCount = 0;

            try
            {
                int mobileQualityIndex = FindQualityLevelIndex(MobileQualityName);
                if (mobileQualityIndex >= 0)
                {
                    QualitySettings.SetQualityLevel(mobileQualityIndex, true);
                    switchedQuality = true;
                }
                else
                {
                    Debug.LogWarning("[LookCapture] Quality level '" + MobileQualityName + "' not found; using current quality level.");
                }

                var rtDesc = new RenderTextureDescriptor(Width, Height, RenderTextureFormat.ARGB32, 24)
                {
                    sRGB = true,
                    msaaSamples = 1
                };
                rt = new RenderTexture(rtDesc);
                rt.Create();

                tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
                RenderPipelineManager.beginCameraRendering += onBeginCamera;

                UnityEngine.Random.InitState(20261);

                root = new GameObject("LookCapture_Showroom");

                // Flat neutral grey floor with top surface at y = 0.
                Build.Part("ShowroomGround", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, -0.25f, 0f), new Vector3(140f, 0.5f, 140f),
                    MatFactory.Solid(new Color(0.52f, 0.54f, 0.57f), 0.18f));

                var sunGo = new GameObject("ShowroomSun");
                sunGo.transform.SetParent(root.transform, false);
                var sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;

                var camGo = new GameObject("ShowroomCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 45f;
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 400f;
                cam.allowHDR = true;
                cam.GetUniversalAdditionalCameraData();
                activeCaptureCam = cam;

                LevelDef sunnyLevel = FindFirstLevelForTheme(TrackTheme.SunnyMeadow);
                TrackDefinition def = sunnyLevel != null
                    ? sunnyLevel.MakeDef()
                    : new TrackDefinition { Theme = TrackTheme.SunnyMeadow, Sky = Palette.Sky, Ground = Palette.Grass };

                // Force Balanced tier before spawning so CarFactory uses CarKitBuilder.
                LookSettings.Override = LookTier.Balanced;

                var archetypes = (CarArchetype[])Enum.GetValues(typeof(CarArchetype));
                var cars = new GameObject[archetypes.Length];
                for (int i = 0; i < archetypes.Length; i++)
                {
                    CarArchetype arch = archetypes[i];
                    int colorIndex = CarArchetypes.FirstIndexFor(arch);
                    var carGo = CarFactory.Spawn(
                        colorIndex,
                        arch.ToString(),
                        true,
                        AIPersonality.Speedy,
                        Pose.identity,
                        root.transform,
                        VehicleType.Car,
                        machine: arch == CarArchetype.Hypercar ? MachineId.Hypercar : (MachineId?)null);

                    var controller = carGo.GetComponent<CarController>();
                    if (controller != null)
                    {
                        controller.Init();
                        controller.ConfigureVehicle(VehicleType.Car);
                    }

                    carGo.SetActive(false);
                    cars[i] = carGo;
                }

                Bounds worldBounds = new Bounds(Vector3.zero, new Vector3(120f, 60f, 120f));
                WorldLook.Apply(def, cam, sun, worldBounds);
                RefreshVolumeStack(cam);

                // SunnyMeadow sun sits in (-X, +Y, -Z); placing camera at (+3.35, 1.60, -4.35) (~5.5 m)
                // gives sunlit studio key lighting for both front (car yaw 180°) and rear (car yaw 0°) views.
                Vector3 soloCamPos = new Vector3(3.35f, 1.60f, -4.35f);
                Vector3 soloTarget = new Vector3(0f, 0.98f, 0f);
                Quaternion frontYaw = Quaternion.Euler(0f, 180f, 0f);
                Quaternion rearYaw = Quaternion.identity;

                // Throwaway warm-up frame so URP shaders, reflection probe and shadows settle cleanly.
                if (cars.Length > 0 && cars[0] != null)
                {
                    FrameHeroCar(cars[0], Vector3.zero, frontYaw, cam, soloCamPos, soloTarget);
                    RefreshVolumeStack(cam);
                    var warmup = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                    RenderPipeline.SubmitRenderRequest(cam, warmup);
                    cars[0].SetActive(false);
                }

                // Individual three-quarter front and rear renders for each archetype.
                for (int i = 0; i < archetypes.Length; i++)
                {
                    CarArchetype arch = archetypes[i];
                    GameObject car = cars[i];
                    if (car == null) continue;

                    FrameHeroCar(car, Vector3.zero, frontYaw, cam, soloCamPos, soloTarget);
                    CaptureShowroomShot(cam, rt, tex, Path.Combine(outDir, "car-" + arch + "-front.png"));
                    imageCount++;

                    FrameHeroCar(car, Vector3.zero, rearYaw, cam, soloCamPos, soloTarget);
                    CaptureShowroomShot(cam, rt, tex, Path.Combine(outDir, "car-" + arch + "-rear.png"));
                    imageCount++;

                    car.SetActive(false);
                }

                // Lineup render: all four archetypes side by side from the front three-quarter angle.
                const float spacing = 2.85f;
                float startX = -0.5f * (cars.Length - 1) * spacing;
                for (int i = 0; i < cars.Length; i++)
                {
                    if (cars[i] == null) continue;
                    Vector3 pos = new Vector3(startX + i * spacing, 0f, 0f);
                    FrameHeroCar(cars[i], pos, frontYaw, cam, new Vector3(4.8f, 2.25f, -9.6f), new Vector3(0f, 0.95f, 0f));
                }
                CaptureShowroomShot(cam, rt, tex, Path.Combine(outDir, "car-lineup.png"));
                imageCount++;

                // Every other vehicle type (planes, boats, speedboats, bikes, tanks) from both sides,
                // framed further out because they are larger than the cars.
                for (int i = 0; i < cars.Length; i++) if (cars[i] != null) cars[i].SetActive(false);
                var otherTypes = new[] { VehicleType.Plane, VehicleType.Boat, VehicleType.Speedboat, VehicleType.Bike, VehicleType.Tank };
                for (int v = 0; v < otherTypes.Length; v++)
                {
                    VehicleType vt = otherTypes[v];
                    var vGo = CarFactory.Spawn(v + 1, vt.ToString(), true, AIPersonality.Speedy, Pose.identity, root.transform, vt);
                    var vController = vGo.GetComponent<CarController>();
                    if (vController != null)
                    {
                        vController.Init();
                        vController.ConfigureVehicle(vt);
                    }
                    float scale = (vt == VehicleType.Plane || vt == VehicleType.Tank) ? 1.75f : 1.3f;
                    Vector3 vCamPos = new Vector3(soloCamPos.x * scale, soloCamPos.y * scale * 0.9f, soloCamPos.z * scale);
                    Vector3 vTarget = new Vector3(0f, vt == VehicleType.Plane ? 1.3f : 1.0f, 0f);
                    FrameHeroCar(vGo, Vector3.zero, frontYaw, cam, vCamPos, vTarget);
                    CaptureShowroomShot(cam, rt, tex, Path.Combine(outDir, "vehicle-" + vt + "-front.png"));
                    imageCount++;
                    FrameHeroCar(vGo, Vector3.zero, rearYaw, cam, vCamPos, vTarget);
                    CaptureShowroomShot(cam, rt, tex, Path.Combine(outDir, "vehicle-" + vt + "-rear.png"));
                    imageCount++;
                    vGo.SetActive(false);
                }
            }
            finally
            {
                activeCaptureCam = null;
                RenderPipelineManager.beginCameraRendering -= onBeginCamera;
                LookSettings.Override = null;
                WorldLook.Cleanup();

                if (root != null)
                    UnityEngine.Object.DestroyImmediate(root);

                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (tex != null)
                    UnityEngine.Object.DestroyImmediate(tex);

                RestoreDirectionalLights(disabledLights);
                RestoreRenderState(savedState);
                UnityEngine.Random.state = savedRandomState;

                if (switchedQuality)
                    QualitySettings.SetQualityLevel(savedQualityLevel, true);
            }

            Debug.Log("SHOWROOM CAPTURE DONE: " + imageCount + " images");
        }

        static void CaptureShowroomShot(Camera cam, RenderTexture rt, Texture2D tex, string filePath)
        {
            RefreshVolumeStack(cam);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            RenderPipeline.SubmitRenderRequest(cam, request);

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prevActive;

            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            Debug.Log("[LookCapture] Saved " + filePath);
        }

        static void FrameHeroCar(GameObject heroCar, Vector3 carPos, Quaternion carRot,
                                 Camera cam, Vector3 camPos, Vector3 camTarget)
        {
            if (heroCar != null)
            {
                if (!heroCar.activeSelf) heroCar.SetActive(true);
                heroCar.transform.SetPositionAndRotation(carPos, carRot);
                var rb = heroCar.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.position = carPos;
                    rb.rotation = carRot;
                }
            }

            if (cam != null)
            {
                cam.transform.position = camPos;
                cam.transform.LookAt(camTarget, Vector3.up);
            }

            Physics.SyncTransforms();
        }

        static void RefreshVolumeStack(Camera cam)
        {
            if (!VolumeManager.instance.isInitialized || cam == null) return;
            VolumeManager.instance.ResetMainStack();
            var camData = cam.GetUniversalAdditionalCameraData();
            LayerMask mask = camData != null ? camData.volumeLayerMask : (LayerMask)1;
            VolumeManager.instance.Update(cam.transform, mask);
        }

        static int FindQualityLevelIndex(string levelName)
        {
            string[] names = QualitySettings.names;
            if (names == null) return -1;
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], levelName, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        static LevelDef FindFirstLevelForTheme(TrackTheme theme)
        {
            for (int i = 0; i < Levels.All.Length; i++)
            {
                var level = Levels.All[i];
                if (level.Battle) continue;
                var def = level.MakeDef();
                if (def != null && def.Theme == theme)
                    return level;
            }
            return null;
        }

        static List<TrackTheme> GetSceneryThemes()
        {
            var result = new List<TrackTheme>();
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-sceneryTheme", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrEmpty(args[i + 1]))
                {
                    string[] tokens = args[i + 1].Split(',');
                    for (int t = 0; t < tokens.Length; t++)
                    {
                        string tok = tokens[t].Trim();
                        if (string.IsNullOrEmpty(tok)) continue;
                        TrackTheme parsed;
                        if (Enum.TryParse(tok, true, out parsed) && Enum.IsDefined(typeof(TrackTheme), parsed))
                        {
                            if (!result.Contains(parsed))
                                result.Add(parsed);
                        }
                        else
                        {
                            Debug.LogWarning("[LookCapture] Unknown -sceneryTheme entry '" + tok + "'; skipping.");
                        }
                    }
                    break;
                }
            }
            if (result.Count == 0)
                result.Add(TrackTheme.Mesa);
            return result;
        }

        static string GetOutputDir()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-lookOut", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrEmpty(args[i + 1]))
                {
                    return args[i + 1];
                }
            }
            return "Builds/LookShots";
        }

        static List<Light> DisableExistingDirectionalLights()
        {
            var disabled = new List<Light>();
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].enabled)
                {
                    lights[i].enabled = false;
                    disabled.Add(lights[i]);
                }
            }
            return disabled;
        }

        static void RestoreDirectionalLights(List<Light> lights)
        {
            if (lights == null) return;
            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i] != null)
                    lights[i].enabled = true;
            }
        }

        static SavedRenderState SaveRenderState()
        {
            return new SavedRenderState
            {
                AmbientMode = RenderSettings.ambientMode,
                AmbientSky = RenderSettings.ambientSkyColor,
                AmbientEquator = RenderSettings.ambientEquatorColor,
                AmbientGround = RenderSettings.ambientGroundColor,
                Fog = RenderSettings.fog,
                FogMode = RenderSettings.fogMode,
                FogColor = RenderSettings.fogColor,
                FogStart = RenderSettings.fogStartDistance,
                FogEnd = RenderSettings.fogEndDistance,
                Skybox = RenderSettings.skybox,
                Sun = RenderSettings.sun,
                ReflectionMode = RenderSettings.defaultReflectionMode
            };
        }

        static void RestoreRenderState(SavedRenderState s)
        {
            RenderSettings.ambientMode = s.AmbientMode;
            RenderSettings.ambientSkyColor = s.AmbientSky;
            RenderSettings.ambientEquatorColor = s.AmbientEquator;
            RenderSettings.ambientGroundColor = s.AmbientGround;
            RenderSettings.fog = s.Fog;
            RenderSettings.fogMode = s.FogMode;
            RenderSettings.fogColor = s.FogColor;
            RenderSettings.fogStartDistance = s.FogStart;
            RenderSettings.fogEndDistance = s.FogEnd;
            RenderSettings.skybox = s.Skybox;
            RenderSettings.sun = s.Sun;
            RenderSettings.defaultReflectionMode = s.ReflectionMode;
        }
    }
}
