using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Abyss
{
    // One dynamic mesh for up to ten simultaneous grips. Adjacent spans share
    // both edge vertices, even along the almost head-on first-person sight line.
    sealed class TetherRibbons
    {
        readonly Mesh mesh;
        readonly GameObject go;
        readonly Material mat;
        readonly List<Vector3> v=new(512);
        readonly List<Vector4> uv=new(512);
        readonly List<int> tri=new(1536);
        readonly Vector3[] spine=new Vector3[43];
        Vector3 viewer;
        public TetherRibbons(Transform parent)
        {
            mat=new Material(Resources.Load<Shader>("Look/Tether")){name="Нить захвата"};
            mesh=new Mesh{name="Магический захват"};mesh.MarkDynamic();
            go=FireSurface.Place(parent,mesh,mat);
            go.SetActive(false);
        }
        public void Begin(Vector3 eye)
        {
            viewer=eye;v.Clear();uv.Clear();tri.Clear();
        }
        void Row(bool first,Vector3 c,Vector3 width,float u,float clock,float tint)
        {
            int k=v.Count;
            width=Vector3.ClampMagnitude(width,(c-viewer).magnitude*.081f);
            v.Add(c-width);v.Add(c+width);
            uv.Add(new Vector4(-1,u,clock,tint));uv.Add(new Vector4(1,u,clock,tint));
            if(first)return;
            tri.Add(k-2);tri.Add(k);tri.Add(k-1);
            tri.Add(k-1);tri.Add(k);tri.Add(k+1);
        }
        public void Line(Vector3 a,Vector3 b,float weight,float near,float time,float radius)
        {
            float length=(b-a).magnitude;
            if(length<.032f)return;
            var axis=(b-a)/length;
            Vector3 x=Vector3.Cross(axis,Abs(axis.y)>.94f?Vector3.right:Vector3.up).normalized;
            Vector3 y=Vector3.Cross(axis,x);
            float ratio=Clamp((a-viewer).magnitude/Max(.01f,(b-viewer).magnitude),.032f,1);
            int steps=spine.Length-1;
            for(int j=0;j<3;j++)
            {
                for(int i=0;i<=steps;i++)
                {
                    float u=(float)i/steps;
                    // Sample by apparent length near the hand and by metres near the item.
                    float t=Lerp(u*ratio/(1-u+u*ratio),u*u,.24f);
                    float wave=Sin(PI*u)*Min(.042f,length*.027f)*weight;
                    float angle=13*u+time*4.5f+j*PI;
                    Vector3 c=Vector3.Lerp(a,b,t)+Vector3.up*(wave*.8f);
                    if(j!=0)c+=(x*Sin(angle)+y*Cos(angle))*(wave*(j==1?.88f:.66f));
                    spine[i]=c;
                }
                var previous=Vector3.zero;
                for(int i=0;i<=steps;i++)
                {
                    float u=(float)i/steps;
                    var tangent=spine[Min(i+1,steps)]-spine[Max(i-1,0)];
                    var w=Vector3.Cross(tangent,spine[i]-viewer).normalized;
                    if(Vector3.Dot(previous,w)<0)w=-w;
                    previous=w;
                    float width=Lerp(near,1,u*u)*weight*(j==0?.039f:.0125f);
                    Row(i==0,spine[i],w*width,u,time,j==0?0:j==1?.48f:.72f);
                }
            }
            // Broken arcs and three gilded diamonds follow the physical centre of the item.
            float size=weight*radius*(1+.035f*Sin(time*5.7f));
            var center=b-axis*(radius*.57f);
            for(int j=0;j<3;j++)
            {
                float phase=j*(2*PI/3)-time*1.41f;
                Vector3 Unit(float angle)=>x*Cos(angle)+y*Sin(angle);
                for(int i=0;i<=19;i++)
                {
                    float u=i/19f;
                    Vector3 radial=Unit(phase+.17f+u*1.74f);
                    Row(i==0,center+radial*size,radial*((.009f+.012f*Sin(PI*u))*weight),u,time,.34f);
                }
                var r=Unit(phase);var side=Unit(phase+PI*.5f);
                var gem=center+r*size;
                Row(true,gem-r*(.027f*weight),Vector3.zero,0,time,1);
                Row(false,gem,side*(.026f*weight),.5f,time,1);
                Row(false,gem+r*(.027f*weight),Vector3.zero,1,time,1);
            }
        }
        public void End()
        {
            if(v.Count==0){if(go.activeSelf)go.SetActive(false);return;}
            mesh.Clear();
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
            if(!go.activeSelf)go.SetActive(true);
        }
        public void Hide()=>go.SetActive(false);
        public void Release(){Object.Destroy(go);Object.Destroy(mesh);Object.Destroy(mat);}
    }
}
