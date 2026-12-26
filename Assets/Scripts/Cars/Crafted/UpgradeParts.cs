using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Attaches visible bought upgrade parts from <c>Resources/Crafted/Machine_&lt;name&gt;_up_hi/_up_lo.bytes</c>
    /// onto a crafted machine's live node hierarchy. Safe to call repeatedly (e.g. in the garage
    /// preview): replaces previous upgrade parts cleanly, preserves paint, ghosting and shadows
    /// (hi-res player machines only), and does nothing when the asset is missing or look is Classic.
    /// </summary>
    public static class UpgradeParts
    {
        enum UpgradeKind
        {
            None = 0,
            Engine,
            Tyres,
            Springs,
            Body
        }

        /// <summary>
        /// Applies cumulative upgrade levels (0..3) to <paramref name="visual"/>: step 2 shows
        /// both step 1 and step 2 parts. The parts come in the detail of the machine they sit on
        /// (<c>_up_hi</c> for the player's, <c>_up_lo</c> for rivals and the Light tier, which also gets
        /// dark opaque glass and no shadows); does nothing if upgrade files are absent.
        /// </summary>
        public static void Apply(CarVisual visual, int engine, int tyres, int springs, int body)
        {
            if (visual == null) return;
            if (!visual.CraftedBody || visual.CraftedMachine == null || string.IsNullOrEmpty(visual.CraftedMachineName))
                return;

            int lvlEngine = Mathf.Clamp(engine, 0, 3);
            int lvlTyres = Mathf.Clamp(tyres, 0, 3);
            int lvlSprings = Mathf.Clamp(springs, 0, 3);
            int lvlBody = Mathf.Clamp(body, 0, 3);

            // Nothing bought: only takes off what was mounted before, without reading the parts file.
            if (lvlEngine == 0 && lvlTyres == 0 && lvlSprings == 0 && lvlBody == 0)
            {
                visual.ClearUpgradeParts();
                return;
            }

            bool isLight = LookSettings.Current == LookTier.Classic;
            bool hiParts = !isLight && visual.CraftedHi;
            bool fineParts = hiParts && visual.CraftedFine;
            string partsName = "Machine_" + visual.CraftedMachineName + "_up";
            CraftedAsset upAsset = CraftedAsset.Load(partsName + (fineParts ? "_hi" : "_lo"))
                                ?? CraftedAsset.Load(partsName + (fineParts ? "_lo" : "_hi"));

            if (upAsset == null || upAsset.Nodes == null || upAsset.Nodes.Length == 0 || upAsset.Sections == null)
            {
                visual.ClearUpgradeParts();
                return;
            }

            MachineInstance machine = visual.CraftedMachine;
            int nodeCount = upAsset.Nodes.Length;

            // Parse upgrade metadata per node once for this Apply call.
            var nodeKind = new UpgradeKind[nodeCount];
            var nodeStep = new int[nodeCount];
            var nodeEnabled = new bool[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                UpgradeKind k;
                int st;
                if (TryParseUpgradeName(upAsset.Nodes[i].Name, out k, out st))
                {
                    nodeKind[i] = k;
                    nodeStep[i] = st;
                    nodeEnabled[i] = st <= LevelFor(k, lvlEngine, lvlTyres, lvlSprings, lvlBody);
                }
            }

            var spawnedRoots = new List<GameObject>(16);
            var spawnedNodeMap = new Dictionary<int, Transform>(16);
            var opaqueRenderers = new List<MeshRenderer>(16);
            var glassRenderers = new List<MeshRenderer>(2);

            Material opaqueMat = MatFactory.Crafted(visual.CurrentPaintColor, visual.CraftedMachine.Asset);
            Material glassMat = null;
            bool castOpaqueShadows = hiParts;

            for (int s = 0; s < upAsset.Sections.Length; s++)
            {
                CraftedSection sec = upAsset.Sections[s];
                if (sec == null || sec.Skinned) continue;

                int nIdx = sec.NodeIndex;
                UpgradeKind kind = UpgradeKind.None;
                int step = 0;

                if (nIdx >= 0 && nIdx < nodeCount && nodeKind[nIdx] != UpgradeKind.None)
                {
                    kind = nodeKind[nIdx];
                    step = nodeStep[nIdx];
                }
                else
                {
                    TryParseUpgradeName(sec.Name, out kind, out step);
                }

                if (kind == UpgradeKind.None) continue;
                if (step > LevelFor(kind, lvlEngine, lvlTyres, lvlSprings, lvlBody)) continue;

                bool opaqueGlass = sec.Glass && isLight;
                Mesh mesh = opaqueGlass ? upAsset.BuildStaticOpaqueGlass(sec) : upAsset.BuildStatic(sec);
                if (mesh == null) continue;

                Transform hostTransform;
                if (nIdx >= 0 && nIdx < nodeCount && nodeKind[nIdx] != UpgradeKind.None)
                {
                    hostTransform = GetOrCreateUpgradeNode(
                        upAsset, machine, visual.Root, nIdx, nodeKind, nodeEnabled,
                        spawnedNodeMap, spawnedRoots);
                }
                else
                {
                    // Section named up_* attached directly to a machine node: mount under a tracked
                    // container on that machine node so ClearUpgradeParts cleans it up cleanly.
                    Transform machineHost = ResolveMachineHost(upAsset, machine, visual.Root, nIdx, nodeKind);
                    if (machineHost == null) continue;
                    var holder = new GameObject((string.IsNullOrEmpty(sec.Name) ? ("Up_" + s) : sec.Name) + "_Root");
                    holder.transform.SetParent(machineHost, false);
                    holder.transform.localPosition = Vector3.zero;
                    holder.transform.localRotation = Quaternion.identity;
                    holder.transform.localScale = Vector3.one;
                    spawnedRoots.Add(holder);
                    hostTransform = holder.transform;
                }

                if (hostTransform == null) continue;

                string secName = string.IsNullOrEmpty(sec.Name) ? ("UpSection_" + s) : sec.Name;
                var partGo = new GameObject(secName + "_Mesh");
                partGo.transform.SetParent(hostTransform, false);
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
                    mr.shadowCastingMode = castOpaqueShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = !isLight;
                    opaqueRenderers.Add(mr);
                }
            }

            visual.SetUpgradeParts(
                spawnedRoots.ToArray(),
                opaqueRenderers.ToArray(),
                glassRenderers.ToArray());
        }

        static Transform GetOrCreateUpgradeNode(
            CraftedAsset upAsset,
            MachineInstance machine,
            Transform fallbackRoot,
            int nodeIdx,
            UpgradeKind[] nodeKind,
            bool[] nodeEnabled,
            Dictionary<int, Transform> spawnedNodeMap,
            List<GameObject> spawnedRoots)
        {
            Transform existing;
            if (spawnedNodeMap.TryGetValue(nodeIdx, out existing))
                return existing;

            CraftedNode node = upAsset.Nodes[nodeIdx];
            int parentIdx = node.Parent;

            Transform parentT;
            Vector3 parentBindPos;
            bool isRootSpawn = true;

            if (parentIdx >= 0 && parentIdx < upAsset.Nodes.Length && parentIdx != nodeIdx &&
                nodeKind[parentIdx] != UpgradeKind.None && nodeEnabled[parentIdx])
            {
                // Nested upgrade child under another enabled upgrade node.
                parentT = GetOrCreateUpgradeNode(
                    upAsset, machine, fallbackRoot, parentIdx, nodeKind, nodeEnabled,
                    spawnedNodeMap, spawnedRoots);
                parentBindPos = upAsset.Nodes[parentIdx].BindPos;
                isRootSpawn = false;
            }
            else
            {
                int hostIdx;
                parentT = ResolveMachineHostWithIndex(upAsset, machine, fallbackRoot, parentIdx, nodeKind, out hostIdx);
                parentBindPos = (hostIdx >= 0 && hostIdx < upAsset.Nodes.Length)
                    ? upAsset.Nodes[hostIdx].BindPos
                    : Vector3.zero;
            }

            if (parentT == null) return null;

            string goName = string.IsNullOrEmpty(node.Name) ? ("UpNode_" + nodeIdx) : node.Name;
            var go = new GameObject(goName);
            go.transform.SetParent(parentT, false);
            go.transform.localPosition = node.BindPos - parentBindPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            spawnedNodeMap[nodeIdx] = go.transform;
            if (isRootSpawn) spawnedRoots.Add(go);
            return go.transform;
        }

        static Transform ResolveMachineHost(CraftedAsset upAsset, MachineInstance machine,
                                            Transform fallbackRoot, int startIdx, UpgradeKind[] nodeKind)
        {
            int unused;
            return ResolveMachineHostWithIndex(upAsset, machine, fallbackRoot, startIdx, nodeKind, out unused);
        }

        static Transform ResolveMachineHostWithIndex(CraftedAsset upAsset, MachineInstance machine,
                                                     Transform fallbackRoot, int startIdx,
                                                     UpgradeKind[] nodeKind, out int matchedUpIdx)
        {
            matchedUpIdx = -1;
            int idx = startIdx;
            int guard = upAsset.Nodes.Length;

            while (idx >= 0 && idx < upAsset.Nodes.Length && guard-- > 0)
            {
                if (nodeKind[idx] == UpgradeKind.None)
                {
                    string hostName = upAsset.Nodes[idx].Name;
                    Transform found = machine.Node(hostName);
                    if (found != null)
                    {
                        matchedUpIdx = idx;
                        return found;
                    }
                }
                int next = upAsset.Nodes[idx].Parent;
                if (next == idx) break;
                idx = next;
            }

            Transform body = machine.Node("body");
            if (body != null) return body;
            return fallbackRoot;
        }

        static int LevelFor(UpgradeKind kind, int engine, int tyres, int springs, int body)
        {
            switch (kind)
            {
                case UpgradeKind.Engine:  return engine;
                case UpgradeKind.Tyres:   return tyres;
                case UpgradeKind.Springs: return springs;
                case UpgradeKind.Body:    return body;
                default:                  return 0;
            }
        }

        /// <summary>
        /// Parses <c>up_&lt;kind&gt;_&lt;step&gt;</c> or <c>up_&lt;kind&gt;_&lt;step&gt;_&lt;suffix&gt;</c>
        /// (case-insensitive), where kind is engine/tyres/springs/body and step is 1..3.
        /// </summary>
        static bool TryParseUpgradeName(string name, out UpgradeKind kind, out int step)
        {
            kind = UpgradeKind.None;
            step = 0;
            if (string.IsNullOrEmpty(name) || name.Length < 6) return false;
            if (!name.StartsWith("up_", StringComparison.OrdinalIgnoreCase)) return false;

            int secondUnderscore = name.IndexOf('_', 3);
            if (secondUnderscore <= 3 || secondUnderscore + 1 >= name.Length) return false;

            string kindStr = name.Substring(3, secondUnderscore - 3);
            if (string.Equals(kindStr, "engine", StringComparison.OrdinalIgnoreCase))
                kind = UpgradeKind.Engine;
            else if (string.Equals(kindStr, "tyres", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(kindStr, "tires", StringComparison.OrdinalIgnoreCase))
                kind = UpgradeKind.Tyres;
            else if (string.Equals(kindStr, "springs", StringComparison.OrdinalIgnoreCase))
                kind = UpgradeKind.Springs;
            else if (string.Equals(kindStr, "body", StringComparison.OrdinalIgnoreCase))
                kind = UpgradeKind.Body;
            else
                return false;

            int thirdUnderscore = name.IndexOf('_', secondUnderscore + 1);
            string stepStr = thirdUnderscore > 0
                ? name.Substring(secondUnderscore + 1, thirdUnderscore - (secondUnderscore + 1))
                : name.Substring(secondUnderscore + 1);

            int parsed;
            if (!int.TryParse(stepStr, out parsed) || parsed < 1 || parsed > 3)
            {
                kind = UpgradeKind.None;
                return false;
            }

            step = parsed;
            return true;
        }
    }
}
