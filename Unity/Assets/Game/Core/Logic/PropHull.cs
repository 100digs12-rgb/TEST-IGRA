using System;
using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    // Rounded contacts from StaffContacts and item measurements in metres. The pivot is measured
    // from the asset's origin to the centre of mass, on its own vertical axis.
    sealed class PropHull
    {
        public readonly struct Part
        {
            public readonly V c;
            public readonly float radius;
            public Part(V local,float r){c=local;radius=r;}
            public V Offset(Drop drop,V right)=>right*c.x+drop.axis*c.y+drop.ahead*c.z;
        }
        public readonly Part[] parts;
        public readonly float extent,pivot,inverseMass,bounce,drag;
        readonly float transversal,axial;
        public static float Center(Item it)=>it.kind switch {
            Kind.Staff=>it.weapon.FireStaff?.207f:.274f,Kind.Toy=>.289f,Kind.Potion=>.151f,
            Kind.Relic=>.177f,Kind.Soup=>.058f+.014f*it.variant,_=>0
        };
        public PropHull(Item item,Rules rules)
        {
            pivot=Center(item);
            var shape=new List<Part>();
            void Ball(float x,float y,float z,float r)=>shape.Add(new Part(new V(x,y-pivot,z),r));
            void Ring(int n,float width,float y,float r)
            {
                for(int i=0;i<n;i++)
                {
                    float a=2*PI*i/n;
                    Ball(width*Cos(a),y,width*Sin(a),r);
                }
            }
            float mass=1,width=.14f,height=.34f;
            bounce=.23f;drag=2.35f;
            switch(item.kind)
            {
                case Kind.Staff:
                {
                    var w=item.weapon;
                    bool fire=w.FireStaff;
                    var balls=rules.Contacts(w);
                    float high=float.NegativeInfinity,low=float.PositiveInfinity,side=0,front=0;
                    for(int i=0;i<balls.Length;i+=4)
                    {
                        float y=balls[i+1],r=balls[i+3];
                        Ball(balls[i],y,balls[i+2],r);
                        high=Max(high,y+r);low=Min(low,y-r);
                        side=Max(side,Abs(balls[i])+r);front=Max(front,Abs(balls[i+2])+r);
                    }
                    // About two thirds of the mass is in the crown. Wide wings and
                    // clasps put that mass much farther from the axis than a plain haft.
                    width=Max(.085f,Sqrt((side*side+front*front)/3f));
                    mass=fire?1.77f:1.245f;height=high-low;
                    drag=2.82f;bounce=.205f;
                    break;
                }
                case Kind.Potion:
                    mass=.465f;bounce=.32f;drag=1.87f;
                    Ball(0,.134f,0,.127f);Ball(0,.255f,0,.045f);Ball(0,.347f,0,.057f);
                    Ring(5,.052f,.042f,.042f);break;
                case Kind.Soul:
                    mass=.58f;height=.286f;bounce=.41f;drag=1.62f;
                    Ball(0,0,0,.143f);break;
                case Kind.Soup:
                    width=rules.layout.radii[item.variant];height=.923f*width;
                    mass=.55f+item.variant*.14f;drag=3.63f;
                    Ball(0,height*.44f,0,height*.44f);
                    Ring(7,width*.653f,height*.62f,width*.343f);
                    Ring(4,width*.416f,width*.172f,width*.172f);break;
                case Kind.Toy:
                    mass=.85f;width=.193f;height=.596f;bounce=.152f;drag=4.16f;
                    Ball(0,.208f,0,.155f);Ball(0,.449f,-.024f,.168f);
                    for(int i=-1;i<=1;i+=2)
                    {
                        Ball(i*.104f,.084f,-.037f,.084f);
                        Ball(i*.144f,.318f,0,.066f);
                    }
                    if(item.variant==1)Ball(.145f,.679f,.008f,.075f);
                    if(item.variant==2)Ball(0,.341f,-.229f,.08f);
                    break;
                default:
                    mass=1.92f;bounce=.133f;drag=4.4f;
                    Ring(4,.113f,.058f,.058f);Ball(0,.178f,0,.138f);Ball(0,.346f,0,.083f);break;
            }
            parts=shape.ToArray();
            foreach(var part in parts)extent=Max(extent,part.c.Length+part.radius);
            inverseMass=1/mass;
            // Cylinder inertia, with an axial floor for the heavy ornament at a staff's tip.
            transversal=12*inverseMass/(height*height+3*width*width);
            axial=2*inverseMass/(width*width);
        }
        public V Inertia(Drop d,V torque)=>torque*transversal+d.axis*(V.Dot(torque,d.axis)*(axial-transversal));
    }
}
