using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public sealed class WhirlpoolCurrent : MonoBehaviour
    {
        internal RaceAttack Shot;
        readonly HashSet<CarController> _boosted = new HashSet<CarController>();
        readonly HashSet<CarController> _spun = new HashSet<CarController>();

        void FixedUpdate()
        {
            var rm = RaceManager.Instance;
            if (!rm || rm.State != RaceState.Racing) return;
            foreach (var r in rm.Racers)
            {
                if (!r || r.Finished || !r.Car || !r.Car.Vehicle.IsWater() || r.Car.Body.isKinematic) continue;
                var car = r.Car;
                if (Shot != null && Shot.Owner.Car == car) continue;
                var delta = Vector3.ProjectOnPlane(transform.position - car.transform.position, Vector3.up);
                float d = delta.magnitude;
                if (d > 14)
                {
                    _boosted.Remove(car);
                    _spun.Remove(car);
                    continue;
                }
                if (car.IsGhost || car.IsInManoeuvre) continue;
                if (d >= 9 && car.SpeedFactor > 0.7f && _boosted.Add(car)) car.AddBoost(1.2f);
                var user = car.GetComponent<PowerUpUser>();
                if (user.Protected) continue;
                if (Shot != null && d > 5 && Vector3.Dot(delta, car.Body.linearVelocity) > 0)
                    user.Approach(PowerUpType.Whirlpool);
                if (!car.ShieldActive)
                {
                    Vector3 pull = delta.normalized;
                    if (Shot != null) pull = pull * 1.55f + Vector3.Cross(pull, Vector3.up) * .75f;
                    car.Body.AddForce(pull * (9 * (1 - d / 14)), ForceMode.Acceleration);
                }
                if (d >= 5 || !_spun.Add(car)) continue;
                if (Shot != null) user.TouchSurface(Shot, -delta);
                else if (!car.ConsumeShield()) car.BreakTraction(-delta, 2.8f, 1.6f, .12f);
            }
        }
    }
}
