using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    // Fixed topology. Keep a non-empty index buffer across restarts (D3D12),
    // update only the vertices that changed and restrict the draw to the live prefix.
    internal sealed class TrailBuffer
    {
        struct Vertex
        {
            public Vector3 position, normal;
            public Color32 color;
            public Vector2 uv;
        }

        readonly Vertex[] vertices;
        readonly Mesh mesh;
        readonly Bounds bounds = new Bounds(Vector3.zero,new Vector3(12000,4000,12000));
        int visible = -1;

        internal TrailBuffer(Mesh target,int capacity,int[] indices)
        {
            mesh=target;
            vertices=new Vertex[capacity*4];
            mesh.SetVertexBufferParams(vertices.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
            mesh.SetTriangles(indices,0,false);
            mesh.bounds=bounds;
        }

        internal void Write(int src,int dst,Vector3[] points,Vector3[] normals,Color32[] colors,Vector2[] uv)
        {
            for(int i=0;i<4;i++)
                vertices[dst+i]=new Vertex {position=points[src+i],normal=normals[src+i],color=colors[src+i],uv=uv[src+i]};
        }

        internal void Send(int start,int count)
        {
            if(count>0) mesh.SetVertexBufferData(vertices,start*4,start*4,count*4,0,MeshUpdateFlags.DontRecalculateBounds);
        }

        internal void Draw(int count)
        {
            // Both callers disable their renderer for an empty trail.
            if(count==0 || count==visible) return;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,count*6) {bounds=bounds,vertexCount=count*4},
                MeshUpdateFlags.DontRecalculateBounds);
            visible=count;
        }
    }
}
