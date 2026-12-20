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
        readonly int side;
        public Limb(GameObject body,int s)
        {
            side=s;
            string suffix=s==1?"R":"L";
            upper=body.Part("Arm"+suffix);sleeve=body.Part("Sleeve"+suffix);hand=body.Part("Hand"+suffix);
            int digit=0;
            foreach(string k in new[]{"Index","Middle","Ring","Little","Thumb"})
            {
                for(int i=0;i<(digit==4?2:3);i++)fingers[digit,i]=body.Part(k+"."+suffix+i);
                digit++;
            }
            index=fingers[0,0];little=fingers[3,0];
        }
        public void Solve(Palm palm,Transform frame)
        {
            if(!palm.visible || !upper || !sleeve || !hand)return;
            Vector3 end=frame.TransformPoint(palm.pos);
            Quaternion facing=frame.rotation*palm.rot;
            Vector3 a=upper.position,b=sleeve.position,c=hand.position;
            float l=Vector3.Distance(a,b),m=Vector3.Distance(b,c);
            Vector3 wrist=end-facing*Vector3.forward*.061f;
            Vector3 direction=wrist-a;
            float distance=direction.magnitude;
            direction=distance>.0001f?direction/distance:frame.forward;
            float stretch=Clamp(distance/(l+m),1,1.235f);
            l*=stretch;m*=stretch;
            float reach=Clamp(distance,Abs(l-m)+.01f,l+m-.0005f);
            wrist=a+direction*reach;
            float advance=(l*l-m*m+reach*reach)/(2*reach);
            var pole=frame.TransformDirection(new Vector3(side*.71f,-.79f,-.52f));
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
                float curl=j==4 ? (k==0?22:-18)*Max(0,palm.thumb):j==0 && palm.point?0:(k==0?18:k==1?47:38)*palm.flex;
                t.rotation=Quaternion.AngleAxis(-side*curl,facing*Vector3.up)*t.rotation;
            }
        }
    }

    sealed class Rig
    {
        public readonly GameObject model;
        public readonly Transform head,chest,jaw,frame,eyeL,eyeR,strapL,strapR,bag,hood,lift;
        public readonly Limb left,right;
        public readonly Transform[] legs;
        public readonly Equipment gear;
        public int tint=-1,skin=-1;
        public GameObject decoration,radio;
        public Costume suit;
        public float radioTime;
        public readonly SkinnedMeshRenderer[] original;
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
            head=model.Part("Head");chest=model.Part("Chest");jaw=model.Part("Jaw");bag=model.Part("Bag");
            eyeL=model.Part("EyeL");eyeR=model.Part("EyeR");hood=model.Part("Hood");lift=model.Part("Goggles");
            strapL=model.Part("StrapL");strapR=model.Part("StrapR");
            left=new Limb(actor,-1);right=new Limb(actor,1);
            legs=new[]{model.Part("ThighL"),model.Part("ThighR"),model.Part("ShinL"),model.Part("ShinR")};
            frame=new GameObject("Хват").transform;frame.SetParent(model.transform,false);
            gear=new Equipment(view,art,frame,false);
            original=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach(var renderer in original)
            {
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
        public void Expression(float dt,float spoken,float pain,float laugh,float yawn)
        {
            delay-=dt;
            if(delay<=0)
            {
                blink=.154f;delay=2.1f+(float)random.NextDouble()*3.2f;
            }
            blink=Max(0,blink-dt);
            float shut=Sin(PI*blink/.154f);
            float opening=Max(spoken,Max(yawn,laugh));
            foreach(var (sk,i,n) in expressions)
            {
                float value=n switch {
                    "BlinkL" or "BlinkR"=>shut,
                    "Squint"=>Max(pain,laugh*.75f),
                    "JawOpen"=>opening,
                    "Sad"=>pain*.96f,
                    "SmileL" or "SmileR"=>laugh,
                    "Round"=>yawn,
                    "Wide"=>laugh*.6f,_=>0
                };
                sk.SetBlendShapeWeight(i,Clamp01(value)*100);
            }
            if(jaw)jaw.localRotation*=Quaternion.Euler(12*opening,0,0);
        }
    }

    public sealed partial class WorldView
    {
        readonly Dictionary<int,Rig> rigs=new Dictionary<int,Rig>();
        partial void PoseBody(PlayerState p,GameObject actor,float dt)
        {
            if(!rigs.TryGetValue(p.Id,out var rig)) rigs[p.Id]=rig=new Rig(this,actor,art,p.Id);
            int dye=p.record.team*10+p.record.skin;
            if(rig.tint!=dye)
            {
                Dress(actor,p.record.team,p.record.skin);
                rig.tint=dye;
            }
            Outfit(p,rig);
            float emote=HoldPose.Arch(p.Phase,0,.19f,.8f,1);
            float laugh=p.pose==Pose.Laugh?emote*(.61f+.39f*Sin(p.poseTime*21)):0;
            float yawn=p.pose==Pose.Yawn?emote:0;
            float speaking=p.speaking?.35f+.29f*Sin(elapsed*29):0;
            rig.Expression(dt,speaking,p.hurt*2,laugh,yawn);
            float turn=V.Wrap(p.yaw-rig.lastYaw)/Max(.001f,dt);
            rig.lastYaw=p.yaw;
            rig.swing=Vector2.Lerp(rig.swing,new Vector2(Clamp(turn,-156,156)*.058f,
                Clamp(p.velocityY,-7,7)),1-Exp(-dt*9.1f));
            float gait=Sin(p.stride*2*PI)*p.motion;
            if(rig.bag)rig.bag.localRotation*=Quaternion.Euler(gait*7-rig.swing.y,rig.swing.x,0);
            if(rig.hood)rig.hood.localRotation*=Quaternion.Euler(-gait*.8f,0,-rig.swing.x*.16f);
            if(rig.strapL)rig.strapL.localRotation*=Quaternion.Euler(-2*gait,0,rig.swing.x*.21f);
            if(rig.strapR)rig.strapR.localRotation*=Quaternion.Euler(2*gait,0,rig.swing.x*.21f);

            var basis=actor.transform;
            float yaw=p.Seated?V.Wrap(p.yaw-p.seatYaw):0;
            float pitch=Clamp(-p.pitch*.57f,-36,43)-HoldPose.Tilt(p)*.58f-17*yawn-8*laugh;
            if(p.pose==Pose.Pour && p.poseArg!=p.Id)pitch=-13;
            if(rig.head)
                rig.head.rotation=basis.rotation*Quaternion.Euler(pitch,.89f*yaw,5*laugh)*
                    Quaternion.Inverse(basis.rotation)*rig.head.rotation;
            Look(p,rig,pitch,yaw,dt);

            float sit=p.Seated?.39f:0;
            rig.frame.localPosition=Vector3.up*(rules.player.body_m[3]-.394f*p.low-sit);
            rig.frame.localRotation=Quaternion.identity;
            var pose=rig.gear.pose;
            pose.Build(p,rules,false,0,0,1.77f,rig.frame.InverseTransformPoint(p.aimTarget.U()),rig.gear.kick);
            if(p.pose==Pose.Pour)
            {
                bool self=p.poseArg==p.Id;
                float raise=HoldPose.Arch(p.poseTime,.184f,.573f,1.036f,1.294f);
                rig.right.upper.position+=basis.TransformVector(self?new Vector3(.016f,.155f,.03f):new Vector3(-.032f,.13f,.176f))*raise;
                if(self)rig.head.position+=basis.TransformVector(new Vector3(-.1f,-.104f,.047f))*raise;
                else rig.head.position+=basis.TransformVector(new Vector3(-.045f,.004f,.064f))*raise;
            }
            if(pose.show && pose.right.visible && p.pose!=Pose.Toss)
            {
                var palm=pose.right;
                var shoulder=rig.frame.InverseTransformPoint(rig.right.upper.position);
                var offset=palm.pos-palm.rot*Vector3.forward*.061f-shoulder;
                var correction=Vector3.ClampMagnitude(offset,.453f)-offset;
                pose.pos+=correction;pose.right.pos+=correction;
                if(pose.left.visible)pose.left.pos+=correction;
            }
            Emote(p,pose,emote);
            if(p.pose==Pose.Toss && p.poseArg==0)
            {
                float push=Sin(PI*p.Phase);
                pose.right=new Palm(new Vector3(.21f,-.35f+.22f*push,.35f+.17f*push),Quaternion.Euler(-26,-13,2),.2f);
                if(p.visual?.Special==true)pose.left=new Palm(new Vector3(-.21f,-.35f+.22f*push,.35f+.17f*push),Quaternion.Euler(-26,13,2),.2f);
            }
            AdjustBody(p,rig,pose,dt);
            rig.gear.Display(dt);
            rig.left.Solve(pose.left,rig.frame);
            rig.right.Solve(pose.right,rig.frame);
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
            Vector2 angles=new Vector2(Clamp(V.Wrap(desired.Heading-p.yaw+headYaw*.11f),-21,21),
                Clamp(-desired.Pitch-headPitch,-15,17));
#if ABYSS_QA
            if(p==me){focusTarget=exact?-1:face?.Id??0;requested=angles;}
#endif
            rig.look=Vector2.Lerp(rig.look,angles,1-Exp(-dt*14));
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
            dropped.Clear();rigs.Clear();
        }
    }
}
