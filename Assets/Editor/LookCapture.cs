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

        static readonly LookTier[] Tiers = { LookTier.Classic, LookTier.Balanced, LookTier.Best };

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
                    GameObject root = new GameObject("LookCapture_" + theme);

                    try
                    {
                        // Fixed deterministic seed per theme so all tiers and runs capture the exact same scene.
                        UnityEngine.Random.InitState(10007 + (int)theme * 997);

                        TrackDefinition def = level.MakeDef();
                        BuiltTrack track = TrackBuilder.Generate(def, root.transform);
                        var obstacles = root.AddComponent<ObstacleManager>();
                        obstacles.BuildFor(track);

                        // Spawn 5 racers on the start grid, calling Init + ConfigureVehicle as HandlingAudit does.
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
                                root.transform,
                                level.Vehicle);

                            var controller = carGo.GetComponent<CarController>();
                            if (controller != null)
                            {
                                controller.Init();
                                controller.ConfigureVehicle(level.Vehicle);
                            }

                            if (slot == 0) heroCar = carGo;
                        }

                        // Position the hero car on waypoint 12 facing along the track.
                        int wpIdx = track.Waypoints.Wrap(ChaseWaypoint);
                        Vector3 wpPos = track.Waypoints.Point(wpIdx);
                        Vector3 wpFwd = track.Waypoints.Forward(wpIdx);
                        wpFwd.y = 0f;
                        if (wpFwd.sqrMagnitude < 0.0001f) wpFwd = Vector3.forward;
                        wpFwd.Normalize();

                        float rideY = def.Vehicle == VehicleType.Plane ? 4.6f : 0.4f;
                        Vector3 carPos = wpPos + Vector3.up * rideY;
                        Quaternion carRot = Quaternion.LookRotation(wpFwd, Vector3.up);
                        Vector3 camPos = carPos - wpFwd * 7f + Vector3.up * 3f;
                        Vector3 camTarget = carPos + wpFwd * 12f;

                        // Create sun and race-like chase camera (7 m behind, 3 m above, looking 12 m ahead).
                        var sunGo = new GameObject("CaptureSun");
                        sunGo.transform.SetParent(root.transform, false);
                        var sun = sunGo.AddComponent<Light>();
                        sun.type = LightType.Directional;

                        var camGo = new GameObject("CaptureCamera");
                        camGo.transform.SetParent(root.transform, false);
                        var cam = camGo.AddComponent<Camera>();
                        cam.fieldOfView = 62f;
                        cam.nearClipPlane = 0.3f;
                        cam.farClipPlane = 600f;
                        cam.allowHDR = true;
                        cam.GetUniversalAdditionalCameraData();
                        activeCaptureCam = cam;

                        FrameHeroCar(heroCar, carPos, carRot, cam, camPos, camTarget);

                        Bounds worldBounds = WorldLook.ComputeWorldBounds(track.Root, track.Waypoints);

                        // Render one throwaway warm-up frame after building the world so URP shaders,
                        // shadows and render-target state settle before the first saved tier.
                        LookSettings.Override = Tiers[0];
                        WorldLook.Apply(def, cam, sun, worldBounds);
                        RefreshVolumeStack(cam);
                        var warmupRequest = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                        RenderPipeline.SubmitRenderRequest(cam, warmupRequest);

                        for (int k = 0; k < Tiers.Length; k++)
                        {
                            LookTier tier = Tiers[k];
                            FrameHeroCar(heroCar, carPos, carRot, cam, camPos, camTarget);

                            LookSettings.Override = tier;
                            WorldLook.Apply(def, cam, sun, worldBounds);
                            RefreshVolumeStack(cam);

                            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                            RenderPipeline.SubmitRenderRequest(cam, request);

                            RenderTexture prevActive = RenderTexture.active;
                            RenderTexture.active = rt;
                            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                            tex.Apply(false, false);
                            RenderTexture.active = prevActive;

                            string fileName = string.Format("{0:00}-{1}-{2}.png", themeNum, theme, tier);
                            string filePath = Path.Combine(outDir, fileName);
                            File.WriteAllBytes(filePath, tex.EncodeToPNG());
                            imageCount++;

                            Debug.Log("[LookCapture] Saved " + filePath);
                        }
                    }
                    finally
                    {
                        activeCaptureCam = null;
                        WorldLook.Cleanup();
                        if (root != null) UnityEngine.Object.DestroyImmediate(root);
                    }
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
                        VehicleType.Car);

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
