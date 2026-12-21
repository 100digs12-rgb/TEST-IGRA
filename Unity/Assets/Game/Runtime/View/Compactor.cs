using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        Transform pressBed,pusher,pinwheel,lever,handleLeft,handleRight,chute,pressCradle;
        readonly Transform[] decimalReels=new Transform[4];
        readonly Quaternion[] reelOrigin=new Quaternion[4];
        readonly float[] reelIndex=new float[4];
        Quaternion leverStart,pinionStart,pressFacing;
        float force,opening,ringDown,letGo,releaseYaw,releasePitch;
        Vector3 LeverPoint=>(handleLeft.position+handleRight.position)*.5f;

        void FitPress()
        {
            var obj=modules["Large"];
            pressFacing=Angle("Large");
            pressBed=obj.Part("Large.Bed");
            pusher=obj.Part("Large.Piston");
            pinwheel=obj.Part("Large.Pinion");
            lever=obj.Part("Large.Lever");
            handleLeft=obj.Part("Large.Lever.GripL");
            handleRight=obj.Part("Large.Lever.GripR");
            chute=obj.Part("Large.Hopper");
            leverStart=lever.rotation;
            pinionStart=pinwheel.rotation;
            pressCradle=new GameObject("Pressure").transform;
            pressCradle.SetParent(room.transform,false);
            pressCradle.SetPositionAndRotation(pressBed.position,pressFacing);
            for(int j=0;j<4;j++)
            {
                var t=decimalReels[j]=obj.Part("Large.Board.Reel"+j);
                reelOrigin[j]=t.rotation;
                reelIndex[j]=0;
            }
            letGo=0;force=0;opening=layout.Press.Gap;ringDown=10;
            PreparePayout();
        }

        // Two shoulders of resistance, then a short acceleration into the stop.
        // The clutch takes the strain in the last few degrees of travel.
        static float PressStroke(float t)
        {
            return .087f*HoldPose.Ease(t,0,.37f)+.274f*HoldPose.Ease(t,.266f,.719f)+
                .639f*Pow(InverseLerp(.583f,1,t),1.53f);
        }
        void Recycling(float dt)
        {
            var job=world.press;
            float age=job.time;
            ringDown+=dt;
            var user=world.Player(job.operatorId);
            if(job.Used && user!=null && !job.success)
            {
                releaseYaw=user.yaw;releasePitch=user.pitch;letGo=1;
            }
            else if(job.success && user!=null)
            {
                float steer=Max(Abs(V.Wrap(user.yaw-releaseYaw)),Abs(user.pitch-releasePitch));
                float amount=Max(user.motion,HoldPose.Ease(steer,.317f,4.6f));
                if(user.pose!=Abyss.Core.Pose.Idle && user.pose!=Abyss.Core.Pose.Press)amount=1;
                letGo=Max(0,letGo-dt*amount*11.41f);
            }
            else letGo=0;
            bool filled=Inventory.press!=null;
            float close=rules.player.durations_s["Large"];
            var spec=layout.Press;
            float returned=HoldPose.Ease(age,close+.112f,close+rules.player.durations_s["return_press"]);
            force=job.Used?PressStroke(age/close)*(1-returned):0;
            var axis=pressFacing*Vector3.right;
            float teeth=Sin(force*PI*8)*force*(1-force);
            lever.rotation=Quaternion.AngleAxis(-(spec.Angle(force)-spec.Start),axis)*leverStart;
            pinwheel.rotation=Quaternion.AngleAxis(449*force+2.6f*teeth,pressFacing*Vector3.forward)*pinionStart;
            opening=Lerp(spec.Gap,.008f,force);
            pusher.position=pressBed.position+Vector3.up*opening;
            // Keep the paid sum in the window until the platen comes back.
            int factor=1000;
            for(int j=0;j<4;j++,factor/=10)
            {
                float roll=0;
                if(filled || job.Used)
                {
                    int digit=job.quote/factor%10+1;
                    float end=.267f+.064f*j;
                    float u=job.Used?1:InverseLerp(.02f,end,age);
                    float v=u*u*(3-2*u);
                    roll=digit+(1-v)*(-11-digit)+.087f*Sin(PI*InverseLerp(.873f,1,u));
                    if(job.success)roll=Lerp(digit,11,HoldPose.Ease(age,close+.496f+j*.031f,close+.737f+j*.031f));
                }
                else roll=MoveTowards(Repeat(reelIndex[j]+5.5f,11)-5.5f,0,dt*26);
                decimalReels[j].rotation=Quaternion.AngleAxis(-roll*(360f/11),axis)*reelOrigin[j];
                reelIndex[j]=roll;
            }
        }

        static Quaternion PlatenAngle(ToolFit fit)=>Quaternion.AngleAxis(fit.Pitch*Rad2Deg,Vector3.forward)*faceUp;
        static Vector3 PlatenSeat(ToolFit fit)=>new Vector3(fit.Mid,fit.Foot+.0005f,fit.Side);
        void OnPlaten(Item item)
        {
            var fit=Gauges(item);
            float scale=Min(1,opening/(fit.Thickness+.0005f));
            var piece=Put(item,(pressBed.position+pressFacing*PlatenSeat(fit)).Sim(),"Large",pressFacing*PlatenAngle(fit));
            var thing=piece.T;
            if(thing.parent!=pressCradle)thing.SetParent(pressCradle,false);
            // Squash in the plane normal only. The crest and ferrule stay seated.
            pressCradle.localScale=new Vector3(1,scale,1);
            thing.localPosition=PlatenSeat(fit);
            thing.localRotation=PlatenAngle(fit);
            thing.localScale=Vector3.one;
            if(scale>.17f)FocusAt(thing.TransformPoint(0,.61f,0).Sim(),"Large");
        }

        bool ReleasingPress(PlayerState p)=>!Factory && letGo>0 && world.press.success &&
            world.press.operatorId==p.Id && p.pose==Abyss.Core.Pose.Idle;

        void PressHands(PlayerState player,HoldPose pose,Transform basis)
        {
            var axis=pressFacing*Vector3.right;
            var over=pressFacing*Vector3.forward-Vector3.up*(.14f+force*.44f);
            float weight=pose.first?1:HoldPose.Ease(player.poseTime,0,.175f);
            var left=CylinderGrip(basis,handleLeft.position,axis,over,-1,.036f);
            var right=CylinderGrip(basis,handleRight.position,-axis,over,1,.036f);
            pose.left=CatchHandle(HoldPose.Rest(-1,0,0),left,weight);
            pose.right=CatchHandle(HoldPose.Rest(1,0,0),right,weight);
            if(ReleasingPress(player))
            {
                float open=HoldPose.Ease(ringDown,.021f,.211f);
                var pullBack=Quaternion.Inverse(basis.rotation)*pressFacing;
                for(int s=-1;s<=1;s+=2)
                {
                    var palm=s==-1?left:right;
                    palm.pos+=pullBack*new Vector3(.089f*s*open,.067f*Sin(open*PI)-.493f*open*open,-.237f*open);
                    palm.flex=1-.724f*open;palm.thumb=1-.887f*open;
                    palm.shaft=open<.28f;
                    if(s<0)pose.left=palm;else pose.right=palm;
                }
            }
        }

        void PressBody(Rig rig,float weight)
        {
            float down=force;
            float pull=Clamp01(.72f*force+.28f*HoldPose.Ease(force,.113f,.471f));
            float lockUp=Sin(PI*pull);
            var lean=new Vector3(-.031f*lockUp,.067f-.215f*down-.023f*lockUp,.139f-.102f*lockUp-.018f*down);
            var roll=pressFacing*Quaternion.Euler(7+7*lockUp+16*down,-3*lockUp,4*lockUp)*Quaternion.Inverse(pressFacing);
            rig.chest.rotation=Quaternion.Slerp(Quaternion.identity,roll,weight)*rig.chest.rotation;
            rig.chest.position+=pressFacing*lean*weight;
            rig.head.rotation=Quaternion.AngleAxis(7*weight,pressFacing*Vector3.right)*rig.head.rotation;
            rig.head.position+=pressFacing*(new Vector3(-.041f,-.044f*down,-.092f+.031f*down)*weight);
            var brace=pressFacing*(new Vector3(0,.025f-.027f*down,.053f-.038f*pull)*weight);
            rig.right.upper.position+=brace;rig.left.upper.position+=brace;
        }
    }
}
