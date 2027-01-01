using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// The spine of the game. Creates the managers, generates the chosen track, spawns the field of
    /// cars, and moves between the menu, the race and the results board.
    /// </summary>
    public partial class GameDirector : MonoBehaviour
    {
        [Header("Race setup")]
        public int Laps = 3;
        public int AICount = 4;

        public static GameDirector Instance { get; private set; }

        public GameScreen Screen { get; private set; }
        public RaceMode Mode { get; private set; }
        public BuiltTrack Track { get; private set; }
        public BattleArena Arena { get; private set; }
        public CarController PlayerCar { get; private set; }
        public StuntTracker PlayerStunt { get; private set; }
        public RaceReport LastReport { get; private set; }
        public GhostLap Ghost { get { return _ghost; } }
        public FinishReplay Replay { get { return _replay; } }
        public Podium Podium { get { return _podium; } }
        public GarageStage GarageStage { get { return _stage; } }
        public int PlayerCarIndex { get { return _playerCarIndex; } }
        public bool IsCupRaceRecorded { get { return _cupRaceRecorded; } }
        public bool CanRestartCurrentRace { get { return !LocalDuel && (Mode != RaceMode.Cup || !_cupRaceRecorded); } }

        /// <summary>Raised once at the end of every race and battle, before the results screen opens.</summary>
        public event Action<RaceReport> OnReport;

        RaceManager _race;
        BattleManager _battle;
        GhostLap _ghost;
        FinishReplay _replay;
        Podium _podium;
        GarageStage _stage;
        bool _battleHooked;
        bool _playerCrossedFinish;
        bool _cupRaceRecorded;
        bool _reportRaisedThisRace;
        string _activePlayerRiderId = "layla";
        int _playerPowerUpsUsed;
        int _playerRespawns;
        CarController _trackedPlayerCar;
        PowerUpUser _trackedPlayerPower;
        PowerUpManager _powerUps;
        ObstacleManager _obstacles;
        UIManager _ui;

        internal void ShowRaceHit(RacerProgress owner, RacerProgress victim, PowerUpType type)
        {
            if (Mode == RaceMode.Boss && owner.IsPlayer && victim == _race.Duel?.Rival)
                _race.Duel.Hit(_race.RaceTime);
            if (!_ui) return;
            string power = PowerUpUser.DisplayName(type);
            _ui.HitToast(owner.Car.IsPlayer ? power + " hit " + victim.RacerName : owner.RacerName + " hit you with " + power, type);
        }
        CameraFollow _camera;
        Light _sun;
        TrackDefinition _currentDef;
        TrackDefinition _appliedLookDef;
        LookTier _appliedLookTier;
        LookTier _worldTier; // the look the track was built for
        Bounds _worldBounds;
        Transform _carRoot;
        Transform _trackRoot;

        int _playerCarIndex;
        readonly List<GameObject> _cars = new List<GameObject>();

        public int CurrentLevel { get; private set; }

        static bool IsAutomatedRun()
        {
            if (AutoShot.Active) return true;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return true;
#endif
            if (Application.isBatchMode) return true;
            return false;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const string FrameRateKey = "cr_android_fps";

        static int PreferredFrameRate()
        {
            int saved = PlayerPrefs.GetInt(FrameRateKey, 0);
            if (saved == 30 || saved == 60) return saved;

            // Only change the default on hardware tested over consecutive full tours.
            return SystemInfo.deviceModel.EndsWith("Redmi Note 8 Pro", StringComparison.OrdinalIgnoreCase) ? 30 : 60;
        }

        internal static void SetFrameRate(int fps)
        {
            if (fps != 30 && fps != 60) throw new ArgumentOutOfRangeException(nameof(fps));
            Application.targetFrameRate = fps;
            GraphicsQuality.ForgetScale();
            if (AutoShot.SuppressSaves) return;
            PlayerPrefs.SetInt(FrameRateKey, fps);
            PlayerPrefs.Save();
        }
#endif

        void Awake()
        {
            Instance = this;
            Mode = RaceMode.Single;

            // Resume the campaign at the highest level the player has unlocked.
            CurrentLevel = Levels.HighestUnlocked;
            Laps = Levels.All[CurrentLevel].Laps;

#if UNITY_ANDROID && !UNITY_EDITOR
            Application.targetFrameRate = PreferredFrameRate();
#else
            Application.targetFrameRate = 60;
#endif
            if (Application.isMobilePlatform)
            {
                // Phone-friendly defaults: no screen dimming mid-race, cheaper shadows.
                UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
                QualitySettings.shadowDistance = 45f;

                // Immersive fullscreen: hides the Android navigation bar, which otherwise overlays
                // the right edge of the HUD (Screen.safeArea does not report it on some devices).
                UnityEngine.Screen.fullScreen = true;
            }

            gameObject.AddComponent<AudioManager>();
            _race = gameObject.AddComponent<RaceManager>();
            _battle = gameObject.AddComponent<BattleManager>();
            _ghost = gameObject.AddComponent<GhostLap>();
            _replay = gameObject.AddComponent<FinishReplay>();
            _podium = gameObject.AddComponent<Podium>();
            _stage = gameObject.AddComponent<GarageStage>();
            _powerUps = gameObject.AddComponent<PowerUpManager>();
            _obstacles = gameObject.AddComponent<ObstacleManager>();

            _carRoot = Build.Empty("Cars", transform).transform;
            _trackRoot = Build.Empty("TrackRoot", transform).transform;

            SetupCamera();
            SetupLighting();

            _ui = gameObject.AddComponent<UIManager>();
            _ui.OnStartRace = StartRace;
            _ui.OnRestart = RestartRace;
            _ui.OnBackToMenu = GoToMenu;
            _ui.OnGoToCups = GoToCups;
            _ui.OnCarPicked = index =>
            {
                _playerCarIndex = index;
                _ui.SetSelectedCar(index);
            };
            _ui.OnLevelPicked = SelectLevel;
            _ui.OnNextLevel = HandleNextLevelButton;
            _ui.OnLookTierChanged = ApplyLook;
            _ui.BuildUI();
        }

        void Start()
        {
            RebuildTrack();
            GoToMenu();
        }

        void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_alternateFrames && UnityEngine.Rendering.OnDemandRendering.renderFrameInterval == 2)
                UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 1;
#endif
            StopSplit();
            Rules?.Link?.Dispose();
            UnhookPlayerTrackers();
            CancelPresentation();
            Weather.End();
            if (Instance == this)
            {
                RealLook.Begin(null);
                WorldLook.Cleanup();
                Instance = null;
            }
        }

        void HandleNextLevelButton()
        {
            if (Mode == RaceMode.Cup)
            {
                NextInCup();
                return;
            }
            SelectLevel(CurrentLevel + 1);
            StartRace();
        }

        void CancelPresentation()
        {
            if (_ui != null)
            {
                _ui.SetPaused(false);
                _ui.HideFinishReplayOverlay();
                _ui.HideMenus();
            }
            if (_replay != null) _replay.Cancel();
            if (_ghost != null) _ghost.End();
            if (_podium != null && _podium.IsVisible) _podium.Hide();
            if (_stage != null && _stage.IsVisible) _stage.Hide();
            Time.timeScale = 1f;
        }

        public void HidePodium()
        {
            if (_podium != null && _podium.IsVisible) _podium.Hide();
        }

        public void ShowStage(GarageStage.Scene scene)
        {
            if (_stage == null) return;
            if (_podium != null && _podium.IsVisible) _podium.Hide();

            RealLook.BeginMenu();

            VehicleType vehicle = (CurrentLevel >= 0 && CurrentLevel < Levels.All.Length)
                ? Levels.All[CurrentLevel].Vehicle
                : VehicleType.Car;
            bool automated = IsAutomatedRun();
            string riderId = automated ? RiderCatalog.All[0].Id : RiderCatalog.Selected;
            MachineId machine = Machines.ForPlayer(vehicle, _playerCarIndex);
            int eng = automated ? 0 : Upgrades.Level(machine, UpgradeKind.Engine);
            int tyr = automated ? 0 : Upgrades.Level(machine, UpgradeKind.Tyres);
            int spr = automated ? 0 : Upgrades.Level(machine, UpgradeKind.Springs);
            int bod = automated ? 0 : Upgrades.Level(machine, UpgradeKind.Body);

            _stage.Show(scene, vehicle, machine, _playerCarIndex, riderId, eng, tyr, spr, bod);

            Camera cam = _camera != null ? _camera.GetComponent<Camera>() : null;
            if (cam == null) cam = Camera.main;
            _stage.ApplyToCamera(cam, _camera);
        }

        public void HideStage()
        {
            if (_stage != null && _stage.IsVisible) _stage.Hide();
        }

        // ==============================================================================
        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.farClipPlane = WorldLook.FarthestView;
            cam.clearFlags = CameraClearFlags.SolidColor;

            _camera = cam.GetComponent<CameraFollow>();
            if (_camera == null) _camera = cam.gameObject.AddComponent<CameraFollow>();
        }

        void SetupLighting()
        {
            var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            Light sun = null;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }

            if (sun == null)
            {
                var go = new GameObject("Sun");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }

            sun.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            sun.color = new Color(1f, 0.97f, 0.88f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            _sun = sun;
        }

        // ==============================================================================
        void RebuildTrack()
        {
            CancelPresentation();
            Weather.End();
            ClearCars();
            bool replaced = Track != null || Arena != null;
            if (Track != null && Track.Root != null) Build.SafeDestroy(Track.Root.gameObject);
            if (Arena != null && Arena.Root != null) Build.SafeDestroy(Arena.Root.gameObject);
            Track = null;
            Arena = null;
            _powerUps.Clear();
            _obstacles.Clear();

            var level = Levels.All[CurrentLevel];
            var def = Mode == RaceMode.Relay ? RelayCourse.Create(RelayIndex) : level.MakeDef();
            if (Mode == RaceMode.Event) PrepareEvent(def);
            DeviceTier.CommitPending(); // the last race asked for a lower graphics level
            _worldTier = LookSettings.Current;
            RealLook.Begin(def);

            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = def.Sky;

            if (level.Battle)
            {
                Arena = ArenaBuilder.Generate(def, _trackRoot);
                if (_camera != null) _camera.StartOrbit(Arena.Center + Vector3.up * 2f, Arena.Radius * 0.85f, 18f);
                _worldBounds = WorldLook.ComputeWorldBounds(Arena.Root);
            }
            else
            {
                def.Laps = Mode == RaceMode.Relay ? 1 : Laps;
                Track = TrackBuilder.Generate(def, _trackRoot);
                if (def.RelayIndex >= 0) RelayCourse.BuildRoute(Track);
                if (_camera != null) _camera.StartOrbit(Track.Waypoints.Point(0) + Vector3.up * 2f, 34f, 16f);
                _worldBounds = WorldLook.ComputeWorldBounds(Track.Root, Track.Waypoints);
            }

            _currentDef = def;
            ApplyLook();

            // The old level is gone, but Unity keeps the meshes made for it (road, ground, merged scenery,
            // about 30 MB) until it is told to look for things nobody uses any more.
            if (replaced) Resources.UnloadUnusedAssets();
        }

        void LoadLevelForMode(int index)
        {
            if (index < 0 || index >= Levels.All.Length) return;
            bool needRebuild = CurrentLevel != index
                || (Levels.All[index].Battle ? Arena == null : Track == null)
                || Laps != Levels.All[index].Laps;
            CurrentLevel = index;
            Laps = Levels.All[index].Laps;
            if (needRebuild) RebuildTrack();
        }

        public void ApplyLook()
        {
            if (_currentDef == null) return;
            LookTier tier = LookSettings.Current;
            if (_stage != null && _stage.IsVisible
                && _appliedLookDef == _currentDef
                && _appliedLookTier == tier)
            {
                // The garage stays as it is: Medium and High differ only in how they are drawn.
                WorldLook.ApplyLevel();
                return;
            }
            var cam = _camera != null ? _camera.GetComponent<Camera>() : null;
            if (cam == null) cam = Camera.main;
            if (_stage != null && _stage.IsVisible)
            {
                _stage.RebuildForLookChange(cam, _camera, () =>
                {
                    WorldLook.Apply(_currentDef, cam, _sun, _worldBounds);
                    _appliedLookDef = _currentDef;
                    _appliedLookTier = tier;
                });
                return;
            }
            WorldLook.Apply(_currentDef, cam, _sun, _worldBounds);
            _appliedLookDef = _currentDef;
            _appliedLookTier = tier;
            if (_podium != null && _podium.IsVisible)
                _podium.ApplyToCamera(cam, _camera);
        }

        public void SelectLevel(int index)
        {
            if (!Levels.IsUnlocked(index)) return;
            CurrentLevel = index;
            Laps = Levels.All[index].Laps;
            RebuildTrack();
        }

        public void GoToMenu()
        {
            _racePick = null;
            LeaveSpecialRace();
            CancelPresentation();
            Weather.End();
            if (DeviceTier.CommitPending()) ApplyLook(); // the last race asked for a lower level
            RealLook.BeginMenu();
            if (_race != null) _race.Cancel();
            if (_battle != null) _battle.StopAllCoroutines();

            Screen = GameScreen.MainMenu;
            Mode = RaceMode.Single;
            _cupRaceRecorded = false;
            ClearCars();
            _powerUps.Clear();
            _obstacles.Clear();
            Time.timeScale = 1f;

            _ui.ShowMenu();
        }

        public void GoToCups()
        {
            CancelPresentation();
            Weather.End();
            if (DeviceTier.CommitPending()) ApplyLook(); // the last race asked for a lower level
            RealLook.BeginMenu();
            if (_race != null) _race.Cancel();
            if (_battle != null) _battle.StopAllCoroutines();

            Screen = GameScreen.MainMenu;
            Mode = RaceMode.Single;
            _cupRaceRecorded = false;
            ClearCars();
            _powerUps.Clear();
            _obstacles.Clear();
            Time.timeScale = 1f;

            _ui.ShowCups();
        }

        /// <summary>Starts a single race (or battle) on <see cref="CurrentLevel"/>.</summary>
        public void StartRace() => StartSelectedRace(null);

        internal void StartSelectedRace(MachineId? pick)
        {
            Career.Begin();
            _racePick = pick;
            Mode = RaceMode.Single;
            _cupRaceRecorded = false;
            LaunchCurrentLevel();
        }

        /// <summary>
        /// Restarts the active race in its current mode. In a cup, restarting is only permitted
        /// before the race has finished and been recorded into the cup standings.
        /// </summary>
        public void RestartRace()
        {
            if (Mode == RaceMode.Cup && _cupRaceRecorded) return;
            LaunchCurrentLevel();
        }

        /// <summary>Starts a four-race cup from Race 1 if unlocked.</summary>
        public void StartCup(int cup)
        {
            string rider = IsAutomatedRun() ? RiderCatalog.All[0].Id : RiderCatalog.Selected;
            if (!Cups.Start(cup, rider)) return;
            ContinueCup();
        }

        /// <summary>Resumes the active cup at its current unrecorded race.</summary>
        public void ContinueCup()
        {
            if (!Cups.Active || Cups.IsFinished) return;
            int levelIndex = Cups.CurrentLevelIndex;
            if (levelIndex < 0 || levelIndex >= Levels.All.Length) return;

            Mode = RaceMode.Cup;
            _cupRaceRecorded = false;
            LoadLevelForMode(levelIndex);
            LaunchCurrentLevel();
        }

        /// <summary>Abandons the active cup and clears its saved progress.</summary>
        public void AbandonCup()
        {
            Cups.Abandon();
            _cupRaceRecorded = false;
            Mode = RaceMode.Single;
            if (Screen != GameScreen.MainMenu)
                GoToMenu();
            else
                CancelPresentation();
        }

        /// <summary>Launches today's deterministic daily challenge.</summary>
        public void StartDaily()
        {
            DailyChallengeInfo today = DailyChallenge.Today;
            int levelIndex = today.LevelIndex;
            if (levelIndex < 0 || levelIndex >= Levels.All.Length) return;

            Mode = RaceMode.Daily;
            _cupRaceRecorded = false;
            LoadLevelForMode(levelIndex);
            LaunchCurrentLevel();
        }

        /// <summary>Advances to the next race of the active cup after a recorded cup race.</summary>
        public void NextInCup()
        {
            if (!Cups.Active || Cups.IsFinished)
            {
                GoToMenu();
                return;
            }
            ContinueCup();
        }

        void LaunchCurrentLevel()
        {
            CancelPresentation();
            Weather.End();
            if (_race != null) _race.Cancel();
            if (_battle != null) _battle.StopAllCoroutines();

            // The track stands there as another graphics level built it: build it again.
            DeviceTier.CommitPending();
            if ((Track != null || Arena != null) && _worldTier != LookSettings.Current)
                RebuildTrack();

            if (Levels.All[CurrentLevel].Battle)
            {
                StartBattle();
                return;
            }

            StartRaceInternal();
        }

        string ResolveActivePlayerRiderId(bool automated)
        {
            if (automated) return RiderCatalog.All[0].Id;
            if (Mode == RaceMode.Cup && Cups.Active && !string.IsNullOrEmpty(Cups.PlayerId))
                return Cups.PlayerId;
            return RiderCatalog.Selected;
        }

        void StartRaceInternal()
        {
            if (Track == null) RebuildTrack();
            RealLook.Begin(_currentDef);

            ClearCars();
            if (Mode == RaceMode.Event && !Rules.Boxes) _powerUps.Clear();
            else _powerUps.BuildFor(Track);
            if (Mode == RaceMode.Relay || (Mode == RaceMode.Event && !Rules.Hazards)) _obstacles.Clear();
            else _obstacles.BuildFor(Track);

            _race.Setup(Track, Mode == RaceMode.Relay ? 1 : Laps, Mode);
            _playerCrossedFinish = false;
            _reportRaisedThisRace = false;
            _playerPowerUpsUsed = 0;
            _playerRespawns = 0;
            HookRaceEvents();

            bool automated = IsAutomatedRun() || LocalDuel || SplitDuel;
            LevelDef level = Levels.All[CurrentLevel];
            VehicleType vehicle = Mode == RaceMode.Relay ? VehicleType.Car : Track.Definition.Vehicle;
            bool boss = Mode == RaceMode.Boss;
            float skill = Mode == RaceMode.Relay ? RelayCourse.Skill(RelayIndex) : level.AISkill;
            // Test with the same boss upgrades as in play, even against a stock vehicle.
            bool stockRivals = automated && !boss;
            bool cross = (boss || Mode == RaceMode.Single || Mode == RaceMode.Knockout) &&
                _racePick.HasValue && Machines.CanChoose(CurrentLevel,_racePick.Value);
            VehicleType pilotType = !cross ? vehicle : _racePick == MachineId.Snowmobile ? VehicleType.Bike : VehicleType.Car;
            float tuning = boss ? Mathf.Lerp(.32f,.76f,skill) : skill;

            _activePlayerRiderId = ResolveActivePlayerRiderId(automated);
            IReadOnlyList<string> rivalGrid = RivalProfiles.Grid(_activePlayerRiderId);

            MachineId playerMachine = LocalDuel ? Rules.Link.Ride : SplitDuel ? MachineId.Roadster : cross ? _racePick.Value : Machines.ForPlayer(vehicle, _playerCarIndex);
            UpgradeEffects playerUpgrades = automated ? UpgradeEffects.Neutral : Upgrades.Effects(playerMachine);
            UpgradeEffects rivalUpgrades = stockRivals ? UpgradeEffects.Neutral : Upgrades.RivalEffects(tuning);
            int pEng = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Engine);
            int pTyr = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Tyres);
            int pSpr = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Springs);
            int pBod = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Body);
            int rStep = stockRivals ? 0 : Mathf.Clamp(Mathf.RoundToInt(tuning * Upgrades.MaxStep), 0, Upgrades.MaxStep);

            bool hasDailyFastRival = Mode == RaceMode.Daily && !automated
                && DailyChallenge.Today.LevelIndex == CurrentLevel
                && DailyChallenge.Today.Goal == DailyGoalKind.WinWithFastRival;
            string fastRivalId = hasDailyFastRival ? DailyChallenge.Today.FastRivalId : "";
            float fastRivalBoost = hasDailyFastRival ? DailyChallenge.Today.RivalSpeedBoost : 1f;

            int gridCount = Track.StartGrid.Count;
            int playerSlot = Mathf.Clamp(Mode == RaceMode.Event ? Rules.Opponents : boss ? 1 : AICount, 0, gridCount - 1);

            var usedColors = new List<int> { _playerCarIndex };
            int rivalIndex = 0;

            for (int slot = 0; slot <= playerSlot; slot++)
            {
                bool isPlayer = slot == playerSlot;
                bool chase = Mode==RaceMode.Cup || Mode==RaceMode.Event && Rules.Kind==EventKind.Pursuit;
                Pose pose = Track.StartGrid[chase ? (isPlayer ? 0 : slot+1) : slot];
                if ((boss || SplitDuel || (Mode == RaceMode.Event && Rules.Kind == EventKind.Drag)) && isPlayer)
                {
                    // Mirror pole across the centre line for an even start.
                    pose = Track.StartGrid[0];
                    pose.position += pose.rotation * Vector3.right * 5.6f;
                }

                GameObject carGo;
                string riderId;
                RivalProfile? appliedProfile = null;

                if (isPlayer)
                {
                    riderId = _activePlayerRiderId;
                    carGo = CarFactory.Spawn(_playerCarIndex, Palette.CarName(_playerCarIndex), true,
                        AIPersonality.Speedy, pose, _carRoot, pilotType, riderId,
                        engineUpgrade: pEng, tyresUpgrade: pTyr, springsUpgrade: pSpr, bodyUpgrade: pBod,
                        machine: playerMachine);
                    PlayerCar = carGo.GetComponent<CarController>();
                }
                else
                {
                    string rivalId = rivalGrid[(boss ? (int)_race.Duel.Champion.Theme : rivalIndex) % rivalGrid.Count];
                    RivalProfile prof = RivalProfiles.For(rivalId);
                    int colorIndex = boss ? _race.Duel.Champion.Paint : prof.PaintIndex;
                    if (usedColors.Contains(colorIndex))
                        colorIndex = NextFreeColor(usedColors);
                    if (boss) prof = _race.Duel.Champion.Profile(rivalId, colorIndex);
                    usedColors.Add(colorIndex);
                    riderId = prof.Id;
                    appliedProfile = prof;
                    rivalIndex++;

                    carGo = CarFactory.Spawn(colorIndex, prof.DisplayName, false, PersonalityFromProfile(prof),
                        pose, _carRoot, vehicle, riderId,
                        engineUpgrade: rStep, tyresUpgrade: rStep, springsUpgrade: rStep, bodyUpgrade: rStep,
                        machine: SplitDuel ? playerMachine : boss ? BossBattles.Prize(CurrentLevel) :
                            Machines.ForRival(vehicle, colorIndex, rivalIndex - 1, playerSlot, CurrentLevel),
                        fixedPerformance: boss || SplitDuel);
                }

                _cars.Add(carGo);
                var progress = carGo.GetComponent<RacerProgress>();
                progress.GridSlot = slot;
                progress.RiderId = riderId;
                _race.Register(progress);

                if (appliedProfile.HasValue)
                {
                    var rivalAi = carGo.GetComponent<AICarController>();
                    if (rivalAi != null) rivalAi.ApplyRivalProfile(appliedProfile.Value);
                }
            }

            // Bind the AI now that the player exists, scaled to the level's difficulty.
            for (int i = 0; i < _cars.Count; i++)
            {
                var body = _cars[i].GetComponent<CarController>();
                if (body != null)
                {
                    body.TrackRef = Track.Waypoints;
                    // Every racer drives the level's surface: ice slides, sand ploughs, rock rumbles.
                    body.Surface = SurfaceProfile.For(Mode == RaceMode.Relay ? SurfaceType.Asphalt : Track.Definition.Surface);
                    body.UpgradeEffects = Machines.WithTraits(body.IsPlayer ? playerUpgrades : rivalUpgrades,
                        body.Machine, body.Surface.Type, level.Name);
                }

                var ai = _cars[i].GetComponent<AICarController>();
                if (ai == null) continue;
                ai.Bind(Track.Waypoints, PlayerCar != null ? PlayerCar.transform : null);
                if (boss)
                {
                    if (!body.IsPlayer) ai.SpeedScale = Mathf.Lerp(1.035f,1.085f,skill);
                    continue;
                }
                ai.SpeedScale *= 0.88f + 0.20f * skill;
                ai.MistakeChance = Mathf.Max(0.02f, ai.MistakeChance * (1.35f - skill));

                if (hasDailyFastRival && !string.IsNullOrEmpty(fastRivalId))
                {
                    var prog = _cars[i].GetComponent<RacerProgress>();
                    if (prog != null && !prog.IsPlayer
                        && string.Equals(prog.RiderId, fastRivalId, StringComparison.OrdinalIgnoreCase))
                    {
                        ai.SpeedScale *= fastRivalBoost;
                    }
                }
            }

            // Physics has not stepped yet, so nudge anyone whose grid slot overlaps scenery.
            Physics.SyncTransforms();
            for (int i = 0; i < _cars.Count; i++)
            {
                var car = _cars[i].GetComponent<CarController>();
                if (car != null) car.ResolveSpawnOverlap();
            }

            if (PlayerCar != null)
            {
                PlayerStunt = PlayerCar.GetComponent<StuntTracker>();
                if (PlayerStunt == null) PlayerStunt = PlayerCar.gameObject.AddComponent<StuntTracker>();
                PlayerStunt.ResetTracker();

                var playerPower = PlayerCar.GetComponent<PowerUpUser>();
                var playerProgress = PlayerCar.GetComponent<RacerProgress>();
                HookPlayerTrackers(PlayerCar, playerPower);

                if (_ghost != null)
                {
                    bool useGhost = (Mode == RaceMode.Single || Mode == RaceMode.Daily) && !automated;
                    if (useGhost) _ghost.Begin(PlayerCar, playerProgress, CurrentLevel);
                    else _ghost.End();
                }

                _ui.SetPlayer(PlayerCar, playerPower, playerProgress);
                if (_camera != null) _camera.SetTarget(PlayerCar.transform);
            }

            _ui.SetTrack(Track);
            _ui.ShowHud();
            _ui.SetVehicle(pilotType);
            if (Mode==RaceMode.Cup || Mode==RaceMode.Event && Rules.Kind==EventKind.Pursuit)
                _race.BeginChase(CurrentLevel);
            if (Mode == RaceMode.Event) BeginEvent();
            _ui.SetHint(_race.Chase!=null ? PursuitRun.Brief : Mode == RaceMode.Event ? Rules.Hint : boss ? "Hit " + _race.Duel.Champion.Name + " during the charge to stop the boost" :
                IsSpecialRace ? Mode == RaceMode.Relay ? "Drive through the blue gate to switch to a boat" :
                "Every 30 seconds the last racer drops out" : HintFor(pilotType));
            _ui.SetLiveLevelGoals(IsSpecialRace ? -1 : CurrentLevel, false);
            if (!IsSpecialRace) ShowPreRaceInfo();

            PowerWarmup.Begin(vehicle, Mode == RaceMode.Relay, Track);
            Screen = GameScreen.Racing;
            Weather.Begin(Mode == RaceMode.Relay ? RelayCourse.ThemeLevel(RelayIndex) : CurrentLevel);
            if (SplitDuel) StartSplit();
            if (LocalDuel) StartLink();
            else _race.BeginCountdown();
        }

        void ShowPreRaceInfo()
        {
            string duelId = RivalProfiles.DuelRival(CurrentLevel, _activePlayerRiderId);
            string cupName = "";
            int cupRaceNum = 0;
            int cupRaceCount = 0;
            if (Mode == RaceMode.Cup && Cups.Active)
            {
                int ci = Cups.ActiveCupIndex;
                if (ci >= 0 && ci < Cups.All.Length)
                {
                    cupName = Cups.All[ci].Name;
                    cupRaceNum = Cups.CurrentRaceIndex + 1;
                    cupRaceCount = Cups.All[ci].RaceCount;
                }
            }
            _ui.ShowPreRaceCard(duelId, cupName, cupRaceNum, cupRaceCount);
        }

        const string PrefCtlSeen = "cr_ctl_seen";

        /// <summary>The one-line coaching note during the countdown, per device, scheme and vehicle.</summary>
        static string HintFor(VehicleType vehicle)
        {
            ControlDevices.Poll();

            if (TouchControls.ShouldShow)
            {
                ControlScheme scheme = ControlSettings.Scheme;
                if (scheme == ControlScheme.Tilt && !TiltSteer.Available)
                    scheme = ControlScheme.Stick;

                bool isGroundOrWater = vehicle == VehicleType.Car
                    || vehicle == VehicleType.Bike
                    || vehicle == VehicleType.Boat
                    || vehicle == VehicleType.Speedboat;

                if (scheme == ControlScheme.Stick && ControlSettings.AutoGas && isGroundOrWater
                    && !IsAutomatedRun() && ControlSettings.CanPersist)
                {
                    int seen = PlayerPrefs.GetInt(PrefCtlSeen, 0);
                    if (seen < 3)
                    {
                        PlayerPrefs.SetInt(PrefCtlSeen, seen + 1);
                        PlayerPrefs.Save();
                        return "New: steer with the stick on the left, the gas is automatic";
                    }
                }

                switch (vehicle)
                {
                    case VehicleType.Plane:
                        return "Stunt makes a loop. Steer to a side with Stunt to roll";
                    case VehicleType.Tank:
                        return "Drag Fire to aim, let go to shoot";
                    case VehicleType.Bike:
                        return scheme == ControlScheme.Stick
                            ? "Pull back for a wheelie. Jump, then Slide and pull back to flip"
                            : "Hold Slide in the air to flip";
                    case VehicleType.Boat:
                    case VehicleType.Speedboat:
                        return scheme == ControlScheme.Stick
                            ? "Pull back to jump the waves, push forward to stay flat"
                            : "Hold Drift to carve round the bends";
                    default:
                        return "Hold Drift in the bends to fill Boost";
                }
            }

            if (ControlDevices.Last == ControlDevice.Controller)
            {
                switch (vehicle)
                {
                    case VehicleType.Bike:
                        return "Pull the stick back for a wheelie, bottom button slides";
                    case VehicleType.Boat:
                    case VehicleType.Speedboat:
                        return "Pull the stick back to jump, push it to stay flat";
                    case VehicleType.Plane:
                        return "Bottom button loops, shoulder buttons roll";
                    case VehicleType.Tank:
                        return "Right stick aims, right trigger fires";
                    default:
                        return "Bottom button drifts, right button fires the boost";
                }
            }

            switch (vehicle)
            {
                case VehicleType.Plane:
                    return "Double tap A or D to roll, W to loop, E to boost";
                case VehicleType.Tank:
                    return "Space fires the main gun. Inner ring shows reload";
                default:
                    return "Stunts fill boost. Press E or double tap W";
            }
        }

        void StartBattle()
        {
            if (Arena == null) RebuildTrack();
            RealLook.Begin(_currentDef);

            ClearCars();
            _powerUps.Clear();
            _obstacles.Clear();
            if (_ghost != null) _ghost.End();

            _reportRaisedThisRace = false;
            _playerPowerUpsUsed = 0;
            _playerRespawns = 0;

            bool automated = IsAutomatedRun();
            var level = Levels.All[CurrentLevel];
            float skill = level.AISkill;
            VehicleType vehicle = level.Vehicle;

            _activePlayerRiderId = ResolveActivePlayerRiderId(automated);
            IReadOnlyList<string> rivalGrid = RivalProfiles.Grid(_activePlayerRiderId);

            MachineId playerMachine = Machines.ForPlayer(vehicle, _playerCarIndex);
            UpgradeEffects playerUpgrades = automated ? UpgradeEffects.Neutral : Upgrades.Effects(playerMachine);
            UpgradeEffects rivalUpgrades = automated ? UpgradeEffects.Neutral : Upgrades.RivalEffects(skill);
            int pEng = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Engine);
            int pTyr = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Tyres);
            int pSpr = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Springs);
            int pBod = automated ? 0 : Upgrades.Level(playerMachine, UpgradeKind.Body);
            int rStep = automated ? 0 : Mathf.Clamp(Mathf.RoundToInt(skill * Upgrades.MaxStep), 0, Upgrades.MaxStep);

            bool hasDailyFastRival = Mode == RaceMode.Daily && !automated
                && DailyChallenge.Today.LevelIndex == CurrentLevel
                && DailyChallenge.Today.Goal == DailyGoalKind.WinWithFastRival;
            string fastRivalId = hasDailyFastRival ? DailyChallenge.Today.FastRivalId : "";
            float fastRivalBoost = hasDailyFastRival ? DailyChallenge.Today.RivalSpeedBoost : 1f;

            var fighters = new List<RacerProgress>();
            var usedColors = new List<int> { _playerCarIndex };
            int rivalIndex = 0;

            for (int slot = 0; slot < Arena.Spawns.Count; slot++)
            {
                Pose pose = Arena.Spawns[slot];
                bool isPlayer = slot == 0;

                GameObject carGo;
                string riderId;
                RivalProfile? appliedProfile = null;

                if (isPlayer)
                {
                    riderId = _activePlayerRiderId;
                    carGo = CarFactory.Spawn(_playerCarIndex, Palette.CarName(_playerCarIndex), true,
                        AIPersonality.Speedy, pose, _carRoot, vehicle, riderId,
                        engineUpgrade: pEng, tyresUpgrade: pTyr, springsUpgrade: pSpr, bodyUpgrade: pBod,
                        machine: playerMachine);
                    PlayerCar = carGo.GetComponent<CarController>();
                }
                else
                {
                    string rivalId = rivalGrid[rivalIndex % rivalGrid.Count];
                    RivalProfile prof = RivalProfiles.For(rivalId);
                    int colorIndex = prof.PaintIndex;
                    if (usedColors.Contains(colorIndex))
                        colorIndex = NextFreeColor(usedColors);
                    usedColors.Add(colorIndex);
                    riderId = prof.Id;
                    appliedProfile = prof;
                    rivalIndex++;

                    carGo = CarFactory.Spawn(colorIndex, prof.DisplayName, false, PersonalityFromProfile(prof),
                        pose, _carRoot, vehicle, riderId,
                        engineUpgrade: rStep, tyresUpgrade: rStep, springsUpgrade: rStep, bodyUpgrade: rStep);
                }

                _cars.Add(carGo);
                var progress = carGo.GetComponent<RacerProgress>();
                progress.GridSlot = slot;
                progress.RiderId = riderId;
                fighters.Add(progress);

                if (appliedProfile.HasValue)
                {
                    var rivalAi = carGo.GetComponent<AICarController>();
                    if (rivalAi != null) rivalAi.ApplyRivalProfile(appliedProfile.Value);
                }
            }

            SurfaceProfile arenaSurface = SurfaceProfile.For(level.MakeDef().Surface);
            for (int i = 0; i < _cars.Count; i++)
            {
                var body = _cars[i].GetComponent<CarController>();
                if (body != null)
                {
                    if (vehicle == VehicleType.Plane) body.FlightMaxClimb = 20f;
                    body.Surface = arenaSurface;
                    body.UpgradeEffects = Machines.WithTraits(body.IsPlayer ? playerUpgrades : rivalUpgrades,
                        body.Machine, body.Surface.Type, level.Name);
                }

                var ai = _cars[i].GetComponent<AICarController>();
                if (ai == null) continue;
                ai.BattleMode = true;
                ai.SpeedScale *= 0.88f + 0.20f * skill;
                ai.MistakeChance = Mathf.Max(0.02f, ai.MistakeChance * (1.35f - skill));

                if (hasDailyFastRival && !string.IsNullOrEmpty(fastRivalId))
                {
                    var prog = _cars[i].GetComponent<RacerProgress>();
                    if (prog != null && !prog.IsPlayer
                        && string.Equals(prog.RiderId, fastRivalId, StringComparison.OrdinalIgnoreCase))
                    {
                        ai.SpeedScale *= fastRivalBoost;
                    }
                }
            }

            Physics.SyncTransforms();
            for (int i = 0; i < _cars.Count; i++)
            {
                var car = _cars[i].GetComponent<CarController>();
                if (car != null) car.ResolveSpawnOverlap();
            }

            _battle.Setup(Arena, fighters);

            if (PlayerCar != null)
            {
                PlayerStunt = PlayerCar.GetComponent<StuntTracker>();
                if (PlayerStunt == null) PlayerStunt = PlayerCar.gameObject.AddComponent<StuntTracker>();
                PlayerStunt.ResetTracker();

                var playerPower = PlayerCar.GetComponent<PowerUpUser>();
                var playerProgress = PlayerCar.GetComponent<RacerProgress>();
                HookPlayerTrackers(PlayerCar, playerPower);

                _ui.SetPlayer(PlayerCar, playerPower, playerProgress);
                if (_camera != null) _camera.SetTarget(PlayerCar.transform);
            }

            _ui.SetTrack(null);
            _ui.ShowHud();
            _ui.SetVehicle(vehicle);
            _ui.SetHint("Grab a weapon box. Last one standing wins");
            _ui.SetLiveLevelGoals(CurrentLevel, true);
            ShowPreRaceInfo();
            PowerWarmup.Begin(vehicle, false, null);
            Screen = GameScreen.Racing;

            HookBattleEvents();
            Weather.Begin(CurrentLevel);
            _battle.Begin();
        }

        void HookBattleEvents()
        {
            if (_battleHooked) return;
            _battleHooked = true;

            _battle.OnCountdownTick += value =>
            {
                _ui.PlayCountdown(value);
                if (value <= 0) _ui.OnRaceGo();
            };
            _battle.OnBattleEnded += () =>
            {
                if (_reportRaisedThisRace) return;
                _reportRaisedThisRace = true;

                _ui.SetPaused(false);
                _ui.HideFinishReplayOverlay();
                Weather.End();
                Time.timeScale = 1f;
                Screen = GameScreen.Results;
                if (PlayerStunt != null) PlayerStunt.BankChain();

                var order = _battle.FinalOrder;
                RacerProgress player = null;
                for (int i = 0; i < order.Count; i++)
                {
                    var p = order[i];
                    if (p == null) continue;
                    if (p.IsPlayer) player = p;
                    if (p.Car != null) p.Car.SetFinishMood(p.Position);
                }

                bool automated = IsAutomatedRun();
                bool unlockedNew = false;
                if (!automated && player != null && player.Position <= 2)
                    unlockedNew = Levels.UnlockNext(CurrentLevel);

                RaceReport report = BuildAndRecordReport(
                    order, player, isBattle: true, playerFinished: true,
                    playerTime: player != null ? player.FinishTime : 0f,
                    coins: 0, unlockedNew: unlockedNew,
                    evaluateStars: false, out _);

                bool showNext = Mode == RaceMode.Cup
                    ? (Cups.Active && !Cups.IsFinished)
                    : (CurrentLevel + 1 < Levels.All.Length && Levels.IsUnlocked(CurrentLevel + 1));
                report.CanAdvanceLevel = showNext;

                if (ShouldShowResultsPodium(report))
                    ShowResultsPodium(report);
                else if (_camera != null && Arena != null)
                    _camera.StartOrbit(Arena.Center + Vector3.up * 2f, 22f, 12f);

                PublishReport(report);
                if (!_ui.IsShowingReport(report))
                    _ui.ShowResults(report);
            };
        }

        static AIPersonality PersonalityFromProfile(RivalProfile prof)
        {
            if (prof.Aggression >= 0.75f) return AIPersonality.Aggressive;
            if (prof.CornerMargin >= 0.75f) return AIPersonality.Defensive;
            if (prof.Consistency >= 0.65f) return AIPersonality.Speedy;
            return AIPersonality.Beginner;
        }

        void HookPlayerTrackers(CarController car, PowerUpUser power)
        {
            UnhookPlayerTrackers();
            _trackedPlayerCar = car;
            _trackedPlayerPower = power;
            if (_trackedPlayerCar != null) _trackedPlayerCar.OnRespawned += HandlePlayerRespawned;
            if (_trackedPlayerPower != null) _trackedPlayerPower.OnPowerUsed += HandlePlayerPowerUsed;
        }

        void UnhookPlayerTrackers()
        {
            if (_trackedPlayerCar != null)
            {
                _trackedPlayerCar.OnRespawned -= HandlePlayerRespawned;
                _trackedPlayerCar = null;
            }
            if (_trackedPlayerPower != null)
            {
                _trackedPlayerPower.OnPowerUsed -= HandlePlayerPowerUsed;
                _trackedPlayerPower = null;
            }
        }

        void HandlePlayerRespawned() { _playerRespawns++; }
        void HandlePlayerPowerUsed(PowerUpType _) { _playerPowerUpsUsed++; }

        int NextFreeColor(List<int> used)
        {
            for (int i = 0; i < Palette.CarBody.Length; i++)
                if (!used.Contains(i)) return i;
            return UnityEngine.Random.Range(0, Palette.CarBody.Length);
        }

        void ClearCars()
        {
            StopSplit();
            UnhookPlayerTrackers();
            for (int i = 0; i < _cars.Count; i++)
                if (_cars[i] != null) Build.SafeDestroy(_cars[i]);
            _cars.Clear();
            PlayerCar = null;
            PlayerStunt = null;
        }

        // ==============================================================================
        bool _hooked;

        void HookRaceEvents()
        {
            if (_hooked) return;
            _hooked = true;

            _race.OnEliminated += ShowElimination;
            _race.OnCountdownTick += value => _ui.PlayCountdown(value);
            _race.OnOutOfBounds += racer =>
            {
                if (racer.IsPlayer) _ui.Toast("Return to the track!", ControlArt.Red, 2f);
            };
            _race.OnRaceStarted += () =>
            {
                _ui.OnRaceGo();
            };
            _race.OnLapCompleted += racer =>
            {
                if (!racer.IsPlayer) return;
                if (racer.Lap >= _race.TotalLaps && _race.TotalLaps > 1)
                    _ui.ShowFinalLapBanner();
                else
                    _ui.Toast("Lap " + racer.Lap + " of " + _race.TotalLaps, ControlArt.Amber);
                AudioManager.Play(SfxId.Lap);
            };
            _race.OnRacerFinished += racer =>
            {
                if (SplitDuel) _race.DeferFinish();
                if (!racer.IsPlayer) return;
                _playerCrossedFinish = true;
                if (LocalDuel) _race.DeferFinish();
                if (PlayerStunt != null) PlayerStunt.BankChain();
                AudioManager.Play(SfxId.Finish);
                if (Track != null)
                    FX.Confetti(Track.Waypoints.Point(Mathf.Max(0,Track.Definition.FinishPoint)) + Vector3.up * 2f,
                                new Color(1f, 0.8f, 0.2f), new Color(0.4f, 0.8f, 1f));

                if (!IsSpecialRace && !IsAutomatedRun() && _replay != null && PlayerCar != null && _camera != null)
                {
                    _race.DeferFinish();
                    _ui.ShowFinishReplayOverlay(racer.Position, () =>
                    {
                        if (_replay != null) _replay.Skip();
                    });
                    _replay.Play(PlayerCar, _camera, () =>
                    {
                        if (_ui != null) _ui.HideFinishReplayOverlay();
                        if (_race != null) _race.CompleteDeferredFinish();
                    });
                }
                else
                {
                    _ui.ShowFinishBanner(racer.Position);
                }
            };
            _race.OnRaceEnded += () =>
            {
                if (_reportRaisedThisRace) return;
                _reportRaisedThisRace = true;

                _ui.SetPaused(false);
                _ui.HideFinishReplayOverlay();
                if (_replay != null && _replay.IsPlaying) _replay.Cancel();
                Time.timeScale = 1f;
                Weather.End();

                Screen = GameScreen.Results;
                if (PlayerStunt != null) PlayerStunt.BankChain();

                if (IsSpecialRace)
                {
                    FinishSpecialRace();
                    return;
                }

                var finishOrder = _race.FinishOrder;
                for (int i = 0; i < finishOrder.Count; i++)
                {
                    var r = finishOrder[i];
                    if (r != null && r.Car != null)
                        r.Car.SetFinishMood(r.Position);
                }

                bool automated = IsAutomatedRun();
                var player = _race.PlayerProgress;
                bool unlockedNew = false;
                if (!automated && player != null && player.Position <= 2)
                    unlockedNew = Levels.UnlockNext(CurrentLevel);

                var powerUser = player != null ? player.GetComponent<PowerUpUser>() : null;
                int coins = powerUser != null ? powerUser.Coins : 0;
                bool finished = _playerCrossedFinish && player != null && player.FinishTime > 0.01f;
                float playerTime = finished ? player.FinishTime : _race.RaceTime;

                ResultsStars starResults;
                RaceReport report = BuildAndRecordReport(
                    finishOrder, player, isBattle: false, playerFinished: finished,
                    playerTime: playerTime, coins: coins, unlockedNew: unlockedNew,
                    evaluateStars: true, out starResults);

                bool showNext = Mode == RaceMode.Cup
                    ? (Cups.Active && !Cups.IsFinished)
                    : (CurrentLevel + 1 < Levels.All.Length && Levels.IsUnlocked(CurrentLevel + 1));
                report.CanAdvanceLevel = showNext;

                if (ShouldShowResultsPodium(report))
                    ShowResultsPodium(report);
                else if (_camera != null && PlayerCar != null)
                    _camera.StartOrbit(PlayerCar.transform.position, 14f);

                PublishReport(report);
                if (!_ui.IsShowingReport(report))
                    _ui.ShowResults(report);
            };
        }

        RaceReport BuildAndRecordReport(
            List<RacerProgress> order,
            RacerProgress player,
            bool isBattle,
            bool playerFinished,
            float playerTime,
            int coins,
            bool unlockedNew,
            bool evaluateStars,
            out ResultsStars starResults)
        {
            bool automated = IsAutomatedRun();
            int stuntScore = PlayerStunt != null ? PlayerStunt.TotalScore : 0;
            LevelGoal goal = LevelGoals.For(CurrentLevel);

            float bestLap = (!isBattle && player != null
                && player.BestLapTime > 0.01f && player.BestLapTime < float.MaxValue * 0.5f)
                ? player.BestLapTime
                : 0f;

            var report = new RaceReport
            {
                Mode = Mode,
                LevelIndex = CurrentLevel,
                IsBattle = isBattle,
                PlayerPlace = player != null ? player.Position : 0,
                PlayerFinished = playerFinished,
                PlayerTime = playerTime,
                BestLap = bestLap,
                CoinsCollected = coins,
                UnlockedNextLevel = unlockedNew,
                Goal = goal,
                StuntScore = stuntScore
            };

            if (order != null)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    var r = order[i];
                    if (r == null) continue;
                    report.Order.Add(new RaceFinishEntry
                    {
                        Place = r.Position > 0 ? r.Position : (i + 1),
                        RiderId = string.IsNullOrEmpty(r.RiderId) ? (r.IsPlayer ? _activePlayerRiderId : "") : r.RiderId,
                        Name = r.RacerName,
                        Time = r.FinishTime,
                        IsPlayer = r.IsPlayer,
                        PaintIndex = r.CarIndex
                    });
                }
            }

            // 1. Base points (place + coins + first-time level unlock)
            int placePts = 0;
            int coinPts = 0;
            int unlockPts = 0;
            if (player != null)
            {
                placePts = Wallet.RaceReward(player.Position, 0, false);
                coinPts = coins * 5;
                unlockPts = unlockedNew ? 100 : 0;
                int baseEarned = Wallet.RaceReward(player.Position, coins, unlockedNew);
                if (!automated && Mode != RaceMode.Boss && Mode != RaceMode.Event) Wallet.Add(baseEarned);
            }

            if (IsSpecialRace)
            {
                report.CourseName = Track.Definition.Name;
                report.Points = new RacePointsBreakdown { Place = placePts, Coins = coinPts };
                if (Mode == RaceMode.Boss)
                {
                    report.BossRunnerUpFinished = _race.FinishOrder.Count == 2 &&
                        _race.FinishOrder[1].CheckpointsPassed == _race.Track.Checkpoints.Count * _race.TotalLaps;
                    BossBattles.Settle(report, automated);
                }
                starResults = default;
                return report;
            }

            // 2. Stars (win, time, stunts)
            int starsBefore = Stars.Get(CurrentLevel);
            int earnedMask = 0;
            int newMask = 0;
            int starsAfter = starsBefore;

            if (evaluateStars)
            {
                bool won = player != null && player.Position == 1;
                bool beatTime = playerFinished && playerTime <= goal.TargetTime;
                bool hitStunt = stuntScore >= goal.TargetStunts;
                earnedMask = Stars.MakeMask(won, beatTime, hitStunt);
                newMask = automated ? (earnedMask & ~starsBefore) : Stars.Record(CurrentLevel, earnedMask);
                starsAfter = automated ? (starsBefore | earnedMask) : Stars.Get(CurrentLevel);
            }

            report.StarsBeforeMask = starsBefore;
            report.StarsEarnedMask = earnedMask;
            report.StarsNewMask = newMask;
            report.StarsAfterMask = starsAfter;
            report.StarsEarnedCount = Stars.CountBits(earnedMask);
            report.StarsNewCount = Stars.CountBits(newMask);
            report.TotalStars = Stars.Total;
            report.MaxStars = Stars.MaxTotal;

            starResults = evaluateStars
                ? new ResultsStars
                {
                    Show = true,
                    LevelIndex = CurrentLevel,
                    Goal = goal,
                    EarnedMask = earnedMask,
                    SavedMask = starsAfter,
                    NewMask = newMask,
                    PlayerPosition = report.PlayerPlace,
                    PlayerTime = playerTime,
                    PlayerFinished = playerFinished,
                    StuntScore = stuntScore,
                    TotalStars = report.TotalStars,
                    MaxStars = report.MaxStars
                }
                : default(ResultsStars);

            // 3. Rival duel
            int duelPts = 0;
            string duelId = RivalProfiles.DuelRival(CurrentLevel, _activePlayerRiderId);
            if (!string.IsNullOrEmpty(duelId))
            {
                int duelPlace = 0;
                for (int i = 0; i < report.Order.Count; i++)
                {
                    if (string.Equals(report.Order[i].RiderId, duelId, StringComparison.OrdinalIgnoreCase))
                    {
                        duelPlace = report.Order[i].Place;
                        break;
                    }
                }
                if (duelPlace > 0 && report.PlayerPlace > 0)
                {
                    bool duelWon = report.PlayerPlace < duelPlace;
                    duelPts = automated ? 0 : RivalProfiles.RecordDuel(duelId, duelWon);
                    report.HasDuel = true;
                    report.DuelRivalId = duelId;
                    report.DuelRivalName = RivalProfiles.For(duelId).DisplayName;
                    report.DuelRivalPlace = duelPlace;
                    report.DuelWon = duelWon;
                    report.DuelRewardPoints = duelPts;
                    report.DuelTotalWins = RivalProfiles.DuelsWon(duelId);
                    report.DuelTotalLosses = RivalProfiles.DuelsLost(duelId);
                }
            }

            // 4. Daily challenge evaluation
            int dailyPts = 0;
            if (Mode == RaceMode.Daily && !automated)
            {
                DailyChallengeInfo today = DailyChallenge.Today;
                var dailyInput = new DailyResult
                {
                    LevelIndex = CurrentLevel,
                    Finished = playerFinished,
                    Position = report.PlayerPlace,
                    FinishTime = playerTime,
                    CoinsCollected = coins,
                    StuntScore = stuntScore,
                    PowerUpsUsed = _playerPowerUpsUsed,
                    Respawns = _playerRespawns
                };
                DailyEvaluation eval = DailyChallenge.Evaluate(in dailyInput);
                report.HasDailyEvaluation = true;
                report.DailyChallenge = today;
                report.DailyEvaluation = eval;
                dailyPts = eval.NewlyClaimed ? eval.RewardPoints : 0;
            }

            // 5. Cup standings & finish
            int cupPts = 0;
            if (Mode == RaceMode.Cup && Cups.Active && !_cupRaceRecorded && !automated)
            {
                int cupIdx = Cups.ActiveCupIndex;
                int raceIdx = Cups.CurrentRaceIndex;
                CupDef cupDef = (cupIdx >= 0 && cupIdx < Cups.All.Length) ? Cups.All[cupIdx] : null;

                IReadOnlyList<CupStanding> before = Cups.Standings();
                for (int i = 0; i < before.Count; i++)
                    report.CupStandingsBefore.Add(before[i]);

                var idOrder = new List<string>(report.Order.Count);
                for (int i = 0; i < report.Order.Count; i++)
                    if (!string.IsNullOrEmpty(report.Order[i].RiderId))
                        idOrder.Add(report.Order[i].RiderId);

                Cups.RecordRace(idOrder);
                _cupRaceRecorded = true;

                // Snapshot standings BEFORE Cups.Finish() clears active in-memory cup state.
                IReadOnlyList<CupStanding> after = Cups.Standings();
                for (int i = 0; i < after.Count; i++)
                    report.CupStandingsAfter.Add(after[i]);

                report.IsCupRace = true;
                report.CupIndex = cupIdx;
                report.CupName = cupDef != null ? cupDef.Name : "";
                report.CupRaceIndex = raceIdx;
                report.CupRaceCount = cupDef != null ? cupDef.RaceCount : Cups.RacesPerCup;

                if (Cups.IsFinished)
                {
                    CupFinishResult cupRes = Cups.Finish();
                    report.CupFinished = true;
                    report.CupResult = cupRes;
                    cupPts = cupRes.RewardPoints;
                }
            }

            report.Points = new RacePointsBreakdown
            {
                Place = placePts,
                Coins = coinPts,
                Unlock = unlockPts,
                Stars = 0,
                Duel = duelPts,
                Daily = dailyPts,
                Cup = cupPts
            };

            return report;
        }

        void PublishReport(RaceReport report)
        {
            if (!IsAutomatedRun() && Career.Award(report))
                _ui.Toast("Weekly medal earned  /  Gold decals available", ControlArt.Amber, 3f);
            LastReport = report;
            Action<RaceReport> handler = OnReport;
            if (handler != null) handler(report);
        }

        bool ShouldShowResultsPodium(RaceReport report)
        {
            return report != null
                && !IsAutomatedRun()
                && _podium != null;
        }

        void ShowResultsPodium(RaceReport report)
        {
            if (_stage != null && _stage.IsVisible) _stage.Hide();

            string[] topIds;
            if (report.IsCupRace && report.CupFinished && report.CupStandingsAfter.Count > 0)
            {
                int count = Mathf.Min(3, report.CupStandingsAfter.Count);
                topIds = new string[count];
                for (int i = 0; i < count; i++)
                    topIds[i] = report.CupStandingsAfter[i].RacerId;
            }
            else
            {
                int count = Mathf.Min(3, report.Order.Count);
                topIds = new string[count];
                for (int i = 0; i < count; i++)
                    topIds[i] = report.Order[i].RiderId;
            }

            VehicleType vehicle = Levels.All[CurrentLevel].Vehicle;
            _podium.Show(topIds, vehicle, _playerCarIndex, _activePlayerRiderId, _currentDef);

            Camera cam = _camera != null ? _camera.GetComponent<Camera>() : null;
            if (cam == null) cam = Camera.main;
            _podium.ApplyToCamera(cam, _camera);
        }

        // ==============================================================================
        //  THE PLAYER IS AWAY: a call, the notification shade, another app
        // ==============================================================================
        void OnApplicationPause(bool away)
        {
            if (away && Application.isMobilePlatform) PauseWhileAway();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && Application.isMobilePlatform) PauseWhileAway();
        }

        /// <summary>
        /// The race waits behind the pause card until the player is back. The gas stays on by
        /// itself, so the car would otherwise drive on with nobody at the stick.
        /// </summary>
        internal void PauseWhileAway()
        {
            if (Screen != GameScreen.Racing || _ui == null) return;
            if (_replay != null && _replay.IsPlaying) return;
            _ui.SetPaused(true);
        }

        // ==============================================================================
        float _fullscreenTimer;

#if UNITY_ANDROID && !UNITY_EDITOR
        // On phones, leave the GPU idle between frames at the starting grid and
        // behind idle menus. Keep the simulation and touch sampling at full rate.
        bool _alternateFrames;
        float _activeMenuUntil;
        void UpdateMenuRendering()
        {
            bool waiting = Screen == GameScreen.MainMenu || Screen == GameScreen.Results ||
                (Screen == GameScreen.Racing && Arena == null && _race != null && _race.State == RaceState.Countdown);
#if ENABLE_INPUT_SYSTEM
            if (waiting && Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                _activeMenuUntil = Time.unscaledTime + .7f;
#endif
            bool idle = waiting && Time.unscaledTime >= _activeMenuUntil && Application.targetFrameRate == 60;
            if (_alternateFrames == idle) return;
            // Respect a renderer owned by a capture or test session.
            if (UnityEngine.Rendering.OnDemandRendering.renderFrameInterval == (_alternateFrames ? 2 : 1))
            {
                UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = idle ? 2 : 1;
                _alternateFrames = idle;
            }
            else _alternateFrames = false;
        }
#endif

        void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UpdateMenuRendering();
#endif
            HandleHotkeys();
            if (LocalDuel && Screen == GameScreen.Racing) LinkTick();

            if (Screen == GameScreen.Racing && _race != null && _race.State == RaceState.Racing)
            {
                if (Mode == RaceMode.Event) TickEvent();
                if (Mode == RaceMode.Relay) UpdateRelay();
                Weather.TickWorld(Track.World,Time.deltaTime);
            }
            else if (Screen == GameScreen.Racing && _battle != null && _battle.Fighting)
            {
                float battleProgress = Mathf.Clamp01(1f - _battle.TimeLeft / 150f);
                Weather.Tick(battleProgress, Time.deltaTime);
            }

            if (Screen == GameScreen.Racing && RealLook.Active && _camera != null)
                RealLook.UpdatePuddles(_camera.transform.position);

            if (_ghost != null && _ghost.IsActive)
                _ghost.Tick(Time.deltaTime);

            // Battle HUD: health, fighters alive and the clock.
            if (Screen == GameScreen.Racing && _battle != null && _battle.Fighting && PlayerCar != null)
            {
                var health = PlayerCar.GetComponent<VehicleHealth>();
                int alive = 0;
                foreach (var f in _battle.Fighters)
                {
                    var h = f.GetComponent<VehicleHealth>();
                    if (h != null && !h.Dead) alive++;
                }
                _ui.SetBattleHud(health != null ? health.HP : 0f, alive, _battle.TimeLeft);
            }

            // The system bars like to come back while loading and after app switches; keep
            // hiding them so the HUD's right edge stays uncovered.
            if (Application.isMobilePlatform)
            {
                _fullscreenTimer -= Time.unscaledDeltaTime;
                if (_fullscreenTimer <= 0f)
                {
                    _fullscreenTimer = 1f;
                    if (!UnityEngine.Screen.fullScreen) UnityEngine.Screen.fullScreen = true;
                    SystemBars.KeepHidden();
                }
            }
        }

        void HandleHotkeys()
        {
            bool restartPressed = false;
            bool backPressed = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                restartPressed = kb.rKey.wasPressedThisFrame;
                backPressed = kb.escapeKey.wasPressedThisFrame;
            }
#else
            restartPressed = UnityEngine.Input.GetKeyDown(KeyCode.R);
            backPressed = UnityEngine.Input.GetKeyDown(KeyCode.Escape);
#endif

            if (restartPressed && !ControlsPage.IsOpen && Screen != GameScreen.MainMenu && CanRestartCurrentRace)
            {
                RestartRace();
                return;
            }

            if (backPressed)
            {
                if (ControlsPage.IsOpen)
                {
                    ControlsPage.CloseTop();
                    return;
                }
                if (Screen == GameScreen.MainMenu)
                {
                    if (_ui != null) _ui.HandleBack();
                }
                else if (Screen == GameScreen.Racing)
                {
                    if (_ui != null && (_replay == null || !_replay.IsPlaying))
                        _ui.TogglePause();
                }
                else
                {
                    GoToMenu();
                }
            }
        }
    }
}
