using System;
using UnityEngine;

namespace CartoonRacer
{
    public partial class RaceManager
    {
        public const float CutInterval = 30f;
        public RaceMode Mode { get; private set; }
        public int ActiveCount => Racers.Count - FinishOrder.Count;
        public float UntilCut => Mathf.Max(0, _nextCut - RaceTime);
        public event Action<RacerProgress> OnEliminated;
        float _nextCut;
        readonly System.Collections.Generic.List<RacerProgress> _survivors = new System.Collections.Generic.List<RacerProgress>();
        internal System.Collections.Generic.List<RacerProgress> Competitors =>
            Mode == RaceMode.Knockout ? _survivors : Racers;

        void CutLast()
        {
            UpdatePositions();
            RacerProgress last = null, first = null;
            foreach (var r in Racers)
            {
                if (!r || r.Finished) continue;
                if (last == null || r.Position > last.Position) last = r;
                if (first == null || r.Position < first.Position) first = r;
            }
            if (!last || !first) return;
            _nextCut += CutInterval;
            if (last != first)
            {
                // Insert from the back of the standings. Eliminated racers keep their original place.
                last.FinishTime = RaceTime;
                last.Finished = true;
                last.Car.Input.Clear();
                last.Car.ControlsEnabled = false;
                FinishOrder.Insert(0,last);
                _survivors.Remove(last);
                last.gameObject.SetActive(false);
                OnEliminated?.Invoke(last);
            }
            if (ActiveCount != 1) return;
            first.Position = 1;
            first.FinishTime = RaceTime;
            first.Finished = true;
            first.Car.ControlsEnabled = false;
            first.Car.Input.Clear();
            FinishOrder.Insert(0,first);
            FinalizeRace();
        }

        internal void ChangeVehicle(RacerProgress old, RacerProgress next)
        {
            int index = Racers.IndexOf(old);
            if (index < 0 || old.Finished || Mode != RaceMode.Relay)
                throw new InvalidOperationException("Invalid relay handoff");
            next.GridSlot = old.GridSlot;
            next.RiderId = old.RiderId;
            next.RacerName = old.RacerName;
            next.Position = old.Position;
            next.SortKey = old.SortKey;
            next.CheckpointsPassed = old.CheckpointsPassed;
            next.NextCheckpointIndex = old.NextCheckpointIndex;
            next.RoadIndex = old.RoadIndex;
            next.Lap = old.Lap;
            next.CurrentLapStartTime = old.CurrentLapStartTime;
            next.StallAnchor = next.transform.position;
            next.RelayLeg = old.RelayLeg + 1;
            Racers[index] = next;
            if (old == PlayerProgress) PlayerProgress = next;
        }
    }
}
