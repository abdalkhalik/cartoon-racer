using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Makes the pictures, meshes and pooled effects of the powers and of the driving while the track is still loading, and
    /// draws the special ones once during the countdown. On a weak phone the first oil film or storm used to hold up the race.
    /// </summary>
    internal sealed class PowerWarmup : MonoBehaviour
    {
        const float Tiny = .0002f; // far below one point of the screen, but the graphics card has to get everything ready
        const int Frames = 3;

        /// <param name="water">A relay: the land vehicle of the start changes to a boat and then to a plane.</param>
        /// <param name="track">Nothing in the arena.</param>
        internal static void Begin(VehicleType vehicle, bool water, BuiltTrack track)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            bool plane = vehicle == VehicleType.Plane;
            bool land = !plane && !vehicle.IsWater();

            var luck = Random.state; // the race must roll as if nothing had been shown
            var stage = new GameObject("Power warm-up").AddComponent<PowerWarmup>();
            Transform root = stage.transform;
            PowerHardware.Rocket(Child(root));
            ShowTornado(Child(root));
            Film(Child(root), true);
            RaceField.Ring(Child(root), 1, Color.cyan);
            if (land && vehicle != VehicleType.Tank) Film(Child(root), false);
            if (vehicle == VehicleType.Tank) PowerSurfaces.ImpactBarrier(Child(root), 9);
            if (plane) PowerSurfaces.Storm(Child(root));
            if (water || vehicle.IsWater()) PowerSurfaces.Whirlpool(Child(root));
            if (water) PowerSurfaces.Storm(Child(root)); // the relay flies its last leg
            Build.MeshObject("Ice", Child(root), PowerUpMeshes.IceShell(), PowerSurfaces.WheelIce, false);
            PowerUpEffects.MineModel(Child(root), out _);
            Build.MeshObject("Flame", Child(root), FX.QuadMesh(), BoostLook.FlameMaterial, false);
            Build.MeshObject("Lamp line", Child(root), FX.QuadMesh(), BoostLook.LineMaterial(BoostLook.LineKind.Lamp), false);
            Build.MeshObject("Air line", Child(root), FX.QuadMesh(), BoostLook.LineMaterial(BoostLook.LineKind.Air), false);
            if (land && LookSettings.Current != LookTier.Classic)
            {
                PowerUpEffects.PeelModel(Child(root));
                PowerUpEffects.OilModel(Child(root));
            }
            foreach (PowerUpType power in System.Enum.GetValues(typeof(PowerUpType)))
                if (water || PowerUpTable.Suited(power, vehicle) == power) PowerUpIcons.Get(power);
            if (vehicle == VehicleType.Tank) TankShell.Model(Child(root));
            if (track == null)
            {
                BulletVolley.Model(Child(root));
                BattleWeapons.ArrowModel(Child(root));
                SwordGuard.Model(Child(root));
            }
            ImpactFX.FillPool();
            Driving(water || vehicle.IsWater(), track);
            root.localScale = Vector3.one * Tiny;

            // The particle systems are kept and used again, so they only have to be made once. Deep under the track nobody sees them.
            Vector3 away = Vector3.down * 900f;
            for (int i = 0; i < 6; i++)
                FX.Burst(away, new Color(.45f, .43f, .4f), 4, 1f, .3f, .1f);
            for (int i = 0; i < 4; i++)
            {
                FX.Burst(away, Palette.Gold, 4, 1f, .3f, .1f);
                FX.Burst(away, new Color(1f, .52f, .1f), 4, 1f, .3f, .1f);
            }
            if (LookSettings.Current != LookTier.Classic)
            {
                for (int i = 0; i < 2; i++)
                {
                    PowerUpVFX.Explosion(away);
                    PowerUpVFX.Shockwave(away, Vector3.up, 4f);
                    PowerUpVFX.IceShatter(away);
                    PowerUpVFX.FreezeImpact(away);
                    PowerUpVFX.BoxCollectPop(away, Palette.Gold);
                    PowerUpVFX.TeleportPortal(away, Vector3.forward, i == 0);
                }
            }
            Random.state = luck;
        }

        /// <summary>What wheels, water, shields and the air of the track draw. Each picture is made at its first use.</summary>
        static void Driving(bool water, BuiltTrack track)
        {
            _ = FXTextures.HexGrid;
            _ = FXTextures.FresnelRim;
            _ = FXTextures.ScorchMark;
            _ = FXTextures.PortalSwirl;
            _ = FXTextures.VortexRing;
            _ = FXTextures.LeafFlake;
            _ = FXTextures.Droplet;
            _ = FXTextures.SoftRing;
            _ = FXTextures.SparkStreak;
            _ = FXTextures.Spark;
            if (LookSettings.Current == LookTier.Classic) return;

            SkidMarks.Prepare();
            if (water && track != null) WaterWakeMarks.Prepare(track);
            if (!RealLook.Active) return;
            _ = FXTextures.RealPuffs;
            _ = FXTextures.RealDustSheet; // by far the most work: up to 0.4 seconds
            _ = FXTextures.RealSliver;
            WheelFX.PrepareLensDrops();
        }

        static Transform Child(Transform root) => Build.Empty("Item", root).transform;

        static void ShowTornado(Transform root)
        {
            PowerSurfaces.Tornado(out Material disc, out Material band);
            Build.MeshObject("Swirl", root, FX.HorizontalQuadMesh(), disc, false);
            Build.MeshObject("Band", root, PowerUpMeshes.TornadoBand(), band, false);
        }

        /// <summary>A strip with the same kind of points as the film a power lays on the road.</summary>
        static void Film(Transform root, bool ice)
        {
            var strip = new Mesh { name = "Film sample" };
            strip.SetVertices(new[] { Vector3.zero, Vector3.right, Vector3.forward, Vector3.right + Vector3.forward });
            strip.SetUVs(0, new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one });
            strip.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            strip.RecalculateNormals();
            Build.MeshObject("Film", root, strip, PowerSurfaces.Track(ice), false).AddComponent<OwnMesh>();
        }

        IEnumerator Start()
        {
            for (int i = 0; i < Frames; i++) yield return null;
            Destroy(gameObject);
        }

        void LateUpdate()
        {
            Camera view = Camera.main;
            if (view != null) transform.position = view.transform.position + view.transform.forward * 4f;
        }
    }
}
