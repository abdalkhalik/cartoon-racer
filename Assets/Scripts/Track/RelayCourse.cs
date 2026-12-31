using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    // Each relay is a single continuous circuit. The pier, channel and air lane
    // share checkpoint distances so a switch never restarts a racer's clock.
    public static class RelayCourse
    {
        public static readonly string[] Names = { "Sugar Coast", "Storm Harbour", "Sunset Delta" };
        public const int Gate = 7;
        public static int ThemeLevel(int route) => route == 0 ? 5 : route == 1 ? 6 : 10;
        const float DeckHeight = .72f;
        public static float Skill(int route) => .38f + .22f * route;

        public static TrackDefinition Create(int route)
        {
            var def = route == 0 ? TrackDefinition.CandyBay() :
                      route == 1 ? TrackDefinition.ThunderBay() : TrackDefinition.ChocoRapids();
            def.Name = Names[route];
            def.RelayIndex = route;
            def.Laps = 1;
            def.Width = 24;
            def.AuthoredStart = true;
            var points = new Vector3[36];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i * 2 * Mathf.PI / points.Length;
                float x = Mathf.Cos(a), z = Mathf.Sin(a);
                // Sweeping bay, offset harbour and a double bend on the delta.
                points[i] = route == 0 ? new Vector3(200 * (1 - x), 0, 245 * z) :
                            route == 1 ? new Vector3(246 * (1 - x) + 46 * (1 - Mathf.Cos(2 * a)), 0, 245 * z + 21 * Mathf.Sin(3 * a)) :
                            new Vector3(250 * (1 - x) + 49 * (1 - Mathf.Cos(3 * a)), 0, 308 * z);
            }
            def.ControlPoints = points;
            return def;
        }

        public static float PickupRise(BuiltTrack track, int i)
        {
            if (track.Definition.RelayIndex < 0) return 0;
            i %= track.Waypoints.Count;
            if (i < track.Checkpoints[Gate].WaypointIndex) return DeckHeight;
            return i < track.Checkpoints[Gate * 2].WaypointIndex ? 0 : 3.35f;
        }

        /// <summary>
        /// How far the driving surface lies above the course at this point: the pier of the first leg stands over the
        /// water, also behind the start line. Everything that is laid on the road has to add it.
        /// </summary>
        public static float DeckRise(BuiltTrack track, int i)
        {
            if (track == null || track.Definition.RelayIndex < 0) return 0;
            i = track.Waypoints.Wrap(i);
            return i <= track.Checkpoints[Gate].WaypointIndex + 1 || i >= track.Waypoints.Count - PierBehindStart ? DeckHeight : 0;
        }

        const int PierBehindStart = 18; // points

        public static void BuildRoute(BuiltTrack track)
        {
            var wp = track.Waypoints;
            float half = wp.Width * .5f;
            int water = track.Checkpoints[Gate].WaypointIndex;
            int sky = track.Checkpoints[Gate * 2].WaypointIndex;
            var centers = new List<Vector3>();
            var rights = new List<Vector3>();
            var root = Build.Empty("Relay", track.Root).transform;
            Color white = new Color(.96f, .97f, 1f);
            Color aqua = new Color(.02f,.82f,1f);
            Color gold = new Color(1,.6f,.04f);
            var paint = MatFactory.Solid(white);
            for (int i = -PierBehindStart; i <= water + 1; i++)
            {
                centers.Add(wp.Point(i));
                rights.Add(wp.Right(i));
                if (i % 4 != 0) continue;
                var stripe = Build.Part("Dash", PrimitiveType.Cube, root,
                    wp.Point(i) + Vector3.up * DeckHeight, new Vector3(.21f, .055f, 4f), paint);
                stripe.transform.rotation = Quaternion.LookRotation(wp.Forward(i));
            }
            void Ribbon(float left, float right, float height, Color col, bool solid)
            {
                var mesh = TrackBuilder.OpenRibbon(centers, rights, left, right, height, 6);
                // The lane planner exempts Road colliders from obstacle avoidance.
                // The raised deck otherwise blocks every lane at wheel height.
                Build.MeshObject(solid ? "Road" : "Stripe", root, mesh, MatFactory.Solid(col), solid);
            }
            // Guard rails sit 2 m outside the painted lanes. A slide must never drop the
            // suspension onto the water mesh below the pier and pin a car against its edge.
            const float shoulder = 2.25f;
            Ribbon(-half-shoulder, half+shoulder, DeckHeight, new Color(.21f,.25f,.30f), true);
            Ribbon(-half+.35f,-half+.68f,DeckHeight+.025f,aqua,false);
            Ribbon(half-.68f,half-.35f,DeckHeight+.025f,aqua,false);
            for (int i = 0; i < track.StartGrid.Count; i++)
            {
                Pose pose = track.StartGrid[i];
                track.StartGrid[i] = new Pose(pose.position + Vector3.up * DeckHeight, pose.rotation);
            }

            void Arch(int index, Color color, string label)
            {
                var gate = Build.Empty(label,root,wp.Point(index)).transform;
                gate.rotation = Quaternion.LookRotation(wp.Forward(index));
                var neon = MatFactory.Glow(color,1.5f);
                var dark = MatFactory.Solid(new Color(.05f,.09f,.16f),.7f,.45f);
                foreach (int side in new[] { -1, 1 })
                {
                    Build.Part("Pylon",PrimitiveType.Cube,gate,new Vector3(side * half,4,0),new Vector3(1,10,1),dark);
                    Build.Part("Beacon",PrimitiveType.Cube,gate,new Vector3(side * half,4,-.53f),new Vector3(.54f,10,.12f),neon);
                    for (int j=0; j<3; j++)
                        Build.Part("Guide",PrimitiveType.Cube,gate,new Vector3(side * (half-1.7f-j*1.7f),8.8f,0),
                            new Vector3(.82f,1.15f,.8f), neon, new Vector3(0,0,-side*29));
                }
                Build.Part("Beam",PrimitiveType.Cube,gate,new Vector3(0,8,0),new Vector3(half*2,.45f,1),neon);
                Build.Part("Panel",PrimitiveType.Cube,gate,new Vector3(0,8.6f,0),new Vector3(10,2.5f,1.08f),dark);
                var text = Build.Empty("Next vehicle",gate,new Vector3(0,8.6f,-.57f)).AddComponent<TextMesh>();
                text.anchor = TextAnchor.MiddleCenter;
                text.fontSize = 84;
                text.characterSize = .23f;
                text.color = color;
                text.text = label;
            }
            Arch(water, aqua, "BOAT");
            Arch(sky, gold, "PLANE");
            for (int i = sky + 10; i < wp.Count - 18; i += 16)
            {
                var ring = Build.Empty("Flight ring",root,wp.Point(i)+Vector3.up*5.4f).transform;
                ring.rotation = Quaternion.LookRotation(wp.Forward(i));
                var line = ImpactFX.Line(ring, gold,.28f,49);
                line.endWidth = .28f;
                for (int j=0; j<=48; j++)
                {
                    float angle = j * Mathf.PI / 24;
                    line.SetPosition(j,new Vector3(Mathf.Cos(angle)*half,Mathf.Sin(angle)*5.1f,0));
                }
            }
        }
    }
}
