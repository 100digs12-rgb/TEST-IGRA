using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Space
    {
        // Contact of one rounded part with the same oriented solids used by the players.
        // Return the deepest overlap. Re-query after correction to resolve corners.
        internal float Contact(V p,float r,out V normal)
        {
            float depth=0;
            normal=V.Up;
            float floor=Terrain(p);
            if(p.y<floor+r && p.y>floor-.45f)
            {
                const float step=.018f;
                float sx=Terrain(p+V.Right*step)-Terrain(p-V.Right*step);
                float sz=Terrain(p+V.Forward*step)-Terrain(p-V.Forward*step);
                if(Abs(sx)<.064f && Abs(sz)<.064f)normal=new V(-sx,2*step,-sz).Unit;
                depth=r+(floor-p.y)*normal.y;
            }
            var list=Nearby(p);
            if(list==null)return depth;
            foreach(int i in list)
            {
                var b=solids[i];
                V d=p-b.c;
                if(Abs(d.x)>=b.dx+r || Abs(d.y)>=b.h.y+r || Abs(d.z)>=b.dz+r)continue;
                var local=new V(d.x*b.cs-d.z*b.sn,d.y,d.z*b.cs+d.x*b.sn);
                var edge=local-new V(Math.Clamp(local.x,-b.h.x,b.h.x),Math.Clamp(local.y,-b.h.y,b.h.y),
                    Math.Clamp(local.z,-b.h.z,b.h.z));
                if(edge.Sqr>=r*r)continue;
                float distance=edge.Length;
                if(distance<.000001f)
                {
                    float x=b.h.x-Abs(local.x),y=b.h.y-Abs(local.y),z=b.h.z-Abs(local.z);
                    distance=-Min(x,Min(y,z));
                    edge=y<=x && y<=z ? (local.y<0?-V.Up:V.Up) :
                        x<z?(local.x<0?-V.Right:V.Right):(local.z<0?-V.Forward:V.Forward);
                }
                else edge/=distance;
                if(r-distance<=depth)continue;
                depth=r-distance;
                normal=new V(edge.x*b.cs+edge.z*b.sn,edge.y,edge.z*b.cs-edge.x*b.sn);
            }
            return depth;
        }
    }
}
