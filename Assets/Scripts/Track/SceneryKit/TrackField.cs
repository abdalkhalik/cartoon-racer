using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Fast spatial distance + smooth elevation field around a closed track loop.
    /// Avoids O(N_grid * N_waypoints) queries during terrain build and scenery placement, and
    /// caches the final terrain vertex height grid so props seat onto the exact rendered hills.
    /// </summary>
    public sealed class TrackField
    {
        public readonly string TrackName;
        public readonly int CenterCount;
        public readonly float HalfWidth;
        public readonly float CorridorRadius;
        public readonly float SlabTopY;
        public readonly Vector3 TrackMin;
        public readonly Vector3 TrackMax;
        public readonly Vector3 TrackMid;
        public readonly float RoadRadius;

        readonly List<Vector3> _centers;
        readonly List<Vector3> _shortcutPoints;

        // Coarse distance / site / smoothed-elevation field.
        readonly float _originX;
        readonly float _originZ;
        readonly float _cellSize;
        readonly float _invCellSize;
        readonly int _gridW;
        readonly int _gridH;
        readonly int[] _nearestIdx;
        readonly float[] _coarseDist;
        readonly float[] _smoothBaseY;

        // Rendered terrain grid cache for exact prop grounding.
        float[] _terrainXs;
        float[] _terrainZs;
        float[] _terrainYs;
        int _terrainNx;
        int _terrainNz;

        public TrackField(TrackDefinition def, List<Vector3> centers, List<Vector3> shortcutPoints = null,
                          float pad = 390f, float cellSize = 6f)
        {
            TrackName = def != null ? def.Name : "";
            if (def?.Crossing != null && def.Crossing.Matches(centers))
                centers = def.Crossing.TerrainLine;
            _centers = centers;
            _shortcutPoints = shortcutPoints;
            CenterCount = centers != null ? centers.Count : 0;
            HalfWidth = def != null ? def.Width * 0.5f : 7.5f;
            CorridorRadius = HalfWidth + 8.0f;

            if (CenterCount == 0)
            {
                TrackMin = TrackMax = TrackMid = Vector3.zero;
                SlabTopY = -0.1f;
                return;
            }

            Vector3 min = centers[0];
            Vector3 max = centers[0];
            for (int i = 1; i < CenterCount; i++)
            {
                min = Vector3.Min(min, centers[i]);
                max = Vector3.Max(max, centers[i]);
            }
            TrackMin = min;
            TrackMax = max;
            TrackMid = (min + max) * 0.5f;
            float radiusSq = 0;
            void IncludeRoad(List<Vector3> path)
            {
                if (path == null) return;
                foreach (var point in path)
                {
                    Vector3 d = point - TrackMid;
                    radiusSq = Mathf.Max(radiusSq, d.x*d.x + d.z*d.z);
                }
            }
            IncludeRoad(centers);
            IncludeRoad(shortcutPoints);
            RoadRadius = Mathf.Sqrt(radiusSq) + HalfWidth;
            SlabTopY = min.y - 0.10f;

            _cellSize = Mathf.Max(3f, cellSize);
            _invCellSize = 1f / _cellSize;
            _originX = min.x - pad;
            _originZ = min.z - pad;
            _gridW = Mathf.CeilToInt((max.x - min.x + pad * 2f) * _invCellSize) + 2;
            _gridH = Mathf.CeilToInt((max.z - min.z + pad * 2f) * _invCellSize) + 2;

            int total = _gridW * _gridH;
            _nearestIdx = new int[total];
            _coarseDist = new float[total];
            _smoothBaseY = new float[total];

            for (int i = 0; i < total; i++)
            {
                _nearestIdx[i] = -1;
                _coarseDist[i] = float.MaxValue;
            }

            // 1. Seed grid cells touched by each waypoint (and its immediate 3x3 neighbourhood).
            for (int i = 0; i < CenterCount; i++)
            {
                Vector3 c = centers[i];
                int cx = Mathf.Clamp(Mathf.RoundToInt((c.x - _originX) * _invCellSize), 0, _gridW - 1);
                int cz = Mathf.Clamp(Mathf.RoundToInt((c.z - _originZ) * _invCellSize), 0, _gridH - 1);
                for (int dz = -1; dz <= 1; dz++)
                {
                    int gz = cz + dz;
                    if (gz < 0 || gz >= _gridH) continue;
                    float wz = _originZ + gz * _cellSize;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int gx = cx + dx;
                        if (gx < 0 || gx >= _gridW) continue;
                        float wx = _originX + gx * _cellSize;
                        float d2 = (wx - c.x) * (wx - c.x) + (wz - c.z) * (wz - c.z);
                        int cell = gz * _gridW + gx;
                        if (d2 < _coarseDist[cell])
                        {
                            _coarseDist[cell] = d2;
                            _nearestIdx[cell] = i;
                        }
                    }
                }
            }

            // 2. Two full forward+backward 8-neighbour Euclidean site propagation sweeps (O(W*H)).
            for (int pass = 0; pass < 2; pass++)
            {
                for (int gz = 0; gz < _gridH; gz++)
                {
                    float wz = _originZ + gz * _cellSize;
                    int row = gz * _gridW;
                    for (int gx = 0; gx < _gridW; gx++)
                    {
                        float wx = _originX + gx * _cellSize;
                        int cell = row + gx;
                        if (gx > 0) Relax(cell, cell - 1, wx, wz);
                        if (gz > 0)
                        {
                            int prevRow = cell - _gridW;
                            Relax(cell, prevRow, wx, wz);
                            if (gx > 0) Relax(cell, prevRow - 1, wx, wz);
                            if (gx < _gridW - 1) Relax(cell, prevRow + 1, wx, wz);
                        }
                    }
                }

                for (int gz = _gridH - 1; gz >= 0; gz--)
                {
                    float wz = _originZ + gz * _cellSize;
                    int row = gz * _gridW;
                    for (int gx = _gridW - 1; gx >= 0; gx--)
                    {
                        float wx = _originX + gx * _cellSize;
                        int cell = row + gx;
                        if (gx < _gridW - 1) Relax(cell, cell + 1, wx, wz);
                        if (gz < _gridH - 1)
                        {
                            int nextRow = cell + _gridW;
                            Relax(cell, nextRow, wx, wz);
                            if (gx < _gridW - 1) Relax(cell, nextRow + 1, wx, wz);
                            if (gx > 0) Relax(cell, nextRow - 1, wx, wz);
                        }
                    }
                }
            }

            // Convert squared distances to Euclidean distances and seed elevation array.
            for (int i = 0; i < total; i++)
            {
                _coarseDist[i] = Mathf.Sqrt(Mathf.Max(0f, _coarseDist[i]));
                int idx = _nearestIdx[i];
                _smoothBaseY[i] = idx >= 0 ? centers[idx].y : min.y;
            }

            // 3. Pinned Laplacian relaxation erases Voronoi seams across the middle of sloped loops
            //    while keeping the entire drivable corridor pinned strictly to the local road elevation.
            float pinRadius = CorridorRadius + _cellSize * 1.5f;
            var scratch = new float[total];
            const int smoothIterations = 16;
            for (int iter = 0; iter < smoothIterations; iter++)
            {
                RowWork.For(_gridH, gz =>
                {
                    int row = gz * _gridW;
                    for (int gx = 0; gx < _gridW; gx++)
                    {
                        int cell = row + gx;
                        if (_coarseDist[cell] <= pinRadius)
                        {
                            scratch[cell] = _smoothBaseY[cell];
                            continue;
                        }

                        float sum = _smoothBaseY[cell] * 2f;
                        float w = 2f;
                        if (gx > 0) { sum += _smoothBaseY[cell - 1]; w += 1f; }
                        if (gx < _gridW - 1) { sum += _smoothBaseY[cell + 1]; w += 1f; }
                        if (gz > 0) { sum += _smoothBaseY[cell - _gridW]; w += 1f; }
                        if (gz < _gridH - 1) { sum += _smoothBaseY[cell + _gridW]; w += 1f; }
                        scratch[cell] = sum / w;
                    }
                });
                System.Array.Copy(scratch, _smoothBaseY, total);
            }
        }

        void Relax(int dstCell, int srcCell, float wx, float wz)
        {
            int idx = _nearestIdx[srcCell];
            if (idx < 0) return;
            Vector3 c = _centers[idx];
            float dx = wx - c.x;
            float dz = wz - c.z;
            float d2 = dx * dx + dz * dz;
            if (d2 < _coarseDist[dstCell])
            {
                _coarseDist[dstCell] = d2;
                _nearestIdx[dstCell] = idx;
            }
        }

        /// <summary>
        /// Exact-near-corridor distance to the track centreline and smooth underlying base elevation.
        /// Near the road, refines against local spline segments so the corridor boundary is exact.
        /// </summary>
        public void QueryTrack(float x, float z, out float distToCenter, out float baseY, out int nearestWaypoint)
        {
            if (CenterCount == 0 || _gridW == 0)
            {
                distToCenter = 999f;
                baseY = 0f;
                nearestWaypoint = 0;
                return;
            }

            float fx = (x - _originX) * _invCellSize;
            float fz = (z - _originZ) * _invCellSize;
            int gx0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, _gridW - 2);
            int gz0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, _gridH - 2);
            float tx = Mathf.Clamp01(fx - gx0);
            float tz = Mathf.Clamp01(fz - gz0);

            int c00 = gz0 * _gridW + gx0;
            int c10 = c00 + 1;
            int c01 = c00 + _gridW;
            int c11 = c01 + 1;

            float dCoarse = Mathf.Lerp(
                Mathf.Lerp(_coarseDist[c00], _coarseDist[c10], tx),
                Mathf.Lerp(_coarseDist[c01], _coarseDist[c11], tx),
                tz);
            float ySmooth = Mathf.Lerp(
                Mathf.Lerp(_smoothBaseY[c00], _smoothBaseY[c10], tx),
                Mathf.Lerp(_smoothBaseY[c01], _smoothBaseY[c11], tx),
                tz);

            int gxNear = Mathf.Clamp(Mathf.RoundToInt(fx), 0, _gridW - 1);
            int gzNear = Mathf.Clamp(Mathf.RoundToInt(fz), 0, _gridH - 1);
            int site = _nearestIdx[gzNear * _gridW + gxNear];
            if (site < 0) site = 0;
            nearestWaypoint = site;

            // Within 36 m of the corridor, refine distance + road elevation exactly on the nearby segments.
            if (dCoarse < CorridorRadius + 36f)
            {
                float bestD2 = float.MaxValue;
                float bestY = _centers[site].y;
                int bestIdx = site;
                int n = CenterCount;

                for (int k = -4; k <= 4; k++)
                {
                    int i0 = ((site + k) % n + n) % n;
                    int i1 = (i0 + 1) % n;
                    Vector3 a = _centers[i0];
                    Vector3 b = _centers[i1];

                    float abx = b.x - a.x;
                    float abz = b.z - a.z;
                    float abLen2 = abx * abx + abz * abz;
                    float t = abLen2 > 1e-6f
                        ? Mathf.Clamp01(((x - a.x) * abx + (z - a.z) * abz) / abLen2)
                        : 0f;

                    float px = a.x + abx * t;
                    float pz = a.z + abz * t;
                    float dx = x - px;
                    float dz = z - pz;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < bestD2)
                    {
                        bestD2 = d2;
                        bestY = Mathf.Lerp(a.y, b.y, t);
                        bestIdx = t < 0.5f ? i0 : i1;
                    }
                }

                float exactDist = Mathf.Sqrt(bestD2);
                float blendSmooth = SceneryNoise.SmoothStep(CorridorRadius + 6f, CorridorRadius + 30f, exactDist);
                distToCenter = exactDist;
                baseY = Mathf.Lerp(bestY, ySmooth, blendSmooth);
                nearestWaypoint = bestIdx;
                return;
            }

            distToCenter = dCoarse;
            baseY = ySmooth;
        }

        /// <summary>Returns distance in XZ to the nearest shortcut polyline segment (or large if none).</summary>
        public float QueryShortcut(float x, float z, out float shortcutSurfaceY)
        {
            shortcutSurfaceY = 0f;
            if (_shortcutPoints == null || _shortcutPoints.Count == 0)
                return 9999f;

            float bestD2 = float.MaxValue;
            float bestY = 0f;
            int count = _shortcutPoints.Count;

            if (count == 1)
            {
                Vector3 p = _shortcutPoints[0];
                float dx = x - p.x;
                float dz = z - p.z;
                shortcutSurfaceY = p.y - 1.1f;
                return Mathf.Sqrt(dx * dx + dz * dz);
            }

            for (int i = 0; i < count - 1; i++)
            {
                Vector3 a = _shortcutPoints[i];
                Vector3 b = _shortcutPoints[i + 1];
                float abx = b.x - a.x;
                float abz = b.z - a.z;
                float abLen2 = abx * abx + abz * abz;
                float t = abLen2 > 1e-6f
                    ? Mathf.Clamp01(((x - a.x) * abx + (z - a.z) * abz) / abLen2)
                    : 0f;
                float dx = x - (a.x + abx * t);
                float dz = z - (a.z + abz * t);
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2)
                {
                    bestD2 = d2;
                    // ShortcutPoints are stored 1.1 m above the dirt path surface (see TrackBuilder).
                    bestY = Mathf.Lerp(a.y, b.y, t) - 1.1f;
                }
            }

            shortcutSurfaceY = bestY;
            return Mathf.Sqrt(bestD2);
        }

        /// <summary>
        /// Fast road-clearance check backed by the coarse field and verified against
        /// <see cref="TrackDecorator.ClearOfRoad"/> whenever near the margin boundary.
        /// </summary>
        public bool IsClearOfRoad(Vector3 p, float margin)
        {
            if (CenterCount == 0) return true;

            float fx = (p.x - _originX) * _invCellSize;
            float fz = (p.z - _originZ) * _invCellSize;
            if (fx >= 0f && fx < _gridW - 1 && fz >= 0f && fz < _gridH - 1)
            {
                int gx = Mathf.RoundToInt(fx);
                int gz = Mathf.RoundToInt(fz);
                float d = _coarseDist[gz * _gridW + gx];
                float pad = _cellSize * 1.45f;
                if (d > margin + pad) return true;
                if (d < margin - pad) return false;
            }
            return TrackDecorator.ClearOfRoad(_centers, p, margin);
        }

        public bool IsClearOfShortcut(Vector3 p, float margin)
        {
            if (_shortcutPoints == null || _shortcutPoints.Count == 0) return true;
            float _;
            return QueryShortcut(p.x, p.z, out _) >= margin;
        }

        internal void AttachTerrainGrid(float[] xs, float[] zs, float[] ys)
        {
            _terrainXs = xs;
            _terrainZs = zs;
            _terrainYs = ys;
            _terrainNx = xs != null ? xs.Length : 0;
            _terrainNz = zs != null ? zs.Length : 0;
        }

        /// <summary>
        /// Samples the exact interpolated Y of the rendered terrain mesh at world (x, z),
        /// matching the chunk quad triangulation so props never float or sink.
        /// </summary>
        public float SampleVisualY(float x, float z)
        {
            if (_terrainYs == null || _terrainNx < 2 || _terrainNz < 2)
            {
                float _, baseY;
                int wp;
                QueryTrack(x, z, out _, out baseY, out wp);
                return baseY - 0.10f;
            }

            int ix = FindSpan(_terrainXs, x);
            int iz = FindSpan(_terrainZs, z);

            float x0 = _terrainXs[ix];
            float x1 = _terrainXs[ix + 1];
            float z0 = _terrainZs[iz];
            float z1 = _terrainZs[iz + 1];

            float u = x1 > x0 ? Mathf.Clamp01((x - x0) / (x1 - x0)) : 0f;
            float v = z1 > z0 ? Mathf.Clamp01((z - z0) / (z1 - z0)) : 0f;

            int row0 = iz * _terrainNx;
            int row1 = row0 + _terrainNx;
            float h00 = _terrainYs[row0 + ix];
            float h10 = _terrainYs[row0 + ix + 1];
            float h01 = _terrainYs[row1 + ix];
            float h11 = _terrainYs[row1 + ix + 1];

            // Match triangulation: (00, 01, 11) for v >= u, (00, 11, 10) for u > v.
            if (v >= u)
                return h00 + (h01 - h00) * v + (h11 - h01) * u;
            return h00 + (h10 - h00) * u + (h11 - h10) * v;
        }

        /// <summary>
        /// Heights of a small square of n by n points, row by row along x. The same as asking SampleVisualY for each of them,
        /// but the search in the terrain grid is only done once per row and column. False when there is no terrain grid.
        /// </summary>
        public bool SampleVisualGrid(float xFrom, float zFrom, float step, int n, float[] into)
        {
            if (_terrainYs == null || _terrainNx < 2 || _terrainNz < 2) return false;
            if (_gridSpan == null || _gridSpan.Length < n)
            {
                _gridSpan = new int[n];
                _gridPart = new float[n];
            }
            for (int i = 0; i < n; i++)
            {
                float x = xFrom + i * step;
                int ix = FindSpan(_terrainXs, x);
                float x0 = _terrainXs[ix], x1 = _terrainXs[ix + 1];
                _gridSpan[i] = ix;
                _gridPart[i] = x1 > x0 ? Mathf.Clamp01((x - x0) / (x1 - x0)) : 0f;
            }
            int at = 0;
            for (int k = 0; k < n; k++)
            {
                float z = zFrom + k * step;
                int iz = FindSpan(_terrainZs, z);
                float z0 = _terrainZs[iz], z1 = _terrainZs[iz + 1];
                float v = z1 > z0 ? Mathf.Clamp01((z - z0) / (z1 - z0)) : 0f;
                int row0 = iz * _terrainNx, row1 = row0 + _terrainNx;
                for (int i = 0; i < n; i++, at++)
                {
                    int ix = _gridSpan[i];
                    float u = _gridPart[i];
                    float h00 = _terrainYs[row0 + ix], h11 = _terrainYs[row1 + ix + 1];
                    if (v >= u)
                    {
                        float h01 = _terrainYs[row1 + ix];
                        into[at] = h00 + (h01 - h00) * v + (h11 - h01) * u;
                    }
                    else
                    {
                        float h10 = _terrainYs[row0 + ix + 1];
                        into[at] = h00 + (h10 - h00) * u + (h11 - h10) * v;
                    }
                }
            }
            return true;
        }

        int[] _gridSpan;
        float[] _gridPart;

        static int FindSpan(float[] coords, float value)
        {
            int n = coords.Length;
            if (value <= coords[0]) return 0;
            if (value >= coords[n - 1]) return n - 2;

            int lo = 0;
            int hi = n - 2;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                if (value < coords[mid]) hi = mid - 1;
                else if (value > coords[mid + 1]) lo = mid + 1;
                else return mid;
            }
            return Mathf.Clamp(lo, 0, n - 2);
        }
    }
}
