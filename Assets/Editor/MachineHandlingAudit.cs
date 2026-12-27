using System;
using System.Globalization;
using System.IO;
using System.Text;
using CartoonRacer;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CartoonRacerEditor
{
    /// <summary>Flat-road test following the build brief's 20 ms driving protocol.</summary>
    public static class MachineHandlingAudit
    {
        const float Dt = .02f;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly MachineHandling[] Profiles = {
            MachineHandling.Roadster, MachineHandling.Pip, MachineHandling.Cruiser, MachineHandling.Buggy,
            MachineHandling.Zipspark, MachineHandling.TukTuk, MachineHandling.MonsterTruck,
            MachineHandling.Kart, MachineHandling.IceVan
        };
        // Top speed, time to 70, 25 m bend on asphalt, bend on sand, stopping distance.
        static readonly float[,] Targets = {
            {105, .8f, 73, 62, 6.6f}, {105, .8f, 77, 65, 6.1f}, {106, 1.5f, 67, 61, 7.9f},
            {103, .9f, 68, 68, 7.4f}, {114, .9f, 69, 55, 7.8f}, {102, .7f, 78, 66, 7.4f},
            {106, 1.1f, 65, 71, 9.5f}, {102, .6f, 87, 59, 5.8f}, {110, 2.2f, 66, 58, 9.2f}
        };

        static readonly SurfaceType[] Grounds = {
            SurfaceType.Asphalt, SurfaceType.Sand, SurfaceType.Rock, SurfaceType.Metal,
            SurfaceType.Dirt, SurfaceType.Mud, SurfaceType.Grass, SurfaceType.Ice, SurfaceType.Gravel
        };

        public static void Run()
        {
            var oldMode = Physics.simulationMode;
            var oldTyres = PhysicsSettings.TyreModelOverride;
            var oldAssist = PhysicsSettings.AssistOverride;
            var root = new GameObject("Handling audit");
            var results = new StringBuilder("car,ground,t70,top,brake,lat20,react,bend,minUp,boost\n");
            var curves = new StringBuilder();
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                PhysicsSettings.TyreModelOverride = true;
                PhysicsSettings.AssistOverride = .7f;
                var floor = root.AddComponent<BoxCollider>();
                floor.size = new Vector3(4000, 1, 4000);
                floor.center = Vector3.down * .5f;
                Physics.SyncTransforms();
                foreach (var profile in Profiles)
                    foreach (var ground in Grounds)
                        Measure(root.transform, profile, ground, results, curves);
                Directory.CreateDirectory("Builds");
                File.WriteAllText("Builds/handling.csv", results.ToString());
                File.WriteAllText("Builds/curves.csv", curves.ToString());
                Debug.Log("HANDLING MEASURED " + Profiles.Length * Grounds.Length);
            }
            finally
            {
                Object.DestroyImmediate(root);
                PhysicsSettings.TyreModelOverride = oldTyres;
                PhysicsSettings.AssistOverride = oldAssist;
                Physics.simulationMode = oldMode;
            }
        }

        static void Measure(Transform root, MachineHandling profile, SurfaceType ground,
                            StringBuilder results, StringBuilder curves)
        {
            var pos = Vector3.up * .15f;
            var info = Array.Find(Machines.All, m => m.Handling == profile);
            var go = CarFactory.Spawn(0, "Test", true, AIPersonality.Beginner,
                new Pose(pos, Quaternion.identity), root, VehicleType.Car, machine: info?.Id);
            var c = go.GetComponent<CarController>();
            if (info == null) profile.Apply(c);
            if (Mathf.Abs(c.Body.mass - profile.Mass) > .01f || c.TyreDriveFront != profile.DriveFront)
                throw new InvalidOperationException("Wrong spawn settings for " + profile.Name);
            c.Surface = SurfaceProfile.For(ground);
            c.UpgradeEffects = info != null
                ? Machines.WithTraits(UpgradeEffects.Neutral, info.Id, ground)
                : (Machines.IsRoad(ground) ? profile.Road : profile.Rough);
            c.ControlsEnabled = true;
            float minUp = 1;
            void Step(float gas, float steer = 0)
            {
                c.Input = new CarInput { Throttle = gas, Steer = steer };
                c.Step(Dt);
                Physics.Simulate(Dt);
                minUp = Mathf.Min(minUp, c.transform.up.y);
                if (!float.IsFinite(c.SpeedKmh) || !(minUp > 0))
                    throw new InvalidOperationException("Unstable " + profile.Name + " on " + ground);
            }
            void Reset(bool rolling)
            {
                c.Body.position = pos;
                c.Body.rotation = Quaternion.identity;
                c.transform.SetPositionAndRotation(pos, Quaternion.identity);
                c.Body.linearVelocity = Vector3.zero;
                c.Body.angularVelocity = Vector3.zero;
                Physics.SyncTransforms();
                for (int n = 0; n < 75; n++) Step(0);
                if (rolling) for (int n = 0; n < 900 && c.ForwardSpeed < 20; n++) Step(1);
            }

            Reset(false);
            float start = -1;
            curves.Append(profile.Name).Append(',').Append(ground);
            for (int i = 1; i <= 600; i++)
            {
                Step(1);
                if (i % 5 == 0) curves.Append(',').Append(c.ForwardSpeed.ToString("F3", Inv));
                if (start < 0 && c.SpeedKmh >= 70) start = i * Dt;
            }
            curves.AppendLine();
            float top = c.SpeedKmh;
            Reset(true);
            Vector3 before = c.transform.position;
            for (int i = 0; i < 700 && c.ForwardSpeed > .05f; i++) Step(-1);
            float brake = Vector3.Distance(before, c.transform.position);
            Reset(true);
            float speed = 0, yaw = 0;
            var rates = new float[260];
            for (int i = 0; i < rates.Length; i++)
            {
                float FlatSpeed() => Vector3.ProjectOnPlane(c.Body.linearVelocity, Vector3.up).magnitude;
                Step(Mathf.Clamp((20 - FlatSpeed()) * .6f, -1, 1), 1);
                rates[i] = Vector3.Dot(c.Body.angularVelocity, c.transform.up);
                if (i >= 130) { speed += FlatSpeed(); yaw += rates[i]; }
            }
            float lat = speed / 130 * (yaw / 130);
            int reacted = Array.FindIndex(rates, y => y >= .63f * yaw / 130);
            float reaction = reacted < 0 ? 9 : (reacted + 1) * Dt;
            float bend = Mathf.Sqrt(Mathf.Max(0, 25 * lat)) * 3.6f;
            Reset(true);
            c.AddBoost(1.5f);
            int boosted = 0;
            while (c.BoostTimer > 0 && boosted < 150) { Step(1); boosted++; }
            results.AppendFormat(Inv, "{0},{1},{2:F2},{3:F2},{4:F2},{5:F3},{6:F2},{7:F2},{8:F3},{9:F2}\n",
                profile.Name, ground, start, top, brake, lat, reaction, bend, minUp, boosted * Dt);
            Object.DestroyImmediate(go);
            int index = Array.IndexOf(Profiles, profile);
            void Check(int metric, float actual)
            {
                float expected = Targets[index, metric];
                if (!float.IsFinite(actual) || Mathf.Abs(actual - expected) > .05f * expected)
                    throw new InvalidOperationException($"{profile.Name} metric {metric} expected {expected}, measured {actual}");
            }
            if (ground == SurfaceType.Asphalt)
            {
                Check(0, top);
                Check(1, start);
                Check(2, bend);
                Check(4, brake);
            }
            if (ground == SurfaceType.Sand) Check(3, bend);
            if (Mathf.Abs(boosted * Dt - 1.5f) > Dt + .001f)
                throw new InvalidOperationException("Unexpected boost time for " + profile.Name);
        }
    }
}
