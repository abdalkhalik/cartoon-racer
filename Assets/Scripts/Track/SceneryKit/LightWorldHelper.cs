using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Helpers for the Light graphics tier (<see cref="LookTier.Classic"/>):
    /// upgrades the TrackBuilder/TrackDecorator worlds to the same sculpted style as Standard
    /// using coarse terrain, 60 % lowest-crown trees, shadow-free scenery and clean road ribbons
    /// while leaving every physics collider intact.
    /// </summary>
    public static class LightWorldHelper
    {
        static int _treeSeq;
        static int _clutterSeq;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _treeSeq = 0;
            _clutterSeq = 0;
        }

        public static bool IsLight => LookSettings.Current == LookTier.Classic;

        public static void ResetCounters()
        {
            _treeSeq = 0;
            _clutterSeq = 0;
        }

        /// <summary>Keeps 60 % of trees on Light (3 of every 5) and 100 % on Standard/Best.</summary>
        public static bool KeepTreeOnLight()
        {
            if (!IsLight) return true;
            return (_treeSeq++ % 5) < 3;
        }

        /// <summary>Keeps 40 % of tiny ground-cover micro-clutter on Light and 100 % on Standard/Best.</summary>
        public static bool KeepClutterOnLight()
        {
            if (!IsLight) return true;
            return (_clutterSeq++ % 5) < 2;
        }

        public static bool IsTreeMesh(Mesh mesh)
        {
            if (mesh == null) return false;
            string n = mesh.name;
            if (string.IsNullOrEmpty(n)) return false;
            return n.IndexOf("Broadleaf", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Conifer", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("ForestTall", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("ForestYoung", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("ForestCanopy", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("ForestFar", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("MeadowFar", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Mangrove", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("DeadSnag", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Palm", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("CoastalPine", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("LollipopTree", System.StringComparison.Ordinal) >= 0;
        }

        public static bool IsMicroClutterMesh(Mesh mesh)
        {
            if (mesh == null) return false;
            string n = mesh.name;
            if (string.IsNullOrEmpty(n)) return false;
            return n.IndexOf("Grass", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Wildflower", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Fern", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Mushroom", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Reeds", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("LilyPad", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Sprinkle", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Bush", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Shrub", System.StringComparison.Ordinal) >= 0
                || n.IndexOf("Tumbleweed", System.StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// Prepares a land track for the Light sculpted look: builds coarse visual terrain,
        /// hides the flat fallback Ground/Shoulder/Wall renderers (keeping every collider intact),
        /// and disables shadow casting/receiving on track surface meshes.
        /// </summary>
        public static void PrepareLandTrackForLight(Transform trackRoot, TrackDefinition def,
                                                    List<Vector3> centers, List<Vector3> rights)
        {
            if (!IsLight || trackRoot == null || def == null || centers == null || centers.Count < 4)
                return;

            Transform surfaces = trackRoot.Find("Surfaces");
            if (surfaces != null)
            {
                if (surfaces.Find("VisualTerrain") == null)
                {
                    List<Vector3> shortcutPts = ExtractShortcutPoints(trackRoot, def);
                    TrackTerrain.Build(surfaces, def, centers, shortcutPts, rights);
                }

                DisableRenderer(surfaces.Find("Ground"));
                DisableRenderer(surfaces.Find("Shoulder_L"));
                DisableRenderer(surfaces.Find("Shoulder_R"));
                DisableShadowsInHierarchy(surfaces);
            }

            Transform walls = trackRoot.Find("Walls");
            if (walls != null)
            {
                DisableRenderer(walls.Find("Wall_L"));
                DisableRenderer(walls.Find("Wall_R"));
            }

            DisableShadowsInHierarchy(trackRoot.Find("StartFinish"));
            DisableShadowsInHierarchy(trackRoot.Find("Shortcut"));
        }

        /// <summary>
        /// Upgrades the five worlds handled directly inside read-only <c>TrackDecorator</c>
        /// (Plane, Water, SunnyMeadow, CandyCanyon, RobotFactory) from primitive placeholders to
        /// the Light sculpted look right after <c>TrackDecorator.Decorate</c> runs.
        /// </summary>
        public static void UpgradeTrackDecoratorWorldIfNeeded(Transform trackRoot, TrackDefinition def,
                                                              List<Vector3> centers, List<Vector3> rights)
        {
            if (!IsLight || trackRoot == null || def == null || centers == null || centers.Count < 4)
                return;

            bool isPlane = def.Vehicle == VehicleType.Plane;
            bool isWater = def.Vehicle.IsWater();
            bool isDirectLand = !isPlane && !isWater
                && (def.Theme == TrackTheme.SunnyMeadow
                    || def.Theme == TrackTheme.CandyCanyon
                    || def.Theme == TrackTheme.RobotFactory);

            if (!isPlane && !isWater && !isDirectLand)
            {
                DisableShadowsInHierarchy(trackRoot.Find("StartFinish"));
                return;
            }

            Transform scenery = trackRoot.Find("Scenery");
            if (scenery == null)
            {
                var scGo = new GameObject("Scenery");
                scenery = scGo.transform;
                scenery.SetParent(trackRoot, false);
            }

            if (scenery.Find("_LightUpgraded") != null)
                return;

            // Detach and deactivate primitive placeholders immediately so same-frame physics/audits never see them.
            for (int i = scenery.childCount - 1; i >= 0; i--)
            {
                Transform child = scenery.GetChild(i);
                child.SetParent(null, false);
                child.gameObject.SetActive(false);
                Build.SafeDestroy(child.gameObject);
            }

            var marker = new GameObject("_LightUpgraded");
            marker.transform.SetParent(scenery, false);

            ResetCounters();
            Random.State previous = Random.state;
            Random.InitState(def.Name != null ? def.Name.GetHashCode() : 17);

            try
            {
                if (isPlane)
                {
                    Transform surfaces = trackRoot.Find("Surfaces");
                    if (surfaces != null)
                    {
                        DisableRenderer(surfaces.Find("Road"));
                        DisableRenderer(surfaces.Find("Shoulder_L"));
                        DisableRenderer(surfaces.Find("Shoulder_R"));
                        DisableRenderer(surfaces.Find("EdgeLine_L"));
                        DisableRenderer(surfaces.Find("EdgeLine_R"));
                        DisableRenderer(surfaces.Find("LaneDash_L"));
                        DisableRenderer(surfaces.Find("LaneDash_R"));
                    }
                    Transform walls = trackRoot.Find("Walls");
                    if (walls != null)
                    {
                        DisableRenderer(walls.Find("Wall_L"));
                        DisableRenderer(walls.Find("Wall_R"));
                    }
                    DisableShadowsInHierarchy(trackRoot.Find("StartFinish"));
                    WaterSkyDecorator.DecorateSkyLevel(scenery, def, centers, rights);
                }
                else if (isWater)
                {
                    Transform walls = trackRoot.Find("Walls");
                    if (walls != null)
                    {
                        DisableRenderer(walls.Find("Wall_L"));
                        DisableRenderer(walls.Find("Wall_R"));
                    }
                    DisableShadowsInHierarchy(trackRoot.Find("StartFinish"));
                    WaterSkyDecorator.DecorateWaterLevel(scenery, def, centers, rights);
                }
                else
                {
                    PrepareLandTrackForLight(trackRoot, def, centers, rights);
                    if (def.Theme == TrackTheme.SunnyMeadow)
                        GreenWorldDecorator.DecorateSunnyMeadow(scenery, def, centers, rights);
                    else if (def.Theme == TrackTheme.CandyCanyon)
                        CandyFactoryDecorator.DecorateCandyCanyon(scenery, def, centers, rights);
                    else if (def.Theme == TrackTheme.RobotFactory)
                        CandyFactoryDecorator.DecorateRobotFactory(scenery, def, centers, rights);
                }
            }
            finally
            {
                Random.state = previous;
            }
        }

        static List<Vector3> ExtractShortcutPoints(Transform trackRoot, TrackDefinition def)
        {
            Transform dirtTr = trackRoot.Find("Shortcut/DirtPath");
            if (dirtTr == null) return null;

            var mr = dirtTr.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = MatFactory.TrackSurface(MatFactory.TrackSurfaceKind.Dirt,
                    Palette.Darker(def.Ground, 0.45f), def.Ground, def.DecorB, true);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            var mf = dirtTr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return null;
            Vector3[] verts = mf.sharedMesh.vertices;
            if (verts == null || verts.Length < 4) return null;

            int samples = verts.Length / 2;
            var pts = new List<Vector3>(samples);
            for (int i = 0; i < samples; i++)
                pts.Add((verts[i * 2] + verts[i * 2 + 1]) * 0.5f + Vector3.up * 1.1f);
            return pts;
        }

        static void DisableRenderer(Transform tr)
        {
            if (tr == null) return;
            var mr = tr.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        public static void DisableShadowsInHierarchy(Transform root)
        {
            if (root == null) return;
            var rends = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                rends[i].shadowCastingMode = ShadowCastingMode.Off;
                rends[i].receiveShadows = false;
            }
        }
    }
}
