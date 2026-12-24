using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Places the power-up boxes and coin trails around a generated track, and applies the magnet
    /// power by dragging nearby coins toward whoever is holding it.
    /// </summary>
    public class PowerUpManager : MonoBehaviour
    {
        public readonly List<PowerUpBox> Boxes = new List<PowerUpBox>();
        public readonly List<Coin> Coins = new List<Coin>();

        Transform _root;
        float _magnetTimer;

        public void BuildFor(BuiltTrack track)
        {
            Clear();
            if (track == null || track.Waypoints == null) return;

            _root = Build.Empty("PowerUps", transform).transform;
            var wp = track.Waypoints;

            // Pickups float at flight height on plane levels, just above the deck on the rest.
            bool sky = track.Definition.Vehicle == VehicleType.Plane;
            float boxHeight = sky ? 4.6f : 1.35f;
            float coinHeight = sky ? 4.4f : 0.95f;

            // Boxes sit in the SIDE lanes so the middle of the road — where the driver is
            // looking — stays clear. Grabbing one is a small, deliberate swerve. Only the sky
            // keeps a centre box: at altitude there is nothing behind it to hide.
            for (int i = 0; i < track.PowerUpWaypoints.Count; i++)
            {
                int index = track.PowerUpWaypoints[i];
                for (int lane = -1; lane <= 1; lane++)
                {
                    if (lane == 0 && !sky) continue;
                    Vector3 pos = wp.PointOffset(index, lane * (wp.Width * 0.30f)) + Vector3.up * boxHeight;
                    Boxes.Add(CreateBox(pos, _root));
                }
            }

            // Hidden coins reward anyone brave enough to take the dirt shortcut.
            for (int i = 0; i < track.ShortcutPoints.Count; i++)
                Coins.Add(CreateCoin(track.ShortcutPoints[i], _root));

            // Shorter, sparser coin trails snaking between the box rows.
            for (int i = 0; i < wp.Count; i += 3)
            {
                if ((i / 3) % 4 != 0) continue;
                float lane = Mathf.Sin(i * 0.35f) * (wp.Width * 0.30f);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 pos = wp.PointOffset(i + k, lane) + Vector3.up * coinHeight;
                    Coins.Add(CreateCoin(pos, _root));
                }
            }
        }

        public void Clear()
        {
            Boxes.Clear();
            Coins.Clear();
            if (_root != null) Build.SafeDestroy(_root.gameObject);
            _root = null;
        }

        void Update()
        {
            _magnetTimer -= Time.deltaTime;
            if (_magnetTimer > 0f) return;
            _magnetTimer = 0.15f;

            if (RaceManager.Instance == null || Coins.Count == 0) return;
            var racers = RaceManager.Instance.Racers;

            for (int i = 0; i < racers.Count; i++)
            {
                var car = racers[i] != null ? racers[i].Car : null;
                if (car == null || car.MagnetTimer <= 0f) continue;

                Vector3 p = car.transform.position;
                for (int c = 0; c < Coins.Count; c++)
                {
                    var coin = Coins[c];
                    if (coin == null) continue;
                    if ((coin.transform.position - p).sqrMagnitude < 26f * 26f)
                        coin.PullTowards(car.transform);
                }
            }
        }

        // ------------------------------------------------------------------------------
        public static PowerUpBox CreateBox(Vector3 position, Transform parent)
        {
            var go = new GameObject("PowerUpBox");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;

            // Smaller and more see-through than it used to be — a row of the old fat cubes at
            // windshield height could hide the obstacle right behind it.
            var visual = Build.Empty("Visual", go.transform);
            Build.Part("Cube", PrimitiveType.Cube, visual.transform, Vector3.zero,
                new Vector3(1.15f, 1.15f, 1.15f), MatFactory.Glass(new Color(1f, 0.85f, 0.25f), 0.30f));
            Build.Part("Core", PrimitiveType.Sphere, visual.transform, Vector3.zero,
                new Vector3(0.68f, 0.68f, 0.68f), MatFactory.Glow(new Color(1f, 0.55f, 0.15f), 2.5f));

            // Four glowing question-mark bars so the box reads at speed.
            for (int face = 0; face < 4; face++)
            {
                float angle = face * 90f;
                var mark = Build.Empty("Mark" + face, visual.transform);
                mark.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                Build.Part("Bar", PrimitiveType.Cube, mark.transform, new Vector3(0f, 0.11f, 0.60f),
                    new Vector3(0.15f, 0.50f, 0.04f), MatFactory.Glow(Color.white, 2f));
                Build.Part("Dot", PrimitiveType.Cube, mark.transform, new Vector3(0f, -0.34f, 0.60f),
                    new Vector3(0.15f, 0.15f, 0.04f), MatFactory.Glow(Color.white, 2f));
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.1f, 2.1f, 2.1f);
            col.isTrigger = true;

            var box = go.AddComponent<PowerUpBox>();
            box.Visual = visual.transform;
            return box;
        }

        public static Coin CreateCoin(Vector3 position, Transform parent)
        {
            var go = new GameObject("Coin");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;

            var visual = Build.Empty("Visual", go.transform);
            if (RealLook.Active && LookSettings.Current != LookTier.Classic)
            {
                // Stamped brass coin with rim and star: one mesh and one material for all coins.
                var real = Build.MeshObject("RealBrassCoin", visual.transform,
                    RealHazardMeshes.BrassCoin(WorldLook.CurrentTheme), RealHazardMeshes.RealCraftedMat(), false);
                real.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else
            {
                Build.Part("Disc", PrimitiveType.Cylinder, visual.transform, Vector3.zero,
                    new Vector3(0.70f, 0.06f, 0.70f), MatFactory.Glow(Palette.Gold, 1.4f));
                Build.Part("Rim", PrimitiveType.Cylinder, visual.transform, Vector3.zero,
                    new Vector3(0.78f, 0.04f, 0.78f), MatFactory.Solid(new Color(0.9f, 0.65f, 0.1f), 0.8f, 0.6f));
            }

            var col = go.AddComponent<SphereCollider>();
            col.radius = 1.0f;
            col.isTrigger = true;

            return go.AddComponent<Coin>();
        }
    }
}
