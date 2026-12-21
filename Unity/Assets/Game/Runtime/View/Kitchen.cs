using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;
using static Abyss.HoldPose;

namespace Abyss
{
    // All service timings reference Shop.service on the simulation clock. The
    // presentation follows the actual stack, the selected ladle and the empty serving pad.
    public sealed partial class WorldView
    {
        sealed class CookRig
        {
            public readonly Transform cook,hip,head,jaw,chest,toque,bow,kerchief;
            public readonly Transform[] locks=new Transform[2],eyes=new Transform[2],brows=new Transform[2];
            public readonly Quaternion[] lockBase=new Quaternion[2];
            public readonly Quaternion toqueBase,bowBase;
            public readonly Transform ladle,handle,edge,portion,cap;
            public readonly Quaternion ladleAxes;
            public readonly Vector3 localLip,ladleRest,gripRest,localHandle;
            public readonly Quaternion ladlePose;
            public readonly CookHand left,right;
            public readonly CookFeet feet;
            public readonly LineRenderer stream;
            public float along,starting,glance,turn,hat,whiskers;
            public int serving;
            public CookRig(GameObject chef,GameObject pot,Material soup)
            {
                cook=chef.Part("Cook");hip=chef.Part("Hip");chest=chef.Part("Chest");
                head=chef.Part("Head");jaw=chef.Part("Jaw");kerchief=chef.Part("Kerchief");
                toque=chef.Part("Toque");toqueBase=toque.localRotation;
                bow=chef.Part("Bow");bowBase=bow.localRotation;
                for(int i=0;i<2;i++)
                {
                    string suffix=i==0?".L":".R";
                    locks[i]=chef.Part("Whisker"+suffix);lockBase[i]=locks[i].localRotation;
                    eyes[i]=chef.Part("Look"+suffix);brows[i]=chef.Part("Brow"+suffix);
                }
                feet=new CookFeet(chef);
                left=new CookHand(chef,1);right=new CookHand(chef,-1);
                ladle=pot.Part("Pot.Ladle");handle=pot.Part("Pot.Ladle.Grip");
                cap=pot.Part("Pot.Ladle.End");edge=pot.Part("Pot.Ladle.Lip");portion=pot.Part("Pot.Ladle.Broth");
                var axis=cap.position-handle.position;
                ladleRest=ladle.position;ladlePose=ladle.rotation;
                var lip=edge.position-ladle.position;
                localLip=Quaternion.Inverse(ladle.rotation)*lip;
                gripRest=handle.position;
                localHandle=Quaternion.Inverse(ladle.rotation)*(gripRest-ladleRest);
                ladleAxes=Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(lip,axis),axis))*ladle.rotation;
                stream=new GameObject("Половник • струя").AddComponent<LineRenderer>();
                stream.transform.SetParent(pot.transform,false);
                stream.enabled=false;stream.useWorldSpace=true;stream.positionCount=7;
                stream.numCapVertices=2;stream.receiveShadows=false;stream.sharedMaterial=soup;
                stream.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        CookRig seller;

        V Preparation(float t,int i,int count,int slot)
        {
            var k=rules.kitchen;
            V bowl=layout.At("Soup",layout.soup_x[i],layout.bowl_rows_y[2],1.022f+count*layout.radii[i]*.724f);
            V to=layout.Delivered(slot);
            float x=layout.soup_x[i]+.30f;
            if(t<k.pick_s)return bowl;
            V lift=layout.At("Chef",x,-.747f,1.562f);
            V ready=layout.At("Chef",k.bowlPosition_m,-.781f,1.116f-.018f*i);
            V toss=layout.At("Chef",x-.142f,-.707f,1.53f);
            V release=layout.At("Chef",x,Max(-.933f,layout.bowl_rows_y[slot/3]-1.19f),1.473f);
            if(t<k.carry_s)return Blend(bowl,lift,t,k.pick_s,k.carry_s);
            if(t<k.scoop_s)
            {
                var point=Blend(lift,ready,t,k.carry_s,k.scoop_s);
                point.y+=.181f*Sin(PI*HoldPose.Ease(t,k.carry_s,k.scoop_s));
                return point;
            }
            if(t<k.leave_s)return ready;
            float peak=k.throw_s-.184f;
            if(t<peak)
            {
                var point=Blend(ready,toss,t,k.leave_s,peak);
                point.y+=.196f*Sin(PI*HoldPose.Ease(t,k.leave_s,peak));
                return point;
            }
            var velocity=(to-release)/k.flight_s+V.Up*(4.905f*k.flight_s);
            if(t<k.throw_s)
            {
                float a=(t-peak)/(k.throw_s-peak);
                return Blend(toss,release,t,peak,k.throw_s)+velocity*((k.throw_s-peak)*a*a*(a-1));
            }
            float d=Min(t-k.throw_s,k.flight_s);
            return release+velocity*d-V.Up*(4.905f*d*d);
        }

        // A short acceleration and braking ramp leaves enough time to take actual steps.
        static float Travel(float t,float a,float b)
        {
            float u=Clamp01((t-a)/(b-a));
            const float edge=.19f;
            return (u<edge?.5f*u*u/edge:u>1-edge?(1-edge)-(1-u)*(1-u)*.5f/edge:u-.5f*edge)/(1-edge);
        }
        void CookFrame(float dt)
        {
            var c=seller;
            var k=rules.kitchen;
            var shop=Counter;
            var order=shop.preparing;
            float t=shop.service;
            bool serving=order!=null;
            var origin=layout.At("Chef").U();
            var along=Angle("Chef")*Vector3.right;
            var front=Angle("Chef")*Vector3.back;
            float dist=100,playerAt=0;
            foreach(var p in world.players)
            {
                if(!p.connected)continue;
                var delta=p.p.U()-origin;
                float aisle=Vector3.Dot(front,delta);
                if(aisle<0 || aisle>4.9f)continue;
                float d=delta.sqrMagnitude;
                if(d>=dist)continue;
                dist=d;playerAt=Vector3.Dot(along,delta);
            }
            float x=0,work=0,lean=0;
            if(serving)
            {
                if(c.serving!=order.id){c.starting=c.along;c.serving=order.id;}
                x=layout.soup_x[order.variant]+.3f;
                float start=x-.09f;
                float finish=x-.226f;
                float move=k.carry_s-.057f;
                if(t<move)c.along=Lerp(c.starting,start,Travel(t,0,.722f));
                else if(t<k.leave_s)c.along=Lerp(start,k.kettlePosition_m,Travel(t,move,k.reach_s));
                else c.along=Lerp(k.kettlePosition_m,finish,Travel(t,k.leave_s,k.throw_s-.058f));
                work=Arch(t,.1f,.684f,3.1f,3.59f);
                lean=Arch(t,.33f,.718f,.814f,1.043f)+.67f*Arch(t,1.341f,1.608f,1.802f,2.025f)
                     +.85f*Arch(t,2.771f,3,3.1f,3.34f);
            }
            else
            {
                c.serving=0;
                float inspect=Arch(Repeat(elapsed,23.2f),5.4f,9.3f,13.2f,17.1f);
                float wanted=dist<31?Clamp(playerAt,-.72f,k.patrol_m):inspect*k.patrol_m;
                c.along=MoveTowards(c.along,wanted,dt*k.patrolSpeed_m_s*Clamp01(Abs(c.along-wanted)*2.71f));
            }

            c.feet.Prepare(c.along,k.step_m,dt);
            float speed=c.feet.Speed,walk=Clamp01(Abs(speed)*1.78f);
            float nod=Abs(Sin(c.feet.Stride))*walk;
            float depth=.139f+.061f*work+.053f*lean;
            var floor=origin+front*depth;
            c.cook.position=floor+along*c.along+Vector3.up*(.024f*nod-.023f*walk-.047f*lean);
            float look=dist<31?Clamp((playerAt-c.along)*17,-39,39):19*Sin(elapsed*.84f);
            if(serving)look=Lerp(look,-17f*Arch(t,.752f,1.243f,1.721f,1.98f)+13*Arch(t,2.162f,2.462f,2.78f,3.27f),work);
            c.glance=Lerp(c.glance,look,1-Exp(-11*dt));
            c.turn=Lerp(c.turn,c.glance,1-Exp(-6*dt));
            float swivel=c.turn+speed*3.1f;
            c.hip.rotation=Quaternion.AngleAxis(-.26f*swivel,Vector3.up)*c.hip.rotation;
            c.chest.rotation=Quaternion.AngleAxis(-.28f*swivel,Vector3.up)*c.chest.rotation;
            c.head.rotation=Quaternion.AngleAxis(-.46f*c.turn,Vector3.up)*c.head.rotation;
            c.feet.Stand(floor,along,front,c.along,dt);
            c.hat=Lerp(c.hat,swivel,1-Exp(-5.4f*dt));
            c.whiskers=Lerp(c.whiskers,c.glance,1-Exp(-7.3f*dt));
            c.toque.localRotation=c.toqueBase*Quaternion.Euler(1.7f*Sin(elapsed*3.2f)-3.4f*nod,0,(swivel-c.hat)*.49f);
            c.bow.localRotation=c.bowBase*Quaternion.Euler(4*Sin(elapsed*2.7f),0,Clamp(-speed*6,-15,15));
            for(int i=0;i<2;i++)
            {
                float s=i==0?1:-1;
                c.eyes[i].position+=along*Clamp(c.glance*.00029f,-.011f,.011f)-Vector3.up*(work*.006f);
                c.brows[i].position+=Vector3.up*(.005f*Sin(elapsed*3+s)+.011f*nod);
                c.locks[i].localRotation=c.lockBase[i]*Quaternion.Euler(0,0,(c.glance-c.whiskers)*.43f+
                    s*(3.25f*Sin(elapsed*3.65f+s*.4f)+2*nod));
            }
            c.stream.enabled=false;
            if(!serving)
            {
                c.ladle.SetPositionAndRotation(c.ladleRest,c.ladlePose);
                c.portion.localScale=Vector3.one;
                return;
            }
            ServeFrame(c,t,along,front,layout.radii[order.variant],cooking.T.position);
        }
    }
}
