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

        public int Count { get { return Points.Count; } }

        public int Wrap(int index)
        {
            int n = Points.Count;
            if (n == 0) return 0;
            return ((index % n) + n) % n;
        }

        public Vector3 Point(int index) { return Points[Wrap(index)]; }
        public Vector3 Right(int index) { return Rights.Count > 0 ? Rights[Wrap(index)] : Vector3.right; }
        public float SpeedFactor(int index) { return SpeedFactors.Count > 0 ? SpeedFactors[Wrap(index)] : 1f; }

        public Vector3 Forward(int index)
        {
            Vector3 a = Point(index);
            Vector3 b = Point(index + 1);
            Vector3 d = b - a;
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
        }

        /// <summary>A point offset sideways from the racing line, clamped inside the road.</summary>
        public Vector3 PointOffset(int index, float lateral)
        {
            float half = Width * 0.5f - 1.6f;
            return Point(index) + Right(index) * Mathf.Clamp(lateral, -half, half);
        }

        public void Rebuild()
        {
            _cumulative.Clear();
            TotalLength = 0f;
            for (int i = 0; i < Points.Count; i++)
            {
                _cumulative.Add(TotalLength);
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

            if (hint >= 0 && window > 0 && window * 2 < n)
            {
                for (int k = -window; k <= window; k++)
                {
                    int i = Wrap(hint + k);
                    float d = (Points[i] - position).sqrMagnitude;
                    if (d < bestSqr) { bestSqr = d; best = i; }
                }
                return best;
            }

            for (int i = 0; i < n; i++)
            {
                float d = (Points[i] - position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = i; }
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
