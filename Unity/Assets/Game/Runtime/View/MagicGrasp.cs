using Abyss.Core;
using UnityEngine;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal int BeamCount {get;private set;}
        static Palm GuideHand(bool near,float movement,Transform space,Vector3 target)
        {
            var a=near?new Vector3(.331f,-.186f+movement,.58f):new Vector3(.263f,-.225f+movement,.394f);
            // Refit3: +Z along the fingers, +Y from little finger to index.
            // The right palm faces -X. Transform the normal, including the FOV compensation.
            Vector3 to=target-space.TransformPoint(a);
            Vector3 palm=space.localToWorldMatrix.transpose.MultiplyVector(to).normalized;
            if(palm.sqrMagnitude<.8f)palm=Vector3.forward;
            var digits=Vector3.ProjectOnPlane(new Vector3(-.278f,1,0),palm);
            if(digits.sqrMagnitude<.025f)digits=Vector3.ProjectOnPlane(Vector3.forward,palm);
            var basis=Quaternion.LookRotation(digits,Vector3.Cross(palm,digits));
            return new Palm(a,basis,.075f,.108f){spread=1.38f};
        }

        // All beam-driven actions share the same open hand. Aim stays in simulation
        // space, even with camera sway and a very short first-person rig.
        void MagicGrasp(PlayerState p,HoldPose pose,Transform space)
        {
            bool near=pose.first;
            if(p.pose!=Pose.Tether && p.pose!=Pose.Pour && p.pose!=Pose.Catch && p.pose!=Pose.Insert)return;
            var target=p.pose==Pose.Tether?(app.Sim.FindDrop(p.poseArg)?.p??p.aimTarget).U():p.aimTarget.U();
            if(p.pose==Pose.Insert || p.pose==Pose.Catch)target=(p.pose==Pose.Insert?p.destination:p.from).U();
            var hand=GuideHand(near,.008f*Sin(4.4f*elapsed),space,target);
            if(p.pose==Pose.Tether)
            {
                pose.show=false;
                pose.left=default;
                pose.right=Palm.Blend(HoldPose.Rest(1,0,-.224f),hand,HoldPose.Ease(p.poseTime,0,.135f));
                pose.beam=p.committed?HoldPose.Ease(p.poseTime,p.duration-.01f,p.duration+.098f):0;
                return;
            }
            if(!pose.show || pose.item==null)return;
            if(p.pose==Pose.Pour && p.poseArg!=p.Id)
            {
                float t=p.poseTime;
                float fly=HoldPose.Ease(t,.17f,.558f);
                if(fly<=0)return;
                float tip=HoldPose.Ease(t,.352f,.634f);
                var turn=Quaternion.Euler(0,p.yaw,0);
                var rot=Quaternion.Inverse(space.rotation)*turn*Quaternion.Euler(6,-14,9+137*tip);
                var aim=p.aimTarget.U();
                var tipWorld=aim+Vector3.up*(.165f+.264f*(1-tip))+turn*new Vector3(.032f,0,-.054f);
                var neck=Vector3.Lerp(pose.Neck,space.InverseTransformPoint(tipWorld),fly);
                neck.y+=.117f*Sin(PI*fly);
                pose.scale=Lerp(pose.scale,.75f/(near?CameraScale:1),fly);
                pose.rot=Quaternion.Slerp(pose.rot,rot,fly);
                pose.pos=neck-pose.rot*Vector3.up*(.394f*pose.scale);
                pose.aim=space.InverseTransformPoint(aim);
                pose.up=space.InverseTransformDirection(Vector3.up);
                var bulb=space.TransformPoint(pose.Point(Vector3.up*Simulation.ItemPivot(pose.item)));
                pose.right=Palm.Blend(pose.right,GuideHand(near,0,space,bulb),HoldPose.Ease(t,.173f,.376f));
                if(t>.391f)pose.left=default;
                pose.beam=HoldPose.Arch(t,.18f,.336f,1.108f,1.26f);
                return;
            }
            if(p.pose!=Pose.Catch && p.pose!=Pose.Insert)return;
            float w=p.pose==Pose.Catch?1-HoldPose.Ease(p.Phase,0,.81f):HoldPose.Ease(p.Phase,.117f,.872f);
            var anchor=p.pose==Pose.Catch?p.from:p.destination;
            if(p.poseArg!=1 && V.Distance(anchor,p.Eye(rules))<rules.test.beamHand)return;
            if(pose.right.visible)pose.right=Palm.Blend(pose.right,hand,Clamp01(w*1.67f));
            if(w>.45f)pose.left=default;
            pose.beam=HoldPose.Ease(w,.13f,.64f);
        }

        TetherRibbons threads;
        void DrawBeams()
        {
            BeamCount=0;
            threads?.Begin(eye.transform.position);
            foreach(var p in world.players)
            {
                if(!p.connected || !p.Alive || world.lift.Locked)continue;
                var gear=LinkTo(p.Id);
                var pose=gear?.pose;
                if(pose==null || pose.beam<=.005f || !pose.right.visible || !gear.Visible)continue;
                Vector3 end;
                float radius=.17f;
                if(p.pose==Pose.Tether)
                {
                    var drop=app.Sim.FindDrop(p.poseArg);
                    if(drop==null || drop.grabber!=p.Id)continue;
                    end=drop.p.U();
                    radius=Max(.154f,app.Sim.ItemRadius(drop.item)*1.32f);
                }
                else
                {
                    if(!pose.show || gear.piece==null || !gear.piece.root.activeInHierarchy)continue;
                    end=gear.piece.T.TransformPoint(Vector3.up*Simulation.ItemPivot(pose.item));
                }
                var start=gear.BeamOrigin();
                float near=pose.first?CameraScale:1;
                if(threads==null)
                {
                    threads=new TetherRibbons(environment.transform);
                    threads.Begin(eye.transform.position);
                }
                threads.Line(start,end,pose.beam,near,elapsed,radius);
                BeamCount++;
            }
            threads?.End();
        }
    }
}
