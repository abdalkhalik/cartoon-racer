using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Base car physics before upgrades, surface traits and individual rival variation.</summary>
    public sealed class MachineHandling
    {
        public readonly string Name;
        public readonly float Top, Engine, Brake, Mass, DriveFront, Steer, Rate, Grip, Slide, Charge;
        public readonly float RearGrip, Spring, Drag;
        public readonly UpgradeEffects Road, Rough;
        readonly SurfaceType? _home, _second;
        readonly string _level;

        MachineHandling(string name, float top, float engine, float brake, float mass, float front,
            float steer, float rate, float grip, float slide, float charge,
            float roughPower, float roughTop, float roughGrip, float knock,
            SurfaceType? home = null, SurfaceType? second = null, string level = null,
            float rear = 1.03f, float spring = 58f, float drag = 1.6f)
        {
            Name = name;
            Top = top;
            Engine = engine;
            Brake = brake;
            Mass = mass;
            DriveFront = front;
            Steer = steer;
            Rate = rate;
            Grip = grip;
            Slide = slide;
            Charge = charge;
            RearGrip = rear;
            Spring = spring;
            Drag = drag;
            Road = new UpgradeEffects(1, 1, 1, 1, 1, knock);
            Rough = new UpgradeEffects(roughPower, roughTop, roughGrip, 1, 1, knock);
            _home = home;
            _second = second;
            _level = level;
        }

        public static readonly MachineHandling Roadster = new MachineHandling("Roadster",
            29, 26, 30, 950, .35f, 32, 6.5f, .900f, 31, .45f, 1, 1, 1, 1, SurfaceType.Grass);
        public static readonly MachineHandling Pip = new MachineHandling("Pip",
            29.04f, 36.2f, 34, 620, .60f, 40, 9, 1.060f, 20, .38f, .971f, .981f, .942f, 1.15f, SurfaceType.Metal);
        public static readonly MachineHandling Cruiser = new MachineHandling("Cruiser",
            29.3f, 22.1f, 24, 1400, .10f, 31, 2.6f, .739f, 40, .8f, 1.015f, .995f, 1.039f, .87f, SurfaceType.Rock, rear: .98f);
        public static readonly MachineHandling Buggy = new MachineHandling("Buggy",
            28.58f, 27.6f, 30, 850, .50f, 34, 6, .788f, 34, .50f, 1.101f, 1.011f, 1.337f, 1.05f, SurfaceType.Dirt, SurfaceType.Gravel, spring: 46);
        public static readonly MachineHandling Zipspark = new MachineHandling("Zipspark",
            30.91f, 31.4f, 36, 1000, .45f, 26, 4, .776f, 26, .38f, .874f, .941f, .881f, 1);

        // Test on the common chassis until these vehicles have their own artwork and garage entries.
        public static readonly MachineHandling TukTuk = new MachineHandling("Tuk-tuk",
            28.02f, 29.1f, 27, 480, .25f, 50, 12, 1.176f, 30, .60f, .991f, .991f, .956f, 1.25f, level: "Tigris Riverside");
        public static readonly MachineHandling MonsterTruck = new MachineHandling("Monster truck",
            29.44f, 22, 20, 2300, .50f, 29, 1.5f, .704f, 24, .30f, 1.141f, .989f, 1.648f, .73f, SurfaceType.Sand, SurfaceType.Mud, spring: 48);
        public static readonly MachineHandling Kart = new MachineHandling("Go-kart",
            27.95f, 36.9f, 38, 360, .30f, 35, 13, 1.299f, 28, .95f, .872f, .968f, .625f, 1.4f);
        public static readonly MachineHandling IceVan = new MachineHandling("Ice-cream van",
            30.37f, 10.5f, 20, 1800, .10f, 33, 1.8f, .764f, 28, .45f, 1.039f, .981f, 1.084f, .8f, level: "Candy Canyon", drag: .7f);

        public bool Favoured(SurfaceType ground, string level = null)
        {
            return _home == ground || _second == ground || (_level != null && _level == level);
        }

        public void Apply(CarController c)
        {
            c.TopSpeed = Top;
            c.EnginePower = Engine;
            c.BrakePower = Brake;
            c.Body.mass = Mass;
            c.TyreDriveFront = DriveFront;
            c.TyreMaxSteerDeg = Steer;
            c.TyreSteerRate = Rate;
            c.TyreGripScale = Grip;
            c.TyreDriftTargetDeg = Slide;
            c.DriftChargeRate = Charge;
            c.TyreRearGripBias = RearGrip;
            c.TyreSpringStrength = Spring;
            c.RollingDrag = Drag;
        }
    }
}
