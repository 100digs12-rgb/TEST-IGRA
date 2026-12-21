using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Abyss
{
    // A continuous tube with short, moving sheets of flame. All coordinates use metres.
    sealed class Jet : IDisposable
    {
        const int Core=42,Packets=35,Length=9,Sides=7;
        const float Tau=2*PI;
        static readonly Color32 hot=new(255,239,125,255),lemon=new(255,185,26,255),
            amber=new(255,106,11,255),edge=new(247,48,5,255),coal=new(200,24,7,255);
        readonly Vector3[] coords=new Vector3[(Core+1+Packets*(Length+1))*Sides];
        readonly Mesh mesh;
        readonly GameObject go;
        readonly Vector2[] circle=new Vector2[Sides];
        public int owner;
        public float age;
        public bool Active=>go.activeSelf;
        public Jet(Transform parent,Material surface)
        {
            mesh=new Mesh{name="Поток из чаши"};
            mesh.MarkDynamic();
            var colors=new Color32[coords.Length];
            var indices=new int[(Core+Packets*Length)*Sides*6];
            for(int i=0;i<Sides;i++)circle[i]=new Vector2(Cos(i*Tau/Sides),Sin(i*Tau/Sides));
            int v=0,k=0;
            for(int i=-1;i<Packets;i++)
            {
                int n=i<0?Core:Length;
                Color32 a=i<0?hot:i%5==1?amber:i%5==3?hot:lemon;
                Color32 b=i<0?lemon:i%5==0?coal:i%3==0?amber:edge;
                for(int r=0;r<=n;r++)
                for(int s=0;s<Sides;s++,v++)
                {
                    colors[v]=Color32.Lerp(a,b,Clamp01((float)r/n+.087f*Sin(s*3+i*8+r*.47f)));
                    if(r==n)continue;
                    int next=s==Sides-1?v-Sides+1:v+1;
                    indices[k++]=v;indices[k++]=v+Sides;indices[k++]=next;
                    indices[k++]=next;indices[k++]=v+Sides;indices[k++]=next+Sides;
                }
            }
            mesh.vertices=coords;mesh.colors32=colors;mesh.triangles=indices;
            go=FireSurface.Place(parent,mesh,surface);
            Hide();
        }
        public void Hide(){go.SetActive(false);owner=0;age=0;}
        public void Draw(Vector3 from,Vector3 to,float t,float scale,int quality)
        {
            Vector3 axis=to-from;
            float length=axis.magnitude;
            axis=length<.001f?Vector3.forward:axis/length;
            Vector3 x=Vector3.Cross(Vector3.up,axis);
            x=x.sqrMagnitude>.00001f?x.normalized:Vector3.right;
            Vector3 y=Vector3.Cross(axis,x);
            if(!Active)go.SetActive(true);
            go.transform.position=from;
            float near=Min(1,length*2.7f);
            int k=0;
            for(int j=0;j<=Core;j++)
            {
                float u=(float)j/Core,phase=25*u-58*t;
                float zoom=Lerp(scale,1,Min(1,u*length*1.1f));
                float radius=(.038f+.066f*u)*(.91f+.155f*Sin(phase)+.11f*Sin(2.24f*phase)+.07f*Cos(3*phase))*zoom*near;
                Vector3 c=axis*(u*length)+(.01f+.022f*u)*Sin(PI*u)*zoom*(y*Sin(phase*.56f)+x*Cos(phase*.77f));
                for(int s=0;s<Sides;s++)
                    coords[k++]=c+radius*(x*circle[s].x+y*circle[s].y)*(1+.17f*Sin(3*s+phase));
            }
            int pack=quality==0?16:quality==1?25:Packets;
            for(int i=0;i<pack;i++)
            {
                float a=i*2.39996f;
                float u=Repeat(t*(2.18f+.13f*(i%7))+i*.618034f,1);
                float zoom=Lerp(scale,1,Min(1,u*length*1.13f))*near;
                float angle=a+.62f*Sin(6*u+a);
                Vector3 side=y*Sin(angle)+x*Cos(angle);
                Vector3 tangent=Vector3.Cross(axis,side);
                float pulse=Pow(Max(0,Sin(PI*u)),.78f);
                float span=Min(length*.27f,.43f+.59f*Pow(Sin(a),2))*pulse;
                float z0=(length-span)*Pow(u,1.14f);
                Vector3 origin=axis*z0+side*((.027f+u*.125f)*pulse*zoom);
                for(int j=0;j<=Length;j++)
                {
                    float v=(float)j/Length;
                    float wake=v*5-u*15+a;
                    float r=(.028f+.086f*u)*pulse*zoom*Pow(Max(0,Sin(PI*v)),.72f)
                        *(1+.23f*Sin(3*wake)+.19f*Cos(4*wake));
                    Vector3 c=origin+axis*(v*span)+zoom*pulse*v*(side*(.04f+u*.135f)*v+
                        tangent*Sin(wake)*.066f+Vector3.up*(.17f*u*u*v));
                    for(int s=0;s<Sides;s++)coords[k++]=c+r*(side*circle[s].x+tangent*circle[s].y*.73f);
                }
            }
            if(k<coords.Length)Array.Clear(coords,k,coords.Length-k);
            mesh.SetVertices(coords,0,coords.Length,MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds=new Bounds(axis*(length*.5f),new Vector3(Abs(axis.x),Abs(axis.y),Abs(axis.z))*length+Vector3.one*2);
        }
        public void Dispose(){if(go)Object.Destroy(go);if(mesh)Object.Destroy(mesh);}
    }
}
