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
        sealed class Glint
        {
            public int owner,rank;
            public School school;
            public bool great;
            public Vector3 start,stop,hit,foothold,up,axis,side;
            public float[] reach;
            public bool begun;
            public float actorScale;
            public float age,lifetime;
        }
        sealed class Medic
        {
            public Wisp actor;
            public Vector3 start,position,direction;
            public int seen;
            public float bank;
            public readonly SpiritWake tail=new SpiritWake();
        }
        readonly Stack<Medic> resting=new Stack<Medic>(8);
        readonly List<Glint> glints=new List<Glint>();
        readonly Dictionary<int,Medic> medics=new Dictionary<int,Medic>();
        readonly List<int> retired=new List<int>();
        readonly List<(int player,float end)> marks=new List<(int,float)>();
        static readonly string[] auraNames={"Flame","Frost","Leaf","Star","Leaf"};
        static readonly string[] jewelNames={"Rim0","Rim1","Rim2","Rim3"};
        public float Confirmation { get; private set; }
        public bool StrongHit { get; private set; }
        Equipment LinkTo(int id)
        {
            if(FirstPerson && id==PointOfView?.Id)return hands;
            return rigs.TryGetValue(id,out var rig)?rig.gear:null;
        }
        internal Vector3 Nozzle(int id,Vector3 fallback)
        {
            ItemView piece=LinkTo(id)?.piece;
            return piece?.tip && piece.root.activeInHierarchy?piece.tip.position:fallback;
        }
        partial void AdditionalEffect(Pulse cue)
        {
            if(cue.name=="fireCast" || cue.name=="fireImpact")FireEvent(cue);
            switch(cue.name)
            {
                case "spell":
                case "burst":
                    var owner=world.Player(cue.actor);
                    if(owner==null)break;
                    bool great=cue.name=="burst";
                    ReleaseGrip(cue.actor,great);
                    if(owner==PointOfView)Shake(great?.193f:.046f);
                    glints.Add(new Glint{owner=cue.actor,rank=(int)cue.strength,school=(School)cue.number,
                        great=great,age=0,lifetime=great?rules.magic.For((School)cue.number).burst_s:rules.magic.shotFade_s,
                        start=cue.origin.U()+owner.Look.U()*.66f,stop=cue.end.U()});
                    break;
                case "confirm":
                    if(cue.actor==me.Id){Confirmation=.194f;StrongHit=cue.number!=0;}
                    break;
                case "spirit":
                    bool local=PointOfView?.Id==cue.actor && FirstPerson;
                    float k=local?CameraScale:1;
                    Burst("Phantom",Nozzle(cue.actor,cue.origin.U()),cue.number==0?11:5,.35f*k,.022f*k,.371f,-.41f*k,.18f*k);
                    break;
                case "heal":
                    marks.Add((cue.actor,elapsed+rules.magic.life.burst_s));
                    break;
                case "fadeSpirit":Burst("Phantom",cue.origin.U(),13,.65f,.023f,.46f,-.33f,.2f);break;
                case "tick":Burst(auraNames[cue.number],cue.origin.U(),6,.45f,.031f,.44f,-.3f,.62f);break;
                case "thaw":case "freeze":Burst("Frost",cue.origin.U(),25,1.66f,.055f,.65f,6,1.61f);break;
            }
            FieldEffect(cue);
        }
        partial void FieldEffect(Pulse cue);
        void DrawArc(string surface,Vector3 center,Vector3 right,Vector3 up,float span,float start,float width,float r,int steps=18)
        {
            Vector3 a=center+(Cos(start)*right+Sin(start)*up)*r;
            for(int j=1;j<=steps;j++)
            {
                float t=start+span*j/steps;
                Vector3 b=center+(Cos(t)*right+Sin(t)*up)*r;
                sparks.Line(surface,a,b,eye.transform.position,width,width);
                a=b;
            }
        }
        void DrawCross(Vector3 center,float size,string mat)
        {
            if(size<.004f)return;
            cameos.Add(Accent.Aid,center,eye.transform.rotation*Quaternion.AngleAxis(180,Vector3.up),size,1,
                mat=="Leaf"?.82f:.36f);
        }
        void SpiritFrame(Spirit s,float dt)
        {
            if(!medics.TryGetValue(s.id,out var m))
            {
                m=resting.Count>0?resting.Pop():new Medic{actor=new Wisp(art.Place("Medic",room.transform,s.p.U()),true)};
                m.actor.root.gameObject.SetActive(true);
                m.start=Nozzle(s.caster,s.p.U());
                m.direction=(s.p.U()-m.start).normalized;
                m.bank=0;m.tail.Reset();
                medics.Add(s.id,m);
            }
            m.seen=Time.frameCount;
            float age=(world.tick-s.start)*rules.Dt;
            bool first=s.caster==PointOfView?.Id && FirstPerson;
            float a=V.Smooth(age/.162f),phase=elapsed*8.46f+s.id;
            PlayerState q=world.Player(s.target);
            Vector3 p=s.p.U(),goal=q==null?p+s.toward.U():app.Sim.Heart(q).U();
            float dist=Vector3.Distance(goal,p);
            float k=(.766f+.06f*s.rarity)*V.Smooth(dist/.514f)*(s.inside?.42f:1);
            Vector3 toward=(goal-p).normalized;
            if(toward.sqrMagnitude<.0001f)toward=Vector3.forward;
            if(m.direction.sqrMagnitude<.01f)m.direction=toward;
            var side=Vector3.Cross(Vector3.up,toward);
            float roll=Vector3.Dot(side,m.direction);
            m.direction=Vector3.Slerp(m.direction,toward,1-Exp(-dt*17));
            m.bank=Lerp(m.bank,roll*38+6*Sin(phase*.61f),1-Exp(-dt*9));
            float hands=1-V.Smooth((dist-.295f)/1.13f);
            Vector3 offset=Vector3.up*(.08f*Sin(phase*1.25f)+.134f)+side*.111f*Cos(phase*.83f);
            m.position=Vector3.Lerp(m.start,p,a)+offset*(k*a*(1-hands));
            var tr=m.actor.root;
            tr.localScale=Vector3.one*k*(first?Lerp(.16f,1,Clamp01(age/.228f)):1);
            var rotation=Quaternion.LookRotation(m.direction,Abs(m.direction.y)>.999f?Vector3.forward:Vector3.up);
            tr.SetPositionAndRotation(m.position,rotation*Quaternion.Euler(12*(1-hands),0,m.bank)*m.actor.Facing);
            m.actor.Pose(phase,hands,m.bank);
            if(s.inside)m.tail.Reset();
            else m.tail.Draw(this,m.actor.Tail,k,dt);
            if(!s.inside && Chance(26,dt))
                sparks.Add("Phantom",m.actor.Tail+Scatter(.028f),-toward*.69f,.026f*k,.36f,-.44f);
            if(s.inside || k<.001f)return;
            if(hands>0)
            {
                for(int i=0;i<2;i++)
                {
                    Vector3 palm=m.actor.Palm(i);
                    var end=Vector3.Lerp(palm,goal,hands*hands);
                    var mid=(palm+end)*.5f+side*(Sin(phase*2+i*PI)*.061f);
                    float w=.021f*k*hands;
                    var lit=Bright(pigment[(int)School.Heal],1.381f*hands);
                    var gold=Bright(filigree[(int)School.Heal],.885f*hands);
                    Thread(palm,mid,lit,gold,w*2,w*1.41f);
                    Thread(mid,end,gold,lit,w*1.41f,.25f*w);
                    Twinkle(end,.135f*k*hands,gold,1.19f,phase);
                }
            }
        }
        void Status(Enemy e,float dt)
        {
            var c=e.Center.U();
            if(e.Frozen(world.tick))
            {
                float radius=e.Radius*1.3f;
                for(int i=0;i<9;i++)
                {
                    var a=e.p.U()+new Vector3(Cos(i*.698f),0,Sin(i*.698f))*radius;
                    var direction=(a-e.p.U()).normalized;
                    float height=e.Height*(.181f+.229f*Abs(Sin(i*14)));
                    var rot=Quaternion.FromToRotation(Vector3.up,(Vector3.up+direction*.231f).normalized);
                    cameos.Add(Accent.IceBlade,a-direction*radius*.32f,rot*Quaternion.Euler(0,i*117,0),height,1.12f,.4f);
                }
            }
            if(e.slowed>world.tick && Chance(13,dt))
                sparks.Add("Frost",c+Scatter(e.Radius),Vector3.down*.31f,.031f,.75f,.5f);
            foreach(var a in e.ailments)
                if(Chance(10+5*a.stacks,dt))
                    sparks.Add(auraNames[(int)a.type],c+Scatter(e.Radius),Vector3.up*.63f,.033f,.64f,-.77f,2);
        }
        partial void MoreEffects(float dt)
        {
            FireFrame(dt);
            Confirmation=Max(0,Confirmation-dt);
            for(int i=glints.Count-1;i>=0;i--)
            {
                var g=glints[i];
                Trail(g);
                g.age+=dt;
                if(g.age>=g.lifetime)glints.RemoveAt(i);
            }
            foreach(var p in world.players)ChargeEffect(p,dt);
            foreach(var e in world.enemies)if(e.Alive)Status(e,dt);
            foreach(var s in world.spirits)SpiritFrame(s,dt);
            retired.Clear();
            foreach(var entry in medics)if(entry.Value.seen!=Time.frameCount)
            {
                Burst("Phantom",entry.Value.position,6,.35f,.021f,.31f,-.45f);
                var actor=entry.Value.actor.root.gameObject;
                if(resting.Count<12){actor.SetActive(false);resting.Push(entry.Value);}
                else Object.Destroy(actor);
                retired.Add(entry.Key);
            }
            foreach(int id in retired)medics.Remove(id);
            for(int i=marks.Count-1;i>=0;i--)
            {
                var m=marks[i];var player=world.Player(m.player);
                float left=m.end-elapsed;
                if(player==null || left<=0){marks.RemoveAt(i);continue;}
                bool local=FirstPerson && PointOfView==player;
                Vector3 chest=app.Sim.Heart(player).U()+V.Look(player.yaw).U()*.354f;
                Vector3 center=local?eye.transform.TransformPoint(.01f,-.157f,.326f):chest;
                float k=local?.208f:1;
                grading.Wash(chest,pigment[(int)School.Heal],.33f,1.62f,V.Smooth(left/.48f));
                DrawCross(center,.12f*V.Smooth(left/.32f)*k,"Leaf");
                for(int j=0;j<4;j++)
                {
                    float t=(rules.magic.life.burst_s-left)*(1.37f+j*.14f);
                    if(t>1)continue;
                    var pos=center+eye.transform.right*(k*Sin(j*3.89f+2.3f)*(.18f+t*.086f))+eye.transform.up*(t*.52f*k);
                    DrawCross(pos,.058f*k*(1-t),"GreenText");
                }
            }
            AreaEffects(dt);
        }
        partial void AreaEffects(float dt);
        partial void ClearRoomEffects()
        {
            ClearFire();
            glints.Clear();medics.Clear();resting.Clear();marks.Clear();Confirmation=0;
            ClearAreaEffects();
        }
        partial void ClearAreaEffects();
    }
}
