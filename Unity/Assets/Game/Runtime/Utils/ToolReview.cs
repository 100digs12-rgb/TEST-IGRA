#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal Vector3 ForgeSeat=>anvilFace.position;
        internal (float face,float back,float aim,float marker,bool clear) CheckStone()
        {
            var top=crystalTop;
            var center=smithWeapon.crystal.position;
            return ((top-malletFace.position).magnitude,(anvilFace.position-crystalBack).magnitude,
                Vector3.ProjectOnPlane(top-center,Vector3.up).magnitude,
                Vector3.Distance(top,center),!sealOnBench.activeSelf && impactIndex==world.smith.hits);
        }
        internal Vector2 CheckFists()
        {
            var near=FirstPerson;
            var basis=near?close.transform:Principal.frame;
            var palms=near?hands.pose:Principal.gear.pose;
            float Error(Transform hand,Palm pose)
            {
                if(!hand || !pose.shaft)return 1;
                return Vector3.Distance(hand.position,basis.TransformPoint(pose.pos-pose.rot*Vector3.forward*.061f));
            }
            return new Vector2(Error(near?left.Glove.Part("HandL"):Principal.left.hand,palms.left),
                Error(near?right.Glove.Part("HandR"):Principal.right.hand,palms.right));
        }
    }

    public sealed partial class GameApp
    {
        int strokeCount,successCount,startingSeals,startingLevel;
        float seatError,spiralError,impactError,faceError;
        Vector2 hammerError,palmError;
        string hardest;
        void SmithReview()
        {
            if(IsMenu){if(frame==15)NewQA(1);return;}
            if(chapter==0)
            {
                if(frame<16)return;
                Me.record.seals=500;
                Me.skins=31;
                Next();return;
            }
            if(n>=20)
            {
                Debug.Log($"ABYSS Anvil result 20 staves, 60 impacts, {successCount} upgrades. Max m face {impactError:F6}, seat {seatError:F6}, spiral {spiralError:F6}, centre depth {faceError:F6} wrists {hammerError:F4} at contact, {palmError:F4} throughout ({hardest})");
                Require(successCount>0 && successCount<20 && impactError<.0002f && seatError<.0002f && spiralError<.0002f &&
                    faceError<.004f && palmError.magnitude<.003f && hammerError.magnitude<.003f,"Three strikes on the mounted gem");
                Done();return;
            }
            int tier=n%4,school=n/4;
            string file=((School)school).ToString()+tier;
            if(frame==1)
            {
                Angle(tier!=0);
                Me.record.skin=(school+tier)%5;
                Me.record.bag=new InventoryState();
                var it=Sim.Run.New(Kind.Staff,tier,(School)school);
                it.weapon.level=startingLevel=tier==0?9:tier==1?29:19;
                Me.Bag.Add(it,5);
                startingSeals=Me.record.seals-Sim.ForgeCost(it);
                Approach(ActionId.Forge);
                strokeCount=0;
                Stage.lens=null;
                Stage.eye.cullingMask|=1<<28;
                var at=Stage.ForgeSeat;
                if(tier==2)Stage.lens=(at+new Vector3(1.47f,.683f,-.41f),at+new Vector3(-.14f,.155f,-.337f),49,-1,-1);
                if(tier==3)Stage.lens=(at+new Vector3(-.39f,.646f,.271f),at+new Vector3(.034f,.139f,-.024f),37,-1,-1);
            }
            if(frame==4)Use(ActionId.Forge);
            if(frame==10)
            {
                Require(Me.panel==Panel.Forge,"Forge access");
                injected.choice=Choice.Smith;injected.item=Me.Held.id;age=0;
            }
            if(frame<11)return;
            var job=World.smith;
            if(job.Used)
            {
                if(job.time>=1.48f && job.time<4.417f)
                {
                    var error=Stage.CheckFists();
                    if(error.sqrMagnitude>palmError.sqrMagnitude)hardest=$"{file}, {job.time:F3}s";
                    palmError=Vector2.Max(palmError,error);
                }
                if(job.hits<3)Require(Me.Held.weapon.level==startingLevel,"No early outcome");
                if(job.hits!=strokeCount)
                {
                    strokeCount++;
                    var check=Stage.CheckStone();
                    Require(job.hits==strokeCount && check.clear && Me.record.seals==startingSeals,"Impact "+strokeCount+" on "+file);
                    impactError=Max(impactError,check.face);
                    seatError=Max(seatError,check.back);
                    spiralError=Max(spiralError,check.aim);
                    faceError=Max(faceError,check.marker);
                    hammerError=Vector2.Max(hammerError,Stage.CheckFists());
                    if(strokeCount==1 || strokeCount==3 && (tier==0 || tier==3))
                    {
                        Shot(file+"-Hit"+strokeCount);
                        Debug.Log($"ABYSS Anvil {file} {job.hits} face {check.face:F5} back {check.back:F5} center {check.aim:F5} marker {check.marker:F5} wrist {Stage.CheckFists():F4}");
                    }
                }
            }
            if(tier==0 || tier==3 || school==0)
                Frames(file,.496f,.915f,1.53f,2.126f,2.574f,2.868f,3.825f,4.078f,4.358f,4.598f,4.883f);
            else Frames(file,2.51f,3.484f,4.239f);
            if(age<Rules.player.durations_s["forge"]+.373f)return;
            Require(strokeCount==3 && Me.pose==Pose.Idle && !World.smith.Used && Me.record.seals==startingSeals,"Completed "+file);
            if(Me.Held.weapon.level==startingLevel+1)successCount++;
            else Require(Me.Held.weapon.level==startingLevel,"One result per action");
            Stage.lens=null;
            Phase();
        }
    }
}
#endif
