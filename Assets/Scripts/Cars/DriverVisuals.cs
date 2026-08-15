using UnityEngine;

namespace CartoonRacer
{
    /// <summary>How the character is sitting — decides the torso lean and where the hands go.</summary>
    public enum DriverPose
    {
        Wheel,       // upright in a car, hands on the wheel
        Handlebars,  // hunched forward over a motorbike
        Yoke,        // leaning back in a cockpit
        Helm         // standing at a boat's helm
    }

    /// <summary>The colours one character is wearing. Derived from the vehicle's paint.</summary>
    public struct DriverStyle
    {
        public Color Skin;
        public Color Suit;
        public Color Helmet;
        public Color Glove;
        public bool Cap;      // captain's cap instead of a crash helmet

        public static readonly Color[] SkinTones =
        {
            new Color(0.99f, 0.84f, 0.69f),
            new Color(0.87f, 0.66f, 0.48f),
            new Color(0.68f, 0.47f, 0.32f),
            new Color(0.48f, 0.32f, 0.22f),
            new Color(0.36f, 0.24f, 0.17f)
        };

        public static DriverStyle For(Color bodyColor, int seed = 0)
        {
            return new DriverStyle
            {
                Skin = SkinTones[Mathf.Abs(seed) % SkinTones.Length],
                Suit = Palette.Darker(bodyColor, 0.42f),
                Helmet = bodyColor,
                Glove = new Color(0.96f, 0.96f, 0.98f),
                Cap = false
            };
        }
    }

    /// <summary>
    /// The little cartoon racer that sits in every vehicle: big round helmet, goggles, stubby
    /// arms reaching for the controls. Deliberately chunky so it reads from the chase camera.
    /// Driver parts are kept OUT of CarVisual.BodyRenderers so repainting or ghosting the
    /// vehicle never turns the character's face into bodywork.
    /// </summary>
    public static class DriverVisualBuilder
    {
        /// <summary>Builds a driver under <paramref name="parent"/> and reports its animated bits.</summary>
        public static Transform Create(Transform parent, Vector3 seatPos, DriverStyle style,
                                       DriverPose pose, float scale, out Transform head,
                                       out Transform[] arms, string name = "Driver")
        {
            var root = Build.Empty(name, parent, seatPos).transform;
            root.localScale = Vector3.one * scale;

            Material skin = MatFactory.Solid(style.Skin, 0.25f);
            Material suit = MatFactory.Solid(style.Suit, 0.4f);
            Material helmet = MatFactory.Solid(style.Helmet, 0.55f);
            Material glove = MatFactory.Solid(style.Glove, 0.3f);
            Material dark = MatFactory.Solid(new Color(0.16f, 0.16f, 0.20f), 0.4f);
            Material lens = MatFactory.Glass(new Color(0.55f, 0.85f, 1f), 0.45f);

            float torsoLean, armPitch, armReach, armLift;
            switch (pose)
            {
                case DriverPose.Handlebars: torsoLean = 34f; armPitch = 58f; armReach = 0.52f; armLift = 0.02f; break;
                case DriverPose.Yoke:       torsoLean = -6f; armPitch = 68f; armReach = 0.40f; armLift = -0.04f; break;
                case DriverPose.Helm:       torsoLean = 4f;  armPitch = 62f; armReach = 0.44f; armLift = 0.06f; break;
                default:                    torsoLean = 12f; armPitch = 64f; armReach = 0.46f; armLift = 0.00f; break;
            }

            // Body: a capsule torso leaning into the job.
            Build.Part("Torso", PrimitiveType.Capsule, root, new Vector3(0f, 0.30f, 0f),
                new Vector3(0.46f, 0.34f, 0.42f), suit, new Vector3(torsoLean, 0f, 0f));
            Build.Part("Shoulders", PrimitiveType.Sphere, root, new Vector3(0f, 0.50f, 0.02f),
                new Vector3(0.54f, 0.34f, 0.44f), suit);

            // Head assembly rides its own pivot so it can turn into the corners.
            var headPivot = Build.Empty("Head", root, new Vector3(0f, 0.70f, 0.03f)).transform;
            Build.Part("Face", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0f, 0.02f),
                new Vector3(0.34f, 0.36f, 0.34f), skin);
            if (style.Cap)
            {
                Build.Part("Cap", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.16f, 0f),
                    new Vector3(0.40f, 0.09f, 0.40f), helmet);
                Build.Part("Peak", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.11f, 0.22f),
                    new Vector3(0.34f, 0.05f, 0.20f), helmet);
            }
            else
            {
                Build.Part("Helmet", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.06f, 0f),
                    new Vector3(0.46f, 0.44f, 0.46f), helmet);
                Build.Part("Stripe", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.24f, 0f),
                    new Vector3(0.08f, 0.10f, 0.44f), glove);
                Build.Part("Goggles", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.07f, 0.19f),
                    new Vector3(0.36f, 0.11f, 0.10f), dark);
                Build.Part("Lens_L", PrimitiveType.Sphere, headPivot, new Vector3(-0.10f, 0.07f, 0.23f),
                    new Vector3(0.13f, 0.11f, 0.05f), lens);
                Build.Part("Lens_R", PrimitiveType.Sphere, headPivot, new Vector3(0.10f, 0.07f, 0.23f),
                    new Vector3(0.13f, 0.11f, 0.05f), lens);
            }

            // Arms on their own pivots so they can sway with the steering.
            var armL = Build.Empty("Arm_L", root, new Vector3(-0.26f, 0.46f, 0.04f)).transform;
            var armR = Build.Empty("Arm_R", root, new Vector3(0.26f, 0.46f, 0.04f)).transform;
            armL.localRotation = Quaternion.Euler(armPitch, 0f, 14f);
            armR.localRotation = Quaternion.Euler(armPitch, 0f, -14f);
            BuildArm(armL, armReach, armLift, suit, glove);
            BuildArm(armR, armReach, armLift, suit, glove);

            head = headPivot;
            arms = new[] { armL, armR };
            Build.NoShadowRecursive(root.gameObject);
            return root;
        }

        static void BuildArm(Transform pivot, float reach, float lift, Material suit, Material glove)
        {
            Build.Part("Upper", PrimitiveType.Capsule, pivot, new Vector3(0f, 0f, reach * 0.45f),
                new Vector3(0.15f, reach * 0.55f, 0.15f), suit, new Vector3(90f, 0f, 0f));
            Build.Part("Glove", PrimitiveType.Sphere, pivot, new Vector3(0f, lift, reach),
                new Vector3(0.19f, 0.19f, 0.19f), glove);
        }
    }
}
