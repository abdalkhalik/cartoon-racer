using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// One mesh out of many small coloured shapes. Colour, polish, metal and light are stored in the points, as in the
    /// vehicle models, so the whole thing is drawn in one go with <see cref="Material"/>.
    /// </summary>
    internal sealed class PaintedMesh
    {
        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Color32> _colors = new List<Color32>();
        readonly List<Vector4> _extra = new List<Vector4>();
        readonly List<int> _corners = new List<int>();
        Color32 _color = new Color32(255, 255, 255, 90);
        Vector4 _surface = new Vector4(0, 0, 1, 0);

        static readonly int[] Faces = { 0, 4, 6, 2,  1, 3, 7, 5,  0, 1, 5, 4,  2, 6, 7, 3,  0, 2, 3, 1,  4, 5, 7, 6 };

        internal static Material Material => MatFactory.Crafted(Color.white);

        /// <summary>The finish of everything that is added from here on.</summary>
        internal PaintedMesh Use(Color color, float smooth = .35f, float metal = 0, float glow = 0)
        {
            color.a = smooth;
            _color = color;
            _surface = new Vector4(metal, 0, 1, glow);
            return this;
        }

        /// <summary>A flat triangle, seen from the side where its corners run clockwise.</summary>
        internal void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            Point(a, normal);
            Point(b, normal);
            Point(c, normal);
            int n = _points.Count;
            _corners.Add(n - 3);
            _corners.Add(n - 2);
            _corners.Add(n - 1);
        }

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            Point(a, normal);
            Point(b, normal);
            Point(c, normal);
            Point(d, normal);
            int n = _points.Count - 4;
            _corners.Add(n);
            _corners.Add(n + 1);
            _corners.Add(n + 2);
            _corners.Add(n);
            _corners.Add(n + 2);
            _corners.Add(n + 3);
        }

        void Point(Vector3 at, Vector3 normal)
        {
            _points.Add(at);
            _normals.Add(normal);
            _colors.Add(_color);
            _extra.Add(_surface);
        }

        internal PaintedMesh Box(Vector3 at, Vector3 size, Quaternion turn)
        {
            Vector3 Corner(int i) => at + turn * Vector3.Scale(size * .5f,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            for (int i = 0; i < Faces.Length; i += 4)
                Quad(Corner(Faces[i]), Corner(Faces[i + 1]), Corner(Faces[i + 2]), Corner(Faces[i + 3]));
            return this;
        }

        internal PaintedMesh Box(Vector3 at, Vector3 size)
        {
            return Box(at, size, Quaternion.identity);
        }

        internal Mesh Finish(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _extra);
            mesh.SetTriangles(_corners, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The finished shape as an object of its own, with a mesh that goes away together with it.</summary>
        internal GameObject Place(string name, Transform parent)
        {
            var go = Build.MeshObject(name, parent, Finish(name), Material, false);
            go.AddComponent<OwnMesh>();
            return go;
        }
    }

    /// <summary>Frees the mesh that was made for this object alone.</summary>
    internal sealed class OwnMesh : MonoBehaviour
    {
        void OnDestroy()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) Build.SafeDestroy(filter.sharedMesh);
        }
    }
}
