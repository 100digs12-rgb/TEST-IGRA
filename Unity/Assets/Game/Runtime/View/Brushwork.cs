using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Abyss
{
    // One dynamic, depth-tested strip mesh for the frame. No material instances
    // are allocated during an attack. HDR vertex colours are kept as floats.
    sealed class Brushwork : System.IDisposable
    {
        readonly MeshRenderer renderer;
        readonly Material ink;
        readonly Mesh geometry;
        readonly List<Vector3> vertices=new(1024);
        readonly List<Vector2> uv=new(1024);
        readonly List<Color> tones=new(1024);
        readonly List<int> indices=new(1536);
        public Brushwork(Transform parent,string name="Взмах",string shader="Look/Brush")
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            ink=new Material(Resources.Load<Shader>(shader)){name=name};
            renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;renderer.enabled=false;
            geometry=new Mesh{name=name};
            geometry.MarkDynamic();
            obj.GetComponent<MeshFilter>().sharedMesh=geometry;
        }
        public void Span(Vector3 from,Vector3 to,Vector3 left,Vector3 right,Color a,Color b,float u0=0,float u1=1)
        {
            int k=vertices.Count;
            if(k>=24576 || (from-to).sqrMagnitude<.0000001f)return;
            vertices.Add(from-left);vertices.Add(from+left);
            vertices.Add(to+right);vertices.Add(to-right);
            uv.Add(new Vector2(u0,-1));uv.Add(new Vector2(u0,1));
            uv.Add(new Vector2(u1,1));uv.Add(new Vector2(u1,-1));
            tones.Add(a);tones.Add(a);tones.Add(b);tones.Add(b);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
            indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
#if ABYSS_QA
        public int SampleCount=>renderer.enabled?geometry.vertexCount:0;
        public Bounds SampleBounds=>renderer.bounds;
#endif
        public void Draw()
        {
            if(vertices.Count==0)
            {
                if(renderer.enabled)renderer.enabled=false;
                return;
            }
            geometry.Clear();
            geometry.SetVertices(vertices);geometry.SetUVs(0,uv);geometry.SetColors(tones);
            geometry.SetTriangles(indices,0,true);
            Clear();
            renderer.enabled=true;
        }
        public void Clear()
        {
            vertices.Clear();uv.Clear();tones.Clear();indices.Clear();
        }
        public void Hide(){Clear();renderer.enabled=false;}
        public void Dispose()
        {
            Object.Destroy(geometry);
            Object.Destroy(ink);
            Object.Destroy(renderer.gameObject);
        }
    }
}
