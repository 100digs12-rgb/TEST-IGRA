using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public static float ItemPivot(Item item)=>PropHull.Center(item);
        PropHull Hull(Drop d)=>d.hull??=new PropHull(d.item,rules);

        // Axes are a material frame. Spin is angular velocity in world radians per second.
        // Old saves only contain yaw. They are valid with a zero frame and no spin.
        void StartMotion(Drop d,bool impulse)
        {
            V look=V.Look(d.yaw);
            var side=V.Right.Turn(d.yaw);
            d.axis=d.item.Staff?side:V.Up;
            d.ahead=d.item.Staff?-V.Up:look;
            d.quiet=d.soundDelay=0;
            d.grabber=0;d.spin=default;d.supported=false;
            if(!impulse || d.resting)return;
            int id=d.item.id;
            float hand=(id&1)==0?1:-1;
            float speed=Min(9,d.velocity.Length);
            d.spin=(side*(1.97f+.63f*speed+id%4*.397f)+look*(hand*(1.16f+.33f*speed))+
                V.Up*(hand*(1.387f+.29f*speed)))*(d.item.Staff?.72f:1);
            if(d.item.Staff)d.axis=(side+look*.045f).Unit;
        }
        static void TurnProp(Drop d,float dt)
        {
            float rate=d.spin.Length;
            if(rate<.0001f)return;
            V u=d.spin/rate;
            float angle=rate*dt,s=Sin(angle),c=Cos(angle);
            V Turn(V v)=>v*c+V.Cross(u,v)*s+u*(V.Dot(u,v)*(1-c));
            d.axis=Turn(d.axis).Unit;
            d.ahead=V.Cross(V.Cross(d.axis,Turn(d.ahead)),d.axis).Unit;
        }
        static float InvMassAt(Drop d,V lever,V direction)
        {
            if(d==null)return 0;
            V torque=V.Cross(lever,direction);
            return d.hull.inverseMass+V.Dot(torque,d.hull.Inertia(d,torque));
        }
        static V SpeedAt(Drop d,V arm)=>d==null?default:d.velocity+V.Cross(d.spin,arm);
        static void Impulse(Drop d,V lever,V force)
        {
            if(d==null)return;
            d.velocity+=force*d.hull.inverseMass;
            d.spin=(d.spin+d.hull.Inertia(d,V.Cross(lever,force))).Limited(24);
        }
        void Resolve(Drop a,Drop b,V ca,V cb,V normal,float depth)
        {
            var h=a.hull;
            float inverse=h.inverseMass+(b?.hull.inverseMass??0);
            V separation=normal*(Max(0,depth+.00002f)/inverse);
            a.p+=separation*h.inverseMass;
            if(b!=null)b.p-=separation*b.hull.inverseMass;
            if(normal.y>.37f)a.supported=true;
            if(b!=null && normal.y<-.37f)b.supported=true;
            var dv=SpeedAt(a,ca)-SpeedAt(b,cb);
            float incoming=-V.Dot(dv,normal);
            if(incoming<.0001f)return;
            float restitution=incoming<.72f?0:Min(h.bounce,b?.hull.bounce??1);
            float j=(1+restitution)*incoming/(InvMassAt(a,ca,normal)+InvMassAt(b,cb,normal));
            Impulse(a,ca,normal*j);Impulse(b,cb,-normal*j);
            // Dynamic and static friction act at the contact point, exchanging travel for spin.
            dv=SpeedAt(a,ca)-SpeedAt(b,cb);
            V tangent=dv-normal*V.Dot(dv,normal);
            float speed=tangent.Length;
            if(speed>.00001f)
            {
                tangent/=speed;
                float slip=Min(.54f*j,speed/(InvMassAt(a,ca,tangent)+InvMassAt(b,cb,tangent)));
                Impulse(a,ca,-tangent*slip);Impulse(b,cb,tangent*slip);
            }
            if(incoming<1.53f || a.soundDelay>0 || b!=null && b.soundDelay>0)return;
            a.soundDelay=.224f;if(b!=null)b.soundDelay=.224f;
            Cue("fallItem",a.p+ca,null,(int)a.item.kind);
            Noise(a.p,rules.test.hearing[5],-Math.Max(1,a.source));
        }
        void RoomContacts(Drop d)
        {
            V right=V.Cross(d.axis,d.ahead);
            // Correcting one end of a long object can lift the other end a fraction of a
            // millimetre. Keep both support impulses active but never push over an air gap.
            float margin=d.item.Staff && d.velocity.Sqr<.49f?.0017f:0;
            foreach(var part in d.hull.parts)
            {
                V offset=part.Offset(d,right);
                float depth=map.Contact(d.p+offset,part.radius+margin,out var normal);
                if(depth>0)Resolve(d,null,offset-normal*part.radius,default,normal,depth-margin);
            }
        }
        void PairContact(Drop a,Drop b)
        {
            float range=a.hull.extent+b.hull.extent;
            if((a.p-b.p).Sqr>range*range)return;
            V rightA=V.Cross(a.axis,a.ahead),rightB=V.Cross(b.axis,b.ahead);
            float best=0;
            V n=default,ca=default,cb=default;
            foreach(var s in a.hull.parts)
            {
                V offset=s.Offset(a,rightA);
                V center=a.p+offset-b.p;
                if(center.Sqr>Pow(s.radius+b.hull.extent,2))continue;
                foreach(var t in b.hull.parts)
                {
                    V other=t.Offset(b,rightB);
                    V delta=center-other;
                    float r=s.radius+t.radius;
                    if(delta.Sqr>=r*r)continue;
                    float distance=delta.Length;
                    if(r-distance<=best)continue;
                    best=r-distance;
                    n=distance>.00001f?delta/distance:V.Right;
                    ca=offset-n*s.radius;cb=other+n*t.radius;
                }
            }
            if(best<=0)return;
            b.resting=false;
            Resolve(a,b,ca,cb,n,best);
        }

        void StopProp(Drop d)
        {
            d.resting=true;d.spin=d.velocity=default;
            if(!Away)Mark();
        }
        void PhysicsStep(float dt)
        {
            int steps=1,active=0;
            var drops=Drops;
            foreach(var d in drops)
            {
                d.wait=Dec(d.wait,dt);d.soundDelay=Dec(d.soundDelay,dt);
                if(d.axis.Sqr<.9f || d.ahead.Sqr<.9f)StartMotion(d,false);
                var h=Hull(d);
                if(d.resting)continue;
                active++;d.supported=false;
                bool held=PullDrop(d,dt);
                if(!held)d.velocity-=V.Up*(rules.test.dropGravity*dt);
                d.velocity=d.velocity.Limited(25);
                d.spin*=Exp(-.19f*dt);
                // Sweep the fastest point, including a long weapon's tip.
                steps=Math.Max(steps,Math.Clamp((int)Ceiling((d.velocity.Length+d.spin.Length*h.extent)*dt/.043f),1,7));
            }
            if(active==0)return;
            float sub=dt/steps;
            for(int step=0;step<steps;step++)
            {
                foreach(var d in drops)if(!d.resting)
                {
                    d.p+=d.velocity*sub;
                    TurnProp(d,sub);
                }
                for(int pass=0;pass<2;pass++)
                for(int i=0;i<drops.Count;i++)
                {
                    var d=drops[i];if(d.resting)continue;
                    RoomContacts(d);
                    for(int j=0;j<drops.Count;j++)
                        if(j>i || j<i && drops[j].resting)PairContact(d,drops[j]);
                }
            }
            foreach(var d in drops)
            {
                if(d.resting)continue;
                if(!d.p.Finite || !d.spin.Finite || !d.axis.Finite || d.p.y<Layout.lower-3 || Abs(d.p.x)>145 || Abs(d.p.z)>145)
                {
                    if(d.grabber!=0 && state.Player(d.grabber) is PlayerState player)DropBeam(player);
                    d.p=Away?Layout.Gate+V.Up:V.FromBlender(Layout.start)+V.Up;
                    d.velocity=default;StartMotion(d,false);RestoreDrop(d);continue;
                }
                if(d.grabber!=0 || !d.supported){d.quiet=0;continue;}
                float drag=d.hull.drag;
                d.spin*=Exp(-drag*dt);
                d.velocity*=Exp(-.68f*drag*dt);
                d.quiet=d.velocity.Sqr<.0121f && d.spin.Sqr<.49f ? d.quiet+dt:0;
                if(d.quiet>.24f)StopProp(d);
            }
        }

        void RemoveSupport(Drop bottom)
        {
            foreach(var d in Drops)
            {
                if(d==bottom || !d.resting || d.p.y<bottom.p.y-.09f)continue;
                float radius=Hull(d).extent+Hull(bottom).extent+.01f;
                if((d.p-bottom.p).Sqr<=radius*radius){d.resting=false;d.quiet=0;}
            }
        }
    }
}
