using System;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        Vector3 LeverPoint(float t)
        {
            float q=-1.24f*V.Smooth(Pow(Clamp01(t/2),1.57f));
            return layout.At("Large",1.19f,-.159f+.619f*Sin(q),.71f+.619f*Cos(q)).U();
        }
        Vector3 GripPoint()
        {
            return hammer.TransformPoint(new Vector3(0,0,-.309f));
        }
        void PlaceItem(PlayerState p,HoldPose pose,Transform space)
        {
            if(!pose.show || pose.item==null)return;
            bool deposit=p.pose==Pose.Insert;
            if(!deposit && p.pose!=Pose.Catch)return;
            float w=deposit?HoldPose.Ease(p.Phase,.005f,.92f):1-HoldPose.Ease(p.Phase,0,.92f);
            var dest=deposit?p.destination:p.from;
            bool scrap=p.poseArg==-1 && deposit && !Factory;
            if(scrap)dest=layout.At("Large",-.516f,-.048f,.561f);
            Vector3 end=space.InverseTransformPoint(dest.U());
            if(pose.first)end=Vector3.ClampMagnitude(end,5);
            else end=Vector3.ClampMagnitude(end,2.9f);
            Quaternion angle=scrap?Quaternion.Inverse(space.rotation)*LieFlat(Angle("Large")):pose.rot;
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
            if(pose.first)pose.scale*=Lerp(1,1/CameraScale,w);
            if(deposit && w>=.998f)pose.show=false;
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
                var key=layout.LiftButton.U()+new Vector3(0,-.055f,.149f);
                var hold=ReachTo(basis,key,1,.052f,near,near?.778f:.81f);
                hold.rot=Quaternion.Euler(-58,-17,-64);
                hold.pos+=new Vector3(.009f,-.051f,.012f);
                pose.right=Palm.Blend(HoldPose.Rest(1,0,0),hold,a);
                return;
            }
            if(Factory)return;
            if(p.pose==Pose.Press)
            {
                float w=HoldPose.Ease(t,0,.41f);
                Vector3 target=LeverPoint(t);
                for(int s=-1;s<=1;s+=2)
                {
                    Palm at=ReachTo(basis,target,s,.93f,near,near?.93f-.31f*p.Phase:.722f);
                    at.pos.x+=s*.019f;
                    at.pos.y+=s*.044f;
                    at.rot=Quaternion.Euler(12+28*p.Phase,-16*s,-8*s);
                    var poseHand=Palm.Blend(HoldPose.Rest(s,0,0),at,w);
                    if(s<0)pose.left=poseHand;else pose.right=poseHand;
                }
            }
            if(p.pose==Pose.Hammer && hammer)
            {
                float w=HoldPose.Arch(t,1.88f,2.34f,4.031f,4.15f);
                var at=ReachTo(basis,GripPoint(),1,.95f,near,near?.815f:.846f);
                at.rot=Quaternion.Euler(-8,-9,4);
                var release=HoldPose.Rest(1,0,0);
                if(t<1.12f)
                {
                    var seal=layout.At("Forge",-.88f,-.1f,1.45f);
                    var toss=ReachTo(basis,seal.U(),1,.32f,near,.59f);
                    release=Palm.Blend(release,toss,HoldPose.Arch(t,0,.417f,.64f,1.09f));
                }
                pose.right=Palm.Blend(release,at,w);
                var thimble=HoldPose.Rest(-1,0,-.105f);
                if(smithWeapon!=null)
                {
                    var point=smithWeapon.T.TransformPoint(Vector3.up*.123f);
                    var finger=ReachTo(basis,point,-1,.71f,near,.64f);
                    pose.left=Palm.Blend(thimble,finger,HoldPose.Arch(t,.087f,.54f,3.98f,4.15f));
                }
            }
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
                var dir=plant?layout.LiftButton:smith?layout.At("Forge",.84f,0,1.58f):layout.At("Large",1.19f,-.25f,1.295f);
                var turn=Quaternion.Euler(0,(dir-player.p).Heading,0);
                float phase=plant?V.Smooth(player.liftHold/.224f):HoldPose.Arch(player.Phase,0,.168f,.925f,1);
                rig.model.transform.rotation=Quaternion.Slerp(rig.model.transform.rotation,turn,phase);
                var lean=smith?new Vector3(.04f,.04f,.249f):new Vector3(.032f,-.087f,.17f);
                rig.chest.position+=turn*lean*phase;
                if(smith && hammer)
                {
                    float reach=HoldPose.Arch(player.poseTime,1.774f,2.228f,4.05f,4.15f);
                    rig.right.upper.position+=turn*(new Vector3(.062f,.096f,.174f)*reach);
                }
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
                if(player.pose==Pose.Press || player.pose==Pose.Hammer)
                {
                    bool smith=player.pose==Pose.Hammer;
                    float w=HoldPose.Arch(player.Phase,0,.199f,.945f,1);
                    Vector3 target;
                    if(smith)
                    {
                        target=Vector3.Lerp(layout.At("Forge",-.764f,0,1.3f).U(),layout.At("Forge",.852f,0,1.744f).U(),
                            HoldPose.Ease(t,1.411f,2.24f));
                    }
                    else target=Vector3.Lerp(LeverPoint(t),layout.At("Large",0,0,.72f).U(),.34f);
                    Quaternion look=Quaternion.LookRotation(target-pos);
                    rot=Quaternion.Slerp(rot,look,w*.93f);
                    fov=Lerp(fov,Max(fov,76),w);
                }
            }
            FurtherCamera(player,dt,ref pos,ref rot,ref fov);
        }
        partial void FurtherCamera(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov);
    }
}
