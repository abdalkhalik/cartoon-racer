using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public partial class CarController
    {
        ImpactPanels panels;
        internal void Crumple(Vector3 push,float strength,Vector3? contact=null)
        {
            if(!Visual || !Visual.CraftedBody || IsGhost || ShieldActive || strength<.36f || push.sqrMagnitude<.001f) return;
            if(!panels) panels=gameObject.AddComponent<ImpactPanels>();
            panels.Hit(this,push.normalized,strength,contact);
        }
    }

    // Work on one instance's opaque body, never its wheels, bones, controls or shared asset.
    // A panel is a connected set of triangles from the original artist's mesh.
    internal sealed class ImpactPanels : MonoBehaviour
    {
        MeshFilter filter;
        MeshRenderer surface;
        Mesh original,damaged;
        CraftedSection section;
        Vector3[] points;
        Color32[] paint;
        int[] group;
        readonly List<int> gone=new List<int>(2);
        readonly List<GameObject> fragments=new List<GameObject>(2);
        float next;
        internal int Hits {get;private set;}
        internal int Detached => gone.Count;

        bool Prepare(CarVisual visual)
        {
            var model=visual.CraftedMachine;
            if(model==null) return false;
            for(int i=0;i<model.Renderers.Length;i++)
            {
                var piece=model.RendererSections[i];
                if(piece==null || piece.Name!="body" || piece.Glass || piece.Skinned || !model.Renderers[i]) continue;
                surface=model.Renderers[i];
                filter=surface.GetComponent<MeshFilter>();
                if(!filter || !filter.sharedMesh) continue;
                original=filter.sharedMesh;
                section=piece;
                offset=piece.NodeIndex>=0?model.Asset.Nodes[piece.NodeIndex].BindPos:Vector3.zero;
                points=new Vector3[piece.VertexCount];
                for(int j=0;j<points.Length;j++) points[j]=piece.Positions[j]-offset;
                paint=(Color32[])piece.Colors.Clone();
                damaged=new Mesh{name="Race body",indexFormat=original.indexFormat};
                damaged.vertices=points;
                damaged.normals=piece.Normals;
                damaged.SetUVs(0,piece.Extra);
                if(piece.Uv!=null)
                {
                    var uv=new Vector4[points.Length];
                    CraftedAsset.WriteSectionSurfaceUV(piece,uv,0);
                    damaged.SetUVs(1,uv);
                }
                damaged.triangles=piece.Indices;
                filter.sharedMesh=damaged;
                return true;
            }
            return false;
        }

        // Several racers can share a model. Discover its removable pieces only once.
        struct Piece { internal int Id,Count; internal Bounds Bounds; }
        sealed class Layout
        {
            internal int[] Group;
            internal readonly List<Piece> Pieces=new List<Piece>();
        }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CraftedSection,Layout> Layouts=new();
        Vector3 offset;

        static Layout BuildLayout(CraftedSection body)
        {
            var result=new Layout{Group=new int[body.VertexCount]};
            var ids=result.Group;
            int Root(int v)
            {
                while(ids[v]!=v) { ids[v]=ids[ids[v]];v=ids[v]; }
                return v;
            }
            for(int i=0;i<ids.Length;i++) ids[i]=i;
            var indices=body.Indices;
            for(int i=0;i<indices.Length;i+=3)
            {
                int root=Root(indices[i]);
                ids[Root(indices[i+1])]=root;
                ids[Root(indices[i+2])]=root;
            }
            // Scratch storage is returned immediately and shared across vehicle families.
            var pool=System.Buffers.ArrayPool<Piece>.Shared;
            var bounds=pool.Rent(ids.Length);
            try
            {
                System.Array.Clear(bounds,0,ids.Length);
                for(int i=0;i<ids.Length;i++)
                {
                    int id=ids[i]=Root(i);
                    ref Piece entry=ref bounds[id];
                    if(entry.Count++==0) {entry.Id=id;entry.Bounds=new Bounds(body.Positions[i],Vector3.zero);}
                    else entry.Bounds.Encapsulate(body.Positions[i]);
                }
                for(int i=0;i<ids.Length;i++)
                {
                    if(bounds[i].Count<8) continue;
                    float size=bounds[i].Bounds.size.magnitude;
                    if(size>=.26f && size<=1.58f) result.Pieces.Add(bounds[i]);
                }
            }
            finally { pool.Return(bounds); }
            return result;
        }

        internal void Hit(CarController car,Vector3 push,float strength,Vector3? contact)
        {
            if(Time.time<next || Hits>=4) return;
            next=Time.time+.48f;
            if(!damaged && !Prepare(car.Visual)) return;
            var tr=surface.transform;
            Vector3 inward=tr.InverseTransformDirection(push).normalized;
            var box=original.bounds;
            var outer=box.center-Vector3.Scale(inward,box.extents);
            Vector3 target=contact.HasValue ? box.ClosestPoint(tr.InverseTransformPoint(contact.Value)):outer;
            float nearest=float.MaxValue;
            Vector3 hit=target;
            for(int i=0;i<points.Length;i++)
            {
                if(group!=null && gone.Contains(group[i])) continue;
                float d=(points[i]-target).sqrMagnitude;
                if(d<nearest) { hit=points[i]; nearest=d; }
            }
            Hits++;
            float radius=Mathf.Clamp(box.size.magnitude*.18f,.47f,1.08f);
            for(int i=0;i<points.Length;i++)
            {
                float q=1-(points[i]-hit).sqrMagnitude/(radius*radius);
                if(q<=0) continue;
                float fold=q*q*strength;
                points[i]+=inward*(fold*.24f);
                var color=paint[i];
                float shade=1-.68f*fold;
                paint[i]=new Color32((byte)(color.r*shade),(byte)(color.g*shade),(byte)(color.b*shade),color.a);
            }
            damaged.vertices=points;
            damaged.colors32=paint;
            if(gone.Count<2 && (strength>=.67f || Hits>=3)) Separate(car,hit,push,radius);
            damaged.RecalculateBounds();
        }

        void Separate(CarController car,Vector3 hit,Vector3 push,float radius)
        {
            var layout=Layouts.GetValue(section,BuildLayout);
            group=layout.Group;
            float best=radius*1.6f;
            int chosen=-1, n=0;
            foreach(var piece in layout.Pieces)
            {
                if(gone.Contains(piece.Id)) continue;
                float score=(hit-(piece.Bounds.center-offset)).magnitude-.21f*piece.Bounds.size.magnitude;
                if(score<best){best=score;chosen=piece.Id;n=piece.Count;}
            }
            if(chosen<0) return;
            var limits=new Bounds(points[chosen],Vector3.zero);
            for(int i=0;i<group.Length;i++) if(group[i]==chosen) limits.Encapsulate(points[i]);
            Vector3 center=limits.center;
            var remap=System.Buffers.ArrayPool<int>.Shared.Rent(points.Length);
            var vertices=new Vector3[n];
            var normals=new Vector3[n];
            var colors=new Color32[n];
            var extras=new Vector4[n];
            int at=0;
            for(int i=0;i<points.Length;i++) if(group[i]==chosen)
            {
                remap[i]=at;
                vertices[at]=points[i]-center;
                normals[at]=section.Normals[i];
                colors[at]=paint[i];
                extras[at++]=section.Extra[i];
            }
            var keep=new List<int>(section.Indices.Length);
            var scrap=new List<int>(n*3);
            foreach(int i in section.Indices)
            {
                if(group[i]==chosen) scrap.Add(remap[i]);
                else if(!gone.Contains(group[i])) keep.Add(i);
            }
            System.Buffers.ArrayPool<int>.Shared.Return(remap);
            if(scrap.Count==0) return;
            gone.Add(chosen);
            damaged.SetTriangles(keep,0);
            var fragment=new Mesh{name="Torn panel",vertices=vertices,normals=normals,colors32=colors};
            fragment.SetUVs(0,extras);
            fragment.SetTriangles(scrap,0);
            var go=Build.MeshObject("Loose panel",null,fragment,surface.sharedMaterial,false);
            go.AddComponent<OwnMesh>();
            go.transform.SetPositionAndRotation(surface.transform.TransformPoint(center),surface.transform.rotation);
            go.transform.localScale=surface.transform.lossyScale;
            var block=new MaterialPropertyBlock();
            surface.GetPropertyBlock(block);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            fragments.Add(go);
            var velocity=car.Body.GetPointVelocity(go.transform.position)*.62f-push*3.4f+Vector3.up*3.2f;
            go.AddComponent<LoosePanel>().Launch(velocity,car.transform.position,car.Vehicle.IsWater());
        }

        internal void Restore()
        {
            if(filter && filter.sharedMesh==damaged) filter.sharedMesh=original;
            if(damaged) Destroy(damaged);
            foreach(var go in fragments) if(go) Destroy(go);
            fragments.Clear();
            gone.Clear();
            next=0;
            Hits=0;
            damaged=original=null;
            points=null; paint=null; group=null; section=null;
        }
        void OnDisable()=>Restore();
    }

    // Transient display only. No colliders, random draws or forces applied to racers.
    internal sealed class LoosePanel : MonoBehaviour
    {
        Vector3 motion,axis,startScale;
        float age,floor,spin=485;
        bool water;
        internal void Launch(Vector3 v,Vector3 road,bool wet)
        {
            motion=v;
            axis=(transform.right+transform.forward*.47f).normalized;
            startScale=transform.localScale;
            floor=road.y+.09f;
            water=wet;
        }
        void Update()
        {
            float dt=Time.deltaTime;
            age+=dt;
            motion.y-=12*dt;
            var pos=transform.position+motion*dt;
            if(pos.y<floor && motion.y<0)
            {
                pos.y=floor;motion.y*=-.32f;
                motion*=.67f;spin*=.6f;
                if(water) age=Mathf.Max(age,1.35f);
            }
            transform.position=pos;
            transform.Rotate(axis,spin*dt,Space.World);
            if(age>1.3f) transform.localScale=startScale*Mathf.Clamp01((1.8f-age)*2);
            if(age>=1.8f) Destroy(gameObject);
        }
    }
}
