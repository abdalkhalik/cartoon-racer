using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Chunky cartoon motorbike with a leaning rider, for dirt and moto GP levels.</summary>
    public static class BikeVisualBuilder
    {
        public const float WheelRadius = 0.62f;

        public static CarVisual Create(Transform parent, Color bodyColor, string name = "Visual")
        {
            var root = Build.Empty(name, parent);
            var visual = root.AddComponent<CarVisual>();
            visual.Root = root.transform;
            var t = root.transform;

            Material body = MatFactory.Solid(bodyColor, 0.5f);
            Material trim = MatFactory.Solid(Palette.Darker(bodyColor, 0.4f), 0.35f);
            Material chrome = MatFactory.Solid(Palette.Chrome, 0.85f, 0.7f);
            Material tyre = MatFactory.Solid(Palette.Tyre, 0.2f);
            Material rim = MatFactory.Solid(Palette.Chrome, 0.8f, 0.6f);
            Material suit = MatFactory.Solid(Palette.Darker(bodyColor, 0.25f), 0.4f);

            var bodyRenderers = new List<MeshRenderer>();

            // Fat fuel tank and low seat: the classic cartoon-moto silhouette.
            bodyRenderers.Add(Build.Part("Tank", PrimitiveType.Capsule, t,
                new Vector3(0f, 1.10f, 0.35f), new Vector3(0.62f, 0.75f, 0.62f), body,
                new Vector3(90f, 0f, 0f)).GetComponent<MeshRenderer>());
            bodyRenderers.Add(Build.Part("Seat", PrimitiveType.Cube, t,
                new Vector3(0f, 1.06f, -0.62f), new Vector3(0.52f, 0.22f, 0.95f), trim).GetComponent<MeshRenderer>());
            Build.Part("Engine", PrimitiveType.Cube, t,
                new Vector3(0f, 0.68f, 0.12f), new Vector3(0.55f, 0.48f, 0.85f), chrome);

            // Front fork + handlebar cluster.
            Build.Part("Fork", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.05f, 1.05f), new Vector3(0.14f, 0.62f, 0.14f), chrome,
                new Vector3(24f, 0f, 0f));
            Build.Part("HandleBar", PrimitiveType.Cylinder, t,
                new Vector3(0f, 1.52f, 0.88f), new Vector3(0.09f, 0.52f, 0.09f), trim,
                new Vector3(0f, 0f, 90f));
            Build.Part("Grip_L", PrimitiveType.Sphere, t,
                new Vector3(-0.52f, 1.52f, 0.88f), new Vector3(0.16f, 0.16f, 0.16f), tyre);
            Build.Part("Grip_R", PrimitiveType.Sphere, t,
                new Vector3(0.52f, 1.52f, 0.88f), new Vector3(0.16f, 0.16f, 0.16f), tyre);
            Build.Part("Headlight", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.30f, 1.28f), new Vector3(0.30f, 0.30f, 0.22f), MatFactory.Solid(new Color(1f, 0.95f, 0.65f), 0.6f, 0.2f));

            // Rear fender + twin exhausts.
            bodyRenderers.Add(Build.Part("Fender", PrimitiveType.Sphere, t,
                new Vector3(0f, 1.02f, -1.15f), new Vector3(0.5f, 0.42f, 1.05f), body).GetComponent<MeshRenderer>());
            Build.Part("Exhaust_L", PrimitiveType.Cylinder, t,
                new Vector3(-0.28f, 0.62f, -0.95f), new Vector3(0.15f, 0.55f, 0.15f), chrome,
                new Vector3(100f, 0f, 0f));
            Build.Part("Exhaust_R", PrimitiveType.Cylinder, t,
                new Vector3(0.28f, 0.62f, -0.95f), new Vector3(0.15f, 0.55f, 0.15f), chrome,
                new Vector3(100f, 0f, 0f));

            // Rider: the shared cartoon character, hunched over the tank, plus legs on the pegs.
            Transform head; Transform[] arms;
            visual.Driver = DriverVisualBuilder.Create(t, new Vector3(0f, 1.28f, -0.34f),
                DriverStyle.For(bodyColor), DriverPose.Handlebars, 1f, out head, out arms);
            visual.DriverHead = head;
            visual.DriverArms = arms;

            Build.Part("Leg_L", PrimitiveType.Capsule, t,
                new Vector3(-0.30f, 0.92f, -0.34f), new Vector3(0.19f, 0.34f, 0.19f), suit,
                new Vector3(-20f, 0f, 8f));
            Build.Part("Leg_R", PrimitiveType.Capsule, t,
                new Vector3(0.30f, 0.92f, -0.34f), new Vector3(0.19f, 0.34f, 0.19f), suit,
                new Vector3(-20f, 0f, -8f));
            Build.Part("Boot_L", PrimitiveType.Cube, t,
                new Vector3(-0.32f, 0.58f, -0.12f), new Vector3(0.18f, 0.14f, 0.34f), trim);
            Build.Part("Boot_R", PrimitiveType.Cube, t,
                new Vector3(0.32f, 0.58f, -0.12f), new Vector3(0.18f, 0.14f, 0.34f), trim);

            // Two inline wheels, front steers.
            var wheels = new List<Transform>();
            wheels.Add(MakeWheel(t, new Vector3(0f, WheelRadius, 1.28f), WheelRadius, 0.26f, tyre, rim, "Wheel_F"));
            wheels.Add(MakeWheel(t, new Vector3(0f, WheelRadius, -1.18f), WheelRadius, 0.32f, tyre, rim, "Wheel_R"));

            visual.Wheels = wheels.ToArray();
            visual.FrontWheels = new[] { wheels[0] };
            visual.BodyRenderers = bodyRenderers.ToArray();
            visual.TailLights = new MeshRenderer[0];
            visual.BaseScale = Vector3.one;
            return visual;
        }

        internal static Transform MakeWheel(Transform parent, Vector3 pos, float radius, float width,
            Material tyre, Material rim, string name)
        {
            var pivot = Build.Empty(name, parent, pos);
            pivot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            float d = radius * 2f;
            Build.Part("Tyre", PrimitiveType.Cylinder, pivot.transform,
                Vector3.zero, new Vector3(d, width * 0.5f, d), tyre);
            Build.Part("Hub", PrimitiveType.Cylinder, pivot.transform,
                new Vector3(0f, 0.01f, 0f), new Vector3(d * 0.5f, width * 0.55f, d * 0.5f), rim);
            return pivot.transform;
        }
    }
}
