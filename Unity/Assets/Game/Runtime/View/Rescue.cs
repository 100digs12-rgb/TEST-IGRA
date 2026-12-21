using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class Spectre
        {
            public SpectralHand hand;
            public Transform root;
            public Light halo;
            public int seen,side;
        }
        readonly Dictionary<int,Spectre> reachers=new Dictionary<int,Spectre>();
        readonly List<Spectre> reserves=new List<Spectre>(10);
        RevivalPanel panelLife;
        SoulLight cradle;
        readonly List<Visit> visitors=new List<Visit>(10);
        sealed class Visit
        {
            public SoulLight orb;
            public int id;
            public float remaining;
            public Vector3 origin;
        }
        Light reviveGlow;
        const float SoulPass=.899f;
        Spectre Ghost(int id)
        {
            if(reachers.TryGetValue(id,out var g))return g;
            int side=id&1;
            for(int i=0;i<reserves.Count;i++)
            {
                if(reserves[i].side!=side)continue;
                g=reserves[i];reserves.RemoveAt(i);
                return reachers[id]=g;
            }
            var root=new GameObject("Призрачная рука").transform;
            root.SetParent(room.transform,false);
            var grip=new SpectralHand(art.Place(side==0?"hand0":"hand1",root,Vector3.zero));
            var glow=Lamp(root,Vector3.zero,"13d6ff",.21f,2.573f);
            return reachers[id]=new Spectre{root=root,hand=grip,halo=glow,side=side};
        }
        Vector3 SpiritHand(int id,Vector3 start,Vector3 goal,int grip,float phase,float dt,float size)
        {
            var g=Ghost(id);
            if(!g.root.gameObject.activeSelf)g.root.gameObject.SetActive(true);
            g.seen=Time.frameCount;
            bool sweep=grip==0;
            float reach=V.Smooth(phase/(sweep?.414f:.211f));
            float back=sweep?V.Smooth((phase-.476f)/.437f):0;
            float u=reach*(1-back);
            Vector3 point=Vector3.Lerp(start,goal,u);
            float arc=Sin(PI*u);
            float squeeze=HoldPose.Arch(phase,sweep?.37f:.16f,sweep?.45f:.257f,sweep?.876f:.837f,.983f);
            Vector3 delta=goal-start;
            Vector3 along=delta.sqrMagnitude>.0001f?delta.normalized:Vector3.forward;
            var horizon=Vector3.ProjectOnPlane(along,Vector3.up);
            if(horizon.sqrMagnitude<.0001f)horizon=Vector3.forward;
            var side=Vector3.Cross(Vector3.up,horizon).normalized;
            float s=g.side==0?1:-1;
            point+=arc*(Vector3.up*.92f+side*(s*.573f));
            float roll=grip==2?72*s:grip==3?46*s:s*14;
            var angle=Quaternion.LookRotation(horizon,Vector3.down)*Quaternion.Euler(
                grip==2?21:grip==3?-36:sweep?2:-8,8*s,roll+8*Sin(phase*7));
            float power=HoldPose.Arch(phase,0,.108f,.875f,.996f);
            g.hand.Close(point,angle,squeeze,size*power,elapsed*10+id,squeeze);
            var wrist=g.hand.Wrist;
            g.halo.transform.position=wrist;
            g.halo.intensity=power*(.226f+.084f*Sin(phase*17));
            if(Chance(47,dt))
            {
                var off=Scatter(size*.076f);
                sparks.Add("Phantom",wrist+off,off*.751f,Random(.02f,.049f),.476f,-.41f,1.63f);
            }
            float tension=power*Clamp01(Vector3.Distance(wrist,start)*.45f);
            if(tension<.02f)return point;
            // Each tether has both endpoints fixed. The grasp and the suspended
            // object use the same path through the apex, including the return.
            Vector3 prior=wrist;
            var bow=Vector3.up*Lerp(.54f,.113f,squeeze)+side*(.138f*s);
            int steps=Clamp(CeilToInt(delta.magnitude*2),6,20);
            for(int i=1;i<=steps;i++)
            {
                float t=i/(float)steps;
                var p=Vector3.Lerp(wrist,start,t)+(bow+side*.073f*Sin(t*12-9*elapsed+id))*Sin(t*PI);
                float width=.021f*size*tension;
                sparks.Line("Phantom",prior,p,eye.transform.position,width*(1-t)+.003f,width*(1-t));
                prior=p;
            }
            return point;
        }
        readonly List<int> vanished=new List<int>(10);
        void FoldHands()
        {
            vanished.Clear();
            foreach(var pair in reachers)
            {
                var g=pair.Value;
                if(g.seen==Time.frameCount)continue;
                g.root.gameObject.SetActive(false);
                reserves.Add(g);
                vanished.Add(pair.Key);
            }
            foreach(int id in vanished)reachers.Remove(id);
        }
#if ABYSS_QA
        internal (int count,float span) GripTest()
        {
            float far=0;
            foreach(var g in reachers.Values)far=Max(far,g.hand.Contact);
            return (reachers.Count,far);
        }
#endif
        partial void BindRoom()
        {
            if(Title || world==null)return;
            panelLife=new RevivalPanel(modules["Arcade"]);
            cradle=new SoulLight(art.Place("soul0",room.transform,panelLife.socket.position,180));
            cradle.root.gameObject.SetActive(false);
            reviveGlow=Lamp(room.transform,app.Sim.ArcadePoint(0,1.43f,-.91f).U(),"2fffd8",0,2.3f);
            PrepareCharacters();
        }
        partial void PrepareCharacters();
        partial void ResetRescue()
        {
            reachers.Clear();reserves.Clear();visitors.Clear();cradle=null;panelLife=null;reviveGlow=null;
        }
        partial void FreeCast()
        {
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
                        if(p.handType==1)grip=rig.head.position+Vector3.up*.159f;
                        else if(p.handType==2 && rig.legs[2])grip=rig.legs[2].position+rig.legs[2].up*.076f;
                        else grip=rig.chest.position+Vector3.up*.166f-rig.model.transform.forward*.163f;
                    }
                    if(FirstPerson && PointOfView==p)
                        grip=eye.transform.TransformPoint(p.handType==2?.376f:-.36f,p.handType==2?-.513f:.33f,.526f);
                    SpiritHand(p.Id,layout.At("Lift",p.Id%3*.65f-.66f,.058f,1.59f).U(),grip,
                        p.handType,lift.Fraction,dt,p.handType==1?2.425f:p.handType==2?1.49f:1.775f);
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
                    var carry=SpiritHand(-d.item.id,start,target,0,phase,dt,1.62f);
                    if(phase>.476f && dropped.TryGetValue(d.item.id,out var piece))piece.T.position=carry;
                }
            }
            FoldHands();

            if(panelLife==null)return;
            var machine=world.arcade;
            string clip=recall?"Arcade_Recall":machine.hits==1?"Arcade_Revive":"Arcade_Insert";
            float time=recall?lift.time:machine.Used?machine.time:world.tray!=null?app.Sim.Seconds("insert"):0;
            art.Pose(modules["Arcade"],clip,time);
            bool litSoul=world.tray!=null && (!machine.Used || machine.hits!=0 ||
                         machine.time>=SoulPass*app.Sim.Seconds("insert"));
            panelLife.Step(elapsed,litSoul,machine.success||recall);
            if(litSoul!=cradle.root.gameObject.activeSelf)cradle.root.gameObject.SetActive(litSoul);
            if(litSoul)
            {
                cradle.root.position=panelLife.socket.position;
                cradle.root.rotation=Quaternion.Euler(0,app.Sim.ArcadeAngle+12*Sin(elapsed*3),0);
                cradle.root.localScale=Vector3.one*.72f;
                cradle.Pulse(elapsed);
            }
            VisitFrame(dt);
            float brightness=litSoul?.92f:machine.success||recall?1.79f:0;
            reviveGlow.intensity=brightness*(1+.19f*Cos(elapsed*3.1f));
            reviveGlow.enabled=brightness>0;
        }
        partial void FieldResponse(Pulse cue)
        {
            switch(cue.name)
            {
                case "needle":Burst("LED",panelLife?.pin?panelLife.pin.position:cue.origin.U(),6,.27f,.015f,.37f,1,.26f);break;
                case "awake":
                    if(panelLife!=null)ReturnSoul(cue.actor);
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
                var contact=panelLife?.pin?panelLife.pin.position:p.destination.U();
                var reach=ReachTo(basis,contact,1,.82f,pose.first,pose.first?.78f:.739f);
                reach.rot=Quaternion.Euler(17,-58,-26);
                var needle=basis.InverseTransformPoint(contact);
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
