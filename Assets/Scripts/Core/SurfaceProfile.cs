using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// How one road surface drives. Every level carries a profile, and <see cref="CarController"/>
    /// folds these multipliers into its grip, drag and drive forces, so a sand dune track really
    /// does wallow where a city street bites.
    /// </summary>
    public struct SurfaceProfile
    {
        public SurfaceType Type;
        public float Grip;        // x lateral grip — under 1 slides, over 1 sticks
        public float Drag;        // x rolling drag — over 1 scrubs speed off
        public float Power;       // x engine force — loose ground robs drive
        public float TopSpeed;    // x top speed on this surface
        public float Rumble;      // vertical shake amplitude in metres (0 = glass smooth)
        public float RumbleRate;  // shake frequency
        public float DriftEase;   // x drift grip — under 1 makes long lazy slides
        public Color Dust;        // colour of the spray kicked up
        public string Label;      // shown on the level card

        public static SurfaceProfile For(SurfaceType type)
        {
            switch (type)
            {
                case SurfaceType.Dirt:
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.78f, Drag = 1.25f, Power = 0.92f, TopSpeed = 0.95f,
                        Rumble = 0.045f, RumbleRate = 26f, DriftEase = 0.75f,
                        Dust = new Color(0.62f, 0.46f, 0.28f), Label = "DIRT"
                    };

                case SurfaceType.Sand:
                    // Deep and draggy: you plough rather than roll.
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.70f, Drag = 1.75f, Power = 0.82f, TopSpeed = 0.88f,
                        Rumble = 0.030f, RumbleRate = 18f, DriftEase = 0.70f,
                        Dust = new Color(0.90f, 0.80f, 0.55f), Label = "SAND"
                    };

                case SurfaceType.Ice:
                    // Almost no bite — long, committed, beautiful slides.
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.34f, Drag = 0.72f, Power = 0.80f, TopSpeed = 1.06f,
                        Rumble = 0.006f, RumbleRate = 8f, DriftEase = 0.42f,
                        Dust = new Color(0.85f, 0.95f, 1.00f), Label = "ICE"
                    };

                case SurfaceType.Snow:
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.62f, Drag = 1.45f, Power = 0.86f, TopSpeed = 0.92f,
                        Rumble = 0.028f, RumbleRate = 15f, DriftEase = 0.62f,
                        Dust = new Color(0.97f, 0.98f, 1.00f), Label = "SNOW"
                    };

                case SurfaceType.Mud:
                    // Sticky and grabby: it holds you, then lets go all at once.
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.82f, Drag = 1.90f, Power = 0.78f, TopSpeed = 0.85f,
                        Rumble = 0.055f, RumbleRate = 20f, DriftEase = 0.80f,
                        Dust = new Color(0.34f, 0.26f, 0.16f), Label = "MUD"
                    };

                case SurfaceType.Rock:
                    // Hard and grippy, but it batters the suspension.
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.95f, Drag = 1.15f, Power = 0.95f, TopSpeed = 0.96f,
                        Rumble = 0.085f, RumbleRate = 34f, DriftEase = 0.90f,
                        Dust = new Color(0.42f, 0.36f, 0.34f), Label = "ROCK"
                    };

                case SurfaceType.Gravel:
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.74f, Drag = 1.35f, Power = 0.90f, TopSpeed = 0.93f,
                        Rumble = 0.060f, RumbleRate = 30f, DriftEase = 0.72f,
                        Dust = new Color(0.72f, 0.58f, 0.44f), Label = "GRAVEL"
                    };

                case SurfaceType.Grass:
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.86f, Drag = 1.30f, Power = 0.90f, TopSpeed = 0.94f,
                        Rumble = 0.035f, RumbleRate = 17f, DriftEase = 0.82f,
                        Dust = new Color(0.45f, 0.72f, 0.32f), Label = "GRASS"
                    };

                case SurfaceType.Metal:
                    // Factory decking: smooth, fast, and slippery when you lean on it.
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 0.88f, Drag = 0.90f, Power = 1.04f, TopSpeed = 1.05f,
                        Rumble = 0.020f, RumbleRate = 40f, DriftEase = 0.78f,
                        Dust = new Color(0.80f, 0.85f, 0.95f), Label = "METAL"
                    };

                case SurfaceType.Water:
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 1f, Drag = 1f, Power = 1f, TopSpeed = 1f,
                        Rumble = 0f, RumbleRate = 0f, DriftEase = 1f,
                        Dust = new Color(0.75f, 0.90f, 1.00f), Label = "WATER"
                    };

                case SurfaceType.Cloud:
                    return new SurfaceProfile
                    {
                        Type = type, Grip = 1f, Drag = 1f, Power = 1f, TopSpeed = 1f,
                        Rumble = 0f, RumbleRate = 0f, DriftEase = 1f,
                        Dust = new Color(1f, 1f, 1f), Label = "SKY"
                    };

                default:
                    // Asphalt is the baseline every vehicle is tuned against.
                    return new SurfaceProfile
                    {
                        Type = SurfaceType.Asphalt, Grip = 1f, Drag = 1f, Power = 1f, TopSpeed = 1f,
                        Rumble = 0.008f, RumbleRate = 22f, DriftEase = 1f,
                        Dust = new Color(0.62f, 0.62f, 0.66f), Label = "ASPHALT"
                    };
            }
        }
    }
}
