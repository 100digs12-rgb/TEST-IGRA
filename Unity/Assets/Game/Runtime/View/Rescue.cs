using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class Spectre
        {
            public Glove hand;
            public Transform root;
            public Light halo;
            public int id;
        }
        readonly Dictionary<int,Spectre> reachers=new Dictionary<int,Spectre>();
        Material ghostBlue,ghostEdge;
        Transform drawer,soulInTray;
        Light reviveGlow;
        int seenSpirit;
        float apparition;
        Vector3 launchPoint;
        Spectre Ghost(int id)
        {
            if(reachers.TryGetValue(id,out var g))return g;
            var root=new GameObject("Призрачная рука").transform;
            root.SetParent(room.transform,false);
            var grip=new Glove(art,root,1);
            if(!ghostBlue)
            {
                ghostBlue=new Material(art.Mat("Base.Mica"));
                ghostEdge=new Material(art.Mat("Base.MintGlass"));
                ghostBlue.SetColor("_BaseColor",new Color(.12f,.56f,1,.48f));
                ghostEdge.SetColor("_BaseColor",new Color(.21f,.54f,1,.72f));
                ghostBlue.SetColor("_EmissionColor",new Color(.041f,.312f,.98f));
                ghostEdge.SetColor("_EmissionColor",new Color(.06f,.78f,1.82f));
            }
            grip.Spectral(ghostBlue,ghostEdge);
            var glow=Lamp(root,Vector3.zero,"13d6ff",.21f,2.573f);
            return reachers[id]=new Spectre{root=root,hand=grip,halo=glow,id=id};
        }
        void SpiritHand(int id,Vector3 start,Vector3 goal,int grip,float phase,float dt,float size)
        {
            var g=Ghost(id);
            if(!g.root.gameObject.activeSelf)g.root.gameObject.SetActive(true);
            bool sweep=grip==0;
            float reach=V.Smooth(phase/(sweep?.414f:.211f));
            float back=sweep?V.Smooth((phase-.476f)/.437f):0;
            Vector3 point=Vector3.Lerp(start,goal,reach*(1-back));
            float arc=Sin(PI*reach*(1-back));
            float squeeze=HoldPose.Arch(phase,sweep?.37f:.16f,sweep?.45f:.257f,.83f,.983f);
            Vector3 delta=goal-start;
            Vector3 along=delta.sqrMagnitude>.0001f?delta.normalized:Vector3.forward;
            Vector3 sweepRight=Vector3.Cross(along,Vector3.up).normalized;
            point+=arc*(Vector3.up*.92f+sweepRight*.73f);
            int k=grip==2?-1:1;
            var roll=Quaternion.LookRotation(along,Vector3.up)*Quaternion.Euler(12*k,-16,-69*k+12*Sin(phase*7));
            var pos=point-sweepRight*(.054f*size)+Vector3.up*(k*.052f*size)-along*.088f*size;
            float power=HoldPose.Arch(phase,0,.108f,.875f,.996f);
            g.hand.Apply(new Palm(pos,roll,.09f+.764f*squeeze,.85f*squeeze),size*power);
            g.halo.transform.position=pos-along*size*.187f;
            g.halo.intensity=power*(.226f+.084f*Sin(phase*17));
            if(Chance(103,dt))
            {
                var off=Scatter(size*.076f);
                sparks.Add("Phantom",pos+off,off*.751f,Random(.02f,.064f),.476f,-.41f,1.63f);
            }
            Vector3 tail=pos-along*(size*.08f);
            var normal=Vector3.Cross(along,eye.transform.position-tail).normalized;
            var prev=normal*(size*power*.051f);
            for(int i=1;i<=9;i++)
            {
                float t=i/9f;
                Vector3 p=pos-along*(.08f*size+t*1.41f)+Vector3.up*Sin(8*t-9*elapsed+id)*(.033f+t*.091f);
                var radius=normal*(size*power*.051f*(1-t));
                sparks.Quad("Frost",tail+prev,tail-prev,p-radius,p+radius);
                prev=radius;
                tail=p;
            }
        }
        partial void BindRoom()
        {
            if(Title || world==null)return;
            drawer=modules["Arcade"].Part("Arcade.Drawer");
            reviveGlow=Lamp(room.transform,app.Sim.ArcadePoint(0,1.43f,-.91f).U(),"2fffd8",0,2.3f);
            PrepareCharacters();
        }
        partial void PrepareCharacters();
        partial void ResetRescue()
        {
            reachers.Clear();soulInTray=null;drawer=null;seenSpirit=0;reviveGlow=null;
            apparition=0;
        }
        partial void FreeCast()
        {
            if(ghostBlue)Object.Destroy(ghostBlue);
            if(ghostEdge)Object.Destroy(ghostEdge);
            ReleaseMonsters();
        }
        partial void ReleaseMonsters();
        partial void RescueFrame(float dt)
        {
            var lift=world.lift;
            bool pull=lift.stage==Passage.Pull,recall=lift.stage==Passage.Recall;
            if(pull)
            {
                foreach(var p in world.players)
                {
                    if(!p.connected || p.handType==0 || !p.Alive)continue;
                    float h=p.handType==1?1.77f:p.handType==2?.256f:1.41f;
                    Vector3 grip=p.p.U()+Vector3.up*h;
                    if(rigs.TryGetValue(p.Id,out var rig) && rig.model.activeInHierarchy)
                    {
                        if(p.handType==1)grip=rig.head.position+Vector3.up*.277f;
                        else if(p.handType==2 && rig.legs[2])grip=rig.legs[2].position+Vector3.down*.14f;
                        else grip=rig.chest.position+Vector3.up*.166f-rig.model.transform.forward*.163f;
                    }
                    if(FirstPerson && PointOfView==p)
                        grip=eye.transform.TransformPoint(p.handType==2?.376f:-.36f,p.handType==2?-.513f:.33f,.526f);
                    SpiritHand(p.Id,layout.At("Lift",p.Id%3*.65f-.66f,.058f,1.59f).U(),grip,
                        p.handType,lift.Fraction,dt,p.handType==1?3.81f:3.3f);
                }
            }
            else if(recall)
            {
                var start=app.Sim.ArcadePoint(.22f,1.39f,-.748f).U();
                foreach(var d in app.Sim.Drops)
                {
                    if(d.item.kind!=Kind.Soul)continue;
                    float phase=lift.Fraction;
                    Vector3 target=d.p.U();
                    SpiritHand(-d.item.id,start,target,0,phase,dt,2.41f);
                    float back=V.Smooth((phase-.476f)/.437f);
                    if(back<=0 || !dropped.TryGetValue(d.item.id,out var piece))continue;
                    Vector3 curve=Vector3.up*.92f+Vector3.Cross((target-start).normalized,Vector3.up).normalized*.73f;
                    piece.T.position=Vector3.Lerp(target,start,back)+curve*Sin(PI*back)-Vector3.up*.14f;
                }
            }
            else foreach(var g in reachers.Values)if(g.root.gameObject.activeSelf)g.root.gameObject.SetActive(false);

            if(!drawer)return;
            var machine=world.arcade;
            string clip=recall?"Arcade_Recall":machine.hits==1?"Arcade_Revive":"Arcade_Insert";
            float time=recall?lift.time:machine.Used?machine.time:world.tray!=null?app.Sim.Seconds("insert"):0;
            art.Pose(modules["Arcade"],clip,time);
            if(!soulInTray)soulInTray=art.Place("soul0",room.transform,Vector3.zero,180).transform;
            bool litSoul=world.tray!=null && (!machine.Used || machine.hits!=0 || machine.time>=.517f);
            if(litSoul!=soulInTray.gameObject.activeSelf)soulInTray.gameObject.SetActive(litSoul);
            if(litSoul)
            {
                soulInTray.position=drawer.position+Vector3.up*(.059f+.019f*Cos(elapsed*3));
                soulInTray.localScale=Vector3.one*.72f;
            }
            if(seenSpirit!=0)
            {
                apparition=Max(0,apparition-dt);
                if(apparition<=0)seenSpirit=0;
                else
                {
                    var p=world.Player(seenSpirit);
                    if(p!=null)
                    {
                        float u=V.Smooth(1-apparition/.925f);
                        Vector3 destination=p.p.U()+Vector3.up*1.52f;
                        Vector3 orb=Vector3.Lerp(launchPoint,destination,u)+Vector3.up*(1.21f*Sin(u*PI));
                        Burst("Phantom",orb,3,.37f,.046f,.314f,-.87f,.11f);
                        DrawArc("Star",destination+Vector3.up*.56f,Vector3.right,Vector3.forward,PI*2,0,.023f,.231f,22);
                    }
                }
            }
            float brightness=litSoul?.92f:machine.success||recall?1.79f:0;
            reviveGlow.intensity=brightness*(1+.19f*Cos(elapsed*3.1f));
            reviveGlow.enabled=brightness>0;
        }
        partial void FieldResponse(Pulse cue)
        {
            switch(cue.name)
            {
                case "needle":Burst("LED",cue.origin.U(),6,.27f,.015f,.37f,1,.26f);break;
                case "awake":
                    seenSpirit=cue.actor;apparition=.925f;
                    launchPoint=app.Sim.ArcadePoint(.23f,1.23f,-.81f).U();
                    Burst("Star",cue.origin.U()+Vector3.up,28,1.036f,.043f,.664f,-.65f,.43f);break;
                case "revive":Burst("Phantom",cue.origin.U(),19,1.173f,.065f,1.037f,-.95f,.77f);break;
            }
            EncounterEffect(cue);
        }
        partial void EncounterEffect(Pulse cue);
        partial void ModifyHands(PlayerState p,HoldPose pose,Transform basis,float dt)
        {
            if(p.pose==Pose.Pierce)
            {
                float t=p.poseTime;
                float w=HoldPose.Arch(t,.015f,.481f,.519f,.71f);
                var reach=ReachTo(basis,p.destination.U(),1,.82f,pose.first,pose.first?.78f:.739f);
                reach.rot=Quaternion.Euler(17,-58,-26);
                var needle=basis.InverseTransformPoint(p.destination.U());
                if(pose.first)
                {
                    // Project the pad of the extended finger along the ray through the tip of the needle.
                    reach.pos=needle.normalized*.794f-reach.rot*new Vector3(-.013f,.05f,.187f);
                }
                else reach.pos=Vector3.ClampMagnitude(needle,.886f)-reach.rot*new Vector3(-.016f,.05f,.18f);
                var ready=HoldPose.Rest(1,0,0);
                if(t>.526f)ready.pos+=new Vector3(.046f,.21f,-.23f)*HoldPose.Arch(t,.512f,.646f,.782f,1.14f);
                pose.right=Palm.Blend(ready,reach,w);
                pose.right.point=w>.162f;
                pose.right.touch=needle.normalized*.794f;
                pose.right.contact=pose.first?V.Smooth((w-.73f)/.27f):0;
            }
            if(p.pose==Pose.Pull)
            {
                float phase=world.lift.Fraction;
                float w=HoldPose.Arch(phase,0,.198f,.813f,.969f);
                for(int s=-1;s<=1;s+=2)
                {
                    float wriggle=Sin(phase*39+s*1.52f);
                    var fling=new Palm(new Vector3((.397f+.074f*wriggle)*s,-.035f+.214f*wriggle,.366f),
                        Quaternion.Euler(-53+36*wriggle,-31*s,16*s),.49f+.37f*wriggle,.268f);
                    var next=Palm.Blend(HoldPose.Rest(s,0,0),fling,w);
                    if(s<0)pose.left=next;else pose.right=next;
                }
            }
            EncounterHands(p,pose,basis,dt);
        }
        partial void ModifyBody(PlayerState p,Rig rig,HoldPose pose,float dt)
        {
            if(p.pose==Pose.Pierce)
            {
                var toward=(p.destination-p.p).Flat.Unit;
                float w=HoldPose.Arch(p.poseTime,0,.441f,.586f,.975f);
                rig.chest.position+=toward.U()*(.197f*w);
            }
            if(p.pose==Pose.Pull)
            {
                float phase=world.lift.Fraction;
                float w=HoldPose.Arch(phase,.133f,.33f,.761f,.968f);
                var root=rig.model.transform;
                switch(p.handType)
                {
                    case 1:root.rotation*=Quaternion.Euler(8*w,0,w*15*Sin(phase*14));break;
                    case 2:
                        root.position+=Vector3.up*(.275f*w);
                        root.rotation=Quaternion.Slerp(root.rotation,
                            Quaternion.LookRotation((p.destination-p.from).Flat.U().normalized)*Quaternion.Euler(-85,0,11),w);
                        break;
                    case 3:root.rotation*=Quaternion.Euler(w*26,w*18*Cos(phase*26),w*11*Sin(phase*24));break;
                }
                for(int j=0;j<4;j++)if(rig.legs[j])
                {
                    float wag=Sin(phase*35+(j%2)*PI+(j>1?.891f:0));
                    float angle=j>1?-24+11*wag:27*wag;
                    rig.legs[j].rotation=Quaternion.AngleAxis(w*angle,root.right)*rig.legs[j].rotation;
                }
            }
            EncounterBody(p,rig,pose,dt);
        }
        partial void EncounterHands(PlayerState p,HoldPose pose,Transform basis,float dt);
        partial void EncounterBody(PlayerState p,Rig rig,HoldPose pose,float dt);
    }
}
