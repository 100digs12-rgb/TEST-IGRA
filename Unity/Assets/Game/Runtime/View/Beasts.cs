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
            plushMotion.Reset();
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
            plushMotion.Reset();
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
            var timing=rules.toys;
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
                PlushFootprints(a,1,false);
                plushMotion.Reset();
                if(end<=3.67f)bloodlight.intensity=0;
                Footing(-e.id,world.raid.remains,.49f,.31f,end>3.67f && end<4.79f);
                return;
            }

            float appear=born?InverseLerp(Rise,rules.test.bossChangeSeconds,t):1;
            float leap=Ease(.178f,.963f,appear);
            float sprout=Ease(.023f,.739f,appear)*(1-Ease(3.041f,3.563f,end));
            float shrink=Ease(3.031f,3.762f,end);
            float scale=Lerp(.164f,1,Ease(0,.853f,appear))*Lerp(1,.162f,shrink);
            Vector3 origin=Vector3.Lerp(floor.pedestal.U()+Vector3.up*1.23f,e.p.U(),leap);
            origin.y+=.661f*Sin(PI*leap);
            if(shrink>0)origin=Vector3.Lerp(origin,world.raid.remains.U()+Vector3.up*.45f,shrink);
            float recoil=e.Exposed?1-Ease(.0f,.245f,t):0;
            a.Place(origin,e.facing.Heading+recoil*178);
            a.root.localScale=Vector3.one*scale;
            Footing(-e.id,origin.Sim(),1.89f*scale,1.69f*scale,appear>.34f);
            a.clock+=dt*e.actionRate;

            bool dizzy=e.Exposed;
            float phase=e.Phase;
            bool prime=e.mind==Mind.Prime;
            bool recover=e.mind==Mind.Recover;
            bool charging=e.mind==Mind.Charge;
            float run=e.pace;
            float land=born?Ease(.922f,1,appear):Max(0,1-(world.tick-world.raid.blast-rules.test.bossChangeSeconds/rules.Dt)*rules.Dt/.344f);
            land=Clamp01(land);
            float stagger=recover && e.attack==6?1-Ease(.56f,1,phase):0;
            float stumble=stagger*Sin(PI*phase*5);
            float ready=e.mind==Mind.Charge?1:prime && e.attack==6?Ease(0,.73f,phase):stagger*(1-Ease(0,.145f,phase));
            float slash=e.attack==4?(prime?Ease(0,.551f,phase):recover?1-Ease(.12f,.96f,phase):0):
                e.attack==5 && prime?1-Ease(0,.357f,phase):0;
            float cut=prime && e.attack==4?Ease(.61f,1,phase):1;
            float follow=e.attack==4 && recover?Ease(0,.52f,phase):e.attack==5 && prime?Ease(0,.219f,phase):0;
            float drive=slash*cut*(1-follow);
            float extension=drive*Ease(2.48f,3.718f,V.Planar(e.p,e.aim));
            float heave=prime && e.attack==6?Sin(PI*Ease(.49f,1,phase)):0;
            float raise=e.attack==5?(prime?Ease(0,.61f,phase):recover?1-Ease(.26f,.99f,phase):0):0;
            float plunge=raise*(prime?Ease(.76f,1,phase):1-Ease(.25f,.89f,phase));
            float cry=Ease(1.91f,2.23f,end)*(1-Ease(2.61f,3.1f,end));
            float kneel=Ease(.391f,.956f,end);
            float hunch=1-Ease(.03f,.74f,appear);
            float dizzyBeat=dizzy?Sin(phase*PI*7):0;
            float step=e.stride/rules.test.stepMeters;
            float sway=run*Cos(step*PI);
            float bob=run*Abs(Sin(step*PI));
            float stamp=run*Pow(Max(0,Cos((step-.041f)*2*PI)),4);
            float push=charging?1:prime && e.attack==6?Ease(.856f,1,phase):0;
            float weight=e.variant==2?1:e.variant==1?-1:0;
            float tire=Sin(a.clock*(2.43f-.39f*weight));
            float spring=run*(e.variant==1?.064f:e.variant==2?-.032f:0);
            float wobble=Sin(6.7f*end)*Ease(0,.4f,end)*(1-Ease(.72f,1.1f,end));
            float hip=.018f*tire-.138f*run+.097f*bob-.047f*stamp-.201f*ready-.139f*push-.16f*heave
                -.264f*slash*cut-.046f*extension+spring*(bob-.615f*stamp)-.331f*plunge-.904f*kneel-.497f*hunch-.113f*Abs(stumble)-.153f*land;
            float lean=1.83f*tire+ready*15+push*20-14*heave+16*stagger+19*hunch+16*slash*cut+8*extension+3.1f*weight*run
                +21*plunge-10*raise+19*kneel-31*cry+6*land+3*stamp;
            float yaw=(9-2.7f*weight)*sway+6*extension+9*stumble+slash*(38-53*cut-34*follow)-16*(raise-plunge)+11*wobble+7*heave;
            var harm=Clamp01((e.wounded-world.tick)*rules.Dt*5.61f);
            var give=Sin(harm*PI);
            float roll=-3.172f*sway-11*stumble+13*wobble+7*plunge-5*slash+2*dizzyBeat;
            if(dizzy){
                hip=.012f*tire-.14f*recoil;
                lean=1.56f*tire+27*recoil-5*give;
                roll=1.81f*dizzyBeat+11*recoil;
                yaw=6*recoil;
            }
            var hips=new Vector3((.104f+.031f*weight)*sway+.09f*drive+.182f*stumble-.116f*slash*(1-cut),hip,
                .263f*slash*cut+.216f*drive+.164f*extension+.414f*plunge-.143f*kneel-.174f*heave+.102f*push-.029f*give);
            a["Spine"].Move(hips);
            a["Spine"].Rotate(lean,yaw,roll);
            for(int i=0;i<2;i++)BeastLeg(a,i,hips,step,run,stumble,kneel,hunch,leap,
                timing.beastSwing_m[e.variant],rules.test.stepMeters,push);
            PlushFootprints(a,scale,true);
            float roar=Clamp01(Max(ready,cry)+.46f*slash+.66f*recoil+.36f*give+.231f*plunge
                +.41f*Sin(PI*Ease(.48f,1,appear)));
            float droop=kneel*(1-cry)*21+(dizzy?17:0)+stagger*13+raise*11;
            a["Spine.Head"].Rotate(6.8f-lean*.72f+droop-roar*14+3*Sin(a.clock*3.86f),
                -yaw*.57f+6*Sin(a.clock*1.884f)+6*dizzyBeat,-roll*.7f+4*Sin(a.clock*2.09f)+9*dizzyBeat);
            a["Spine.Head.Maw"].Rotate(.43f+.41f*tire+roar*(28+4*Sin(a.clock*21))+stagger*6+recoil*11);
            PlushFolds(a,e,dt,roar,ready,push,sway,tire,stumble,stamp,cry,land+recoil,slash*cut);
            float horns=Max(.001f,1-Ease(3.034f,3.421f,end));
            a["Spine.Head.Horn0"].Size(horns);a["Spine.Head.Horn1"].Size(horns);
            Claw(a,e,slash,cut,follow,sway,stumble,ready,kneel);
            Impale(a,e,sprout,ready,raise,plunge,kneel,sway,stumble);

            float slit=dizzy?Ease(.016f,.169f,t):dying?(e.torn?1:Ease(.99f,1.34f,end))*(1-Ease(3.06f,3.62f,end)):0;
            float pulse=dizzy?t/.5625f:end*(1.231f+end*1.373f);
            float beat=Pow(Max(0,Cos(pulse*PI*2)),4)+.47f*Pow(Max(0,Cos((pulse-.269f)*PI*2)),9);
            float panic=Ease(1,2,end);
            float heart=end<2?slit:0;
            a["Spine.Flap0"].Rotate(0,slit*47);
            a["Spine.Flap1"].Rotate(0,-slit*47);
            var gem=a["Spine.Heart"];
            gem.Move(Vector3.forward*(.517f*heart));
            gem.Size(Max(.001f,heart*(.971f+.161f*beat+.173f*panic)));
            gem.Rotate(4*beat,0,7*tire);
            if(dizzy && t>.231f)gem.bone.position=e.Chest.U();
            PlushStroke(a,e,slash,cut,follow,plunge,dt);
            float glare=ready*(1.1f+.32f*Sin(24*a.clock))+cry*.82f;
            float damage=harm;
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
        static void BeastLeg(Puppet a,int index,Vector3 hips,float step,float run,float stagger,float kneel,float crouch,float leap,float lift,float stride,float push)
        {
            float s=index==0?1:-1;
            var thigh=a[index==0?"Thigh0":"Thigh1"];
            var knee=a[index==0?"Thigh0.Knee":"Thigh1.Knee"];
            var foot=a[index==0?"Thigh0.Knee.Foot":"Thigh1.Knee.Foot"];
            Vector3 upper=knee.at-thigh.at,lower=foot.at-knee.at;
            var start=thigh.at+hips;
            float cycle=Repeat(step+index,2);
            float swing=cycle<=1?0:Sin((cycle-1)*PI);
            float reach=(cycle<=1?.5f-cycle:Ease(1,2,cycle)-.5f)*stride*run;
            float limp=Max(0,s*stagger);
            float jump=Sin(PI*leap);
            var end=foot.at+new Vector3(.084f*s*crouch-.14f*s*kneel+limp*.14f*s,
                swing*(lift+.153f*push)*run+limp*.352f+jump*(index==0?.377f:.175f)+.271f*kneel,
                reach+stagger*s*.417f+kneel*(-.816f)+crouch*.371f+jump*(s*.323f));
            float stretch=Max(1,(end-start).magnitude/(upper.magnitude+lower.magnitude-.007f));
            var mid=Joint(start,end,Vector3.forward+Vector3.right*(s*.24f),upper.magnitude*stretch,lower.magnitude*stretch);
            thigh.Move(hips);thigh.Direct(a.root.rotation,upper,mid-start);
            knee.bone.position=a.root.TransformPoint(mid);
            knee.Direct(a.root.rotation,lower,end-mid);
            foot.bone.position=a.root.TransformPoint(end);
            foot.Direct(a.root.rotation,Vector3.forward,
                Quaternion.Euler(59*kneel+19*jump+8*limp-20*swing*run*Cos(cycle*PI),0,0)*Vector3.forward);
            float floor=a.root.position.y;
            float penetration=floor-a.soles.Lowest(foot.bone);
            if(penetration>0 || cycle<=1 && kneel<.001f && crouch<.001f && jump<.001f && limp<.001f)
                foot.bone.position+=Vector3.up*penetration;
        }
        static void Claw(Puppet a,Enemy e,float sweep,float cut,float after,float gait,float stumble,float ready,float kneel)
        {
            var high=a["Spine.Arm"];var low=a["Spine.Arm.Elbow"];var paw=a["Spine.Arm.Elbow.Paw"];
            var upper=low.at-high.at;var lower=paw.at-low.at;
            high.Rotate(-9+24*gait+42*ready-18*kneel,-6*stumble,-6-27*Abs(stumble)-7*ready);
            low.Rotate(-9-16*ready-16*Abs(stumble)-27*kneel);
            paw.Rotate(5*gait,-12*stumble,0);
            // The shoulder protracts over the ribs. Let the legs and chest carry
            // the long swing so the stuffed sleeves still overlap at the seam.
            high.Move(new Vector3(.054f,-.062f,.205f)*(sweep*cut*(1-after))+Vector3.forward*(sweep*cut*.187f));
            low.Move(Vector3.zero);paw.Move(Vector3.zero);
            float spread=Clamp01(.34f+.52f*ready+.64f*kneel+.23f*Sin(a.clock*2.33f)-sweep);
            a["Spine.Arm.Elbow.Paw.Finger0"].Rotate(17*spread,-8*spread,11*spread);
            a["Spine.Arm.Elbow.Paw.Finger1"].Rotate(25*spread,0,2*spread);
            a["Spine.Arm.Elbow.Paw.Finger2"].Rotate(19*spread,9*spread,-13*spread);
            a["Spine.Arm.Elbow.Paw.Thumb"].Rotate(11*spread,-16*spread,18*spread);
            if(sweep<.0005f)return;
            var start=a.root.InverseTransformPoint(high.bone.position);
            float reach=Clamp(V.Planar(e.p,e.aim),1.503f,3.786f);
            Vector3 wind=new Vector3(.517f,3.162f,1.31f);
            var goal=Vector3.Lerp(wind,new Vector3(-.037f,1.37f,reach-.452f),cut);
            goal+=new Vector3(.308f,.138f,.713f)*Sin(PI*cut);
            goal=Vector3.Lerp(goal,new Vector3(-2.427f,2.489f,1.352f),after);
            goal.z+=.411f*Sin(PI*after);
            var delta=Vector3.ClampMagnitude(goal-start,2.169f);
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
            shoulder.Size(Max(.041f,1-Pow(1-sprout,3)));
            shoulder.Rotate(34*ready-21*gait-26*stumble+21*kneel,6*ready,7*Abs(stumble));
            tip.Rotate(-4-gait*6+22*ready-116*raise+34*kneel,19*raise,14*raise+5*kneel);
            tip.Size(Max(.01f,sprout));
            if(stab>0)
            {
                Vector3 at=a.root.InverseTransformPoint(tip.bone.position);
                var dir=a.root.InverseTransformPoint(e.aim.U())+Vector3.up*.028f-at;
                tip.Direct(a.root.rotation,NeedlePoint,dir,stab);
                tip.Size(Lerp(1,Clamp(dir.magnitude/NeedlePoint.magnitude,.71f,1.65f),stab));
            }
            // Pivot at the stitched socket if the point would go under the floor.
            // This preserves the length and curve all the way through the recoil.
            float size=tip.Factor*shoulder.Factor*a.root.localScale.x;
            var vector=tip.Rotation*NeedlePoint*size;
            float limit=a.root.position.y+.02f*size-tip.bone.position.y;
            if(vector.y<limit)
            {
                var h=new Vector3(vector.x,0,vector.z);
                if(h.sqrMagnitude<.0001f)h=a.root.right;
                var aim=h.normalized*Sqrt(Max(0,vector.sqrMagnitude-limit*limit))+Vector3.up*limit;
                tip.bone.rotation=Quaternion.FromToRotation(vector,aim)*tip.bone.rotation;
            }
        }

        partial void BeastEffect(Pulse cue)
        {
            var at=cue.origin.U();
            float near=1-Ease(4,21,V.Distance(cue.origin,(PointOfView??me).p));
            switch(cue.name)
            {
                case "heavy":
                    if(near>0 && app.Sim.Beast is Enemy stomper)
                    {
                        var forward=stomper.facing.U();
                        if(cue.strength>1)
                        {
                            var offset=Vector3.Cross(Vector3.up,forward)*.798f;
                            Stomp(at+offset,forward,1.31f,false);
                            Stomp(at-offset,forward,1.31f,false);
                        }
                        else Stomp(at+forward*.393f,forward,.937f,stomper.mind==Mind.Charge);
                    }
                    if(near>0)Shake((cue.strength>1?.296f:.117f)*near);
                    Burst("Smoke",at+Vector3.up*.12f,11,1.119f,.059f,.45f,-.29f,.182f);
                    if(near>0)Burst("Smoke",at+Vector3.up*5.45f+Scatter(.256f),4,.72f,.046f,.92f,.643f,-1.23f);
                    break;
                case "backhand":
                    if(app.Sim.Beast is Enemy swat)
                    {
                        var target=cue.end.U()+Vector3.up*1.381f;
                        StrikeFlare(target,swat.facing.U(),cue.strength>.7f?.84f:.451f,false);
                    }
                    break;
                case "crash":case "thump":case "knees":
                    Stomp(at,Vector3.forward,1.82f,false);
                    if(cue.name!="knees" && app.Sim.Beast is Enemy rush)
                    {
                        StrikeFlare(at+Vector3.up*1.611f,-rush.chargeDir.U(),1.44f,false);
                        StrikeFlare(at+Vector3.up*2.569f,-rush.chargeDir.U(),1.26f,false);
                    }
                    Shake(near*(cue.name=="crash"?.651f:.421f));
                    Burst("Smoke",at+Vector3.up*.25f,22,1.722f,.091f,.857f,.53f,.371f);
                    Burst("Rust",at+Vector3.up*2.35f,12,2.351f,.051f,1.16f,8.52f,1.044f);
                    break;
                case "rushHit":case "knockdown":
                    if(cue.actor==me.Id)Shake(.548f);
                    break;
                case "spike":
                    Stomp(at,Vector3.forward,.847f,true);
                    StrikeFlare(at,Vector3.up,1.151f,true);
                    Shake(near*.22f);Burst("RedHot",at+Vector3.up*.131f,21,1.547f,.028f,.616f,4.592f,1.946f);break;
                case "heart":
                    Burst("Hex",at,4,.593f,.027f,.36f,-.5f,.2f);break;
                case "rupture":
                    StrikeFlare(at,Vector3.up,1.35f,true);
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
