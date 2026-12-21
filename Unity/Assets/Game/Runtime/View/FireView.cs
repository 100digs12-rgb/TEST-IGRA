using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly List<Jet> jets=new();
        readonly List<FireSurface> infernos=new();
        readonly List<FireFlight> releases=new();
        readonly List<Sunbird> birds=new();
        readonly List<CinderBurst> cinders=new();
        Sunstream sunstream;
        Sunbird Bird(int owner)
        {
            Sunbird free=null;
            foreach(var bird in birds)
            {
                if(owner!=0 && bird.charging==owner)return bird;
                if(!bird.Active)free=bird;
            }
            if(free==null){free=new Sunbird(environment.transform,sunstream);birds.Add(free);}
            free.charging=owner;free.reserved=true;
            return free;
        }
        readonly FireClip[] impacts=new FireClip[3];
        sealed class FireFlight
        {
            public float start,duration;
            public int owner,tier;
            public bool begun;
            public float scale;
            public Vector3 a,b;
            public Sunbird bird;
        }
        FireClip cup;
        readonly Mesh[] cupMesh=new Mesh[4];
        readonly Vector3[][] cupPoints=new Vector3[4][];
        readonly List<(Transform bowl,int tier)> brazier=new();
        Material embers;
        const float WickOffset=.27317f;
        static Vector3 FireScale(int tier)=>new Vector3(.94f+.026f*tier,.847f+.071f*tier,.94f+.026f*tier);
        internal int FlowCount {get;private set;}
        internal int FireFigures {get;private set;}

        void LoadFire()
        {
            embers=new Material(Resources.Load<Shader>("Fire/Embers")){name="Пламя и угли"};
            sunstream=new Sunstream();
            cup=new FireClip(Resources.Load<TextAsset>("Fire/Bowl").bytes);
            for(int i=0;i<impacts.Length;i++)impacts[i]=new FireClip(Resources.Load<TextAsset>("Fire/Impact"+i).bytes);
            for(int i=0;i<cupMesh.Length;i++)
            {
                cupMesh[i]=cup.NewMesh("Огонь в чаше "+i,out cupPoints[i]);
                cup.Sample(cupMesh[i],cupPoints[i],i*WickOffset);
            }
        }
        ItemView WithFire(ItemView piece)
        {
            if(piece.bowl)
            {
                int tier=piece.item.weapon.rarity;
                var flame=FireSurface.Place(piece.bowl,cupMesh[tier],embers);
                flame.transform.localRotation=Quaternion.Euler(0,Repeat(piece.item.id*137.51f+tier*41.42f,360),0);
                flame.transform.localScale=FireScale(tier);
                brazier.Add((piece.bowl,tier));
                piece.bowl.localRotation=Quaternion.identity;
            }
            return piece;
        }
        void FireEvent(Pulse cue)
        {
            if(cue.name=="fireCast")
            {
                var begin=cue.origin.U();
                var bird=cue.number==3?Bird(cue.actor):null;
                if(bird!=null)bird.charging=0;
                releases.Add(new FireFlight{owner=cue.actor,tier=cue.number,start=elapsed,duration=cue.strength,a=begin,b=cue.end.U(),bird=bird});
                ReleaseGrip(cue.actor,true);
                if(PointOfView?.Id==cue.actor)Shake(.057f+.018f*cue.number);
            }
            if(cue.name!="fireImpact" || (uint)cue.number>=4)return;
            StartCinders(cue);
            if(cue.number==3)return;
            var clip=impacts[cue.number];
            FireSurface fx=null;
            foreach(var old in infernos)
                if(!old.go.activeSelf && old.clip==clip){fx=old;break;}
            if(fx==null)
            {
                fx=new FireSurface(environment.transform,embers,rules.staff.stream.ultimates[cue.number],clip);
                infernos.Add(fx);
            }
            fx.age=0;fx.owner=cue.actor;
            var facing=(cue.end-cue.origin).Flat.Unit;
            var center=cue.origin.U();
            float floorY=app.Sim.map.FloorAt(cue.origin,.14f);
            // In Motion3 the feather and sickle sheets are in Blender's YZ plane
            // turned by 0.66 rad. Their normal should point back towards the caster.
            float front=cue.number>=2?(.66f*Rad2Deg-90):0;
            var tilt=Quaternion.Euler(0,facing.Heading+front,0);
            float distance=(cue.end-cue.origin).Length;
            float fit=Clamp(distance/5.6f,.421f,1);
            fx.T.localScale=Vector3.one*fit;
            center.y=Max(center.y,floorY+1.23f*fit);
            fx.T.SetPositionAndRotation(center,tilt);
            fx.go.SetActive(true);
            Burst("Flame",cue.origin.U(),7+cue.number*2,1.08f,.032f,.47f,2,1.43f);
        }
        void ShowJet(PlayerState player,Vector3 start,float scale,float dt)
        {
            Jet stream=null,free=null;
            foreach(var j in jets)
            {
                if(j.owner==player.Id){stream=j;break;}
                if(!j.Active)free=j;
            }
            if(stream==null)
            {
                stream=free;
                if(stream==null){stream=new Jet(environment.transform,embers);jets.Add(stream);}
                stream.owner=player.Id;
            }
            stream.age+=dt;
            FlowCount++;
            Vector3 end=player.aimTarget.U();
            bool close=scale<.9f;
            Vector3 forward=player.Look.U();
            if(Vector3.Dot(end-start,forward)<0)
            {
                // In contact with a wall, keep any remaining discharge on the visible side.
                start=Vector3.Lerp(player.Eye(rules).U(),end,.6f);
            }
            float weight=close?scale*.81f:1;
            stream.Draw(start,end,stream.age,weight,app.Config.particles);
            if(player.poseArg>0)
                grading.Wash(end,pigment[0],.496f,1.798f,.84f+.131f*Sin(stream.age*34.8f));
            if(Chance(43,dt))
            {
                float u=Random(.02f,.81f);
                var pos=Vector3.Lerp(start,end,u);
                sparks.Add("Glow",pos+Scatter(.18f*u),forward*Random(2,5)+Vector3.up*Random(.29f,.95f),
                    Random(.004f,.012f),.16f,.91f,3.54f);
            }
            if(player.poseArg>0 && Chance(38,dt))
            {
                Vector3 toward=(start-end).normalized;
                sparks.Add("Flame",end+toward*.06f,Scatter(.61f)+toward*.45f+Vector3.up*1.45f,.049f,.259f,.5f,2.77f);
                sparks.Add("Glow",end+toward*.09f,Scatter(.89f)+toward*.94f+Vector3.up*1.41f,.013f,.29f,3,2.14f);
            }
        }
        void FireFrame(float dt)
        {
            FlowCount=0;FireFigures=0;
            int visible=0;
            for(int j=brazier.Count-1;j>=0;j--)
            {
                var wick=brazier[j];
                if(!wick.bowl){brazier.RemoveAt(j);continue;}
                if(wick.bowl.gameObject.activeInHierarchy)visible|=1<<wick.tier;
            }
            for(int j=0;j<4;j++)if((visible&(1<<j))!=0)
                cup.Sample(cupMesh[j],cupPoints[j],Repeat(elapsed*(.959f+j*.023f)/cup.seconds+j*WickOffset,1));
            foreach(var bird in birds)if(bird.charging!=0)
            {
                var actor=world.Player(bird.charging);
                if(actor==null || !actor.connected || !actor.Alive || actor.pose!=Pose.Ultimate ||
                    actor.Held?.weapon?.rarity!=3 || !actor.Held.weapon.FireStaff || world.lift.Locked)bird.Hide();
            }
            foreach(var j in jets)
            {
                var owner=world.Player(j.owner);
                if(j.Active && (owner==null || !owner.Streaming || !owner.connected || !owner.Alive || world.lift.Locked))j.Hide();
            }
            foreach(var p in world.players)
            {
                if(!p.connected || !p.Alive || p.Held?.weapon?.FireStaff!=true || world.lift.Locked)continue;
                var kit=LinkTo(p.Id);
                var piece=kit?.piece;
                if(piece==null || !piece.bowl || !piece.root.activeInHierarchy)continue;
                float scale=FirstPerson && p==PointOfView?CameraScale:1;
                float charge=p.pose==Pose.Ultimate?Sin(PI*p.Phase):0;
                if(p.pose==Pose.Ultimate)CollectFlame(p,piece,scale,dt);
                var tr=piece.bowl;
                Vector3 lag=Vector3.up-p.Look.U()*(p.running?.36f:p.motion*.12f);
                float sway=elapsed*3.1f+p.Id*1.731f+piece.item.weapon.rarity;
                lag+=new Vector3(.049f*Sin(sway),0,.033f*Sin(1.71f*sway));
                Vector3 local=piece.shape.transform.InverseTransformDirection(lag);
                tr.localRotation=Quaternion.FromToRotation(Vector3.up,Vector3.Slerp(Vector3.up,local,p.Streaming?0:.72f));
                tr.localScale=new Vector3(1+charge*.26f,1+charge*.31f-(p.Streaming?.43f:p.running?.17f:0),1+charge*.26f);
                if(p.Streaming)
                {
                    ShowJet(p,piece.tip.position,scale,dt);
                }
            }
            for(int i=releases.Count-1;i>=0;i--)
            {
                var f=releases[i];
                if(TrackShot(f,dt))releases.RemoveAt(i);
            }
            for(int i=cinders.Count-1;i>=0;i--)
                if(Afterglow(cinders[i],dt))cinders.RemoveAt(i);
            foreach(var fx in infernos)
            {
                if(!fx.go.activeSelf)continue;
                fx.age+=dt;
                if(fx.age>=fx.clip.seconds){fx.go.SetActive(false);continue;}
                fx.clip.Sample(fx.mesh,fx.buffer,fx.age/fx.clip.seconds);
                grading.Wash(fx.go.transform.position,pigment[0],.884f,3.8f,
                    (1-V.Smooth(fx.age/(.82f*fx.clip.seconds)))*(.911f+.079f*Sin(fx.age*56)));
                FireFigures++;
            }
        }
        void ClearFire()
        {
            foreach(var stream in jets)stream.Hide();
            foreach(var fx in infernos)fx.go.SetActive(false);
            foreach(var bird in birds)bird.Hide();
            releases.Clear();cinders.Clear();
        }
        void DisposeFire()
        {
            foreach(var stream in jets)stream.Dispose();
            foreach(var fx in infernos)fx.Dispose();
            foreach(var bird in birds)bird.Dispose();
            sunstream?.Dispose();
            if(embers)Object.Destroy(embers);
            foreach(var mesh in cupMesh)if(mesh)Object.Destroy(mesh);
            brazier.Clear();
        }
    }
}
