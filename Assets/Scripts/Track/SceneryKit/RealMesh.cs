using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Helpers for assigning shared solid + leaf-card materials to real-look scenery meshes
    /// (submesh 0 = solid surface, submesh 1 = <see cref="RealLook.Leaves"/>).
    /// </summary>
    public static class RealMesh
    {
        static readonly Dictionary<Material, Material[]> PairCache = new Dictionary<Material, Material[]>();
        static Material[] _nullSolidPair;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PairCache.Clear();
            _nullSolidPair = null;
        }

        public static bool HasLeaves(Mesh mesh)
        {
            return mesh != null && mesh.subMeshCount > 1;
        }

        public static void SetMaterials(MeshRenderer mr, Mesh mesh, Material solid)
        {
            if (mr == null) return;

            if (HasLeaves(mesh))
            {
                Material leaves = RealLook.Leaves();
                if (solid == null)
                {
                    if (_nullSolidPair == null || _nullSolidPair[1] != leaves)
                        _nullSolidPair = new Material[] { null, leaves };
                    mr.sharedMaterials = _nullSolidPair;
                    return;
                }

                Material[] pair;
                if (!PairCache.TryGetValue(solid, out pair) || pair[1] != leaves)
                {
                    pair = new Material[] { solid, leaves };
                    PairCache[solid] = pair;
                }
                mr.sharedMaterials = pair;
            }
            else
            {
                mr.sharedMaterial = solid;
            }
        }
    }
}
