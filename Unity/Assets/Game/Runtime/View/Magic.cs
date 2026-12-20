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
            public Vector3 start,stop;
            public float age,lifetime;
        }
        sealed class Medic
        {
            public GameObject go;
            public Transform left,right,cap;
            public Quaternion l,r,c;
            public Vector3 start,position;
            public int seen;
        }
        readonly List<Glint> glints=new List<Glint>();
        readonly Dictionary<int,Medic> medics=new Dictionary<int,Medic>();
        readonly List<int> retired=new List<int>();
        readonly List<(int player,float end)> marks=new List<(int,float)>();
        static readonly string[] auraNames={"Flame","Frost","Pink","Star","Leaf"};
        static readonly string[] jewelNames={"Rim0","Rim1","Rim2","Rim3"};
        public float Confirmation { get; private set; }
        public bool StrongHit { get; private set; }
        Equipment LinkTo(int id)
        {
            if(FirstPerson && id==PointOfView?.Id)return hands;
            return rigs.TryGetValue(id,out var rig)?rig.gear:null;
        }
        Vector3 Nozzle(int id,Vector3 fallback)
        {
            ItemView piece=LinkTo(id)?.piece;
            return piece?.tip && piece.root.activeInHierarchy?piece.tip.position:fallback;
        }
        partial void AdditionalEffect(Pulse cue)
        {
            switch(cue.name)
            {
                case "spell":
                case "burst":
                    var owner=world.Player(cue.actor);
                    if(owner==null)break;
                    var gear=LinkTo(cue.actor);
                    if(gear!=null)gear.kick=1;
                    bool great=cue.name=="burst";
                    if(owner==PointOfView)Shake(great?.193f:.046f);
                    glints.Add(new Glint{owner=cue.actor,rank=(int)cue.strength,school=(School)cue.number,
                        great=great,age=0,lifetime=great?.515f:.201f,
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
                    marks.Add((cue.actor,elapsed+.64f));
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
            Vector3 r=eye.transform.right*size,u=eye.transform.up*size;
            Vector3 x=r*.31f,y=u*.31f;
            sparks.Quad(mat,center-r-y,center-r+y,center+r+y,center+r-y);
            sparks.Quad(mat,center-u-x,center-u+x,center+u+x,center+u-x);
        }
        void ChargeEffect(PlayerState p,float dt)
        {
            if(p.pose!=Pose.Shoot && p.pose!=Pose.Ultimate && p.pose!=Pose.Summon)return;
            var weapon=(p.visual??p.Held)?.weapon;
            if(weapon==null)return;
            Vector3 tip=Nozzle(p.Id,p.Eye(rules).U()+Vector3.up*.487f);
            float k=FirstPerson && p==PointOfView?CameraScale:1;
            string surface=auraNames[(int)weapon.school];
            bool normal=p.pose==Pose.Shoot;
            float radius=k*(normal?.175f:.258f);
            if(Chance((normal?22:47)+weapon.rarity*5,dt))
            {
                var off=Scatter(radius);
                sparks.Add(surface,tip+off,-off*5,k*(normal?.014f:.023f),.21f,-k*.68f,1.76f);
            }
            if(!normal||weapon.rarity>=2)
            {
                int n=normal?1:3;
                for(int i=0;i<n;i++)
                    DrawArc(i==1?"Star":surface,tip,eye.transform.right,eye.transform.up,1.34f,elapsed*8+i*2.0944f,k*.008f,radius,7);
            }
        }
        void Trail(Glint g)
        {
            bool first=g.age==0;
            Vector3 eyePos=eye.transform.position;
            int rank=g.rank;
            var surface=auraNames[(int)g.school];
            if(first)
            {
                g.start=Nozzle(g.owner,g.start);
                float closeScale=FirstPerson && g.owner==PointOfView?.Id?CameraScale:1;
                Burst(surface,g.start,6+rank,.64f*closeScale,.023f*closeScale,.22f,-closeScale*.87f,.11f*closeScale);
                var offset=(g.start-g.stop).normalized*.046f;
                Burst(surface,g.stop+offset,(g.great?26:9)+rank*3,g.great?2.36f:1.04f,g.great?.062f:.032f,.53f,2,.81f);
                if(rank>0)Burst(jewelNames[rank],g.stop+offset,rank*4,1.26f,.021f,.614f,4,1.38f);
                if(g.great)Burst("Star",g.stop+offset,21,2.38f,.04f,.46f,3,1.15f);
            }
            float t=Clamp01(g.age/g.lifetime);
            float u=Clamp01(g.age/(g.great?.205f:.14f));
            var delta=g.stop-g.start;
            float length=delta.magnitude;
            if(length<.0001f)return;
            var dir=delta/length;
            Vector3 side=Vector3.Cross(dir,Vector3.up).normalized;
            Vector3 vert=Vector3.Cross(side,dir);
            float weight=(g.great?.038f:rank<0?.008f:.016f+rank*.0028f)*(1-u);
            if(u<1)
            {
                int parts=Clamp(CeilToInt(length*1.7f),6,34);
                Vector3 a=g.start+delta*(u*u*.82f);
                for(int j=1;j<=parts;j++)
                {
                    float f=Lerp(u*u*.82f,1,j/(float)parts);
                    float sway=Sin(f*PI)*Min(.076f,length*.028f)*(g.great?1.84f:1);
                    var center=g.start+delta*f;
                    float swing=11*f-12*t;
                    Vector3 b=g.school switch {
                        School.Rage=>center+side*sway*Sin(j*11.41f)+vert*sway*Cos(j*5.2f),
                        School.Fire=>center+vert*(Sin(swing)*sway*.56f),
                        School.Poison=>center+vert*sway*1.77f+side*(Sin(swing)*sway),
                        School.Heal=>center+(vert*Sin(swing)+side*Cos(swing))*sway,
                        _=>center};
                    float w=weight*(.27f+.7f*Sqrt(f));
                    sparks.Line(surface,a,b,eyePos,w*.75f,w);
                    if(g.great || rank>=2)
                    {
                        var off=side*sway*Sin(swing+1.4f)+vert*sway*Cos(swing+1.4f);
                        sparks.Line(g.great?"Star":jewelNames[rank],center+off,center+off+dir*Min(.138f,length/parts),eyePos,w*.41f,0);
                    }
                    if(first && rank>0 && j%2==0)sparks.Add(surface,b,Scatter(.251f),.013f,.283f,0);
                    a=b;
                }
            }
            if(!g.great || g.school==School.Rage)return;
            var data=rules.staff.schools.Get(g.school);
            float rise=1-(1-t)*(1-t);
            Vector3 ground=g.stop;
            float floor=app.Sim.map.FloorAt(ground.Sim(),.01f);
            ground.y=Min(ground.y,Max(floor,g.stop.y-1.6f))+.081f;
            float radius=g.school==School.Fire?data.wave_m:data.radius_m;
            for(int i=0;i<9;i++)
            {
                float theta=i*(PI*2/9)+.6f*t;
                DrawArc(surface,ground,Vector3.right,Vector3.forward,.58f,theta,.051f*(1-t),radius*rise,5);
                if(t<.75f)DrawArc(g.school==School.Fire?"Star":surface,ground+Vector3.up*.07f,Vector3.right,Vector3.forward,
                    .376f,theta+.2f,.029f*(1-t),data.radius_m*rise*.84f,4);
            }
        }

        void SpiritFrame(Spirit s)
        {
            if(!medics.TryGetValue(s.id,out var m))
            {
                m=new Medic{go=art.Place("Medic",room.transform,s.p.U())};
                m.left=m.go.Part("Medic.WingL");m.right=m.go.Part("Medic.WingR");m.cap=m.go.Part("Medic.Cap");
                m.l=m.left.localRotation;m.r=m.right.localRotation;m.c=m.cap.localRotation;
                m.start=Nozzle(s.caster,s.p.U());
                medics.Add(s.id,m);
            }
            m.seen=Time.frameCount;
            float age=(world.tick-s.start)*rules.Dt;
            bool first=s.caster==PointOfView?.Id && FirstPerson;
            float a=V.Smooth(age/.162f);
            float fn=elapsed*24+s.id;
            PlayerState q=world.Player(s.target);
            Vector3 p=s.p.U();
            float dist=q==null?1:V.Distance(app.Sim.Heart(q),s.p);
            float k=.75f*V.Smooth(dist/.784f)*(s.inside?.42f:1);
            Vector3 side=Vector3.Cross(s.toward.U(),Vector3.up).normalized;
            Vector3 offset=Vector3.up*(.08f*Sin(fn*.45f)+.134f)+side*.111f*Cos(fn*.31f);
            var position=Vector3.Lerp(m.start,p,a)+offset*(k*a);
            var tr=m.go.transform;
            tr.localScale=Vector3.one*k*(first?Lerp(.16f,1,Clamp01(age/.228f)):1);
            Vector3 toward=s.toward.U();
            if(toward.sqrMagnitude<.0001f)toward=Vector3.forward;
            tr.SetPositionAndRotation(position,Quaternion.LookRotation(toward,Vector3.up)*Quaternion.Euler(18,0,9*Cos(fn*.53f)));
            m.position=position;
            m.left.localRotation=m.l*Quaternion.Euler(0,29*Sin(fn),0);
            m.right.localRotation=m.r*Quaternion.Euler(0,-29*Sin(fn),0);
            m.cap.localRotation=m.c*Quaternion.Euler(7*Cos(fn*.53f),5*Sin(fn*.39f),0);
            if(Chance(30,app.Frame))sparks.Add("Phantom",position+Scatter(.061f),-toward*.69f,.026f*k,.36f,-.44f);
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
                    sparks.Line("Frost",a,a+Vector3.up*(e.Height*(.217f+.231f*Abs(Sin(i*14)))),eye.transform.position,radius*.14f,0);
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
            foreach(var s in world.spirits)SpiritFrame(s);
            retired.Clear();
            foreach(var entry in medics)if(entry.Value.seen!=Time.frameCount)
            {
                Burst("Phantom",entry.Value.position,6,.35f,.021f,.31f,-.45f);
                Object.Destroy(entry.Value.go);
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
                DrawCross(center,.12f*V.Smooth(left/.32f)*k,"Leaf");
                for(int j=0;j<4;j++)
                {
                    float t=(.64f-left)*(1.37f+j*.14f);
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
            glints.Clear();medics.Clear();marks.Clear();Confirmation=0;
            ClearAreaEffects();
        }
        partial void ClearAreaEffects();
    }
}
