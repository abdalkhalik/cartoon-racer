using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Shared per-frame rider and vehicle motion state. Filled once per rendered frame by
    /// <see cref="CarController"/> and read by the rider rig and effects.
    /// </summary>
    public struct RiderState
    {
        public VehicleType Vehicle;
        public float Steer;        // smoothed -1..1, right positive
        public float Throttle;     // -1..1 (planes: climb/dive input)
        public float SpeedFactor;  // 0..1
        public float LeanDeg;      // real lean or bank of the machine, right positive
        public float PitchDeg;     // wheelie / nose-up positive
        public bool Airborne;
        public float AirTime;
        public float LandImpact;   // 0..1, set on landing, decays
        public Vector3 HitLocal;   // last knock in vehicle space, decays to zero
        public bool Drifting;
        public bool Boosting;
        public bool Tumbling;      // rider has been thrown (bikes)
        public float TumbleTime;   // seconds since the throw
        public bool Celebrate;     // race finished on the podium
        public bool Dejected;      // race finished 4th or 5th
        public Vector3 AccelLocal; // m/s^2 in vehicle space, low-passed at 12 Hz
        public float Bump;         // 0..1 vertical shock from suspension/bumps
        public float YawRate;      // rad/s around vehicle up, right positive
    }
}
