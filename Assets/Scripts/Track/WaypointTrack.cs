using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// The racing line the AI follows: a closed loop of sampled points, each with a suggested
    /// speed derived from how sharp the corner is at that point.
    /// </summary>
    public class WaypointTrack : MonoBehaviour
    {
        public List<Vector3> Points = new List<Vector3>();
        public List<Vector3> Rights = new List<Vector3>();
        public List<float> SpeedFactors = new List<float>();
        public float Width = 14f;
        public float TotalLength;
        public bool FlightGrades;

        readonly List<float> _cumulative = new List<float>();
        Vector3[] _forwards;

        public int Count { get { return Points.Count; } }

        public int Wrap(int index)
        {
            int n = Points.Count;
            if ((uint)index < (uint)n) return index;
            if (n == 0) return 0;
            int wrapped = index % n;
            return wrapped < 0 ? wrapped + n : wrapped;
        }

        public Vector3 Point(int index) { return Points[Wrap(index)]; }
        public Vector3 Right(int index) { return Rights.Count > 0 ? Rights[Wrap(index)] : Vector3.right; }
        public float SpeedFactor(int index) { return SpeedFactors.Count > 0 ? SpeedFactors[Wrap(index)] : 1f; }

        public Vector3 Forward(int index)
        {
            int i = Wrap(index);
            if (_forwards != null && _forwards.Length == Points.Count) return _forwards[i];
            return SegmentForward(i);
        }

        Vector3 SegmentForward(int i)
        {
            Vector3 d = Points[i + 1 == Points.Count ? 0 : i + 1] - Points[i];
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
        }

        /// <summary>A point offset sideways from the racing line, clamped inside the road.</summary>
        public Vector3 PointOffset(int index, float lateral)
        {
            float half = Width * 0.5f - 1.6f;
            return Point(index) + Right(index) * Mathf.Clamp(lateral, -half, half);
        }

        /// <summary>Call after editing the course to refresh distances and segment directions together.</summary>
        public void Rebuild()
        {
            _cumulative.Clear();
            if (_forwards == null || _forwards.Length != Points.Count)
                _forwards = new Vector3[Points.Count];
            TotalLength = 0f;
            for (int i = 0; i < Points.Count; i++)
            {
                _cumulative.Add(TotalLength);
                _forwards[i] = SegmentForward(i);
                TotalLength += Vector3.Distance(Points[i], Points[(i + 1) % Points.Count]);
            }
        }

        public float DistanceAlong(int index)
        {
            if (_cumulative.Count == 0) Rebuild();
            return _cumulative[Wrap(index)];
        }

        /// <summary>
        /// Closest waypoint to a world position. Pass the previous result as <paramref name="hint"/>
        /// so the search only scans a local window instead of the whole loop.
        /// </summary>
        public int NearestIndex(Vector3 position, int hint = -1, int window = 24)
        {
            int n = Points.Count;
            if (n == 0) return 0;

            int best = 0;
            float bestSqr = float.MaxValue;

            // Walk the same indices in the same order, including ties at the start line.
            // Avoid two integer divisions per candidate on every AI and camera query.
            bool local = hint >= 0 && window > 0 && window <= (n - 1) / 2;
            int i = local ? Wrap(hint - window) : 0;
            int count = local ? window * 2 + 1 : n;
            for (int remaining = count; remaining > 0; remaining--)
            {
                Vector3 p = Points[i];
                float x = p.x - position.x, y = p.y - position.y, z = p.z - position.z;
                float d = x * x + y * y + z * z;
                if (d < bestSqr) { bestSqr = d; best = i; }
                if (++i == n) i = 0;
            }
            return best;
        }

        /// <summary>How far around the lap a position is, 0..1.</summary>
        public float LapProgress(Vector3 position, int nearestIndex)
        {
            if (TotalLength <= 0f) Rebuild();
            if (TotalLength <= 0f) return 0f;
            return Mathf.Clamp01(DistanceAlong(nearestIndex) / TotalLength);
        }

        /// <summary>True when a position has drifted off the drivable surface.</summary>
        public bool IsOffTrack(Vector3 position, int nearestIndex, float margin = 1.5f)
        {
            Vector3 toPoint = position - Point(nearestIndex);
            float lateral = Mathf.Abs(Vector3.Dot(toPoint, Right(nearestIndex)));
            return lateral > Width * 0.5f + margin;
        }
    }
}
