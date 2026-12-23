using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>Shared mesh-assembly helpers for crafted non-car vehicle builders.</summary>
    internal static class VehicleKitUtil
    {
        public static GameObject AddMeshPart(string name, Transform parent, Mesh mesh, Material mat,
                                             Vector3 localPos, Vector3 euler, bool castShadow)
        {
            var go = Build.MeshObject(name, parent, mesh, mat, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
                mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static GameObject AddBodyPart(string name, Transform parent, List<MeshRenderer> bodyRenderers,
                                             Mesh mesh, Material bodyMat, Vector3 localPos, Vector3 euler,
                                             bool castShadow)
        {
            var go = AddMeshPart(name, parent, mesh, bodyMat, localPos, euler, castShadow);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) bodyRenderers.Add(mr);
            return go;
        }

        public static Transform BuildSteeringWheel(Transform parent, Vector3 pos, float tiltX, float scale,
                                                   Material rimMat, Material spokeMat)
        {
            var pivot = Build.Empty("SteeringWheel", parent, pos).transform;
            pivot.localRotation = Quaternion.Euler(tiltX, 0f, 0f);
            pivot.localScale = Vector3.one * scale;

            Mesh ring = MeshKit.GetOrCreateShared("VehSteeringRing", () => MeshKit.TorusRing(0.19f, 0.026f, 12));
            Mesh spoke = MeshKit.GetOrCreateShared("VehSteeringSpoke", () => MeshKit.Box(new Vector3(0.34f, 0.038f, 0.034f)));
            Mesh hub = MeshKit.GetOrCreateShared("VehSteeringHub", () => MeshKit.Disc(0.055f, 0.045f, 12));

            // Rotate X-axis Lathe parts by -90° Y so their spin axis aligns with pivot +Z.
            AddMeshPart("Rim", pivot, ring, rimMat, Vector3.zero, new Vector3(0f, -90f, 0f), false);
            AddMeshPart("Spoke", pivot, spoke, spokeMat, Vector3.zero, Vector3.zero, false);
            AddMeshPart("Hub", pivot, hub, spokeMat, Vector3.zero, new Vector3(0f, -90f, 0f), false);
            return pivot;
        }

        public static Transform BuildWhipAerial(Transform parent, Vector3 basePos, float height,
                                                Material rodMat, Material tipMat)
        {
            var pivot = Build.Empty("Aerial", parent, basePos).transform;
            Mesh rod = MeshKit.GetOrCreateShared("VehWhipRod", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0.5f, -0.05f),
                new Vector3(0f, 1.0f, -0.12f)
            }, 0.015f, 6, true));
            Mesh ball = MeshKit.GetOrCreateShared("VehWhipBall", () => MeshKit.Sphere(0.042f, 8));

            var rodGo = AddMeshPart("Rod", pivot, rod, rodMat, Vector3.zero, Vector3.zero, false);
            rodGo.transform.localScale = new Vector3(1f, height, 1f);
            AddMeshPart("Tip", pivot, ball, tipMat, new Vector3(0f, height, -0.12f * height), Vector3.zero, false);
            return pivot;
        }
    }

    /// <summary>Cartoon light aircraft — the "flying car" body used on sky levels.</summary>
    public static class PlaneVisualBuilder
    {
        public const float StuntplanePropDiscRadius = 0.90f;
        public const float StuntplanePropDiscSwapSpeed = 14f;
        public const float StuntplaneAileronMaxDeg = 18f;
        public const float StuntplaneRudderMaxDeg = 24f;
        public const float StuntplaneElevatorMaxDeg = 20f;
        public const float StuntplaneStickRollMaxDeg = 16f;
        public const float StuntplaneStickPitchMaxDeg = 14f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            if (LookSettings.Current != LookTier.Classic)
                return CreateCrafted(parent, bodyColor, name);
            return CreateClassic(parent, bodyColor, name);
        }

        static CarVisual CreateClassic(Transform parent, Color bodyColor, string name)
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

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name)
        {
            CarVisual stuntplane = CreateCraftedStuntplane(parent, bodyColor, name);
            if (stuntplane != null)
                return stuntplane;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.PaintSmoothness = 0.80f;
            visual.PaintMetallic = 0.12f;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.80f, 0.12f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.44f), 0.45f, 0.08f);
            Material cream = MatFactory.Solid(new Color(0.97f, 0.95f, 0.89f), 0.78f, 0.06f);
            Material dark = MatFactory.Solid(new Color(0.14f, 0.15f, 0.19f), 0.28f, 0.10f);
            Material metal = MatFactory.Solid(new Color(0.56f, 0.58f, 0.64f), 0.72f, 0.72f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.90f, 1.00f);
            Material tyre = MatFactory.Solid(Palette.Tyre, 0.18f, 0f);
            Material glass = MatFactory.Glass(new Color(0.24f, 0.44f, 0.64f), 0.42f);
            Material gold = MatFactory.Solid(Palette.Gold, 0.76f, 0.35f);
            Material navRed = MatFactory.Glow(new Color(1f, 0.22f, 0.20f), 2.6f);
            Material navGreen = MatFactory.Glow(new Color(0.22f, 1f, 0.38f), 2.6f);

            var bodyRenderers = new List<MeshRenderer>(16);

            // ---- 1. Lofted teardrop racing fuselage -----------------------------------------
            Mesh fuselageMesh = MeshKit.GetOrCreateShared("Plane_Fuselage", () => MeshKit.Loft(new[]
            {
                new LoftSection(-2.58f, 0.11f, 0.09f, 1.06f, 1.38f, 0.08f),
                new LoftSection(-1.90f, 0.23f, 0.20f, 0.95f, 1.44f, 0.16f),
                new LoftSection(-1.10f, 0.40f, 0.36f, 0.80f, 1.50f, 0.28f),
                new LoftSection(-0.30f, 0.56f, 0.52f, 0.64f, 1.56f, 0.38f),
                new LoftSection( 0.45f, 0.64f, 0.58f, 0.56f, 1.58f, 0.44f),
                new LoftSection( 1.25f, 0.64f, 0.60f, 0.58f, 1.56f, 0.46f),
                new LoftSection( 1.88f, 0.58f, 0.56f, 0.66f, 1.50f, 0.42f),
                new LoftSection( 2.18f, 0.48f, 0.48f, 0.74f, 1.44f, 0.35f)
            }, 5, 0.08f, 0.08f, 2));
            VehicleKitUtil.AddBodyPart("Fuselage", t, bodyRenderers, fuselageMesh, body, Vector3.zero, Vector3.zero, true);

            // Nose cowling lip ring, dark radial baffle recess & chin oil-cooler scoop.
            Mesh cowlRing = MeshKit.GetOrCreateShared("Plane_CowlRing", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.08f, 0.42f),
                new Vector2( 0.00f, 0.48f),
                new Vector2( 0.08f, 0.46f),
                new Vector2( 0.10f, 0.35f),
                new Vector2( 0.02f, 0.34f)
            }, 20));
            Mesh cowlBaffle = MeshKit.GetOrCreateShared("Plane_CowlBaffle", () => MeshKit.Disc(0.36f, 0.04f, 16));
            Mesh chinScoop = MeshKit.GetOrCreateShared("Plane_ChinScoop", () => MeshKit.Loft(new[]
            {
                new LoftSection(1.08f, 0.14f, 0.18f, 0.52f, 0.66f, 0.06f),
                new LoftSection(1.62f, 0.21f, 0.23f, 0.44f, 0.66f, 0.07f),
                new LoftSection(1.96f, 0.19f, 0.20f, 0.47f, 0.66f, 0.06f)
            }, 4, 0.06f, 0.03f, 1));
            Mesh chinMouth = MeshKit.GetOrCreateShared("Plane_ChinMouth", () => MeshKit.Box(new Vector3(0.30f, 0.11f, 0.05f)));

            VehicleKitUtil.AddMeshPart("CowlRing", t, cowlRing, chrome, new Vector3(0f, 1.09f, 2.20f), new Vector3(0f, -90f, 0f), false);
            VehicleKitUtil.AddMeshPart("CowlBaffle", t, cowlBaffle, dark, new Vector3(0f, 1.09f, 2.20f), new Vector3(0f, -90f, 0f), false);
            VehicleKitUtil.AddBodyPart("ChinScoop", t, bodyRenderers, chinScoop, body, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("ChinMouth", t, chinMouth, dark, new Vector3(0f, 0.56f, 1.98f), Vector3.zero, false);

            // ---- 2. Exhaust stubs along both sides of the nose cowling ----------------------
            Mesh stubMesh = MeshKit.GetOrCreateShared("Plane_ExhaustStub", () => MeshKit.ExhaustTip(0.048f, 0.24f, 8));
            float[] stubZ = { 1.66f, 1.42f, 1.18f };
            for (int side = -1; side <= 1; side += 2)
            {
                float yaw = side > 0 ? 38f : 142f;
                string tag = side < 0 ? "L" : "R";
                for (int idx = 0; idx < stubZ.Length; idx++)
                {
                    VehicleKitUtil.AddMeshPart("Exhaust_" + tag + idx, t, stubMesh, metal,
                        new Vector3(side * 0.57f, 0.90f, stubZ[idx]), new Vector3(0f, yaw, -12f), false);
                }
            }

            // ---- 3. Tapered airfoil wings with slight dihedral & rounded tips ---------------
            Mesh wingR = MeshKit.GetOrCreateShared("Plane_WingR", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(0.42f, 0.94f, 0.48f, 1.54f, 0.25f, 0.042f),
                new WingStation(1.52f, 1.06f, 0.44f, 1.18f, 0.18f, 0.032f),
                new WingStation(2.68f, 1.18f, 0.36f, 0.72f, 0.11f, 0.018f)
            }, 14, 0f, 0.16f, 2));
            Mesh wingL = MeshKit.GetOrCreateShared("Plane_WingL", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(-2.68f, 1.18f, 0.36f, 0.72f, 0.11f, 0.018f),
                new WingStation(-1.52f, 1.06f, 0.44f, 1.18f, 0.18f, 0.032f),
                new WingStation(-0.42f, 0.94f, 0.48f, 1.54f, 0.25f, 0.042f)
            }, 14, 0.16f, 0f, 2));
            VehicleKitUtil.AddBodyPart("Wing_R", t, bodyRenderers, wingR, body, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddBodyPart("Wing_L", t, bodyRenderers, wingL, body, Vector3.zero, Vector3.zero, true);

            // Wingtip trim bands, aileron strips & glowing navigation lights.
            Mesh aileronMesh = MeshKit.GetOrCreateShared("Plane_Aileron",
                () => MeshKit.RoundedBox(new Vector3(1.18f, 0.055f, 0.20f), 0.02f, 1));
            Mesh navLens = MeshKit.GetOrCreateShared("Plane_NavLight", () => MeshKit.Sphere(0.072f, 8));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("Aileron_" + tag, t, aileronMesh, trim,
                    new Vector3(side * 1.72f, 1.08f, -0.08f), new Vector3(0f, -side * 5f, side * 5.8f), false);
                VehicleKitUtil.AddMeshPart("NavLight_" + tag, t, navLens, side < 0 ? navRed : navGreen,
                    new Vector3(side * 2.82f, 1.18f, 0.44f), Vector3.zero, false);
            }

            // ---- 4. Tailplane & swept vertical fin ------------------------------------------
            Mesh tailplaneMesh = MeshKit.GetOrCreateShared("Plane_Tailplane", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(-1.22f, 1.24f, -2.36f, 0.44f, 0.08f),
                new WingStation( 0.00f, 1.24f, -2.22f, 0.78f, 0.13f),
                new WingStation( 1.22f, 1.24f, -2.36f, 0.44f, 0.08f)
            }, 12, 0.08f, 0.08f, 2));
            VehicleKitUtil.AddBodyPart("Tailplane", t, bodyRenderers, tailplaneMesh, body, Vector3.zero, Vector3.zero, true);

            Mesh elevatorMesh = MeshKit.GetOrCreateShared("Plane_Elevator",
                () => MeshKit.RoundedBox(new Vector3(1.96f, 0.048f, 0.15f), 0.018f, 1));
            VehicleKitUtil.AddMeshPart("Elevator", t, elevatorMesh, trim, new Vector3(0f, 1.24f, -2.58f), Vector3.zero, false);

            Mesh finMesh = MeshKit.GetOrCreateShared("Plane_TailFin", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(0.00f, 0f,  0.04f, 1.02f, 0.15f),
                new WingStation(0.54f, 0f, -0.10f, 0.76f, 0.12f),
                new WingStation(1.02f, 0f, -0.24f, 0.48f, 0.08f)
            }, 12, 0f, 0.10f, 2));
            VehicleKitUtil.AddBodyPart("TailFin", t, bodyRenderers, finMesh, body,
                new Vector3(0f, 1.22f, -2.22f), new Vector3(0f, 0f, 90f), true);

            Mesh rudderMesh = MeshKit.GetOrCreateShared("Plane_Rudder",
                () => MeshKit.RoundedBox(new Vector3(0.068f, 0.88f, 0.22f), 0.024f, 1));
            VehicleKitUtil.AddMeshPart("Rudder", t, rudderMesh, trim,
                new Vector3(0f, 1.76f, -2.64f), new Vector3(-12f, 0f, 0f), false);

            // ---- 5. Racing stripes & plain number roundels (NO numbers) ---------------------
            Mesh noseStripe = MeshKit.GetOrCreateShared("Plane_NoseStripe", () => MeshKit.Stripe(new[]
            {
                new Vector2(0.76f, 1.592f),
                new Vector2(1.25f, 1.576f),
                new Vector2(1.88f, 1.516f),
                new Vector2(2.14f, 1.460f)
            }, 0f, 0.115f, 0.016f));
            Mesh spineStripe = MeshKit.GetOrCreateShared("Plane_SpineStripe", () => MeshKit.Stripe(new[]
            {
                new Vector2(-1.82f, 1.460f),
                new Vector2(-1.10f, 1.516f),
                new Vector2(-0.62f, 1.552f)
            }, 0f, 0.085f, 0.016f));
            VehicleKitUtil.AddMeshPart("Stripe_Nose", t, noseStripe, cream, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Stripe_Spine", t, spineStripe, cream, Vector3.zero, Vector3.zero, false);

            // Plain circular roundel discs (cream centre + slim darker border ring, zero text/numbers).
            Mesh roundelRing = MeshKit.GetOrCreateShared("Plane_RoundelRing", () => MeshKit.Disc(0.255f, 0.016f, 16));
            Mesh roundelDisc = MeshKit.GetOrCreateShared("Plane_RoundelDisc", () => MeshKit.Disc(0.225f, 0.022f, 16));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                // Fuselage flank roundels (yawed to follow the aft fuselage taper).
                Vector3 fusePos = new Vector3(side * 0.422f, 1.15f, -0.98f);
                Vector3 fuseRot = new Vector3(0f, side * 11f, 0f);
                VehicleKitUtil.AddMeshPart("RoundelRing_" + tag, t, roundelRing, trim, fusePos, fuseRot, false);
                VehicleKitUtil.AddMeshPart("RoundelDisc_" + tag, t, roundelDisc, cream,
                    fusePos + new Vector3(side * 0.006f, 0f, 0f), fuseRot, false);

                // Upper wing plain roundels (tilted to match the 5.8° wing dihedral).
                Vector3 wingPos = new Vector3(side * 1.66f, 1.192f, 0.44f);
                Vector3 wingRot = new Vector3(0f, 0f, 90f + side * 5.8f);
                VehicleKitUtil.AddMeshPart("WingRoundelRing_" + tag, t, roundelRing, trim, wingPos, wingRot, false);
                VehicleKitUtil.AddMeshPart("WingRoundelDisc_" + tag, t, roundelDisc, cream,
                    wingPos + new Vector3(0f, 0.006f, 0f), wingRot, false);
            }

            // ---- 6. Cockpit, pilot & smooth teardrop bubble canopy --------------------------
            Mesh coamingMesh = MeshKit.GetOrCreateShared("Plane_Coaming", () => MeshKit.Loft(new[]
            {
                new LoftSection(-0.48f, 0.34f, 0.32f, 1.46f, 1.56f, 0.06f),
                new LoftSection( 0.14f, 0.46f, 0.44f, 1.48f, 1.58f, 0.07f),
                new LoftSection( 0.72f, 0.36f, 0.34f, 1.46f, 1.56f, 0.06f)
            }, 4, 0.05f, 0.05f, 1));
            VehicleKitUtil.AddMeshPart("Coaming", t, coamingMesh, dark, Vector3.zero, Vector3.zero, false);

            Mesh seatBackMesh = MeshKit.GetOrCreateShared("Plane_SeatBack",
                () => MeshKit.RoundedBox(new Vector3(0.42f, 0.38f, 0.12f), 0.04f, 1));
            VehicleKitUtil.AddMeshPart("SeatBack", t, seatBackMesh, trim,
                new Vector3(0f, 1.50f, -0.22f), new Vector3(-12f, 0f, 0f), false);

            // Pilot sits cleanly inside the translucent bubble canopy.
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.12f, 0.14f),
                DriverStyle.For(bodyColor), DriverPose.Yoke, 0.82f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            Mesh canopyGlass = MeshKit.GetOrCreateShared("Plane_CanopyGlass", () => MeshKit.ArchLoft(new[]
            {
                new ArchSection(-0.46f, 0.32f, 1.48f, 1.84f, 0.92f),
                new ArchSection( 0.02f, 0.44f, 1.52f, 2.04f, 0.88f),
                new ArchSection( 0.42f, 0.42f, 1.52f, 2.00f, 0.88f),
                new ArchSection( 0.66f, 0.34f, 1.50f, 1.80f, 0.92f)
            }, 14, 0.24f, 0.20f, 2, false));
            VehicleKitUtil.AddMeshPart("BubbleCanopy", t, canopyGlass, glass, Vector3.zero, Vector3.zero, false);

            // Twin slender arched canopy frame bows (front windscreen bow & rear rollover bow).
            Mesh frontBow = MeshKit.GetOrCreateShared("Plane_CanopyBowF", () => BuildCanopyBow(0.42f, 1.52f, 2.01f, 0.44f, 0.024f));
            Mesh rearBow = MeshKit.GetOrCreateShared("Plane_CanopyBowR", () => BuildCanopyBow(0.41f, 1.51f, 1.98f, -0.14f, 0.024f));
            VehicleKitUtil.AddMeshPart("CanopyBow_F", t, frontBow, trim, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("CanopyBow_R", t, rearBow, trim, Vector3.zero, Vector3.zero, false);

            // ---- 7. Spinning 3-blade propeller + spinner cone (visual.Propeller) ------------
            var prop = Build.Empty("Propeller", t, new Vector3(0f, 1.09f, 2.26f));
            Mesh spinnerMesh = MeshKit.GetOrCreateShared("Plane_Spinner", () => MeshKit.Cone(0.28f, 0.50f, 16));
            Mesh spinnerBase = MeshKit.GetOrCreateShared("Plane_SpinnerBase", () => MeshKit.Disc(0.29f, 0.04f, 16));
            Mesh propBlade = MeshKit.GetOrCreateShared("Plane_PropBlade", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(0.14f, 0f, 0f, 0.14f, 0.055f, 0f, 64f),
                new WingStation(0.48f, 0f, 0f, 0.25f, 0.048f, 0f, 70f),
                new WingStation(0.92f, 0f, 0f, 0.20f, 0.036f, 0f, 75f),
                new WingStation(1.14f, 0f, 0f, 0.12f, 0.024f, 0f, 78f)
            }, 10, 0f, 0.05f, 1));
            Mesh propTipBand = MeshKit.GetOrCreateShared("Plane_PropTip",
                () => MeshKit.RoundedBox(new Vector3(0.13f, 0.15f, 0.034f), 0.012f, 1));

            VehicleKitUtil.AddMeshPart("SpinnerBase", prop.transform, spinnerBase, chrome,
                new Vector3(0f, 0f, 0.01f), new Vector3(0f, -90f, 0f), false);
            VehicleKitUtil.AddMeshPart("SpinnerCone", prop.transform, spinnerMesh, cream,
                new Vector3(0f, 0f, 0.02f), new Vector3(0f, -90f, 0f), true);
            for (int blade = 0; blade < 3; blade++)
            {
                var bladePivot = Build.Empty("Blade_" + blade, prop.transform, new Vector3(0f, 0f, 0.12f)).transform;
                bladePivot.localRotation = Quaternion.Euler(0f, 0f, blade * 120f);
                VehicleKitUtil.AddMeshPart("Airfoil", bladePivot, propBlade, dark, Vector3.zero, Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("TipBand", bladePivot, propTipBand, gold,
                    new Vector3(1.06f, 0f, 0f), new Vector3(-14f, 0f, 0f), false);
            }

            // ---- 8. Streamlined landing gear & sculpted wheel spats -------------------------
            Mesh gearStrut = MeshKit.GetOrCreateShared("Plane_GearStrut", () => MeshKit.EllipticalTube(new[]
            {
                new Vector3(0f, 0.72f, 0.62f),
                new Vector3(0.46f, 0.28f, 0.68f)
            }, 0.042f, 0.095f, 8, true));
            Mesh gearStrutL = MeshKit.GetOrCreateShared("Plane_GearStrutL", () => MeshKit.EllipticalTube(new[]
            {
                new Vector3(0f, 0.72f, 0.62f),
                new Vector3(-0.46f, 0.28f, 0.68f)
            }, 0.042f, 0.095f, 8, true));
            Mesh spatMesh = MeshKit.GetOrCreateShared("Plane_WheelSpat", () => MeshKit.Loft(new[]
            {
                new LoftSection(-0.46f, 0.055f, 0.045f, 0.22f, 0.34f, 0.035f),
                new LoftSection(-0.16f, 0.165f, 0.150f, 0.15f, 0.45f, 0.11f),
                new LoftSection( 0.10f, 0.180f, 0.165f, 0.14f, 0.46f, 0.13f),
                new LoftSection( 0.36f, 0.130f, 0.120f, 0.18f, 0.40f, 0.09f)
            }, 4, 0.06f, 0.09f, 2));
            Mesh mainWheelTyre = MeshKit.GetOrCreateShared("Plane_MainTyre", () => MeshKit.Tyre(0.21f, -0.075f, 0.075f, 14));
            Mesh spatFlash = MeshKit.GetOrCreateShared("Plane_SpatFlash",
                () => MeshKit.RoundedBox(new Vector3(0.025f, 0.055f, 0.56f), 0.01f, 1));

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("GearStrut_" + tag, t, side < 0 ? gearStrutL : gearStrut, metal,
                    new Vector3(side * 0.42f, 0f, 0f), Vector3.zero, false);
                VehicleKitUtil.AddBodyPart("WheelSpat_" + tag, t, bodyRenderers, spatMesh, body,
                    new Vector3(side * 0.88f, 0f, 0.68f), Vector3.zero, true);
                VehicleKitUtil.AddMeshPart("SpatFlash_" + tag, t, spatFlash, cream,
                    new Vector3(side * 1.055f, 0.30f, 0.66f), Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("MainWheel_" + tag, t, mainWheelTyre, tyre,
                    new Vector3(side * 0.88f, 0.21f, 0.68f), Vector3.zero, false);
            }

            // Small tailwheel strut & tyre.
            Mesh tailStrut = MeshKit.GetOrCreateShared("Plane_TailStrut", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 1.06f, -2.44f),
                new Vector3(0f, 0.78f, -2.54f)
            }, 0.026f, 6, true));
            Mesh tailTyre = MeshKit.GetOrCreateShared("Plane_TailTyre", () => MeshKit.Tyre(0.11f, -0.045f, 0.045f, 12));
            VehicleKitUtil.AddMeshPart("TailStrut", t, tailStrut, metal, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("TailWheel", t, tailTyre, tyre, new Vector3(0f, 0.76f, -2.54f), Vector3.zero, false);

            visual.Propeller = prop.transform;
            visual.Antenna = VehicleKitUtil.BuildWhipAerial(t, new Vector3(0f, 1.48f, -1.08f), 0.38f, dark, chrome);
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.Wheels = new Transform[0];
            visual.FrontWheels = new Transform[0];
            visual.TailLights = new MeshRenderer[0];
            return visual;
        }

        static CarVisual CreateCraftedStuntplane(Transform parent, Color bodyColor, string name)
        {
            bool hi = DriverVisualBuilder.NextRiderHi;
            CraftedAsset asset = MachineKit.LoadMachine("stuntplane", hi);
            if (asset == null)
                return null;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            var t = root.transform;

            MachineInstance built = MachineKit.Build(asset, t, bodyColor, hi);
            if (built == null)
            {
                Build.SafeDestroy(root);
                return null;
            }

            Transform propNode = built.Node("prop");
            Transform ailL = built.Node("ailL");
            Transform ailR = built.Node("ailR");
            Transform rudder = built.Node("rudder");
            Transform elevator = built.Node("elevator");
            Transform stick = built.Node("stick");

            MachineKit.BindVisualRenderers(visual, built, "stuntplane", bodyColor, hi);

            visual.Propeller = propNode;
            if (propNode != null)
            {
                visual.PropSolidRenderers = MachineKit.RenderersOnNode(built, propNode);
                Mesh discMesh = MeshKit.GetOrCreateShared("CraftedPropBlurDisc",
                    () => BuildPropBlurDiscMesh(StuntplanePropDiscRadius, 24));
                Material discMat = MatFactory.TransparentSurface(
                    null, new Color(0.95f, 0.97f, 1.00f, 0.28f), false, true, 0, 0.5f, 1.4f);
                var discGo = VehicleKitUtil.AddMeshPart("PropBlurDisc", propNode, discMesh, discMat,
                    Vector3.zero, Vector3.zero, false);
                var discMr = discGo.GetComponent<MeshRenderer>();
                if (discMr != null) discMr.receiveShadows = false;
                discGo.SetActive(false);
                visual.PropBlurDisc = discGo;
                visual.PropDiscSwapSpeed = StuntplanePropDiscSwapSpeed;
            }

            visual.AileronLeft = ailL;
            visual.AileronRight = ailR;
            visual.AileronMaxDeg = StuntplaneAileronMaxDeg;
            visual.Rudder = rudder;
            visual.RudderMaxDeg = StuntplaneRudderMaxDeg;
            visual.Elevator = elevator;
            visual.ElevatorMaxDeg = StuntplaneElevatorMaxDeg;
            visual.ControlStick = stick;
            visual.StickRollMaxDeg = StuntplaneStickRollMaxDeg;
            visual.StickPitchMaxDeg = StuntplaneStickPitchMaxDeg;
            visual.Wheels = System.Array.Empty<Transform>();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.CacheCraftedRestPose();

            // Right hand grips the top of the moving control stick; left hand rests on the throttle.
            Transform stickParent = stick != null ? stick : t;
            Vector3 stickGripPos = stick != null
                ? DriverVisualBuilder.PlaneStickGripLocal
                : new Vector3(0f, 1.16f, 0.04f);
            var stickGripR = Build.Empty("StickGrip_R", stickParent, stickGripPos).transform;
            stickGripR.localRotation = Quaternion.Euler(-12f, 0f, -90f);

            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Plane;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(
                t, DriverVisualBuilder.PlaneHipsPos, DriverStyle.For(bodyColor), DriverPose.Yoke,
                0.85f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
                visual.Rider.Seat(DriverVisualBuilder.SeatForStuntplane(t, stickGripR));

            return visual;
        }

        static Mesh BuildPropBlurDiscMesh(float radius, int segments)
        {
            // Concentric radial rings in XY facing +Z (rendered double-sided):
            // faint hub -> mid-blade blur -> subtle tip highlight -> soft outer feather.
            float[] ringR = { 0.14f * radius, 0.78f * radius, 0.92f * radius, radius };
            Color32[] ringCol =
            {
                new Color32(230, 236, 245, 70),
                new Color32(228, 235, 245, 195),
                new Color32(255, 238, 175, 220),
                new Color32(240, 244, 252, 0)
            };

            int ringCount = ringR.Length;
            int vertCount = 1 + ringCount * segments;
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var cols = new Color32[vertCount];
            var uvs = new Vector2[vertCount];

            verts[0] = Vector3.zero;
            norms[0] = Vector3.forward;
            cols[0] = new Color32(225, 232, 242, 45);
            uvs[0] = new Vector2(0.5f, 0.5f);

            int v = 1;
            for (int r = 0; r < ringCount; r++)
            {
                float rad = ringR[r];
                Color32 c = ringCol[r];
                float uvScale = 0.5f * (rad / Mathf.Max(0.01f, radius));
                for (int s = 0; s < segments; s++)
                {
                    float a = (s / (float)segments) * (Mathf.PI * 2f);
                    float cs = Mathf.Cos(a);
                    float sn = Mathf.Sin(a);
                    verts[v] = new Vector3(cs * rad, sn * rad, 0f);
                    norms[v] = Vector3.forward;
                    cols[v] = c;
                    uvs[v] = new Vector2(0.5f + cs * uvScale, 0.5f + sn * uvScale);
                    v++;
                }
            }

            var tris = new List<int>(segments * 3 + (ringCount - 1) * segments * 6);
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                tris.Add(0);
                tris.Add(1 + next);
                tris.Add(1 + s);
            }
            for (int r = 0; r < ringCount - 1; r++)
            {
                int innerBase = 1 + r * segments;
                int outerBase = 1 + (r + 1) * segments;
                for (int s = 0; s < segments; s++)
                {
                    int next = (s + 1) % segments;
                    int i0 = innerBase + s;
                    int i1 = innerBase + next;
                    int o0 = outerBase + s;
                    int o1 = outerBase + next;
                    tris.Add(i0); tris.Add(i1); tris.Add(o1);
                    tris.Add(i0); tris.Add(o1); tris.Add(o0);
                }
            }

            var mesh = new Mesh();
            mesh.name = "CraftedPropBlurDisc";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors32 = cols;
            mesh.uv = uvs;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Mesh BuildCanopyBow(float halfW, float baseY, float topY, float z, float radius)
        {
            const int pts = 9;
            var curve = new Vector3[pts];
            for (int p = 0; p < pts; p++)
            {
                float ang = (p / (float)(pts - 1)) * Mathf.PI;
                curve[p] = new Vector3(Mathf.Cos(ang) * halfW, baseY + Mathf.Sin(ang) * (topY - baseY), z);
            }
            return MeshKit.Tube(curve, radius, 6, true);
        }
    }

    /// <summary>Chunky cartoon runabout boat for water levels.</summary>
    public static class BoatVisualBuilder
    {
        public const float RiverboatSteerRadius = 0.215f;
        public const float RiverboatSteerTiltDeg = 22f;
        public const float RiverboatSteerMaxDeg = 110f;
        public const float RiverboatOutboardMaxYawDeg = 28f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            if (LookSettings.Current != LookTier.Classic)
                return CreateCrafted(parent, bodyColor, name);
            return CreateClassic(parent, bodyColor, name);
        }

        static CarVisual CreateClassic(Transform parent, Color bodyColor, string name)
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

        static HullSection[] BoatHullSections()
        {
            return new[]
            {
                new HullSection(-2.02f, 0.34f, 0.74f, 0.60f, 0.88f, 1.18f, 1.22f, 0.020f),
                new HullSection(-1.54f, 0.33f, 0.80f, 0.60f, 0.93f, 1.19f, 1.24f, 0.025f),
                new HullSection(-0.80f, 0.32f, 0.85f, 0.60f, 0.97f, 1.22f, 1.27f, 0.030f),
                new HullSection( 0.05f, 0.32f, 0.84f, 0.63f, 0.98f, 1.26f, 1.33f, 0.036f),
                new HullSection( 0.66f, 0.36f, 0.74f, 0.70f, 0.91f, 1.31f, 1.39f, 0.044f),
                new HullSection( 1.28f, 0.46f, 0.54f, 0.80f, 0.73f, 1.36f, 1.44f, 0.046f),
                new HullSection( 1.82f, 0.64f, 0.30f, 0.95f, 0.45f, 1.41f, 1.47f, 0.036f),
                new HullSection( 2.22f, 0.94f, 0.11f, 1.14f, 0.18f, 1.44f, 1.47f, 0.018f),
                new HullSection( 2.48f, 1.26f, 0.004f, 1.36f, 0.004f, 1.46f, 1.46f, 0.000f)
            };
        }

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name)
        {
            CarVisual riverboat = CreateCraftedRiverboat(parent, bodyColor, name);
            if (riverboat != null)
                return riverboat;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.PaintSmoothness = 0.78f;
            visual.PaintMetallic = 0.10f;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.78f, 0.10f);
            Material bottom = MatFactory.Solid(new Color(0.95f, 0.94f, 0.90f), 0.70f, 0.05f);
            Material wood = MatFactory.Solid(new Color(0.62f, 0.34f, 0.15f), 0.62f, 0.04f);
            Material teak = MatFactory.Solid(new Color(0.82f, 0.66f, 0.44f), 0.45f, 0.02f);
            Material cream = MatFactory.Solid(new Color(0.97f, 0.94f, 0.87f), 0.48f, 0.02f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.44f), 0.45f, 0.08f);
            Material dark = MatFactory.Solid(new Color(0.14f, 0.15f, 0.18f), 0.26f, 0.05f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.90f, 1.00f);
            Material glass = MatFactory.Glass(new Color(0.18f, 0.36f, 0.52f), 0.50f);
            Material bowGlow = MatFactory.Glow(new Color(1.00f, 0.96f, 0.74f), 2.8f);

            var bodyRenderers = new List<MeshRenderer>(10);

            // ---- 1. Lofted flared-chine V-hull with sharp bow -------------------------------
            Mesh hullTopsides = MeshKit.GetOrCreateShared("Boat_HullTopsides",
                () => MeshKit.BoatHull(BoatHullSections(), HullRegion.Topsides));
            Mesh hullBottom = MeshKit.GetOrCreateShared("Boat_HullBottom",
                () => MeshKit.BoatHull(BoatHullSections(), HullRegion.Bottom));
            VehicleKitUtil.AddBodyPart("HullTopsides", t, bodyRenderers, hullTopsides, body, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("HullBottom", t, hullBottom, bottom, Vector3.zero, Vector3.zero, true);

            // ---- 2. Varnished mahogany foredeck, aft deck & gunwale coamings ----------------
            Mesh foredeckMesh = MeshKit.GetOrCreateShared("Boat_Foredeck", () =>
            {
                HullSection[] allSec = BoatHullSections();
                var fore = new HullSection[5];
                for (int idx = 0; idx < 5; idx++) fore[idx] = allSec[idx + 4];
                return MeshKit.BoatHull(fore, HullRegion.Deck);
            });
            Mesh aftdeckMesh = MeshKit.GetOrCreateShared("Boat_Aftdeck", () =>
            {
                HullSection[] allSec = BoatHullSections();
                return MeshKit.BoatHull(new[] { allSec[0], allSec[1] }, HullRegion.Deck);
            });
            VehicleKitUtil.AddMeshPart("Foredeck", t, foredeckMesh, wood, new Vector3(0f, 0.008f, 0f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Aftdeck", t, aftdeckMesh, wood, new Vector3(0f, 0.008f, 0f), Vector3.zero, false);

            // White centre king-plank inlay stripe down the mahogany foredeck.
            Mesh bowInlay = MeshKit.GetOrCreateShared("Boat_BowInlay", () => MeshKit.Stripe(new[]
            {
                new Vector2(0.76f, 1.412f),
                new Vector2(1.28f, 1.460f),
                new Vector2(1.82f, 1.488f),
                new Vector2(2.14f, 1.488f)
            }, 0f, 0.055f, 0.014f));
            VehicleKitUtil.AddMeshPart("BowInlay", t, bowInlay, cream, Vector3.zero, Vector3.zero, false);

            // Side wooden gunwale decks flanking the open cockpit.
            Mesh gunwaleSide = MeshKit.GetOrCreateShared("Boat_GunwaleSide", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.58f, 0.14f, 0.13f, 1.15f, 1.24f, 0.03f),
                new LoftSection(-0.80f, 0.14f, 0.13f, 1.17f, 1.26f, 0.03f),
                new LoftSection( 0.05f, 0.14f, 0.13f, 1.20f, 1.30f, 0.03f),
                new LoftSection( 0.70f, 0.14f, 0.13f, 1.24f, 1.35f, 0.03f)
            }, 3, 0.03f, 0.03f, 1));
            VehicleKitUtil.AddMeshPart("Gunwale_L", t, gunwaleSide, wood, new Vector3(-0.83f, 0f, 0f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Gunwale_R", t, gunwaleSide, wood, new Vector3( 0.83f, 0f, 0f), Vector3.zero, false);

            // ---- 3. Continuous protective rubbing strip around the sheer & sharp bow --------
            Mesh rubStrip = MeshKit.GetOrCreateShared("Boat_RubbingStrip", () =>
            {
                HullSection[] sec = BoatHullSections();
                var pts = new List<Vector3>(sec.Length * 2 - 1);
                for (int idx = 0; idx < sec.Length - 1; idx++)
                    pts.Add(new Vector3(-(sec[idx].SheerX + 0.025f), sec[idx].SheerY, sec[idx].Z));
                pts.Add(new Vector3(0f, sec[sec.Length - 1].SheerY, sec[sec.Length - 1].Z + 0.025f));
                for (int idx = sec.Length - 2; idx >= 0; idx--)
                    pts.Add(new Vector3(sec[idx].SheerX + 0.025f, sec[idx].SheerY, sec[idx].Z));
                return MeshKit.EllipticalTube(pts.ToArray(), 0.044f, 0.050f, 8, true);
            });
            VehicleKitUtil.AddMeshPart("RubbingStrip", t, rubStrip, dark, Vector3.zero, Vector3.zero, false);

            // ---- 4. Open cockpit floor, inner walls, dashboard & cushioned seats ------------
            Mesh cockpitFloor = MeshKit.GetOrCreateShared("Boat_CockpitFloor",
                () => MeshKit.Box(new Vector3(1.50f, 0.12f, 2.28f)));
            Mesh innerWall = MeshKit.GetOrCreateShared("Boat_InnerWall",
                () => MeshKit.Box(new Vector3(0.08f, 0.44f, 2.28f)));
            Mesh bulkWall = MeshKit.GetOrCreateShared("Boat_BulkWall",
                () => MeshKit.Box(new Vector3(1.56f, 0.44f, 0.10f)));
            VehicleKitUtil.AddMeshPart("CockpitFloor", t, cockpitFloor, teak, new Vector3(0f, 0.86f, -0.44f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("InnerWall_L", t, innerWall, dark, new Vector3(-0.74f, 1.04f, -0.44f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("InnerWall_R", t, innerWall, dark, new Vector3( 0.74f, 1.04f, -0.44f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Bulkhead_F", t, bulkWall, dark, new Vector3(0f, 1.08f, 0.66f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Bulkhead_R", t, bulkWall, dark, new Vector3(0f, 1.04f, -1.54f), Vector3.zero, false);

            Mesh dashMesh = MeshKit.GetOrCreateShared("Boat_Dash",
                () => MeshKit.RoundedBox(new Vector3(1.40f, 0.28f, 0.34f), 0.05f, 1));
            VehicleKitUtil.AddMeshPart("Dashboard", t, dashMesh, wood, new Vector3(0f, 1.32f, 0.54f), Vector3.zero, false);

            // Forward helm seat + wide cushioned rear bench seat.
            Mesh helmSeatBase = MeshKit.GetOrCreateShared("Boat_HelmCushion",
                () => MeshKit.RoundedBox(new Vector3(0.68f, 0.18f, 0.50f), 0.05f, 1));
            Mesh helmSeatBack = MeshKit.GetOrCreateShared("Boat_HelmBack",
                () => MeshKit.RoundedBox(new Vector3(0.66f, 0.44f, 0.16f), 0.05f, 1));
            Mesh rearBenchBase = MeshKit.GetOrCreateShared("Boat_BenchCushion",
                () => MeshKit.RoundedBox(new Vector3(1.36f, 0.22f, 0.50f), 0.06f, 1));
            Mesh rearBenchBack = MeshKit.GetOrCreateShared("Boat_BenchBack",
                () => MeshKit.RoundedBox(new Vector3(1.36f, 0.42f, 0.16f), 0.05f, 1));

            VehicleKitUtil.AddMeshPart("HelmSeat", t, helmSeatBase, cream, new Vector3(0f, 1.04f, -0.18f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("HelmBack", t, helmSeatBack, trim, new Vector3(0f, 1.28f, -0.44f), new Vector3(-12f, 0f, 0f), false);
            VehicleKitUtil.AddMeshPart("BenchSeat", t, rearBenchBase, cream, new Vector3(0f, 1.06f, -1.16f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("BenchBack", t, rearBenchBack, trim, new Vector3(0f, 1.30f, -1.42f), new Vector3(-14f, 0f, 0f), false);

            // ---- 5. Wraparound curved windshield & chrome frame -----------------------------
            Mesh frontScreen = MeshKit.GetOrCreateShared("Boat_WindscreenF", () => MeshKit.CurvedPanel(
                new Vector3(-0.72f, 1.31f, 0.72f),
                new Vector3( 0.72f, 1.31f, 0.72f),
                new Vector3( 0.64f, 1.72f, 0.42f),
                new Vector3(-0.64f, 1.72f, 0.42f),
                Vector3.forward, 0.18f, 0f, 6, 2));
            Mesh sideScreenR = MeshKit.GetOrCreateShared("Boat_WindscreenR", () => MeshKit.CurvedPanel(
                new Vector3(0.72f, 1.31f, 0.72f),
                new Vector3(0.77f, 1.28f, 0.04f),
                new Vector3(0.74f, 1.48f, 0.08f),
                new Vector3(0.64f, 1.72f, 0.42f),
                Vector3.right, 0.03f, 0f, 3, 2));
            Mesh sideScreenL = MeshKit.GetOrCreateShared("Boat_WindscreenL", () => MeshKit.CurvedPanel(
                new Vector3(-0.77f, 1.28f, 0.04f),
                new Vector3(-0.72f, 1.31f, 0.72f),
                new Vector3(-0.64f, 1.72f, 0.42f),
                new Vector3(-0.74f, 1.48f, 0.08f),
                Vector3.left, 0.03f, 0f, 3, 2));
            Mesh screenFrame = MeshKit.GetOrCreateShared("Boat_ScreenFrame", () => MeshKit.Tube(new[]
            {
                new Vector3(-0.77f, 1.28f, 0.04f),
                new Vector3(-0.74f, 1.49f, 0.08f),
                new Vector3(-0.64f, 1.73f, 0.42f),
                new Vector3(-0.34f, 1.74f, 0.56f),
                new Vector3( 0.00f, 1.74f, 0.61f),
                new Vector3( 0.34f, 1.74f, 0.56f),
                new Vector3( 0.64f, 1.73f, 0.42f),
                new Vector3( 0.74f, 1.49f, 0.08f),
                new Vector3( 0.77f, 1.28f, 0.04f)
            }, 0.026f, 6, true));

            VehicleKitUtil.AddMeshPart("Windscreen_F", t, frontScreen, glass, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Windscreen_L", t, sideScreenL, glass, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Windscreen_R", t, sideScreenR, glass, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("ScreenFrame", t, screenFrame, chrome, Vector3.zero, Vector3.zero, false);

            // ---- 6. Bow light & mooring cleats (NO flag) ------------------------------------
            Mesh bowLightHousing = MeshKit.GetOrCreateShared("Boat_BowLightBody", () => MeshKit.Loft(new[]
            {
                new LoftSection(-0.14f, 0.055f, 0.040f, 0.00f, 0.075f, 0.028f),
                new LoftSection( 0.02f, 0.085f, 0.068f, 0.00f, 0.115f, 0.040f),
                new LoftSection( 0.12f, 0.070f, 0.056f, 0.01f, 0.100f, 0.035f)
            }, 4, 0.04f, 0.03f, 1));
            Mesh bowLightLens = MeshKit.GetOrCreateShared("Boat_BowLightLens", () => MeshKit.LampDome(0.052f, 0.042f, 10));
            VehicleKitUtil.AddMeshPart("BowLightHousing", t, bowLightHousing, chrome, new Vector3(0f, 1.46f, 2.02f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("BowLightLens", t, bowLightLens, bowGlow,
                new Vector3(0f, 1.515f, 2.14f), new Vector3(0f, -90f, 0f), false);

            Mesh cleatMesh = MeshKit.GetOrCreateShared("Boat_Cleat",
                () => MeshKit.RoundedBox(new Vector3(0.07f, 0.065f, 0.22f), 0.02f, 1));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("CleatF_" + tag, t, cleatMesh, chrome,
                    new Vector3(side * 0.44f, 1.44f, 1.42f), new Vector3(0f, -side * 18f, 0f), false);
                VehicleKitUtil.AddMeshPart("CleatR_" + tag, t, cleatMesh, chrome,
                    new Vector3(side * 0.72f, 1.24f, -1.80f), Vector3.zero, false);
            }

            // ---- 7. Outboard motor at stern + spinning 3-blade propeller --------------------
            Mesh motorClamp = MeshKit.GetOrCreateShared("Boat_MotorClamp",
                () => MeshKit.RoundedBox(new Vector3(0.32f, 0.28f, 0.20f), 0.04f, 1));
            Mesh motorCowl = MeshKit.GetOrCreateShared("Boat_MotorCowl", () => MeshKit.Loft(new[]
            {
                new LoftSection(-2.54f, 0.24f, 0.21f, 1.16f, 1.66f, 0.09f),
                new LoftSection(-2.30f, 0.28f, 0.25f, 1.12f, 1.72f, 0.10f),
                new LoftSection(-2.06f, 0.26f, 0.22f, 1.14f, 1.64f, 0.09f)
            }, 4, 0.07f, 0.06f, 2));
            Mesh motorStripe = MeshKit.GetOrCreateShared("Boat_MotorStripe",
                () => MeshKit.RoundedBox(new Vector3(0.58f, 0.08f, 0.44f), 0.025f, 1));
            Mesh motorLeg = MeshKit.GetOrCreateShared("Boat_MotorLeg", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(0.00f, 0f, 0f, 0.30f, 0.12f),
                new WingStation(0.72f, 0f, 0f, 0.34f, 0.15f)
            }, 10, 0f, 0.03f, 1));
            Mesh cavPlate = MeshKit.GetOrCreateShared("Boat_CavPlate",
                () => MeshKit.RoundedBox(new Vector3(0.36f, 0.036f, 0.42f), 0.012f, 1));
            Mesh gearCase = MeshKit.GetOrCreateShared("Boat_GearCase", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.22f, 0f),
                new Vector2(-0.20f, 0.095f),
                new Vector2( 0.08f, 0.105f),
                new Vector2( 0.24f, 0.055f),
                new Vector2( 0.30f, 0f)
            }, 12));
            Mesh skegFin = MeshKit.GetOrCreateShared("Boat_Skeg",
                () => MeshKit.RoundedBox(new Vector3(0.045f, 0.26f, 0.24f), 0.014f, 1));

            VehicleKitUtil.AddMeshPart("MotorClamp", t, motorClamp, dark, new Vector3(0f, 1.12f, -2.08f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("MotorCowl", t, motorCowl, trim, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("MotorStripe", t, motorStripe, cream, new Vector3(0f, 1.48f, -2.30f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("MotorLeg", t, motorLeg, dark, new Vector3(0f, 0.44f, -2.26f), new Vector3(0f, 0f, 90f), false);
            VehicleKitUtil.AddMeshPart("CavPlate", t, cavPlate, dark, new Vector3(0f, 0.62f, -2.28f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("GearCase", t, gearCase, chrome, new Vector3(0f, 0.42f, -2.26f), new Vector3(0f, -90f, 0f), false);
            VehicleKitUtil.AddMeshPart("Skeg", t, skegFin, chrome, new Vector3(0f, 0.28f, -2.24f), Vector3.zero, false);

            var boatProp = Build.Empty("Propeller", t, new Vector3(0f, 0.42f, -2.54f));
            Mesh propHub = MeshKit.GetOrCreateShared("Boat_PropHub", () => MeshKit.Cone(0.075f, 0.14f, 12));
            Mesh marineBlade = MeshKit.GetOrCreateShared("Boat_PropBlade", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(0.04f, 0f, 0f, 0.08f, 0.026f, 0f, 62f),
                new WingStation(0.15f, 0f, 0f, 0.14f, 0.022f, 0f, 68f),
                new WingStation(0.24f, 0f, 0f, 0.09f, 0.016f, 0f, 74f)
            }, 8, 0f, 0.025f, 1));
            VehicleKitUtil.AddMeshPart("PropHub", boatProp.transform, propHub, chrome, Vector3.zero, new Vector3(0f, 90f, 0f), false);
            for (int blade = 0; blade < 3; blade++)
            {
                VehicleKitUtil.AddMeshPart("Blade_" + blade, boatProp.transform, marineBlade, chrome,
                    new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0f, blade * 120f), false);
            }
            visual.Propeller = boatProp.transform;

            // ---- 8. Helm steering wheel & skipper in captain's cap --------------------------
            visual.SteeringWheel = VehicleKitUtil.BuildSteeringWheel(t, new Vector3(0f, 1.54f, 0.36f), -28f, 0.96f, dark, chrome);

            var style = DriverStyle.For(bodyColor);
            style.Cap = true;
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.22f, -0.18f),
                style, DriverPose.Helm, 0.96f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.Wheels = new Transform[0];
            visual.FrontWheels = new Transform[0];
            visual.TailLights = new MeshRenderer[0];
            return visual;
        }

        static CarVisual CreateCraftedRiverboat(Transform parent, Color bodyColor, string name)
        {
            bool hi = DriverVisualBuilder.NextRiderHi;
            CraftedAsset asset = MachineKit.LoadMachine("riverboat", hi);
            if (asset == null)
                return null;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            var t = root.transform;

            MachineInstance built = MachineKit.Build(asset, t, bodyColor, hi);
            if (built == null)
            {
                Build.SafeDestroy(root);
                return null;
            }

            Transform steerNode = built.Node("steer");
            Transform motorNode = built.Node("motor");
            Transform propNode = built.Node("prop");

            MachineKit.BindVisualRenderers(visual, built, "riverboat", bodyColor, hi);

            Transform gripL, gripR;
            Vector3 steerAxis;
            MachineKit.CreateSteeringGrips(steerNode, RiverboatSteerRadius, RiverboatSteerTiltDeg,
                out gripL, out gripR, out steerAxis);
            visual.SteeringWheel = steerNode;
            visual.CraftedSteeringWheel = steerNode != null;
            visual.SteeringWheelAxis = steerAxis;
            visual.SteeringWheelMaxDeg = RiverboatSteerMaxDeg;

            visual.OutboardMotor = motorNode;
            visual.OutboardMaxYawDeg = RiverboatOutboardMaxYawDeg;
            visual.Propeller = propNode;
            visual.Wheels = System.Array.Empty<Transform>();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.CacheCraftedRestPose();

            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Boat;
            var style = DriverStyle.For(bodyColor);
            style.Cap = true;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(
                t, DriverVisualBuilder.RiverboatHipsPos, style, DriverPose.Helm,
                0.96f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
                visual.Rider.Seat(DriverVisualBuilder.SeatForRiverboat(t, gripL, gripR));

            return visual;
        }
    }

    /// <summary>
    /// Low, sharp racing hull — the fastest thing on the water. Where the runabout is friendly
    /// and classic, this one is all stepped deep-V planing hull, twin cowls and spoiler fin.
    /// </summary>
    public static class SpeedboatVisualBuilder
    {
        public const float SpeedboatSteerRadius = 0.18f;
        public const float SpeedboatSteerTiltDeg = 34f;
        public const float SpeedboatSteerMaxDeg = 110f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            if (LookSettings.Current != LookTier.Classic)
                return CreateCrafted(parent, bodyColor, name);
            return CreateClassic(parent, bodyColor, name);
        }

        static CarVisual CreateClassic(Transform parent, Color bodyColor, string name)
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

        static HullSection[] SpeedboatHullSections()
        {
            return new[]
            {
                new HullSection(-2.38f, 0.28f, 0.65f, 0.58f, 0.74f, 0.96f, 1.05f, 0.012f, false),
                new HullSection(-1.00f, 0.28f, 0.69f, 0.58f, 0.77f, 0.98f, 1.08f, 0.018f, true),
                new HullSection(-0.96f, 0.22f, 0.70f, 0.52f, 0.77f, 0.98f, 1.08f, 0.018f, true),
                new HullSection( 0.20f, 0.24f, 0.70f, 0.54f, 0.77f, 1.00f, 1.11f, 0.022f, true),
                new HullSection( 0.24f, 0.19f, 0.71f, 0.49f, 0.77f, 1.00f, 1.11f, 0.022f, true),
                new HullSection( 1.06f, 0.26f, 0.58f, 0.58f, 0.66f, 1.03f, 1.14f, 0.024f, false),
                new HullSection( 1.84f, 0.46f, 0.34f, 0.75f, 0.42f, 1.06f, 1.13f, 0.018f, false),
                new HullSection( 2.38f, 0.74f, 0.14f, 0.93f, 0.18f, 1.08f, 1.11f, 0.010f, false),
                new HullSection( 2.78f, 1.04f, 0.004f, 1.07f, 0.004f, 1.09f, 1.09f, 0.000f, false)
            };
        }

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name)
        {
            CarVisual speedboat = CreateCraftedSpeedboat(parent, bodyColor, name);
            if (speedboat != null)
                return speedboat;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.PaintSmoothness = 0.84f;
            visual.PaintMetallic = 0.14f;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.84f, 0.14f);
            Material bottom = MatFactory.Solid(new Color(0.14f, 0.15f, 0.19f), 0.45f, 0.12f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.44f), 0.55f, 0.12f);
            Material stripe = MatFactory.Solid(new Color(0.98f, 0.98f, 1.00f), 0.82f, 0.10f);
            Material gold = MatFactory.Solid(Palette.Gold, 0.82f, 0.65f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.92f, 1.00f);
            Material dark = MatFactory.Solid(new Color(0.11f, 0.12f, 0.15f), 0.25f, 0.08f);
            Material glass = MatFactory.Glass(new Color(0.12f, 0.22f, 0.34f), 0.48f);

            var bodyRenderers = new List<MeshRenderer>(16);

            // ---- 1. Long stepped deep-V offshore racing hull --------------------------------
            Mesh hullTopsides = MeshKit.GetOrCreateShared("Speedboat_HullTopsides",
                () => MeshKit.BoatHull(SpeedboatHullSections(), HullRegion.Topsides));
            Mesh hullDeck = MeshKit.GetOrCreateShared("Speedboat_HullDeck",
                () => MeshKit.BoatHull(SpeedboatHullSections(), HullRegion.Deck));
            Mesh hullBottom = MeshKit.GetOrCreateShared("Speedboat_HullBottom",
                () => MeshKit.BoatHull(SpeedboatHullSections(), HullRegion.Bottom));

            VehicleKitUtil.AddBodyPart("HullTopsides", t, bodyRenderers, hullTopsides, body, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddBodyPart("HullDeck", t, bodyRenderers, hullDeck, body, Vector3.zero, Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("HullBottom", t, hullBottom, bottom, Vector3.zero, Vector3.zero, true);

            // Sleek chrome spray rails along both chines.
            Mesh railL = MeshKit.GetOrCreateShared("Speedboat_SprayRailL", () => BuildSprayRail(-1f));
            Mesh railR = MeshKit.GetOrCreateShared("Speedboat_SprayRailR", () => BuildSprayRail( 1f));
            VehicleKitUtil.AddMeshPart("SprayRail_L", t, railL, chrome, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("SprayRail_R", t, railR, chrome, Vector3.zero, Vector3.zero, false);

            // ---- 2. Low aerodynamic cockpit canopy & driver ---------------------------------
            Mesh coamingMesh = MeshKit.GetOrCreateShared("Speedboat_Coaming", () => MeshKit.Loft(new[]
            {
                new LoftSection(-0.92f, 0.44f, 0.40f, 1.04f, 1.18f, 0.06f),
                new LoftSection(-0.18f, 0.50f, 0.47f, 1.06f, 1.20f, 0.06f),
                new LoftSection( 0.64f, 0.44f, 0.40f, 1.08f, 1.20f, 0.06f),
                new LoftSection( 0.96f, 0.30f, 0.26f, 1.08f, 1.16f, 0.05f)
            }, 4, 0.06f, 0.08f, 1));
            VehicleKitUtil.AddMeshPart("CockpitCoaming", t, coamingMesh, dark, Vector3.zero, Vector3.zero, false);

            Mesh canopyGlass = MeshKit.GetOrCreateShared("Speedboat_Canopy", () => MeshKit.ArchLoft(new[]
            {
                new ArchSection(-0.82f, 0.38f, 1.12f, 1.48f, 0.88f),
                new ArchSection(-0.24f, 0.46f, 1.14f, 1.66f, 0.86f),
                new ArchSection( 0.38f, 0.44f, 1.14f, 1.58f, 0.88f),
                new ArchSection( 0.78f, 0.32f, 1.12f, 1.34f, 0.92f)
            }, 14, 0.24f, 0.34f, 2, false));
            VehicleKitUtil.AddMeshPart("CockpitCanopy", t, canopyGlass, glass, Vector3.zero, Vector3.zero, false);

            // Sleek centre canopy spine bar & windscreen arch trim.
            Mesh canopySpine = MeshKit.GetOrCreateShared("Speedboat_CanopySpine", () => MeshKit.Tube(new[]
            {
                new Vector3(0f, 1.13f,  1.10f),
                new Vector3(0f, 1.35f,  0.78f),
                new Vector3(0f, 1.59f,  0.38f),
                new Vector3(0f, 1.67f, -0.24f),
                new Vector3(0f, 1.49f, -0.82f)
            }, 0.022f, 6, true));
            VehicleKitUtil.AddMeshPart("CanopySpine", t, canopySpine, dark, Vector3.zero, Vector3.zero, false);

            // Driver seated low inside the racing canopy + steering wheel.
            visual.SteeringWheel = VehicleKitUtil.BuildSteeringWheel(t, new Vector3(0f, 1.15f, 0.20f), -26f, 0.84f, dark, chrome);

            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 0.82f, -0.34f),
                DriverStyle.For(bodyColor), DriverPose.Wheel, 0.80f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            // ---- 3. Twin sculpted engine cowls & quad transom exhausts ----------------------
            Mesh cowlMesh = MeshKit.GetOrCreateShared("Speedboat_EngineCowl", () => MeshKit.Loft(new[]
            {
                new LoftSection(-2.30f, 0.21f, 0.17f, 1.00f, 1.28f, 0.07f),
                new LoftSection(-1.68f, 0.24f, 0.20f, 1.02f, 1.38f, 0.08f),
                new LoftSection(-1.02f, 0.23f, 0.19f, 1.04f, 1.36f, 0.08f),
                new LoftSection(-0.74f, 0.17f, 0.14f, 1.06f, 1.24f, 0.06f)
            }, 4, 0.06f, 0.08f, 2));
            Mesh cowlScoop = MeshKit.GetOrCreateShared("Speedboat_CowlScoop",
                () => MeshKit.Box(new Vector3(0.24f, 0.095f, 0.08f)));
            Mesh exhaustTip = MeshKit.GetOrCreateShared("Speedboat_ExhaustTip", () => MeshKit.ExhaustTip(0.056f, 0.20f, 10));

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddBodyPart("EngineCowl_" + tag, t, bodyRenderers, cowlMesh, body,
                    new Vector3(side * 0.34f, 0f, 0f), Vector3.zero, true);
                VehicleKitUtil.AddMeshPart("CowlScoop_" + tag, t, cowlScoop, dark,
                    new Vector3(side * 0.34f, 1.26f, -0.78f), new Vector3(14f, 0f, 0f), false);
                VehicleKitUtil.AddMeshPart("ExhaustOuter_" + tag, t, exhaustTip, chrome,
                    new Vector3(side * 0.44f, 0.74f, -2.42f), new Vector3(0f, 90f, 0f), false);
                VehicleKitUtil.AddMeshPart("ExhaustInner_" + tag, t, exhaustTip, chrome,
                    new Vector3(side * 0.26f, 0.74f, -2.42f), new Vector3(0f, 90f, 0f), false);
            }

            // ---- 4. Sculpted side intakes along both hull flanks ----------------------------
            Mesh sidePod = MeshKit.GetOrCreateShared("Speedboat_SideIntake", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.40f, 0.045f, 0.040f, 0.80f, 0.96f, 0.025f),
                new LoftSection(-0.82f, 0.095f, 0.085f, 0.76f, 1.00f, 0.040f),
                new LoftSection(-0.14f, 0.095f, 0.085f, 0.76f, 1.00f, 0.040f)
            }, 4, 0.06f, 0.03f, 1));
            Mesh intakeMouth = MeshKit.GetOrCreateShared("Speedboat_IntakeMouth",
                () => MeshKit.Box(new Vector3(0.11f, 0.16f, 0.06f)));
            Mesh intakeVane = MeshKit.GetOrCreateShared("Speedboat_IntakeVane",
                () => MeshKit.Box(new Vector3(0.12f, 0.022f, 0.08f)));

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddBodyPart("SideIntake_" + tag, t, bodyRenderers, sidePod, body,
                    new Vector3(side * 0.77f, 0f, 0f), Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("IntakeMouth_" + tag, t, intakeMouth, dark,
                    new Vector3(side * 0.78f, 0.88f, -0.12f), Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("IntakeVane_" + tag, t, intakeVane, chrome,
                    new Vector3(side * 0.79f, 0.88f, -0.11f), Vector3.zero, false);
            }

            // ---- 5. Rear spoiler fin (dorsal fin + racing wing & endplates) -----------------
            Mesh dorsalFin = MeshKit.GetOrCreateShared("Speedboat_DorsalFin", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(0.00f, 0f,  0.04f, 0.96f, 0.11f),
                new WingStation(0.32f, 0f, -0.14f, 0.64f, 0.085f),
                new WingStation(0.58f, 0f, -0.30f, 0.36f, 0.055f)
            }, 10, 0f, 0.06f, 1));
            VehicleKitUtil.AddBodyPart("DorsalFin", t, bodyRenderers, dorsalFin, body,
                new Vector3(0f, 1.04f, -1.86f), new Vector3(0f, 0f, 90f), true);

            Mesh spoilerWing = MeshKit.GetOrCreateShared("Speedboat_SpoilerWing", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(-0.76f, 0f, 0f, 0.34f, 0.058f, -0.015f, -7f),
                new WingStation( 0.00f, 0f, 0f, 0.36f, 0.064f, -0.015f, -7f),
                new WingStation( 0.76f, 0f, 0f, 0.34f, 0.058f, -0.015f, -7f)
            }, 10, 0.02f, 0.02f, 1));
            Mesh endplate = MeshKit.GetOrCreateShared("Speedboat_SpoilerPlate",
                () => MeshKit.RoundedBox(new Vector3(0.045f, 0.24f, 0.42f), 0.015f, 1));
            Mesh pylonMesh = MeshKit.GetOrCreateShared("Speedboat_SpoilerPylon",
                () => MeshKit.RoundedBox(new Vector3(0.055f, 0.30f, 0.22f), 0.016f, 1));

            var spoilerPivot = Build.Empty("Spoiler", t, new Vector3(0f, 1.54f, -2.20f)).transform;
            VehicleKitUtil.AddBodyPart("SpoilerWing", spoilerPivot, bodyRenderers, spoilerWing, body, Vector3.zero, Vector3.zero, true);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("Endplate_" + tag, spoilerPivot, endplate, trim,
                    new Vector3(side * 0.77f, 0.02f, 0f), Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("Pylon_" + tag, spoilerPivot, pylonMesh, dark,
                    new Vector3(side * 0.34f, -0.15f, 0.04f), new Vector3(-14f, 0f, 0f), false);
            }
            visual.Spoiler = spoilerPivot;

            // ---- 6. Racing stripes down the needle foredeck & twin engine cowls -------------
            Mesh bowStripeL = MeshKit.GetOrCreateShared("Speedboat_StripeL", () => BuildSpeedboatDeckStripe(-0.115f));
            Mesh bowStripeR = MeshKit.GetOrCreateShared("Speedboat_StripeR", () => BuildSpeedboatDeckStripe( 0.115f));
            Mesh cowlStripeL = MeshKit.GetOrCreateShared("Speedboat_CowlStripeL", () => MeshKit.Stripe(new[]
            {
                new Vector2(-2.22f, 1.300f),
                new Vector2(-1.68f, 1.394f),
                new Vector2(-1.04f, 1.374f)
            }, -0.34f, 0.052f, 0.014f));
            Mesh cowlStripeR = MeshKit.GetOrCreateShared("Speedboat_CowlStripeR", () => MeshKit.Stripe(new[]
            {
                new Vector2(-2.22f, 1.300f),
                new Vector2(-1.68f, 1.394f),
                new Vector2(-1.04f, 1.374f)
            }, 0.34f, 0.052f, 0.014f));

            VehicleKitUtil.AddMeshPart("Stripe_BowL", t, bowStripeL, stripe, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Stripe_BowR", t, bowStripeR, stripe, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Stripe_CowlL", t, cowlStripeL, stripe, Vector3.zero, Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("Stripe_CowlR", t, cowlStripeR, stripe, Vector3.zero, Vector3.zero, false);

            // ---- 7. Surface-piercing sterndrive, trim tabs & spinning 3-blade prop ----------
            Mesh driveHousing = MeshKit.GetOrCreateShared("Speedboat_DriveUnit",
                () => MeshKit.RoundedBox(new Vector3(0.24f, 0.34f, 0.34f), 0.045f, 1));
            Mesh driveTorpedo = MeshKit.GetOrCreateShared("Speedboat_DriveTorpedo", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.20f, 0f),
                new Vector2(-0.18f, 0.09f),
                new Vector2( 0.08f, 0.10f),
                new Vector2( 0.24f, 0.04f),
                new Vector2( 0.28f, 0f)
            }, 12));
            Mesh trimTab = MeshKit.GetOrCreateShared("Speedboat_TrimTab",
                () => MeshKit.Box(new Vector3(0.26f, 0.032f, 0.24f)));

            VehicleKitUtil.AddMeshPart("DriveUnit", t, driveHousing, dark, new Vector3(0f, 0.62f, -2.48f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("DriveTorpedo", t, driveTorpedo, chrome, new Vector3(0f, 0.44f, -2.50f), new Vector3(0f, -90f, 0f), false);
            VehicleKitUtil.AddMeshPart("TrimTab_L", t, trimTab, chrome, new Vector3(-0.46f, 0.44f, -2.46f), new Vector3(-6f, 0f, 0f), false);
            VehicleKitUtil.AddMeshPart("TrimTab_R", t, trimTab, chrome, new Vector3( 0.46f, 0.44f, -2.46f), new Vector3(-6f, 0f, 0f), false);

            var prop = Build.Empty("Propeller", t, new Vector3(0f, 0.44f, -2.72f));
            Mesh propHub = MeshKit.GetOrCreateShared("Speedboat_PropHub", () => MeshKit.Cone(0.08f, 0.15f, 12));
            Mesh raceBlade = MeshKit.GetOrCreateShared("Speedboat_PropBlade", () => MeshKit.AirfoilWing(new[]
            {
                new WingStation(0.04f, 0f, 0f, 0.09f, 0.026f, 0f, 60f),
                new WingStation(0.16f, 0f, 0f, 0.15f, 0.022f, 0f, 67f),
                new WingStation(0.27f, 0f, 0f, 0.10f, 0.016f, 0f, 74f)
            }, 8, 0f, 0.025f, 1));
            VehicleKitUtil.AddMeshPart("PropHub", prop.transform, propHub, gold, Vector3.zero, new Vector3(0f, 90f, 0f), false);
            for (int blade = 0; blade < 3; blade++)
            {
                VehicleKitUtil.AddMeshPart("Blade_" + blade, prop.transform, raceBlade, gold,
                    new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0f, blade * 120f), false);
            }
            visual.Propeller = prop.transform;

            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.Wheels = new Transform[0];
            visual.FrontWheels = new Transform[0];
            visual.TailLights = new MeshRenderer[0];
            return visual;
        }

        static CarVisual CreateCraftedSpeedboat(Transform parent, Color bodyColor, string name)
        {
            bool hi = DriverVisualBuilder.NextRiderHi;
            CraftedAsset asset = MachineKit.LoadMachine("speedboat", hi);
            if (asset == null)
                return null;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            var t = root.transform;

            MachineInstance built = MachineKit.Build(asset, t, bodyColor, hi);
            if (built == null)
            {
                Build.SafeDestroy(root);
                return null;
            }

            Transform steerNode = built.Node("steer");
            Transform propNode = built.Node("prop");

            MachineKit.BindVisualRenderers(visual, built, "speedboat", bodyColor, hi);

            Transform gripL, gripR;
            Vector3 steerAxis;
            MachineKit.CreateSteeringGrips(steerNode, SpeedboatSteerRadius, SpeedboatSteerTiltDeg,
                out gripL, out gripR, out steerAxis);
            visual.SteeringWheel = steerNode;
            visual.CraftedSteeringWheel = steerNode != null;
            visual.SteeringWheelAxis = steerAxis;
            visual.SteeringWheelMaxDeg = SpeedboatSteerMaxDeg;

            visual.Propeller = propNode;
            visual.Wheels = System.Array.Empty<Transform>();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.CacheCraftedRestPose();

            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Speedboat;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(
                t, DriverVisualBuilder.SpeedboatHipsPos, DriverStyle.For(bodyColor), DriverPose.Wheel,
                0.85f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
                visual.Rider.Seat(DriverVisualBuilder.SeatForSpeedboat(t, gripL, gripR));

            return visual;
        }

        static Mesh BuildSprayRail(float side)
        {
            return MeshKit.Tube(new[]
            {
                new Vector3(side * 0.665f, 0.585f, -2.36f),
                new Vector3(side * 0.715f, 0.575f, -1.00f),
                new Vector3(side * 0.725f, 0.555f,  0.22f),
                new Vector3(side * 0.595f, 0.590f,  1.06f),
                new Vector3(side * 0.355f, 0.760f,  1.84f),
                new Vector3(side * 0.150f, 0.940f,  2.38f),
                new Vector3(side * 0.015f, 1.070f,  2.74f)
            }, 0.022f, 6, true);
        }

        static Mesh BuildSpeedboatDeckStripe(float xOffset)
        {
            return MeshKit.Stripe(new[]
            {
                new Vector2(1.02f, 1.150f),
                new Vector2(1.46f, 1.142f),
                new Vector2(1.84f, 1.132f),
                new Vector2(2.18f, 1.116f)
            }, xOffset, 0.048f, 0.024f);
        }
    }
}
