using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Per-car race bookkeeping: laps, checkpoints, position and lap times.</summary>
    public class RacerProgress : MonoBehaviour
    {
        public string RacerName = "Racer";
        public string RiderId = "";
        public bool IsPlayer;
        public int CarIndex;
        public AIPersonality Personality = AIPersonality.Beginner;

        public int Lap = 1;                  // 1-based, for display
        public int CheckpointsPassed;        // monotonic across the whole race
        public int NextCheckpointIndex = 1;
        public int Position = 1;
        public bool Finished;
        public float FinishTime;
        public float BestLapTime = float.MaxValue;
        public float LastLapTime;
        public float CurrentLapStartTime;
        public float SortKey;
        public int GridSlot;
        public int RelayLeg;
        public float StalledTime;
        public Vector3 StallAnchor;
        public float OutOfBoundsTime;
        public bool WarnedOutOfBounds;

        /// <summary>
        /// The waypoint this racer was at in the last physics step, followed along the road by
        /// <see cref="RaceManager.FollowRoad"/>. -1 while no race runs.
        /// </summary>
        public int RoadIndex = -1;

        /// <summary>
        /// Waypoints both ways from the last place in which a racer is looked for: a plane that crosses the inside
        /// of a bend comes out this much further on.
        /// </summary>
        public const int Reach = 40;

        /// <summary>
        /// The waypoint this racer is at now. While a race runs they are looked for round their last place, so another
        /// part of the course that happens to be nearer is never taken for it.
        /// </summary>
        public int PlaceOn(WaypointTrack road)
        {
            return road.NearestIndex(transform.position, RoadIndex, Reach);
        }

        public CarController Car { get; private set; }

        void Awake()
        {
            Car = GetComponent<CarController>();
        }

        public void ResetProgress()
        {
            Lap = 1;
            CheckpointsPassed = 0;
            NextCheckpointIndex = 1;
            Position = 1;
            Finished = false;
            FinishTime = 0f;
            BestLapTime = float.MaxValue;
            LastLapTime = 0f;
            CurrentLapStartTime = 0f;
            SortKey = 0f;
            StalledTime = 0f;
            StallAnchor = transform.position;
            OutOfBoundsTime = 0f;
            WarnedOutOfBounds = false;
            RoadIndex = -1;
        }
    }
}
