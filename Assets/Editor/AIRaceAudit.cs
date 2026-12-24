using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using CartoonRacer;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Headless AI race audit, run via:
    /// Unity.exe -batchmode -quit -executeMethod CartoonRacerEditor.AIRaceAudit.Run [-aiLevels 0,16,18,23,21,27] [-auditReal]
    /// or from the menu "Cartoon Racer/AI Race Audit".
    /// Spawns a full 5-car race grid (with the player slot AI-driven as in AutoShot) on each
    /// requested level under Classic and Tyre handling, simulates 30 s headlessly at 0.02 s steps,
    /// and reports per-car metrics, per-level summaries and a Classic vs Tyre comparison table.
    /// Exits 2 in batchmode only on NaN/Infinity or exceptions.
    /// </summary>
    public static class AIRaceAudit
    {
        const float Dt = 0.02f;
        const float SimDuration = 30f;
        const int FixedSeed = 12345;
        const int AICount = 4;
        const int PlayerCarIndex = 0;

        const float FlipUpThreshold = 0.3f;
        const float FlipMinDuration = 0.5f;
        const float StuckSpeedThreshold = 2f;
        const float StuckMinDuration = 1f;
        const float StuckGracePeriod = 3f;
        const float HitCooldownSeconds = 0.4f;

        static readonly int[] DefaultLevels = { 0, 16, 18, 23, 21, 27 };

        static readonly string[] RivalNames = { "Zippy", "Bruiser", "Cactus Kate", "Wobbles", "Sparkplug" };
        static readonly AIPersonality[] RivalPersonalities =
        {
            AIPersonality.Speedy, AIPersonality.Aggressive, AIPersonality.Defensive,
            AIPersonality.Beginner, AIPersonality.Speedy
        };

        static readonly RaycastHit[] RayHits = new RaycastHit[8];
        static readonly Collider[] OverlapHits = new Collider[16];

        static int _failures;
        static StringBuilder _report;
        static bool _auditReal;
        static bool _logRealLine;
        static SavedRealLookState _savedRealState;

        class CarRecord
        {
            public int Slot;
            public string Label;
            public bool IsPlayer;
            public CarController Car;
            public AICarController Ai;
            public RacerProgress Progress;
            public BoxCollider PrimaryBox;
            public Vector3[] WheelOffsets;

            public int LastWp;
            public float LastAlong;
            public float ProgressMetres;
            public float Prog7;
            public float Prog14;
            public float Prog30;

            public float OffRoadSeconds;
            public float MaxRollDeg;

            public float FlipAccum;
            public bool FlipCounted;
            public int Flips;

            public int Respawns;

            public float LowSpeedRun;
            public bool StuckActive;
            public float StuckSeconds;

            public int WallHits;
            public int CarHits;
            public float WallHitCooldown;
            public float CarHitCooldown;

            public bool NonFinite;
        }

        class MovingHazardEntry
        {
            public MovingObstacle Obstacle;
            public Rigidbody Body;
        }

        class RotatingHazardEntry
        {
            public RotatingObstacle Obstacle;
            public Rigidbody Body;
            public float Angle;
        }

        class FallingHazardEntry
        {
            public FallingObject Obstacle;
            public Rigidbody Body;
            public Vector3 Top;
            public float Timer;
            public bool Falling;
        }

        class ImpulseHazardEntry
        {
            public HazardImpulse Hazard;
            public Collider Trigger;
            public MovingObstacle Mover;
            public RotatingObstacle Rotator;
        }

        class BoostPadEntry
        {
            public BoostPad Pad;
            public Collider Trigger;
            public bool[] Inside;
        }

        class SlowZoneEntry
        {
            public SlowZone Zone;
            public Collider Trigger;
        }

        class FanZoneEntry
        {
            public FanZone Zone;
            public Collider Trigger;
        }

        class BarrierEntry
        {
            public BreakableBarrier Barrier;
            public BoxCollider Box;
            public float[] LeanTime;
            public bool Broken;
        }

        struct RunSummary
        {
            public int LevelIndex;
            public string LevelName;
            public string Model;
            public float AvgProg30;
            public float PlayerProg30;
            public int TotalFlips;
            public int TotalRespawns;
            public float TotalStuck;
            public float TotalOffRoad;
            public float MaxRollDeg;
            public int TotalWallHits;
            public int TotalCarHits;
            public bool Valid;
        }

        struct SavedRenderSettings
        {
            public UnityEngine.Rendering.AmbientMode AmbientMode;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public bool Fog;
            public FogMode FogMode;
            public Color FogColor;
            public float FogStart;
            public float FogEnd;

            public static SavedRenderSettings Capture()
            {
                return new SavedRenderSettings
                {
                    AmbientMode = RenderSettings.ambientMode,
                    AmbientSky = RenderSettings.ambientSkyColor,
                    AmbientEquator = RenderSettings.ambientEquatorColor,
                    AmbientGround = RenderSettings.ambientGroundColor,
                    Fog = RenderSettings.fog,
                    FogMode = RenderSettings.fogMode,
                    FogColor = RenderSettings.fogColor,
                    FogStart = RenderSettings.fogStartDistance,
                    FogEnd = RenderSettings.fogEndDistance
                };
            }

            public void Restore()
            {
                RenderSettings.ambientMode = AmbientMode;
                RenderSettings.ambientSkyColor = AmbientSky;
                RenderSettings.ambientEquatorColor = AmbientEquator;
                RenderSettings.ambientGroundColor = AmbientGround;
                RenderSettings.fog = Fog;
                RenderSettings.fogMode = FogMode;
                RenderSettings.fogColor = FogColor;
                RenderSettings.fogStartDistance = FogStart;
                RenderSettings.fogEndDistance = FogEnd;
            }
        }

        struct SavedRealLookState
        {
            public bool Attempted;
            public bool Installed;
            public bool Loaded;
            public bool LoadAttempted;
            public Texture2DArray ColorArray;
            public Texture2DArray DetailArray;
            public Texture2D Sky;
            public Texture2DArray DummyArray;
            public Texture2D DummySky;
        }

        [MenuItem("Cartoon Racer/AI Race Audit")]
        public static void Run()
        {
            _failures = 0;
            _report = new StringBuilder("\n===== AI RACE AUDIT =====\n");
            _auditReal = HasFlag("-auditReal");
            _logRealLine = false;
            _savedRealState = default(SavedRealLookState);

            var previousSim = Physics.simulationMode;
            var previousRandom = Random.state;
            var previousRender = SavedRenderSettings.Capture();
            var previousRaceManager = RaceManager.Instance;
            LookTier? previousLookOverride = LookSettings.Override;
            Physics.simulationMode = SimulationMode.Script;

            List<int> levelIndices = ResolveLevels();
            var classicSummaries = new Dictionary<int, RunSummary>();
            var tyreSummaries = new Dictionary<int, RunSummary>();

            _report.AppendFormat(CultureInfo.InvariantCulture,
                "Levels: {0}  Duration: {1:F0} s  Step: {2:F2} s  Seed: {3}\n",
                string.Join(",", levelIndices), SimDuration, Dt, FixedSeed);
            _report.AppendLine("Skipped in edit mode: PowerUpManager/PowerUpBox/Coins/PowerUpEffects (Object.Destroy/Update in edit mode), MonsterHazard (spawns timed CarChunks), CarStatusFX (audio/particles), CarController.OnCollisionEnter/Stay car-separation callbacks.");
            _report.AppendLine();

            try
            {
                if (_auditReal) LookSettings.Override = LookTier.Balanced;

                for (int i = 0; i < levelIndices.Count; i++)
                {
                    int levelIndex = levelIndices[i];
                    var level = Levels.All[levelIndex];
                    if (level.Battle)
                    {
                        _report.AppendFormat(CultureInfo.InvariantCulture,
                            "SKIP L{0:00} {1}: battle arena level (no waypoint race track)\n\n",
                            levelIndex, level.Name);
                        continue;
                    }

                    PhysicsSettings.TyreModelOverride = false;
                    _logRealLine = true;
                    RunSummary classic = RunLevelModel(levelIndex, "Classic");
                    classicSummaries[levelIndex] = classic;

                    PhysicsSettings.TyreModelOverride = true;
                    _logRealLine = false;
                    RunSummary tyre = RunLevelModel(levelIndex, "Tyre");
                    tyreSummaries[levelIndex] = tyre;

                    _report.AppendLine();
                }

                AppendComparisonTable(levelIndices, classicSummaries, tyreSummaries);
            }
            catch (System.Exception e)
            {
                _failures++;
                _report.AppendLine("FAIL     EXCEPTION: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            finally
            {
                PhysicsSettings.TyreModelOverride = null;
                if (_auditReal)
                {
                    RealLook.Begin(null);
                    RestoreHeadlessRealTextures();
                    LookSettings.Override = previousLookOverride;
                }
                _auditReal = false;
                _logRealLine = false;
                SetRaceManagerInstance(previousRaceManager);
                Physics.simulationMode = previousSim;
                Random.state = previousRandom;
                previousRender.Restore();
            }

            _report.AppendLine();
            _report.AppendLine(_failures == 0
                ? "RESULT: ALL CHECKS PASSED"
                : "RESULT: " + _failures + " FAILURES");
            Debug.Log(_report.ToString());

            if (_failures > 0 && Application.isBatchMode) EditorApplication.Exit(2);
        }

        static RunSummary RunLevelModel(int levelIndex, string modelLabel)
        {
            var level = Levels.All[levelIndex];
            var def = level.MakeDef();
            def.Laps = level.Laps;

            var root = new GameObject("AIRaceAudit_L" + levelIndex + "_" + modelLabel);
            var summary = new RunSummary
            {
                LevelIndex = levelIndex,
                LevelName = level.Name,
                Model = modelLabel,
                Valid = false
            };

            try
            {
                if (_auditReal) BeginRealLookForAudit(def);

                Random.InitState(FixedSeed + levelIndex * 997);

                BuiltTrack track = TrackBuilder.Generate(def, root.transform);
                var obstacles = root.AddComponent<ObstacleManager>();
                obstacles.BuildFor(track);

                var raceManager = root.AddComponent<RaceManager>();
                SetRaceManagerInstance(raceManager);
                raceManager.Setup(track, level.Laps);

                // Spawn full 5-car grid matching GameDirector.StartRace(), with player AI-driven as in AutoShot.
                var carsRoot = new GameObject("Cars").transform;
                carsRoot.SetParent(root.transform, false);

                var cars = SpawnGrid(track, level, raceManager, carsRoot);

                if (_logRealLine)
                {
                    int colliderCount, triggerCount;
                    CountWorldColliders(root, out colliderCount, out triggerCount);
                    bool realActive = _auditReal && RealLook.Active;
                    _report.AppendFormat(CultureInfo.InvariantCulture,
                        "REAL L{0:00} {1} active={2} colliders={3} triggers={4}\n",
                        levelIndex, level.Name, realActive, colliderCount, triggerCount);
                }

                // Prepare edit-mode hazard steppers (fixing rigidbodies whose Awake/Start did not run).
                var movingHazards = CollectMovingHazards(root);
                var rotatingHazards = CollectRotatingHazards(root);
                var fallingHazards = CollectFallingHazards(root);
                var impulseHazards = CollectImpulseHazards(root, cars.Count);
                var boostPads = CollectBoostPads(root, cars.Count);
                var slowZones = CollectSlowZones(root);
                var fanZones = CollectFanZones(root);
                var barriers = CollectBarriers(root, cars.Count);

                Physics.SyncTransforms();
                for (int i = 0; i < cars.Count; i++)
                    cars[i].Car.ResolveSpawnOverlap();
                Physics.SyncTransforms();

                // Record starting track reference after spawn overlap resolution.
                var wp = track.Waypoints;
                for (int i = 0; i < cars.Count; i++)
                {
                    var rec = cars[i];
                    rec.LastWp = wp.NearestIndex(rec.Car.transform.position);
                    rec.LastAlong = ProjectedDistanceAlong(wp, rec.Car.transform.position, rec.LastWp);
                    rec.ProgressMetres = 0f;
                    rec.Progress.StallAnchor = rec.Car.transform.position;
                }

                int totalSteps = Mathf.RoundToInt(SimDuration / Dt);
                int step7 = Mathf.RoundToInt(7f / Dt);
                int step14 = Mathf.RoundToInt(14f / Dt);
                int step30 = totalSteps;

                float positionTimer = 0f;
                float stallTimer = 0f;

                for (int step = 1; step <= totalSteps; step++)
                {
                    float simTime = step * Dt;

                    StepMovingHazards(movingHazards, simTime);
                    StepRotatingHazards(rotatingHazards, Dt);
                    StepFallingHazards(fallingHazards, simTime, Dt);

                    for (int c = 0; c < cars.Count; c++)
                    {
                        if (cars[c].NonFinite) continue;
                        cars[c].Ai.Tick(Dt);
                    }

                    for (int c = 0; c < cars.Count; c++)
                    {
                        if (cars[c].NonFinite) continue;
                        cars[c].Car.Step(Dt);
                    }

                    // Apply trigger-based HazardImpulse knocks before Physics.Simulate so the
                    // obstacle's solid collider pair is ignored immediately instead of bouncing cars back.
                    StepImpulseHazards(cars, impulseHazards, simTime, Dt);

                    Physics.Simulate(Dt);

                    StepTriggerHazards(cars, impulseHazards, boostPads, slowZones, fanZones, barriers, simTime, Dt);
                    StepCheckpoints(cars, track);

                    positionTimer -= Dt;
                    if (positionTimer <= 0f)
                    {
                        positionTimer = 0.2f;
                        raceManager.UpdatePositions();
                    }

                    stallTimer -= Dt;
                    if (stallTimer <= 0f)
                    {
                        stallTimer = 0.5f;
                        StepStallAndOutOfBounds(cars, wp, 0.5f);
                    }

                    bool anyFatal = false;
                    for (int c = 0; c < cars.Count; c++)
                    {
                        var rec = cars[c];
                        if (rec.NonFinite) continue;

                        if (!CheckFinite(rec.Car))
                        {
                            rec.NonFinite = true;
                            anyFatal = true;
                            _failures++;
                            _report.AppendFormat(CultureInfo.InvariantCulture,
                                "FAIL     L{0:00} {1,-16}  {2,-7}  {3,-13}  NaN or Infinity detected at t={4:F2} s\n",
                                levelIndex, level.Name, modelLabel, rec.Label, simTime);
                            continue;
                        }

                        UpdateMetrics(rec, wp, simTime, Dt);

                        if (step == step7) rec.Prog7 = rec.ProgressMetres;
                        if (step == step14) rec.Prog14 = rec.ProgressMetres;
                        if (step == step30) rec.Prog30 = rec.ProgressMetres;
                    }

                    if (anyFatal) break;
                }

                // Print per-car rows and compute summary.
                float sumProg30 = 0f;
                int totalFlips = 0;
                int totalRespawns = 0;
                float totalStuck = 0f;
                float totalOffRoad = 0f;
                float maxRoll = 0f;
                int totalWallHits = 0;
                int totalCarHits = 0;
                float playerProg30 = 0f;

                for (int c = 0; c < cars.Count; c++)
                {
                    var rec = cars[c];
                    sumProg30 += rec.Prog30;
                    totalFlips += rec.Flips;
                    totalRespawns += rec.Respawns;
                    totalStuck += rec.StuckSeconds;
                    totalOffRoad += rec.OffRoadSeconds;
                    if (rec.MaxRollDeg > maxRoll) maxRoll = rec.MaxRollDeg;
                    totalWallHits += rec.WallHits;
                    totalCarHits += rec.CarHits;
                    if (rec.IsPlayer) playerProg30 = rec.Prog30;

                    _report.AppendFormat(CultureInfo.InvariantCulture,
                        "L{0:00} {1,-16}  {2,-7}  {3,-13}  prog7 {4,4:F0} m  prog14 {5,4:F0} m  prog30 {6,4:F0} m  offroad {7,4:F1} s  maxRoll {8,3:F0} deg  flips {9}  respawns {10}  stuck {11,4:F1} s  hits w:{12} c:{13}\n",
                        levelIndex, level.Name, modelLabel, rec.Label,
                        rec.Prog7, rec.Prog14, rec.Prog30,
                        rec.OffRoadSeconds, rec.MaxRollDeg,
                        rec.Flips, rec.Respawns, rec.StuckSeconds,
                        rec.WallHits, rec.CarHits);
                }

                summary.AvgProg30 = cars.Count > 0 ? sumProg30 / cars.Count : 0f;
                summary.PlayerProg30 = playerProg30;
                summary.TotalFlips = totalFlips;
                summary.TotalRespawns = totalRespawns;
                summary.TotalStuck = totalStuck;
                summary.TotalOffRoad = totalOffRoad;
                summary.MaxRollDeg = maxRoll;
                summary.TotalWallHits = totalWallHits;
                summary.TotalCarHits = totalCarHits;
                summary.Valid = true;

                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "SUMMARY L{0:00} {1,-16}  {2,-7}  avgProg30 {3,4:F0} m  player30 {4,4:F0} m  flips {5}  respawns {6}  stuck {7,4:F1} s  offroad {8,5:F1} s  maxRoll {9,3:F0} deg  hits w:{10} c:{11}\n",
                    levelIndex, level.Name, modelLabel,
                    summary.AvgProg30, summary.PlayerProg30,
                    summary.TotalFlips, summary.TotalRespawns, summary.TotalStuck,
                    summary.TotalOffRoad, summary.MaxRollDeg,
                    summary.TotalWallHits, summary.TotalCarHits);
            }
            catch (System.Exception e)
            {
                _failures++;
                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "FAIL     L{0:00} {1,-16}  {2,-7}  EXCEPTION: {3}: {4}\n",
                    levelIndex, level.Name, modelLabel, e.GetType().Name, e.Message);
            }
            finally
            {
                SetRaceManagerInstance(null);
                if (root != null) Object.DestroyImmediate(root);
                if (_auditReal) RealLook.Begin(null);
            }

            return summary;
        }

        // ---- Grid spawning -----------------------------------------------------------------
        static List<CarRecord> SpawnGrid(BuiltTrack track, LevelDef level, RaceManager raceManager, Transform carsRoot)
        {
            var records = new List<CarRecord>();
            int gridCount = track.StartGrid.Count;
            int playerSlot = Mathf.Clamp(AICount, 0, gridCount - 1);

            var usedColors = new List<int> { PlayerCarIndex };
            int rivalIndex = 0;
            VehicleType vehicle = track.Definition.Vehicle;
            SurfaceProfile surface = SurfaceProfile.For(track.Definition.Surface);
            CarController playerCar = null;

            for (int slot = 0; slot < gridCount && slot <= AICount; slot++)
            {
                Pose pose = track.StartGrid[slot];
                bool isPlayer = slot == playerSlot;

                GameObject carGo;
                if (isPlayer)
                {
                    carGo = CarFactory.Spawn(PlayerCarIndex, Palette.CarName(PlayerCarIndex), true,
                        AIPersonality.Speedy, pose, carsRoot, vehicle);
                }
                else
                {
                    int colorIndex = NextFreeColor(usedColors);
                    usedColors.Add(colorIndex);
                    string name = RivalNames[rivalIndex % RivalNames.Length];
                    var personality = RivalPersonalities[rivalIndex % RivalPersonalities.Length];
                    rivalIndex++;
                    carGo = CarFactory.Spawn(colorIndex, name, false, personality, pose, carsRoot, vehicle);
                }

                // Strip play-mode-only input and FX components.
                RemoveIfPresent<PlayerCarController>(carGo);
                RemoveIfPresent<CarStatusFX>(carGo);

                var car = carGo.GetComponent<CarController>();
                car.Init();
                // CarFactory called ConfigureVehicle before Init() (while Body was null in edit mode),
                // so apply the per-vehicle mass now without overwriting rival speed/turn jitter.
                car.Body.mass = CarController.MassFor(vehicle);
                car.TrackRef = track.Waypoints;
                car.Surface = surface;
                car.ControlsEnabled = true;
                car.SetSafePoint(pose.position, pose.rotation);
                car.Input.Clear();

                if (isPlayer) playerCar = car;

                var ai = carGo.GetComponent<AICarController>();
                if (ai == null)
                {
                    ai = carGo.AddComponent<AICarController>();
                    ai.Init();
                    ai.ApplyPersonality(AIPersonality.Speedy);
                }
                else
                {
                    ai.Init();
                }

                var progress = carGo.GetComponent<RacerProgress>();
                SetRacerProgressCar(progress, car);
                progress.GridSlot = slot;
                raceManager.Register(progress);

                var rec = new CarRecord
                {
                    Slot = slot,
                    Label = isPlayer ? "car" + slot + "(player)" : "car" + slot,
                    IsPlayer = isPlayer,
                    Car = car,
                    Ai = ai,
                    Progress = progress,
                    PrimaryBox = carGo.GetComponent<BoxCollider>(),
                    WheelOffsets = WheelOffsetsFor(vehicle, car.RideHeight)
                };

                var captured = rec;
                car.OnRespawned += () =>
                {
                    captured.Respawns++;
                    captured.FlipAccum = 0f;
                    captured.FlipCounted = false;
                    Physics.SyncTransforms();
                };

                records.Add(rec);
            }

            // Bind AIs once the player car exists, matching GameDirector.StartRace().
            float skill = level.AISkill;
            Transform playerTransform = playerCar != null ? playerCar.transform : null;
            for (int i = 0; i < records.Count; i++)
            {
                var ai = records[i].Ai;
                ai.Bind(track.Waypoints, playerTransform);
                ai.SpeedScale *= 0.88f + 0.20f * skill;
                ai.MistakeChance = Mathf.Max(0.02f, ai.MistakeChance * (1.35f - skill));
            }

            return records;
        }

        static int NextFreeColor(List<int> used)
        {
            for (int i = 0; i < Palette.CarBody.Length; i++)
                if (!used.Contains(i)) return i;
            return Random.Range(0, Palette.CarBody.Length);
        }

        static void RemoveIfPresent<T>(GameObject go) where T : Component
        {
            var comp = go.GetComponent<T>();
            if (comp != null) Object.DestroyImmediate(comp);
        }

        static Vector3[] WheelOffsetsFor(VehicleType vehicle, float rideHeight)
        {
            switch (vehicle)
            {
                case VehicleType.Speedboat:
                    return new[]
                    {
                        new Vector3(-0.55f, rideHeight,  1.95f),
                        new Vector3( 0.55f, rideHeight,  1.95f),
                        new Vector3(-0.58f, rideHeight, -1.75f),
                        new Vector3( 0.58f, rideHeight, -1.75f)
                    };
                case VehicleType.Tank:
                    return new[]
                    {
                        new Vector3(-1.10f, rideHeight,  1.55f),
                        new Vector3( 1.10f, rideHeight,  1.55f),
                        new Vector3(-1.10f, rideHeight, -1.55f),
                        new Vector3( 1.10f, rideHeight, -1.55f)
                    };
                case VehicleType.Bike:
                    return new[]
                    {
                        new Vector3( 0.00f, rideHeight,  1.20f),
                        new Vector3( 0.00f, rideHeight, -1.10f),
                        new Vector3(-0.42f, rideHeight,  0.05f),
                        new Vector3( 0.42f, rideHeight,  0.05f)
                    };
                default:
                    return new[]
                    {
                        new Vector3(-0.85f, rideHeight,  1.30f),
                        new Vector3( 0.85f, rideHeight,  1.30f),
                        new Vector3(-0.88f, rideHeight, -1.34f),
                        new Vector3( 0.88f, rideHeight, -1.34f)
                    };
            }
        }

        // ---- Edit-mode hazard & race steppers ----------------------------------------------
        static List<MovingHazardEntry> CollectMovingHazards(GameObject root)
        {
            var list = new List<MovingHazardEntry>();
            var movers = root.GetComponentsInChildren<MovingObstacle>(true);
            for (int i = 0; i < movers.Length; i++)
            {
                var rb = movers[i].GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.useGravity = false;
                }
                list.Add(new MovingHazardEntry { Obstacle = movers[i], Body = rb });
            }
            return list;
        }

        static List<RotatingHazardEntry> CollectRotatingHazards(GameObject root)
        {
            var list = new List<RotatingHazardEntry>();
            var rotators = root.GetComponentsInChildren<RotatingObstacle>(true);
            for (int i = 0; i < rotators.Length; i++)
            {
                var rb = rotators[i].GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.useGravity = false;
                }
                list.Add(new RotatingHazardEntry
                {
                    Obstacle = rotators[i],
                    Body = rb,
                    Angle = Random.Range(0f, 360f)
                });
            }
            return list;
        }

        static List<FallingHazardEntry> CollectFallingHazards(GameObject root)
        {
            var list = new List<FallingHazardEntry>();
            var fallers = root.GetComponentsInChildren<FallingObject>(true);
            for (int i = 0; i < fallers.Length; i++)
            {
                var f = fallers[i];
                var rb = f.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.useGravity = false;
                }
                Vector3 top = f.transform.position + Vector3.up * f.DropHeight;
                f.transform.position = top;
                list.Add(new FallingHazardEntry
                {
                    Obstacle = f,
                    Body = rb,
                    Top = top,
                    Timer = Random.Range(0f, f.Interval),
                    Falling = false
                });
            }
            return list;
        }

        static List<ImpulseHazardEntry> CollectImpulseHazards(GameObject root, int carCount)
        {
            var list = new List<ImpulseHazardEntry>();
            var hazards = root.GetComponentsInChildren<HazardImpulse>(true);
            for (int i = 0; i < hazards.Length; i++)
            {
                Collider trigger = FindTriggerCollider(hazards[i].gameObject);
                if (trigger == null) continue;
                list.Add(new ImpulseHazardEntry
                {
                    Hazard = hazards[i],
                    Trigger = trigger,
                    Mover = hazards[i].GetComponent<MovingObstacle>(),
                    Rotator = hazards[i].GetComponentInParent<RotatingObstacle>()
                });
            }
            return list;
        }

        static List<BoostPadEntry> CollectBoostPads(GameObject root, int carCount)
        {
            var list = new List<BoostPadEntry>();
            var pads = root.GetComponentsInChildren<BoostPad>(true);
            for (int i = 0; i < pads.Length; i++)
            {
                Collider trigger = FindTriggerCollider(pads[i].gameObject);
                if (trigger == null) continue;
                list.Add(new BoostPadEntry
                {
                    Pad = pads[i],
                    Trigger = trigger,
                    Inside = new bool[carCount]
                });
            }
            return list;
        }

        static List<SlowZoneEntry> CollectSlowZones(GameObject root)
        {
            var list = new List<SlowZoneEntry>();
            var zones = root.GetComponentsInChildren<SlowZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                Collider trigger = FindTriggerCollider(zones[i].gameObject);
                if (trigger == null) continue;
                list.Add(new SlowZoneEntry { Zone = zones[i], Trigger = trigger });
            }
            return list;
        }

        static List<FanZoneEntry> CollectFanZones(GameObject root)
        {
            var list = new List<FanZoneEntry>();
            var zones = root.GetComponentsInChildren<FanZone>(true);
            for (int i = 0; i < zones.Length; i++)
            {
                Collider trigger = FindTriggerCollider(zones[i].gameObject);
                if (trigger == null) continue;
                list.Add(new FanZoneEntry { Zone = zones[i], Trigger = trigger });
            }
            return list;
        }

        static List<BarrierEntry> CollectBarriers(GameObject root, int carCount)
        {
            var list = new List<BarrierEntry>();
            var barriers = root.GetComponentsInChildren<BreakableBarrier>(true);
            for (int i = 0; i < barriers.Length; i++)
            {
                var box = barriers[i].GetComponent<BoxCollider>();
                if (box == null) continue;
                list.Add(new BarrierEntry
                {
                    Barrier = barriers[i],
                    Box = box,
                    LeanTime = new float[carCount],
                    Broken = false
                });
            }
            return list;
        }

        static Collider FindTriggerCollider(GameObject go)
        {
            var cols = go.GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null && cols[i].isTrigger) return cols[i];
            return null;
        }

        static void StepMovingHazards(List<MovingHazardEntry> hazards, float simTime)
        {
            for (int i = 0; i < hazards.Count; i++)
            {
                var h = hazards[i];
                var m = h.Obstacle;
                if (m == null) continue;

                float t = Mathf.PingPong(simTime * m.Speed * 0.2f + m.Phase, 1f);
                Vector3 pos = Vector3.Lerp(m.PointA, m.PointB, Mathf.SmoothStep(0f, 1f, t));

                Quaternion rot = m.transform.rotation;
                bool spin = m.SpinSpeed != 0f && m.SpinAxis != Vector3.zero;
                if (spin)
                    rot = Quaternion.AngleAxis(simTime * m.SpinSpeed, m.SpinAxis.normalized);

                if (h.Body != null)
                {
                    h.Body.MovePosition(pos);
                    if (spin) h.Body.MoveRotation(rot);
                }
                else
                {
                    m.transform.position = pos;
                    if (spin) m.transform.rotation = rot;
                }
            }
        }

        static void StepRotatingHazards(List<RotatingHazardEntry> hazards, float dt)
        {
            for (int i = 0; i < hazards.Count; i++)
            {
                var h = hazards[i];
                var r = h.Obstacle;
                if (r == null) continue;

                h.Angle += r.DegreesPerSecond * dt;
                Quaternion rot = Quaternion.AngleAxis(h.Angle, r.Axis.normalized);
                if (h.Body != null) h.Body.MoveRotation(rot);
                else r.transform.rotation = rot;
            }
        }

        static void StepFallingHazards(List<FallingHazardEntry> hazards, float simTime, float dt)
        {
            for (int i = 0; i < hazards.Count; i++)
            {
                var h = hazards[i];
                var f = h.Obstacle;
                if (f == null) continue;

                Vector3 pos;
                if (!h.Falling)
                {
                    h.Timer -= dt;
                    pos = h.Top + Vector3.up * (Mathf.Sin(simTime * 3f) * 0.35f);
                    if (h.Timer <= 0f) h.Falling = true;
                    f.transform.position = pos;
                }
                else
                {
                    pos = f.transform.position + Vector3.down * (f.FallSpeed * dt);
                    if (pos.y <= h.Top.y - f.DropHeight)
                    {
                        h.Falling = false;
                        h.Timer = f.Interval;
                        f.transform.position = h.Top;
                    }
                    else
                    {
                        f.transform.position = pos;
                    }
                }
            }
        }

        static bool OverlapsTrigger(BoxCollider carBox, Collider trigger)
        {
            if (carBox == null || trigger == null || !trigger.enabled || !trigger.gameObject.activeInHierarchy)
                return false;
            if (!carBox.bounds.Intersects(trigger.bounds))
                return false;

            Vector3 dir;
            float dist;
            return Physics.ComputePenetration(
                carBox, carBox.transform.position, carBox.transform.rotation,
                trigger, trigger.transform.position, trigger.transform.rotation,
                out dir, out dist);
        }

        static bool OverlapsTriggerSwept(
            BoxCollider carBox,
            Vector3 carVel,
            Collider trigger,
            Vector3 trigPosNext,
            Quaternion trigRotNext,
            float dt)
        {
            if (carBox == null || trigger == null || !trigger.enabled || !trigger.gameObject.activeInHierarchy)
                return false;

            Vector3 pTrig0 = trigger.transform.position;
            Quaternion rTrig0 = trigger.transform.rotation;
            Vector3 pCar0 = carBox.transform.position;
            Quaternion rCar = carBox.transform.rotation;

            Vector3 carStep = carVel * dt;
            Vector3 trigStep = trigPosNext - pTrig0;

            Bounds carBounds = carBox.bounds;
            carBounds.Expand(new Vector3(
                2f * (Mathf.Abs(carStep.x) + Mathf.Abs(trigStep.x)) + 0.5f,
                2f * (Mathf.Abs(carStep.y) + Mathf.Abs(trigStep.y)) + 0.5f,
                2f * (Mathf.Abs(carStep.z) + Mathf.Abs(trigStep.z)) + 0.5f));
            if (!carBounds.Intersects(trigger.bounds))
                return false;

            Vector3 dir;
            float dist;
            if (Physics.ComputePenetration(carBox, pCar0, rCar, trigger, pTrig0, rTrig0, out dir, out dist))
                return true;

            Vector3 pCarMid = pCar0 + carStep * 0.5f;
            Vector3 pTrigMid = Vector3.Lerp(pTrig0, trigPosNext, 0.5f);
            Quaternion rTrigMid = Quaternion.Slerp(rTrig0, trigRotNext, 0.5f);
            if (Physics.ComputePenetration(carBox, pCarMid, rCar, trigger, pTrigMid, rTrigMid, out dir, out dist))
                return true;

            Vector3 pCar1 = pCar0 + carStep;
            return Physics.ComputePenetration(carBox, pCar1, rCar, trigger, trigPosNext, trigRotNext, out dir, out dist);
        }

        static void StepImpulseHazards(List<CarRecord> cars, List<ImpulseHazardEntry> impulses, float simTime, float dt)
        {
            for (int i = 0; i < impulses.Count; i++)
                impulses[i].Hazard.StepCooldowns(simTime);

            for (int i = 0; i < impulses.Count; i++)
            {
                var h = impulses[i];
                if (h.Trigger == null || !h.Trigger.enabled || !h.Trigger.gameObject.activeInHierarchy)
                    continue;

                Vector3 pTrig0 = h.Trigger.transform.position;
                Quaternion rTrig0 = h.Trigger.transform.rotation;
                Vector3 pTrigNext = pTrig0;
                Quaternion rTrigNext = rTrig0;

                if (h.Mover != null)
                {
                    float t = Mathf.PingPong(simTime * h.Mover.Speed * 0.2f + h.Mover.Phase, 1f);
                    pTrigNext = Vector3.Lerp(h.Mover.PointA, h.Mover.PointB, Mathf.SmoothStep(0f, 1f, t));
                }
                else if (h.Rotator != null)
                {
                    Vector3 axis = h.Rotator.Axis.sqrMagnitude > 1e-4f ? h.Rotator.Axis.normalized : Vector3.up;
                    Quaternion dRot = Quaternion.AngleAxis(h.Rotator.DegreesPerSecond * dt, axis);
                    Vector3 piv = h.Rotator.transform.position;
                    pTrigNext = piv + dRot * (pTrig0 - piv);
                    rTrigNext = dRot * rTrig0;
                }

                for (int c = 0; c < cars.Count; c++)
                {
                    var rec = cars[c];
                    if (rec.NonFinite || rec.PrimaryBox == null) continue;
                    var car = rec.Car;
                    Vector3 carVel = car.Body != null ? car.Body.linearVelocity : Vector3.zero;
                    if (!OverlapsTriggerSwept(rec.PrimaryBox, carVel, h.Trigger, pTrigNext, rTrigNext, dt))
                        continue;
                    h.Hazard.ApplyHit(car, simTime, false);
                }
            }
        }

        static void StepTriggerHazards(
            List<CarRecord> cars,
            List<ImpulseHazardEntry> impulses,
            List<BoostPadEntry> boostPads,
            List<SlowZoneEntry> slowZones,
            List<FanZoneEntry> fanZones,
            List<BarrierEntry> barriers,
            float simTime,
            float dt)
        {
            for (int i = 0; i < impulses.Count; i++)
                impulses[i].Hazard.StepCooldowns(simTime);

            for (int c = 0; c < cars.Count; c++)
            {
                var rec = cars[c];
                if (rec.NonFinite || rec.PrimaryBox == null) continue;
                var car = rec.Car;

                for (int i = 0; i < impulses.Count; i++)
                {
                    var h = impulses[i];
                    if (!OverlapsTrigger(rec.PrimaryBox, h.Trigger)) continue;
                    h.Hazard.ApplyHit(car, simTime, false);
                }

                for (int i = 0; i < boostPads.Count; i++)
                {
                    var b = boostPads[i];
                    bool inside = OverlapsTrigger(rec.PrimaryBox, b.Trigger);
                    if (inside && !b.Inside[c])
                        car.AddBoost(b.Pad.BoostSeconds);
                    b.Inside[c] = inside;
                }

                for (int i = 0; i < slowZones.Count; i++)
                {
                    var z = slowZones[i];
                    if (!OverlapsTrigger(rec.PrimaryBox, z.Trigger)) continue;
                    car.ApplySlow(z.Zone.Duration, z.Zone.Multiplier);
                    if (z.Zone.Slippery) car.ApplySlippery(0.4f);
                }

                for (int i = 0; i < fanZones.Count; i++)
                {
                    var f = fanZones[i];
                    if (!OverlapsTrigger(rec.PrimaryBox, f.Trigger)) continue;
                    car.Body.AddForce(f.Zone.PushDirection.normalized * f.Zone.Force, ForceMode.Acceleration);
                }

                for (int i = 0; i < barriers.Count; i++)
                {
                    var b = barriers[i];
                    if (b.Broken || b.Box == null || !b.Barrier.gameObject.activeSelf) continue;

                    Bounds expanded = b.Box.bounds;
                    expanded.Expand(0.25f);
                    if (!expanded.Intersects(rec.PrimaryBox.bounds))
                    {
                        b.LeanTime[c] = 0f;
                        continue;
                    }

                    Vector3 local = b.Box.transform.InverseTransformPoint(car.transform.TransformPoint(rec.PrimaryBox.center));
                    Vector3 half = b.Box.size * 0.5f + new Vector3(1.05f, 0.7f, 2.15f);
                    bool touching = Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
                    if (!touching)
                    {
                        b.LeanTime[c] = 0f;
                        continue;
                    }

                    bool fastHit = car.Body.linearVelocity.magnitude >= b.Barrier.MinimumSpeed;
                    bool leaned = false;
                    if (!fastHit && Mathf.Abs(car.Input.Throttle) >= 0.1f)
                    {
                        b.LeanTime[c] += dt;
                        leaned = b.LeanTime[c] > 0.5f;
                    }
                    else if (!fastHit)
                    {
                        b.LeanTime[c] = 0f;
                    }

                    if (fastHit || leaned)
                    {
                        b.Broken = true;
                        if (car.GiantTimer <= 0f) car.ApplySlow(0.5f, b.Barrier.SlowOnBreak);
                        b.Barrier.gameObject.SetActive(false);
                    }
                }
            }
        }

        static void StepCheckpoints(List<CarRecord> cars, BuiltTrack track)
        {
            int count = track.Checkpoints.Count;
            if (count == 0) return;

            for (int c = 0; c < cars.Count; c++)
            {
                var rec = cars[c];
                if (rec.NonFinite || rec.PrimaryBox == null) continue;

                int idx = Mathf.Clamp(rec.Progress.NextCheckpointIndex, 0, count - 1);
                var cp = track.Checkpoints[idx];
                if (cp == null) continue;

                var col = cp.GetComponent<Collider>();
                if (col == null || !OverlapsTrigger(rec.PrimaryBox, col)) continue;

                rec.Progress.CheckpointsPassed++;
                rec.Progress.NextCheckpointIndex = (cp.Index + 1) % count;
                rec.Car.SetSafePoint(cp.transform.position - Vector3.up * 2.2f, cp.transform.rotation);
            }
        }

        static void StepStallAndOutOfBounds(List<CarRecord> cars, WaypointTrack wp, float step)
        {
            for (int i = 0; i < cars.Count; i++)
            {
                var rec = cars[i];
                if (rec.NonFinite) continue;
                var r = rec.Progress;
                var car = rec.Car;

                // Mirror RaceManager.CheckForStalledRacers().
                if (r.IsPlayer && Mathf.Abs(car.Input.Throttle) < 0.05f)
                {
                    r.StalledTime = 0f;
                    r.StallAnchor = car.transform.position;
                    continue;
                }

                r.StalledTime += step;
                if (Vector3.Distance(car.transform.position, r.StallAnchor) > 25f)
                {
                    r.StalledTime = 0f;
                    r.StallAnchor = car.transform.position;
                    continue;
                }

                float stallLimit = car.Vehicle == VehicleType.Plane ? 3.5f
                                 : car.Vehicle == VehicleType.Speedboat ? 5f : 8f;
                if (r.StalledTime >= stallLimit)
                {
                    r.StalledTime = 0f;
                    r.StallAnchor = car.transform.position;
                    car.RespawnAtLastSafePoint();
                }

                // Mirror RaceManager.CheckOutOfBounds().
                int nearest = wp.NearestIndex(car.transform.position);
                Vector3 c = wp.Point(nearest);
                float lateral = Mathf.Abs(Vector3.Dot(car.transform.position - c, wp.Right(nearest)));

                bool plane = car.Vehicle == VehicleType.Plane;
                bool fastHull = car.Vehicle == VehicleType.Speedboat;
                bool tooFar = lateral > wp.Width * 0.5f + (plane ? 8f : fastHull ? 12f : 18f);
                bool underground = (c.y - car.transform.position.y) > 3f;

                if (!tooFar && !underground)
                {
                    r.OutOfBoundsTime = 0f;
                    r.WarnedOutOfBounds = false;
                    continue;
                }

                r.OutOfBoundsTime += step;
                float limit = underground ? 1.5f : (plane ? 2f : 3.5f);
                if (r.OutOfBoundsTime >= limit)
                {
                    r.OutOfBoundsTime = 0f;
                    r.WarnedOutOfBounds = false;
                    car.RespawnAtLastSafePoint();
                }
            }
        }

        // ---- Metric recording --------------------------------------------------------------
        static void UpdateMetrics(CarRecord rec, WaypointTrack wp, float simTime, float dt)
        {
            var car = rec.Car;
            Transform tr = car.transform;
            Vector3 pos = tr.position;

            // 1. Unwrapped progress along the waypoint loop (metres).
            int nearest = wp.NearestIndex(pos, rec.LastWp, 30);
            if ((wp.Point(nearest) - pos).sqrMagnitude > 35f * 35f)
                nearest = wp.NearestIndex(pos);
            float along = ProjectedDistanceAlong(wp, pos, nearest);
            float delta = along - rec.LastAlong;
            if (wp.TotalLength > 0f)
            {
                if (delta < -wp.TotalLength * 0.5f) delta += wp.TotalLength;
                else if (delta > wp.TotalLength * 0.5f) delta -= wp.TotalLength;
            }
            rec.ProgressMetres += delta;
            rec.LastWp = nearest;
            rec.LastAlong = along;

            // 2. Off-road time (any wheel or car body on OffRoadSurface).
            if (IsCarOffRoad(rec))
                rec.OffRoadSeconds += dt;

            // 3. Maximum roll angle (degrees) isolated from hill pitch.
            float upDot = Vector3.Dot(tr.up, Vector3.up);
            float rightDot = Vector3.Dot(tr.right, Vector3.up);
            if (upDot * upDot + rightDot * rightDot > 1e-6f)
            {
                float rollDeg = Mathf.Abs(Mathf.Atan2(rightDot, upDot)) * Mathf.Rad2Deg;
                if (rollDeg > rec.MaxRollDeg) rec.MaxRollDeg = rollDeg;
            }

            // 4. Flips (transform.up.y < 0.3 for > 0.5 s).
            if (tr.up.y < FlipUpThreshold)
            {
                rec.FlipAccum += dt;
                if (!rec.FlipCounted && rec.FlipAccum > FlipMinDuration)
                {
                    rec.FlipCounted = true;
                    rec.Flips++;
                }
            }
            else
            {
                rec.FlipAccum = 0f;
                rec.FlipCounted = false;
            }

            // 5. Stuck time (speed < 2 m/s for > 1 s after the first 3 s).
            if (simTime > StuckGracePeriod)
            {
                float speed = car.Body.linearVelocity.magnitude;
                if (speed < StuckSpeedThreshold)
                {
                    rec.LowSpeedRun += dt;
                    if (!rec.StuckActive && rec.LowSpeedRun > StuckMinDuration)
                    {
                        rec.StuckActive = true;
                        rec.StuckSeconds += rec.LowSpeedRun;
                    }
                    else if (rec.StuckActive)
                    {
                        rec.StuckSeconds += dt;
                    }
                }
                else
                {
                    rec.LowSpeedRun = 0f;
                    rec.StuckActive = false;
                }
            }

            // 6. Cheap wall/scenery and car collision contact counts (debounced events).
            CountContacts(rec, dt);
        }

        static float ProjectedDistanceAlong(WaypointTrack wp, Vector3 pos, int nearestIndex)
        {
            float baseDist = wp.DistanceAlong(nearestIndex);
            float proj = Mathf.Clamp(Vector3.Dot(pos - wp.Point(nearestIndex), wp.Forward(nearestIndex)), -3f, 3f);
            float d = baseDist + proj;
            if (wp.TotalLength > 0f)
                d = ((d % wp.TotalLength) + wp.TotalLength) % wp.TotalLength;
            return d;
        }

        static bool IsCarOffRoad(CarRecord rec)
        {
            var car = rec.Car;
            if (car.Vehicle == VehicleType.Plane) return false;
            if (car.IsOffRoad) return true;

            Transform tr = car.transform;
            if (tr.up.y > 0.5f && rec.WheelOffsets != null)
            {
                float maxDist = car.RideHeight + car.SuspensionTravel + 0.1f;
                Vector3 down = -tr.up;
                for (int i = 0; i < rec.WheelOffsets.Length; i++)
                {
                    Vector3 world = tr.TransformPoint(rec.WheelOffsets[i]);
                    if (HitIsOffRoad(world, down, maxDist, car.Body))
                        return true;
                }
                return false;
            }

            // Rolled or airborne low: check the surface straight beneath the car.
            return HitIsOffRoad(tr.position + Vector3.up * 1.5f, Vector3.down, 4f, car.Body);
        }

        static bool HitIsOffRoad(Vector3 origin, Vector3 dir, float distance, Rigidbody ownBody)
        {
            int count = Physics.RaycastNonAlloc(origin, dir, RayHits, distance, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            Collider bestCol = null;
            for (int i = 0; i < count; i++)
            {
                var h = RayHits[i];
                if (h.collider == null || h.rigidbody == ownBody) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    bestCol = h.collider;
                }
            }
            return bestCol != null && bestCol.TryGetComponent(out OffRoadSurface _);
        }

        static void CountContacts(CarRecord rec, float dt)
        {
            if (rec.WallHitCooldown > 0f) rec.WallHitCooldown -= dt;
            if (rec.CarHitCooldown > 0f) rec.CarHitCooldown -= dt;

            if (rec.PrimaryBox == null) return;

            Transform tr = rec.Car.transform;
            Vector3 center = tr.TransformPoint(rec.PrimaryBox.center);
            Vector3 half = Vector3.Scale(rec.PrimaryBox.size, tr.lossyScale) * 0.5f + new Vector3(0.08f, 0.04f, 0.08f);

            int count = Physics.OverlapBoxNonAlloc(center, half, OverlapHits, tr.rotation, ~0, QueryTriggerInteraction.Ignore);
            bool touchingWall = false;
            bool touchingCar = false;

            for (int i = 0; i < count; i++)
            {
                var col = OverlapHits[i];
                if (col == null) continue;
                if (col.attachedRigidbody == rec.Car.Body) continue;
                if (col.transform == tr || col.transform.IsChildOf(tr)) continue;

                if (col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out CarController _))
                {
                    touchingCar = true;
                    continue;
                }

                // Ignore drivable surfaces (road, shoulders, ground, shortcut, ramps) and lightweight cones.
                if (col.TryGetComponent(out OffRoadSurface _)) continue;
                string colName = col.name;
                if (colName == "Road" || colName == "Floor" || colName == "Slab" || colName == "TrafficCone") continue;

                touchingWall = true;
            }

            if (touchingWall && rec.WallHitCooldown <= 0f)
            {
                rec.WallHits++;
                rec.WallHitCooldown = HitCooldownSeconds;
            }
            if (touchingCar && rec.CarHitCooldown <= 0f)
            {
                rec.CarHits++;
                rec.CarHitCooldown = HitCooldownSeconds;
            }
        }

        // ---- Comparison table & CLI / reflection helpers -----------------------------------
        static void AppendComparisonTable(
            List<int> levelIndices,
            Dictionary<int, RunSummary> classicMap,
            Dictionary<int, RunSummary> tyreMap)
        {
            _report.AppendLine("===== CLASSIC VS TYRE COMPARISON =====");
            _report.AppendLine("Level                | Classic avg30 (pl) flips resp  stuck maxRoll | Tyre avg30 (pl)    flips resp  stuck maxRoll | Delta avg30");
            _report.AppendLine("---------------------+----------------------------------------------+----------------------------------------------+------------");

            int counted = 0;
            float sumClassicAvg = 0f, sumTyreAvg = 0f;
            float sumClassicPl = 0f, sumTyrePl = 0f;
            int sumClassicFlips = 0, sumTyreFlips = 0;
            int sumClassicResp = 0, sumTyreResp = 0;
            float sumClassicStuck = 0f, sumTyreStuck = 0f;
            float maxClassicRoll = 0f, maxTyreRoll = 0f;

            for (int i = 0; i < levelIndices.Count; i++)
            {
                int idx = levelIndices[i];
                RunSummary c, t;
                if (!classicMap.TryGetValue(idx, out c) || !tyreMap.TryGetValue(idx, out t)) continue;
                if (!c.Valid || !t.Valid) continue;

                counted++;
                sumClassicAvg += c.AvgProg30;
                sumTyreAvg += t.AvgProg30;
                sumClassicPl += c.PlayerProg30;
                sumTyrePl += t.PlayerProg30;
                sumClassicFlips += c.TotalFlips;
                sumTyreFlips += t.TotalFlips;
                sumClassicResp += c.TotalRespawns;
                sumTyreResp += t.TotalRespawns;
                sumClassicStuck += c.TotalStuck;
                sumTyreStuck += t.TotalStuck;
                if (c.MaxRollDeg > maxClassicRoll) maxClassicRoll = c.MaxRollDeg;
                if (t.MaxRollDeg > maxTyreRoll) maxTyreRoll = t.MaxRollDeg;

                float delta = t.AvgProg30 - c.AvgProg30;
                string label = string.Format(CultureInfo.InvariantCulture, "L{0:00} {1}", idx, c.LevelName);
                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "{0,-20} | {1,4:F0} m ({2,4:F0} m)      {3,3}  {4,3} {5,4:F1} s {6,3:F0} deg | {7,4:F0} m ({8,4:F0} m)      {9,3}  {10,3} {11,4:F1} s {12,3:F0} deg | {13:+0;-0;0} m\n",
                    label,
                    c.AvgProg30, c.PlayerProg30, c.TotalFlips, c.TotalRespawns, c.TotalStuck, c.MaxRollDeg,
                    t.AvgProg30, t.PlayerProg30, t.TotalFlips, t.TotalRespawns, t.TotalStuck, t.MaxRollDeg,
                    delta);
            }

            if (counted > 0)
            {
                float avgC = sumClassicAvg / counted;
                float avgT = sumTyreAvg / counted;
                float plC = sumClassicPl / counted;
                float plT = sumTyrePl / counted;
                _report.AppendLine("---------------------+----------------------------------------------+----------------------------------------------+------------");
                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "{0,-20} | {1,4:F0} m ({2,4:F0} m)      {3,3}  {4,3} {5,4:F1} s {6,3:F0} deg | {7,4:F0} m ({8,4:F0} m)      {9,3}  {10,3} {11,4:F1} s {12,3:F0} deg | {13:+0;-0;0} m\n",
                    "OVERALL (avg/sum)",
                    avgC, plC, sumClassicFlips, sumClassicResp, sumClassicStuck, maxClassicRoll,
                    avgT, plT, sumTyreFlips, sumTyreResp, sumTyreStuck, maxTyreRoll,
                    avgT - avgC);
            }
        }

        static List<int> ResolveLevels()
        {
            var result = new List<int>();
            string arg;
            if (TryGetArg("-aiLevels", out arg) && !string.IsNullOrEmpty(arg))
            {
                string[] parts = arg.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    int idx;
                    if (int.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx)
                        && idx >= 0 && idx < Levels.All.Length)
                    {
                        result.Add(idx);
                    }
                    else
                    {
                        _report.AppendLine("WARN: Ignoring invalid -aiLevels index '" + parts[i] + "'");
                    }
                }
                if (result.Count > 0) return result;
            }

            for (int i = 0; i < DefaultLevels.Length; i++)
                if (DefaultLevels[i] >= 0 && DefaultLevels[i] < Levels.All.Length)
                    result.Add(DefaultLevels[i]);
            return result;
        }

        static bool HasFlag(string flag)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        static bool TryGetArg(string flag, out string value)
        {
            value = null;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, System.StringComparison.OrdinalIgnoreCase))
                {
                    string next = args[i + 1];
                    if (!string.IsNullOrEmpty(next) && !next.StartsWith("-", System.StringComparison.Ordinal))
                    {
                        value = next;
                        return true;
                    }
                }
            }
            return false;
        }

        static bool CheckFinite(CarController car)
        {
            return IsFinite(car.transform.position)
                && IsFinite(car.transform.up)
                && IsFinite(car.Body.linearVelocity)
                && IsFinite(car.Body.angularVelocity)
                && IsFinite(car.ForwardSpeed)
                && IsFinite(car.LateralSpeed)
                && IsFinite(car.SlipFrontDeg)
                && IsFinite(car.SlipRearDeg)
                && IsFinite(car.GripUseFront)
                && IsFinite(car.GripUseRear)
                && IsFinite(car.DriftCharge);
        }

        static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        static bool IsFinite(Vector3 v)
        {
            return IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);
        }

        static void SetRaceManagerInstance(RaceManager value)
        {
            var prop = typeof(RaceManager).GetProperty("Instance",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = prop != null ? prop.GetSetMethod(true) : null;
            if (setter != null) setter.Invoke(null, new object[] { value });
        }

        static void SetRacerProgressCar(RacerProgress progress, CarController car)
        {
            var prop = typeof(RacerProgress).GetProperty("Car",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = prop != null ? prop.GetSetMethod(true) : null;
            if (setter != null) setter.Invoke(progress, new object[] { car });
        }

        static void BeginRealLookForAudit(TrackDefinition def)
        {
            RealLook.Begin(def);
            if (RealLook.Active || def == null || def.Theme != TrackTheme.Riverside || !RealLook.Enabled)
                return;

            // If RealLook.EnsureLoaded() could not load photo textures in -nographics mode,
            // try installing minimal dummy textures via reflection so both RealLook.Active and
            // RealLook.ActiveFor(def) become true without modifying RealLook.cs.
            if (TryInstallHeadlessRealTextures())
                RealLook.Begin(def);
        }

        static bool TryInstallHeadlessRealTextures()
        {
            if (_savedRealState.Attempted) return _savedRealState.Installed;
            _savedRealState.Attempted = true;

            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            System.Type t = typeof(RealLook);
            FieldInfo fLoaded = t.GetField("_loaded", flags);
            FieldInfo fLoadAttempted = t.GetField("_loadAttempted", flags);
            FieldInfo fColor = t.GetField("_colorArray", flags);
            FieldInfo fDetail = t.GetField("_detailArray", flags);
            FieldInfo fSky = t.GetField("_sky", flags);
            if (fLoaded == null || fLoadAttempted == null || fColor == null || fDetail == null || fSky == null)
                return false;

            var origColor = fColor.GetValue(null) as Texture2DArray;
            var origDetail = fDetail.GetValue(null) as Texture2DArray;
            var origSky = fSky.GetValue(null) as Texture2D;
            bool origLoaded = fLoaded.GetValue(null) is bool bLoaded && bLoaded;
            bool origAttempted = fLoadAttempted.GetValue(null) is bool bAtt && bAtt;

            Texture2DArray dummyArray = null;
            Texture2D dummySky = null;
            try
            {
                if (origColor == null || origDetail == null)
                {
                    dummyArray = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, false);
                    dummyArray.hideFlags = HideFlags.HideAndDontSave;
                }
                if (origSky == null)
                {
                    dummySky = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    dummySky.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            catch
            {
                if (dummyArray != null) Object.DestroyImmediate(dummyArray);
                if (dummySky != null) Object.DestroyImmediate(dummySky);
                return false;
            }

            Texture2DArray finalColor = origColor != null ? origColor : dummyArray;
            Texture2DArray finalDetail = origDetail != null ? origDetail : dummyArray;
            Texture2D finalSky = origSky != null ? origSky : dummySky;

            if (finalColor == null || finalDetail == null || finalSky == null)
            {
                if (dummyArray != null) Object.DestroyImmediate(dummyArray);
                if (dummySky != null) Object.DestroyImmediate(dummySky);
                return false;
            }

            _savedRealState.Installed = true;
            _savedRealState.Loaded = origLoaded;
            _savedRealState.LoadAttempted = origAttempted;
            _savedRealState.ColorArray = origColor;
            _savedRealState.DetailArray = origDetail;
            _savedRealState.Sky = origSky;
            _savedRealState.DummyArray = dummyArray;
            _savedRealState.DummySky = dummySky;

            fColor.SetValue(null, finalColor);
            fDetail.SetValue(null, finalDetail);
            fSky.SetValue(null, finalSky);
            fLoadAttempted.SetValue(null, true);
            fLoaded.SetValue(null, true);
            return true;
        }

        static void RestoreHeadlessRealTextures()
        {
            if (!_savedRealState.Installed)
            {
                _savedRealState = default(SavedRealLookState);
                return;
            }

            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            System.Type t = typeof(RealLook);
            FieldInfo fLoaded = t.GetField("_loaded", flags);
            FieldInfo fLoadAttempted = t.GetField("_loadAttempted", flags);
            FieldInfo fColor = t.GetField("_colorArray", flags);
            FieldInfo fDetail = t.GetField("_detailArray", flags);
            FieldInfo fSky = t.GetField("_sky", flags);

            if (fColor != null) fColor.SetValue(null, _savedRealState.ColorArray);
            if (fDetail != null) fDetail.SetValue(null, _savedRealState.DetailArray);
            if (fSky != null) fSky.SetValue(null, _savedRealState.Sky);
            if (fLoadAttempted != null) fLoadAttempted.SetValue(null, _savedRealState.LoadAttempted);
            if (fLoaded != null) fLoaded.SetValue(null, _savedRealState.Loaded);

            Shader.SetGlobalTexture("_CRRealColor", _savedRealState.ColorArray);
            Shader.SetGlobalTexture("_CRRealDetail", _savedRealState.DetailArray);
            Shader.SetGlobalTexture("_CRRealSky", _savedRealState.Sky);

            if (_savedRealState.DummyArray != null) Object.DestroyImmediate(_savedRealState.DummyArray);
            if (_savedRealState.DummySky != null) Object.DestroyImmediate(_savedRealState.DummySky);
            _savedRealState = default(SavedRealLookState);
        }

        static void CountWorldColliders(GameObject root, out int colliders, out int triggers)
        {
            colliders = 0;
            triggers = 0;
            if (root == null) return;
            var cols = root.GetComponentsInChildren<Collider>(false);
            for (int i = 0; i < cols.Length; i++)
            {
                var col = cols[i];
                if (col == null || !col.enabled) continue;
                colliders++;
                if (col.isTrigger) triggers++;
            }
        }
    }
}
