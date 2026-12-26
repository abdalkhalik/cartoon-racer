using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Live hierarchy and renderers built from a <see cref="CraftedAsset"/> via <see cref="MachineKit.Build"/>.
    /// </summary>
    public sealed class MachineInstance
    {
        public CraftedAsset Asset { get; private set; }
        public Transform[] Nodes { get; private set; }
        public MeshRenderer[] Renderers { get; private set; }
        public CraftedSection[] RendererSections { get; private set; }
        public MeshRenderer[] OpaqueRenderers { get; private set; }
        public MeshRenderer[] GlassRenderers { get; private set; }
        public bool IsHi { get; private set; }

        readonly Dictionary<string, MeshRenderer> _rendererBySection;
        readonly Dictionary<string, Transform> _nodeByNameIgnoreCase;

        internal MachineInstance(
            CraftedAsset asset,
            Transform[] nodes,
            MeshRenderer[] renderers,
            CraftedSection[] rendererSections,
            MeshRenderer[] opaqueRenderers,
            MeshRenderer[] glassRenderers,
            Dictionary<string, MeshRenderer> rendererBySection,
            bool isHi)
        {
            Asset = asset;
            Nodes = nodes;
            Renderers = renderers;
            RendererSections = rendererSections;
            OpaqueRenderers = opaqueRenderers;
            GlassRenderers = glassRenderers;
            _rendererBySection = rendererBySection;
            IsHi = isHi;

            _nodeByNameIgnoreCase = new Dictionary<string, Transform>(
                nodes != null ? nodes.Length : 0, StringComparer.OrdinalIgnoreCase);
            if (asset != null && asset.Nodes != null && nodes != null)
            {
                int count = Mathf.Min(asset.Nodes.Length, nodes.Length);
                for (int i = 0; i < count; i++)
                {
                    string n = asset.Nodes[i].Name;
                    if (!string.IsNullOrEmpty(n) && !_nodeByNameIgnoreCase.ContainsKey(n))
                        _nodeByNameIgnoreCase[n] = nodes[i];
                }
            }
        }

        /// <summary>Returns the Transform for the named node, or null if absent.</summary>
        public Transform Node(string name)
        {
            if (Asset == null || Nodes == null || string.IsNullOrEmpty(name)) return null;
            int idx = Asset.FindNode(name);
            if (idx >= 0 && idx < Nodes.Length) return Nodes[idx];
            Transform t;
            return _nodeByNameIgnoreCase != null && _nodeByNameIgnoreCase.TryGetValue(name, out t) ? t : null;
        }

        /// <summary>Returns the MeshRenderer for the named section, or null if absent.</summary>
        public MeshRenderer Section(string name)
        {
            if (_rendererBySection == null || string.IsNullOrEmpty(name)) return null;
            MeshRenderer mr;
            return _rendererBySection.TryGetValue(name, out mr) ? mr : null;
        }
    }

    /// <summary>
    /// Instantiates rigid/articulated crafted machines (e.g. <c>Machine_scrambler_hi/_lo</c>,
    /// <c>Machine_buggy_hi/_lo</c>) from a <see cref="CraftedAsset"/>: one Transform per node,
    /// one MeshRenderer per static section with cached shared meshes, glass sections separated
    /// onto <see cref="MatFactory.CraftedGlass"/>.
    /// </summary>
    public static class MachineKit
    {
        /// <summary>
        /// Set while a vehicle for a race at Medium is built: the player's machine and driver then use the lighter models
        /// the rivals have. The garage and High keep the finest ones.
        /// </summary>
        public static bool LightModels;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            LightModels = false;
        }

        const float Sin60 = 0.8660254f;
        const float Cos60 = 0.5f;

        /// <summary>
        /// Loads <c>Machine_&lt;machineName&gt;_hi</c> or <c>_lo</c>, falling back to <c>_hi</c>
        /// when <c>_lo</c> is absent. On Light tier (<see cref="LookTier.Classic"/>) and while
        /// <see cref="LightModels"/> is set always loads <c>_lo</c>.
        /// </summary>
        public static CraftedAsset LoadMachine(string machineName, bool hi)
        {
            if (string.IsNullOrEmpty(machineName)) return null;
            if (LightModels || LookSettings.Current == LookTier.Classic) hi = false;
            string prefix = "Machine_" + machineName;
            string baseName = prefix + (hi ? "_hi" : "_lo");
            string variant = RealLook.CraftedVariant(baseName);
            if (!string.Equals(variant, baseName, StringComparison.Ordinal))
            {
                CraftedAsset realAsset = CraftedAsset.Load(variant);
                if (realAsset != null) return realAsset;
            }
            if (!hi)
            {
                string hiName = prefix + "_hi";
                string hiVariant = RealLook.CraftedVariant(hiName);
                if (!string.Equals(hiVariant, hiName, StringComparison.Ordinal))
                {
                    CraftedAsset realHi = CraftedAsset.Load(hiVariant);
                    if (realHi != null) return realHi;
                }
            }

            CraftedAsset asset = CraftedAsset.Load(baseName);
            if (asset == null && !hi)
                asset = CraftedAsset.Load(prefix + "_hi");
            return asset;
        }

        /// <summary>
        /// Builds a crafted machine under <paramref name="parent"/>.
        /// Shadows are enabled on all opaque sections for <paramref name="hi"/>, on <c>body</c>
        /// only for Standard/Best lo-res rivals, and disabled on Light tier (which also merges
        /// glass sections as dark opaque onto the single machine material).
        /// </summary>
        public static MachineInstance Build(CraftedAsset asset, Transform parent, Color paint, bool hi)
        {
            if (asset == null || asset.Nodes == null || asset.Nodes.Length == 0 || asset.Sections == null)
                return null;

            bool isLight = LookSettings.Current == LookTier.Classic;
            if (isLight) hi = false;

            int nodeCount = asset.Nodes.Length;
            var nodeTransforms = new Transform[nodeCount];

            // Create all node GameObjects first so arbitrary parent ordering is safe.
            for (int i = 0; i < nodeCount; i++)
            {
                CraftedNode n = asset.Nodes[i];
                string nodeName = string.IsNullOrEmpty(n.Name) ? ("Node_" + i) : n.Name;
                var go = new GameObject(nodeName);
                nodeTransforms[i] = go.transform;
            }

            for (int i = 0; i < nodeCount; i++)
            {
                CraftedNode n = asset.Nodes[i];
                Transform nodeT = nodeTransforms[i];
                int parentIdx = n.Parent;
                if (parentIdx >= 0 && parentIdx < nodeCount && parentIdx != i)
                {
                    nodeT.SetParent(nodeTransforms[parentIdx], false);
                    nodeT.localPosition = n.BindPos - asset.Nodes[parentIdx].BindPos;
                }
                else
                {
                    nodeT.SetParent(parent, false);
                    nodeT.localPosition = n.BindPos;
                }
                nodeT.localRotation = Quaternion.identity;
                nodeT.localScale = Vector3.one;
            }

            int sectionCount = asset.Sections.Length;
            var allRenderers = new List<MeshRenderer>(sectionCount);
            var allSections = new List<CraftedSection>(sectionCount);
            var opaqueRenderers = new List<MeshRenderer>(sectionCount);
            var glassRenderers = new List<MeshRenderer>(2);
            var bySection = new Dictionary<string, MeshRenderer>(sectionCount, StringComparer.OrdinalIgnoreCase);

            Material opaqueMat = MatFactory.Crafted(paint, asset);
            Material glassMat = null;

            for (int s = 0; s < sectionCount; s++)
            {
                CraftedSection sec = asset.Sections[s];
                if (sec == null || sec.Skinned) continue;

                bool opaqueGlass = sec.Glass && isLight;
                Mesh mesh = opaqueGlass ? asset.BuildStaticOpaqueGlass(sec) : asset.BuildStatic(sec);
                if (mesh == null) continue;

                Transform host = (sec.NodeIndex >= 0 && sec.NodeIndex < nodeCount)
                    ? nodeTransforms[sec.NodeIndex]
                    : parent;

                string secName = string.IsNullOrEmpty(sec.Name) ? ("Section_" + s) : sec.Name;
                var partGo = new GameObject(secName + "_Mesh");
                partGo.transform.SetParent(host, false);
                partGo.transform.localPosition = Vector3.zero;
                partGo.transform.localRotation = Quaternion.identity;
                partGo.transform.localScale = Vector3.one;

                var mf = partGo.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                var mr = partGo.AddComponent<MeshRenderer>();
                if (sec.Glass && !opaqueGlass)
                {
                    if (glassMat == null) glassMat = MatFactory.CraftedGlass();
                    mr.sharedMaterial = glassMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    glassRenderers.Add(mr);
                }
                else
                {
                    mr.sharedMaterial = opaqueMat;
                    bool castShadow = !isLight && (hi || string.Equals(sec.Name, "body", StringComparison.OrdinalIgnoreCase));
                    mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = !isLight;
                    opaqueRenderers.Add(mr);
                }

                allRenderers.Add(mr);
                allSections.Add(sec);
                if (!string.IsNullOrEmpty(sec.Name) && !bySection.ContainsKey(sec.Name))
                    bySection[sec.Name] = mr;
            }

            if (allRenderers.Count == 0)
            {
                for (int i = 0; i < nodeCount; i++)
                {
                    if (asset.Nodes[i].Parent < 0 && nodeTransforms[i] != null)
                        CartoonRacer.Build.SafeDestroy(nodeTransforms[i].gameObject);
                }
                return null;
            }

            return new MachineInstance(
                asset,
                nodeTransforms,
                allRenderers.ToArray(),
                allSections.ToArray(),
                opaqueRenderers.ToArray(),
                glassRenderers.ToArray(),
                bySection,
                hi);
        }

        /// <summary>
        /// Partitions a built <see cref="MachineInstance"/>'s renderers onto <paramref name="visual"/>
        /// for paint, ghosting, brake glow and upgrade-part attachment.
        /// </summary>
        public static void BindVisualRenderers(CarVisual visual, MachineInstance built,
                                               string machineName, Color bodyColor, bool hi)
        {
            if (visual == null || built == null) return;

            bool isLight = LookSettings.Current == LookTier.Classic;
            if (isLight) hi = false;

            var bodyRenderers = new List<MeshRenderer>(built.OpaqueRenderers.Length);
            var glassRenderers = new List<MeshRenderer>(built.GlassRenderers.Length);
            var tailLightRenderers = new List<MeshRenderer>(1);
            var glowBrakeRenderers = new List<MeshRenderer>(1);

            for (int i = 0; i < built.Renderers.Length; i++)
            {
                MeshRenderer mr = built.Renderers[i];
                CraftedSection sec = built.RendererSections[i];
                if (mr == null || sec == null) continue;

                bool treatAsGlass = sec.Glass && !isLight;
                bool isTailSec = IsBrakeSectionName(sec.Name);
                if (isTailSec)
                {
                    if (SectionHasGlow(sec))
                    {
                        glowBrakeRenderers.Add(mr);
                        if (treatAsGlass) glassRenderers.Add(mr);
                        else bodyRenderers.Add(mr);
                    }
                    else
                    {
                        tailLightRenderers.Add(mr);
                    }
                    continue;
                }

                if (treatAsGlass) glassRenderers.Add(mr);
                else bodyRenderers.Add(mr);
            }

            if (tailLightRenderers.Count == 0 && glowBrakeRenderers.Count == 0)
            {
                for (int i = 0; i < built.Renderers.Length; i++)
                {
                    CraftedSection sec = built.RendererSections[i];
                    MeshRenderer mr = built.Renderers[i];
                    if (sec != null && mr != null && !sec.Glass &&
                        string.Equals(sec.Name, "body", StringComparison.OrdinalIgnoreCase) &&
                        SectionHasGlow(sec))
                    {
                        glowBrakeRenderers.Add(mr);
                        break;
                    }
                }
            }

            visual.CraftedBody = true;
            visual.CraftedMachine = built;
            visual.CraftedMachineName = machineName;
            visual.CraftedHi = hi;
            visual.CraftedFine = hi && !LightModels;
            visual.CurrentPaintColor = bodyColor;
            visual.SetCraftedBaseRenderers(
                bodyRenderers.ToArray(),
                glassRenderers.ToArray(),
                tailLightRenderers.ToArray(),
                glowBrakeRenderers.ToArray());
        }

        /// <summary>
        /// Creates 10 o'clock and 2 o'clock hand-grip Transforms directly under a crafted steering
        /// wheel node so hands track the rim through its full tilted rotation with closed-fist holes
        /// aligned along the rim tangent.
        /// </summary>
        /// <param name="steerNode">Steering wheel pivot node (bind position = wheel centre, identity rot).</param>
        /// <param name="rimRadius">Wheel rim radius in metres.</param>
        /// <param name="tiltFromUprightDeg">Tilt from vertical in degrees (top leans forward +Z).</param>
        public static void CreateSteeringGrips(Transform steerNode, float rimRadius, float tiltFromUprightDeg,
                                               out Transform gripL, out Transform gripR, out Vector3 steerAxis)
        {
            float rad = tiltFromUprightDeg * Mathf.Deg2Rad;
            float sinT = Mathf.Sin(rad);
            float cosT = Mathf.Cos(rad);

            // Orthonormal steering wheel basis: +X = 3 o'clock, wheelUp = 12 o'clock (leaning +Z),
            // steerAxis = column direction pointing forward-down into dash.
            Vector3 wheelRight = Vector3.right;
            Vector3 wheelUp = new Vector3(0f, cosT, sinT);
            steerAxis = new Vector3(0f, -sinT, cosT).normalized;

            Vector3 radL = (-wheelRight * Sin60 + wheelUp * Cos60).normalized; // 10 o'clock radial
            Vector3 radR = ( wheelRight * Sin60 + wheelUp * Cos60).normalized; //  2 o'clock radial

            gripL = null;
            gripR = null;
            if (steerNode == null) return;

            gripL = CartoonRacer.Build.Empty("RiderHand_L", steerNode, radL * rimRadius).transform;
            gripL.localRotation = Quaternion.LookRotation(steerAxis, radL);

            gripR = CartoonRacer.Build.Empty("RiderHand_R", steerNode, radR * rimRadius).transform;
            gripR.localRotation = Quaternion.LookRotation(steerAxis, radR);
        }

        /// <summary>Returns all MeshRenderers attached directly to <paramref name="node"/> (its own static sections).</summary>
        public static MeshRenderer[] RenderersOnNode(MachineInstance built, Transform node)
        {
            if (built == null || built.Renderers == null || node == null)
                return Array.Empty<MeshRenderer>();

            var list = new List<MeshRenderer>(2);
            for (int i = 0; i < built.Renderers.Length; i++)
            {
                MeshRenderer mr = built.Renderers[i];
                if (mr != null && mr.transform.parent == node)
                    list.Add(mr);
            }
            return list.ToArray();
        }

        static bool IsBrakeSectionName(string secName)
        {
            if (string.IsNullOrEmpty(secName)) return false;
            return secName.IndexOf("tail", StringComparison.OrdinalIgnoreCase) >= 0
                || secName.IndexOf("brake", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool SectionHasGlow(CraftedSection sec)
        {
            if (sec == null || sec.Extra == null) return false;
            for (int i = 0; i < sec.Extra.Length; i++)
            {
                if (sec.Extra[i].w > 0.05f) return true;
            }
            return false;
        }
    }
}
