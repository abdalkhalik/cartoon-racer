using UnityEngine;

namespace CartoonRacer
{
    public partial class GameDirector
    {
        public int RelayIndex { get; private set; }
        public bool IsSpecialRace => Mode == RaceMode.Event || Mode == RaceMode.Relay || Mode == RaceMode.Knockout || Mode == RaceMode.Boss;
        int _returnLevel;

        MachineId? _racePick;
        public void StartBoss(int level, MachineId? pick = null) => StartSpecial(level, RaceMode.Boss, pick);
        public void StartKnockout(int level, MachineId? pick = null) => StartSpecial(level, RaceMode.Knockout, pick);

        void StartSpecial(int level, RaceMode mode, MachineId? pick)
        {
            if (level < 0 || level >= Levels.All.Length || Levels.All[level].Battle) return;
            _returnLevel = CurrentLevel;
            _racePick = pick;
            Mode = mode;
            _cupRaceRecorded = false;
            LoadLevelForMode(level);
            LaunchCurrentLevel();
        }

        public void StartRelay(int route)
        {
            if (route < 0 || route >= RelayCourse.Names.Length) return;
            _returnLevel = CurrentLevel;
            Mode = RaceMode.Relay;
            RelayIndex = route;
            _cupRaceRecorded = false;
            RebuildTrack();
            LaunchCurrentLevel();
        }

        void LeaveSpecialRace()
        {
            if (!IsSpecialRace) return;
            Rules?.Link?.Dispose();
            bool restore = Mode == RaceMode.Event || Mode == RaceMode.Relay || CurrentLevel != _returnLevel;
            Mode = RaceMode.Single;
            CurrentLevel = _returnLevel;
            Laps = Levels.All[CurrentLevel].Laps;
            if (!restore) return;
            // The menu has its own garage. Don't generate the whole campaign world
            // here, but don't let a retry of the selected stage reuse the relay either.
            if (Track != null) Build.SafeDestroy(Track.Root.gameObject);
            Track = null;
            _currentDef = null;
            Resources.UnloadUnusedAssets();
        }

        void ShowElimination(RacerProgress racer)
        {
            _ui.Toast(racer.IsPlayer ? "You're out!  Watching the leaders" :
                racer.RacerName + " eliminated", ControlArt.Red, 2.4f);
            AudioManager.Play(SfxId.Bump);
            if (!_race.PlayerProgress.Finished || _camera == null) return;
            foreach (var r in _race.Racers)
                if (!r.Finished && r.Position == 1) _camera.SetTarget(r.transform);
        }

        void FinishSpecialRace()
        {
            var player = _race.PlayerProgress;
            bool completed = Mode == RaceMode.Knockout ? player.Position == 1 : _playerCrossedFinish;
            var report = BuildAndRecordReport(_race.FinishOrder,player,false,completed,player.FinishTime,
                player.GetComponent<PowerUpUser>().Coins,false,false,out _);
            if (Mode == RaceMode.Event) SettleEvent(report);
            if (_camera != null && _race.FinishOrder.Count > 0)
                _camera.StartOrbit(_race.FinishOrder[0].transform.position,14f);
            PublishReport(report);
            if (OnReport == null) _ui.ShowResults(report);
        }

        void UpdateRelay()
        {
            for (int i = 0; i < _race.Racers.Count; i++)
            {
                var r = _race.Racers[i];
                if (!r.Finished && r.RelayLeg < 2 && r.CheckpointsPassed >= (r.RelayLeg+1)*RelayCourse.Gate)
                    RelaySwitch(r);
            }
        }

        internal event System.Action<RacerProgress,RacerProgress> OnRelaySwitch;

        void RelaySwitch(RacerProgress old)
        {
            bool pilot = old.IsPlayer;
            bool automated = IsAutomatedRun();
            bool flight = old.RelayLeg == 1;
            VehicleType vehicle = flight ? VehicleType.Plane : Track.Definition.Vehicle;
            var road = Track.Waypoints;
            var pos = old.transform.position;
            int index = road.NearestIndex(pos,old.RoadIndex,12);
            var forward = road.Forward(index);
            float side = Vector3.Dot(pos - road.Point(index),road.Right(index));
            float offset = Vector3.Dot(pos - road.Point(index),forward);
            float limit = road.Width*.5f - 3f;
            Vector3 origin = road.PointOffset(index,Mathf.Clamp(side,-limit,limit)) + forward*offset;
            var pose = new Pose(origin + Vector3.up*(flight ? 3.9f : .95f), Quaternion.LookRotation(forward));
            float speed = Vector3.Dot(old.Car.Body.linearVelocity,forward);
            float skill = RelayCourse.Skill(RelayIndex);
            int step = Mathf.RoundToInt(skill * Upgrades.MaxStep);
            var profile = RivalProfiles.For(old.RiderId);
            var machine = pilot ? Machines.ForPlayer(vehicle,old.CarIndex) :
                Machines.ForRival(vehicle,old.CarIndex,old.GridSlot,_race.Racers.Count-1,RelayIndex);
            int Upgrade(UpgradeKind kind) => automated ? 0 : pilot ? Upgrades.Level(machine,kind) : step;
            old.gameObject.SetActive(false);
            var go = CarFactory.Spawn(old.CarIndex,old.RacerName,pilot,
                pilot ? AIPersonality.Speedy : PersonalityFromProfile(profile),pose,_carRoot,vehicle,old.RiderId,
                engineUpgrade:Upgrade(UpgradeKind.Engine),tyresUpgrade:Upgrade(UpgradeKind.Tyres),
                springsUpgrade:Upgrade(UpgradeKind.Springs),bodyUpgrade:Upgrade(UpgradeKind.Body),machine:machine);
            var next = go.GetComponent<RacerProgress>();
            var car = next.Car;
            car.TrackRef = road;
            car.Surface = SurfaceProfile.For(flight ? SurfaceType.Cloud : SurfaceType.Water);
            var effects = automated ? UpgradeEffects.Neutral : pilot ? Upgrades.Effects(machine) : Upgrades.RivalEffects(skill);
            car.UpgradeEffects = Machines.WithTraits(effects,machine,car.Surface.Type,Track.Definition.Name);
            car.Body.linearVelocity = forward * Mathf.Max(flight ? 23f : 12f,speed);
            car.ControlsEnabled = true;
            car.SetSafePoint(pose.position,pose.rotation);
            if (!flight)
            {
                // The checkpoint trigger reaches a few metres onto the launch pier.
                // A newly spawned hull should already be supported by the water.
                var deck = Track.Root.Find("Relay/Road").GetComponent<Collider>();
                foreach (var hull in go.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(hull,deck);
            }
            var power = go.GetComponent<PowerUpUser>();
            power.InheritRelay(old.GetComponent<PowerUpUser>());
            _cars[_cars.IndexOf(old.gameObject)] = go;
            _race.ChangeVehicle(old,next);
            if (pilot)
            {
                PlayerCar = car;
                var previous = PlayerStunt;
                PlayerStunt = go.GetComponent<StuntTracker>() ?? go.AddComponent<StuntTracker>();
                PlayerStunt.InheritRelay(previous);
                HookPlayerTrackers(car,power);
                _ui.SetPlayer(car,power,next);
                _ui.SetVehicle(vehicle);
                _ui.SetLiveLevelGoals(-1,false);
                _ui.SetHint("");
                _camera.SetTarget(car.transform);
                AudioManager.Play(SfxId.Boost);
                _ui.Toast(flight ? "Take off!" : "Into the water!",flight ? UiKit.Yellow : UiKit.Sky,1.6f);
                foreach (var obj in _cars)
                    if (obj.TryGetComponent<AICarController>(out var other)) other.Retarget(car.transform);
            }
            if (go.TryGetComponent<AICarController>(out var ai))
            {
                if (!pilot) ai.ApplyRivalProfile(profile);
                ai.Bind(road,PlayerCar.transform);
                ai.SpeedScale *= .88f+.2f*skill;
                ai.MistakeChance = Mathf.Max(.02f, ai.MistakeChance * (1.35f - skill));
            }
            OnRelaySwitch?.Invoke(old,next);
            Build.SafeDestroy(old.gameObject);
        }
    }
}
