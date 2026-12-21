using System;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        void PlaceItem(PlayerState p,HoldPose pose,Transform space)
        {
            if(!pose.show || pose.item==null)return;
            bool deposit=p.pose==Pose.Insert;
            if(!deposit && p.pose!=Pose.Catch)return;
            float w=deposit?HoldPose.Ease(p.Phase,.005f,.92f):1-HoldPose.Ease(p.Phase,0,.92f);
            var dest=deposit?p.destination:p.from;
            bool socket=deposit && pose.item.kind==Kind.Soul && panelLife!=null;
            bool scrap=p.poseArg==-1 && pose.item.Staff && !Factory;
            var fit=scrap?Gauges(pose.item):default;
            if(scrap)dest=(pressBed.position+pressFacing*PlatenSeat(fit)).Sim();
            Vector3 end=space.InverseTransformPoint(socket?panelLife.socket.position:dest.U());
            Quaternion angle=scrap?Quaternion.Inverse(space.rotation)*pressFacing*PlatenAngle(fit):pose.rot;
            float worldScale=pose.first?1/CameraScale:1;
            bool loose=!deposit && !scrap && p.catchAxis.Sqr>.9f && p.catchAhead.Sqr>.9f;
            if(loose)
            {
                angle=Quaternion.Inverse(space.rotation)*Quaternion.LookRotation(p.catchAhead.U(),p.catchAxis.U());
                end-=angle*Vector3.up*(Simulation.ItemPivot(pose.item)*worldScale);
            }
            if(deposit && Factory && pose.item.kind==Kind.Toy)
                // ItemView already rotates its mesh by 180 degrees to face its carrier.
                angle=Quaternion.Inverse(space.rotation)*Quaternion.Euler(0,floor.frame*90,0);
            if(deposit && !scrap && !Factory && !pose.item.Special)
                angle=Quaternion.Inverse(space.rotation)*Angle(pose.item.kind==Kind.Relic?"Relics":"Stores");
            Vector3 offset=Vector3.Lerp(pose.pos,end,w)-pose.pos;
            offset.y+=.087f*Sin(w*PI);
            pose.pos+=offset;
            pose.rot=Quaternion.Slerp(pose.rot,angle,w);
            float max=pose.first?.843f:.526f;
            void Move(ref Palm palm,float side)
            {
                if(!palm.visible)return;
                palm.pos=Vector3.ClampMagnitude(palm.pos+offset,max);
                if(socket)
                {
                    float release=HoldPose.Ease(p.Phase,.673f,.98f);
                    var center=Vector3.ClampMagnitude(pose.pos,pose.first?.76f:.481f);
                    var hold=center+new Vector3(side*(.141f+.127f*release),-.057f-.103f*release,-.037f-.135f*release);
                    palm.pos=Vector3.Lerp(palm.pos,hold,w);
                    palm.rot=Quaternion.Slerp(palm.rot,Quaternion.Euler(-14,-18*side,22*side),w);
                }
                if(deposit && Factory && pose.item.kind==Kind.Toy)
                {
                    var release=HoldPose.Ease(p.Phase,.57f,1);
                    palm.pos.x+=side*(.138f*w+.16f*release);
                    palm.pos.y-=.31f*release;
                    palm.pos.z-=.167f*release;
                    palm.rot=Quaternion.Slerp(palm.rot,Quaternion.Euler(-14,-29*side,16*side),w);
                }
                palm.flex*=1-.88f*w;
                palm.thumb*=1-.88f*w;
            }
            Move(ref pose.left,-1);Move(ref pose.right,1);
            if(socket)pose.scale=Lerp(pose.scale,.72f*worldScale,w);
            else if(loose || scrap)pose.scale=Lerp(pose.scale,worldScale,w);
            else if(pose.first)pose.scale*=Lerp(1,worldScale,w);
            if(deposit && (socket?p.Phase>=SoulPass:w>=.998f))pose.show=false;
        }
        static Palm ReachTo(Transform basis,Vector3 where,int s,float grip,bool near,float length=.73f)
        {
            Vector3 direction=basis.InverseTransformPoint(where);
            if(near)direction=direction.normalized*length;
            else direction=Vector3.ClampMagnitude(direction,length);
            var point=direction+new Vector3(.052f*s,0,-.01f);
            return new Palm(point,Quaternion.Euler(-14,-18*s,-11*s),grip,Max(.2f,grip));
        }
        void StationHands(PlayerState p,HoldPose pose,Transform basis)
        {
            bool near=pose.first;
            float t=p.poseTime;
            if(p.pose==Pose.Dress)
            {
                float w=HoldPose.Arch(t,.089f,.682f,2.36f,2.89f);
                float sink=HoldPose.Arch(t,.749f,1.14f,2.1f,2.484f);
                for(int s=-1;s<=1;s+=2)
                {
                    var path=new Vector3(s*(.29f-.12f*sink),-.13f+.069f*Sin(t*12+s)+.043f*sink-(near?.668f:0)*V.Smooth((sink-.27f)/.72f),(near?.66f:.441f)-sink*.179f);
                    Palm hand=new Palm(path,Quaternion.Euler(-27+18*sink,-8*s,(-55+14*Cos(t*17))*s),.15f+.21f*(.5f+.5f*Cos(t*16)),.14f);
                    var rest=HoldPose.Rest(s,0,near?0:-.14f);
                    hand=Palm.Blend(rest,hand,w);
                    if(sink>.95f)hand.visible=false;
                    if(s<0)pose.left=hand;else pose.right=hand;
                }
                return;
            }
            if(p.liftHold>0)
            {
                float a=V.Smooth(p.liftHold/.234f);
                var key=keyCap.position+Vector3.forward*.035f;
                var hold=ReachTo(basis,key,1,.052f,near,near?.778f:.81f);
                hold.rot=Quaternion.Euler(-58,-17,-64);
                hold.pos+=new Vector3(.009f,-.051f,.012f);
                pose.right=Palm.Blend(HoldPose.Rest(1,0,0),hold,a);
                pose.right.point=true;
                return;
            }
            if(Factory)return;
            if(p.pose==Pose.Press || ReleasingPress(p) && ringDown<.212f && p.Held==null)PressHands(p,pose,basis);
            if(p.pose==Pose.Hammer)SmithHands(p,pose,basis);
        }
        partial void AdjustHands(PlayerState player,HoldPose pose,float dt)
        {
            PlaceItem(player,pose,close.transform);
            StationHands(player,pose,close.transform);
            RadioHands(player,null,pose,close.transform,dt);
            ModifyHands(player,pose,close.transform,dt);
        }
        partial void ModifyHands(PlayerState p,HoldPose pose,Transform basis,float dt);
        partial void AdjustBody(PlayerState player,Rig rig,HoldPose pose,float dt)
        {
            PlaceItem(player,pose,rig.frame);
            if(player.pose==Pose.Dress)
            {
                float swallowed=HoldPose.Arch(player.poseTime,.669f,1.18f,2.067f,2.51f);
                rig.model.transform.localScale=Vector3.one*Lerp(1,.23f,swallowed);
                rig.model.transform.position+=Vector3.up*(swallowed*1.1f);
                rig.model.transform.rotation*=Quaternion.Euler(13*swallowed,0,-17*swallowed);
            }
            else rig.model.transform.localScale=Vector3.one;
            if(player.pose==Pose.Hammer || player.pose==Pose.Press || player.liftHold>0)
            {
                bool smith=player.pose==Pose.Hammer;
                bool plant=player.liftHold>0;
                var dir=plant?layout.LiftButton:smith?anvilFace.position.Sim():LeverPoint.Sim();
                var turn=smith?Angle("Forge"):plant?Quaternion.Euler(0,(dir-player.p).Heading,0):pressFacing;
                float phase=plant?V.Smooth(player.liftHold/.224f):HoldPose.Arch(player.Phase,0,.097f,smith?.917f:.967f,1);
                rig.model.transform.rotation=Quaternion.Slerp(rig.model.transform.rotation,turn,phase);
                var lean=smith?new Vector3(0,-.031f,.201f):new Vector3(.032f,-.087f,.17f);
                if(smith)
                {
                    float wind=HoldPose.Arch(player.poseTime,.815f,1.457f,1.546f,2.079f);
                    float land=metalFlash*(1-malletLift);
                    lean+=new Vector3(.046f*wind-.024f*malletLift,-.042f*wind+.063f*malletLift-.016f*land,
                        .028f*wind+.019f*land-.018f*malletLift);
                    var facing=turn*Quaternion.Euler(8+5*wind+2*land,6*wind-9*malletLift,-4*wind+6*malletLift)*Quaternion.Inverse(turn);
                    rig.chest.rotation=Quaternion.Slerp(Quaternion.identity,facing,phase)*rig.chest.rotation;
                    rig.head.position+=turn*(new Vector3(-.052f,.009f,-.115f)*phase);
                    rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Euler(12,9+12*wind,-7*malletLift),phase)*rig.head.rotation;
                    rig.right.upper.position+=turn*(new Vector3(.039f+.047f*wind,.034f+.058f*malletLift,.084f)*phase);
                }
                if(player.pose==Pose.Press)PressBody(rig,HoldPose.Ease(player.poseTime,0,.172f));
                else rig.chest.position+=turn*lean*phase;
            }
            StationHands(player,pose,rig.frame);
            RadioHands(player,rig,pose,rig.frame,dt);
            ModifyHands(player,pose,rig.frame,dt);
            ModifyBody(player,rig,pose,dt);
        }
        partial void ModifyBody(PlayerState p,Rig rig,HoldPose pose,float dt);
        partial void AdditionalCamera(PlayerState player,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov)
        {
            if(Factory || !FirstPerson || player.pose!=Pose.Dress)ReturnFromCloset();
            if(!Factory && FirstPerson)
            {
                float t=player.poseTime;
                if(player.pose==Pose.Dress)
                {
                    Tumble(player,ref pos,ref rot,ref fov);
                }
                if(player.pose==Pose.Press || player.pose==Pose.Hammer || ReleasingPress(player))
                {
                    bool smith=player.pose==Pose.Hammer;
                    float w=HoldPose.Arch(player.Phase,0,smith?.087f:.082f,smith?.914f:.963f,1);
                    Vector3 target;
                    if(smith)
                    {
                        float lean=HoldPose.Arch(t,.89f,1.41f,1.613f,2.11f);
                        float read=HoldPose.Arch(t,.159f,.52f,.824f,1.21f);
                        Vector3 focus=anvilFace.position+new Vector3(.306f*lean,.134f+.026f*malletLift+.036f*read-.091f*lean,-.021f);
                        Vector3 view=anvilFace.position+new Vector3(-.031f+lean*.182f,.659f-.026f*lean,-.628f-.051f*malletLift);
                        pos=Vector3.Lerp(pos,view,w);
                        target=focus;
                    }
                    else
                    {
                        bool released=ReleasingPress(player);
                        float glance=released?HoldPose.Ease(ringDown,.018f,.381f):0;
                        float look=released?1:HoldPose.Ease(t,.421f,1.836f);
                        float push=released?1:force;
                        var here=pressBed.position+pressFacing*new Vector3(layout.Press.X-.134f-.263f*look-.297f*glance,
                            .823f-push*.191f-.031f*Sin(PI*push),-1.308f-.266f*look-.118f*glance);
                        w=released?letGo*(1-HoldPose.Ease(ringDown,.491f,.837f)):HoldPose.Ease(player.Phase,0,.071f);
                        pos=Vector3.Lerp(pos,here,w);
                        target=Vector3.Lerp(LeverPoint,pressBed.position+Vector3.up*(.211f*(1-push)),.153f+.342f*look);
                        target=Vector3.Lerp(target,chute.position,glance*.932f);
                    }
                    Quaternion lookAtTool=Quaternion.LookRotation(target-pos);
                    rot=Quaternion.Slerp(rot,lookAtTool,w);
                    fov=Lerp(fov,smith?66:Max(fov,73),w);
                }
            }
            if(!Factory && !FirstPerson && player.pose==Pose.Hammer && !player.front)
            {
                float w=HoldPose.Arch(player.Phase,0,.124f,.899f,1);
                Vector3 center=anvilFace.position+new Vector3(-.143f,.176f,-.354f);
                V head=player.Eye(rules);
                var path=(anvilFace.position+new Vector3(1.359f,1.162f,-.166f)).Sim()-head;
                float allowed=Clearance(player,head,path.Unit,path.Length);
                var camera=head+path.Unit*Max(0,allowed-.038f);
                w*=HoldPose.Ease(allowed,.73f,1.177f);
                pos=Vector3.Lerp(pos,camera.U(),w);
                rot=Quaternion.Slerp(rot,Quaternion.LookRotation(center-pos),w);
                fov=Lerp(fov,54,w);
            }
            if(!Factory && !FirstPerson && player.pose==Pose.Press && !player.front)
            {
                var center=pressBed.position+pressFacing*new Vector3(.574f,.53f-.34f*force,-.387f);
                V head=player.Eye(rules);
                var path=(pressBed.position+pressFacing*new Vector3(.406f,1.179f,-3.228f)).Sim()-head;
                float allowed=Clearance(player,head,path.Unit,path.Length);
                var camera=head+path.Unit*Max(0,allowed-.038f);
                float w=HoldPose.Arch(player.Phase,0,.138f,.924f,1)*HoldPose.Ease(allowed,.73f,1.177f);
                pos=Vector3.Lerp(pos,camera.U(),w);
                rot=Quaternion.Slerp(rot,Quaternion.LookRotation(center-pos),w);
                fov=Lerp(fov,55,w);
            }
            FurtherCamera(player,dt,ref pos,ref rot,ref fov);
        }
        partial void FurtherCamera(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov);
    }
}
