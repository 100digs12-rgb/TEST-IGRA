using System;
using static System.MathF;

namespace Abyss.Core
{
    // Actor hit volumes are independent of frame rate, LOD, and interpolation of a remote skeleton.
    public struct Sight
    {
        public V from,dir;
        public float range;
        public Zone zone;
        public Enemy enemy;
        public PlayerState player;
        public V End=>from+dir*range;
        void Hit(float depth,Zone part,Enemy unit,PlayerState ally=null)
        {
            if(depth<0 || depth>=range)return;
            range=depth;zone=part;enemy=unit;player=ally;
        }
        void Ellipse(V center,float x,float y,float z,Enemy unit,Zone part=Zone.Body,PlayerState ally=null)
        {
            V q=from-center;
            float a=dir.x/x,b=dir.y/y,c=dir.z/z;
            float i=q.x/x,j=q.y/y,k=q.z/z;
            float d=a*a+b*b+c*c,h=a*i+b*j+c*k,r=i*i+j*j+k*k-1;
            if(r<=0){Hit(0,part,unit,ally);return;}
            if(h>=0)return;
            float delta=h*h-d*r;
            if(delta>=0)Hit((-h-Sqrt(delta))/d,part,unit,ally);
        }
        void Arm(V a,V b,float radius,Enemy unit)
        {
            // Swept sphere along a straight telescoping arm. End caps are spheres as well.
            V axis=b-a, q=from-a;
            float len2=axis.Sqr;
            if(len2<.0001f)return;
            float f=V.Dot(axis,dir),g=V.Dot(axis,q);
            float k=len2-f*f,h=len2*V.Dot(q,dir)-g*f,m=len2*(q.Sqr-radius*radius)-g*g;
            float d=h*h-k*m;
            if(k>.00001f && d>=0)
            {
                float t=(-h-Sqrt(d))/k;
                float s=g+t*f;
                if(s>0 && s<len2)Hit(t,Zone.Hand,unit);
            }
            Ellipse(b,.24f,.235f,.25f,unit,Zone.Hand);
        }
        public void Test(PlayerState ally,float height)
        {
            if(ally.Seated)height-=.39f;
            float r=height*.41f;
            Ellipse(ally.p+V.Up*r,.367f,r,.366f,null,Zone.Body,ally);
            Ellipse(ally.p+V.Up*(height-.26f),.343f,.303f,.34f,null,Zone.Body,ally);
        }
        public void Test(Enemy e)
        {
            if(!e.Alive || (e.p-from).Sqr>(range+9)*(range+9))return;
            V p=e.p+V.Up*e.Hop, r=e.facing.Turn(90);
            switch(e.breed)
            {
                case Breed.Target:
                    Ellipse(p+1.66f*V.Up,.29f,.30f,.29f,e);
                    Ellipse(e.Center,.401f,.48f,.33f,e);
                    Ellipse(p+1.28f*V.Up,.624f,.179f,.19f,e);
                    Ellipse(p+.415f*V.Up,.179f,.53f,.17f,e);break;
                case Breed.Mouse:
                    Ellipse(p+V.Up*.188f,.197f,.172f,.208f,e);
                    Ellipse(p+.173f*V.Up+.189f*e.facing,.131f,.118f,.137f,e);
                    Ellipse(p+.36f*V.Up,.104f,.091f,.091f,e);break;
                case Breed.Drummer:
                    Ellipse(p+1.03f*V.Up,.207f,.259f,.218f,e);
                    Ellipse(p+.563f*V.Up,.32f,.298f,.32f,e);
                    Ellipse(p+.161f*V.Up,.219f,.202f,.18f,e);
                    Ellipse(e.Spring,.104f,.125f,.096f,e,Zone.Coil);break;
                case Breed.Clown:
                    Hit(new Solid(null,p+.45f*V.Up,new V(.94f,.9f,.856f),e.facing.Heading).Ray(from,dir,range),Zone.Body,e);
                    if(e.Box)break;
                    Ellipse(e.Spring,.228f,.29f,.228f,e,Zone.Coil);
                    Ellipse(p+1.733f*V.Up,.407f,.208f,.325f,e);
                    Ellipse(p+2.136f*V.Up,.31f,.304f,.289f,e);
                    if(e.captive!=0 || e.mind==Mind.Extend) Arm(e.Shoulder,e.hand,.151f,e);break;
                case Breed.Beast:
                    Ellipse(p+2.313f*V.Up,.98f,1.148f,.961f,e);
                    for(int i=-1;i<=1;i+=2)
                    {
                        Ellipse(p+.67f*V.Up+r*(i*.82f),.483f,.729f,.585f,e);
                        Ellipse(p+1.47f*V.Up+r*(i*.581f),.37f,.55f,.423f,e);
                        Ellipse(p+2.89f*V.Up+r*(i*1.131f),.452f,.598f,.451f,e);
                        Ellipse(p+2.02f*V.Up+r*(i*1.49f),.453f,.834f,.505f,e);
                    }
                    Ellipse(e.Head,.701f,.661f,.712f,e,Zone.Head);
                    if(e.Exposed)Ellipse(e.Chest,.409f,.402f,.406f,e,Zone.Heart);
                    break;
            }
        }
    }

    public sealed partial class Simulation
    {
        public Sight Trace(PlayerState p,float distance,bool ultimate)
        {
            V eye=p.Eye(rules),dir=p.Look;
            var ray=new Sight {from=eye,dir=dir,range=map.Ray(eye,dir,distance,"Target0","Target1")};
            // Factory floors and the floor of a lift cabin are walkable terrain as well as solid ground.
            if(dir.y<-.00001f)
            {
                float plane=Away || eye.y>0 ? 0:Layout.lower;
                float d=(plane-eye.y)/dir.y;
                if(d>0 && d<ray.range && Abs(map.Terrain((eye+d*dir).WithY(plane))-plane)<.01f)ray.range=d;
            }
            if(!ultimate)
                foreach(var q in Players)
                    if(q!=p && q.connected && q.Alive)ray.Test(q,Height(q));
            foreach(var e in state.enemies)ray.Test(e);
            return ray;
        }
    }
}
