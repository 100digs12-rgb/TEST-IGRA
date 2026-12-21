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
    sealed class Glove
    {
        readonly int side;
        readonly GameObject palm,cuff;
        readonly Transform wrist;
        readonly Transform[,] fingers=new Transform[5,3];
        readonly Quaternion[,] rest=new Quaternion[5,3];
        readonly List<(Renderer renderer,Material[] materials,bool sleeve)> palette=new List<(Renderer,Material[],bool)>();
        public Glove(ArtBank art,Transform parent,int s)
        {
            side=s;
            string name="Palm"+(s==1?"R":"L");
            palm=art.Place(name,parent,Vector3.zero,180);
            cuff=art.Place("Cuff",parent,Vector3.zero,180);
            wrist=palm.Part(name+".Wrist");
            int i=0;
            foreach(string k in new[]{"Index","Middle","Ring","Little","Thumb"})
            {
                string pivot=name+"."+k;
                for(int j=0;j<(i==4?2:3);j++)
                {
                    var joint=palm.Part(pivot);
                    fingers[i,j]=joint;rest[i,j]=joint.localRotation;
                    pivot+=j==0?".B":".C";
                }
                i++;
            }
            foreach(var root in new[]{palm,cuff})
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                palette.Add((renderer,renderer.sharedMaterials,root==cuff));
            }
        }
        public void SetColors(WorldView view,int team,int skin)
        {
            foreach(var (renderer,materials,sleeve) in palette)
            {
                var dyed=new Material[materials.Length];
                for(int i=0;i<dyed.Length;i++)dyed[i]=view.GloveColor(materials[i],team,skin,sleeve);
                renderer.sharedMaterials=dyed;
            }
        }
        public void Apply(Palm pose,float size)
        {
            bool visible=pose.visible && size>.01f;
            if(visible!=palm.activeSelf){palm.SetActive(visible);cuff.SetActive(visible);}
            if(!visible)return;
            var t=palm.transform;
            t.localPosition=pose.pos;
            t.localRotation=pose.rot*Quaternion.Euler(0,180,0);
            t.localScale=Vector3.one*size;
            float k=Clamp01(pose.flex);
            for (int i=0;i<4;i++)
            {
                float f=i==0 && pose.point?.035f:Min(1.05f,k+i*.027f);
                fingers[i,0].localRotation=rest[i,0]*Quaternion.Euler((i-1.42f)*3.1f*(1-k),0,-side*(4+24*f));
                fingers[i,1].localRotation=rest[i,1]*Quaternion.Euler(0,0,-side*(4+53*f));
                fingers[i,2].localRotation=rest[i,2]*Quaternion.Euler(0,0,-side*(3+56*f));
            }
            float thumb=Clamp01(pose.thumb);
            fingers[4,0].localRotation=rest[4,0]*Quaternion.Euler(31-23*thumb,0,-side*(27+64*thumb));
            fingers[4,1].localRotation=rest[4,1]*Quaternion.Euler(-14,0,side*(15+39*thumb));
            if(pose.thumb<0)
            {
                fingers[4,0].localRotation=rest[4,0]*Quaternion.Euler(49,0,-side*3);
                fingers[4,1].localRotation=rest[4,1]*Quaternion.Euler(-28,0,side*14);
            }
            if(pose.contact>0)
            {
                var tip=fingers[0,2].TransformPoint(0,.037f,0);
                t.localPosition+=(pose.touch-t.parent.InverseTransformPoint(tip))*pose.contact;
            }
            Vector3 position=t.parent.InverseTransformPoint(wrist.position);
            Vector3 elbow=new Vector3(side*.365f,Min(-.529f,position.y-.13f),Min(.106f,position.z-.2f));
            var dir=(position-elbow).normalized;
            var bend=Quaternion.LookRotation(dir,Vector3.up);
            var sleeve=cuff.transform;
            sleeve.localPosition=position+dir*.012f;
            sleeve.localRotation=bend*Quaternion.Euler(0,180,0);
            sleeve.localScale=new Vector3(size,size,Max(size,(position-elbow).magnitude/.32f));
        }
    }

    sealed class Equipment
    {
        public readonly HoldPose pose=new HoldPose();
        public ItemView piece;
        readonly Transform frame;
        readonly WorldView view;
        readonly ArtBank art;
        readonly bool near;
        readonly LineRenderer stream;
        float liquidTime;
        public bool Visible=>frame && frame.gameObject.activeInHierarchy;
        public Vector3 BeamOrigin()=>frame.TransformPoint(pose.right.pos+pose.right.rot*new Vector3(-.049f,0,.026f));
        public Equipment(WorldView owner,ArtBank bank,Transform parent,bool first)
        {
            view=owner;art=bank;frame=parent;near=first;
            var go=new GameObject("Струя");
            go.transform.SetParent(frame,false);
            stream=go.AddComponent<LineRenderer>();
            stream.useWorldSpace=false;stream.positionCount=11;stream.numCapVertices=2;
            stream.receiveShadows=false;stream.shadowCastingMode=ShadowCastingMode.Off;stream.enabled=false;
        }
        public void Hide()
        {
            if(piece!=null && piece.root)piece.root.SetActive(false);
            stream.enabled=false;
        }
        public void Display(float dt)
        {
            var it=pose.item;
            if(!pose.show || it==null) {Hide();return;}
            if(piece==null || piece.item.id!=it.id || piece.item.variant!=it.variant || piece.item.kind!=it.kind ||
                piece.item.weapon?.school!=it.weapon?.school || piece.item.weapon?.rarity!=it.weapon?.rarity)
            {
                piece?.Remove();
                piece=view.Item(it,frame);
                if(near) piece.SetLayer(28,false);
                if(it.kind==Kind.Potion)stream.sharedMaterial=art.Mat("Base.Liquid"+it.variant);
            }
            if(!piece.root.activeSelf)piece.root.SetActive(true);
            piece.T.localPosition=pose.pos;piece.T.localRotation=pose.rot;
            piece.T.localScale=Vector3.one*pose.scale;
            liquidTime+=dt;
            piece.Swirl(liquidTime);
            if(piece.liquid)piece.Fill(pose.fill,pose.up);
            if(piece.cork)
            {
                piece.cork.gameObject.SetActive(pose.cork.y>-.1f);
                piece.cork.localPosition=pose.cork;
            }
            stream.enabled=pose.stream;
            if(!pose.stream)return;
            float thickness=(.0145f+.0026f*Sin(pose.time*62))*frame.lossyScale.x;
            if(pose.beam>.01f && pose.first)thickness*=pose.scale/.75f;
            stream.startWidth=thickness;stream.endWidth=.73f*thickness;
            var delta=pose.aim-pose.Neck;
            var grav=-pose.up*Min(.33f,delta.magnitude*.51f);
            for(int i=0;i<=10;i++)
            {
                float k=i*.1f;
                Vector3 v=pose.Neck+(delta-grav)*k+grav*k*k;
                v.x+=.004f*Sin(k*14-pose.time*46)*Sin(k*PI);
                stream.SetPosition(i,v);
            }
        }
    }

    public sealed partial class WorldView
    {
        GameObject close;
        SeekerArm left,right;
        internal bool LeftVisible=>left?.Visible==true;
        internal bool RightVisible=>right?.Visible==true;
        internal float FacingTarget(Vector3 target)=>!RightVisible?-1:
            Vector3.Dot(right.PalmDirection,(target-close.transform.TransformPoint(hands.pose.right.pos)).normalized);
        Equipment hands;
        int localTint=-1;
        float oldYaw,oldPitch;
        Vector2 sway;
        bool shown;
        const float CameraScale=.296f;
        void MakeHands()
        {
            close=new GameObject("Руки • первый вид");
            close.transform.SetParent(eye.transform,false);
            close.transform.localScale=Vector3.one*CameraScale;
            left=new SeekerArm(art,close.transform,-1);right=new SeekerArm(art,close.transform,1);
            hands=new Equipment(this,art,close.transform,true);
            foreach(var t in close.GetComponentsInChildren<Transform>(true))t.gameObject.layer=28;
            close.SetActive(false);
        }
        partial void HandsFrame(float dt)
        {
            bool visible=me.Alive && FirstPerson && me==PointOfView && me.panel==Panel.None &&
                (!me.Seated || me.Emoting) && me.pose!=Pose.Stand && me.pose!=Pose.Dead;
            if(!visible)
            {
                if(close)close.SetActive(false);
                shown=false;return;
            }
            if(!close)MakeHands();
            if(!close.activeSelf)close.SetActive(true);
            var p=me;
            int color=p.record.team*10+p.record.skin;
            if(localTint!=color)
            {
                left.SetColors(this,p.record.team,p.record.skin);
                right.SetColors(this,p.record.team,p.record.skin);
                localTint=color;
            }
            var pose=hands.pose;
            if(!shown){oldYaw=p.yaw;oldPitch=p.pitch;sway=Vector2.zero;shown=true;}
            var inertia=new Vector2(V.Wrap(p.yaw-oldYaw),p.pitch-oldPitch)*(.0013f/Max(.006f,dt));
            inertia=Vector2.ClampMagnitude(inertia,.42f);
            sway=Vector2.Lerp(sway,inertia,1-Exp(-dt*12.4f));
            close.transform.localRotation=Quaternion.Euler(7*sway.y,-8*sway.x,4*sway.x+p.motion*Sin(p.stride*PI*2));
            oldYaw=p.yaw;oldPitch=p.pitch;
            // Compensate the projection of the entire rig, including fingers and liquid.
            // Translating the grip along Z instead can push the far rim of a bowl into the lens.
            float viewFov=Lerp(73,79,InverseLerp(55,105,eye.fieldOfView));
            float lens=Tan(eye.fieldOfView*.5f*Deg2Rad)/Tan(viewFov*.5f*Deg2Rad);
            if(p.pose==Pose.Insert)lens=Lerp(lens,1,HoldPose.Ease(p.Phase,.005f,.92f));
            if(p.pose==Pose.Catch)lens=Lerp(1,lens,HoldPose.Ease(p.Phase,0,.92f));
            if(p.pose==Pose.Pour && p.poseArg!=p.Id)lens=Lerp(lens,1,HoldPose.Ease(p.poseTime,.17f,.558f));
            close.transform.localScale=new Vector3(lens,lens,1)*CameraScale;
            if(p.pose==Pose.Hammer || p.pose==Pose.Press || ReleasingPress(p) && ringDown<.212f && p.Held==null)
            {
                close.transform.localScale=Vector3.one;
                close.transform.localRotation=Quaternion.identity;
            }
            Vector3 head=close.transform.InverseTransformPoint(p.aimTarget.U())*CameraScale;
            pose.Build(p,rules,true,Sin(elapsed*2.35f)*.0063f,p.motion,eye.aspect,head,Performance(p.Id).sample);
            if(p.Emoting)GestureHands(p,pose);
            AdjustHands(p,pose,dt);
            MagicGrasp(p,pose,close.transform);
            hands.Display(dt);
            float size=pose.show?Mathf.Lerp(1,pose.scale,.82f):1;
            if(pose.beam>0 || p.pose==Pose.Pour && p.poseArg!=p.Id || p.pose==Pose.Catch || p.pose==Pose.Insert)size=Min(1,size);
            if(p.pose==Pose.Dress)size*=1-.19f*HoldPose.Arch(p.poseTime,.74f,1.139f,2.102f,2.486f);
            left.Apply(pose.left,size);
            float extend=pose.show && pose.item?.Staff==true?Performance(p.Id).sample.Aim:0;
            right.Apply(pose.right,pose.right.shaft?pose.scale:size,extend);
        }

        static void GestureHands(PlayerState p,HoldPose pose)
        {
            float t=p.poseTime,a=HoldPose.Arch(p.Phase,0,.19f,.8f,1);
            Palm Start(int side)=>HoldPose.Rest(side,0,p.Seated?-.244f:-.112f);
            Palm left=Start(-1),right=Start(1);
            float wave=Sin(t*11),chuckle=Sin(21*t);
            switch(p.pose)
            {
                case Pose.Wave:
                    right=p.Seated?
                        new Palm(new Vector3(.218f,-.076f,.445f+wave*.051f),Quaternion.Euler(-54,8,-76-13*wave),.32f+.29f*wave,.22f):
                        new Palm(new Vector3(.257f+wave*.091f,.016f,.461f),Quaternion.Euler(-76,24*wave,-56+17*wave),.087f,.193f);
                    break;
                case Pose.Laugh:
                    right=new Palm(new Vector3(.132f,-.266f+.024f*chuckle,.407f),Quaternion.Euler(-9,-54,-21),.367f,.71f);
                    left=new Palm(new Vector3(-.14f,-.193f+.025f*chuckle,.423f),Quaternion.Euler(-12,63,14),.346f,.56f);
                    break;
                case Pose.Yawn:
                    right=new Palm(new Vector3(.077f,-.115f+.018f*Sin(t*4),.287f),Quaternion.Euler(-24,-56,31),.44f,.24f);
                    break;
                case Pose.Cheer:
                    float dip=p.Seated?.056f:0;
                    right=new Palm(new Vector3(.276f,.04f+.086f*wave-dip,.471f),Quaternion.Euler(-67,15,28),.985f,.91f);
                    left=new Palm(new Vector3(-.276f,.04f+.086f*(p.Seated?-wave:wave)-dip,.471f),Quaternion.Euler(-67,-15,-28),.985f,.91f);
                    break;
            }
            pose.left=p.pose==Pose.Wave || p.pose==Pose.Yawn?default:Palm.Blend(Start(-1),left,a);
            pose.right=Palm.Blend(Start(1),right,a);
        }

        partial void AdjustHands(PlayerState p,HoldPose pose,float dt);
        partial void CameraEffects(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov)
        {
            float tilt=HoldPose.Tilt(p);
            if(FirstPerson && tilt>0)
            {
                float aim=tilt;
                if(p.pose==Pose.Pour && p.poseArg==p.Id)aim-=p.pitch*(tilt/68);
                rot*=Quaternion.Euler(-aim,0,0);
            }
            AdditionalCamera(p,dt,ref pos,ref rot,ref fov);
            if(motionShake>0)rot*=Quaternion.Euler(new Vector3(Sin(elapsed*44f),.41f*Sin(elapsed*51f),.33f*Cos(elapsed*66f))*(motionShake*app.Config.shake));
        }
        partial void AdditionalCamera(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov);
    }
}
