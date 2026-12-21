using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    internal sealed partial class Orchestra
    {
        static readonly string[] greatFire={"fireRupture","fireCyclone","fireSickles","firePhoenix"};
        // One persistent bed, jet and contact voice per active caster. Slots survive camera changes.
        readonly Player[] flameChannels=new Player[3*10];
        readonly int[] casters=new int[10];
        int fireScene=-1;
        public int JetStarts {get;private set;}
        public int JetEnds {get;private set;}
        public int FiresPlaying(string name)
        {
            int n=0;
            foreach(var p in flameChannels)if(p?.key==name && p.output.isPlaying)n++;
            return n;
        }
        V Source(int actor,V fallback)=>app.Stage.Nozzle(actor,fallback.U()).Sim();
        void FireCue(Pulse cue)
        {
            int id=cue.actor;
            bool self=id==app.LocalId;
            var at=Source(id,cue.origin);
            float gain=self?1:.64f;
            void Emit(string key,V pos,float length=0,V end=default)=>
                One(key,pos,gain,owner:id,duration:length,gap:self?0:.044f,end:end);
            switch(cue.name)
            {
                case "flameRaise":Emit("staffCloth",at);break;
                case "flameStart":
                    Mute("jetEnd",id);Emit("jetIgnite",at);break;
                case "fireCharge":Emit("solarPull",at,cue.strength);break;
                case "fireCast":
                    Mute("solarPull",id);
                    Emit("solarLaunch",at,cue.strength,cue.end);break;
                case "fireImpact":
                    if((uint)cue.number<4)Emit(greatFire[cue.number],cue.origin);
                    break;
            }
        }
        void SilenceFire()
        {
            foreach(var p in flameChannels)StopBand(p);
            System.Array.Clear(casters,0,casters.Length);
            fireScene=-1;
        }
        bool Armed(PlayerState p)=>p!=null && p.connected && p.Alive && p.pose!=Pose.Tether && p.Held?.weapon?.FireStaff==true;
        void Sustain(int i,int id,string key,V at,float gain,float dt)
        {
            var voice=flameChannels[i];
            if(gain<=0 && voice?.key==null)return;
            var clip=library[key];
            if(voice==null)flameChannels[i]=voice=MakePlayer("Посох "+i);
            var src=voice.output;
            if(voice.key==null)
            {
                voice.key=key;voice.owner=id;voice.fade=0;
                src.transform.position=at.U();
                src.clip=clip.clip;src.loop=true;src.maxDistance=clip.meters;
                src.spatialBlend=1;src.volume=0;
                src.pitch=1+(id%7-3)*.008f;
                src.priority=id==app.LocalId?82:158;
                src.timeSamples=(int)(src.clip.samples*noise.Range(.03f,.91f));
                src.Play();
                if(key=="jetFlow")JetStarts++;
            }
            if(voice.paused){src.UnPause();voice.paused=false;}
            if(gain>0)src.transform.position=at.U();
            voice.fade=Mathf.MoveTowards(voice.fade,gain,dt*22);
            src.volume=voice.fade*clip.volume*Gain(Bus.Effects);
            if(gain<=0 && voice.fade<=0)StopBand(voice);
        }
        void FlameSounds(float dt)
        {
            var w=app.World;
            if(w==null || !app.Ready || w.lift.Locked || !app.Stage.eye)
            {if(fireScene>=0)SilenceFire();return;}
            if(w.levelSerial!=fireScene){SilenceFire();fireScene=w.levelSerial;}
            if(app.Stopped)
            {
                foreach(var v in flameChannels)
                    if(v?.key!=null && !v.paused){v.output.Pause();v.paused=true;}
                return;
            }
            foreach(var v in players)
            {
                if(v.key!="staffCloth" && v.key!="solarPull")continue;
                var p=w.Player(v.owner);
                if(!Armed(p) || (v.key=="staffCloth"?!p.CastingFlame:p.pose!=Pose.Ultimate))StopBand(v);
                else v.output.transform.position=Source(p.Id,p.Eye(app.Rules)).U();
            }
            for(int i=0;i<casters.Length;i++)
                if(casters[i]!=0 && !Armed(w.Player(casters[i])))
                {
                    for(int j=0;j<3;j++)StopBand(flameChannels[3*i+j]);
                    casters[i]=0;
                }
            int audible=0;
            foreach(var p in w.players)if(p.Streaming && Armed(p))audible++;
            float remote=.67f/Mathf.Sqrt(Mathf.Max(1,audible));
            foreach(var p in w.players)
            {
                if(!Armed(p))continue;
                int id=p.Id,slot=System.Array.IndexOf(casters,id);
                if(slot<0)slot=System.Array.IndexOf(casters,0);
                if(slot<0)continue;
                casters[slot]=id;
                int i=slot*3;
                var source=Source(id,p.Eye(app.Rules));
                float amount=id==app.LocalId?1:remote;
                if(!p.Streaming && flameChannels[i+1]?.key!=null && flameChannels[i+1].gain>0)
                {
                    One("jetEnd",source,amount,owner:id,gap:0);JetEnds++;
                }
                Sustain(i,id,"coalBed",source,amount*(p.Streaming?.32f:1),dt);
                Sustain(i+1,id,"jetFlow",source,p.Streaming?amount:0,dt);
                Sustain(i+2,id,"jetScorch",p.aimTarget,p.Streaming && p.poseArg!=0?amount:0,dt);
                if(flameChannels[i+1]!=null)flameChannels[i+1].gain=p.Streaming?1:0;
            }
        }
    }
}
