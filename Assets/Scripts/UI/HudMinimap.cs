using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Race minimap rasterised once per race into a reusable Texture2D from the track waypoints:
    /// crisp white ribbon with a dark edge (no plate), pooled rival dots and a larger white-rimmed
    /// player dot. Zero per-frame allocations.
    /// </summary>
    public class HudMinimap : MonoBehaviour
    {
        const int TexW = 384;
        const int TexH = 324;
        const float TexPad = 32f;
        const int MaxRivalDots = 12;

        static readonly Color32 DarkEdgeColor = new Color32(12, 16, 24, 228);
        static readonly Color32 RoadLineColor = new Color32(255, 255, 255, 245);
        static readonly Color32 StartMarkColor = new Color32(0xFF, 0xB7, 0x34, 255);
        static readonly Color DotDarkEdge = new Color(0.047f, 0.063f, 0.094f, 0.92f);

        RectTransform _root;
        RawImage _outlineImage;
        Texture2D _tex;
        Color32[] _pixels;

        readonly List<Vector3> _points = new List<Vector3>(256);
        readonly RectTransform[] _rivalDots = new RectTransform[MaxRivalDots];
        readonly Image[] _rivalFills = new Image[MaxRivalDots];
        RectTransform _playerDot;
        Image _playerFill;

        Vector2 _mapUiSize;
        float _worldCenterX;
        float _worldCenterZ;
        float _worldToUiScaleX;
        float _worldToUiScaleY;
        bool _hasTrack;

        /// <summary>Sign (+1 or -1) aligning Cross(wp.Right(i), Vector3.up) with race forward.</summary>
        public float TrackForwardSign { get; private set; } = 1f;

        public RectTransform Root { get { return _root; } }

        public void Build(Transform parent, Vector2 anchoredPos, Vector2 size)
        {
            _root = UIFactory.Rect("Minimap", parent, new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            _root.pivot = new Vector2(1f, 1f);
            _root.sizeDelta = size;
            _root.anchoredPosition = anchoredPos;

            // No plate: the track ribbon floats directly over the scene.
            var mapArea = UIFactory.Rect("MapArea", _root, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            _mapUiSize = size;

            _tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "HudMinimapTexture"
            };
            _pixels = new Color32[TexW * TexH];

            var outlineRt = UIFactory.Rect("TrackOutline", mapArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _outlineImage = outlineRt.gameObject.AddComponent<RawImage>();
            _outlineImage.texture = _tex;
            _outlineImage.color = Color.white;
            _outlineImage.raycastTarget = false;

            var dotLayer = UIFactory.Rect("Dots", mapArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Sprite disc = UiSprites.CircleFilled();
            for (int i = 0; i < MaxRivalDots; i++)
            {
                var dotRt = UIFactory.Rect("RivalDot" + i, dotLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
                dotRt.sizeDelta = new Vector2(14f, 14f);
                var back = dotRt.gameObject.AddComponent<Image>();
                back.sprite = disc;
                back.color = DotDarkEdge;
                back.raycastTarget = false;

                var innerRt = UIFactory.Rect("Fill", dotRt, Vector2.zero, Vector2.one,
                    new Vector2(2.5f, 2.5f), new Vector2(-2.5f, -2.5f));
                var inner = innerRt.gameObject.AddComponent<Image>();
                inner.sprite = disc;
                inner.color = Color.white;
                inner.raycastTarget = false;

                dotRt.gameObject.SetActive(false);
                _rivalDots[i] = dotRt;
                _rivalFills[i] = inner;
            }

            // Player dot is larger with a crisp white rim (and thin dark outer edge over bright sky).
            _playerDot = UIFactory.Rect("PlayerDot", dotLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _playerDot.sizeDelta = new Vector2(24f, 24f);
            var playerOuter = _playerDot.gameObject.AddComponent<Image>();
            playerOuter.sprite = disc;
            playerOuter.color = DotDarkEdge;
            playerOuter.raycastTarget = false;

            var playerRingRt = UIFactory.Rect("WhiteRing", _playerDot, Vector2.zero, Vector2.one,
                new Vector2(2f, 2f), new Vector2(-2f, -2f));
            var playerRing = playerRingRt.gameObject.AddComponent<Image>();
            playerRing.sprite = disc;
            playerRing.color = Color.white;
            playerRing.raycastTarget = false;

            var playerInnerRt = UIFactory.Rect("Fill", _playerDot, Vector2.zero, Vector2.one,
                new Vector2(5.5f, 5.5f), new Vector2(-5.5f, -5.5f));
            _playerFill = playerInnerRt.gameObject.AddComponent<Image>();
            _playerFill.sprite = disc;
            _playerFill.color = Color.white;
            _playerFill.raycastTarget = false;

            _playerDot.gameObject.SetActive(false);
            _root.gameObject.SetActive(false);
        }

        public void SetPosition(Vector2 anchoredPos)
        {
            if (_root != null) _root.anchoredPosition = anchoredPos;
        }

        public void SetVisible(bool visible)
        {
            bool show = visible && _hasTrack;
            if (_root != null && _root.gameObject.activeSelf != show)
                _root.gameObject.SetActive(show);
        }

        /// <summary>Rasterises the closed track outline once for a newly built race track.</summary>
        public void BuildForTrack(BuiltTrack track)
        {
            _hasTrack = false;
            TrackForwardSign = 1f;
            ExtractPoints(track, _points);
            bool open = track?.Definition != null && track.Definition.FinishPoint>=0;
            if(open && _points.Count>track.Definition.FinishPoint+1)
                _points.RemoveRange(track.Definition.FinishPoint+1,_points.Count-track.Definition.FinishPoint-1);

            if (_points.Count < 3 || _tex == null)
            {
                SetVisible(false);
                return;
            }

            CalibrateTrackForwardSign(track);

            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < _points.Count; i++)
            {
                Vector3 pt = _points[i];
                if (pt.x < minX) minX = pt.x;
                if (pt.x > maxX) maxX = pt.x;
                if (pt.z < minZ) minZ = pt.z;
                if (pt.z > maxZ) maxZ = pt.z;
            }

            float spanX = Mathf.Max(10f, maxX - minX);
            float spanZ = Mathf.Max(10f, maxZ - minZ);
            float texScale = Mathf.Min((TexW - TexPad * 2f) / spanX, (TexH - TexPad * 2f) / spanZ);

            _worldCenterX = (minX + maxX) * 0.5f;
            _worldCenterZ = (minZ + maxZ) * 0.5f;
            _worldToUiScaleX = (texScale / TexW) * _mapUiSize.x;
            _worldToUiScaleY = (texScale / TexH) * _mapUiSize.y;

            Array.Clear(_pixels, 0, _pixels.Length);

            int n = _points.Count;
            int segments=open?n-1:n;
            // Pass 1: dark casing under the track loop so the line reads over any background.
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = WorldToTex(_points[i], texScale);
                Vector2 b = WorldToTex(_points[(i + 1) % n], texScale);
                DrawCapsule(a, b, 11.6f, DarkEdgeColor);
            }

            // Pass 2: crisp bright white track ribbon.
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = WorldToTex(_points[i], texScale);
                Vector2 b = WorldToTex(_points[(i + 1) % n], texScale);
                DrawCapsule(a, b, 6.2f, RoadLineColor);
            }

            // Pass 3: amber start/finish marker across point 0 with a dark edge.
            Vector2 pStart = WorldToTex(_points[open?n-1:0], texScale);
            Vector2 pNext = WorldToTex(_points[open?n-2:1], texScale);
            Vector2 dir = pNext - pStart;
            if (dir.sqrMagnitude > 0.001f)
            {
                dir.Normalize();
                Vector2 perp = new Vector2(-dir.y, dir.x);
                DrawCapsule(pStart - perp * 14.5f, pStart + perp * 14.5f, 7.2f, DarkEdgeColor);
                DrawCapsule(pStart - perp * 13.0f, pStart + perp * 13.0f, 4.4f, StartMarkColor);
            }

            _tex.SetPixels32(_pixels);
            _tex.Apply(false, false);

            _hasTrack = true;
            SetVisible(true);
        }

        /// <summary>Updates all racer dot positions with zero allocations.</summary>
        public void RefreshRacers(List<RacerProgress> racers)
        {
            if (!_hasTrack || _root == null || !_root.gameObject.activeSelf) return;

            int rivalSlot = 0;
            bool sawPlayer = false;
            float maxX = _mapUiSize.x * 0.46f;
            float maxY = _mapUiSize.y * 0.46f;

            if (racers != null)
            {
                for (int i = 0; i < racers.Count; i++)
                {
                    RacerProgress racer = racers[i];
                    if (racer == null || !racer.gameObject.activeInHierarchy) continue;

                    Vector3 worldPos = racer.transform.position;
                    float uiX = Mathf.Clamp((worldPos.x - _worldCenterX) * _worldToUiScaleX, -maxX, maxX);
                    float uiY = Mathf.Clamp((worldPos.z - _worldCenterZ) * _worldToUiScaleY, -maxY, maxY);

                    if (racer.IsPlayer)
                    {
                        sawPlayer = true;
                        if (!_playerDot.gameObject.activeSelf) _playerDot.gameObject.SetActive(true);
                        _playerDot.anchoredPosition = new Vector2(uiX, uiY);
                        _playerFill.color = Palette.BodyColor(racer.CarIndex);
                    }
                    else if (rivalSlot < MaxRivalDots)
                    {
                        RectTransform dot = _rivalDots[rivalSlot];
                        if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                        dot.anchoredPosition = new Vector2(uiX, uiY);
                        _rivalFills[rivalSlot].color = Palette.BodyColor(racer.CarIndex);
                        rivalSlot++;
                    }
                }
            }

            for (int j = rivalSlot; j < MaxRivalDots; j++)
                if (_rivalDots[j].gameObject.activeSelf) _rivalDots[j].gameObject.SetActive(false);

            if (!sawPlayer && _playerDot.gameObject.activeSelf)
                _playerDot.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (_tex != null)
            {
                Destroy(_tex);
                _tex = null;
            }
        }

        // ---- helpers ----------------------------------------------------------------------
        void CalibrateTrackForwardSign(BuiltTrack track)
        {
            TrackForwardSign = 1f;
            if (track == null || track.Waypoints == null) return;

            Vector3 derived = Vector3.Cross(track.Waypoints.Right(0), Vector3.up);
            derived.y = 0f;
            if (derived.sqrMagnitude < 0.0001f) return;

            Vector3 reference = Vector3.zero;
            if (track.StartGrid != null && track.StartGrid.Count > 0)
                reference = track.StartGrid[0].forward;
            else if (_points.Count >= 2)
                reference = _points[1] - _points[0];

            reference.y = 0f;
            if (reference.sqrMagnitude > 0.0001f)
                TrackForwardSign = Vector3.Dot(derived, reference) >= 0f ? 1f : -1f;
        }

        Vector2 WorldToTex(Vector3 worldPos, float texScale)
        {
            return new Vector2(
                TexW * 0.5f + (worldPos.x - _worldCenterX) * texScale,
                TexH * 0.5f + (worldPos.z - _worldCenterZ) * texScale);
        }

        void DrawCapsule(Vector2 a, Vector2 b, float radius, Color32 color)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float rPlus = radius + 1f;

            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - rPlus));
            int maxX = Mathf.Min(TexW - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + rPlus));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - rPlus));
            int maxY = Mathf.Min(TexH - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + rPlus));

            for (int py = minY; py <= maxY; py++)
            {
                int row = py * TexW;
                for (int px = minX; px <= maxX; px++)
                {
                    float cx = px + 0.5f;
                    float cy = py + 0.5f;
                    float proj = lenSq > 0.0001f
                        ? Mathf.Clamp01(((cx - a.x) * ab.x + (cy - a.y) * ab.y) / lenSq)
                        : 0f;
                    float dx = cx - (a.x + ab.x * proj);
                    float dy = cy - (a.y + ab.y * proj);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float cov = Mathf.Clamp01(radius - dist + 0.6f);
                    if (cov <= 0.002f) continue;

                    BlendPixel(row + px, color, cov);
                }
            }
        }

        void BlendPixel(int idx, Color32 src, float coverage)
        {
            float srcA = (src.a / 255f) * coverage;
            Color32 dst = _pixels[idx];
            float dstA = dst.a / 255f;
            float outA = srcA + dstA * (1f - srcA);
            if (outA <= 0.001f) return;

            float inv = 1f / outA;
            byte outR = (byte)Mathf.RoundToInt((src.r * srcA + dst.r * dstA * (1f - srcA)) * inv);
            byte outG = (byte)Mathf.RoundToInt((src.g * srcA + dst.g * dstA * (1f - srcA)) * inv);
            byte outB = (byte)Mathf.RoundToInt((src.b * srcA + dst.b * dstA * (1f - srcA)) * inv);
            byte outAlpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(outA) * 255f);
            _pixels[idx] = new Color32(outR, outG, outB, outAlpha);
        }

        static void ExtractPoints(BuiltTrack track, List<Vector3> dst)
        {
            dst.Clear();
            if (track == null) return;

            if (track.Waypoints != null)
            {
                var wp = track.Waypoints;
                Type wpType = wp.GetType();

                int count = TryGetWaypointCount(wpType, wp);
                if (count >= 4)
                {
                    try
                    {
                        for (int i = 0; i < count; i++)
                            dst.Add(wp.Point(i));
                        if (dst.Count >= 4) return;
                    }
                    catch (Exception)
                    {
                        dst.Clear();
                    }
                }

                if (TryCopyVectorList(wpType, wp, dst) && dst.Count >= 4)
                    return;
                dst.Clear();
            }

            if (track.Checkpoints != null && track.Checkpoints.Count >= 3)
            {
                int cpCount = track.Checkpoints.Count;
                int sub = Mathf.Max(2, 96 / cpCount);
                for (int i = 0; i < cpCount; i++)
                {
                    Vector3 p0 = track.Checkpoints[(i - 1 + cpCount) % cpCount].transform.position;
                    Vector3 p1 = track.Checkpoints[i].transform.position;
                    Vector3 p2 = track.Checkpoints[(i + 1) % cpCount].transform.position;
                    Vector3 p3 = track.Checkpoints[(i + 2) % cpCount].transform.position;
                    for (int step = 0; step < sub; step++)
                        dst.Add(CatmullRom(p0, p1, p2, p3, step / (float)sub));
                }
            }
        }

        static int TryGetWaypointCount(Type wpType, object wp)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            string[] names = { "Count", "Length", "PointCount", "SampleCount" };
            for (int i = 0; i < names.Length; i++)
            {
                PropertyInfo prop = wpType.GetProperty(names[i], flags);
                if (prop != null && prop.PropertyType == typeof(int) && prop.GetIndexParameters().Length == 0)
                    return (int)prop.GetValue(wp, null);

                FieldInfo field = wpType.GetField(names[i], flags);
                if (field != null && field.FieldType == typeof(int))
                    return (int)field.GetValue(wp);
            }
            return 0;
        }

        static bool TryCopyVectorList(Type wpType, object wp, List<Vector3> dst)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            IList<Vector3> best = null;
            int bestScore = int.MinValue;

            PropertyInfo[] props = wpType.GetProperties(flags);
            for (int i = 0; i < props.Length; i++)
            {
                PropertyInfo p = props[i];
                if (p.GetIndexParameters().Length != 0) continue;
                if (!typeof(IList<Vector3>).IsAssignableFrom(p.PropertyType)) continue;
                var list = p.GetValue(wp, null) as IList<Vector3>;
                if (list == null || list.Count < 4) continue;
                int score = ScorePointMemberName(p.Name, list.Count);
                if (score > bestScore) { bestScore = score; best = list; }
            }

            FieldInfo[] fields = wpType.GetFields(flags);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo f = fields[i];
                if (!typeof(IList<Vector3>).IsAssignableFrom(f.FieldType)) continue;
                var list = f.GetValue(wp) as IList<Vector3>;
                if (list == null || list.Count < 4) continue;
                int score = ScorePointMemberName(f.Name, list.Count);
                if (score > bestScore) { bestScore = score; best = list; }
            }

            if (best == null) return false;
            for (int i = 0; i < best.Count; i++)
                dst.Add(best[i]);
            return dst.Count >= 4;
        }

        static int ScorePointMemberName(string memberName, int count)
        {
            string lower = memberName != null ? memberName.ToLowerInvariant() : "";
            if (lower.Contains("right") || lower.Contains("normal") || lower.Contains("tangent")
                || lower.Contains("forward") || lower.Contains("dir") || lower.Contains("up"))
                return -100000 + count;
            if (lower.Contains("point") || lower.Contains("center") || lower.Contains("pos") || lower.Contains("sample"))
                return 100000 + count;
            return count;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
