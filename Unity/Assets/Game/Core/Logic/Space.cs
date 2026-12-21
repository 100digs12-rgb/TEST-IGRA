using System;
using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    // One oriented volume definition for collision, line of sight, action targeting and the camera.
    public readonly struct Solid
    {
        public readonly string id;
        public readonly V c, h;
        public readonly float bottom, top, yaw, dx, dz, cs, sn;
        public readonly bool walkable;
        public Solid(string name,V center,V size,float heading=0,bool walkable=false)
        {
            id=name; c=center; h=size*.5f; yaw=heading;
            bottom=c.y-h.y; top=c.y+h.y;
            cs=Cos(heading*V.Rad); sn=Sin(heading*V.Rad);
            dx=Abs(cs)*h.x+Abs(sn)*h.z;
            dz=Abs(sn)*h.x+Abs(cs)*h.z;
            this.walkable=walkable;
        }
        public bool Touches(V p,float radius)
        {
            float x=p.x-c.x, z=p.z-c.z;
            if (Abs(x)>=dx+radius || Abs(z)>=dz+radius) return false;
            float a=Abs(x*cs-z*sn)-h.x,b=Abs(z*cs+x*sn)-h.z;
            return a<radius && b<radius && (a<=0 || b<=0 || a*a+b*b<radius*radius-1e-8f);
        }
        public V SideNormal(V p)
        {
            float x=p.x-c.x,z=p.z-c.z;
            float a=x*cs-z*sn,b=x*sn+z*cs;
            a-=Math.Clamp(a,-h.x,h.x);
            b-=Math.Clamp(b,-h.z,h.z);
            return new V(a*cs+b*sn,0,b*cs-a*sn).Unit;
        }
        internal static bool Axis(float o,float dir,float half,ref float near,ref float far)
        {
            if (Abs(dir)<1e-7f) return Abs(o)<=half;
            float a=(-half-o)/dir,b=(half-o)/dir;
            near=Max(near,Min(a,b)); far=Min(far,Max(a,b));
            return near<=far;
        }
        public float Ray(V from,V dir,float limit,float radius=0)
        {
            V p=from-c;
            if (Abs(p.x)>dx+limit+radius || Abs(p.z)>dz+limit+radius ||
                Abs(p.y)>h.y+limit+radius) return float.PositiveInfinity;
            float lo=0, hi=limit;
            if (!Axis(p.x*cs-p.z*sn,dir.x*cs-dir.z*sn,h.x+radius,ref lo,ref hi) ||
                !Axis(p.z*cs+p.x*sn,dir.z*cs+dir.x*sn,h.z+radius,ref lo,ref hi) ||
                !Axis(p.y,dir.y,h.y+radius,ref lo,ref hi)) return float.PositiveInfinity;
            return lo;
        }
    }

    public sealed partial class Space
    {
        const float Grid=3;
        public readonly List<Solid> solids=new List<Solid>();
        readonly Dictionary<int,List<int>> cells=new Dictionary<int,List<int>>();
        readonly Layout layout;
        readonly bool underground;
        readonly float top, turn, left, right, landing, foot;
        readonly List<Ramp> ramps=new List<Ramp>();
        readonly List<Ramp> stairs=new List<Ramp>();
        readonly List<Solid> trim=new List<Solid>();
        public IReadOnlyList<Ramp> Ramps => ramps;
        static int Key(int x,int z) => (x<<16) ^ (z&65535);
        static int Tile(float x) => (int)Floor(x/Grid);
        public Space(Rules rules,bool factory=false)
        {
            layout=rules.layout;
            underground=!factory;
            Stair stair=layout.stairs;
            top=stair.top[0]; turn=stair.top[1]+stair.width*.5f;
            left=top+stair.run[0]; right=left+stair.width;
            landing=-stair.steps[0]*stair.rise; foot=turn+stair.run[1];
            foreach (var b in rules.barriers)
            {
                if (factory && !b.name.StartsWith("Lift",StringComparison.Ordinal)) continue;
                Add(b.name,V.FromBlender(b.center),V.FromBlender(b.size),-b.degrees);
            }
            if (!factory)
            {
                Add("Cook",layout.At("Chef",0,0,.98f),new V(.85f,1.96f,.63f));
                Add("Below",new V(0,layout.lower-.05f,5),new V(20,.1f,26));
                Add("CabinFloor",layout.Cabin-V.Up*.05f,new V(4.1f,.1f,layout.lift[2]));
                float x=(left+right)*.5f;
                var corner=new V(x,landing,turn);
                stairs.Add(new Ramp(new V(top,0,stair.top[1]),new V(left,landing,stair.top[1]),stair.width));
                stairs.Add(new Ramp(new V(x,landing,turn-stair.width),corner,stair.width));
                stairs.Add(new Ramp(corner,new V(x,layout.lower,foot),stair.width));
                Trim(layout.At("Closet",0,-.624f,1.56f),new V(2.23f,3.16f,.448f));
            }
            // Detail in the imported Lift model projects past the gameplay hull.
            // Camera-only sweeps keep the lights, handrail and dial out of the near plane.
            float half=layout.lift[1],depth=layout.lift[2];
            Trim(layout.At("Lift",0,.144f,2.763f),new V(3.88f,1.01f,.264f));
            Trim(layout.At("Lift",0,.476f,2.721f),new V(1.829f,.961f,.41f));
            Trim(layout.At("Lift",0,-.486f,3.105f),new V(1.88f,1.06f,.217f));
            Trim(layout.Cabin+V.Up*(layout.lift[3]-.155f),new V(1.16f,.33f,1.16f));
            Trim(layout.At("Lift",0,depth-.214f,1.014f),new V(half*2,.115f,.135f));
            foreach(int s in new[]{-1,1})
            {
                var lamp=new V(.41f,.42f,.421f);
                Trim(layout.At("Lift",s*half*.532f,depth-.331f,2.199f),lamp);
                Trim(layout.At("Lift",s*(half-.214f),depth*.5f,1.014f),new V(.135f,.115f,depth));
                foreach(int i in new[]{-1,1})
                    Trim(layout.At("Lift",s*(half-.331f),depth*(.5f+.266f*i),2.199f),lamp);
            }
        }
        void Trim(V center,V size)=>trim.Add(new Solid("Camera",center,size));

        public void Add(string id,V c,V size,float yaw=0,bool walkable=false)
        {
            var b=new Solid(id,c,size,yaw,walkable);
            int i=solids.Count; solids.Add(b);
            for (int x=Tile(c.x-b.dx-1);x<=Tile(c.x+b.dx+1);x++)
                for(int z=Tile(c.z-b.dz-1);z<=Tile(c.z+b.dz+1);z++)
                {
                    int key=Key(x,z);
                    if (!cells.TryGetValue(key,out var list)) cells[key]=list=new List<int>();
                    list.Add(i);
                }
        }
        public readonly struct Ramp
        {
            public readonly V start, end, dir;
            public readonly float length,width;
            public Ramp(V a,V b,float w)
            {
                start=a;end=b;width=w;dir=(b-a).Flat.Unit;length=V.Planar(a,b);
            }
            public bool Sample(V p,out float h)
            {
                V q=p-start;
                float u=V.Dot(q,dir);
                h=start.y+u/length*(end.y-start.y);
                return Abs(dir.z*q.x-dir.x*q.z)<width*.5f && u>=0 && u<=length;
            }
            public float Occlude(V origin,V ray,float limit,float radius)
            {
                // Sweep against the inclined tread and its underside in local coordinates.
                V q=origin-start;
                float u=V.Dot(q,dir),du=V.Dot(ray,dir),s=(end.y-start.y)/length;
                float lo=0,hi=limit;
                if(!Solid.Axis(u-length*.5f,du,length*.5f+radius,ref lo,ref hi) ||
                   !Solid.Axis(q.x*dir.z-q.z*dir.x,ray.x*dir.z-ray.z*dir.x,width*.5f+radius,ref lo,ref hi) ||
                   !Solid.Axis(q.y-u*s,ray.y-du*s,.18f+radius*Sqrt(1+s*s),ref lo,ref hi))
                    return limit;
                return lo;
            }
        }
        public void AddRamp(V a,V b,float w) => ramps.Add(new Ramp(a,b,w));
        public float Terrain(V p)
        {
            if (!underground)
            {
                foreach (var r in ramps)
                    if(r.Sample(p,out float h)) return h;
                return 0;
            }
            if (p.z>=-layout.half[1] && p.z<=turn && p.x>=top && p.x<=right)
                return landing*Min(1,(p.x-top)/layout.stairs.run[0]);
            if (p.x>=left && p.x<=right && p.z>turn && p.z<=foot && p.y<-.35f)
                return landing+(layout.lower-landing)*(p.z-turn)/layout.stairs.run[1];
            return p.y>=-.18f ? 0 : layout.lower;
        }
        List<int> Nearby(V p)
        {
            cells.TryGetValue(Key(Tile(p.x),Tile(p.z)),out var list); return list;
        }
        public bool Blocked(V p,float height,float radius,string ignore=null)
        {
            var near=Nearby(p);
            if (near==null) return false;
            foreach (int i in near)
            {
                var b=solids[i];
                if (b.bottom>=p.y+height-.0001f || b.top<=p.y+.0001f || b.id==ignore) continue;
                if (b.id=="Slab" && p.y>=-.29f) continue;
                if (b.walkable && b.top<=p.y+.12f) continue;
                if (b.Touches(p,radius)) return true;
            }
            return false;
        }
        public float FloorAt(V p,float radius)
        {
            float y=Terrain(p);
            var near=Nearby(p);
            if (near!=null) foreach (int i in near)
            {
                var b=solids[i];
                if (b.top>y && b.top<=p.y+(b.walkable?.12f:.0001f) && b.id!="Slab" && b.Touches(p,radius))
                    y=b.top;
            }
            return y;
        }
        public float Ceiling(V p,float height,float radius)
        {
            float y=100;
            var near=Nearby(p);
            if (near!=null) foreach (int i in near)
            {
                var b=solids[i];
                if (b.bottom>=p.y+height-.0001f && b.bottom-height<y && b.Touches(p,radius)) y=b.bottom-height;
            }
            return y;
        }
        public V Slide(V p,V delta,float height,float radius,bool onGround=true,string ignore=null)
        {
            int steps=Math.Clamp((int)CeilingSteps(delta.Flat.Length/Math.Clamp(radius*.46f,.04f,.19f)),1,128);
            V fraction=delta/steps;
            for (int i=0;i<steps;i++)
            {
                p=Axis(p,new V(fraction.x,0,0),height,radius,onGround,ignore);
                p=Axis(p,new V(0,0,fraction.z),height,radius,onGround,ignore);
            }
            return p;
        }
        // A circular body should slide off the last centimetres of a door post. Axis-by-axis
        // resolution alone can leave it stuck until the player turns or presses a second key.
        // Only project a voluntary step. A fall, a boss charge and a push retain their direction.
        public V Walk(V p,V delta,float height,float radius,bool onGround)
        {
            V best=Slide(p,delta,height,radius,onGround);
            float advance=V.Dot(best-p,delta);
            if(!onGround || advance>=.71f*delta.Sqr)return best;
            var near=Nearby(p);
            if(near==null)return best;
            foreach(int i in near)
            {
                var b=solids[i];
                if(b.bottom>=p.y+height-.0001f || b.top<=p.y+.0001f || !b.Touches(p+delta,radius))continue;
                var normal=b.SideNormal(p);
                float inward=V.Dot(normal,delta);
                if(inward>=0)continue;
                var along=delta-normal*inward;
                if(along.Sqr<.035f*delta.Sqr)continue;
                var candidate=Slide(p,along,height,radius);
                float progress=V.Dot(candidate-p,delta);
                if(progress>advance){best=candidate;advance=progress;}
            }
            return best;
        }
        static float CeilingSteps(float value)=>MathF.Ceiling(value);
        V Axis(V p,V delta,float height,float radius,bool ground,string ignore)
        {
            if (delta.x==0 && delta.z==0) return p;
            V test=p+delta;
            float floor=Terrain(test);
            if (ground && Abs(floor-p.y)<.105f) test.y=floor;
            if (floor>test.y+.001f || Blocked(test,height,radius,ignore)) return p;
            return test;
        }
        public float Ray(V p,V d,float limit,string ignore=null,string ignore2=null,float radius=0)
        {
            float best=limit;
            // Each visited 3 m cell has a 1 m border. Steps below 1 m also cover diagonal and edge grazes.
            int key=int.MinValue;
            for (float t=0;t<=best+.801f;t+=.8f)
            {
                V point=p+d*Min(t,best);
                int next=Key(Tile(point.x),Tile(point.z));
                if (next==key) continue;
                key=next;
                if (!cells.TryGetValue(key,out var list)) continue;
                foreach (int i in list)
                {
                    var b=solids[i];
                    if (b.id==ignore || b.id==ignore2) continue;
                    float h=b.Ray(p,d,best,radius);
                    if (h<best) best=h;
                }
            }
            return best;
        }
        public float CameraDistance(V from,V dir,float limit,float radius)
        {
            float d=Ray(from,dir,limit,null,null,radius);
            foreach(var ornament in trim)d=Min(d,ornament.Ray(from,dir,d,radius));
            foreach(var r in stairs)d=r.Occlude(from,dir,d,radius);
            foreach(var r in ramps)d=r.Occlude(from,dir,d,radius);
            return d;
        }
        public bool Visible(V from,V to,string ignore=null,string ignore2=null)
        {
            V d=to-from;
            return Ray(from,d.Unit,d.Length,ignore,ignore2)>=d.Length-.012f;
        }
    }
}
