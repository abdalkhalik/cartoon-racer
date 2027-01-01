using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Runs the race: the 3-2-1-GO countdown, lap and checkpoint validation, live positions and
    /// the finishing order that feeds the results screen.
    /// </summary>
    public partial class RaceManager : MonoBehaviour
    {
        public static RaceManager Instance { get; private set; }

        public RaceState State { get; private set; }
        public int TotalLaps = 3;

        [Tooltip("How long the remaining racers get after the winner crosses the line.")]
        public float FinishWindowSeconds = 45f;
        public float RaceTime { get; private set; }
        public BuiltTrack Track { get; private set; }
        public RacerProgress PlayerProgress { get; private set; }

        public readonly List<RacerProgress> Racers = new List<RacerProgress>();
        public readonly List<RacerProgress> FinishOrder = new List<RacerProgress>();

        public event Action<RacerProgress> OnOutOfBounds;   // fired once when a racer strays too far
        public event Action<int> OnCountdownTick;      // 3, 2, 1, then 0 for "GO!"
        public event Action OnRaceStarted;
        public event Action<RacerProgress> OnLapCompleted;
        public event Action<RacerProgress> OnRacerFinished;
        public event Action OnRaceEnded;

        readonly List<RacerProgress> _rankBuffer = new List<RacerProgress>(5);
        int _checkpointCount = 1;
        float _positionTimer;
        float _stallTimer;
        bool _finishWindowOpen;
        bool _finishDeferred;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        internal PursuitRun Chase { get; private set; }
        internal void BeginChase(int level) => Chase=new PursuitRun(this,level);

        internal BossDuel Duel { get; private set; }

        public void Setup(BuiltTrack track, int laps, RaceMode mode = RaceMode.Single)
        {
            Chase=null;
            Track = track;
            Mode = mode;
            PlayerProgress = null;
            _nextCut = CutInterval;
            _positionTimer = _stallTimer = 0;
            TotalLaps = Mathf.Max(1, laps);
            _checkpointCount = Mathf.Max(1, track.Checkpoints.Count);
            if (track.World == null) track.World = new TrackWorld(track);
            track.World.Begin(this);
            Duel = mode == RaceMode.Boss ? new BossDuel(BossBattles.For(track.Definition.Theme),_checkpointCount) : null;
            Racers.Clear();
            _survivors.Clear();
            FinishOrder.Clear();
            RaceTime = 0f;
            State = RaceState.Idle;
            _finishWindowOpen = false;
            _finishDeferred = false;
        }

        /// <summary>Holds the transition to Finished/OnRaceEnded while a finish replay plays.</summary>
        public void DeferFinish()
        {
            _finishDeferred = true;
        }

        /// <summary>Completes a deferred race finish once the finish replay completes or skips.</summary>
        public void CompleteDeferredFinish()
        {
            _finishDeferred = false;
            if (State == RaceState.Finished || State == RaceState.Idle) return;
            StopAllCoroutines();
            FinalizeRace();
        }

        /// <summary>Aborts any running countdown or finish window when leaving a race early.</summary>
        public void Cancel()
        {
            _finishDeferred = false;
            _finishWindowOpen = false;
            State = RaceState.Idle;
            StopAllCoroutines();
        }

        public void Register(RacerProgress racer)
        {
            if (racer == null || Racers.Contains(racer)) return;
            racer.ResetProgress();
            racer.StallAnchor = racer.transform.position;
            Racers.Add(racer);
            if (Mode == RaceMode.Knockout) _survivors.Add(racer);
            if (racer.IsPlayer) PlayerProgress = racer;
            else if (Duel != null) Duel.Rival = racer;
        }

        public void BeginCountdown(float secondsPerBeat = 1f)
        {
            StopAllCoroutines();
            StartCoroutine(CountdownRoutine(secondsPerBeat));
        }

        IEnumerator CountdownRoutine(float beat)
        {
            State = RaceState.Countdown;
            SetControlsEnabled(false);
            RaceTime = 0f;

            for (int i = 3; i >= 1; i--)
            {
                if (OnCountdownTick != null) OnCountdownTick(i);
                yield return new WaitForSeconds(beat);
            }

            if (OnCountdownTick != null) OnCountdownTick(0);   // GO!
            State = RaceState.Racing;
            SetControlsEnabled(true);
            if (Chase!=null)
                foreach (var r in Racers) if(!r.IsPlayer) r.Car.ControlsEnabled=false;

            for (int i = 0; i < Racers.Count; i++)
                Racers[i].CurrentLapStartTime = 0f;

            if (OnRaceStarted != null) OnRaceStarted();
        }

        void SetControlsEnabled(bool enabled)
        {
            for (int i = 0; i < Racers.Count; i++)
            {
                if (Racers[i] == null || Racers[i].Car == null) continue;
                Racers[i].Car.ControlsEnabled = enabled;
            }
        }

        void Update()
        {
            if (State == RaceState.Racing)
            {
                if(Chase!=null && PlayerProgress.Finished) return;
                RaceTime += Time.deltaTime;
                if(Chase!=null)
                {
                    Chase.Step();
                    if(Chase.Failed) { FinalizeRace(); return; }
                }
                Duel?.Step(RaceTime);
                if (Mode == RaceMode.Knockout && RaceTime >= _nextCut)
                {
                    CutLast();
                    if (State != RaceState.Racing) return;
                }
                _positionTimer -= Time.deltaTime;
                if (_positionTimer <= 0f)
                {
                    _positionTimer = 0.2f;
                    UpdatePositions();
                }

                _stallTimer -= Time.deltaTime;
                if (_stallTimer <= 0f)
                {
                    _stallTimer = 0.5f;
                    CheckForStalledRacers(0.5f);
                }
            }
        }

        void FixedUpdate()
        {
            if (State != RaceState.Racing || Track == null || Track.Waypoints == null) return;
            for (int i = 0; i < Racers.Count; i++)
            {
                var r = Racers[i];
                if (r == null || r.Car == null || r.Finished) continue;
                int from, steps = FollowRoad(r, Track.Waypoints, out from), passed;
                do
                {
                    passed = r.CheckpointsPassed;
                    Checkpoint next = Track.Checkpoints[Mathf.Clamp(r.NextCheckpointIndex, 0, Track.Checkpoints.Count - 1)];
                    if (CameBy(Track.Waypoints, from, steps, next.WaypointIndex)) OnCheckpointPassed(r, next);
                }
                while (r.CheckpointsPassed != passed);
                if (State != RaceState.Racing) return;   // that was the last one to finish
            }
            Track.World?.Step(this,Time.fixedDeltaTime);
        }

        /// <summary>
        /// Moves the racer's place along the road; returns how many waypoints they came forward from
        /// <paramref name="from"/>, 0 when they stand or go backwards.
        ///
        /// Laps count by this way. A gate is a box across the road, and mostly it is touched first. But whoever
        /// warps past it, jumps over it, flies wide of it or is put back on the road behind it never touches it,
        /// and the whole lap would not count.
        /// </summary>
        public static int FollowRoad(RacerProgress r, WaypointTrack wp, out int from)
        {
            Vector3 position = r.Car.transform.position;
            from = r.RoadIndex;
            if (from < 0 || (position - wp.Point(from)).sqrMagnitude > 160f * 160f)
            {
                from = r.RoadIndex = wp.NearestIndex(position);   // race start, or moved by hand
                return 0;
            }

            r.RoadIndex = r.PlaceOn(wp);
            int forward = wp.Wrap(r.RoadIndex - from);
            return forward <= RacerProgress.Reach ? forward : 0;
        }

        /// <summary>True when a racer who came <paramref name="steps"/> waypoints forward from <paramref name="from"/> passed this one.</summary>
        public static bool CameBy(WaypointTrack wp, int from, int steps, int waypoint)
        {
            int to = wp.Wrap(waypoint - from);
            return to > 0 && to <= steps;
        }

        void CheckForStalledRacers(float step)
        {
            for (int i = 0; i < Racers.Count; i++)
            {
                var r = Racers[i];
                if (r == null || r.Finished || r.Car == null) continue;
                if (Chase!=null && !r.IsPlayer && !Chase.Released) continue;
                WatchRacer(r, Track.Waypoints, step, OnOutOfBounds);
            }
        }

        /// <summary>
        /// Safety net for one racer: nobody gets to be stranded forever. This measures distance
        /// actually covered rather than instantaneous speed, because a car wedged against another one
        /// wiggles at a few km/h forever and a speed threshold never catches it.
        /// (The race audit in the editor uses the same rule.)
        /// </summary>
        public static void WatchRacer(RacerProgress r, WaypointTrack wp, float step, Action<RacerProgress> onOutOfBounds)
        {
            Vector3 position = r.Car.transform.position;
            bool plane = r.Car.Vehicle == VehicleType.Plane;

            // The radius is generous on purpose: a car spinning in circles covers plenty of
            // distance without ever getting anywhere, and a speed check misses that entirely.
            // Less than 25 m of real progress means something has it pinned. Planes get a much
            // shorter fuse: they auto-cruise, so a slow plane is always a wedged plane.
            float stallLimit = plane ? 3.5f : r.Car.Vehicle == VehicleType.Speedboat ? 5f : 8f;

            // The player idling on purpose is not stuck. (In a plane the "throttle" is climb and dive.)
            bool idling = r.IsPlayer && (plane
                ? r.Car.Machine == MachineId.Helicopter && r.Car.Input.Handbrake && !r.Car.Frozen
                : Mathf.Abs(r.Car.Input.Throttle) < 0.05f);

            r.StalledTime += step;
            if (idling || Vector3.Distance(position, r.StallAnchor) > 25f)
            {
                r.StalledTime = 0f;
                r.StallAnchor = position;
            }
            else if (r.StalledTime >= stallLimit)
            {
                // A slow recovery from a rail can use most of the window. Require
                // real forward travel AND a moving, aligned car before re-arming.
                int i = r.PlaceOn(wp);
                var ahead = wp.Forward(i);
                bool roadVehicle = r.Car.Vehicle==VehicleType.Car || r.Car.Vehicle==VehicleType.Tank;
                bool recovering = roadVehicle && r.Car.IsGrounded &&
                    Mathf.Abs(Vector3.Dot(position - wp.Point(i), wp.Right(i))) < wp.Width * .5f &&
                    Vector3.Dot(position - r.StallAnchor, ahead) > 8f &&
                    Vector3.Dot(r.Car.Body.linearVelocity, ahead) > 5f &&
                    Vector3.Dot(r.Car.transform.forward,ahead) > .7f;
                if (recovering)
                {
                    r.StalledTime = 0f;
                    r.StallAnchor = position;
                }
                else
                {
                    // A car pulling clear of a wall can still be turning through 45 degrees.
                    // Allow at most three more half-second samples while closing the gap.
                    // Keep the original anchor and deadline for cars that stop or turn back.
                    bool turningOut = r.StalledTime < stallLimit + 1.5f &&
                        roadVehicle && r.Car.IsGrounded &&
                        Mathf.Abs(Vector3.Dot(position - wp.Point(i), wp.Right(i))) < wp.Width * .5f &&
                        Vector3.Dot(r.Car.Body.linearVelocity, ahead) > 3f &&
                        Vector3.Dot(r.Car.transform.forward, ahead) > .4f;
                    if (!turningOut) PutBack(r,"stalled");
                }
            }

            CheckOutOfBounds(r, wp, step, onOutOfBounds);
        }

        /// <summary>Back on the road, and all clocks start anew: nobody is put back twice in a row.</summary>
        static void PutBack(RacerProgress r,string reason)
        {
            r.Car.Rescue(reason);
            r.StalledTime = 0f;
            r.StallAnchor = r.Car.transform.position;
            r.OutOfBoundsTime = 0f;
            r.WarnedOutOfBounds = false;
        }

        /// <summary>Metres beside the road: the wall stands at 2, the middle of a vehicle in front of it never gets here.</summary>
        const float BehindTheWall = 3f;

        /// <summary>
        /// The world extends far past the track, and parts of the track sit metres above the outer
        /// ground: wander far enough out and drive back and you end up UNDER the elevated road,
        /// moving freely but unrecoverable. Warn once, then pop the car back onto the racing line.
        /// Being below the track is treated as urgent; being merely outside gets a grace period.
        /// A closed wall runs 2 m beside every course: whoever was knocked over it finds no way back
        /// alone, so that is where outside begins. (Planes fly freely, their sky lane is wider.)
        /// </summary>
        static void CheckOutOfBounds(RacerProgress r, WaypointTrack wp, float step, Action<RacerProgress> onOutOfBounds)
        {
            Vector3 position = r.Car.transform.position;
            int nearest = r.PlaceOn(wp);
            Vector3 c = wp.Point(nearest);
            float lateral = Mathf.Abs(Vector3.Dot(position - c, wp.Right(nearest)));

            bool plane = r.Car.Vehicle == VehicleType.Plane;
            bool outside = lateral > wp.Width * 0.5f + (plane ? 8f : BehindTheWall);
            bool underground = (c.y - position.y) > 3f;

            if (!outside && !underground)
            {
                r.OutOfBoundsTime = 0f;
                r.WarnedOutOfBounds = false;
                return;
            }

            r.OutOfBoundsTime += step;

            if (r.IsPlayer && !r.WarnedOutOfBounds && r.OutOfBoundsTime >= (underground ? 0.1f : 1.0f))
            {
                r.WarnedOutOfBounds = true;
                if (onOutOfBounds != null) onOutOfBounds(r);
            }

            float limit = underground ? 1.5f : (plane ? 3.5f : 2.5f);
            if (r.OutOfBoundsTime >= limit) PutBack(r,underground?"under-road":"outside");
        }

        // -------------------------------------------------------------------------------
        public void OnCheckpointPassed(RacerProgress racer, Checkpoint checkpoint)
        {
            if (State != RaceState.Racing || racer.Finished) return;
            if (Chase!=null && (Chase.Failed || PlayerProgress.Finished)) return;
            if (checkpoint.Index != racer.NextCheckpointIndex) return;   // ignore out-of-order gates

            racer.CheckpointsPassed++;
            racer.NextCheckpointIndex = (checkpoint.Index + 1) % _checkpointCount;

            // Give the car a sane place to be dropped back in if it flips or falls off.
            if (racer.Car != null)
                racer.Car.SetSafePoint(checkpoint.transform.position - Vector3.up * 2.2f, checkpoint.transform.rotation);

            if (!checkpoint.IsFinishLine) return;

            // Crossed the line having visited every gate — that is a lap.
            float lapTime = RaceTime - racer.CurrentLapStartTime;
            racer.CurrentLapStartTime = RaceTime;
            racer.LastLapTime = lapTime;
            if (lapTime > 1f && lapTime < racer.BestLapTime) racer.BestLapTime = lapTime;

            if (Mode == RaceMode.Knockout || Chase!=null && !racer.IsPlayer)
            {
                // The line still counts distance, but survival decides the winner.
                racer.Lap++;
                return;
            }
            if (racer.Lap >= TotalLaps)
            {
                FinishRacer(racer);
            }
            else
            {
                racer.Lap++;
                if (OnLapCompleted != null) OnLapCompleted(racer);
            }
        }

        /// <summary>
        /// Finishes the active race for the player in their current running place at the current
        /// race time, triggering the normal finish replay and results flow. Compiled in all builds
        /// but only reachable while an <see cref="AutoShot"/> run is active.
        /// </summary>
        internal void FinishPlayerForAutoShot()
        {
            if (!AutoShot.SuppressSaves) return;
            if (State != RaceState.Racing || PlayerProgress == null || PlayerProgress.Finished) return;

            UpdatePositions();

            // Classify anyone currently ahead of the player first so the player finishes in their
            // actual current running place with realistic lead gaps.
            var ahead = new List<RacerProgress>();
            for (int i = 0; i < Racers.Count; i++)
            {
                var r = Racers[i];
                if (r == null || r.Finished || r == PlayerProgress) continue;
                if (r.SortKey > PlayerProgress.SortKey) ahead.Add(r);
            }
            ahead.Sort((a, b) => b.SortKey.CompareTo(a.SortKey));

            float playerTime = Mathf.Max(0.5f, RaceTime);
            for (int i = 0; i < ahead.Count; i++)
            {
                var r = ahead[i];
                float gap = (ahead.Count - i) * 0.45f;
                r.Finished = true;
                r.FinishTime = Mathf.Max(0.1f, playerTime - gap);
                FinishOrder.Add(r);
                r.Position = FinishOrder.Count;
                if (r.Car != null)
                {
                    r.Car.ControlsEnabled = false;
                    r.Car.Input.Clear();
                }
            }

            if (PlayerProgress.BestLapTime >= float.MaxValue * 0.5f && playerTime > 1f)
                PlayerProgress.BestLapTime = playerTime;
            PlayerProgress.Lap = TotalLaps;

            FinishRacer(PlayerProgress);
        }

        void FinishRacer(RacerProgress racer)
        {
            racer.Finished = true;
            racer.FinishTime = RaceTime;
            FinishOrder.Add(racer);
            racer.Position = FinishOrder.Count;

            if (racer.Car != null)
            {
                racer.Car.ControlsEnabled = false;
                racer.Car.Input.Clear();
            }

            if (OnRacerFinished != null) OnRacerFinished(racer);

            if (racer.IsPlayer)
            {
                if (!_finishDeferred)
                    StartCoroutine(EndRaceSoon(2.0f));
            }
            else if (FinishOrder.Count >= Racers.Count)
            {
                if (!_finishDeferred)
                    StartCoroutine(EndRaceSoon(0f));
            }
            else if (!_finishWindowOpen)
            {
                // Once somebody has won, the stragglers get a fixed window to come home. Without
                // this the race would run forever whenever a car cannot complete its last lap.
                _finishWindowOpen = true;
                StartCoroutine(EndRaceSoon(FinishWindowSeconds));
            }
        }

        IEnumerator EndRaceSoon(float delay)
        {
            if (State == RaceState.Finished) yield break;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (State == RaceState.Finished || _finishDeferred) yield break;
            FinalizeRace();
        }

        internal void EventFinish(RacerProgress racer)
        {
            if (Mode == RaceMode.Event && State == RaceState.Racing && !racer.Finished) FinishRacer(racer);
        }
        internal void EventTimeout()
        {
            if (Mode == RaceMode.Event && State == RaceState.Racing) FinalizeRace();
        }

        void FinalizeRace()
        {
            if (State == RaceState.Finished) return;

            // Anyone still driving gets classified in their current running order.
            UpdatePositions();
            var remaining = new List<RacerProgress>();
            for (int i = 0; i < Racers.Count; i++)
                if (!Racers[i].Finished) remaining.Add(Racers[i]);
            remaining.Sort((a, b) => b.SortKey.CompareTo(a.SortKey));
            for (int i = 0; i < remaining.Count; i++)
            {
                remaining[i].Finished = true;
                remaining[i].FinishTime = RaceTime;
                FinishOrder.Add(remaining[i]);
                remaining[i].Position = FinishOrder.Count;
                if (remaining[i].Car != null) remaining[i].Car.ControlsEnabled = false;
            }

            State = RaceState.Finished;
            for (int i = 0; i < Racers.Count; i++) Racers[i].RoadIndex = -1;   // nobody follows them any more
            if (OnRaceEnded != null) OnRaceEnded();
        }

        // -------------------------------------------------------------------------------
        /// <summary>Sorts everyone by how far around the race they are and stamps their place.</summary>
        public void UpdatePositions()
        {
            if (Track == null || Track.Waypoints == null) return;

            for (int i = 0; i < Racers.Count; i++)
            {
                var r = Racers[i];
                if (r == null) continue;
                if (r.Finished)
                {
                    r.SortKey = Mode == RaceMode.Knockout ? -1000000f - r.Position : 1000000f - r.FinishTime;
                    continue;
                }

                Checkpoint next = Track.Checkpoints[Mathf.Clamp(r.NextCheckpointIndex, 0, Track.Checkpoints.Count - 1)];
                float dist = Vector3.Distance(r.transform.position, next.transform.position);
                r.SortKey = r.CheckpointsPassed * 1000f - dist;
            }

            if (Chase!=null)
                foreach (var racer in Racers) racer.SortKey=Chase.Score(racer);
            var ordered = _rankBuffer;
            ordered.Clear();
            ordered.AddRange(Racers);
            ordered.Sort((a, b) => a.SortKey == b.SortKey
                ? a.GridSlot.CompareTo(b.GridSlot) : b.SortKey.CompareTo(a.SortKey));
            for (int i = 0; i < ordered.Count; i++)
                if (!ordered[i].Finished) ordered[i].Position = i + 1;
        }

        public string PositionSuffix(int position)
        {
            switch (position)
            {
                case 1: return "st";
                case 2: return "nd";
                case 3: return "rd";
                default: return "th";
            }
        }

        public static string FormatTime(float seconds)
        {
            if (seconds <= 0f || float.IsInfinity(seconds) || seconds >= float.MaxValue * 0.5f) return "--:--.--";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return string.Format("{0:00}:{1:00.00}", minutes, rest);
        }
    }
}
