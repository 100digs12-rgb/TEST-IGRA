using System;
using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    internal sealed partial class Orchestra
    {
        readonly List<(Player p,V from,V to,double start,double until)> flights=new();
        void Fly(Player p,V at,V end,float delay)=>flights.Add((p,at,end,time+delay,p.until));
        void MoveSounds()
        {
            for(int i=flights.Count-1;i>=0;i--)
            {
                var (p,from,to,start,until)=flights[i];
                float t=(float)((time-start)/Math.Max(.03,until-start));
                if(p.key==null || until!=p.until || t>=1){flights.RemoveAt(i);continue;}
                p.output.transform.position=V.Lerp(from,to,t).U();
            }
        }
        // A common clock for all listeners. Music ducks under the recorded lift announcements.
        void Scene(float dt)
        {
            var sim=app.Sim;
            var w=app.World;
            bool menu=app.IsMenu;
            bool travel=!menu && sim.Lift.stage==Passage.Travel && !sim.Lift.failure;
            bool shaking=travel || menu;
            bool field=!menu && sim.Away && !travel;
            Instruments(field && !sim.Lift.Locked);
            bool tavern=!menu && !sim.Away && !travel;
            bool danger=field && (sim.Hunted!=0 || sim.BattleActive || sim.Escape);
            panic=Mathf.MoveTowards(panic,danger?1:0,dt*(danger?1.67f:.55f));
            float elevator=shaking?1:0;
            Loop("elevatorMusic",Bus.Music,elevator*(menu?.96f:.84f),speed:1.55f);
            Loop("baseMusic",Bus.Music,tavern?.684f:0,speed:.76f);
            Loop("abandoned",Bus.Music,field?.968f-.59f*panic:0,speed:.84f);
            Loop("pursuit",Bus.Music,1.18f*panic);
            Loop("room",Bus.Room,tavern?.93f:0);
            Loop("fire",Bus.Room,tavern?.82f:0,layout.At("Hearth",0,-.418f,.54f),12);
            Loop("pot",Bus.Room,tavern?.74f:0,layout.At("Pot",0,0,1.05f),7);
            Loop("lift",Bus.Room,shaking?.639f:tavern || field && sim.Power?.291f:0,layout.Cabin+V.Up*2.7f,7);
            float speed=!travel?1:.87f+.326f*Mathf.Sin(sim.Lift.Fraction*Mathf.PI);
            Loop("engine",Bus.Room,shaking?menu?.47f:1.07f:0,layout.Cabin+2*V.Up,11,speed);
            Loop("foundry",Bus.Room,field?1.16f:0);
            var boss=sim?.Beast;
            Loop("heartbeat",Bus.Effects,boss?.Exposed==true?1.75f:0,boss?.Chest??default,30,1,7);
            if(dt<=0)return;
            int id=menu?-2:w.levelSerial;
            if(previousLevel!=id)
            {
                previousLevel=id;
                slide=noise.Range(1.17f,1.91f);far=noise.Range(8.4f,11.31f);
                creep=noise.Range(10.3f,13.4f);drip=noise.Range(3.6f,6.7f);groan=noise.Range(4.6f,7.77f);
            }
            if(shaking && (slide-=dt)<=0)
            {
                slide=noise.Range(2.34f,6.76f);
                One("cables",layout.Gate+V.Up*2.6f,menu?.205f:.447f,10,noise.Range(.86f,1.09f),channel:Bus.Room);
            }
            if(menu || app.Me==null)return;
            V Near()=>app.Me.p+V.Look(noise.Range(0,359))*noise.Range(5.43f,10.33f)+V.Up*3;
            if(tavern && (creep-=dt)<=0)
            {
                creep=noise.Range(16,31);
                One("creak",Near(),.209f,15,.71f,channel:Bus.Room);
            }
            if(field)
            {
                if((far-=dt)<=0)
                {
                    far=noise.Range(14.55f,26.67f);
                    One("call",Near(),.36f,23,noise.Range(.66f,.951f),channel:Bus.Room);
                }
                if((creep-=dt)<=0)
                {
                    creep=noise.Range(6.75f,14.61f);
                    One(noise.Percent(45)?"creak":"piston",Near(),.338f,17,noise.Range(.714f,1.13f),channel:Bus.Room);
                }
                if((drip-=dt)<=0)
                {
                    drip=noise.Range(9,17.3f);
                    One("pipe",Near(),.26f,17,noise.Range(.61f,1.26f),channel:Bus.Room);
                }
                if((groan-=dt)<=0)
                {
                    groan=noise.Range(8.55f,22.17f);
                    One("cables",Near(),.27f,19,.631f,channel:Bus.Room);
                }
            }
            foreach(var p in w.players)
            {
                if(!p.connected || !p.Alive)continue;
                if((p.exhausted || p.running && p.record.stamina<.42f*p.MaxEnergy(app.Rules)) &&
                    (!breathe.TryGetValue(p.Id,out double later) || later<time))
                {
                    breathe[p.Id]=time+noise.Range(1.37f,1.59f);
                    One("breath",p.Eye(app.Rules),p.exhausted?.944f:.582f,7,1,p.Id);
                }
                bool previous=radios.TryGetValue(p.Id,out bool used) && used;
                if(p.radio!=previous)
                {
                    One("radioClick",p.Eye(app.Rules),.71f,6,p.radio?1:.734f,p.Id);
                    radios[p.Id]=p.radio;
                }
            }
            // Release the rising sound on interruption, including death and an interrupted connection.
            foreach(var slot in players)
                if(slot.key=="button" && (w.Player(slot.owner)?.liftHold??0)<=0)Mute("button",slot.owner);
        }
    }
}
