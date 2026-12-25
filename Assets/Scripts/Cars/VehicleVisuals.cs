using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>Shared mesh-assembly helper for crafted non-car vehicle accessories.</summary>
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
    }

    /// <summary>Sculpted crafted stuntplane or sport jet for sky levels across all graphics tiers.</summary>
    public static class PlaneVisualBuilder
    {
        public const float StuntplanePropDiscRadius = 0.90f;
        public const float StuntplanePropDiscSwapSpeed = 14f;
        public const float StuntplaneAileronMaxDeg = 18f;
        public const float StuntplaneRudderMaxDeg = 24f;
        public const float StuntplaneElevatorMaxDeg = 20f;
        public const float StuntplaneStickRollMaxDeg = 16f;
        public const float StuntplaneStickPitchMaxDeg = 14f;
        public const float JetAileronMaxDeg = 15f;
        public const float JetRudderMaxDeg = 18f;
        public const float JetElevatorMaxDeg = 14f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual", bool jet = false)
        {
            CarVisual plane = CreateCrafted(parent, bodyColor, name, jet);
            if (plane == null && jet) plane = CreateCrafted(parent, bodyColor, name, false);
            if (plane != null)
                return plane;

            return CreateMinimalFallback(parent, bodyColor, name);
        }

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name, bool jet)
        {
            string model = jet ? "jet" : "stuntplane";
            bool hi = DriverVisualBuilder.NextRiderHi && LookSettings.Current != LookTier.Classic;
            CraftedAsset asset = MachineKit.LoadMachine(model, hi);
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

            MachineKit.BindVisualRenderers(visual, built, model, bodyColor, hi);

            visual.LandingGear = built.Node("gear");
            visual.ShowLandingGear(false);

            visual.Propeller = propNode;     // the jet's fan turns inside its pipe and needs no blur disc
            if (propNode != null && !jet)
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
            visual.AileronMaxDeg = jet ? JetAileronMaxDeg : StuntplaneAileronMaxDeg;
            visual.Rudder = rudder;
            visual.RudderMaxDeg = jet ? JetRudderMaxDeg : StuntplaneRudderMaxDeg;
            visual.Elevator = elevator;
            visual.ElevatorMaxDeg = jet ? JetElevatorMaxDeg : StuntplaneElevatorMaxDeg;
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
                t, jet ? DriverVisualBuilder.JetHipsPos : DriverVisualBuilder.PlaneHipsPos,
                DriverStyle.For(bodyColor), DriverPose.Yoke,
                0.85f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;
            visual.Rider = visual.Driver != null ? visual.Driver.GetComponent<RiderRig>() : null;
            if (visual.Rider != null)
                visual.Rider.Seat(jet ? DriverVisualBuilder.SeatForJet(t, stickGripR)
                                      : DriverVisualBuilder.SeatForStuntplane(t, stickGripR));

            return visual;
        }

        static CarVisual CreateMinimalFallback(Transform parent, Color bodyColor, string name)
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.CurrentPaintColor = bodyColor;
            var t = root.transform;

            var bodyMr = Build.Part("Fuselage", PrimitiveType.Cube, t,
                new Vector3(0f, 1.05f, 0f), new Vector3(1.10f, 0.85f, 4.20f),
                MatFactory.Solid(bodyColor, 0.5f)).GetComponent<MeshRenderer>();
            visual.Propeller = Build.Empty("Propeller", t, new Vector3(0f, 1.08f, 2.20f)).transform;
            visual.Wheels = System.Array.Empty<Transform>();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.BodyRenderers = new[] { bodyMr };
            visual.TailLights = System.Array.Empty<MeshRenderer>();
            return visual;
        }

        static Mesh BuildPropBlurDiscMesh(float radius, int segments)
        {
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
    }

    /// <summary>Sculpted crafted riverboat for water levels across all graphics tiers.</summary>
    public static class BoatVisualBuilder
    {
        public const float RiverboatSteerRadius = 0.215f;
        public const float RiverboatSteerTiltDeg = 22f;
        public const float RiverboatSteerMaxDeg = 110f;
        public const float RiverboatOutboardMaxYawDeg = 28f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            CarVisual riverboat = CreateCraftedRiverboat(parent, bodyColor, name);
            if (riverboat != null)
                return riverboat;

            return CreateMinimalFallback(parent, bodyColor, name);
        }

        static CarVisual CreateCraftedRiverboat(Transform parent, Color bodyColor, string name)
        {
            bool hi = DriverVisualBuilder.NextRiderHi && LookSettings.Current != LookTier.Classic;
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

        static CarVisual CreateMinimalFallback(Transform parent, Color bodyColor, string name)
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.CurrentPaintColor = bodyColor;
            var t = root.transform;

            var bodyMr = Build.Part("Hull", PrimitiveType.Cube, t,
                new Vector3(0f, 0.80f, 0f), new Vector3(1.85f, 0.75f, 4.40f),
                MatFactory.Solid(bodyColor, 0.5f)).GetComponent<MeshRenderer>();
            visual.Propeller = Build.Empty("Propeller", t, new Vector3(0f, 0.34f, -2.69f)).transform;
            visual.Wheels = System.Array.Empty<Transform>();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.BodyRenderers = new[] { bodyMr };
            visual.TailLights = System.Array.Empty<MeshRenderer>();
            return visual;
        }
    }

    /// <summary>
    /// Sculpted crafted offshore racing speedboat across all graphics tiers, or the hydrofoil, which has
    /// the same seat and steering wheel and is driven on every water level.
    /// </summary>
    public static class SpeedboatVisualBuilder
    {
        public const float SpeedboatSteerRadius = 0.18f;
        public const float SpeedboatSteerTiltDeg = 34f;
        public const float SpeedboatSteerMaxDeg = 110f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual", bool foils = false)
        {
            CarVisual boat = CreateCrafted(parent, bodyColor, name, foils);
            if (boat == null && foils) boat = CreateCrafted(parent, bodyColor, name, false);
            if (boat != null)
                return boat;

            return CreateMinimalFallback(parent, bodyColor, name);
        }

        static CarVisual CreateCrafted(Transform parent, Color bodyColor, string name, bool foils)
        {
            string model = foils ? "hydrofoil" : "speedboat";
            bool hi = DriverVisualBuilder.NextRiderHi && LookSettings.Current != LookTier.Classic;
            CraftedAsset asset = MachineKit.LoadMachine(model, hi);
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

            MachineKit.BindVisualRenderers(visual, built, model, bodyColor, hi);
            visual.Foils = foils;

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

        static CarVisual CreateMinimalFallback(Transform parent, Color bodyColor, string name)
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            visual.BaseScale = Vector3.one;
            visual.CurrentPaintColor = bodyColor;
            var t = root.transform;

            var bodyMr = Build.Part("Hull", PrimitiveType.Cube, t,
                new Vector3(0f, 0.72f, 0f), new Vector3(1.45f, 0.65f, 4.80f),
                MatFactory.Solid(bodyColor, 0.6f)).GetComponent<MeshRenderer>();
            visual.Propeller = Build.Empty("Propeller", t, new Vector3(0f, 0.30f, -2.76f)).transform;
            visual.Wheels = System.Array.Empty<Transform>();
            visual.FrontWheels = System.Array.Empty<Transform>();
            visual.BodyRenderers = new[] { bodyMr };
            visual.TailLights = System.Array.Empty<MeshRenderer>();
            return visual;
        }
    }
}
