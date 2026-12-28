using UnityEngine;

namespace CartoonRacer
{
    // One rig for the specialty machines. Bind positions are in the sculpture's metres.
    public sealed class FleetVisual : MonoBehaviour
    {
        Transform _main, _tail, _fan, _skis, _tread;
        CarController _car;
        float _travel;
        public static bool Supports(MachineId id) =>
            id == MachineId.TukTuk || id == MachineId.MonsterTruck || id == MachineId.Kart ||
            id == MachineId.IceVan || id == MachineId.Snowmobile || id == MachineId.Helicopter ||
            id == MachineId.Airboat || id == MachineId.Quffa;

        public static CarVisual Create(Transform parent, Color color, VehicleType vehicle, MachineId id, string name)
        {
            if (!Supports(id)) return null;
            bool light = LookSettings.Current == LookTier.Classic;
            bool hi = DriverVisualBuilder.NextRiderHi && !light;
            string key = Machines.Info(id).Key;
            var asset = MachineKit.LoadMachine(key, hi);
            if (asset == null) return null;
            var root = Build.Empty(name, parent);
            // Normalise the concepts for the lane width and grid spacing shared by each family.
            var t = Build.Empty("Chassis",root.transform).transform;
            float scale = 1;
            switch (id)
            {
                case MachineId.MonsterTruck: scale = .73f; t.localPosition = Vector3.up * .079f; break;
                case MachineId.IceVan: scale = .94f; t.localPosition = Vector3.left * .17f; break;
                case MachineId.Snowmobile: scale = .88f; break;
                case MachineId.Airboat: scale = .90f; t.localPosition = Vector3.up * .18f; break;
                case MachineId.Quffa: scale = .635f; t.localPosition = Vector3.up * .25f; break;
                case MachineId.Helicopter: scale = .77f; t.localPosition = Vector3.forward * .8f; break;
            }
            t.localScale = Vector3.one * scale;
            var model = MachineKit.Build(asset, t, color, hi);
            if (model == null) { Build.SafeDestroy(root); return null; }
            var v = root.AddComponent<CarVisual>();
            v.Root = root.transform;
            v.BaseScale = Vector3.one;
            var rig = root.AddComponent<FleetVisual>();
            rig._main = model.Node("rotor");
            rig._tail = model.Node("rotor2");
            rig._fan = model.Node("prop");
            rig._skis = model.Node("skis");
            rig._tread = model.Node("tread");

            if (vehicle == VehicleType.Car)
            {
                bool trike = id == MachineId.TukTuk;
                var l = model.Node(trike ? "wheelF" : "wheelFL");
                var r = model.Node("wheelFR");
                var rearL = model.Node("wheelRL");
                var rearR = model.Node("wheelRR");
                v.Wheels = trike ? new[] { l, rearL, rearR } : new[] { l, r, rearL, rearR };
                v.FrontWheels = trike ? new[] { l } : new[] { l, r };
                v.WheelSpringIndices = trike ? new[] { 0, 2, 3 } : new[] { 0, 1, 2, 3 };
                v.CraftedWheels = true;
                v.CraftedWheelRadius = l.localPosition.y;
                v.CraftedWheelRadii = System.Array.ConvertAll(v.Wheels, wheel => wheel.localPosition.y * scale);
                v.WheelSuspensionTravel = id == MachineId.MonsterTruck ? .18f : .07f;
            }

            Transform left, right;
            var bars = model.Node("bars");
            v.SteeringWheel = bars ? bars : model.Node("steer");
            v.CraftedSteeringWheel = true;
            if (bars)
            {
                float reach = id == MachineId.Snowmobile ? .43f : .35f;
                left = Build.Empty("Left", bars).transform;
                right = Build.Empty("Right", bars).transform;
                left.localPosition = new Vector3(-reach, 0, -.02f);
                right.localPosition = new Vector3(reach, 0, -.02f);
                v.SteeringWheelAxis = Vector3.up;
                v.SteeringWheelMaxDeg = 19;
            }
            else
            {
                MachineKit.CreateSteeringGrips(v.SteeringWheel, .185f, 30, out left, out right, out var axis);
                v.SteeringWheelAxis = axis;
                v.SteeringWheelMaxDeg = 100;
            }

            Vector3 offset, exhaust;
            switch (id)
            {
                case MachineId.TukTuk: offset = new Vector3(0,.34f,.09f); exhaust = new Vector3(.34f,.42f,-1.73f); break;
                case MachineId.MonsterTruck: offset = Vector3.up * 1.30f; exhaust = new Vector3(.46f,1.45f,-2.07f); break;
                case MachineId.Kart: offset = Vector3.down * .42f; exhaust = new Vector3(.44f,.39f,-1.52f); break;
                case MachineId.IceVan: offset = new Vector3(0,.52f,.62f); exhaust = new Vector3(.66f,.46f,-2.52f); break;
                case MachineId.Snowmobile: offset = new Vector3(0,.16f,.42f); exhaust = new Vector3(.25f,.54f,-1.73f); break;
                case MachineId.Airboat: offset = new Vector3(0,.95f,.45f); exhaust = new Vector3(.35f,1.3f,-1.98f); break;
                case MachineId.Helicopter: offset = new Vector3(0,.36f,.55f); exhaust = new Vector3(.25f,2.22f,-1.05f); break;
                default: offset = new Vector3(0,.22f,.2f); exhaust = new Vector3(0,1.1f,-2.15f); break;
            }
            exhaust = t.localPosition + exhaust * scale;
            v.OnePipe = id == MachineId.Kart || id == MachineId.Quffa || id == MachineId.Snowmobile;
            v.ExhaustAt = v.FlameAt = v.BurstAt = exhaust;
            v.SparkAt = new Vector3(.23f,.13f,-1.18f) * scale;
            MachineKit.BindVisualRenderers(v, model, key, color, hi);
            v.CacheCraftedRestPose();
            var seat = DriverVisualBuilder.SeatForRoadster(t, left, right);
            seat.DefaultVehicle = vehicle;
            seat.HipsPos += offset;
            seat.FootLeftPos += offset;
            seat.FootRightPos += offset;
            if (id == MachineId.Snowmobile)
            {
                seat.FootLeftPos = new Vector3(-.4f,.47f,.12f);
                seat.FootRightPos = new Vector3(.4f,.47f,.12f);
            }
            DriverVisualBuilder.NextVehicleType = vehicle;
            v.Driver = DriverVisualBuilder.Create(t, seat.HipsPos, DriverStyle.For(color),
                bars ? DriverPose.Handlebars : DriverPose.Wheel, .90f, out var head, out var arms);
            v.DriverHead = head;
            v.DriverArms = arms;
            v.Rider = v.Driver ? v.Driver.GetComponent<RiderRig>() : null;
            if (v.Rider) v.Rider.Seat(seat);
            if (!light) root.AddComponent<CarDamage>().Configure(null, null, null, null, null, exhaust);
            return v;
        }

        internal static void AddHull(GameObject root, MachineId machine)
        {
            // The blades, fan shroud and rear overhangs are cosmetic. Keep contact on the solid chassis.
            Vector3 center, size;
            switch (machine)
            {
                case MachineId.TukTuk: center = new Vector3(0,1.13f,-.18f); size = new Vector3(1.76f,1.49f,3.15f); break;
                case MachineId.MonsterTruck: center = new Vector3(0,1.12f,0); size = new Vector3(2.52f,1.38f,3.88f); break;
                case MachineId.IceVan: center = new Vector3(0,1.41f,0); size = new Vector3(2.16f,1.94f,4.81f); break;
                case MachineId.Kart: center = new Vector3(0,.65f,.05f); size = new Vector3(1.9f,.6f,3.25f); break;
                case MachineId.Snowmobile: center = new Vector3(0,.85f,0); size = new Vector3(1.09f,.96f,3.5f); break;
                case MachineId.Airboat: center = new Vector3(0,.78f,.17f); size = new Vector3(2.05f,.83f,4.67f); break;
                case MachineId.Quffa: center = new Vector3(0,.8f,0); size = new Vector3(2.14f,.87f,2.28f); break;
                default: center = new Vector3(0,1.08f,.87f); size = new Vector3(1.42f,1.36f,2.85f); break;
            }
            CarFactory.AddBox(root,center,size);
        }

        void Start() => _car = GetComponentInParent<CarController>();

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float speed = _car ? _car.SpeedFactor : 0;
            float spin = dt * (310 + 640 * speed);
            if (_main) _main.Rotate(Vector3.up, spin);
            if (_tail) _tail.Rotate(Vector3.right, spin * 1.71f);
            if (_fan) _fan.Rotate(Vector3.forward, spin * 1.29f);
            if (!_car) return;
            if (_skis) _skis.localRotation = Quaternion.Euler(0, _car.Input.Steer * 16f, 0);
            if (_tread)
            {
                _travel = Mathf.Repeat(_travel + _car.ForwardSpeed * dt, .09f);
                _tread.localPosition = Vector3.forward * (.045f - _travel);
            }
        }
    }
}
