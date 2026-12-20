using System;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    internal sealed partial class Orchestra
    {
        // A bounded number of independent voices even if all fifty enemies meet at the gate.
        // Timestamps and states come from the host. A hit is never sent as a separate network event.
        const int Alarms=3,Marches=2,Boxes=2,Slots=Alarms+Marches+Boxes;
        readonly Player[] bands=new Player[Slots];
        readonly Enemy[] closest=new Enemy[Slots];
        readonly float[] distances=new float[Slots];

        void StopBand(Player channel)
        {
            if(channel?.key==null)return;
            channel.output.Stop();channel.paused=false;
            channel.key=null;channel.owner=0;
        }
        void SilenceBand()
        {
            foreach(var channel in bands)StopBand(channel);
        }
        void Reserve(Enemy e,float d,int begin,int count)
        {
            int k=begin+count-1;
            if(d>=distances[k])return;
            while(k>begin && d<distances[k-1])
            {
                distances[k]=distances[k-1];
                closest[k]=closest[k-1];
                --k;
            }
            distances[k]=d;
            closest[k]=e;
        }
        void Instruments(bool active)
        {
            var eye=app.Stage.eye;
            if(!active || !eye || !Ready){SilenceBand();return;}
            if(app.Stopped)
            {
                foreach(var channel in bands)
                    if(channel?.key!=null && !channel.paused){channel.output.Pause();channel.paused=true;}
                return;
            }
            Vector3 ear=eye.transform.position;
            for(int i=0;i<Slots;i++){closest[i]=null;distances[i]=float.MaxValue;}
            var world=app.World;
            foreach(var e in world.enemies)
            {
                if(!e.Alive || e.Frozen(world.tick))continue;
                int group=e.breed==Breed.Drummer?(e.mind==Mind.Alarm?1:e.mind==Mind.Chase && e.target>0?2:0)
                    :e.breed==Breed.Clown && e.mind==Mind.Disguised?3:0;
                if(group==0)continue;
                float d=(e.Center.U()-ear).sqrMagnitude;
                if(group==1 && d<625)Reserve(e,d,0,Alarms);
                if(group==2 && d<196)Reserve(e,d,Alarms,Marches);
                if(group==3 && d<169)Reserve(e,d,Alarms+Marches,Boxes);
            }
            for(int i=0;i<Slots;i++)
            {
                var e=closest[i];
                if(e==null){StopBand(bands[i]);continue;}
                bool roll=i<Alarms,box=i>=Alarms+Marches;
                string clip=roll?"rataplan":box?"musicBox":"quickstep";
                // When two players or enemies cross paths, preserve the sample position on both voices.
                for(int j=i+1;j<Slots;j++)
                    if(bands[j]?.key==clip && bands[j].owner==e.id){(bands[i],bands[j])=(bands[j],bands[i]);break;}
                var p=bands[i]??=MakePlayer("Механизм "+(i+1));
                var src=p.output;
                var r=library[clip];
                bool start=p.key!=clip || p.owner!=e.id;
                if(start)
                {
                    StopBand(p);
                    p.key=clip;p.owner=e.id;p.bus=Bus.Effects;
                    src.clip=r.clip;src.loop=true;src.priority=roll?79:135;
                    src.spatialBlend=1;src.maxDistance=roll?25:box?13:14;
                }
                src.transform.position=e.Center.U();
                src.pitch=e.Tempo(world.tick,app.Rules.staff.schools.frost);
                src.volume=(roll?1.06f:box?.748f:.581f)*r.volume*Gain(Bus.Effects);
                if(p.paused){src.UnPause();p.paused=false;}
                float seconds=(e.age+(box?(e.id%11)*1.103f:0))%r.clip.length;
                // Only seek on arrival or when stalls have caused a material phase error.
                float delta=Mathf.Abs(seconds-src.time);
                if(start || Mathf.Min(delta,r.clip.length-delta)>.127f)
                    src.timeSamples=Mathf.Clamp((int)(seconds*r.clip.frequency),0,r.clip.samples-1);
                if(!src.isPlaying)src.Play();
            }
        }
    }
}
