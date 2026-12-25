using UnityEngine;

namespace CartoonRacer
{
    /// <summary>What the player wants to do this frame, produced by any input device.</summary>
    public struct DriverIntent
    {
        public float Steer;          // -1 left .. 1 right
        public float Throttle;       // -1 brake/reverse .. 1 gas; planes: climb
        public float Lean;           // -1 push forward .. 1 pull back (bike, boats)
        public bool UseLean;         // true = Lean decides pitch, not gas and brake
        public bool Handbrake;       // drift, slide; planes: slow
        public bool Fire;            // tanks
        public bool HasAim;          // tanks: the player aims
        public float AimAngle;       // degrees from straight ahead on the screen, right = plus
        public bool UsePower, Boost, Loop, RollLeft, RollRight;   // one press = true for one frame
    }

    /// <summary>
    /// Pure formulas translating thumb / stick positions into vehicle driving intent, plus device
    /// merging. Uses only Mathf and Vector2 so every curve can be verified headlessly.
    /// </summary>
    public static class ControlMap
    {
        /// <summary>Steering response using the player's saved Steering sensitivity.</summary>
        public static float Steer(float x)
        {
            return Steer(x, ControlSettings.Steering);
        }

        /// <summary>
        /// Dead zone 0.05 (rescaled from 0), curve Lerp(u, u*u, Lerp(0.75, 0, steering)),
        /// gain Lerp(0.92, 1.12, steering), clamped to 1 with sign preserved.
        /// </summary>
        public static float Steer(float x, float steering)
        {
            float ax = Mathf.Abs(x);
            if (ax <= 0.05f) return 0f;

            float u = Mathf.Clamp01((ax - 0.05f) / 0.95f);
            float s = Mathf.Clamp01(steering);
            float v = Mathf.Lerp(u, u * u, Mathf.Lerp(0.75f, 0f, s));
            v *= Mathf.Lerp(0.92f, 1.12f, s);
            if (v > 1f) v = 1f;
            return x < 0f ? -v : v;
        }

        /// <summary>
        /// Vertical stick lean for bikes and boats: pull back (negative y) is positive (+1 wheelie
        /// or bow up), push forward (positive y) is negative (-1 nose down or stay flat).
        /// </summary>
        public static float Lean(float y)
        {
            float t = Mathf.InverseLerp(0.34f, 0.92f, Mathf.Abs(y));
            if (t <= 0f) return 0f;
            return y > 0f ? -t : t;
        }

        /// <summary>Plane climb response using the player's saved PullToClimb preference.</summary>
        public static float Climb(float y)
        {
            return Climb(y, ControlSettings.PullToClimb);
        }

        /// <summary>
        /// Plane climb: dead zone 0.10 (rescaled), curve Lerp(u, u*u, 0.35), inverted when
        /// pullToClimb is true.
        /// </summary>
        public static float Climb(float y, bool pullToClimb)
        {
            float ay = Mathf.Abs(y);
            if (ay <= 0.10f) return 0f;

            float u = Mathf.Clamp01((ay - 0.10f) / 0.90f);
            float v = Mathf.Lerp(u, u * u, 0.35f);
            float signed = y < 0f ? -v : v;
            return pullToClimb ? -signed : signed;
        }

        /// <summary>Pedal logic: brake always wins (-1), otherwise gas or autoGas gives +1.</summary>
        public static float Pedals(bool autoGas, bool gas, bool brake)
        {
            if (brake) return -1f;
            if (gas || autoGas) return 1f;
            return 0f;
        }

        /// <summary>
        /// Full-circle tank stick mapping: push where you want to go, pull back past 118 deg to
        /// reverse (exiting below 106 deg). While rolling back slower than 0.6 m/s, reverse steer
        /// is scaled to 35% so the tail waits until the driving code flips steering direction.
        /// </summary>
        public static void Tank(Vector2 stick, float forwardSpeed, ref bool reversing, out float throttle, out float steer)
        {
            float len = stick.magnitude;
            if (len <= 0.14f)
            {
                reversing = false;
                throttle = 0f;
                steer = 0f;
                return;
            }

            float m = Mathf.Clamp01((len - 0.14f) / 0.86f);
            float aRad = Mathf.Atan2(stick.x, stick.y);
            float a = aRad * Mathf.Rad2Deg;
            float absA = Mathf.Abs(a);

            if (!reversing && absA > 118f)
                reversing = true;
            else if (reversing && absA < 106f)
                reversing = false;

            if (!reversing)
            {
                throttle = m * Mathf.Max(0.40f, Mathf.Cos(aRad));
                steer = Mathf.Clamp(a / 50f, -1f, 1f) * Mathf.Min(1f, 1.3f * m);
            }
            else
            {
                float b = 180f - absA;
                throttle = -m;
                float signA = a == 0f ? 0f : (a > 0f ? 1f : -1f);
                steer = signA * Mathf.Clamp01(b / 45f) * m;
                if (forwardSpeed > -0.6f)
                    steer *= 0.35f;
            }
        }

        /// <summary>
        /// Merges another device's intent into the running total: strongest steer and lean win,
        /// any brake (&lt; -0.05) wins lowest throttle otherwise highest wins, buttons are ORed.
        /// </summary>
        public static void Merge(ref DriverIntent into, in DriverIntent add)
        {
            if (Mathf.Abs(add.Steer) > Mathf.Abs(into.Steer))
                into.Steer = add.Steer;

            if (Mathf.Abs(add.Lean) > Mathf.Abs(into.Lean))
                into.Lean = add.Lean;

            into.UseLean = into.UseLean || add.UseLean;

            if (into.Throttle < -0.05f || add.Throttle < -0.05f)
                into.Throttle = Mathf.Min(into.Throttle, add.Throttle);
            else
                into.Throttle = Mathf.Max(into.Throttle, add.Throttle);

            into.Handbrake = into.Handbrake || add.Handbrake;
            into.Fire = into.Fire || add.Fire;

            if (add.HasAim)
            {
                into.HasAim = true;
                into.AimAngle = add.AimAngle;
            }

            into.UsePower = into.UsePower || add.UsePower;
            into.Boost = into.Boost || add.Boost;
            into.Loop = into.Loop || add.Loop;
            into.RollLeft = into.RollLeft || add.RollLeft;
            into.RollRight = into.RollRight || add.RollRight;
        }
    }
}
