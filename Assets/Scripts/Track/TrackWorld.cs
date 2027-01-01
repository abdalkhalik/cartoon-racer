using UnityEngine;

namespace CartoonRacer
{
    // One world per built course, shared by all racers. No dependence on the
    // camera target, the driver's position, or who is still spectating.
    internal sealed class TrackWorld
    {
        readonly BuiltTrack _track;
        readonly CourseEvents _events;
        readonly float _wind, _waves;
        readonly string _name;
        internal readonly BreakawayBridge Bridge;
        internal int Stage { get; private set; }
        internal int Stages { get; private set; }
        internal int Seen { get; private set; }
        internal float Progress { get; private set; }
        internal float Light { get; private set; }
        internal float PeakLightChange { get; private set; }
        internal float PeakWaves { get; private set; }
        internal string Notice { get; private set; }
        internal float NoticeUntil { get; private set; }
        internal int NoticeId { get; private set; }
        internal float ChangedAt { get; private set; }
        internal bool TideOpen => _events != null && _events.LowTide;
        internal float PeakWeather { get; private set; }
        readonly bool _nightCourse;
        float _targetLight, _targetWaves;
        bool _warnedApproach;
        float stormAge;

        internal TrackWorld(BuiltTrack track)
        {
            _track = track;
            _name = track.Definition.Name;
            _events = track.Root.GetComponent<CourseEvents>();
            _nightCourse = track.Definition.NightFactory || _name == "Neon Downtown" ||
                _name == "Neon Moto GP" || _name == "Deep Delve";
            if (track.Definition.Crossing != null)
                Bridge = new BreakawayBridge(track,track.Definition.Crossing.UpperIndex);
            if (track.Definition.Vehicle.IsWater())
            {
                _wind = WaterSurface.WindDegrees;
                _waves = WaterSurface.Amplitude;
            }
        }

        internal float Guide(int waypoint,float target,float safeHalf,CarController car)
        {
            if (Bridge != null) return Bridge.Avoid(waypoint,target,safeHalf);
            if (_events) return _events.TideLine(waypoint,target,safeHalf,car);
            return target;
        }

        internal void Begin(RaceManager race)
        {
            Stage = Seen = 1;
            Stages = race.Mode == RaceMode.Relay || race.Mode == RaceMode.Knockout ? 3 : race.TotalLaps;
            Progress = ChangedAt = NoticeUntil = Light = PeakLightChange = _targetLight = 0;
            _warnedApproach = false;
            stormAge=0;
            PeakWeather = 0;
            Notice = null;
            NoticeId = 0;
            PeakWaves = _targetWaves = _waves;
            if (_waves > 0) WaterSurface.Configure(_waves,_wind);
            _events?.ResetWorld();
            Bridge?.Reset();
        }

        void Say(string message,float now)
        {
            Notice = message;
            NoticeUntil = now + 4.2f;
            NoticeId++;
        }

        void Change(int stage, RaceManager race)
        {
            Stage = stage;
            Seen |= 1 << (stage-1);
            ChangedAt = race.RaceTime;
            bool final = Stage == Stages;
            // A warm low sun gives way to moonlight. On lit indoor tracks the
            // middle stage is a brownout and the last stage restores power.
            _targetLight = _nightCourse ? (stage == 2 ? .82f : 0) :
                final ? (_name == "Sky Meadow" || _name == "Sky Factory" ? .55f : 1f) : .46f;
            _targetWaves = _waves * (stage == 2 ? 1.22f : .72f);
            string label = _nightCourse ? stage == 2 ? "Power dip" : "Lights restored" :
                _targetLight > .8f ? "Nightfall" : "Sunset";
            if (stage == 2)
            {
                switch (_name)
                {
                    case "Candy Bay": label = "Low tide  /  Keep right"; break;
                    case "Palm Cove": label = "Low tide  /  Beach open"; break;
                    case "Ember Ridge": label = "Lava rising  /  Stay central"; break;
                    case "Croc Creek": label = "Flash flood  /  Keep right"; break;
                    case "Frost Peak": label = "Avalanche  /  Keep right"; break;
                    case "Sun Dunes": label = "Sandstorm ahead"; break;
                    case "Neon Downtown": label = "Street lights out"; break;
                    default:
                        if (Bridge != null) label = "Weak bridge  /  Keep right";
                        else if (_waves > 0) label = "Waves building";
                        break;
                }
            }
            else if (_waves > 0) label = "Calmer water";
            Say(label,race.RaceTime);
        }

        internal void Step(RaceManager race, float dt)
        {
            PeakWeather = Mathf.Max(PeakWeather,Weather.Intensity);
            int leader = 0;
            foreach (var r in race.Racers)
                if (r != null) leader = Mathf.Max(leader,r.CheckpointsPassed);
            int gates = _track.Checkpoints.Count;
            int stage;
            if (race.Mode == RaceMode.Knockout)
            {
                // Knockout has no lap limit. It must still evolve on long tracks.
                stage = Mathf.Min(3,1 + race.FinishOrder.Count);
                Progress = Mathf.Clamp01(race.RaceTime /
                    (RaceManager.CutInterval * Mathf.Max(1,race.Racers.Count-1)));
            }
            else
            {
                stage = 1 + leader / (race.Mode == RaceMode.Relay ? RelayCourse.Gate : gates);
                Progress = Mathf.Clamp01((float)leader / (gates * race.TotalLaps));
            }
            stage = Mathf.Min(stage,Stages);
            if (stage > Stage) Change(stage,race);
            stormAge=Mathf.Max(0,race.RaceTime-ChangedAt);
            Light = Mathf.MoveTowards(Light,_targetLight,dt * .16f);
            PeakLightChange = Mathf.Max(PeakLightChange,Light);
            if (_waves > 0 && !Mathf.Approximately(WaterSurface.Amplitude,_targetWaves))
            {
                float a = Mathf.MoveTowards(WaterSurface.Amplitude,_targetWaves,dt*.09f);
                WaterSurface.Configure(a,_wind);
                PeakWaves = Mathf.Max(PeakWaves,a);
            }
            if (Bridge == null || Stage < 2) return;
            bool fell = Bridge.Step(race,dt);
            var player = race.PlayerProgress;
            if (player && !player.Finished && Bridge.Broken)
            {
                int ahead = Bridge.Distance(player.RoadIndex);
                if (ahead >= 0 && ahead <= 36 && !_warnedApproach)
                {
                    _warnedApproach = true;
                    Say("Bridge down  /  Keep right",race.RaceTime);
                }
                else if (ahead < -10) _warnedApproach = false;
            }
            else if (fell) Say("Bridge down  /  Keep right",race.RaceTime);
        }

        // Keep the authored weather types, dry introductory courses and
        // overrides. Anchor the crest of each storm to the second stage.
        internal void ShapeWeather(WeatherKind planned, ref WeatherKind kind, ref float intensity)
        {
            if (Stages < 2) return;
            if (Stage>=2 && (_name=="Sun Dunes" || _name=="Frost Peak" || _name=="Croc Creek"))
            {
                kind=_name=="Sun Dunes"?WeatherKind.Dust:_name=="Frost Peak"?WeatherKind.Snow:WeatherKind.Storm;
                float swells=CourseEvents.FrontStrength(stormAge);
                intensity=Mathf.Lerp(.29f,.96f,swells);
                return;
            }
            if (planned == WeatherKind.Clear) return;
            if (Stage == 1)
                intensity = Mathf.Min(intensity,.46f);
            else if (Stage == 2)
            {
                kind = planned;
                intensity = Mathf.Max(intensity, Progress >= .92f ? .48f : .77f);
            }
            else intensity = Mathf.Min(intensity,.24f);
        }
    }
}
