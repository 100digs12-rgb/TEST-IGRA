using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        Transform anvilFace,malletFace,malletHandle;
        Vector3 toolRest,strokeAt,crystalTop,crystalBack,sealAt;
        Quaternion toolRotation,malletAxes;
        float hammerReach,malletLift,graspHammer;
        static readonly Quaternion faceUp=Quaternion.LookRotation(Vector3.down,Vector3.right);
        ToolFit Gauges(Item it)=>rules.Fit(it.weapon);
        void FitSmith()
        {
            var station=modules["Forge"];
            anvilFace=station.Part("Forge.Anvil.Face");
            malletFace=station.Part("Forge.Hammer.Heel");
            malletHandle=station.Part("Forge.Hammer.Knuckle");
            toolRest=hammer.position;toolRotation=hammer.rotation;
            Vector3 face=hammer.InverseTransformPoint(malletFace.position);
            Vector3 hand=hammer.InverseTransformPoint(malletHandle.position);
            hammerReach=Vector3.Distance(malletFace.position,hammer.position);
            malletAxes=Quaternion.Inverse(Quaternion.LookRotation(hand,-face));
            malletLift=graspHammer=0;
            crystalTop=anvilFace.position+Vector3.up*.1341f;
            sealAt=crystalTop+Vector3.up*.168f;
            if(sealOnBench)sealOnBench.SetActive(false);
            ResetMetal();
        }

        // All poses share one contact target. The time windows follow the
        // actual hit events, including the 30 Hz frame that straddles the cue.
        void ForgeFrame(float dt)
        {
            sealFade+=dt;impactAge+=dt;resultTime+=dt;
            var job=world.smith;
            bool present=job.Used;
            if(smithWeapon!=null && (!present || job.weaponId!=smithWeapon.item.id))
            {
                smithWeapon.Remove();
                smithWeapon=null;
            }
            if(!present)
            {
                if(graspHammer>0 || malletLift>0)hammer.SetPositionAndRotation(toolRest,toolRotation);
                graspHammer=malletLift=0;
                if(sealOnBench && sealOnBench.activeSelf)sealOnBench.SetActive(false);
                return;
            }
            float t=job.time;
            var user=world.Run.records.Find(r=>r.id==job.operatorId);
            var item=app.Sim.InBag(user,job.weaponId);
            if(item==null)return;
            if(smithWeapon==null)
            {
                smithWeapon=Item(item,room.transform);
                smithLevel=item.weapon.level-(job.success?1:0);
            }
            GemOnAnvil(t,item);
            float expiry=rules.player.events_s.@break;
            if(sealOnBench)
            {
                bool glowing=t<expiry;
                if(glowing!=sealOnBench.activeSelf)sealOnBench.SetActive(glowing);
                if(glowing)
                {
                    float lift=HoldPose.Ease(t,expiry-.459f,expiry-.092f);
                    sealAt=crystalTop+Vector3.Lerp(new Vector3(.343f,-.187f,-.256f),
                        new Vector3(.0f,.168f,.0f),lift)+Vector3.up*(.117f*Sin(PI*lift));
                    var s=sealOnBench.transform;
                    s.SetPositionAndRotation(sealAt,Quaternion.Euler(-8+37*lift,178+10*(1-lift),-26+37*lift));
                    s.localScale=Vector3.one*(.77f*HoldPose.Ease(t,.313f,.479f)*(1-.499f*HoldPose.Ease(t,expiry-.049f,expiry)));
                }
            }
            HammerPose(t);
        }

        void GemOnAnvil(float t,Item item)
        {
            var fit=Gauges(item);
            float settle=HoldPose.Ease(t,.005f,.426f);
            float lift=HoldPose.Ease(t,4.21f,rules.player.durations_s["forge"]);
            var axis=Quaternion.Slerp(Quaternion.Euler(0,9,21)*faceUp,Quaternion.AngleAxis(-4,Vector3.up)*faceUp,settle);
            axis=Quaternion.Slerp(axis,Quaternion.Euler(0,16,42)*faceUp,lift);
            // The core remains part of the weapon. Its polished back makes
            // contact with the flat heel of the anvil. The crest projects beyond its edge.
            Vector3 anchor=anvilFace.position+(1-settle)*new Vector3(.112f,.118f,-.515f)
                +new Vector3(.286f,.217f,-.403f)*lift+Vector3.up*(.092f*Sin(settle*PI));
            var obj=smithWeapon.T;
            obj.localScale=Vector3.one;
            obj.SetPositionAndRotation(anchor-axis*new Vector3(0,fit.Core,fit.Back),axis);
            crystalBack=obj.TransformPoint(0,fit.Core,fit.Back);
            crystalTop=obj.TransformPoint(0,fit.Core,-fit.Face);
            smithWeapon.Swirl(elapsed);
            if(t>.223f)FocusAt(crystalTop.Sim(),"Forge");
        }

        void HammerPose(float t)
        {
            float reach=HoldPose.Ease(t,1.467f,2.067f);
            float release=HoldPose.Ease(t,4.072f,4.494f);
            graspHammer=HoldPose.Arch(t,.983f,1.425f,4.494f,rules.player.durations_s["forge"]);
            var marks=rules.player.events_s.hit;
            float lift=.094f*(1-HoldPose.Ease(t,2.251f,2.612f));
            float arc=0,turn=0;
            for(int j=0;j<marks.Length;j++)
            {
                float age=t-marks[j];
                if(age<-.529f || age>=.078f)continue;
                // Recoil folds into the next backswing. Ease the intake but
                // accelerate the face all the way to the exact contact frame.
                float rising=HoldPose.Ease(age,-.528f,-.179f);
                float down=Clamp01(1+age/.171f);
                float power=rising*(1-down*down*down);
                lift+=power*(j==2?.489f:j==1?.418f:.452f);
                arc+=power;
                turn+=(j==1?-1:1)*power;
            }
            malletLift=arc;
            float bounce=0;
            for(int j=0;j<3;j++)
            {
                float q=InverseLerp(marks[j]+.044f,marks[j]+.153f,t);
                bounce+=Sin(PI*q);
            }
            var normal=Quaternion.LookRotation(new Vector3(.764f+.117f*turn,0,-.689f));
            var rot=normal*Quaternion.Euler(59*arc+7*bounce,0,-7*turn);
            strokeAt=crystalTop+new Vector3(.077f*arc+.029f*turn,lift+.057f*bounce,-.169f*arc);
            Vector3 head=strokeAt+rot*Vector3.up*hammerReach;
            float fly=reach*(1-release);
            Vector3 at=Vector3.Lerp(toolRest,head,fly);
            at.y+=(.174f+.018f*release)*Sin(PI*fly);
            at.z-=.233f*Sin(PI*fly);
            hammer.SetPositionAndRotation(at,Quaternion.Slerp(toolRotation,rot*malletAxes,fly));
        }

        // Mirror the wrist and the bend of every finger about the actual
        // handle. This mapping works in the world and in first-person space.
        static Palm CylinderGrip(Transform basis,Vector3 at,Vector3 axis,Vector3 knuckles,int side,float radius=.032f)
        {
            var orientation=Quaternion.Inverse(basis.rotation)*Quaternion.LookRotation(
                Vector3.ProjectOnPlane(knuckles,axis),axis);
            var q=orientation*Quaternion.Euler(-1,-6*side,side);
            var offset=new Vector3((.031f+radius)*side,0,-.045f);
            return new Palm(basis.InverseTransformPoint(at)+orientation*offset,q,1,.97f){shaft=true};
        }
        static Palm CatchHandle(Palm from,Palm handle,float reach)
        {
            if(reach>=.989f)return handle;
            return Palm.Blend(from,handle,reach);
        }
        void SmithHands(PlayerState player,HoldPose pose,Transform basis)
        {
            if(!hammer || smithWeapon==null)return;
            float t=player.poseTime;
            var rod=smithWeapon.T;
            var left=CylinderGrip(basis,rod.TransformPoint(0,StaffPath.Center,0),rod.up,
                Vector3.forward+Vector3.up*.326f,-1);
            pose.left=CatchHandle(HoldPose.Rest(-1,0,-.095f),left,HoldPose.Arch(t,0,.228f,4.514f,rules.player.durations_s["forge"]));
            var grip=malletHandle.position;
            var along=(hammer.position-grip).normalized;
            var palm=Vector3.down+Vector3.Cross(Vector3.up,along)*(.149f-.087f*malletLift);
            var right=CylinderGrip(basis,grip,along,palm,1,.036f);
            var rest=HoldPose.Rest(1,0,-.028f);
            if(t<1.128f)
            {
                float show=HoldPose.Arch(t,.206f,.412f,.571f,1.027f);
                var location=sealAt+new Vector3(.126f,-.056f,-.064f);
                var offer=new Palm(basis.InverseTransformPoint(location),Quaternion.Euler(-6,-34,19),.285f,.47f){spread=.86f};
                rest=Palm.Blend(rest,offer,show);
            }
            pose.right=CatchHandle(rest,right,graspHammer);
        }
    }
}
