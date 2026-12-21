#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;
using Object=UnityEngine.Object;

namespace Abyss
{
    // One world unit per metre, one camera and exposure for the full staff family.
    public sealed partial class GameApp
    {
        Transform plinth;
        float nearClip,staffCuff=1,staffFloor=1,staffBody=1,staffHead=1,staffWrist;
        string cuffPose;
        void ObserveRod()
        {
            var r=Stage.Principal;
            var stick=r?.gear.piece;
            if(stick?.item?.Staff!=true || !stick.root.activeInHierarchy || age<.26f)return;
            var grip=stick.T.TransformPoint(0,.264f,0);
            var axis=stick.T.up;
            float Gap(Vector3 point)
            {
                var off=point-grip;
                return (off-axis*Mathf.Clamp(Vector3.Dot(axis,off),-1.006f,.97f)).magnitude;
            }
            var joint=r.right;
            float g=Gap(joint.sleeve.position);
            for(int i=1;i<=6;i++)
            {
                g=Mathf.Min(g,Gap(Vector3.Lerp(joint.sleeve.position,joint.hand.position,i/6f)));
                g=Mathf.Min(g,Gap(Vector3.Lerp(joint.upper.position,joint.sleeve.position,i/6f)));
            }
            if(g<staffCuff)
            {
                staffCuff=g;
                cuffPose=$"{age:F3}s {Me.pose} axis={axis:F2} wrist={Gap(joint.hand.position):F3}";
            }
            staffBody=Mathf.Min(staffBody,Gap(r.chest.position),Gap(r.stair.Hip.position));
            staffHead=Mathf.Min(staffHead,Gap(r.head.position+Vector3.up*.123f));
            var fist=r.gear.pose.right;
            var cuff=r.frame.TransformPoint(fist.pos-fist.rot*Vector3.forward*.061f);
            staffWrist=Mathf.Max(staffWrist,Vector3.Distance(cuff,r.right.hand.position));
            var points=Rules.Contacts(stick.item.weapon);
            for(int i=0;i<points.Length;i+=4)
            {
                var q=stick.T.TransformPoint(points[i],points[i+1],points[i+2]);
                staffFloor=Mathf.Min(staffFloor,q.y-Me.p.y-points[i+3]);
            }
        }
        void ReportRod()
        {
            Debug.Log($"ABYSS Rod {(suite=="grips"?"Crouch skin "+n:sequence[n].ToString())} sleeve={staffCuff:F4} at {cuffPose} torso={staffBody:F3} hood={staffHead:F3} floor={staffFloor:F4} wrist={staffWrist:F4}");
            staffWrist=0;staffFloor=staffBody=staffHead=staffCuff=1;
        }
        readonly ItemView[] line=new ItemView[5];
        static readonly School[] sequence={School.Poison,School.Frost,School.Rage,School.Heal,School.Fire};
        Vector3 StudioFloor=>new(133,3,-189);
        void PoseCanes()
        {
            if(chapter==1 && plinth && line[0]!=null && n<sequence.Length)
            {
                bool close=age>.55f;
                Vector3 mid=StudioFloor+Vector3.up*(close?1.744f:1.04f);
                var lens=Stage.eye;
                lens.transform.position=mid+new Vector3(0,close?.146f:0,-7.45f);
                lens.transform.LookAt(mid);
                lens.fieldOfView=close?12.82f:18.54f;
                lens.backgroundColor=ConvertSpace.Hex("10172d");
                for(int i=0;i<5;i++)
                {
                    bool show=!close || i>0;
                    var piece=line[i];
                    piece.root.SetActive(show);
                    if(!show)continue;
                    float left=close?(i-2.5f)*.712f:(i-2)*.854f;
                    piece.T.position=StudioFloor+Vector3.right*left+Vector3.up*.7417732f;
                    piece.T.rotation=Quaternion.Euler(0,close?-10:0,0);
                    piece.T.localScale=Vector3.one;
                    piece.Swirl(Time.time);
                }
            }
            if(chapter==2 && n<sequence.Length && !Stage.FirstPerson)
            {
                ObserveRod();
                var center=Me.p.U()+Vector3.up*1.186f+Vector3.forward*.21f+Vector3.right*.13f;
                var side=age<.52f?new Vector3(.07f,.05f,3.415f):
                    age<1?new Vector3(3.46f,.082f,.63f):new Vector3(2.52f,.617f,-1.975f);
                Stage.eye.transform.position=center+Quaternion.Euler(0,Me.yaw,0)*side;
                Stage.eye.transform.LookAt(center);Stage.eye.nearClipPlane=1.347f;
                Stage.eye.fieldOfView=age>.994f?48:44;
            }
        }
        void CursedStudy()
        {
            if(frame==1)
            {
                var old=Sim.Run.New(Kind.Staff,-1,School.Fire);
                Me.record.bag=new InventoryState();Me.Bag.Add(old,5);
                Me.record.charge=0;Me.attackCooldown=0;
                AimAt(World.enemies[0].Center);
                age=0;
            }
            if(age>1.27f && stepIndex==1)injected.down=Buttons.Fire;
            Frames("Starter-Eye",.94f,1.31f,1.62f,1.86f,2.28f);
            if(age>=2.54f)Done();
        }
        void Canes()
        {
            if(IsMenu){if(frame==15)NewQA(1);return;}
            if(chapter==0)
            {
                if(frame<16)return;
                Warp(new V(-.055f,Rules.layout.lower,7.58f),0);
                Angle(true);
                nearClip=Stage.eye.nearClipPlane;
                plinth=new GameObject("Сравнение посохов").transform;
                Next();return;
            }
            if(chapter==1)
            {
                if(n==sequence.Length)
                {
                    Object.Destroy(plinth.gameObject);
                    Stage.eye.backgroundColor=ConvertSpace.Hex("17132e");
                    Next();return;
                }
                if(frame==1)
                {
                    for(int i=0;i<5;i++)
                    {
                        line[i]?.Remove();
                        var staff=Sim.Run.New(Kind.Staff,i==0?(sequence[n]==School.Fire?-1:3):i-1,i==0?School.Fire:sequence[n]);
                        line[i]=Stage.Item(staff,plinth);
                    }
                    age=0;
                }
                if(stepIndex==0 && age>.31f){Shot(sequence[n]+"-Set");stepIndex++;}
                if(stepIndex==1 && age>.86f){Shot(sequence[n]+"-Crest");stepIndex++;}
                if(stepIndex>1)Phase();
                return;
            }
            if(chapter==2)
            {
                if(n==sequence.Length){Stage.eye.nearClipPlane=nearClip;Angle();Next();return;}
                if(frame==1)
                {
                    var weapon=Sim.Run.New(Kind.Staff,3,sequence[n]);
                    weapon.weapon.level=30;
                    Me.record.bag=new InventoryState();Me.Bag.Add(weapon,5);
                    Me.record.charge=1;Me.attackCooldown=0;
                    AimAt(World.enemies[0].Center);
                    age=0;
                }
                if(age>1 && stepIndex==2)injected.down=Buttons.Use;
                Frames(sequence[n]+"-Carry",.426f,.778f,1.001f,1.291f,1.52f,1.632f,1.825f);
                if(age>(sequence[n]==School.Heal?3.56f:sequence[n]==School.Fire?4.6f:2.82f))
                {ReportRod();Phase();}
                return;
            }
            if(n>=sequence.Length){CursedStudy();return;}
            if(frame==1)
            {
                var weapon=Sim.Run.New(Kind.Staff,3,sequence[n]);
                weapon.weapon.level=30;
                Me.record.bag=new InventoryState();Me.Bag.Add(weapon,5);
                Me.record.charge=1;Me.attackCooldown=0;
                AimAt(World.enemies[0].Center);age=0;
            }
            if(age>.514f && stepIndex==1)injected.down=Buttons.Use;
            Frames(sequence[n]+"-Eye",.395f,.515f,.713f,.878f,.983f,1.028f,1.124f,1.274f,1.606f,1.916f);
            if(age>(sequence[n]==School.Heal?3.37f:2.37f))Phase();
        }
    }
}
#endif
