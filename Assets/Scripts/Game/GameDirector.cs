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
    public class GameDirector : MonoBehaviour
    {
        [Header("Race setup")]
        public int Laps = 3;
        public int AICount = 4;

        public static GameDirector Instance { get; private set; }

        public GameScreen Screen { get; private set; }
        public BuiltTrack Track { get; private set; }
        public BattleArena Arena { get; private set; }
        public CarController PlayerCar { get; private set; }

        RaceManager _race;
        BattleManager _battle;
        bool _battleHooked;
        PowerUpManager _powerUps;
        ObstacleManager _obstacles;
        UIManager _ui;
        CameraFollow _camera;
        Light _sun;
        TrackDefinition _currentDef;
        Bounds _worldBounds;
        Transform _carRoot;
        Transform _trackRoot;

        int _playerCarIndex;
        readonly List<GameObject> _cars = new List<GameObject>();

        static readonly string[] RivalNames = { "Zippy", "Bruiser", "Cactus Kate", "Wobbles", "Sparkplug" };
        static readonly AIPersonality[] RivalPersonalities =
        {
            AIPersonality.Speedy, AIPersonality.Aggressive, AIPersonality.Defensive,
            AIPersonality.Beginner, AIPersonality.Speedy
        };

        public int CurrentLevel { get; private set; }

        void Awake()
        {
            Instance = this;

            // Resume the campaign at the highest level the player has unlocked.
            CurrentLevel = Levels.HighestUnlocked;
            Laps = Levels.All[CurrentLevel].Laps;

            Application.targetFrameRate = 60;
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
            _powerUps = gameObject.AddComponent<PowerUpManager>();
            _obstacles = gameObject.AddComponent<ObstacleManager>();

            _ui = gameObject.AddComponent<UIManager>();
            _ui.BuildUI();
            _ui.OnStartRace = StartRace;
            _ui.OnRestart = StartRace;
            _ui.OnBackToMenu = GoToMenu;
            _ui.OnCarPicked = index => _playerCarIndex = index;
            _ui.OnLevelPicked = SelectLevel;
            _ui.OnNextLevel = () => { SelectLevel(CurrentLevel + 1); StartRace(); };
            _ui.OnLookTierChanged = ApplyLook;

            _carRoot = Build.Empty("Cars", transform).transform;
            _trackRoot = Build.Empty("TrackRoot", transform).transform;

            SetupCamera();
            SetupLighting();
        }

        void Start()
        {
            RebuildTrack();
            GoToMenu();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                WorldLook.Cleanup();
                Instance = null;
            }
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
            cam.farClipPlane = 600f;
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
            ClearCars();
            if (Track != null && Track.Root != null) Build.SafeDestroy(Track.Root.gameObject);
            if (Arena != null && Arena.Root != null) Build.SafeDestroy(Arena.Root.gameObject);
            Track = null;
            Arena = null;
            _powerUps.Clear();
            _obstacles.Clear();

            var level = Levels.All[CurrentLevel];
            var def = level.MakeDef();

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
                def.Laps = Laps;
                Track = TrackBuilder.Generate(def, _trackRoot);
                if (_camera != null) _camera.StartOrbit(Track.Waypoints.Point(0) + Vector3.up * 2f, 34f, 16f);
                _worldBounds = WorldLook.ComputeWorldBounds(Track.Root, Track.Waypoints);
            }

            _currentDef = def;
            ApplyLook();
        }

        public void ApplyLook()
        {
            if (_currentDef == null) return;
            var cam = _camera != null ? _camera.GetComponent<Camera>() : null;
            if (cam == null) cam = Camera.main;
            WorldLook.Apply(_currentDef, cam, _sun, _worldBounds);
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
            Screen = GameScreen.MainMenu;
            ClearCars();
            _powerUps.Clear();
            _obstacles.Clear();
            Time.timeScale = 1f;

            if (_camera != null && Track != null)
                _camera.StartOrbit(Track.Waypoints.Point(0) + Vector3.up * 2f, 34f, 16f);
            else if (_camera != null && Arena != null)
                _camera.StartOrbit(Arena.Center + Vector3.up * 2f, Arena.Radius * 0.85f, 18f);

            _ui.ShowMenu();
        }

        public void StartRace()
        {
            if (Levels.All[CurrentLevel].Battle)
            {
                StartBattle();
                return;
            }

            if (Track == null) RebuildTrack();

            ClearCars();
            _powerUps.BuildFor(Track);
            _obstacles.BuildFor(Track);

            _race.Setup(Track, Laps);
            HookRaceEvents();

            // Player always starts from the back of the grid — more overtaking, more fun.
            int gridCount = Track.StartGrid.Count;
            int playerSlot = Mathf.Clamp(AICount, 0, gridCount - 1);

            var usedColors = new List<int> { _playerCarIndex };
            int rivalIndex = 0;

            for (int slot = 0; slot < gridCount && slot <= AICount; slot++)
            {
                Pose pose = Track.StartGrid[slot];
                bool isPlayer = slot == playerSlot;

                VehicleType vehicle = Track.Definition.Vehicle;
                GameObject carGo;
                if (isPlayer)
                {
                    carGo = CarFactory.Spawn(_playerCarIndex, Palette.CarName(_playerCarIndex), true,
                        AIPersonality.Speedy, pose, _carRoot, vehicle);
                    PlayerCar = carGo.GetComponent<CarController>();
                }
                else
                {
                    int colorIndex = NextFreeColor(usedColors);
                    usedColors.Add(colorIndex);
                    string name = RivalNames[rivalIndex % RivalNames.Length];
                    var personality = RivalPersonalities[rivalIndex % RivalPersonalities.Length];
                    rivalIndex++;
                    carGo = CarFactory.Spawn(colorIndex, name, false, personality, pose, _carRoot, vehicle);
                }

                _cars.Add(carGo);
                var progress = carGo.GetComponent<RacerProgress>();
                progress.GridSlot = slot;
                _race.Register(progress);
            }

            // Bind the AI now that the player exists, scaled to the level's difficulty.
            float skill = Levels.All[CurrentLevel].AISkill;
            for (int i = 0; i < _cars.Count; i++)
            {
                var body = _cars[i].GetComponent<CarController>();
                if (body != null)
                {
                    body.TrackRef = Track.Waypoints;
                    // Every racer drives the level's surface: ice slides, sand ploughs, rock rumbles.
                    body.Surface = SurfaceProfile.For(Track.Definition.Surface);
                }

                var ai = _cars[i].GetComponent<AICarController>();
                if (ai == null) continue;
                ai.Bind(Track.Waypoints, PlayerCar != null ? PlayerCar.transform : null);
                ai.SpeedScale *= 0.88f + 0.20f * skill;
                ai.MistakeChance = Mathf.Max(0.02f, ai.MistakeChance * (1.35f - skill));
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
                _ui.SetPlayer(PlayerCar, PlayerCar.GetComponent<PowerUpUser>(), PlayerCar.GetComponent<RacerProgress>());
                if (_camera != null) _camera.SetTarget(PlayerCar.transform);
            }

            _ui.SetTrack(Track);
            _ui.ShowHud();
            _ui.SetFlightMode(Track.Definition.Vehicle == VehicleType.Plane);
            _ui.SetTankMode(Track.Definition.Vehicle == VehicleType.Tank);
            _ui.SetHint(HintFor(Track.Definition.Vehicle));
            Screen = GameScreen.Racing;
            _race.BeginCountdown();
        }

        /// <summary>The one-line coaching note under the HUD, per vehicle.</summary>
        static string HintFor(VehicleType vehicle)
        {
            switch (vehicle)
            {
                case VehicleType.Plane:
                    return "UP / DOWN to climb and dive - fly through the rings!";
                case VehicleType.Tank:
                    return TouchControls.ShouldShow
                        ? "Tap FIRE to shoot - the inner dial ring is your reload"
                        : "SPACE fires the main gun - the inner dial ring is your reload";
                default:
                    return "Drive through the glowing boxes to grab a power-up";
            }
        }

        void StartBattle()
        {
            if (Arena == null) RebuildTrack();

            ClearCars();
            _powerUps.Clear();
            _obstacles.Clear();

            var level = Levels.All[CurrentLevel];
            var fighters = new List<RacerProgress>();
            var usedColors = new List<int> { _playerCarIndex };
            int rivalIndex = 0;

            for (int slot = 0; slot < Arena.Spawns.Count; slot++)
            {
                Pose pose = Arena.Spawns[slot];
                bool isPlayer = slot == 0;

                GameObject carGo;
                if (isPlayer)
                {
                    carGo = CarFactory.Spawn(_playerCarIndex, Palette.CarName(_playerCarIndex), true,
                        AIPersonality.Speedy, pose, _carRoot, level.Vehicle);
                    PlayerCar = carGo.GetComponent<CarController>();
                }
                else
                {
                    int colorIndex = NextFreeColor(usedColors);
                    usedColors.Add(colorIndex);
                    string name = RivalNames[rivalIndex % RivalNames.Length];
                    var personality = RivalPersonalities[rivalIndex % RivalPersonalities.Length];
                    rivalIndex++;
                    carGo = CarFactory.Spawn(colorIndex, name, false, personality, pose, _carRoot, level.Vehicle);
                }

                _cars.Add(carGo);
                var progress = carGo.GetComponent<RacerProgress>();
                progress.GridSlot = slot;
                fighters.Add(progress);
            }

            float skill = level.AISkill;
            for (int i = 0; i < _cars.Count; i++)
            {
                var body = _cars[i].GetComponent<CarController>();
                if (body != null)
                {
                    if (level.Vehicle == VehicleType.Plane) body.FlightMaxClimb = 20f;
                    body.Surface = SurfaceProfile.For(level.MakeDef().Surface);
                }

                var ai = _cars[i].GetComponent<AICarController>();
                if (ai == null) continue;
                ai.BattleMode = true;
                ai.SpeedScale *= 0.88f + 0.20f * skill;
                ai.MistakeChance = Mathf.Max(0.02f, ai.MistakeChance * (1.35f - skill));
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
                _ui.SetPlayer(PlayerCar, PlayerCar.GetComponent<PowerUpUser>(), PlayerCar.GetComponent<RacerProgress>());
                if (_camera != null) _camera.SetTarget(PlayerCar.transform);
            }

            _ui.SetTrack(null);
            _ui.ShowHud();
            _ui.SetFlightMode(level.Vehicle == VehicleType.Plane);
            _ui.SetTankMode(level.Vehicle == VehicleType.Tank);
            _ui.SetHint("Grab a weapon box and fight - last one standing wins!");
            Screen = GameScreen.Racing;

            HookBattleEvents();
            _battle.Begin();
        }

        void HookBattleEvents()
        {
            if (_battleHooked) return;
            _battleHooked = true;

            _battle.OnCountdownTick += value => _ui.PlayCountdown(value);
            _battle.OnBattleEnded += () =>
            {
                Screen = GameScreen.Results;
                var order = _battle.FinalOrder;
                RacerProgress player = null;
                foreach (var p in order) if (p.IsPlayer) player = p;

                bool unlockedNew = false;
                if (player != null && player.Position <= 2)
                    unlockedNew = Levels.UnlockNext(CurrentLevel);
                bool showNext = CurrentLevel + 1 < Levels.All.Length && Levels.IsUnlocked(CurrentLevel + 1);

                int earned = 0;
                if (player != null)
                {
                    earned = Wallet.RaceReward(player.Position, 0, unlockedNew);
                    Wallet.Add(earned);
                }

                _ui.ShowResults(order, player, unlockedNew, showNext, earned);
                if (_camera != null && Arena != null)
                    _camera.StartOrbit(Arena.Center + Vector3.up * 2f, 22f, 12f);
            };
        }

        int NextFreeColor(List<int> used)
        {
            for (int i = 0; i < Palette.CarBody.Length; i++)
                if (!used.Contains(i)) return i;
            return Random.Range(0, Palette.CarBody.Length);
        }

        void ClearCars()
        {
            for (int i = 0; i < _cars.Count; i++)
                if (_cars[i] != null) Build.SafeDestroy(_cars[i]);
            _cars.Clear();
            PlayerCar = null;
        }

        // ==============================================================================
        bool _hooked;

        void HookRaceEvents()
        {
            if (_hooked) return;
            _hooked = true;

            _race.OnCountdownTick += value => _ui.PlayCountdown(value);
            _race.OnOutOfBounds += racer =>
            {
                if (racer.IsPlayer) _ui.Toast("RETURN TO THE TRACK!", new Color(1f, 0.45f, 0.35f), 2f);
            };
            _race.OnRaceStarted += () => _ui.SetHint("");
            _race.OnLapCompleted += racer =>
            {
                if (!racer.IsPlayer) return;
                if (racer.Lap >= _race.TotalLaps && _race.TotalLaps > 1)
                    _ui.ShowFinalLapBanner();
                else
                    _ui.Toast("LAP " + racer.Lap + " OF " + _race.TotalLaps, new Color(1f, 0.85f, 0.3f));
                AudioManager.Play(SfxId.Lap);
            };
            _race.OnRacerFinished += racer =>
            {
                if (!racer.IsPlayer) return;
                _ui.ShowFinishBanner(racer.Position);
                AudioManager.Play(SfxId.Finish);
                if (Track != null)
                    FX.Confetti(Track.Waypoints.Point(0) + Vector3.up * 2f,
                                new Color(1f, 0.8f, 0.2f), new Color(0.4f, 0.8f, 1f));
            };
            _race.OnRaceEnded += () =>
            {
                Screen = GameScreen.Results;

                // Finishing on the podium's top two steps opens the next level.
                bool unlockedNew = false;
                var player = _race.PlayerProgress;
                if (player != null && player.Position <= 2)
                    unlockedNew = Levels.UnlockNext(CurrentLevel);
                bool showNext = CurrentLevel + 1 < Levels.All.Length && Levels.IsUnlocked(CurrentLevel + 1);

                // Pay out points: podium bonus + collected coins + first-time unlock bonus.
                int earned = 0;
                if (player != null)
                {
                    var powerUser = player.GetComponent<PowerUpUser>();
                    earned = Wallet.RaceReward(player.Position, powerUser != null ? powerUser.Coins : 0, unlockedNew);
                    Wallet.Add(earned);
                }

                _ui.ShowResults(_race.FinishOrder, player, unlockedNew, showNext, earned);
                if (_camera != null && PlayerCar != null)
                    _camera.StartOrbit(PlayerCar.transform.position, 14f);
            };
        }

        // ==============================================================================
        float _fullscreenTimer;

        void Update()
        {
            HandleHotkeys();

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

            // MIUI likes to bring the system bars back after app switches; keep re-asserting
            // immersive fullscreen so the HUD's right edge stays uncovered.
            if (Application.isMobilePlatform)
            {
                _fullscreenTimer -= Time.unscaledDeltaTime;
                if (_fullscreenTimer <= 0f)
                {
                    _fullscreenTimer = 4f;
                    if (!UnityEngine.Screen.fullScreen) UnityEngine.Screen.fullScreen = true;
                }
            }
        }

        void HandleHotkeys()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.rKey.wasPressedThisFrame && Screen != GameScreen.MainMenu) StartRace();
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (Screen == GameScreen.MainMenu) return;
                GoToMenu();
            }
#else
            if (UnityEngine.Input.GetKeyDown(KeyCode.R) && Screen != GameScreen.MainMenu) StartRace();
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape) && Screen != GameScreen.MainMenu) GoToMenu();
#endif
        }
    }
}
