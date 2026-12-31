using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        float lampWear, flicker, nextScrape, nextSpray, heat;
        internal float LampOutput => 1 - lampWear - (flicker > 0 && Mathf.Sin(flicker*53) > 0 ? .34f : 0);
        static bool Drawing => SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;

        void PanelStrike(ContactPoint hit, float impact, float normalSpeed)
        {
            if (IsGhost || !Drawing || Time.time < nextScrape) return;
            nextScrape = Time.time + .22f;
            Vector3 local = transform.InverseTransformDirection(hit.normal);
            float force = Mathf.Clamp01((normalSpeed + .18f*impact)/18);
            if (Visual) Visual.Jolt(local, force);
            CarGrime.Of(this)?.AddWear(.12f + .35f*force);
            if (local.z < -.5f && normalSpeed > 7)
            {
                lampWear = Mathf.Min(.38f, lampWear + .2f*force);
                flicker = .42f;
            }
            if (!hit.otherCollider.attachedRigidbody && !Vehicle.IsWater())
            {
                var saved = Random.state;
                FX.Crash(hit.point,force,new Color(1,.65f,.19f));
                Random.state = saved;
            }
        }

        // Render feedback has no authority over vehicle velocities or global race randomness.
        void SurfaceResponse(float dt)
        {
            flicker -= dt;
            heat = Mathf.MoveTowards(heat,BoostTimer > 0 ? 1 : 0,dt*(BoostTimer > 0 ? 2.2f : .54f));
            if (Time.time < nextSpray || !Drawing || SpeedFactor < .38f || Weather.ReducedEffects) return;
            nextSpray = Time.time + .14f;
            bool boat = Vehicle.IsWater(), air = Vehicle == VehicleType.Plane;
            bool mud = Surface.Type == SurfaceType.Mud;
            bool snow = Surface.Type == SurfaceType.Snow || Weather.SnowCover > .3f;
            bool wet = Weather.Wetness > .33f || (RealLook.Active && RealLook.PuddleAt(transform.position,out _,out var depth) && depth > .1f);
            bool spray = boat || (air ? Mathf.Abs(Input.Steer) > .5f || Weather.Intensity > .6f :
                IsGrounded && (mud || wet || snow));
            if (!spray && heat < .63f) return;
            var saved = Random.state;
            var tail = transform.position - transform.forward * (boat ? 2 : 1.58f);
            if (spray)
            {
                var tint = mud ? new Color(.36f,.22f,.11f) : snow ? Color.white : new Color(.79f,.91f,1);
                if (mud) CarGrime.Of(this)?.AddMud(.04f);
                else if (wet || boat) CarGrime.Of(this)?.AddWet(.08f);
                Vector3 offset = transform.right * (air ? 2.25f : .8f);
                var center = air ? transform.position + transform.up * 1.1f : tail + transform.up * .18f;
                for (int s = -1; s <= 1; s+=2)
                    FX.Burst(center + s*offset, tint,boat ? 6 : 3,boat ? 2.6f : 1.55f,air ? .19f : .15f,air ? .35f : .26f,air ? 0 : .42f);
            }
            if (heat > .63f && !boat && !air)
                FX.Burst(tail - transform.forward*.68f + transform.up*.47f,new Color(1,.36f,.07f),3,1.4f,.11f,.17f);
            Random.state = saved;
        }
    }
}
