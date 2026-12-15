using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Holds the references the controller needs to animate the car body: spinning wheels,
    /// steering front wheels, squash-and-stretch root, brake lights and so on.
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        public Transform Root;                 // squash-and-stretch target
        public Transform[] Wheels = new Transform[0];
        public Transform[] FrontWheels = new Transform[0];
        public Transform Spoiler;
        public Transform Antenna;
        public Transform Propeller;
        public MeshRenderer[] BodyRenderers = new MeshRenderer[0];
        public MeshRenderer[] TailLights = new MeshRenderer[0];
        public Vector3 BaseScale = Vector3.one;
        public float PaintSmoothness = 0.45f;
        public float PaintMetallic = 0f;

        // The character at the controls. Kept out of BodyRenderers on purpose: repainting or
        // ghosting the vehicle must never recolour the driver's face.
        public Transform Driver;
        public Transform DriverHead;
        public Transform[] DriverArms = new Transform[0];
        public Transform SteeringWheel;
        public Transform Turret;      // tanks: swivels onto the target
        public Transform Barrel;      // tanks: muzzle transform, used as the shell spawn

        Quaternion _headBase = Quaternion.identity;
        Quaternion[] _armBase;
        Quaternion _wheelBase = Quaternion.identity;
        bool _driverBaseCached;
        float _driverSteer;

        float _wheelSpin;
        float _steerAngle;
        float _antennaPhase;

        void Awake()
        {
            if (Root == null) Root = transform;
            BaseScale = Root.localScale;
        }

        float _bankRoll;
        float _bankPitch;

        /// <summary>Leans the body into turns — planes bank hard, boats heel gently.</summary>
        public void ApplyBank(float steer, float verticalVel, float rollDegrees, float dt)
        {
            if (Root == null) return;
            _bankRoll = Mathf.Lerp(_bankRoll, -steer * rollDegrees, 5f * dt);
            _bankPitch = Mathf.Lerp(_bankPitch, Mathf.Clamp(-verticalVel * 3f, -12f, 12f), 4f * dt);
            Root.localRotation = Quaternion.Euler(_bankPitch, 0f, _bankRoll);
        }

        /// <summary>Spins the wheels by ground speed and turns the front pair by the steer input.</summary>
        public void UpdateWheels(float forwardSpeed, float steer, float dt)
        {
            if (Propeller != null)
                Propeller.Rotate(0f, 0f, dt * (700f + Mathf.Abs(forwardSpeed) * 90f), Space.Self);

            _wheelSpin += forwardSpeed * 1.6f * Mathf.Rad2Deg * dt / 60f;
            _steerAngle = Mathf.Lerp(_steerAngle, steer * 26f, 12f * dt);

            for (int i = 0; i < Wheels.Length; i++)
            {
                var w = Wheels[i];
                if (w == null) continue;
                bool isFront = System.Array.IndexOf(FrontWheels, w) >= 0;
                float yaw = isFront ? _steerAngle : 0f;
                w.localRotation = Quaternion.Euler(0f, yaw, 90f) * Quaternion.Euler(0f, _wheelSpin, 0f);
            }
        }

        /// <summary>Cartoon squash and stretch: stretch when accelerating, squash when landing.</summary>
        public void ApplySquash(float stretch, float squash, float dt)
        {
            if (Root == null) return;
            var target = new Vector3(
                BaseScale.x * (1f - stretch * 0.10f + squash * 0.16f),
                BaseScale.y * (1f + stretch * 0.06f - squash * 0.24f),
                BaseScale.z * (1f + stretch * 0.16f + squash * 0.06f));
            Root.localScale = Vector3.Lerp(Root.localScale, target, 12f * dt);
        }

        public void WobbleAntenna(float speedFactor, float dt)
        {
            if (Antenna == null) return;
            _antennaPhase += dt * (4f + speedFactor * 14f);
            float tilt = Mathf.Sin(_antennaPhase) * (3f + speedFactor * 22f);
            Antenna.localRotation = Quaternion.Euler(tilt, 0f, Mathf.Cos(_antennaPhase * 0.7f) * tilt * 0.4f);
        }

        public void SetBrakeLights(bool on)
        {
            var mat = on ? MatFactory.Glow(Palette.Taillight, 4f) : MatFactory.Glow(Palette.Taillight, 0.6f);
            for (int i = 0; i < TailLights.Length; i++)
                if (TailLights[i] != null) TailLights[i].sharedMaterial = mat;
        }

        public void SetBodyColor(Color color)
        {
            var mat = MatFactory.Solid(color, PaintSmoothness, PaintMetallic);
            for (int i = 0; i < BodyRenderers.Length; i++)
                if (BodyRenderers[i] != null) BodyRenderers[i].sharedMaterial = mat;
        }

        /// <summary>
        /// Brings the character to life: they lean against the corner, look into it, and work
        /// the wheel. Base rotations are captured once so the builder's pose is never lost.
        /// </summary>
        public void UpdateDriver(float steer, float speedFactor, float dt)
        {
            if (Driver == null) return;

            if (!_driverBaseCached)
            {
                _headBase = DriverHead != null ? DriverHead.localRotation : Quaternion.identity;
                _armBase = new Quaternion[DriverArms.Length];
                for (int i = 0; i < DriverArms.Length; i++)
                    _armBase[i] = DriverArms[i] != null ? DriverArms[i].localRotation : Quaternion.identity;
                _wheelBase = SteeringWheel != null ? SteeringWheel.localRotation : Quaternion.identity;
                _driverBaseCached = true;
            }

            _driverSteer = Mathf.Lerp(_driverSteer, steer, 8f * dt);
            float lean = _driverSteer * 9f * Mathf.Clamp01(0.35f + speedFactor);

            // Body braces against the turn, head looks where it is going.
            Driver.localRotation = Quaternion.Euler(0f, _driverSteer * 5f, -lean);
            if (DriverHead != null)
                DriverHead.localRotation = _headBase * Quaternion.Euler(0f, _driverSteer * 16f, 0f);

            for (int i = 0; i < DriverArms.Length; i++)
            {
                if (DriverArms[i] == null || _armBase == null || i >= _armBase.Length) continue;
                float side = i == 0 ? 1f : -1f;
                DriverArms[i].localRotation = _armBase[i] * Quaternion.Euler(_driverSteer * 7f * side, 0f, 0f);
            }

            if (SteeringWheel != null)
                SteeringWheel.localRotation = _wheelBase * Quaternion.Euler(0f, 0f, -_driverSteer * 62f);
        }

        /// <summary>Ghost power: body goes see-through, restored to the solid paint after.</summary>
        public void SetGhosted(bool on, Color bodyColor)
        {
            if (on)
            {
                var mat = LookSettings.Current == LookTier.Classic
                    ? MatFactory.Glass(new Color(bodyColor.r, bodyColor.g, bodyColor.b, 1f), 0.4f)
                    : MatFactory.GhostBody(bodyColor);
                for (int i = 0; i < BodyRenderers.Length; i++)
                    if (BodyRenderers[i] != null) BodyRenderers[i].sharedMaterial = mat;
            }
            else
            {
                SetBodyColor(bodyColor);
            }
        }
    }

    /// <summary>
    /// Builds the cartoon car out of primitives. This is the code version of the hand placed
    /// "CartoonCar" that was in the scene: same silhouette, but rounder, with oversized wheels and
    /// headlights, a spoiler, exhausts and a wobbly antenna, and oriented so forward is +Z.
    /// </summary>
    public static class CarVisualBuilder
    {
        public const float WheelRadius = 0.62f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.5f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.35f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.85f, 0.7f);
            Material tyre = MatFactory.Solid(Palette.Tyre, 0.12f);
            Material rim = MatFactory.Solid(Palette.Rim, 0.7f, 0.4f);
            Material glass = MatFactory.Glass(Palette.Glass, 0.5f);
            Material lamp = MatFactory.Glow(Palette.Headlight, 3f);
            Material tail = MatFactory.Glow(Palette.Taillight, 1.2f);

            var bodyRenderers = new List<MeshRenderer>();
            var t = root.transform;

            // --- chassis -------------------------------------------------------------------
            bodyRenderers.Add(Build.Part("Body", PrimitiveType.Cube, t,
                new Vector3(0f, 0.95f, 0f), new Vector3(1.75f, 0.75f, 3.90f), body).GetComponent<MeshRenderer>());
            Build.Part("Skirt", PrimitiveType.Cube, t,
                new Vector3(0f, 0.60f, 0f), new Vector3(1.58f, 0.34f, 3.55f), trim);
            bodyRenderers.Add(Build.Part("Hood", PrimitiveType.Cube, t,
                new Vector3(0f, 1.30f, 1.28f), new Vector3(1.56f, 0.30f, 1.18f), body).GetComponent<MeshRenderer>());
            // Open-top cockpit tub: the roof came off so the driver is actually visible from the
            // chase camera, and a chrome roll hoop keeps the silhouette reading as a race car.
            bodyRenderers.Add(Build.Part("Cabin", PrimitiveType.Cube, t,
                new Vector3(0f, 1.42f, -0.35f), new Vector3(1.50f, 0.62f, 1.85f), body).GetComponent<MeshRenderer>());
            Build.Part("Tub", PrimitiveType.Cube, t,
                new Vector3(0f, 1.62f, -0.30f), new Vector3(1.18f, 0.30f, 1.45f), trim);
            Build.Part("SeatBack", PrimitiveType.Cube, t,
                new Vector3(0f, 1.86f, -1.06f), new Vector3(0.82f, 0.62f, 0.20f), trim);
            Build.Part("Hoop", PrimitiveType.Cylinder, t,
                new Vector3(0f, 2.02f, -1.22f), new Vector3(0.14f, 0.42f, 0.14f), chrome);
            Build.Part("Hoop_L", PrimitiveType.Cylinder, t,
                new Vector3(-0.52f, 1.92f, -1.22f), new Vector3(0.12f, 0.34f, 0.12f), chrome, new Vector3(0f, 0f, 16f));
            Build.Part("Hoop_R", PrimitiveType.Cylinder, t,
                new Vector3(0.52f, 1.92f, -1.22f), new Vector3(0.12f, 0.34f, 0.12f), chrome, new Vector3(0f, 0f, -16f));
            Build.Part("Dash", PrimitiveType.Cube, t,
                new Vector3(0f, 1.66f, 0.36f), new Vector3(1.16f, 0.22f, 0.30f), trim);

            // Rounded nose and tail caps give the silhouette its cartoon softness.
            bodyRenderers.Add(Build.Part("NoseCap", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.00f, 1.88f), new Vector3(1.70f, 0.72f, 0.75f), body).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("TailCap", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.00f, -1.90f), new Vector3(1.70f, 0.72f, 0.70f), body).GetComponent<MeshRenderer>());

            // --- glass ---------------------------------------------------------------------
            // Just a low racing screen now — the side and rear glass went with the roof, which
            // also frees three of the four transparent renderers a mobile GPU can afford.
            Build.Part("Windshield", PrimitiveType.Cube, t,
                new Vector3(0f, 1.76f, 0.52f), new Vector3(1.16f, 0.34f, 0.07f), glass, new Vector3(-24f, 0f, 0f));

            // --- bumpers, grille, lights ---------------------------------------------------
            Build.Part("Bumper_F", PrimitiveType.Cube, t,
                new Vector3(0f, 0.74f, 2.02f), new Vector3(1.86f, 0.32f, 0.26f), chrome);
            Build.Part("Bumper_R", PrimitiveType.Cube, t,
                new Vector3(0f, 0.74f, -2.04f), new Vector3(1.86f, 0.32f, 0.26f), chrome);
            Build.Part("Grille", PrimitiveType.Cube, t,
                new Vector3(0f, 1.04f, 2.02f), new Vector3(1.05f, 0.24f, 0.10f), trim);

            // Oversized headlights — the most "cartoon" detail on the car.
            Build.Part("Headlight_L", PrimitiveType.Sphere, t,
                new Vector3(-0.60f, 1.20f, 1.94f), new Vector3(0.40f, 0.40f, 0.26f), lamp);
            Build.Part("Headlight_R", PrimitiveType.Sphere, t,
                new Vector3(0.60f, 1.20f, 1.94f), new Vector3(0.40f, 0.40f, 0.26f), lamp);

            var tailL = Build.Part("Taillight_L", PrimitiveType.Cube, t,
                new Vector3(-0.62f, 1.12f, -2.06f), new Vector3(0.34f, 0.22f, 0.12f), tail).GetComponent<MeshRenderer>();
            var tailR = Build.Part("Taillight_R", PrimitiveType.Cube, t,
                new Vector3(0.62f, 1.12f, -2.06f), new Vector3(0.34f, 0.22f, 0.12f), tail).GetComponent<MeshRenderer>();

            // --- spoiler, exhausts, antenna -------------------------------------------------
            var spoiler = Build.Empty("Spoiler", t, new Vector3(0f, 0f, 0f));
            Build.Part("Post_L", PrimitiveType.Cube, spoiler.transform,
                new Vector3(-0.58f, 1.62f, -1.88f), new Vector3(0.12f, 0.46f, 0.12f), trim);
            Build.Part("Post_R", PrimitiveType.Cube, spoiler.transform,
                new Vector3(0.58f, 1.62f, -1.88f), new Vector3(0.12f, 0.46f, 0.12f), trim);
            Build.Part("Wing", PrimitiveType.Cube, spoiler.transform,
                new Vector3(0f, 1.88f, -1.94f), new Vector3(1.70f, 0.11f, 0.50f), body, new Vector3(-10f, 0f, 0f));

            Build.Part("Exhaust_L", PrimitiveType.Cylinder, t,
                new Vector3(-0.48f, 0.58f, -2.14f), new Vector3(0.17f, 0.13f, 0.17f), chrome, new Vector3(90f, 0f, 0f));
            Build.Part("Exhaust_R", PrimitiveType.Cylinder, t,
                new Vector3(0.48f, 0.58f, -2.14f), new Vector3(0.17f, 0.13f, 0.17f), chrome, new Vector3(90f, 0f, 0f));

            var antenna = Build.Empty("Antenna", t, new Vector3(-0.62f, 1.90f, -1.05f));
            Build.Part("Rod", PrimitiveType.Cylinder, antenna.transform,
                new Vector3(0f, 0.30f, 0f), new Vector3(0.05f, 0.32f, 0.05f), trim);
            Build.Part("Ball", PrimitiveType.Sphere, antenna.transform,
                new Vector3(0f, 0.64f, 0f), new Vector3(0.18f, 0.18f, 0.18f), MatFactory.Glow(Palette.Gold, 1.5f));

            // --- wheels ---------------------------------------------------------------------
            var wheels = new List<Transform>();
            var front = new List<Transform>();
            wheels.Add(MakeWheel(t, new Vector3(-0.88f, WheelRadius, 1.30f), tyre, rim, "Wheel_FL"));
            wheels.Add(MakeWheel(t, new Vector3(0.88f, WheelRadius, 1.30f), tyre, rim, "Wheel_FR"));
            front.Add(wheels[0]);
            front.Add(wheels[1]);
            wheels.Add(MakeWheel(t, new Vector3(-0.92f, WheelRadius, -1.34f), tyre, rim, "Wheel_RL"));
            wheels.Add(MakeWheel(t, new Vector3(0.92f, WheelRadius, -1.34f), tyre, rim, "Wheel_RR"));

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = front.ToArray();
            visual.Spoiler = spoiler.transform;
            visual.Antenna = antenna.transform;
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = new[] { tailL, tailR };
            visual.BaseScale = Vector3.one;

            // Steering wheel, then the character to hold it.
            var wheelPivot = Build.Empty("SteeringWheel", t, new Vector3(0f, 1.60f, 0.20f)).transform;
            wheelPivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Build.Part("Rim", PrimitiveType.Cylinder, wheelPivot, Vector3.zero,
                new Vector3(0.44f, 0.03f, 0.44f), MatFactory.Solid(new Color(0.15f, 0.15f, 0.18f), 0.4f),
                new Vector3(90f, 0f, 0f));
            Build.Part("Spoke", PrimitiveType.Cube, wheelPivot, Vector3.zero,
                new Vector3(0.38f, 0.05f, 0.05f), MatFactory.Solid(Palette.Chrome, 0.8f, 0.6f),
                new Vector3(90f, 0f, 0f));
            visual.SteeringWheel = wheelPivot;

            Transform head, driverRoot;
            Transform[] arms;
            driverRoot = DriverVisualBuilder.Create(t, new Vector3(0f, 1.30f, -0.32f),
                DriverStyle.For(bodyColor), DriverPose.Wheel, 1f, out head, out arms);
            visual.Driver = driverRoot;
            visual.DriverHead = head;
            visual.DriverArms = arms;

            return visual;
        }

        static Transform MakeWheel(Transform parent, Vector3 pos, Material tyre, Material rim, string name)
        {
            // The pivot carries the steering yaw + rolling spin; the meshes hang underneath it.
            var pivot = Build.Empty(name, parent, pos);
            pivot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            float d = WheelRadius * 2f;
            Build.Part("Tyre", PrimitiveType.Cylinder, pivot.transform,
                Vector3.zero, new Vector3(d, 0.18f, d), tyre);
            Build.Part("Hub", PrimitiveType.Cylinder, pivot.transform,
                new Vector3(0f, 0.02f, 0f), new Vector3(d * 0.55f, 0.20f, d * 0.55f), rim);
            Build.Part("Nut", PrimitiveType.Cube, pivot.transform,
                new Vector3(0f, 0.21f, 0f), new Vector3(0.10f, 0.04f, d * 0.42f), rim);
            return pivot.transform;
        }
    }
}
