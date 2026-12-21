using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Abyss.Core;
using Object=UnityEngine.Object;

namespace Abyss
{
    // Bounded streams of low-poly fragments, independent of collision and damage.
    sealed class Flecks : IDisposable
    {
        struct Spark
        {
            public Vector3 point,velocity,axis;
            public float age,life,size,gravity,stretch;
            public int index;
        }
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly List<Spark> active=new List<Spark>();
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Material> palette=new List<Material>();
        readonly List<List<int>> triangles=new List<List<int>>();
        readonly Dictionary<string,int> indices=new Dictionary<string,int>();
        struct Ribbon
        {
            public Vector3 a,b,c,d;
            public int index;
        }
        readonly List<Ribbon> strips=new List<Ribbon>();
        readonly ArtBank bank;
        public Flecks(Transform parent,ArtBank art)
        {
            bank=art;
            var go=new GameObject("Пыль и частицы");
            go.transform.SetParent(parent,false);
            var filter=go.AddComponent<MeshFilter>();
            renderer=go.AddComponent<MeshRenderer>();
            renderer.receiveShadows=false;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            mesh=new Mesh{name="Осколки"};mesh.MarkDynamic();filter.sharedMesh=mesh;
        }
        int MaterialIndex(string surface)
        {
            if(!indices.TryGetValue(surface,out int index))
            {
                index=palette.Count;
                indices[surface]=index;palette.Add(bank.Mat("Base."+surface));triangles.Add(new List<int>());
                renderer.sharedMaterials=palette.ToArray();
            }
            return index;
        }
        public void Quad(string surface,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            if(strips.Count>=1200)return;
            strips.Add(new Ribbon{index=MaterialIndex(surface),a=a,b=b,c=c,d=d});
        }
        public void Line(string surface,Vector3 a,Vector3 b,Vector3 viewer,float start,float end)
        {
            Vector3 axis=b-a;
            float length=axis.sqrMagnitude;
            if(length<.0000001f)return;
            float t=Mathf.Clamp01(Vector3.Dot(axis,viewer-a)/length);
            float gap=(viewer-(a+axis*t)).magnitude;
            // Trim a ribbon that crosses the lens. Close-up glow must never span the screen.
            if(gap<.102f)
            {
                float radius=.12f/Mathf.Sqrt(length);
                if(t<.5f)a+=axis*Mathf.Min(1,t+radius);
                else b-=axis*Mathf.Min(1,1-t+radius);
            }
            start=Mathf.Min(start,(a-viewer).magnitude*.057f);
            end=Mathf.Min(end,(b-viewer).magnitude*.057f);
            Vector3 n=Vector3.Cross(b-a,viewer-a).normalized;
            if(n.sqrMagnitude<.9f)return;
            Quad(surface,a+n*start,a-n*start,b-n*end,b+n*end);
        }
        public void Add(string surface,Vector3 position,Vector3 velocity,float size,float life,float gravity,float stretch=1)
        {
            if(active.Count>=880 || size<=0 || life<=0)return;
            int index=MaterialIndex(surface);
            Vector3 axis=Vector3.Cross(velocity,Vector3.up);
            if(axis.sqrMagnitude<.00001f)axis=Vector3.right;
            active.Add(new Spark{point=position,velocity=velocity,axis=axis.normalized,size=size,
                gravity=gravity,life=life,index=index,stretch=stretch});
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,List<int> list)
        {
            Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
            int k=vertices.Count;
            list.Add(k);list.Add(k+1);list.Add(k+2);
            vertices.Add(a);vertices.Add(b);vertices.Add(c);
            uv.Add(Vector2.zero);uv.Add(Vector2.up*.125f);uv.Add(Vector2.right*.125f);
            normals.Add(normal);normals.Add(normal);normals.Add(normal);
        }
        public void Tick(float dt,Vector3 viewer)
        {
            if(active.Count==0 && strips.Count==0)
            {
                if(renderer.enabled)renderer.enabled=false;
                return;
            }
            if(!renderer.enabled)renderer.enabled=true;
            foreach(var list in triangles)list.Clear();
            vertices.Clear();normals.Clear();uv.Clear();
            foreach(var s in strips)
            {
                if((.25f*(s.a+s.b+s.c+s.d)-viewer).sqrMagnitude<.01f)continue;
                var list=triangles[s.index];
                Face(s.a,s.b,s.d,list);Face(s.d,s.b,s.c,list);
                Face(s.d,s.b,s.a,list);Face(s.c,s.b,s.d,list);
            }
            strips.Clear();
            for(int i=active.Count-1;i>=0;i--)
            {
                var s=active[i];
                s.age+=dt;
                if(s.age>=s.life)
                {
                    active[i]=active[active.Count-1];active.RemoveAt(active.Count-1);continue;
                }
                s.point+=s.velocity*dt;
                s.velocity.y-=s.gravity*dt;
                var location=s.point;
                active[i]=s;
                float gap=(location-viewer).magnitude;
                if(gap<=.105f)continue;
                float r=s.size*(1-Mathf.Pow(s.age/s.life,2));
                r=Mathf.Min(r,.048f*gap/Mathf.Max(1,s.stretch))*Mathf.SmoothStep(0,1,(gap-.105f)*6.7f);
                Vector3 up=s.velocity.sqrMagnitude>.0001f?s.velocity.normalized:Vector3.up;
                Vector3 x=s.axis*r, z=Vector3.Cross(up,x);
                Vector3 a=location+up*(r*s.stretch),b=location-Vector3.Scale(up,new Vector3(r,r,r))*.71f;
                Vector3 u=location+x,v=location+z,w=location-x-z*.45f;
                var list=triangles[s.index];
                Face(a,u,v,list);Face(a,v,w,list);Face(a,w,u,list);
                Face(b,v,u,list);Face(b,w,v,list);Face(b,u,w,list);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.subMeshCount=triangles.Count;
            for(int k=0;k<triangles.Count;k++)mesh.SetTriangles(triangles[k],k,false);
            mesh.RecalculateBounds();
        }
        public void Clear(){active.Clear();strips.Clear();mesh.Clear();renderer.enabled=false;}
        public void Dispose(){if(mesh)Object.Destroy(mesh);}
    }
}
