using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    /// <summary>
    /// Circular artificial horizon rendered from the <c>horizon</c> piece of the controls atlas.
    /// Rotates with plane bank and shifts vertically with climb through texture coordinates while
    /// clamping strictly inside the piece bounds so adjacent atlas regions never bleed in.
    /// </summary>
    public sealed class HorizonDisc : MaskableGraphic
    {
        const int Segments = 48;
        const float EdgeInsetPoints = 2f;

        static readonly float[] CosTable = BuildCosTable();
        static readonly float[] SinTable = BuildSinTable();

        public float Radius = 102f;
        public float SoftEdge = 1.5f;

        float _bankDeg;
        float _climbOffset;
        bool _uvCached;
        Rect _pxRect;
        Vector2 _texSize;

        static float[] BuildCosTable()
        {
            var table = new float[Segments];
            float step = (Mathf.PI * 2f) / Segments;
            for (int i = 0; i < Segments; i++)
                table[i] = Mathf.Cos(i * step);
            return table;
        }

        static float[] BuildSinTable()
        {
            var table = new float[Segments];
            float step = (Mathf.PI * 2f) / Segments;
            for (int i = 0; i < Segments; i++)
                table[i] = Mathf.Sin(i * step);
            return table;
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public override Texture mainTexture
        {
            get
            {
                Texture2D atlas = ControlArt.AtlasTexture;
                return atlas != null ? (Texture)atlas : s_WhiteTexture;
            }
        }

        /// <summary>
        /// Sets the bank angle in degrees (right wing down = positive) and vertical climb offset
        /// in canvas units (climb = positive, moves horizon downward so more sky shows).
        /// Rebuilds geometry only when values actually change.
        /// </summary>
        public void SetAttitude(float bankDeg, float climbOffset)
        {
            if (Mathf.Abs(bankDeg - _bankDeg) <= 0.05f && Mathf.Abs(climbOffset - _climbOffset) <= 0.05f)
                return;

            _bankDeg = bankDeg;
            _climbOffset = climbOffset;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            float rIn = Mathf.Max(1f, Radius);
            float rOut = rIn + Mathf.Max(0f, SoftEdge);

            if (!_uvCached)
                _uvCached = ControlArt.TryGetPixelRect("horizon", out _pxRect, out _texSize);

            float uvMinX, uvMaxX, uvMinY, uvMaxY, uvCx, uvCy, uvPerUnitX, uvPerUnitY;
            if (_uvCached && _texSize.x > 1f && _texSize.y > 1f)
            {
                float invW = 1f / _texSize.x;
                float invH = 1f / _texSize.y;
                uvMinX = (_pxRect.xMin + EdgeInsetPoints) * invW;
                uvMaxX = (_pxRect.xMax - EdgeInsetPoints) * invW;
                uvMinY = (_pxRect.yMin + EdgeInsetPoints) * invH;
                uvMaxY = (_pxRect.yMax - EdgeInsetPoints) * invH;
                uvCx = (_pxRect.xMin + _pxRect.xMax) * 0.5f * invW;
                uvCy = (_pxRect.yMin + _pxRect.yMax) * 0.5f * invH;
                float scale = ControlArt.Scale;
                uvPerUnitX = scale * invW;
                uvPerUnitY = scale * invH;
            }
            else
            {
                uvMinX = 0f; uvMaxX = 1f;
                uvMinY = 0f; uvMaxY = 1f;
                uvCx = 0.5f; uvCy = 0.5f;
                uvPerUnitX = 0.5f / rOut;
                uvPerUnitY = 0.5f / rOut;
            }

            float rad = _bankDeg * Mathf.Deg2Rad;
            float cosB = Mathf.Cos(rad);
            float sinB = Mathf.Sin(rad);

            Color32 colIn = color;
            Color32 colOut = colIn;
            colOut.a = 0;

            UIVertex v = UIVertex.simpleVert;

            // Vertex 0: centre.
            v.position = Vector3.zero;
            v.color = colIn;
            v.uv0 = SampleUv(0f, 0f, cosB, sinB, _climbOffset, uvCx, uvCy, uvPerUnitX, uvPerUnitY,
                uvMinX, uvMaxX, uvMinY, uvMaxY);
            vh.AddVert(v);

            // Vertices 1..Segments: solid inner circle.
            for (int i = 0; i < Segments; i++)
            {
                float px = CosTable[i] * rIn;
                float py = SinTable[i] * rIn;
                v.position = new Vector3(px, py, 0f);
                v.color = colIn;
                v.uv0 = SampleUv(px, py, cosB, sinB, _climbOffset, uvCx, uvCy, uvPerUnitX, uvPerUnitY,
                    uvMinX, uvMaxX, uvMinY, uvMaxY);
                vh.AddVert(v);
            }

            // Vertices (Segments + 1)..(2 * Segments): transparent soft outer rim.
            for (int i = 0; i < Segments; i++)
            {
                float px = CosTable[i] * rOut;
                float py = SinTable[i] * rOut;
                v.position = new Vector3(px, py, 0f);
                v.color = colOut;
                v.uv0 = SampleUv(px, py, cosB, sinB, _climbOffset, uvCx, uvCy, uvPerUnitX, uvPerUnitY,
                    uvMinX, uvMaxX, uvMinY, uvMaxY);
                vh.AddVert(v);
            }

            for (int i = 0; i < Segments; i++)
            {
                int next = (i + 1) % Segments;
                int iIn = 1 + i;
                int nIn = 1 + next;
                int iOut = 1 + Segments + i;
                int nOut = 1 + Segments + next;

                vh.AddTriangle(0, iIn, nIn);
                vh.AddTriangle(iIn, iOut, nOut);
                vh.AddTriangle(iIn, nOut, nIn);
            }
        }

        static Vector2 SampleUv(float px, float py, float cosB, float sinB, float climbOffset,
                                float uvCx, float uvCy, float uvPerUnitX, float uvPerUnitY,
                                float uvMinX, float uvMaxX, float uvMinY, float uvMaxY)
        {
            // Rotate sampling point by -bank so positive bank tilts the horizon up on the right.
            float lx = px * cosB + py * sinB;
            float ly = -px * sinB + py * cosB + climbOffset;
            float u = Mathf.Clamp(uvCx + lx * uvPerUnitX, uvMinX, uvMaxX);
            float v = Mathf.Clamp(uvCy + ly * uvPerUnitY, uvMinY, uvMaxY);
            return new Vector2(u, v);
        }
    }
}
