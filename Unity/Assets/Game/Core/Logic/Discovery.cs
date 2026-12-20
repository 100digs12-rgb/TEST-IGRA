using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Abyss.Core
{
    // One square per workshop and its adjoining halves of the passages.
    [Serializable] public sealed class Chart
    {
        public uint rooms;
        public bool exit,machine,pedestal,plush;
        public int count;
        public bool Has(int index)=>index>=0 && index<32 && (rooms & (1u<<index))!=0;
        public void Add(int index)
        {
            if(index<0 || index>=32 || Has(index))return;
            rooms|=1u<<index;count++;
        }
    }

    public sealed partial class ExpeditionState
    {
        public Chart chart=new Chart();
    }

    public sealed partial class Simulation
    {
        // Only a delayed sample is replicated for the chart. The buffer stays on the host.
        sealed class Trail
        {
            readonly V[] samples;
            int head,size;
            public Trail(int length) {samples=new V[Math.Max(1,length)];}
            public void Record(PlayerState p)
            {
                if(!p.connected || !p.Alive)
                {
                    head=size=0;
                    p.mapReady=false;return;
                }
                p.mapReady=size==samples.Length;
                if(p.mapReady)p.trail=samples[head];
                else size++;
                samples[head]=p.p;
                if(++head==samples.Length)head=0;
            }
        }
        readonly Dictionary<int,Trail> trails=new Dictionary<int,Trail>();
        partial void ResetDiscovery()
        {
            trails.Clear();
            Raid.chart=new Chart();
            foreach(var p in Players){p.trail=default;p.mapReady=false;}
        }
        bool Spotted(PlayerState p,V target,string volume=null,float distance=19)
        {
            V eye=p.Eye(rules),delta=target-eye;
            float sqr=delta.Sqr;
            if(sqr>distance*distance)return false;
            V dir=p.front?V.Look(p.yaw+180,-p.pitch*.45f-6):p.Look;
            float dot=V.Dot(dir,delta);
            if(dot<=0 || dot*dot<sqr*.394f)return false;
            float height=V.Dot(delta,V.Look(dir.Heading,dir.Pitch+90));
            if(MathF.Abs(height)>dot*.725f+.11f)return false;
            return map.Visible(eye,target,volume);
        }
        partial void Discover()
        {
            var c=Raid.chart;
            foreach(var p in Players)
            {
                if(!trails.TryGetValue(p.Id,out var trail))trails.Add(p.Id,trail=new Trail(Ticks(Field.mapDelay)));
                trail.Record(p);
                if(!p.connected || !p.Alive)continue;
                bool inside=Layout.InCabin(p.p);
                p.seenRoom=inside?Plan.entrance:Plan.Index(p.p);
                c.Add(p.seenRoom);
                if(!c.exit && (inside || Spotted(p,Layout.Gate+V.Up*1.43f,"Lift")))c.exit=true;
                if(!c.machine && Spotted(p,Plan.Console,"Arcade"))c.machine=true;
                if(!c.pedestal && (Power || Spotted(p,Plan.pedestal+1.23f*V.Up,"Pedestal")))c.pedestal=true;
                if(!c.plush && (Raid.carrier!=0 || Power || Raid.toy!=null && Spotted(p,Plan.toy.WithY(.37f),"Pile"+Plan.pile)))c.plush=true;
                foreach(var b in Raid.boxes)
                    if(!b.found && !b.Open && (b.owner==p.Id || (p.p-b.p).Sqr<=361 && Spotted(p,b.p+V.Up*.8f,b.Volume)))b.found=true;
                foreach(var d in Drops)
                    if(!d.found && (d.item.kind==Kind.Soul || d.item.kind==Kind.Toy) && Spotted(p,d.p)) d.found=true;
            }
        }
    }
}
