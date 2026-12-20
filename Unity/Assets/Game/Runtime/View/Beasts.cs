using Abyss.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        static readonly string[] beastModels={"Bear","Hare","Elephant"};
        Puppet fiend;
        Transform softToy,trophy;
        MeshRenderer dollCloth;
        Color[] cotton;
        MaterialPropertyBlock dustTint;
        Light bloodlight;
        const float Rise=.79f;
        partial void CreateBeast()
        {
            if(app.Sim.Beast is Enemy e)Awaken(e);
        }
        void Awaken(Enemy e)
        {
            var parent=room.transform;
            fiend=new Puppet(art.Place(beastModels[e.variant],parent,e.p.U(),e.facing.Heading),6.2f);
            softToy=art.Place("Calm"+e.variant,parent,e.p.U()).transform;
            softToy.gameObject.SetActive(false);
            dollCloth=softToy.GetComponentInChildren<MeshRenderer>(true);
            trophy=art.Place("Seal",parent,e.p.U()).transform;
            trophy.gameObject.SetActive(false);
            bloodlight=Lamp(parent,e.Chest.U(),"ff1d1b",0,3.8f);
        }
        partial void ClearBeast()
        {
            fiend=null;softToy=null;trophy=null;dollCloth=null;cotton=null;bloodlight=null;
            ResetDaze();
        }
        void DisperseDoll(float fade)
        {
            if(cotton==null)
            {
                dustTint??=new MaterialPropertyBlock();
                var mats=dollCloth.sharedMaterials;
                cotton=new Color[mats.Length];
                for(int i=0;i<cotton.Length;i++)
                {
                    cotton[i]=mats[i].GetColor("_BaseColor");
                    mats[i]=Phantom(mats[i]);
                }
                dollCloth.sharedMaterials=mats;
                dollCloth.shadowCastingMode=ShadowCastingMode.Off;
            }
            for(int i=0;i<cotton.Length;i++)
            {
                var shade=Color.Lerp(cotton[i],new Color(.25f,.54f,.93f),fade);
                shade.a=1-fade;
                dustTint.Clear();
                dustTint.SetColor("_BaseColor",shade);
                dustTint.SetColor("_EmissionColor",new Color(.31f,1.11f,1.42f)*(fade*(1-fade)*2));
                dollCloth.SetPropertyBlock(dustTint,i);
            }
        }
        void Keepsake(Enemy e,float t,float dt)
        {
            Vector3 at=world.raid.remains.U();
            bool small=t>3.74f && !world.raid.settled;
            if(softToy.gameObject.activeSelf!=small)softToy.gameObject.SetActive(small);
            if(small)
            {
                float drop=Clamp01((t-3.74f)/.26f);
                float y=.435f*(1-drop*drop)+.012f;
                float bounce=Sin(PI*Clamp01((t-4)/.216f));
                softToy.SetPositionAndRotation(at+Vector3.up*(y+bounce*.062f),
                    Quaternion.Euler(7*(1-drop)+9*bounce,e.facing.Heading,-13*(1-drop)-6*bounce));
                softToy.localScale=new Vector3(1+.071f*bounce,1-.115f*bounce,1+.071f*bounce);
                float fade=Ease(4.052f,4.995f,t);
                if(fade>0)
                {
                    DisperseDoll(fade);
                    if(Chance(65,dt))
                        for(int k=0;k<2;k++)
                            sparks.Add(dustColors[effects.Roll(4)],at+Vector3.up*.326f+Scatter(.239f),
                                Scatter(.291f)+Vector3.up*.32f,Random(.009f,.026f),Random(.51f,1.49f),-.08f);
                }
            }
            float elapsedResult=(world.tick-world.raid.resultAt)*rules.Dt;
            bool payout=world.raid.settled && elapsedResult<4.2f;
            if(trophy.gameObject.activeSelf!=payout)trophy.gameObject.SetActive(payout);
            if(payout)
            {
                float k=Ease(0,.29f,elapsedResult)*(1-Ease(3.35f,4.17f,elapsedResult));
                var center=at+Vector3.up*(.165f+.823f*Ease(0,.682f,elapsedResult)+Sin(elapsedResult*5)*.084f);
                trophy.SetPositionAndRotation(center,Quaternion.Euler(13,e.facing.Heading+elapsedResult*115,0));
                trophy.localScale=Vector3.one*Max(.002f,k*2.85f);
                bloodlight.color=ConvertSpace.Hex("69fff1");
                bloodlight.transform.position=center+Vector3.up*.34f;
                bloodlight.intensity=k*1.35f;
                if(Chance(39*k,dt))
                    sparks.Add(effects.Roll(2)==0?"Star":"Neon",center+Scatter(.216f),Scatter(.27f)+Vector3.up*.55f,
                        .018f,.67f,-.2f);
            }
            else bloodlight.intensity=0;
        }
        void ShockWave(float t,float dt)
        {
            if(t>1.17f || t<=0)return;
            var center=floor.pedestal.U()+Vector3.up*.12f;
            float radius=Lerp(1.05f,rules.factory.waveRadius,1-Pow(1-Clamp01(t/1.17f),1.49f));
            float width=(1-Ease(.82f,1.17f,t))*.214f;
            Vector3 prev=center+Vector3.forward*radius;
            for(int i=1;i<=88;i++)
            {
                var dir=Quaternion.Euler(0,360f*i/88,0)*Vector3.forward;
                var point=center+radius*dir;
                Vector3 p=prev-center;
                var s=p.normalized;
                sparks.Quad("Hex",prev,point,point-width*dir,prev-width*s);
                sparks.Quad("Smoke",prev+Vector3.up*width*.1f,prev-s*width*2.83f+Vector3.up*width*.82f,
                    point-dir*width*2.83f+Vector3.up*width*.82f,point+Vector3.up*width*.1f);
                if(Chance(2.8f,dt))sparks.Add("RedHot",point,dir*1.7f+Vector3.up*Random(.28f,2),.026f,.31f,2.4f,1.52f);
                prev=point;
            }
        }
        partial void FrameBeast(float dt)
        {
            var e=app.Sim.Beast;
            if(e==null)return;
            if(fiend==null)Awaken(e);
            var a=fiend;
            float t=(world.tick-e.since)*rules.Dt;
            bool born=e.mind==Mind.Born;
            if(born)ShockWave(t,dt);
            bool dying=e.mind==Mind.Dying;
            float end=dying?t:e.mind==Mind.Waiting?5:0;
            if(end>3.67f)Keepsake(e,end,dt);
            bool show=(!born || t>=Rise) && end<3.772f && ((PointOfView??me).p-e.p).Sqr<40*40;
            if(a.go.activeSelf!=show)a.go.SetActive(show);
            if(!show)
            {
                if(end<=3.67f)bloodlight.intensity=0;
                Footing(-e.id,world.raid.remains,.49f,.31f,end>3.67f && end<4.79f);
                return;
            }

            float appear=born?InverseLerp(Rise,rules.test.bossChangeSeconds,t):1;
            float leap=Ease(.26f,1,appear);
            float sprout=Ease(.33f,.92f,appear)*(1-Ease(3.041f,3.563f,end));
            float shrink=Ease(3.031f,3.762f,end);
            float scale=Lerp(.134f,1,Ease(0,.843f,appear))*Lerp(1,.162f,shrink);
            Vector3 origin=Vector3.Lerp(floor.pedestal.U()+Vector3.up*1.23f,e.p.U(),leap);
            origin.y+=.661f*Sin(PI*leap);
            if(shrink>0)origin=Vector3.Lerp(origin,world.raid.remains.U()+Vector3.up*.45f,shrink);
            a.Place(origin,e.facing.Heading);
            a.root.localScale=Vector3.one*scale;
            Footing(-e.id,origin.Sim(),1.89f*scale,1.69f*scale,appear>.34f);
            a.clock+=dt*e.actionRate;

            bool dizzy=e.Exposed;
            float phase=e.Phase;
            bool prime=e.mind==Mind.Prime;
            bool recover=e.mind==Mind.Recover;
            float run=e.pace;
            float stagger=recover && e.attack==6?1-Ease(.56f,1,phase):0;
            float stumble=stagger*Sin(PI*phase*5);
            float ready=e.mind==Mind.Charge?1:prime && e.attack==6?Ease(0,.73f,phase):stagger*(1-Ease(0,.145f,phase));
            float slash=e.attack==4?(prime?Ease(0,.551f,phase):recover?1-Ease(.12f,.96f,phase):0):
                e.attack==5 && prime?1-Ease(0,.357f,phase):0;
            float cut=prime && e.attack==4?Ease(.61f,1,phase):1;
            float follow=e.attack==4 && recover?Ease(0,.52f,phase):e.attack==5 && prime?Ease(0,.219f,phase):0;
            float raise=e.attack==5?(prime?Ease(0,.61f,phase):recover?1-Ease(.26f,.99f,phase):0):0;
            float plunge=raise*(prime?Ease(.76f,1,phase):1-Ease(.25f,.89f,phase));
            float cry=Ease(1.91f,2.23f,end)*(1-Ease(2.61f,3.1f,end));
            float kneel=Ease(.391f,.956f,end);
            float hunch=1-Ease(.03f,.74f,appear);
            float dizzyBeat=dizzy?Sin(phase*PI*7):0;
            float step=e.stride/rules.test.stepMeters;
            float sway=run*Cos(step*PI);
            float bob=run*Abs(Sin(step*PI));
            float tire=Sin(a.clock*2.43f);
            float wobble=Sin(6.7f*end)*Ease(0,.4f,end)*(1-Ease(.72f,1.1f,end));
            float hip=.024f*tire-.111f*run+.074f*bob-.189f*ready-.194f*slash*cut-.334f*plunge-.904f*kneel-.51f*hunch-.086f*Abs(stumble);
            float lean=1.83f*tire+ready*18+15*stagger+12*hunch+13*slash*cut+21*plunge-10*raise+15*kneel-29*cry;
            float yaw=7*sway+9*stumble+slash*(42-53*cut-31*follow)-16*(raise-plunge)+11*wobble;
            float roll=-3.172f*sway-11*stumble+13*wobble+7*plunge-5*slash+2*dizzyBeat;
            if(dizzy){hip=.012f*tire;lean=1.86f*tire;roll=dizzyBeat;yaw=0;}
            var hips=new Vector3(.087f*sway+.182f*stumble,hip,.227f*slash*cut+.456f*plunge-.143f*kneel);
            a["Spine"].Move(hips);
            a["Spine"].Rotate(lean,yaw,roll);
            for(int i=0;i<2;i++)BeastLeg(a,i,hips,step,run,stumble,kneel,hunch,leap);
            float roar=Max(ready,cry)+.46f*slash;
            float droop=kneel*(1-cry)*21+(dizzy?17:0)+stagger*13+raise*11;
            a["Spine.Head"].Rotate(6.8f-lean*.72f+droop-roar*14+3*Sin(a.clock*3.86f),
                -yaw*.57f+6*Sin(a.clock*1.884f)+6*dizzyBeat,-roll*.7f+4*Sin(a.clock*2.09f)+9*dizzyBeat);
            a["Spine.Head.Maw"].Rotate(4+roar*(21+6*Sin(a.clock*26))+stagger*7);
            float earSwing=13*sway+stumble*11+19*ready-21*cry;
            a["Spine.Head.Ear0"].Rotate(-earSwing+6*tire,0,9*stumble-2*tire);
            a["Spine.Head.Ear1"].Rotate(earSwing+7*tire,0,-13*stumble+2*tire);
            if(e.variant==2)a["Spine.Head.Trunk"].Rotate(-7*tire-24*roar+7*stagger,14*sway+11*tire+(dizzy?48:0),4*tire);
            float horns=Max(.001f,1-Ease(3.034f,3.421f,end));
            a["Spine.Head.Horn0"].Size(horns);a["Spine.Head.Horn1"].Size(horns);
            Claw(a,e,slash,cut,follow,sway,stumble,ready,kneel);
            Impale(a,e,sprout,ready,raise,plunge,kneel,sway,stumble);

            float slit=dizzy?1:dying?(e.torn?1:Ease(.99f,1.34f,end))*(1-Ease(3.06f,3.62f,end)):0;
            float pulse=dizzy?t/.5625f:end*(1.231f+end*1.373f);
            float beat=Pow(Max(0,Cos(pulse*PI*2)),4)+.47f*Pow(Max(0,Cos((pulse-.269f)*PI*2)),9);
            float panic=Ease(1,2,end);
            float heart=end<2?slit:0;
            a["Spine.Flap0"].Rotate(0,slit*68);
            a["Spine.Flap1"].Rotate(0,-slit*68);
            var gem=a["Spine.Heart"];
            gem.Move(Vector3.forward*(.517f*heart));
            gem.Size(Max(.001f,heart*(.971f+.161f*beat+.173f*panic)));
            gem.Rotate(4*beat,0,7*tire);
            float glare=ready*(1.1f+.32f*Sin(24*a.clock))+cry*.82f;
            float damage=Clamp01((e.wounded-world.tick)*rules.Dt*5.61f);
            a.Shade(this,1,damage,e.slowed>world.tick?.26f:0,glare);
            if(end>3.67f)return;
            var fwd=a.root.forward;
            bloodlight.transform.position=heart>.1f?gem.bone.position+fwd*.611f:a["Spine.Head"].bone.position+fwd*scale;
            bloodlight.intensity=(heart*(1.31f+beat*1.549f+panic*3.5f)+glare*1.127f+(1-appear)*2.1f)*scale;
            if(heart>0 && Chance(42*heart,dt))
            {
                var pos=gem.bone.position;
                sparks.Add(effects.Roll(3)==0?"Blaze":"Hex",pos+Scatter(.22f),Scatter(.605f)+fwd*.443f+Vector3.up*.459f,
                    Random(.011f,.027f),Random(.16f,.611f),.1f);
            }
            if(born && Chance(62,dt))Burst("Hex",origin+Vector3.up*scale*2+Scatter(scale),4,.72f,.029f,.69f,-.81f,1.44f);
        }

        static Vector3 Joint(Vector3 start,Vector3 tip,Vector3 pole,float upper,float lower)
        {
            Vector3 line=tip-start;
            float length=Clamp(line.magnitude,Abs(upper-lower)+.002f,upper+lower-.002f);
            line.Normalize();
            float offset=(length*length+upper*upper-lower*lower)/(2*length);
            var ortho=Vector3.ProjectOnPlane(pole,line).normalized;
            return start+line*offset+ortho*Sqrt(Max(0,upper*upper-offset*offset));
        }
        static void BeastLeg(Puppet a,int index,Vector3 hips,float step,float run,float stagger,float kneel,float crouch,float leap)
        {
            float s=index==0?1:-1;
            var thigh=a[index==0?"Thigh0":"Thigh1"];
            var knee=a[index==0?"Thigh0.Knee":"Thigh1.Knee"];
            var foot=a[index==0?"Thigh0.Knee.Foot":"Thigh1.Knee.Foot"];
            Vector3 upper=knee.at-thigh.at,lower=foot.at-knee.at;
            var start=thigh.at+hips;
            float cycle=Repeat(step+index,2);
            float swing=cycle<=1?0:Sin((cycle-1)*PI);
            float reach=(cycle<=1?.5f-cycle:Ease(1,2,cycle)-.5f)*1.24f*run;
            float limp=Max(0,s*stagger);
            float jump=Sin(PI*leap);
            var end=foot.at+new Vector3(.084f*s*crouch-.14f*s*kneel+limp*.14f*s,
                swing*.381f*run+limp*.352f+jump*(index==0?.377f:.175f)+.271f*kneel,
                reach+stagger*s*.417f+kneel*(-.816f)+crouch*.371f+jump*(s*.323f));
            var mid=Joint(start,end,Vector3.forward+Vector3.right*(s*.19f),upper.magnitude,lower.magnitude);
            thigh.Move(hips);thigh.Direct(a.root.rotation,upper,mid-start);
            knee.Direct(a.root.rotation,lower,end-mid);
            foot.Direct(a.root.rotation,Vector3.forward,
                Quaternion.Euler(68*kneel+19*jump+8*limp+12*swing*run*Cos(cycle*PI),0,0)*Vector3.forward);
        }
        static void Claw(Puppet a,Enemy e,float sweep,float cut,float after,float gait,float stumble,float ready,float kneel)
        {
            var high=a["Spine.Arm"];var low=a["Spine.Arm.Elbow"];var paw=a["Spine.Arm.Elbow.Paw"];
            var upper=low.at-high.at;var lower=paw.at-low.at;
            high.Rotate(-9+24*gait+42*ready-18*kneel,-6*stumble,-6-27*Abs(stumble)-7*ready);
            low.Rotate(-9-16*ready-16*Abs(stumble)-27*kneel);
            paw.Rotate(5*gait,-12*stumble,0);
            high.Move(Vector3.forward*(sweep*cut*.187f));
            low.Move(Vector3.zero);paw.Move(Vector3.zero);
            if(sweep<.0005f)return;
            var start=a.root.InverseTransformPoint(high.bone.position);
            float reach=Clamp(V.Planar(e.p,e.aim),1.781f,3.349f);
            Vector3 wind=new Vector3(.517f,3.162f,1.31f);
            var goal=Vector3.Lerp(wind,new Vector3(-.03f,1.555f,reach-.35f),cut);
            goal+=Vector3.up*(.167f*Sin(PI*cut));
            goal=Vector3.Lerp(goal,new Vector3(-1.921f,1.832f,1.429f),after);
            var delta=Vector3.ClampMagnitude(goal-start,1.861f);
            float k=Max(1,delta.magnitude/(upper.magnitude+lower.magnitude-.013f));
            goal=start+delta;
            Vector3 mid=Joint(start,goal,Vector3.down+Vector3.left*.836f,upper.magnitude*k,lower.magnitude*k);
            high.Direct(a.root.rotation,upper,mid-start,sweep);
            low.Move(upper*((k-1)*sweep));paw.Move(lower*((k-1)*sweep));
            low.Direct(a.root.rotation,lower,goal-mid,sweep);
            paw.Direct(a.root.rotation,Vector3.forward,new Vector3(.758f,-.187f,.116f),sweep);
        }
        static void Impale(Puppet a,Enemy e,float sprout,float ready,float raise,float stab,float kneel,float gait,float stumble)
        {
            var shoulder=a["Spine.Spike"];var tip=a["Spine.Spike.Needle"];
            shoulder.Size(Max(.01f,sprout));
            shoulder.Rotate(34*ready-21*gait-26*stumble+21*kneel,6*ready,7*Abs(stumble));
            tip.Rotate(19*ready-116*raise+24*kneel,19*raise,14*raise);
            tip.Size(Max(.01f,sprout));
            if(stab<=0)return;
            Vector3 at=a.root.InverseTransformPoint(tip.bone.position);
            var dir=a.root.InverseTransformPoint(e.aim.U())+Vector3.up*.067f-at;
            var shape=new Vector3(.802f,-2.613f,.463f);
            tip.Direct(a.root.rotation,shape,dir,stab);
            tip.Size(Lerp(1,Clamp(dir.magnitude/shape.magnitude,.71f,1.65f),stab));
        }

        partial void BeastEffect(Pulse cue)
        {
            var at=cue.origin.U();
            float near=1-Ease(4,21,V.Distance(cue.origin,(PointOfView??me).p));
            switch(cue.name)
            {
                case "heavy":
                    if(near>0)Shake((cue.strength>1?.296f:.117f)*near);
                    Burst("Smoke",at+Vector3.up*.12f,11,1.119f,.059f,.45f,-.29f,.182f);
                    if(near>0)Burst("Smoke",at+Vector3.up*5.45f+Scatter(.256f),4,.72f,.046f,.92f,.643f,-1.23f);
                    break;
                case "crash":case "thump":case "knees":
                    Shake(near*(cue.name=="crash"?.651f:.421f));
                    Burst("Smoke",at+Vector3.up*.25f,22,1.722f,.091f,.857f,.53f,.371f);
                    Burst("Rust",at+Vector3.up*2.35f,12,2.351f,.051f,1.16f,8.52f,1.044f);
                    break;
                case "rushHit":case "knockdown":
                    if(cue.actor==me.Id)Shake(.548f);
                    break;
                case "spike":
                    Shake(near*.22f);Burst("RedHot",at+Vector3.up*.131f,21,1.547f,.028f,.616f,4.592f,1.946f);break;
                case "heart":
                    Burst("Hex",at,4,.593f,.027f,.36f,-.5f,.2f);break;
                case "rupture":
                    Burst("Blaze",at,65,2.15f,.046f,1.05f,2.591f,.99f);
                    Burst("Hex",at,31,1.45f,.069f,.846f,-1.132f,1.72f);Shake(near*.21f);break;
                case "shrink":Burst("Smoke",at,21,1.4f,.12f,.972f,.64f,.58f);break;
                case "seals":
                    Burst("Star",at+Vector3.up*.317f,20,.831f,.036f,1.36f,3.38f,2.37f);
                    Burst("Neon",at+Vector3.up*.316f,23,.783f,.042f,1.14f,-.64f,.768f);break;
            }
        }
    }
}
