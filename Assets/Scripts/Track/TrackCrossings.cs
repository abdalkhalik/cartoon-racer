using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    // A two-level road shares an XZ footprint, but never a driving surface.
    internal sealed class TrackCrossings
    {
        internal readonly bool[] Deck;
        internal readonly bool[] Below;
        internal readonly List<Vector3> TerrainLine;
        readonly List<Vector3> _road;
        readonly int _top, _bottom;
        internal int UpperIndex => _top;

        internal TrackCrossings(List<Vector3> road)
        {
            _road = road;
            int n = road.Count;
            Deck = new bool[n];
            Below = new bool[n];
            TerrainLine = new List<Vector3>(road);
            float nearest = float.MaxValue;
            // Only the two authored overpasses need this pass at build time.
            for (int i = 0; i < n; ++i)
            {
                for (int j = i + 35; j <= i + n - 35; ++j)
                {
                    int lower = j % n;
                    Vector3 delta = road[i] - road[lower];
                    if (delta.y <= 3.5f) continue;
                    float d2 = delta.x * delta.x + delta.z * delta.z;
                    if (d2 >= 900f) continue;
                    Deck[i] = true;
                    Below[lower] = true;
                    if (d2 >= nearest) continue;
                    nearest = d2;
                    _top = i;
                    _bottom = lower;
                }
            }
            if (nearest == float.MaxValue)
                throw new System.InvalidOperationException("Missing road crossing");

            // Keep the lower road open all the way across its width. Blend the
            // embankments beyond the pillars without moving either road mesh.
            for (int i = 0; i < n; i++)
            {
                if (!Deck[i]) continue;
                Vector3 p = road[i];
                Vector3 d = p - road[_bottom];
                float distance = Mathf.Sqrt(d.x * d.x + d.z * d.z);
                p.y = Mathf.SmoothStep(road[_bottom].y - .5f, p.y, Mathf.InverseLerp(17, 30, distance));
                TerrainLine[i] = p;
            }
        }

        internal bool Matches(List<Vector3> road) => _road == road;

        /// <summary>The bridge itself. Its many blocks never move, so the builder joins them with the scenery.</summary>
        internal GameObject AddStructure(Transform parent, List<Vector3> rights, TrackDefinition def)
        {
            var root = Build.Empty("Overpass", parent).transform;
            var concrete = MatFactory.Solid(Color.Lerp(def.Wall, Color.gray, .55f), .12f);
            var stripe = MatFactory.Solid(def.Curb, .18f);
            float edge = def.Width * .5f + 1.5f;
            int n = _road.Count;
            for (int i = 0; i < n; i++)
            {
                if (!Deck[i]) continue;
                int next = (i + 1) % n;
                Vector3 span = _road[next] - _road[i];
                Vector3 middle = (_road[next] + _road[i]) * .5f;
                var rot = Quaternion.LookRotation(span).eulerAngles;
                Build.Part("Deck", PrimitiveType.Cube, root, middle - Vector3.up * .45f,
                    new Vector3(edge * 2 + 1f, .78f, span.magnitude + .12f), concrete, rot);
                for (int side = -1; side <= 1; side += 2)
                    Build.Part("Parapet", PrimitiveType.Cube, root,
                        middle + rights[i] * (edge * side) + Vector3.up * .62f,
                        new Vector3(.45f, 1.32f, span.magnitude + .14f), stripe, rot);
            }

            // Two piers on each bank, beyond the lower road and its guardrails.
            for (int bank = -1; bank <= 1; bank += 2)
            {
                int i = (_top + bank * 5 + n) % n;
                float baseY = _road[_bottom].y - 2f;
                float height = _road[i].y - baseY - .55f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = _road[i] + rights[i] * (side * (edge - 2));
                    p.y = baseY + height * .5f;
                    // The empty holder stays as the mark of a support when the block is joined with the scenery.
                    Build.Part("Block", PrimitiveType.Cube, Build.Empty("Pier", root, p).transform, Vector3.zero,
                        new Vector3(1.8f, height, 1.8f), concrete);
                }
            }
            return root.gameObject;
        }
    }
}
