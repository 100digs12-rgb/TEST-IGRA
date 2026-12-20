using System;
using System.IO;
using System.Collections.Generic;

public static class ModelCheck
{
    struct V { public float x,y,z; public V(float x,float y,float z){this.x=x;this.y=y;this.z=z;} }
    struct Face { public int a,b,c,rgb; }
    static int Channel(int c,double light){return Math.Max(0, Math.Min((int)Math.Round((c&255)*light),255));}
    public static int[] Project(string file,int dim,bool other)
    {
        var points=new List<V>();var tris=new List<Face>();
        using(var rd=new BinaryReader(File.OpenRead(file))){
            while(rd.BaseStream.Position<rd.BaseStream.Length){
                int first=points.Count; int n=rd.ReadInt32(),m=rd.ReadInt32();
                for(int i=0;i<n;i++) points.Add(new V(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle()));
                for(int i=0;i<m;i++) tris.Add(new Face{a=first+rd.ReadInt32(),b=first+rd.ReadInt32(),c=first+rd.ReadInt32(),rgb=rd.ReadInt32()});
            }
        }
        float x1=1e5f,y1=x1,z1=x1,x2=-x1,y2=x2,z2=x2;
        foreach(var p in points) {
            x1=Math.Min(x1,p.x);x2=Math.Max(x2,p.x);y1=Math.Min(y1,p.y);y2=Math.Max(y2,p.y);z1=Math.Min(z1,p.z);z2=Math.Max(z2,p.z);
        }
        float dx=x2-x1,dy=y2-y1,dz=z2-z1;
        float range=Math.Max(Math.Max(dx,Math.Max(dy,dz)),Math.Max(.77f*dx+.64f*dy,.94f*dz+.342f*(.64f*dx+.77f*dy)));
        float scale=dim*.9f/range;
        var pixels=new int[dim*dim*5];
        var depth=new float[pixels.Length];
        for(int i=0;i<depth.Length;i++){depth[i]=float.MaxValue;pixels[i]=unchecked((int)0xff171723);}
        for(int j=0;j<5;j++){
            float a0=(other?new float[]{0,-90,0,0,0}:new float[]{0,180,90,40,-35})[j]*.017453293f;
            float pitch=other?(j==2?1.57079633f:j==3?-1.57079633f:0):j>=3?.34906585f:0;
            float co=(float)Math.Cos(a0),si=(float)Math.Sin(a0),cp=(float)Math.Cos(pitch),sp=(float)Math.Sin(pitch);
            var view=new V[points.Count];
            for(int i=0;i<view.Length;i++){
                V p=points[i];float x=p.x-(x1+x2)*.5f,y=p.y-(y1+y2)*.5f,z=p.z-(z1+z2)*.5f,u=co*x+si*y,v=co*y-si*x;
                view[i]=new V(u*scale+dim*.5f,dim*.5f-(z*cp+v*sp)*scale,(v*cp-z*sp)*scale);
            }
            foreach(var tri in tris){
                V a=view[tri.a],b=view[tri.b],c=view[tri.c];
                float ux=b.x-a.x,uy=b.y-a.y,uz=b.z-a.z,vx=c.x-a.x,vy=c.y-a.y,vz=c.z-a.z;
                float det=ux*vy-uy*vx;
                if(Math.Abs(det)<1e-8f)continue;
                int left=Math.Max((int)Math.Floor(Math.Min(a.x,Math.Min(b.x,c.x))),0);
                int top=Math.Max((int)Math.Floor(Math.Min(a.y,Math.Min(b.y,c.y))),0);
                int right=Math.Min((int)Math.Ceiling(Math.Max(a.x,Math.Max(b.x,c.x))),dim-1);
                int bottom=Math.Min((int)Math.Ceiling(Math.Max(a.y,Math.Max(b.y,c.y))),dim-1);
                float nx=uy*vz-uz*vy,ny=uz*vx-ux*vz;
                double light=.49+.64*Math.Max(0,Math.Sign(det)*(.42*nx+.61*ny+.67*det)/Math.Sqrt(nx*nx+ny*ny+det*det));
                int rgb=other?(j==4?0xbbbbc4:tri.rgb):j==0?0xe9ebfa:j==2?0xa9a2c2:tri.rgb;
                if(!other && j==0)light=1;
                int color=unchecked((int)0xff000000)+(Channel(rgb>>16,light)<<16)+(Channel(rgb>>8,light)<<8)+Channel(rgb,light);
                float inv=1/det;
                for(int y=top;y<=bottom;y++) for(int x=left;x<=right;x++){
                    float rx=x+.5f-a.x,ry=y+.5f-a.y;
                    float s=(rx*vy-ry*vx)*inv,t=(ry*ux-rx*uy)*inv;
                    if(s<0||t<0||s+t>1.00001f)continue;
                    float z=a.z+s*uz+t*vz;
                    int slot=y*dim*5+dim*j+x;
                    if(z<depth[slot]){depth[slot]=z;pixels[slot]=color;}
                }
            }
        }
        return pixels;
    }
}
