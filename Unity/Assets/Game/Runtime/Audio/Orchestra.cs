using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Abyss.Core;
using Object=UnityEngine.Object;

namespace Abyss
{
    internal sealed partial class Orchestra : IDisposable
    {
        enum Bus { Room, Effects, Interface, Music, Announcement }
        sealed class Record
        {
            public AudioClip clip;
            public Bus bus=Bus.Effects;
            public float volume=.57f,meters=12,variation=.053f;
            public bool official;
        }
        sealed class Player
        {
            public AudioSource output;
            public string key;
            public Bus bus;
            public double until;
            public int owner;
            public float gain,fade;
            public bool paused,pinned;
        }
        readonly GameApp app;
        readonly Transform root;
        readonly Dictionary<string,Record> library=new();
        readonly List<AudioClip> made=new();
        readonly Player[] players=new Player[25];
        readonly Dictionary<string,Player> loops=new();
        readonly Dictionary<string,double> limit=new();
        readonly Dictionary<int,double> breathe=new();
        readonly Dictionary<int,bool> radios=new();
        Task<Dictionary<string,float[]>> generating;
        Dice noise=new Dice(481439);
        float refrain,intercom,ringing,fanfare,panic;
        float slide,drip,groan,far,creep;
        double time;
        int previousLevel=-1;
        public bool Ready=>generating==null && made.Count>0;
        public int Count=>library.Count;
        public int Played {get;private set;}
        public bool IsPlaying(string name)
        {
            foreach(var p in players)if(p.key==name && p.output.isPlaying)return true;
            foreach(var p in bands)if(p!=null && p.key==name && p.output.isPlaying)return true;
            foreach(var p in flameChannels)if(p!=null && p.key==name && p.output.isPlaying)return true;
            return false;
        }
        Layout layout=>app.Rules.layout;
        public Orchestra(GameApp app)
        {
            this.app=app;
            AudioListener.volume=app.Config.master;
            root=new GameObject("Звуки").transform;
            root.SetParent(app.transform,false);
            generating=Task.Run(WorkSounds.Build);
            foreach(var clip in Resources.LoadAll<AudioClip>("Sound"))
            {
                if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
                library.Add(clip.name,new Record{clip=clip});
            }
            var table=JObject.Parse(app.Art.Table("Sounds"));
            foreach(var pair in ((JObject)table["events"]).Properties())
            {
                var j=pair.Value;
                string name=pair.Name=="crushBlank"?"crush":pair.Name;
                if(!library.TryGetValue(name,out var r))throw new InvalidOperationException("Нет WAV "+name);
                r.official=(bool?)j["approved"]??false;
                r.bus=(Bus)(int)j["bus"];
                r.meters=(float)j["radius_m"];
                r.volume=(float)j["gain"];
                r.variation=(float)j["pitch_variation"];
            }
            foreach(string name in new[]{"departure","return"})
            {
                var r=library[name];
                r.official=true;r.meters=0;r.variation=0;r.volume=.82f;r.bus=Bus.Announcement;
            }
            for(int i=0;i<players.Length;i++)players[i]=MakePlayer("Канал "+(i+1));
        }
        Player MakePlayer(string label)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(root,false);
            var src=obj.AddComponent<AudioSource>();
            src.playOnAwake=false;
            src.rolloffMode=AudioRolloffMode.Linear;
            src.dopplerLevel=0;src.spread=28;src.minDistance=1.75f;src.volume=0;
            return new Player{output=src};
        }
        void AddGenerated()
        {
            if(generating==null || !generating.IsCompleted)return;
            var work=generating;generating=null;
            if(work.IsFaulted || work.IsCanceled)
            {
                Debug.LogError("ABYSS Audio | Ошибка синтеза "+work.Exception?.GetBaseException().Message);
                return;
            }
            foreach(var pair in work.Result)
            {
                if(library.ContainsKey(pair.Key))continue; // a replacement WAV with the same name takes precedence
                var clip=AudioClip.Create(pair.Key,pair.Value.Length,1,WorkSounds.Hz,false);
                if(!clip.SetData(pair.Value,0))Debug.LogError("ABYSS Audio | Нет отсчётов "+pair.Key);
                library.Add(pair.Key,new Record{clip=clip});
                made.Add(clip);
            }
            Debug.Log($"ABYSS Audio | {library.Count-made.Count} WAV и {made.Count} синтезированных звуков");
        }
        float Gain(Bus bus)
        {
            var s=app.Config;
            float speech=1-intercom*.47f;
            float muted=1-.79f*ringing;
            switch(bus)
            {
                case Bus.Effects:return s.sfx*muted*speech*.78f;
                case Bus.Music:return s.music*(1-fanfare*.69f)*muted*speech*(1-refrain*.61f);
                case Bus.Room:return s.ambience*muted*speech*(1-fanfare*.58f)*.74f;
                case Bus.Announcement:return s.sfx;
                default:return s.ui*.81f;
            }
        }
        Player Choose(bool priority,V origin,float radius)
        {
            float best=float.MaxValue;
            Player selected=null;
            foreach(var p in players)
            {
                if(p.key==null || p.until<=time)return p;
                if(p.pinned)continue;
                float scale=p.gain;
                if(p.output.spatialBlend>0 && app.Stage.eye)
                    scale*=Mathf.Clamp01(1-Vector3.Distance(p.output.transform.position,app.Stage.eye.transform.position)/p.output.maxDistance);
                float rank=scale*(float)Math.Min(1,p.until-time);
                if(rank<best){best=rank;selected=p;}
            }
            if(priority || radius<=0 || !app.Stage.eye)return selected;
            return Vector3.Distance(origin.U(),app.Stage.eye.transform.position)<radius*(1-best)?selected:null;
        }
        void One(string key,V at,float gain=1,float range=-1,float rate=1,int owner=0,
            float delay=0,float duration=0,Bus? channel=null,float gap=.033f,bool pin=false,V end=default)
        {
            if(gain<=0 || !library.TryGetValue(key,out var r))return;
            Bus bus=channel??r.bus;
            float max=range<0?r.meters:range;
            bool priority=pin || r.official || bus==Bus.Interface;
            if(max>0 && app.Stage.eye && !r.official &&
                (at.U()-app.Stage.eye.transform.position).sqrMagnitude>(max+3)*(max+3))return;
            double clock=app.Now;
            if(gap>0 && limit.TryGetValue(key,out double next) && next>clock)return;
            var player=Choose(priority,at,max);
            if(player==null)return;
            if(gap>0)limit[key]=clock+gap;
            var src=player.output;
            src.Stop();
            src.transform.position=at.U();
            src.clip=r.clip;src.loop=false;
            src.pitch=r.official?1:Mathf.Clamp(rate*(1+noise.Range(-r.variation,r.variation)),.53f,2.1f);
            src.spatialBlend=max>0?1:0;
            if(max>0)src.maxDistance=max;
            src.priority=bus==Bus.Announcement?5:priority?39:owner==app.LocalId?82:119;
            player.key=key;player.bus=bus;player.owner=owner;player.pinned=priority;
            player.gain=gain*r.volume;player.paused=false;
            player.until=time+delay+(duration>0?Mathf.Min(duration,src.clip.length/src.pitch):src.clip.length/src.pitch)+.016;
            src.volume=player.gain*Gain(bus);
            if(delay>0)src.PlayDelayed(delay);else src.Play();
            if(end.Sqr>0)Fly(player,at,end,delay);
            Played++;
        }
        void Mute(string key,int owner=0)
        {
            foreach(var p in players)if(p.key==key && (owner==0 || p.owner==owner))
            {
                p.output.Stop();p.key=null;p.until=0;
            }
        }
        void Loop(string key,Bus bus,float amount,V at=default,float meters=0,float rate=1,float speed=1.8f)
        {
            if(!library.TryGetValue(key,out var r))return;
            if(!loops.TryGetValue(key,out var p))
            {
                if(amount<=0)return;
                loops[key]=p=MakePlayer(key);
                p.key=key;p.bus=bus;p.output.loop=true;
                p.output.clip=r.clip;p.output.priority=bus==Bus.Music?71:145;
                p.output.spatialBlend=meters>0?1:0;
                if(meters>0)p.output.maxDistance=meters;
            }
            p.fade=Mathf.MoveTowards(p.fade,amount,speed*Time.unscaledDeltaTime);
            var src=p.output;
            if(p.fade<=.00001f)
            {
                if(src.isPlaying)src.Stop();
                return;
            }
            src.transform.position=at.U();src.pitch=rate;
            src.volume=p.fade*r.volume*Gain(bus);
            if(!src.isPlaying)src.Play();
        }
        public void Update(float dt)
        {
            AddGenerated();
            AudioListener.volume=app.Config.master;
            time+=dt;
            float change=Time.unscaledDeltaTime;
            intercom=Mathf.MoveTowards(intercom,SomeoneTalking()?1:0,change*6);
            refrain=Mathf.MoveTowards(refrain,app.Paused?1:0,change*3);
            fanfare=Mathf.MoveTowards(fanfare,IsPlaying("departure")||IsPlaying("return")?1:0,change*5);
            ringing=Mathf.MoveTowards(ringing,0,dt*.57f);
            foreach(var p in players)
            {
                if(p.key==null)continue;
                var src=p.output;
                if(time>=p.until || p.bus==Bus.Interface && !src.isPlaying)
                {
                    src.Stop();p.key=null;continue;
                }
                bool pause=app.Stopped && p.bus!=Bus.Interface;
                if(pause!=p.paused)
                {
                    if(pause)src.Pause();else src.UnPause();
                    p.paused=pause;
                }
                src.volume=p.gain*Gain(p.bus);
            }
            MoveSounds();
            FlameSounds(dt);
            Scene(dt);
        }
        bool SomeoneTalking()
        {
            if(app.World==null)return false;
            foreach(var p in app.World.players)if(p.speaking)return true;
            return false;
        }
        public void Reset()
        {
            SilenceFire();
            SilenceBand();
            foreach(var p in players){p.output.Stop();p.key=null;}
            limit.Clear();flights.Clear();radios.Clear();breathe.Clear();
            ringing=panic=fanfare=0;previousLevel=-1;
        }
        public void Dispose()
        {
            SilenceFire();
            SilenceBand();
            foreach(var p in players)p.output.Stop();
            foreach(var p in loops.Values)p.output.Stop();
            foreach(var clip in made)Object.Destroy(clip);
            if(root)Object.Destroy(root.gameObject);
        }
    }

    public sealed partial class GameApp
    {
        Orchestra sound;
        partial void InitAudio(){if(!WithoutGraphics)sound=new Orchestra(this);}
        partial void TickAudio(float dt)=>sound?.Update(dt);
        partial void Play(Pulse cue)=>sound?.Play(cue);
        partial void StopAudio(){sound?.Dispose();sound=null;}
        partial void ResetAudio()=>sound?.Reset();
    }
}
