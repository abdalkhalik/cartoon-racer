using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Stubby cartoon battle tank: fat tracks, a rounded hull and a turret that swivels onto
    /// whoever is unlucky enough to be in front. The commander rides in the hatch.
    /// </summary>
    public static class TankVisualBuilder
    {
        // Crafted tank road-wheel radii (w0 and w5 are elevated sprockets/idlers at 0.30 m; w1..w4 are 0.27 m).
        public static readonly float[] CraftedWheelRadii = { 0.30f, 0.27f, 0.27f, 0.27f, 0.27f, 0.30f };
        // Distance from crafted barrel pivot (0, 1.56, 0.66) to muzzle tip (0, 1.56, 1.93).
        public const float CraftedBarrelMuzzleOffsetZ = 1.27f;
        // Existing TankGun.Fire() spawn offset along Barrel.forward.
        public const float TankGunShellForwardOffset = 2.40f;
        public const float CraftedBarrelRecoilDist = 0.28f;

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

            Material body = MatFactory.Solid(bodyColor, 0.35f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.3f);
            Material track = MatFactory.Solid(new Color(0.17f, 0.17f, 0.20f), 0.15f);
            Material steel = MatFactory.Solid(new Color(0.55f, 0.57f, 0.62f), 0.7f, 0.5f);
            Material lamp = MatFactory.Glow(Palette.Headlight, 2.5f);

            var bodyRenderers = new List<MeshRenderer>();

            // Hull: a wide slab with a sloped glacis plate at the front.
            bodyRenderers.Add(Build.Part("Hull", PrimitiveType.Cube, t,
                new Vector3(0f, 1.05f, 0f), new Vector3(2.30f, 0.85f, 4.10f), body).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("Glacis", PrimitiveType.Cube, t,
                new Vector3(0f, 1.02f, 2.05f), new Vector3(2.30f, 0.90f, 1.10f), body,
                new Vector3(38f, 0f, 0f)).GetComponent<MeshRenderer>());
            Build.Part("Skirt_L", PrimitiveType.Cube, t,
                new Vector3(-1.18f, 0.95f, 0f), new Vector3(0.18f, 0.55f, 3.90f), trim);
            Build.Part("Skirt_R", PrimitiveType.Cube, t,
                new Vector3(1.18f, 0.95f, 0f), new Vector3(0.18f, 0.55f, 3.90f), trim);

            // Tracks: a long box each side with visible road wheels that roll.
            var wheels = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
            {
                Build.Part("Track", PrimitiveType.Cube, t,
                    new Vector3(side * 1.16f, 0.62f, 0f), new Vector3(0.62f, 1.10f, 4.30f), track);
                for (int w = 0; w < 4; w++)
                {
                    float z = -1.45f + w * 0.97f;
                    var pivot = Build.Empty("Wheel_" + (side < 0 ? "L" : "R") + w, t,
                        new Vector3(side * 1.16f, 0.52f, z)).transform;
                    pivot.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Build.Part("Roller", PrimitiveType.Cylinder, pivot, Vector3.zero,
                        new Vector3(0.80f, 0.16f, 0.80f), steel);
                    wheels.Add(pivot);
                }
            }

            // Turret ring + turret + gun. The turret is a pivot so TankGun can aim it.
            Build.Part("Ring", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.48f, -0.15f), new Vector3(1.70f, 0.08f, 1.70f), trim);
            var turret = Build.Empty("Turret", t, new Vector3(0f, 1.56f, -0.15f)).transform;
            bodyRenderers.Add(Build.Part("TurretBody", PrimitiveType.Sphere, turret,
                new Vector3(0f, 0.20f, 0f), new Vector3(1.85f, 1.05f, 2.10f), body).GetComponent<MeshRenderer>());
            Build.Part("Hatch", PrimitiveType.Cylinder, turret,
                new Vector3(0f, 0.52f, -0.45f), new Vector3(0.80f, 0.08f, 0.80f), trim);
            Build.Part("Mantlet", PrimitiveType.Cube, turret,
                new Vector3(0f, 0.18f, 0.85f), new Vector3(0.85f, 0.60f, 0.50f), trim);

            // Barrel hangs off the turret so it swings with it.
            var barrel = Build.Empty("Barrel", turret, new Vector3(0f, 0.18f, 1.05f)).transform;
            Build.Part("Tube", PrimitiveType.Cylinder, barrel, new Vector3(0f, 0f, 1.15f),
                new Vector3(0.22f, 1.15f, 0.22f), steel, new Vector3(90f, 0f, 0f));
            Build.Part("Muzzle", PrimitiveType.Cylinder, barrel, new Vector3(0f, 0f, 2.28f),
                new Vector3(0.32f, 0.18f, 0.32f), trim, new Vector3(90f, 0f, 0f));

            // Commander in the hatch — half a driver, so no legs poke through the roof.
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(turret, new Vector3(0f, 0.34f, -0.45f),
                DriverStyle.For(bodyColor), DriverPose.Helm, 0.9f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            Build.Part("Headlight_L", PrimitiveType.Sphere, t,
                new Vector3(-0.72f, 1.35f, 2.28f), new Vector3(0.34f, 0.34f, 0.22f), lamp);
            Build.Part("Headlight_R", PrimitiveType.Sphere, t,
                new Vector3(0.72f, 1.35f, 2.28f), new Vector3(0.34f, 0.34f, 0.22f), lamp);

            // Aerial reuses the antenna wobble.
            var aerial = Build.Empty("Aerial", t, new Vector3(-0.85f, 1.60f, -1.55f));
            Build.Part("Rod", PrimitiveType.Cylinder, aerial.transform, new Vector3(0f, 0.85f, 0f),
                new Vector3(0.05f, 0.85f, 0.05f), steel);
            visual.Antenna = aerial.transform;

            visual.Turret = turret;
            visual.Barrel = barrel;
            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = new Transform[0];   // tracks do not steer
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = new MeshRenderer[0];
            visual.BaseScale = Vector3.one;
            return visual;
        }

        static Vector2[] TankTrackLoop()
        {
            // Clockwise in (Z, Y): top run -> front drive sprocket -> bottom road wheels -> rear idler.
            var pts = new List<Vector2>(24);
            pts.Add(new Vector2(-1.76f, 1.075f));
            pts.Add(new Vector2(-0.88f, 1.075f));
            pts.Add(new Vector2( 0.00f, 1.075f));
            pts.Add(new Vector2( 0.88f, 1.075f));
            pts.Add(new Vector2( 1.76f, 1.075f));

            const float fz = 1.76f;
            const float fy = 0.72f;
            const float fr = 0.355f;
            float[] frontAngles = { 60f, 30f, 0f, -30f, -56f };
            for (int aIdx = 0; aIdx < frontAngles.Length; aIdx++)
            {
                float rad = frontAngles[aIdx] * Mathf.Deg2Rad;
                pts.Add(new Vector2(fz + Mathf.Cos(rad) * fr, fy + Mathf.Sin(rad) * fr));
            }

            pts.Add(new Vector2( 1.54f, 0.205f));
            pts.Add(new Vector2( 1.26f, 0.068f));
            pts.Add(new Vector2( 0.64f, 0.068f));
            pts.Add(new Vector2( 0.00f, 0.068f));
            pts.Add(new Vector2(-0.64f, 0.068f));
            pts.Add(new Vector2(-1.26f, 0.068f));
            pts.Add(new Vector2(-1.54f, 0.205f));

            float[] rearAngles = { -124f, -150f, 180f, 150f, 120f };
            for (int aIdx = 0; aIdx < rearAngles.Length; aIdx++)
            {
                float rad = rearAngles[aIdx] * Mathf.Deg2Rad;
                pts.Add(new Vector2(-fz + Mathf.Cos(rad) * fr, fy + Mathf.Sin(rad) * fr));
            }

            return pts.ToArray();
        }

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name)
        {
            CarVisual craftedTank = CreateCraftedTank(parent, bodyColor, name);
            if (craftedTank != null)
                return craftedTank;

            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.PaintSmoothness = 0.44f;
            visual.PaintMetallic = 0.16f;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.44f, 0.16f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.40f), 0.36f, 0.14f);
            Material stowage = MatFactory.Solid(Palette.Darker(bodyColor, 0.28f), 0.32f, 0.08f);
            Material dark = MatFactory.Solid(new Color(0.14f, 0.15f, 0.18f), 0.22f, 0.08f);
            Material trackMat = MatFactory.Solid(new Color(0.18f, 0.19f, 0.22f), 0.20f, 0.18f);
            Material treadMat = MatFactory.Solid(new Color(0.32f, 0.34f, 0.38f), 0.35f, 0.45f);
            Material steel = MatFactory.Solid(new Color(0.56f, 0.59f, 0.64f), 0.68f, 0.72f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.88f, 0.95f);
            Material tyre = MatFactory.Solid(Palette.Tyre, 0.16f, 0f);
            Material lamp = MatFactory.Glow(Palette.Headlight, 2.8f);
            Material tailMat = MatFactory.Glow(new Color(0.95f, 0.10f, 0.10f), 1.4f);

            var bodyRenderers = new List<MeshRenderer>(20);

            // ---- 1. Sloped armoured hull + lower chassis tub + rear cooling grilles ---------
            Mesh lowerTub = MeshKit.GetOrCreateShared("Tank_LowerTub", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.90f, 0.74f, 0.76f, 0.56f, 1.12f, 0.08f),
                new LoftSection(-1.54f, 0.76f, 0.78f, 0.42f, 1.16f, 0.08f),
                new LoftSection( 1.54f, 0.76f, 0.78f, 0.42f, 1.16f, 0.08f),
                new LoftSection( 1.92f, 0.74f, 0.76f, 0.62f, 1.06f, 0.08f)
            }, 4, 0.08f, 0.08f, 1));
            VehicleKitUtil.AddMeshPart("LowerTub", t, lowerTub, dark, Vector3.zero, Vector3.zero, true);

            Mesh upperHull = MeshKit.GetOrCreateShared("Tank_UpperHull", () => MeshKit.Loft(new[]
            {
                new LoftSection(-2.06f, 0.96f, 0.86f, 0.96f, 1.34f, 0.08f),
                new LoftSection(-1.62f, 1.12f, 0.98f, 1.04f, 1.46f, 0.08f),
                new LoftSection(-0.98f, 1.14f, 1.00f, 1.06f, 1.50f, 0.08f),
                new LoftSection( 1.06f, 1.14f, 1.00f, 1.06f, 1.50f, 0.08f),
                new LoftSection( 1.60f, 1.12f, 0.94f, 0.96f, 1.32f, 0.08f),
                new LoftSection( 2.12f, 0.98f, 0.86f, 0.76f, 1.02f, 0.08f)
            }, 4, 0.08f, 0.10f, 2));
            VehicleKitUtil.AddBodyPart("UpperHull", t, bodyRenderers, upperHull, body, Vector3.zero, Vector3.zero, true);

            // Driver armoured glacis visor slit + rear engine deck louvered cooling grilles.
            Mesh visorBlock = MeshKit.GetOrCreateShared("Tank_VisorBlock",
                () => MeshKit.RoundedBox(new Vector3(0.46f, 0.14f, 0.22f), 0.03f, 1));
            Mesh visorSlit = MeshKit.GetOrCreateShared("Tank_VisorSlit",
                () => MeshKit.Box(new Vector3(0.32f, 0.045f, 0.06f)));
            VehicleKitUtil.AddMeshPart("DriverVisor", t, visorBlock, trim,
                new Vector3(0f, 1.38f, 1.42f), new Vector3(24f, 0f, 0f), false);
            VehicleKitUtil.AddMeshPart("DriverSlit", t, visorSlit, dark,
                new Vector3(0f, 1.39f, 1.52f), new Vector3(24f, 0f, 0f), false);

            Mesh grilleBase = MeshKit.GetOrCreateShared("Tank_GrilleBase",
                () => MeshKit.Box(new Vector3(0.64f, 0.05f, 0.56f)));
            Mesh grilleBar = MeshKit.GetOrCreateShared("Tank_GrilleBar",
                () => MeshKit.Box(new Vector3(0.60f, 0.035f, 0.055f)));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("EngineGrille_" + tag, t, grilleBase, dark,
                    new Vector3(side * 0.44f, 1.455f, -1.42f), new Vector3(-6f, 0f, 0f), false);
                for (int slat = -1; slat <= 1; slat++)
                {
                    VehicleKitUtil.AddMeshPart("GrilleSlat_" + tag + (slat + 1), t, grilleBar, steel,
                        new Vector3(side * 0.44f, 1.475f, -1.42f + slat * 0.15f), new Vector3(-6f, 0f, 0f), false);
                }
            }

            // ---- 2. Armoured side skirts & front/rear mudflap fenders -----------------------
            Mesh skirtPanel = MeshKit.GetOrCreateShared("Tank_SkirtPanel",
                () => MeshKit.RoundedBox(new Vector3(0.11f, 0.42f, 1.76f), 0.028f, 1));
            Mesh mudFlap = MeshKit.GetOrCreateShared("Tank_MudFlap",
                () => MeshKit.RoundedBox(new Vector3(0.56f, 0.08f, 0.40f), 0.024f, 1));
            float[] skirtZ = { -0.92f, 0.92f };
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                for (int pIdx = 0; pIdx < skirtZ.Length; pIdx++)
                {
                    VehicleKitUtil.AddBodyPart("Skirt_" + tag + pIdx, t, bodyRenderers, skirtPanel, body,
                        new Vector3(side * 1.28f, 1.00f, skirtZ[pIdx]), new Vector3(0f, 0f, -side * 5f), true);
                }
                VehicleKitUtil.AddMeshPart("FenderF_" + tag, t, mudFlap, trim,
                    new Vector3(side * 1.02f, 1.12f, 2.02f), new Vector3(26f, 0f, 0f), false);
                VehicleKitUtil.AddMeshPart("FenderR_" + tag, t, mudFlap, trim,
                    new Vector3(side * 1.02f, 1.12f, -2.02f), new Vector3(-26f, 0f, 0f), false);
            }

            // ---- 3. Visible hollow tracks with raised tread segments + spinning wheels ------
            Mesh trackBelt = MeshKit.GetOrCreateShared("Tank_TrackBelt",
                () => MeshKit.ClosedBand(TankTrackLoop(), 0.24f, 0.034f));
            Mesh trackTreads = MeshKit.GetOrCreateShared("Tank_TrackTreads",
                () => MeshKit.TrackPads(TankTrackLoop(), 0.51f, 0.145f, 0.040f, 0.034f, 34));

            Mesh roadTyre = MeshKit.GetOrCreateShared("Tank_RoadTyre",
                () => MeshKit.Tyre(0.325f, -0.20f, 0.20f, 12, false));
            Mesh roadRim = MeshKit.GetOrCreateShared("Tank_RoadRim",
                () => MeshKit.Rim(0.255f, -0.18f, 0.21f, 12, false));
            Mesh roadSpokes = MeshKit.GetOrCreateShared("Tank_RoadSpokes",
                () => MeshKit.SpokedWheelHub(0.06f, 0.22f, 0.056f, 0.055f, 4));
            Mesh sprocketMesh = MeshKit.GetOrCreateShared("Tank_Sprocket", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.21f, 0f),
                new Vector2(-0.21f, 0.305f),
                new Vector2(-0.14f, 0.305f),
                new Vector2(-0.10f, 0.24f),
                new Vector2( 0.10f, 0.24f),
                new Vector2( 0.14f, 0.305f),
                new Vector2( 0.21f, 0.305f),
                new Vector2( 0.21f, 0f)
            }, 20, 0.046f, 10, 0.295f));
            Mesh idlerMesh = MeshKit.GetOrCreateShared("Tank_Idler",
                () => MeshKit.Rim(0.300f, -0.18f, 0.19f, 12, false));
            Mesh wheelHubCap = MeshKit.GetOrCreateShared("Tank_WheelHubCap",
                () => MeshKit.Disc(0.085f, 0.07f, 8));

            var wheels = new List<Transform>(12);
            float[] roadZ = { -1.16f, -0.39f, 0.39f, 1.16f };
            for (int side = -1; side <= 1; side += 2)
            {
                bool isLeft = side < 0;
                string tag = isLeft ? "L" : "R";
                float tx = side * 1.02f;

                VehicleKitUtil.AddMeshPart("TrackBelt_" + tag, t, trackBelt, trackMat,
                    new Vector3(tx, 0f, 0f), Vector3.zero, true);
                VehicleKitUtil.AddMeshPart("TrackTreads_" + tag, t, trackTreads, treadMat,
                    new Vector3(tx, 0f, 0f), Vector3.zero, false);

                // 4 separate spinning road wheels inside the visible track loop.
                for (int wIdx = 0; wIdx < roadZ.Length; wIdx++)
                {
                    var wPivot = Build.Empty("RoadWheel_" + tag + wIdx, t, new Vector3(tx, 0.43f, roadZ[wIdx])).transform;
                    wPivot.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    var wMeshRoot = Build.Empty("Mesh", wPivot).transform;
                    wMeshRoot.localRotation = Quaternion.Euler(0f, 0f, isLeft ? 90f : -90f);

                    VehicleKitUtil.AddMeshPart("Tyre", wMeshRoot, roadTyre, tyre, Vector3.zero, Vector3.zero, false);
                    VehicleKitUtil.AddMeshPart("Rim", wMeshRoot, roadRim, steel, Vector3.zero, Vector3.zero, false);
                    VehicleKitUtil.AddMeshPart("Spokes", wMeshRoot, roadSpokes, trim, new Vector3(0.185f, 0f, 0f), Vector3.zero, false);
                    VehicleKitUtil.AddMeshPart("Hub", wMeshRoot, wheelHubCap, body, new Vector3(0.205f, 0f, 0f), Vector3.zero, false);
                    wheels.Add(wPivot);
                }

                // Front toothed drive sprocket (spins with tracks).
                var spPivot = Build.Empty("Sprocket_" + tag, t, new Vector3(tx, 0.72f, 1.76f)).transform;
                spPivot.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var spRoot = Build.Empty("Mesh", spPivot).transform;
                spRoot.localRotation = Quaternion.Euler(0f, 0f, isLeft ? 90f : -90f);
                VehicleKitUtil.AddMeshPart("Gear", spRoot, sprocketMesh, steel, Vector3.zero, Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("Hub", spRoot, wheelHubCap, trim, new Vector3(0.21f, 0f, 0f), Vector3.zero, false);
                wheels.Add(spPivot);

                // Rear tension idler wheel (spins with tracks).
                var idPivot = Build.Empty("Idler_" + tag, t, new Vector3(tx, 0.72f, -1.76f)).transform;
                idPivot.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var idRoot = Build.Empty("Mesh", idPivot).transform;
                idRoot.localRotation = Quaternion.Euler(0f, 0f, isLeft ? 90f : -90f);
                VehicleKitUtil.AddMeshPart("Wheel", idRoot, idlerMesh, steel, Vector3.zero, Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("Hub", idRoot, wheelHubCap, trim, new Vector3(0.19f, 0f, 0f), Vector3.zero, false);
                wheels.Add(idPivot);
            }

            // ---- 4. Turret ring + rounded cast turret + mantlet + barrel & muzzle brake -----
            Mesh turretRing = MeshKit.GetOrCreateShared("Tank_TurretRing", () => MeshKit.Disc(0.88f, 0.12f, 20));
            VehicleKitUtil.AddMeshPart("TurretRing", t, turretRing, dark,
                new Vector3(0f, 1.50f, -0.15f), new Vector3(0f, 0f, 90f), false);

            var turret = Build.Empty("Turret", t, new Vector3(0f, 1.52f, -0.15f)).transform;
            Mesh castTurret = MeshKit.GetOrCreateShared("Tank_CastTurret", () => MeshKit.Loft(new[]
            {
                new LoftSection(-1.06f, 0.62f, 0.56f, 0.08f, 0.56f, 0.22f),
                new LoftSection(-0.62f, 0.84f, 0.76f, 0.02f, 0.64f, 0.26f),
                new LoftSection( 0.00f, 0.90f, 0.80f, 0.00f, 0.68f, 0.28f),
                new LoftSection( 0.56f, 0.78f, 0.68f, 0.02f, 0.62f, 0.24f),
                new LoftSection( 0.82f, 0.56f, 0.48f, 0.06f, 0.52f, 0.18f)
            }, 5, 0.14f, 0.12f, 2));
            VehicleKitUtil.AddBodyPart("TurretBody", turret, bodyRenderers, castTurret, body, Vector3.zero, Vector3.zero, true);

            // Heavy cast armoured gun mantlet.
            Mesh mantletShield = MeshKit.GetOrCreateShared("Tank_Mantlet",
                () => MeshKit.RoundedBox(new Vector3(0.76f, 0.44f, 0.36f), 0.11f, 1));
            Mesh mantletCollar = MeshKit.GetOrCreateShared("Tank_MantletCollar",
                () => MeshKit.Disc(0.185f, 0.20f, 14));
            VehicleKitUtil.AddMeshPart("Mantlet", turret, mantletShield, trim, new Vector3(0f, 0.28f, 0.90f), Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("MantletCollar", turret, mantletCollar, steel,
                new Vector3(0f, 0.28f, 1.06f), new Vector3(0f, -90f, 0f), false);

            // Main gun barrel + fume extractor + chunky double-baffle muzzle brake.
            // TankGun spawns shells at Barrel.position + Barrel.forward * 2.4f, right at muzzle exit.
            var barrel = Build.Empty("Barrel", turret, new Vector3(0f, 0.28f, 1.02f)).transform;
            Mesh barrelTube = MeshKit.GetOrCreateShared("Tank_BarrelTube", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.10f, 0.150f),
                new Vector2( 0.38f, 0.145f),
                new Vector2( 0.46f, 0.118f),
                new Vector2( 0.92f, 0.114f),
                new Vector2( 0.98f, 0.156f),
                new Vector2( 1.36f, 0.156f),
                new Vector2( 1.44f, 0.106f),
                new Vector2( 2.16f, 0.098f),
                new Vector2( 2.16f, 0.000f)
            }, 14));
            Mesh muzzleBrake = MeshKit.GetOrCreateShared("Tank_MuzzleBrake",
                () => MeshKit.RoundedBox(new Vector3(0.32f, 0.25f, 0.34f), 0.045f, 1));
            Mesh brakeBaffle = MeshKit.GetOrCreateShared("Tank_BrakeBaffle",
                () => MeshKit.Box(new Vector3(0.34f, 0.13f, 0.07f)));
            Mesh muzzleBore = MeshKit.GetOrCreateShared("Tank_MuzzleBore", () => MeshKit.Disc(0.088f, 0.03f, 12));

            VehicleKitUtil.AddMeshPart("Tube", barrel, barrelTube, steel, Vector3.zero, new Vector3(0f, -90f, 0f), true);
            VehicleKitUtil.AddMeshPart("MuzzleBrake", barrel, muzzleBrake, trim, new Vector3(0f, 0f, 2.26f), Vector3.zero, true);
            VehicleKitUtil.AddMeshPart("BrakeVent_F", barrel, brakeBaffle, dark, new Vector3(0f, 0f, 2.32f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("BrakeVent_R", barrel, brakeBaffle, dark, new Vector3(0f, 0f, 2.20f), Vector3.zero, false);
            VehicleKitUtil.AddMeshPart("MuzzleBore", barrel, muzzleBore, dark,
                new Vector3(0f, 0f, 2.43f), new Vector3(0f, -90f, 0f), false);

            // ---- 5. Commander cupola, open hatch lid & driver figure ------------------------
            Mesh cupolaRing = MeshKit.GetOrCreateShared("Tank_Cupola", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.08f, 0.44f),
                new Vector2( 0.06f, 0.44f),
                new Vector2( 0.08f, 0.41f),
                new Vector2( 0.08f, 0.33f),
                new Vector2(-0.04f, 0.33f)
            }, 18));
            Mesh hatchLid = MeshKit.GetOrCreateShared("Tank_HatchLid", () => MeshKit.Disc(0.38f, 0.065f, 16));
            VehicleKitUtil.AddMeshPart("Cupola", turret, cupolaRing, trim,
                new Vector3(0f, 0.68f, -0.36f), new Vector3(0f, 0f, 90f), false);
            VehicleKitUtil.AddMeshPart("HatchLid", turret, hatchLid, trim,
                new Vector3(0f, 0.90f, -0.78f), new Vector3(-72f, 0f, 90f), false);

            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(turret, new Vector3(0f, 0.42f, -0.36f),
                DriverStyle.For(bodyColor), DriverPose.Helm, 0.88f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            // ---- 6. Stowage boxes, spare fuel drums, lights & whip aerial -------------------
            Mesh sideStowBox = MeshKit.GetOrCreateShared("Tank_SideStowBox",
                () => MeshKit.RoundedBox(new Vector3(0.24f, 0.32f, 0.72f), 0.04f, 1));
            Mesh rearStowBox = MeshKit.GetOrCreateShared("Tank_RearStowBox",
                () => MeshKit.RoundedBox(new Vector3(0.92f, 0.30f, 0.32f), 0.045f, 1));
            Mesh boxStrap = MeshKit.GetOrCreateShared("Tank_BoxStrap",
                () => MeshKit.Box(new Vector3(0.26f, 0.335f, 0.055f)));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                Vector3 sbPos = new Vector3(side * 0.85f, 0.34f, -0.44f);
                Vector3 sbRot = new Vector3(0f, side * 12f, 0f);
                VehicleKitUtil.AddMeshPart("StowageBox_" + tag, turret, sideStowBox, stowage, sbPos, sbRot, false);
                VehicleKitUtil.AddMeshPart("StowStrap_" + tag, turret, boxStrap, dark, sbPos, sbRot, false);
            }
            VehicleKitUtil.AddMeshPart("BustleBox", turret, rearStowBox, stowage,
                new Vector3(0f, 0.34f, -1.18f), Vector3.zero, false);

            // Twin spare cylindrical fuel drums across the rear hull deck.
            Mesh fuelDrum = MeshKit.GetOrCreateShared("Tank_FuelDrum", () => MeshKit.Lathe(new[]
            {
                new Vector2(-0.34f, 0f),
                new Vector2(-0.34f, 0.165f),
                new Vector2(-0.30f, 0.180f),
                new Vector2( 0.30f, 0.180f),
                new Vector2( 0.34f, 0.165f),
                new Vector2( 0.34f, 0f)
            }, 14));
            Mesh drumBand = MeshKit.GetOrCreateShared("Tank_DrumBand", () => MeshKit.TorusRing(0.182f, 0.016f, 12));
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("FuelDrum_" + tag, t, fuelDrum, trim,
                    new Vector3(side * 0.44f, 1.44f, -1.94f), Vector3.zero, false);
                VehicleKitUtil.AddMeshPart("DrumBand_" + tag, t, drumBand, dark,
                    new Vector3(side * 0.44f, 1.44f, -1.94f), Vector3.zero, false);
            }

            // Guarded round headlights + glowing rear brake/tail lamps.
            Mesh headBezel = MeshKit.GetOrCreateShared("Tank_HeadBezel", () => MeshKit.LampHousing(0.14f, 0.12f, 12));
            Mesh headLens = MeshKit.GetOrCreateShared("Tank_HeadLens", () => MeshKit.LampDome(0.115f, 0.05f, 12));
            Mesh tailLens = MeshKit.GetOrCreateShared("Tank_TailLens",
                () => MeshKit.RoundedBox(new Vector3(0.22f, 0.12f, 0.08f), 0.03f, 1));
            var tailRenderers = new List<MeshRenderer>(2);

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                VehicleKitUtil.AddMeshPart("HeadBezel_" + tag, t, headBezel, chrome,
                    new Vector3(side * 0.68f, 1.12f, 1.90f), new Vector3(0f, -90f, 0f), false);
                VehicleKitUtil.AddMeshPart("Headlight_" + tag, t, headLens, lamp,
                    new Vector3(side * 0.68f, 1.12f, 1.96f), new Vector3(0f, -90f, 0f), false);

                var tl = VehicleKitUtil.AddMeshPart("Taillight_" + tag, t, tailLens, tailMat,
                    new Vector3(side * 0.70f, 1.15f, -2.13f), Vector3.zero, false).GetComponent<MeshRenderer>();
                tailRenderers.Add(tl);
            }

            visual.Antenna = VehicleKitUtil.BuildWhipAerial(t, new Vector3(-0.84f, 1.50f, -1.56f), 1.32f, steel, dark);
            visual.Turret = turret;
            visual.Barrel = barrel;
            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = new Transform[0];
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = tailRenderers.ToArray();
            return visual;
        }

        static CarVisual CreateCraftedTank(Transform parent, Color bodyColor, string name)
        {
            bool hi = DriverVisualBuilder.NextRiderHi;
            CraftedAsset asset = MachineKit.LoadMachine("tank", hi);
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

            Transform turretNode = built.Node("turret");
            Transform barrelNode = built.Node("barrel");

            var wheels = new List<Transform>(6);
            var radii = new List<float>(6);
            for (int i = 0; i < CraftedWheelRadii.Length; i++)
            {
                Transform w = built.Node("w" + i);
                if (w == null) continue;
                wheels.Add(w);
                radii.Add(CraftedWheelRadii[i]);
            }

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.CraftedWheels = true;
            visual.CraftedWheelRadius = 0.27f;
            visual.CraftedWheelRadii = radii.ToArray();

            visual.Turret = turretNode;
            visual.RecoilBarrel = barrelNode;
            visual.BarrelRecoilDist = CraftedBarrelRecoilDist;

            // TankGun spawns shells at visual.Barrel.position + visual.Barrel.forward * 2.4f.
            // Anchor a child under the barrel node so shells emerge cleanly at the crafted muzzle (0, 1.56, 1.93).
            Transform barrelHost = barrelNode != null ? barrelNode : (turretNode != null ? turretNode : t);
            float anchorLocalZ = barrelNode != null
                ? (CraftedBarrelMuzzleOffsetZ - TankGunShellForwardOffset)
                : 0f;
            var muzzleAnchor = Build.Empty("BarrelMuzzleAnchor", barrelHost, new Vector3(0f, 0f, anchorLocalZ)).transform;
            visual.Barrel = muzzleAnchor;

            MachineKit.BindVisualRenderers(visual, built, "tank", bodyColor, hi);
            visual.CacheCraftedRestPose();

            // Commander stands waist-up in the turret hatch and turns with the turret.
            Transform driverParent = turretNode != null ? turretNode : t;
            if (!DriverVisualBuilder.NextVehicleType.HasValue)
                DriverVisualBuilder.NextVehicleType = VehicleType.Tank;
            Transform head;
            Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(
                driverParent, DriverVisualBuilder.TankHatchHipsLocal, DriverStyle.For(bodyColor),
                DriverPose.Helm, 0.88f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
                visual.Rider.Seat(DriverVisualBuilder.SeatForTank(driverParent));

            return visual;
        }
    }

    /// <summary>
    /// The tank's main gun. Finds a target ahead, swings the turret onto it, and fires a shell
    /// on demand with a reload delay. Races are not health-based, so a hit slams the victim
    /// sideways and kills their speed; in the arena it also does real damage.
    /// </summary>
    public class TankGun : MonoBehaviour
    {
        public float Reload = 1.6f;
        public float Range = 90f;
        public float ShellSpeed = 62f;

        CarController _car;
        PowerUpUser _power;
        float _cooldown;
        float _turretYaw;

        public bool Ready { get { return _cooldown <= 0f; } }
        public float ReloadFraction { get { return Mathf.Clamp01(1f - _cooldown / Reload); } }

        void Awake()
        {
            _car = GetComponent<CarController>();
            _power = GetComponent<PowerUpUser>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_cooldown > 0f) _cooldown -= dt;

            var target = AimTarget();
            AimTurret(target, dt);

            bool wantsFire = _car != null && _car.ControlsEnabled && !_car.Frozen && _car.Input.Fire;
            if (wantsFire && _cooldown <= 0f) Fire();
        }

        CarController AimTarget()
        {
            if (_power == null) return null;
            // Anything in front, whether or not it is a race rival we are chasing.
            return _power.FindTargetAhead(Range);
        }

        void AimTurret(CarController target, float dt)
        {
            if (_car == null || _car.Visual == null || _car.Visual.Turret == null) return;

            float desired = 0f;
            if (target != null)
            {
                Vector3 to = target.transform.position - transform.position;
                Vector3 local = transform.InverseTransformDirection(to);
                desired = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                desired = Mathf.Clamp(desired, -100f, 100f);
            }
            _turretYaw = Mathf.MoveTowardsAngle(_turretYaw, desired, 130f * dt);
            _car.Visual.Turret.localRotation = Quaternion.Euler(0f, _turretYaw, 0f);

            if (_car.Visual.RecoilBarrel != null)
            {
                float desiredPitch = 0f;
                if (target != null)
                {
                    Vector3 toTarget = (target.transform.position + Vector3.up * 0.9f) - _car.Visual.RecoilBarrel.position;
                    Vector3 localTo = _car.Visual.Turret.InverseTransformDirection(toTarget);
                    float horiz = Mathf.Sqrt(localTo.x * localTo.x + localTo.z * localTo.z);
                    desiredPitch = Mathf.Atan2(localTo.y, Mathf.Max(2f, horiz)) * Mathf.Rad2Deg;
                }
                _car.Visual.SetBarrelPitch(desiredPitch, dt);
            }
        }

        void Fire()
        {
            _cooldown = Reload;

            Transform muzzle = _car.Visual != null && _car.Visual.Barrel != null
                ? _car.Visual.Barrel : transform;
            Vector3 dir = muzzle.forward;
            Vector3 origin = muzzle.position + dir * 2.4f;

            if (_car.Visual != null)
                _car.Visual.TriggerBarrelRecoil();

            TankShell.Spawn(origin, dir, _car);

            FX.Burst(origin, new Color(1f, 0.85f, 0.35f), 26, 9f, 0.5f, 0.35f);
            AudioManager.Play(SfxId.Rocket, transform.position, 0.9f);

            // Recoil: a real shove backwards, which on a light surface can even step the tail out.
            if (_car.Body != null)
                _car.Body.AddForce(-dir * 4.5f, ForceMode.VelocityChange);
        }
    }

    /// <summary>A tank shell: fast, straight, and it hits hard.</summary>
    public class TankShell : MonoBehaviour
    {
        public CarController Owner;
        public float Speed = 62f;
        public float Life = 3.2f;
        public float Damage = 26f;

        float _age;

        public static void Spawn(Vector3 position, Vector3 direction, CarController owner)
        {
            var go = new GameObject("TankShell");
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            Build.Part("Slug", PrimitiveType.Capsule, go.transform, Vector3.zero,
                new Vector3(0.28f, 0.34f, 0.28f), MatFactory.Glow(new Color(1f, 0.78f, 0.28f), 2.2f),
                new Vector3(90f, 0f, 0f));
            Build.Part("Tip", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0.32f),
                new Vector3(0.26f, 0.26f, 0.26f), MatFactory.Solid(new Color(0.5f, 0.5f, 0.55f), 0.8f, 0.6f));

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.42f;
            col.isTrigger = true;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var shell = go.AddComponent<TankShell>();
            shell.Owner = owner;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Burst(false); return; }
            transform.position += transform.forward * (Speed * dt);
            if (transform.position.y < -25f) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                var car = rb.GetComponent<CarController>();
                if (car != null)
                {
                    if (car == Owner) return;          // never our own barrel
                    if (car.IsGhost || car.IsInManoeuvre) return;
                    Burst(true, car);
                    return;
                }
            }
            if (other.isTrigger) return;
            Burst(false);                               // scenery and walls stop it
        }

        void Burst(bool hitCar, CarController victim = null)
        {
            FX.Burst(transform.position, new Color(1f, 0.6f, 0.25f), 48, 12f, 0.9f, 0.6f);
            AudioManager.Play(SfxId.Explosion, transform.position, 0.85f);

            if (hitCar && victim != null && !victim.ConsumeShield())
            {
                Vector3 dir = (victim.transform.position - transform.position).normalized;
                victim.ApplyKnock(dir + Vector3.up * 0.55f, 12f, true);
                victim.ApplySpin(0.9f);
                victim.ApplySlow(1.6f, 0.5f);

                var health = victim.GetComponent<VehicleHealth>();
                if (health != null) health.TakeDamage(Damage, Owner);
            }
            Destroy(gameObject);
        }
    }
}
