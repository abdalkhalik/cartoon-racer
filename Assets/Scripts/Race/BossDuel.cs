using UnityEngine;

namespace CartoonRacer
{
    // One interruptible charge per lap. Only confirmed hits count, so a miss or
    // shield block never cancels the boost. No warping or changes to player speed.
    internal sealed class BossDuel
    {
        internal const float Windup = 3f;
        internal const float Duration = 1.55f;
        internal enum Phase { Ready, Charging, Boosting, Interrupted }
        internal Phase State { get; private set; }
        internal readonly Boss Champion;
        internal int Charges { get; private set; }
        internal int Boosts { get; private set; }
        internal int Stops { get; private set; }
        internal float Until { get; private set; }
        internal RacerProgress Rival;
        readonly int _gate, _gates;

        internal BossDuel(Boss boss, int gates)
        {
            Champion = boss;
            _gates = gates;
            _gate = Mathf.Clamp(Mathf.RoundToInt(gates*boss.ChargeAt),1,gates-1);
        }

        internal void Hit(float now)
        {
            if (State != Phase.Charging || now >= Until) return;
            State = Phase.Interrupted;
            Until = now + 1.7f;
            Stops++;
        }

        internal void Step(float now)
        {
            if (!Rival || Rival.Finished) return;
            if (State == Phase.Ready)
            {
                if (Rival.CheckpointsPassed < Charges*_gates + _gate) return;
                Charges++;
                State = Phase.Charging;
                Until = now + Windup;
            }
            else if (now >= Until)
            {
                if (State == Phase.Charging)
                {
                    State = Phase.Boosting;
                    Until = now + Duration;
                    Boosts++;
                    Rival.Car.AddBoost(Duration);
                }
                else State = Phase.Ready;
            }
        }
    }
}
