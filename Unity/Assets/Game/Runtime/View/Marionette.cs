using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class PlushMotion
        {
            public const int Limit=48;
            public readonly Vector3[] hand=new Vector3[Limit];
            public readonly float[] time=new float[Limit];
            public int head,count;
            public float clock;
            public Vector3 root,rootRate,fold,foldRate,tip,tipRate;
            public void Reset()
            {
                head=count=0;clock=0;
                root=rootRate=fold=foldRate=tip=tipRate=Vector3.zero;
            }
            public static void Spring(ref Vector3 pose,ref Vector3 rate,Vector3 goal,float period,float dt)
            {
                // Damped oscillator, integrated analytically so folds do not gain
                // energy during a long frame or change frequency at 30/120 Hz.
                float omega=2.69f/period;
                float decay=.632f*omega;
                float frequency=.77497f*omega;
                float phase=frequency*dt;
                float s=Sin(phase)/frequency,c=Cos(phase),k=Exp(-decay*dt);
                var offset=pose-goal;
                pose=goal+k*(offset*c+(rate+decay*offset)*s);
                rate=k*(rate*c-(offset*(omega*omega)+rate*decay)*s);
            }
            public void Bend(Vector3 target,float period,float dt)
            {
                Spring(ref root,ref rootRate,target,period,dt);
                Spring(ref fold,ref foldRate,root,period*.95f,dt);
                Spring(ref tip,ref tipRate,fold,period*1.14f,dt);
            }
        }
        readonly PlushMotion plushMotion=new();
        static readonly Vector3 NeedlePoint=new(.802f,-2.613f,.463f);
        void PlushFolds(Puppet a,Enemy e,float dt,float roar,float ready,float push,float gait,float breath,
            float stagger,float stamp,float cry,float recoil,float sweep)
        {
            var motion=plushMotion;
            var target=new Vector3(-19*ready-21*push+13*stagger+26*recoil+6*breath+8*stamp,
                12*gait+8*breath+24*sweep+13*stagger,7*gait-4*stamp+19*cry+6*stagger);
            motion.Bend(target,rules.toys.earLag_s[e.variant],dt*e.actionRate);
            Vector3 x=motion.root,y=motion.fold,z=motion.tip;
            var left=a["Spine.Head.Ear0"];var right=a["Spine.Head.Ear1"];
            if(e.variant==0)
            {
                left.Rotate(.52f*x.x+.28f*x.y,0,x.z-8*roar);
                right.Rotate(.52f*y.x-.28f*y.y,0,-y.z+8*roar);
            }
            else if(e.variant==1)
            {
                left.Rotate(x.x*.71f,x.y*.7f,x.z*.43f);
                right.Rotate(y.x*.26f,y.y*.73f-11*ready,y.z*.49f+11*ready);
                a["Spine.Head.Ear0.Fold"].Rotate(y.x*.83f,y.y*.31f,-3+y.z*.71f);
                a["Spine.Head.Ear0.Fold.Tip"].Rotate(z.x*.6f,z.y*.29f,z.z*.41f);
                a["Spine.Head.Ear1.Fold"].Rotate(6+y.z*.6f,-y.x*.7f,y.y*.46f);
                a["Spine.Head.Ear1.Fold.Tip"].Rotate(11+z.z*.47f,-z.x*.58f,z.y*.38f);
            }
            else
            {
                left.Rotate(.21f*x.x,.72f*x.x+4*breath,x.z);
                right.Rotate(.23f*y.x,-.74f*y.x+7*breath,-y.z);
                float clear=e.Exposed?1:0;
                a["Spine.Head.Trunk"].Rotate(-9*breath-26*roar+7*stagger-15*clear,
                    16*gait+11*breath+clear*53,4*breath);
                a["Spine.Head.Trunk.Fold"].Rotate(.594f*y.x+.31f*y.z+6*cry,.67f*y.y,-5*breath);
                a["Spine.Head.Trunk.Fold.Tip"].Rotate(.449f*z.x-.37f*z.z-6*roar,.73f*z.y,8*breath);
            }
        }

        void PlushFootprints(Puppet a,float k,bool show)
        {
            for(int j=0;j<2;j++)
            {
                int slot=int.MinValue+3+j;
                if(!show)
                {
                    if(contacts.TryGetValue(slot,out var old) && old.gameObject.activeSelf)old.gameObject.SetActive(false);
                    continue;
                }
                var foot=a[j==0?"Thigh0.Knee.Foot":"Thigh1.Knee.Foot"];
                var p=foot.bone.position+foot.Rotation*new Vector3(0,-.353f,.187f)*k;
                Footing(slot,p.Sim(),1.42f*k,1.79f*k,p.y<.69f && k>.48f);
                contacts[slot].rotation=a.root.rotation;
            }
        }
        void PlushStroke(Puppet a,Enemy e,float swing,float cut,float after,float plunge,float dt)
        {
            var d=plushMotion;
            d.clock+=dt*e.actionRate;
            float life=rules.toys.echo_s*(e.attack==4 || plunge<=.01f?1.27f:1);
            bool slash=swing>.55f && cut>.029f && after<.97f;
            bool stab=plunge>.38f && e.mind==Mind.Prime;
            if((slash || stab) && dt>0)
            {
                var joint=slash?a["Spine.Arm.Elbow.Paw"]:a["Spine.Spike.Needle"];
                var radial=joint.bone.position-a.root.position;
                radial.y=0;
                Vector3 p=slash?joint.bone.position+radial.normalized*.557f-Vector3.up*.121f:
                    joint.bone.position+joint.Rotation*NeedlePoint*joint.Factor;
                if(d.count>0 && (p-d.hand[d.head]).sqrMagnitude>5.29f)d.count=0;
                d.head=(d.head+1)%PlushMotion.Limit;
                d.count=Min(PlushMotion.Limit,d.count+1);
                d.hand[d.head]=p;d.time[d.head]=d.clock;
                if(Chance(18*(1+app.Config.particles),dt))
                    sparks.Add(slash?"Filament":"CoalTip",p+Scatter(.103f),Scatter(.831f)+Vector3.up*.468f,
                        .018f,.26f,2.2f,2.45f);
            }
            if(d.count<1)return;
            var eyeAt=eye.transform.position;
            int last=d.head;
            bool hot=e.attack==5 && (plunge>.01f || e.mind==Mind.Recover);
            var tint=hot?new Color(2.28f,.15f,.031f):new Color(2.84f,1.141f,.339f);
            float strength=1-Ease(.54f,1,(d.clock-d.time[last])/life);
            if(strength<=.001f){d.count=0;return;}
            Vector3 normal=Vector3.zero;
            for(int j=1;j<d.count;j++)
            {
                int ix=(d.head-j+PlushMotion.Limit)%PlushMotion.Limit;
                float q=Clamp01(1-(d.clock-d.time[ix])/life);
                float prev=Clamp01(1-(d.clock-d.time[last])/life);
                q=Sqrt(q);prev=Sqrt(prev);
                Vector3 p=d.hand[last],v=d.hand[ix];
                Vector3 side=Vector3.Cross(v-p,eyeAt-p);
                if(side.sqrMagnitude>.00001f)
                {
                    side.Normalize();
                    if(j==1 || normal==Vector3.zero)normal=side;
                    if(Vector3.Dot(side,normal)<0)side=-side;
                    side=Vector3.Slerp(normal,side,.64f);
                    float fade=SmoothStep(0,1,Clamp01(((p-eyeAt).magnitude-.28f)*1.46f))*strength;
                    float width=hot?.196f:.321f;
                    var c=tint;c.a=fade*prev*.86f;
                    var b=tint;b.a=fade*q*.86f;
                    stroke.Span(p,v,normal*(prev*width),side*(q*width),c,b,prev,q);
                    if(app.Config.particles>0)
                    {
                        stroke.Span(p+normal*.197f,v+side*.197f,normal*prev*.011f,side*q*.011f,c,b,prev,q);
                        stroke.Span(p-normal*.125f,v-side*.125f,normal*prev*.017f,side*q*.017f,c,b,prev,q);
                    }
                    normal=side;
                }
                if(q<=.001f){d.count=j;break;}
                last=ix;
            }
        }
    }
}
