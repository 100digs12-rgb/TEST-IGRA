using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Abyss.Core;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Solve the arms in world space after sampling each baked locomotion pose.
    sealed class Limb
    {
        public readonly Transform upper,sleeve,hand;
        readonly Transform index,little;
        readonly Transform[,] fingers=new Transform[5,3];
        readonly Quaternion[,] fingerBind=new Quaternion[5,3];
        readonly int side;
        public Limb(GameObject body,int s)
        {
            side=s;
            string suffix=s==1?"R":"L";
            upper=body.Part("Arm"+suffix);sleeve=body.Part("Sleeve"+suffix);hand=body.Part("Hand"+suffix);
            int digit=0;
            foreach(string k in new[]{"Index","Middle","Ring","Little","Thumb"})
            {
                for(int i=0;i<(digit==4?2:3);i++)
                {
                    var joint=fingers[digit,i]=body.Part(k+"."+suffix+i);
                    fingerBind[digit,i]=joint.localRotation;
                }
                digit++;
            }
            index=fingers[0,0];little=fingers[3,0];
        }
        public void Solve(Palm palm,Transform frame,float blend=1,float thrust=0,bool station=false)
        {
            if(!palm.visible || !upper || !sleeve || !hand)return;
            Gait.Joint arm=default,cuff=default,knucklesAtRest=default;
            if(blend<1)
            {
                arm=new Gait.Joint(upper);cuff=new Gait.Joint(sleeve);knucklesAtRest=new Gait.Joint(hand);
            }
            Vector3 end=frame.TransformPoint(palm.pos);
            Quaternion facing=frame.rotation*palm.rot;
            Vector3 a=upper.position,b=sleeve.position,c=hand.position;
            float l=Vector3.Distance(a,b),m=Vector3.Distance(b,c);
            Vector3 wrist=end-facing*Vector3.forward*.061f;
            Vector3 direction=wrist-a;
            float distance=direction.magnitude;
            direction=distance>.0001f?direction/distance:frame.forward;
            if(station && palm.shaft)
            {
                // A fixed two-handed tool recruits the shoulder girdle before
                // the cuff extends. Don't translate the elbow or forearm twice.
                float slide=Clamp(distance-(l+m)*1.084f,0,.082f);
                a+=direction*slide;b+=direction*slide;c+=direction*slide;
                upper.position=a;
                distance-=slide;
            }
            float stretch=Clamp(distance/(l+m),1,1.235f);
            l*=stretch;m*=stretch;
            float reach=Clamp(distance,Abs(l-m)+.01f,l+m-.0005f);
            wrist=a+direction*reach;
            float advance=(l*l-m*m+reach*reach)/(2*reach);
            var pole=frame.TransformDirection(new Vector3(side*(.71f-thrust*.55f),-.79f,-.52f));
            var around=Vector3.ProjectOnPlane(pole,direction).normalized;
            var elbow=a+direction*advance+around*Sqrt(Max(0,l*l-advance*advance));
            upper.rotation=Quaternion.FromToRotation(b-a,elbow-a)*upper.rotation;
            sleeve.position=elbow;
            sleeve.rotation=Quaternion.FromToRotation(hand.position-elbow,wrist-elbow)*sleeve.rotation;
            hand.position=wrist;
            var axis=(index.position+little.position)*.5f-wrist;
            var knuckles=Quaternion.LookRotation(axis,index.position-little.position);
            hand.rotation=facing*Quaternion.Inverse(knuckles)*hand.rotation;
            for(int j=0;j<5;j++)
            for(int k=0;k<(j==4?2:3);k++)
            {
                Transform t=fingers[j,k];
                if(palm.shaft)
                {
                    StaffPath.Wrap(t,fingerBind[j,k],facing,j,k,side);
                    continue;
                }
                if(k==0 && palm.spread>0)
                    t.rotation=Quaternion.AngleAxis((j==4?-8:(j-1.42f)*6.8f)*palm.spread,facing*Vector3.right)*t.rotation;
                float curl=j==4 ? (k==0?69:-21)*Max(0,palm.thumb):j==0 && palm.point?0:(k==0?17:k==1?52:46)*palm.flex;
                t.rotation=Quaternion.AngleAxis(-side*curl*blend,facing*Vector3.up)*t.rotation;
            }
            if(blend<1){arm.Blend(upper,blend);cuff.Blend(sleeve,blend);knucklesAtRest.Blend(hand,blend);}
        }
    }

    // Keep only the authored skeleton in the transition buffer. The grip, clothing,
    // face and procedural IK are applied afterwards and never feed the next sample.
    sealed class Gait
    {
        readonly Transform[] bones;
        internal readonly struct Joint
        {
            readonly Vector3 pos;
            readonly Quaternion rotation;
            public Joint(Transform t){pos=t.localPosition;rotation=t.localRotation;}
            public void Blend(Transform t,float weight)
            {
                t.localPosition=Vector3.Lerp(pos,t.localPosition,weight);
                t.localRotation=Quaternion.Slerp(rotation,t.localRotation,weight);
            }
        }
        readonly Joint[] start,previous,rest;
        AnimationClip last;
        bool stopped,hasRest,tracking,airborne;
        float progress=1,yaw,head,shoulders,chest,hips,tilt;
        float step=1,startHeading,stepAngle,airTime,brake,footfall;
        V at;
        float stride;
        int placement;
        public float Twist {get;private set;}
        public float Head=>Full(head,.94f,75);
        public float Chest=>Full(chest,.43f,36);
        public float Shoulders=>Full(shoulders,.61f,54);
        public float Hips=>Full(hips,.16f,16);
        public float Pitch=>tilt;
        public float Brake=>brake;
        public float Landing=>footfall;
        public Vector3 Travel {get;private set;}
        public bool Reset {get;private set;}
        public bool Stepping=>step<1;
        PoseMotion cfg;
        PerformanceStyle style;
        float Full(float angle,float portion,float limit)=>Clamp(DeltaAngle(yaw,angle)*portion,-limit,limit);

        public Gait(GameObject actor)
        {
            bones=actor.Part("Hip").GetComponentsInChildren<Transform>(true);
            start=new Joint[bones.Length];previous=new Joint[bones.Length];rest=new Joint[bones.Length];
        }

        public float FootHeading(int side,out float lift)
        {
            bool lead=side*stepAngle>0;
            float u=lead?Clamp01(step*2):Clamp01(step*2-1);
            lift=Stepping?.079f*Sin(PI*u)*style.bounce:0;
            return Stepping?startHeading+stepAngle*SmoothStep(0,1,u):yaw;
        }

        public float Follow(PlayerState p,PoseMotion settings,float dt)
        {
            cfg=settings;
            style=settings.styles[p.record.skin];
            bool fixedPose=p.Seated || !p.Alive || p.pose==Pose.Dress || p.pose==Pose.Pull ||
                p.pose==Pose.Stand || p.pose==Pose.Sit || p.liftHold>0;
            var displacement=p.p-at;
            bool moving=p.speed>cfg.stop_m_s || !p.grounded;
            Reset=!last || displacement.Sqr>4 || p.placement!=placement;
            placement=p.placement;
            if(Reset)
            {
                head=shoulders=chest=hips=yaw=p.yaw;
                tilt=p.pitch;step=1;tracking=false;
                Travel=Vector3.zero;airTime=brake=footfall=0;
                last=null;
            }
            else
            {
                if(Abs(p.stride-stride)>.00001f && moving && displacement.Flat.Sqr>.000001f)
                {
                    var path=displacement.Flat.Unit.U()*Sign(p.stride-stride);
                    float k=1-Exp(-dt*3.4f/cfg.transition_s.reverse);
                    if(Travel.sqrMagnitude<.25f)Travel=path;
                    else
                    {
                        float rotation=Vector3.SignedAngle(Travel,path,Vector3.up);
                        Travel=Quaternion.AngleAxis(rotation*k,Vector3.up)*Travel;
                    }
                }
                brake=MoveTowards(brake,moving?0:1,dt/cfg.transition_s.brake);
            }
            if(fixedPose)
            {
                yaw=p.Seated?p.seatYaw:p.yaw;
                step=1;tracking=false;
            }
            else if(moving)
            {
                step=1;tracking=true;
                yaw=MoveTowardsAngle(yaw,p.yaw,Min(cfg.maxTurn_deg_s*1.52f*dt,Abs(DeltaAngle(yaw,p.yaw))*(1-Exp(-dt*23))));
            }
            else
            {
                float delta=DeltaAngle(yaw,p.yaw);
                if(Abs(delta)>=cfg.turn_deg)tracking=true;
                if(!Stepping && tracking)
                {
                    if(Abs(delta)<1){tracking=false;yaw=p.yaw;}
                    else {startHeading=yaw;stepAngle=Clamp(delta,-90,90);step=0;}
                }
                if(Stepping)
                {
                    float duration=Max(Abs(stepAngle)/cfg.maxTurn_deg_s,cfg.transition_s.step*style.hesitate);
                    step=Min(1,step+dt/duration);
                    yaw=startHeading+stepAngle*SmoothStep(0,1,Clamp01((step-.1f)/.8f));
                }
            }
            var lag=cfg.sight_s;
            float rate=dt/style.hesitate;
            float FollowAngle(float a,float tau)=>LerpAngle(a,p.yaw,1-Exp(-rate/tau));
            head=FollowAngle(head,lag.head);
            shoulders=FollowAngle(shoulders,lag.shoulders);
            chest=FollowAngle(chest,lag.chest);
            hips=FollowAngle(hips,lag.hips);
            tilt=Lerp(tilt,p.pitch,1-Exp(-rate/lag.head));
            Twist=p.Seated?0:Clamp(DeltaAngle(yaw,p.yaw),-70,70);
            if(!p.grounded)airTime+=dt;
            footfall=MoveTowards(footfall,0,dt/.21f);
            if(airborne && p.grounded)
            {
                footfall=Clamp01(airTime/.46f);
                airTime=0;
            }
            airborne=!p.grounded;
            at=p.p;stride=p.stride;
            return yaw;
        }
        public void Sample(GameObject model,AnimationClip clip,float t,bool still,float dt)
        {
            if(last!=clip || stopped!=still)
            {
                progress=last?0:1;
                Array.Copy(previous,start,bones.Length);
                last=clip;stopped=still;
            }
            // The imported crouch is a walking loop. Average opposing phases once
            // for a centred, stationary squat instead of freezing a raised boot.
            if(still && !hasRest)
            {
                clip.SampleAnimation(model,0);
                for(int i=0;i<bones.Length;i++)rest[i]=new Joint(bones[i]);
                clip.SampleAnimation(model,.5f*clip.length);
                for(int i=0;i<bones.Length;i++)
                {
                    rest[i].Blend(bones[i],.5f);
                    rest[i]=new Joint(bones[i]);
                }
                hasRest=true;
            }
            if(!still)clip.SampleAnimation(model,t);
            var times=cfg.transition_s;
            progress=Min(1,progress+dt/(still?times.crouch:airborne?times.jump:brake>0?times.brake:times.move));
            float blend=SmoothStep(0,1,progress);
            for(int i=0;i<bones.Length;i++)
            {
                if(still)rest[i].Blend(bones[i],0);
                if(progress<1)start[i].Blend(bones[i],blend);
                previous[i]=new Joint(bones[i]);
            }
        }
    }

    sealed class Rig
    {
        public readonly GameObject model;
        public readonly StairPose stair;
        public readonly Gait gait;
        public readonly Transform head,chest,jaw,frame,eyeL,eyeR,strapL,strapR,bag,hood,lift;
        public readonly Limb left,right;
        public readonly Transform[] legs;
        public readonly Equipment gear;
        public int tint=-1,skin=-1;
        public GameObject decoration,radio;
        public Costume suit;
        public float radioTime;
        public readonly SkinnedMeshRenderer[] original;
        readonly ExpressionInk mouth;
        public float blink,delay,keep,wait;
        public int speaker,following;
        public Vector2 look,swing;
        public float lastYaw;
        public readonly System.Random random;
        readonly List<(SkinnedMeshRenderer skin,int index,string shape)> expressions=
            new List<(SkinnedMeshRenderer,int,string)>();
        public Rig(WorldView view,GameObject actor,ArtBank art,int id)
        {
            model=actor;
            gait=new Gait(actor);
            stair=new StairPose(actor);
            head=model.Part("Head");chest=model.Part("Chest");jaw=model.Part("Jaw");bag=model.Part("Bag");
            eyeL=model.Part("EyeL");eyeR=model.Part("EyeR");hood=model.Part("Hood");lift=model.Part("Goggles");
            strapL=model.Part("StrapL");strapR=model.Part("StrapR");
            left=new Limb(actor,-1);right=new Limb(actor,1);
            legs=new[]{model.Part("ThighL"),model.Part("ThighR"),model.Part("ShinL"),model.Part("ShinR")};
            frame=new GameObject("Хват").transform;frame.SetParent(model.transform,false);
            gear=new Equipment(view,art,frame,false);
            original=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            mouth=view.DrawSmile(original);
            foreach(var renderer in original)
            {
                if(renderer.forceRenderingOff)continue;
                var mesh=renderer.sharedMesh;
                for(int k=0;k<mesh.blendShapeCount;k++)
                {
                    var n=mesh.GetBlendShapeName(k);
                    expressions.Add((renderer,k,n.Substring(n.LastIndexOf('.')+1)));
                }
            }
            random=new System.Random(4813+id);
            delay=1.35f+(float)random.NextDouble()*2;
        }
        public Vector2 speech;
        public float laugh,yawn;
        public void Expression(float dt,float spoken,float pain,float laugh,float yawn)
        {
            this.laugh=laugh;this.yawn=yawn;
            delay-=dt;
            if(delay<=0)
            {
                blink=.154f;delay=2.1f+(float)random.NextDouble()*3.2f;
            }
            blink=Max(0,blink-dt);
            float shut=Sin(PI*blink/.154f);
            mouth?.Set(spoken,pain,laugh,yawn,speech.y);
            foreach(var (sk,i,n) in expressions)
            {
                float value=n switch {
                    "BlinkL" or "BlinkR"=>shut,
                    "Squint"=>Max(pain,laugh*.75f),
                    _=>0
                };
                sk.SetBlendShapeWeight(i,Clamp01(value)*100);
            }
        }
    }

    public sealed partial class WorldView
    {
        readonly Dictionary<int,Rig> rigs=new Dictionary<int,Rig>();
        partial void PoseBody(PlayerState p,GameObject actor,float dt)
        {
            var rig=rigs[p.Id];
            int dye=p.record.team*10+p.record.skin;
            if(rig.tint!=dye)
            {
                Dress(actor,p.record.team,p.record.skin);
                rig.tint=dye;
            }
            Outfit(p,rig);
            var stage=rig.gait;
            var action=Performance(p.Id);
            var delivery=action.sample;
            var style=rules.motion.styles[p.record.skin];
            bool posed=p.Seated || p.pose==Pose.Sit || p.pose==Pose.Stand || p.pose==Pose.Dead || p.pose==Pose.Dress || p.pose==Pose.Pull;
            float hip=posed?0:stage.Hips+.31f*delivery.Twist;
            var pelvis=rig.stair.Hip;
            if(!posed)
            {
                float phase=2*PI*p.stride;
                float landing=Sin(PI*stage.Landing);
                float pace=Abs(p.motion);
                float sway=Sin(phase)*pace*(style.sway-1)*.025f;
                float weight=Cos(phase)*pace*.026f*style.sway*(1-.49f*p.low);
                float bob=Sin(2*phase)*pace*(style.bounce-1)*.057f;
                pelvis.position+=actor.transform.right*(sway+weight)+Vector3.up*(bob-.083f*landing);
                pelvis.position+=actor.transform.TransformVector(delivery.weight)*(1-.42f*pace);
                pelvis.rotation=Quaternion.AngleAxis(delivery.Bank*.18f,actor.transform.forward)*
                    Quaternion.AngleAxis(hip,Vector3.up)*pelvis.rotation;
                rig.stair.Place(p,stage,layout.stairs,Factory?app.Sim.map:null,rules.motion,dt);
            }
            float emote=HoldPose.Arch(p.Phase,0,.19f,.8f,1);
            float laugh=p.pose==Pose.Laugh?emote*(.61f+.39f*Sin(p.poseTime*21)):0;
            float yawn=p.pose==Pose.Yawn?emote:0;
            Vector2 shape=p.Alive?app.Articulation(p.Id,dt):Vector2.zero;
            rig.speech=Vector2.Lerp(rig.speech,shape,1-Exp(-dt*(shape.x>rig.speech.x?39:24)));
            rig.Expression(dt,rig.speech.x,p.hurt*2,laugh,yawn);
            float turn=V.Wrap(p.yaw-rig.lastYaw)/Max(.001f,dt);
            rig.lastYaw=p.yaw;
            rig.swing=Vector2.Lerp(rig.swing,new Vector2(Clamp(turn,-156,156)*.058f,
                Clamp(p.velocityY,-7,7))+action.recoil,1-Exp(-dt*9.1f));
            float gait=Sin(p.stride*2*PI)*p.motion;
            if(rig.bag)rig.bag.localRotation*=Quaternion.Euler(gait*7-rig.swing.y,rig.swing.x,0);
            if(rig.hood)rig.hood.localRotation*=Quaternion.Euler(-gait*.8f,0,-rig.swing.x*.16f);
            if(rig.strapL)rig.strapL.localRotation*=Quaternion.Euler(-2*gait,0,rig.swing.x*.21f);
            if(rig.strapR)rig.strapR.localRotation*=Quaternion.Euler(2*gait,0,rig.swing.x*.21f);

            var basis=actor.transform;
            float twist=rig.gait.Twist;
            float upper=stage.Chest*(p.Seated?.61f:1)+delivery.Twist;
            float inhale=Sin(2*PI*elapsed*style.breaths_hz+1.23f*p.Id)*(1-p.motion)*style.bounce;
            float lean=posed?0:style.forward_deg*(.44f+p.motion*.56f)+
                .58f*inhale+3.1f*Sin(PI*stage.Landing)-2f*Sin(PI*stage.Brake)+delivery.Bend;
            if(rig.chest)
            {
                rig.chest.rotation=Quaternion.AngleAxis(upper-hip,Vector3.up)*rig.chest.rotation;
                rig.chest.rotation=Quaternion.AngleAxis(delivery.Bank*.82f,basis.forward)*
                    Quaternion.AngleAxis(lean,basis.right)*rig.chest.rotation;
                var lead=Quaternion.AngleAxis((stage.Shoulders-stage.Chest)*.69f,Vector3.up);
                void Lead(Transform shoulder)
                {
                    if(!shoulder)return;
                    shoulder.position=rig.chest.position+lead*(shoulder.position-rig.chest.position);
                    shoulder.rotation=lead*shoulder.rotation;
                }
                Lead(rig.left.upper);Lead(rig.right.upper);
            }
            float yaw=stage.Head-upper;
            float pitch=Clamp(-stage.Pitch*.57f,-36,43)-HoldPose.Tilt(p)*.58f-17*yawn-8*laugh-lean*.74f;
            if(rig.head)
                rig.head.rotation=basis.rotation*Quaternion.Euler(pitch,yaw,5*laugh+.68f*inhale-.7f*delivery.Bank)*
                    Quaternion.Inverse(basis.rotation)*rig.head.rotation;
            Look(p,rig,pitch,DeltaAngle(basis.eulerAngles.y+stage.Head,p.yaw),dt);

            float sit=p.Seated?.39f:0;
            rig.frame.localPosition=Vector3.up*(rules.player.body_m[3]-.394f*p.low-sit);
            rig.frame.localRotation=Quaternion.Euler(0,twist,0);
            var pose=rig.gear.pose;
            pose.Build(p,rules,false,0,0,1.77f,rig.frame.InverseTransformPoint(p.aimTarget.U()),delivery);
            if(p.pose==Pose.Pour && p.poseArg==p.Id)
            {
                float raise=HoldPose.Arch(p.poseTime,.184f,.573f,1.036f,1.294f);
                rig.right.upper.position+=basis.TransformVector(new Vector3(.016f,.155f,.03f))*raise;
                rig.head.position+=basis.TransformVector(new Vector3(-.1f,-.104f,.047f))*raise;
            }
            if(pose.show && pose.right.visible && p.pose!=Pose.Toss && (p.pose!=Pose.Pour || p.poseArg==p.Id))
            {
                var shoulder=rig.frame.InverseTransformPoint(rig.right.upper.position);
                if(pose.item?.Staff==true)
                    StaffPath.Fit(rig,pose,shoulder,p.p.y-rig.frame.position.y,delivery.Aim);
                else
                {
                    var palm=pose.right;
                    var offset=palm.pos-palm.rot*Vector3.forward*.061f-shoulder;
                    var correction=Vector3.ClampMagnitude(offset,.453f)-offset;
                    pose.pos+=correction;pose.right.pos+=correction;
                    if(pose.left.visible)pose.left.pos+=correction;
                }
            }
            Emote(p,pose,emote);
            if(p.pose==Pose.Toss && p.poseArg==0)
            {
                float push=Sin(PI*p.Phase);
                pose.right=new Palm(new Vector3(.21f,-.35f+.22f*push,.35f+.17f*push),Quaternion.Euler(-26,-13,2),.2f);
                if(p.visual?.Special==true)pose.left=new Palm(new Vector3(-.21f,-.35f+.22f*push,.35f+.17f*push),Quaternion.Euler(-26,13,2),.2f);
            }
            AdjustBody(p,rig,pose,dt);
            MagicGrasp(p,pose,rig.frame);
            rig.gear.Display(dt);
            var guide=pose.show && pose.item?.Staff==true?SmoothStep(0,1,delivery.guide.x*3.1f):1;
            bool station=p.pose is Pose.Hammer or Pose.Press;
            rig.left.Solve(pose.left,rig.frame,guide,0,station);
            float drive=pose.show && pose.item?.Staff==true?StaffPath.Lead(pose.rot*Vector3.up,delivery.Aim):0;
            rig.right.Solve(pose.right,rig.frame,1,drive,station);
            CostumeFrame(rig,p,pose,dt);
        }
        static void Emote(PlayerState p,HoldPose pose,float strength)
        {
            if(!p.Emoting)return;
            float t=p.poseTime;
            Vector3 pos=new Vector3(.29f,-.51f,.217f);
            switch(p.pose)
            {
                case Pose.Wave:
                    pose.right=p.Seated?
                        new Palm(Vector3.Lerp(pos,new Vector3(.26f,-.062f,.363f+.068f*Sin(11*t)),strength),
                            Quaternion.Euler(-54,8,-76-13*Sin(11*t)),.32f+.29f*Sin(11*t),.22f):
                        new Palm(Vector3.Lerp(pos,new Vector3(.372f+.125f*Sin(11*t),.072f,.208f),strength),
                            Quaternion.Euler(-68,16,Sin(t*11)*33-47),.09f,.19f);
                    break;
                case Pose.Laugh:
                    pose.right=new Palm(Vector3.Lerp(pos,new Vector3(.119f,-.438f+.04f*Sin(21*t),.215f),strength),Quaternion.Euler(8,-67,-12),.34f,.67f);
                    pose.left=new Palm(Vector3.Lerp(new Vector3(-.3f,-.49f,.2f),new Vector3(-.094f,-.29f,.22f),strength),Quaternion.Euler(-6,61,-5),.26f,.57f);
                    break;
                case Pose.Yawn:
                    pose.right=new Palm(Vector3.Lerp(pos,new Vector3(.032f,-.089f,.327f),strength),Quaternion.Euler(-27,-58,17),.47f,.27f);
                    break;
                case Pose.Cheer:
                    for(int i=-1;i<=1;i+=2)
                    {
                        var v=Vector3.Lerp(new Vector3(.28f*i,-.49f,.12f),new Vector3(.338f*i,.126f+.07f*Sin(t*11)*(p.Seated?i:1),.116f),strength);
                        var a=new Palm(v,Quaternion.Euler(-71,12*i,33*i),1,.91f);
                        if(i==1)pose.right=a;else pose.left=a;
                    }
                    break;
            }
        }

        void Look(PlayerState p,Rig rig,float headPitch,float headYaw,float dt)
        {
            if(!rig.eyeL || !rig.eyeR)return;
            V from=p.Eye(rules),axis=p.Look;
            V item=default;
            float accuracy=.955f;
            void Interest(V point,string zone="")
            {
                V d=point-from;
                if(d.Sqr>64 || d.Sqr<.052f)return;
                float dot=V.Dot(axis,d.Unit);
                if(dot>accuracy && app.Sim.map.Visible(from,point,zone)) {accuracy=dot;item=point;}
            }
            foreach(var d in app.Sim.Drops)Interest(d.p);
            if(!Factory)LookAtShop(p,Interest);
            else if(idol && idol.gameObject.activeSelf)Interest(idol.position.Sim()+V.Up*.31f,"Heap");
            PlayerState face=null,talking=null;
            float best=.946f,voice=.946f;
            bool retained=false;
            foreach(var q in world.players)
            {
                if(q==p || !q.connected || !q.Alive)continue;
                V d=q.Eye(rules)-from;
                if(d.Sqr>100)continue;
                if(q.Held!=null && d.Sqr<72 && rigs.TryGetValue(q.Id,out var other) &&
                   other.gear.piece is ItemView carried && carried.root && carried.root.activeInHierarchy)
                    Interest(carried.T.TransformPoint(0,carried.item.Staff?.443f:.114f,0).Sim());
                float angle=V.Dot(d.Unit,axis);
                if(angle<.946f || !app.Sim.map.Visible(from,q.Eye(rules)))continue;
                if(angle>best){face=q;best=angle;}
                if(q.Id==rig.following)retained=true;
                if(q.speaking && angle>voice){voice=angle;talking=q;}
            }
            if(!retained){rig.following=0;rig.keep=0;}
            int next=talking?.Id??0;
            if(next!=rig.speaker)
            {
                if(next==0 && retained)rig.keep=1+(float)rig.random.NextDouble()*2;
                if(next!=0)
                {
                    rig.wait=rig.keep>0?.2f+.3f*(float)rig.random.NextDouble():0;
                    rig.keep=0;
                }
                rig.speaker=next;
            }
            rig.wait=Max(0,rig.wait-dt);rig.keep=Max(0,rig.keep-dt);
            if(talking!=null && rig.wait<=0)rig.following=next;
            else if(rig.keep<=0 && rig.wait<=0)rig.following=0;
            if(rig.following!=0)face=world.Player(rig.following);
            V desired=p.front && p==me?(eye.transform.position.Sim()-from).Unit:axis;
            if(face!=null)desired=(face.Eye(rules)-from).Unit;
            bool exact=accuracy>.955f && (face==null || accuracy>.9988f && accuracy>best);
            if(exact)desired=(item-from).Unit;
            Vector2 angles=new Vector2(Clamp(V.Wrap(desired.Heading-p.yaw+headYaw),-21,21),
                Clamp(-desired.Pitch-headPitch,-15,17));
#if ABYSS_QA
            if(p==me){focusTarget=exact?-1:face?.Id??0;requested=angles;}
#endif
            rig.look=Vector2.Lerp(rig.look,angles,1-Exp(-dt/rules.motion.sight_s.eyes));
            Quaternion gaze=rig.model.transform.rotation*Quaternion.Euler(rig.look.y,rig.look.x,0)*Quaternion.Inverse(rig.model.transform.rotation);
            rig.eyeL.rotation=gaze*rig.eyeL.rotation;
            rig.eyeR.rotation=gaze*rig.eyeR.rotation;
        }

        partial void LookAtShop(PlayerState p,Action<V,string> visit);
        partial void AdjustBody(PlayerState p,Rig rig,HoldPose pose,float dt);
        partial void Outfit(PlayerState p,Rig rig);
        void ClearRig()
        {
            if(close)close.SetActive(false);
            localTint=-1;shown=false;
            dropped.Clear();rigs.Clear();casts.Clear();
        }
    }
}
