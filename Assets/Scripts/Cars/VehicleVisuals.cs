using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Cartoon light aircraft — the "flying car" body used on sky levels.</summary>
    public static class PlaneVisualBuilder
    {
        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.5f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.35f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.85f, 0.7f);
            Material glass = MatFactory.Glass(Palette.Glass, 0.5f);

            var bodyRenderers = new List<MeshRenderer>();

            // ---- fuselage: tapered, not a plain capsule ------------------------------
            bodyRenderers.Add(Build.Part("Fuselage", PrimitiveType.Capsule, t,
                new Vector3(0f, 1.05f, 0.05f), new Vector3(1.05f, 1.85f, 1.05f), body,
                new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("TailBoom", PrimitiveType.Capsule, t,
                new Vector3(0f, 1.12f, -1.85f), new Vector3(0.62f, 0.95f, 0.62f), body,
                new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("Spine", PrimitiveType.Cube, t,
                new Vector3(0f, 1.52f, -0.85f), new Vector3(0.55f, 0.42f, 2.0f), body).GetComponent<MeshRenderer>());

            // Radial engine cowl + rounded nose.
            Build.Part("Cowl", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.05f, 2.05f), new Vector3(1.24f, 0.34f, 1.24f), trim,
                new Vector3(90f, 0f, 0f));
            Build.Part("CowlLip", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.05f, 2.38f), new Vector3(1.10f, 0.10f, 1.10f), chrome,
                new Vector3(90f, 0f, 0f));

            // Open cockpit: coaming ring and a wraparound screen, pilot visible inside.
            Build.Part("Coaming", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.52f, 0.30f), new Vector3(0.94f, 0.09f, 1.15f), trim);
            Build.Part("Windscreen", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.70f, 0.92f), new Vector3(0.70f, 0.44f, 0.40f), glass);
            Build.Part("Headrest", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.66f, -0.36f), new Vector3(0.46f, 0.40f, 0.34f), trim);

            // ---- wings: tapered, with dihedral, ailerons and wingtip lights -----------
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = Build.Empty("Wing_" + (side < 0 ? "L" : "R"), t,
                    new Vector3(side * 1.55f, 1.15f, 0.30f)).transform;
                wing.localRotation = Quaternion.Euler(0f, 0f, -side * 6f);   // dihedral

                bodyRenderers.Add(Build.Part("Panel", PrimitiveType.Cube, wing, Vector3.zero,
                    new Vector3(3.1f, 0.16f, 1.45f), body).GetComponent<MeshRenderer>());
                bodyRenderers.Add(Build.Part("Outer", PrimitiveType.Cube, wing,
                    new Vector3(side * 1.75f, 0.02f, 0.12f), new Vector3(0.9f, 0.13f, 1.05f), body,
                    new Vector3(0f, side * 6f, 0f)).GetComponent<MeshRenderer>());
                Build.Part("TipCap", PrimitiveType.Sphere, wing,
                    new Vector3(side * 2.18f, 0.02f, 0.12f), new Vector3(0.30f, 0.16f, 1.0f), trim);
                Build.Part("Aileron", PrimitiveType.Cube, wing,
                    new Vector3(side * 1.1f, -0.02f, -0.78f), new Vector3(1.7f, 0.09f, 0.36f), trim);
                Build.Part("NavLight", PrimitiveType.Sphere, wing,
                    new Vector3(side * 2.32f, 0.02f, 0.12f), new Vector3(0.20f, 0.20f, 0.20f),
                    MatFactory.Glow(side < 0 ? new Color(1f, 0.3f, 0.3f) : new Color(0.35f, 1f, 0.45f), 2.4f));
                // Strut down to the fuselage — reads instantly as "aeroplane".
                Build.Part("Strut", PrimitiveType.Cylinder, t,
                    new Vector3(side * 1.15f, 0.82f, 0.35f), new Vector3(0.07f, 0.36f, 0.07f), chrome,
                    new Vector3(0f, 0f, side * 22f));
            }

            // ---- tail: proper fin, rudder and tailplane -------------------------------
            bodyRenderers.Add(Build.Part("TailFin", PrimitiveType.Cube, t,
                new Vector3(0f, 1.92f, -2.35f), new Vector3(0.13f, 1.05f, 0.95f), body,
                new Vector3(-14f, 0f, 0f)).GetComponent<MeshRenderer>());
            Build.Part("Rudder", PrimitiveType.Cube, t,
                new Vector3(0f, 1.95f, -2.86f), new Vector3(0.11f, 0.85f, 0.42f), trim);
            bodyRenderers.Add(Build.Part("Tailplane", PrimitiveType.Cube, t,
                new Vector3(0f, 1.34f, -2.55f), new Vector3(2.35f, 0.11f, 0.78f), body).GetComponent<MeshRenderer>());
            Build.Part("Elevator", PrimitiveType.Cube, t,
                new Vector3(0f, 1.33f, -2.92f), new Vector3(2.2f, 0.09f, 0.30f), trim);

            // ---- spinner + three-blade propeller (spun by CarVisual) ------------------
            Build.Part("Spinner", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.05f, 2.52f), new Vector3(0.38f, 0.38f, 0.55f), chrome);
            var prop = Build.Empty("Propeller", t, new Vector3(0f, 1.05f, 2.60f));
            for (int blade = 0; blade < 3; blade++)
                Build.Part("Blade" + blade, PrimitiveType.Cube, prop.transform, Vector3.zero,
                    new Vector3(0.16f, 2.5f, 0.07f), trim, new Vector3(0f, 0f, blade * 60f));

            // ---- fixed undercarriage: spatted wheels, not skids -----------------------
            for (int side = -1; side <= 1; side += 2)
            {
                Build.Part("Leg", PrimitiveType.Cylinder, t,
                    new Vector3(side * 0.78f, 0.55f, 0.65f), new Vector3(0.11f, 0.45f, 0.11f), chrome,
                    new Vector3(0f, 0f, side * 12f));
                Build.Part("Spat", PrimitiveType.Sphere, t,
                    new Vector3(side * 0.86f, 0.24f, 0.65f), new Vector3(0.34f, 0.36f, 0.72f), trim);
                Build.Part("Wheel", PrimitiveType.Cylinder, t,
                    new Vector3(side * 0.86f, 0.18f, 0.65f), new Vector3(0.40f, 0.09f, 0.40f),
                    MatFactory.Solid(Palette.Tyre, 0.2f), new Vector3(0f, 0f, 90f));
            }
            Build.Part("TailWheel", PrimitiveType.Sphere, t,
                new Vector3(0f, 0.68f, -2.75f), new Vector3(0.20f, 0.20f, 0.20f),
                MatFactory.Solid(Palette.Tyre, 0.2f));

            visual.Propeller = prop.transform;
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.Wheels = new Transform[0];
            visual.FrontWheels = new Transform[0];
            visual.TailLights = new MeshRenderer[0];
            visual.BaseScale = Vector3.one;

            // Pilot, plus a trailing scarf wired into the existing antenna wobble.
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.18f, 0.30f),
                DriverStyle.For(bodyColor), DriverPose.Yoke, 0.92f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            var scarf = Build.Empty("Scarf", t, new Vector3(0f, 1.62f, 0.05f));
            var scarfMat = MatFactory.Solid(new Color(0.95f, 0.28f, 0.32f), 0.3f);
            Build.Part("Knot", PrimitiveType.Sphere, scarf.transform, Vector3.zero,
                new Vector3(0.26f, 0.20f, 0.22f), scarfMat);
            Build.Part("Tail1", PrimitiveType.Cube, scarf.transform, new Vector3(0f, -0.04f, -0.40f),
                new Vector3(0.20f, 0.08f, 0.60f), scarfMat);
            Build.Part("Tail2", PrimitiveType.Cube, scarf.transform, new Vector3(0.06f, -0.12f, -0.86f),
                new Vector3(0.16f, 0.07f, 0.42f), scarfMat, new Vector3(0f, 12f, 0f));
            Build.NoShadowRecursive(scarf);
            visual.Antenna = scarf.transform;
            return visual;
        }
    }

    /// <summary>Chunky cartoon speedboat for water levels.</summary>
    public static class BoatVisualBuilder
    {
        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.55f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.35f);
            Material deck = MatFactory.Solid(new Color(0.87f, 0.72f, 0.5f), 0.3f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.85f, 0.7f);
            Material glass = MatFactory.Glass(Palette.Glass, 0.5f);
            Material stripe = MatFactory.Solid(new Color(0.98f, 0.98f, 1f), 0.4f);

            var bodyRenderers = new List<MeshRenderer>();

            // ---- hull: V-bottom, pointed bow, flat transom ---------------------------
            bodyRenderers.Add(Build.Part("Hull", PrimitiveType.Cube, t,
                new Vector3(0f, 0.86f, -0.35f), new Vector3(1.90f, 0.72f, 3.30f), body).GetComponent<MeshRenderer>());
            // Two angled panels meeting under the keel make a real V-hull, not a floating box.
            Build.Part("Vee_L", PrimitiveType.Cube, t,
                new Vector3(-0.48f, 0.44f, -0.35f), new Vector3(1.15f, 0.22f, 3.25f), trim,
                new Vector3(0f, 0f, 34f));
            Build.Part("Vee_R", PrimitiveType.Cube, t,
                new Vector3(0.48f, 0.44f, -0.35f), new Vector3(1.15f, 0.22f, 3.25f), trim,
                new Vector3(0f, 0f, -34f));

            // Bow: two panels swept to a point, with a stem post.
            for (int side = -1; side <= 1; side += 2)
                bodyRenderers.Add(Build.Part("Bow_" + (side < 0 ? "L" : "R"), PrimitiveType.Cube, t,
                    new Vector3(side * 0.46f, 0.88f, 1.72f), new Vector3(1.0f, 0.70f, 1.75f), body,
                    new Vector3(0f, side * 26f, 0f)).GetComponent<MeshRenderer>());
            Build.Part("Stem", PrimitiveType.Capsule, t,
                new Vector3(0f, 0.92f, 2.42f), new Vector3(0.26f, 0.52f, 0.26f), trim,
                new Vector3(74f, 0f, 0f));
            Build.Part("Transom", PrimitiveType.Cube, t,
                new Vector3(0f, 0.92f, -2.02f), new Vector3(1.86f, 0.78f, 0.20f), trim);

            // Waterline stripe — sells "boat" instantly from the chase camera.
            Build.Part("Stripe_L", PrimitiveType.Cube, t,
                new Vector3(-0.96f, 0.62f, -0.35f), new Vector3(0.06f, 0.16f, 3.30f), stripe);
            Build.Part("Stripe_R", PrimitiveType.Cube, t,
                new Vector3(0.96f, 0.62f, -0.35f), new Vector3(0.06f, 0.16f, 3.30f), stripe);

            // Gunwale rim running right round the deck.
            Build.Part("Gunwale_L", PrimitiveType.Cube, t,
                new Vector3(-0.92f, 1.26f, -0.30f), new Vector3(0.16f, 0.16f, 3.40f), deck);
            Build.Part("Gunwale_R", PrimitiveType.Cube, t,
                new Vector3(0.92f, 1.26f, -0.30f), new Vector3(0.16f, 0.16f, 3.40f), deck);
            Build.Part("Gunwale_F", PrimitiveType.Cube, t,
                new Vector3(0f, 1.26f, 1.42f), new Vector3(1.60f, 0.16f, 0.16f), deck);

            // Planked deck, windscreen, helm console and a bench seat.
            Build.Part("Deck", PrimitiveType.Cube, t,
                new Vector3(0f, 1.20f, -0.30f), new Vector3(1.70f, 0.10f, 3.30f), deck);
            Build.Part("Windscreen", PrimitiveType.Cube, t,
                new Vector3(0f, 1.62f, 0.78f), new Vector3(1.25f, 0.46f, 0.07f), glass, new Vector3(-26f, 0f, 0f));
            Build.Part("ScreenFrame", PrimitiveType.Cube, t,
                new Vector3(0f, 1.40f, 0.80f), new Vector3(1.30f, 0.09f, 0.12f), chrome);
            bodyRenderers.Add(Build.Part("Console", PrimitiveType.Cube, t,
                new Vector3(0f, 1.46f, 0.36f), new Vector3(1.16f, 0.40f, 0.42f), body).GetComponent<MeshRenderer>());
            Build.Part("Bench", PrimitiveType.Cube, t,
                new Vector3(0f, 1.42f, -1.28f), new Vector3(1.32f, 0.34f, 0.58f), trim);

            // Cleats and a couple of fenders slung over the side.
            for (int side = -1; side <= 1; side += 2)
            {
                Build.Part("Cleat", PrimitiveType.Cube, t,
                    new Vector3(side * 0.92f, 1.38f, 1.05f), new Vector3(0.10f, 0.10f, 0.34f), chrome);
                Build.Part("Fender", PrimitiveType.Capsule, t,
                    new Vector3(side * 1.02f, 0.98f, -0.95f), new Vector3(0.24f, 0.28f, 0.24f),
                    MatFactory.Solid(new Color(0.92f, 0.92f, 0.88f), 0.3f));
            }

            // Outboard motor with a spinning prop, and the rudder blade.
            Build.Part("Motor", PrimitiveType.Cube, t,
                new Vector3(0f, 1.22f, -2.24f), new Vector3(0.58f, 0.82f, 0.46f), trim);
            Build.Part("MotorLeg", PrimitiveType.Cube, t,
                new Vector3(0f, 0.66f, -2.28f), new Vector3(0.24f, 0.60f, 0.28f), chrome);
            var boatProp = Build.Empty("Propeller", t, new Vector3(0f, 0.40f, -2.44f));
            Build.Part("Blade_V", PrimitiveType.Cube, boatProp.transform, Vector3.zero,
                new Vector3(0.08f, 0.52f, 0.06f), chrome);
            Build.Part("Blade_H", PrimitiveType.Cube, boatProp.transform, Vector3.zero,
                new Vector3(0.52f, 0.08f, 0.06f), chrome);
            visual.Propeller = boatProp.transform;
            Build.Part("Rudder", PrimitiveType.Cube, t,
                new Vector3(0f, 0.42f, -2.10f), new Vector3(0.10f, 0.55f, 0.42f), chrome);

            // Flag on the bow.
            var pole = Build.Empty("FlagPole", t, new Vector3(0f, 1.32f, 2.10f));
            Build.Part("Pole", PrimitiveType.Cylinder, pole.transform,
                new Vector3(0f, 0.4f, 0f), new Vector3(0.05f, 0.4f, 0.05f), chrome);
            Build.Part("Flag", PrimitiveType.Cube, pole.transform,
                new Vector3(0.22f, 0.65f, 0f), new Vector3(0.4f, 0.26f, 0.04f), MatFactory.Glow(Palette.Gold, 1.2f));

            visual.Antenna = pole.transform;   // reuses the antenna wobble for the flag
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.Wheels = new Transform[0];
            visual.FrontWheels = new Transform[0];
            visual.TailLights = new MeshRenderer[0];
            visual.BaseScale = Vector3.one;

            // Skipper at the helm, in a captain's cap.
            var helm = Build.Empty("SteeringWheel", t, new Vector3(0f, 1.62f, 0.40f)).transform;
            helm.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            Build.Part("Ring", PrimitiveType.Cylinder, helm, Vector3.zero,
                new Vector3(0.42f, 0.03f, 0.42f), chrome, new Vector3(90f, 0f, 0f));
            Build.Part("Spoke", PrimitiveType.Cube, helm, Vector3.zero,
                new Vector3(0.36f, 0.05f, 0.05f), chrome, new Vector3(90f, 0f, 0f));
            visual.SteeringWheel = helm;

            var style = DriverStyle.For(bodyColor);
            style.Cap = true;
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.30f, -0.16f),
                style, DriverPose.Helm, 1f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            return visual;
        }
    }

    /// <summary>
    /// Low, sharp racing hull — the fastest thing on the water. Where the tug boat is round and
    /// friendly, this one is all planing wedge, spray rails and a huge outboard.
    /// </summary>
    public static class SpeedboatVisualBuilder
    {
        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.75f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.45f), 0.5f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.9f, 0.75f);
            Material glass = MatFactory.Glass(Palette.Glass, 0.45f);
            Material stripe = MatFactory.Glow(Palette.Gold, 1.4f);

            var bodyRenderers = new List<MeshRenderer>();

            // Long wedge hull: narrow, pointed, sitting low.
            bodyRenderers.Add(Build.Part("Hull", PrimitiveType.Cube, t,
                new Vector3(0f, 0.72f, -0.2f), new Vector3(1.45f, 0.62f, 4.4f), body).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("Bow", PrimitiveType.Sphere, t,
                new Vector3(0f, 0.74f, 2.15f), new Vector3(1.30f, 0.58f, 2.1f), body).GetComponent<MeshRenderer>());
            Build.Part("VeeHull", PrimitiveType.Cube, t,
                new Vector3(0f, 0.40f, 0.1f), new Vector3(1.02f, 0.42f, 4.0f), trim, new Vector3(0f, 0f, 45f));
            Build.Part("Rail_L", PrimitiveType.Cube, t,
                new Vector3(-0.70f, 0.62f, 0.2f), new Vector3(0.18f, 0.09f, 3.8f), chrome, new Vector3(0f, 0f, 26f));
            Build.Part("Rail_R", PrimitiveType.Cube, t,
                new Vector3(0.70f, 0.62f, 0.2f), new Vector3(0.18f, 0.09f, 3.8f), chrome, new Vector3(0f, 0f, -26f));

            // Foredeck, racing stripe and a swept screen — no cabin, this is a cockpit boat.
            Build.Part("Deck", PrimitiveType.Cube, t,
                new Vector3(0f, 1.03f, 0.6f), new Vector3(1.32f, 0.10f, 3.1f), trim);
            Build.Part("Stripe", PrimitiveType.Cube, t,
                new Vector3(0f, 1.09f, 1.35f), new Vector3(0.26f, 0.04f, 1.9f), stripe);
            Build.Part("Screen", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.32f, 0.62f), new Vector3(0.88f, 0.36f, 0.34f), glass);
            bodyRenderers.Add(Build.Part("Coaming", PrimitiveType.Cube, t,
                new Vector3(0f, 1.14f, -0.75f), new Vector3(1.24f, 0.24f, 1.7f), body).GetComponent<MeshRenderer>());

            // Twin outboards with spinning props, and a tail fin.
            Build.Part("Outboard", PrimitiveType.Cube, t,
                new Vector3(0f, 1.00f, -2.45f), new Vector3(0.78f, 0.86f, 0.55f), trim);
            Build.Part("Fin", PrimitiveType.Cube, t,
                new Vector3(0f, 1.55f, -2.20f), new Vector3(0.10f, 0.70f, 0.70f), body);
            var prop = Build.Empty("Propeller", t, new Vector3(0f, 0.48f, -2.72f));
            Build.Part("Blade_V", PrimitiveType.Cube, prop.transform, Vector3.zero,
                new Vector3(0.09f, 0.60f, 0.06f), chrome);
            Build.Part("Blade_H", PrimitiveType.Cube, prop.transform, Vector3.zero,
                new Vector3(0.60f, 0.09f, 0.06f), chrome);
            visual.Propeller = prop.transform;

            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.Wheels = new Transform[0];
            visual.FrontWheels = new Transform[0];
            visual.TailLights = new MeshRenderer[0];
            visual.BaseScale = Vector3.one;

            var helm = Build.Empty("SteeringWheel", t, new Vector3(0f, 1.36f, 0.24f)).transform;
            helm.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            Build.Part("Ring", PrimitiveType.Cylinder, helm, Vector3.zero,
                new Vector3(0.36f, 0.03f, 0.36f), chrome, new Vector3(90f, 0f, 0f));
            Build.Part("Spoke", PrimitiveType.Cube, helm, Vector3.zero,
                new Vector3(0.30f, 0.05f, 0.05f), chrome, new Vector3(90f, 0f, 0f));
            visual.SteeringWheel = helm;

            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.06f, -0.34f),
                DriverStyle.For(bodyColor), DriverPose.Wheel, 0.95f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            return visual;
        }
    }
}
