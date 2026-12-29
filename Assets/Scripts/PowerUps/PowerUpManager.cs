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
                    if (lane == 0 && !sky && RelayCourse.PickupRise(track, index) < 3f) continue;
                    Vector3 pos = wp.PointOffset(index, lane * (wp.Width * 0.30f)) + Vector3.up * (boxHeight + RelayCourse.PickupRise(track, index));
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
                    Vector3 pos = wp.PointOffset(i + k, lane) + Vector3.up * (coinHeight + RelayCourse.PickupRise(track, i + k));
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
            var racers = RaceManager.Instance.Competitors;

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

            var visual = Build.Empty("Visual", go.transform);
            PowerHardware.Module(visual.transform);
            foreach (Renderer part in visual.GetComponentsInChildren<Renderer>(true)) part.gameObject.layer = GraphicsQuality.SmallThings;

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
                Build.NoShadowRecursive(Build.MeshObject("Coin", visual.transform,
                    PowerHardware.LightCoin(), PaintedMesh.Material, false));
            }
            // On weak phones the camera leaves out the coins that are only a dot far down the road.
            foreach (Transform part in visual.transform) part.gameObject.layer = GraphicsQuality.SmallThings;

            var col = go.AddComponent<SphereCollider>();
            col.radius = 1.0f;
            col.isTrigger = true;

            return go.AddComponent<Coin>();
        }
    }
}
