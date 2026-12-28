using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        internal bool LandAirboat => Machine == MachineId.Airboat && Vehicle == VehicleType.Car;
        float _fordTimer, _fanSteer;
        internal bool InFord => LandAirboat && _fordTimer > 0;
        internal void EnterFord() => _fordTimer = .10f;

        // Bind the actual contact footprint, independently of the paint and upgraded parts.
        internal void FitMachine()
        {
            switch (Machine)
            {
                case MachineId.TukTuk:
                    // Split the front wheel's load between two edges of one narrow tyre.
                    ContactPatch(.095f,.71f,1.22f,1.12f);
                    TyreAntiRoll = 17f;
                    TyreRollTransferHeight = 1.38f;
                    break;
                case MachineId.MonsterTruck:
                    ContactPatch(1.04f,1.04f,1.41f,1.39f);
                    SuspensionTravel = .55f;
                    TyreSpringDamper *= .9f;
                    TyreAntiRoll = 28f;
                    break;
                case MachineId.Kart:
                    ContactPatch(.74f,.81f,.98f,.98f);
                    SuspensionTravel = .29f;
                    TyreComHeight = .045f;
                    TyreRollTransferHeight = .68f;
                    TyreAntiRoll = 31f;
                    break;
                case MachineId.IceVan:
                    ContactPatch(.89f,.91f,1.49f,1.55f);
                    TyrePitchTransferHeight = .94f;
                    TyreSpringDamper *= 1.12f;
                    break;
                case MachineId.Snowmobile:
                    Body.mass = 518;
                    SpringDamper *= 1.08f;
                    BrakePower *= 1.09f;
                    break;
                case MachineId.Helicopter:
                    Body.mass = 825;
                    break;
                case MachineId.Quffa:
                    Body.mass = 645;
                    TurnSpeed *= 1.08f;
                    break;
                case MachineId.Airboat:
                    Body.mass = 860;
                    if (!LandAirboat) break;
                    ContactPatch(.81f,.81f,1.63f,1.74f);
                    TopSpeed = 30f;
                    EnginePower = 23f;
                    BrakePower = 21f;
                    TurnSpeed = 104f;
                    SpringStrength = 112f;
                    SpringDamper = 11.4f;
                    DownForce = 13f;
                    break;
            }
        }

        void ContactPatch(float front, float rear, float nose, float tail)
        {
            _springPoints[0] = new Vector3(-front,RideHeight,nose);
            _springPoints[1] = new Vector3( front,RideHeight,nose);
            _springPoints[2] = new Vector3(-rear,RideHeight,-tail);
            _springPoints[3] = new Vector3( rear,RideHeight,-tail);
            _wheelbase = nose + tail;
        }

        // The road version rides the same four terrain probes as the trucks but
        // steers by directing air, with no driven wheels or tyre slip calculation.
        void StepLandHull(float dt)
        {
            _fordTimer = Mathf.Max(0,_fordTimer-dt);
            WaterContact = Mathf.MoveTowards(WaterContact, InFord ? 1 : 0, dt*6);
            bool drive = ControlsEnabled && !Frozen;
            float throttle = drive ? Input.Throttle : 0;
            _fanSteer = Mathf.MoveTowards(_fanSteer,drive ? ImpactSteer(Input.Steer) : 0,dt*6f);
            if (!IsGrounded) return;
            var f = Vector3.ProjectOnPlane(transform.forward,_groundNormal).normalized;
            var r = Vector3.Cross(_groundNormal,f);
            float speed = Vector3.Dot(Body.linearVelocity,f);
            float side = Vector3.Dot(Body.linearVelocity,r);
            float cap = TopSpeed*SpeedMultiplier();
            float thrust = throttle > 0 ? EnginePower*PowerMultiplier()*Mathf.Clamp01((cap-speed)/2) :
                speed > 0 ? BrakePower : speed > -cap*.4f ? ReversePower : 0;
            float drag = 1.4f + _offRoadDrag + Mathf.Max(0,speed-cap)*4f;
            if (Frozen) drag += 14;
            float accel = throttle*thrust - Mathf.Clamp(speed/dt,-drag,drag);
            IsDrifting = drive && Input.Handbrake && Mathf.Abs(speed)>6 && Mathf.Abs(_fanSteer)>.15f;
            if (IsDrifting) DriftCharge = Mathf.Clamp01(DriftCharge + DriftChargeRate*dt);
            float bite = Mathf.Lerp(5.2f,8.4f,WaterContact) * UpgradeEffects.Grip * (1-_gripLoss*Slide);
            if (IsDrifting || SlipperyTimer>0 || _carContactTimer>0) bite = Mathf.Min(2.6f,bite);
            Body.AddForce(f*accel - r*(side*bite) - _groundNormal*DownForce,ForceMode.Acceleration);
            float authority = Mathf.Clamp01(Mathf.Abs(speed)*.16f + Mathf.Abs(throttle)*.35f);
            float yaw = _fanSteer*TurnSpeed*Mathf.Deg2Rad*authority*(1-.22f*SpeedFactor);
            if (SpinTimer>0) yaw += _spinDirection*SpinStrength*Mathf.Clamp01(SpinTimer/.8f);
            var omega = Body.angularVelocity;
            float rate = Vector3.Dot(omega,_groundNormal);
            Body.angularVelocity = omega + _groundNormal*((yaw-rate)*Mathf.Clamp01(dt*7f)*(1-.9f*Slide));
        }
    }
}
