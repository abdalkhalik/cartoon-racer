using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Pure static math helpers for the per-wheel tyre handling model.
    /// Uses a simplified Pacejka curve so lateral grip builds crisply, peaks, and eases into a
    /// controllable slide instead of snapping away.
    /// </summary>
    public static class TyreModel
    {
        /// <summary>
        /// Normalised lateral force factor: sin(C * atan(B * alpha)).
        /// Returns a signed value roughly in [-1, 1] matching the sign of the slip angle.
        /// </summary>
        public static float Lateral(float slipAngleRad, float b = 12f, float c = 1.45f)
        {
            return Mathf.Sin(c * Mathf.Atan(b * slipAngleRad));
        }

        /// <summary>
        /// Slip angle in radians from wheel-local forward and sideways speeds.
        /// Clamping the denominator keeps the angle well-behaved at low speed.
        /// </summary>
        public static float SlipAngle(float vx, float vy, float minSpeed = 2f)
        {
            return Mathf.Atan2(vy, Mathf.Max(Mathf.Abs(vx), minSpeed));
        }

        /// <summary>
        /// Scales combined longitudinal and lateral force back onto the friction circle (mu * Fz)
        /// when exceeded, and returns the resulting grip usage ratio in 0..1.
        /// </summary>
        public static float ClampFrictionCircle(ref float fx, ref float fy, float maxForce)
        {
            if (maxForce <= 1e-4f)
            {
                fx = 0f;
                fy = 0f;
                return 0f;
            }

            float magSq = fx * fx + fy * fy;
            float maxSq = maxForce * maxForce;
            if (magSq > maxSq)
            {
                float scale = maxForce / Mathf.Sqrt(magSq);
                fx *= scale;
                fy *= scale;
                return 1f;
            }

            return Mathf.Sqrt(magSq) / maxForce;
        }
    }
}
