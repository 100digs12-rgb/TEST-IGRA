#if ABYSS_QA
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using Abyss.Core;
using Abyss.Inspection;

namespace Abyss
{
    public sealed partial class GameApp
    {
        Traveller visitor;
        IEnumerator<Intent> hike;
        int snapshot;
        string step="";
        long snapAt,film;
        int segment=-1;
        void RecordInterval()
        {
            if(segment<0 || samples.Count<10)return;
            samples.Sort();
            Debug.Log(FormattableString.Invariant($"ABYSS WALK TIMES #{segment}   N={samples.Count}  median={samples[samples.Count/2]:F2}ms  p95={samples[(int)(.95*samples.Count)]:F2}ms  p99={samples[(int)(.99*samples.Count)]:F2}ms  memory={Profiler.GetTotalAllocatedMemoryLong()>>20}MB managed={GC.GetTotalMemory(false)>>20}MB"));
            samples.Clear();
        }
        void FollowWalk()
        {
            int clears=suite=="cycle"?3:2;
            if(chapter==0)
            {
                if(frame==15){Rules.test.startingSeed=1;Shot("00-Start");HitUI(-344,-27);}
                if(frame==19)
                {
                    Require(page==Page.Create,"выбор слота");
                    HitUI(-316,-117);
                }
                if(frame==22)
                {
                    InsertText("Первая вылазка");
                    HitUI(320,227);
                }
                if(frame==26 && question==Question.Replace)HitUI(112,81);
                if(frame==36)
                {
                    Require(!IsMenu && activeSlot==0 && Me.Held?.Cursed==true,"создание забега");
                    visitor=new Traveller(Sim,Me.Id);
                    visitor.note=label=>{
                        Debug.Log("ABYSS WALK "+(++snapshot)+" | "+visitor.Details());
                        step=label;
                        snapAt=Sim.Now+Sim.Ticks(label=="Погоня" || label=="Дуэль Медведь"?1f:.117f);
                    };
                    hike=visitor.Run(clears,true,true).GetEnumerator();active=true;
                    Next();
                }
                return;
            }
            if(chapter==1)
            {
                if(World.levelSerial!=segment)
                {
                    RecordInterval();segment=World.levelSerial;
                }
                if(Stage.TimeInScene>2 && Sim.Lift.stage==Passage.Ground && Sim.Now>film && !IsMenu)
                    samples.Add(interval);
                if(snapAt>0 && Sim.Now>=snapAt)
                {
                    Shot(snapshot.ToString("00"));film=Sim.Now+Sim.Ticks(.45f);snapAt=0;
                }
                bool corner=Sim.Beast?.Alive==true && Me.dealt>0;
                if(corner && !step.StartsWith("Бой") && Me.dealt>320)
                {
                    Shot("Combat");step="Бой";film=Sim.Now+Sim.Ticks(.5f);
                }
                if(hike.MoveNext()){injected=hike.Current;return;}
                active=false;RecordInterval();
                var saved=files.Open(0);
                Require(saved.Available && !Sim.Away && Sim.Run.level==clears+1 && Sim.Run.trips==clears+1 &&
                    Me.record.hp==1 && saved.value.run.records[0].hp==1 && visitor.forged && visitor.foundWeapon &&
                    visitor.boxes>=1 && visitor.killed && visitor.goals==clears && visitor.usedPotion,
                    "покупки, гибель, победа, награды, ковка");
                Debug.Log($"ABYSS WALK complete {Sim.state.clock:F2}s  {visitor.travelled:F1}m  {visitor.boxes} boxes  {Sim.Run.coins} coins  {Me.record.seals} seals  L{Sim.Run.level}");
                Shot("End");ToTitle();Next();
                return;
            }
            if(frame==15)HitUI(-343,-73);
            if(frame==45)
            {
                Require(!IsMenu && !Sim.Away && Sim.Run.level==clears+1 && Sim.Run.trips==clears+1 && Me.record.hp==1,"загрузка после гибели");
                Shot("Resume");Done();
            }
        }
    }
}
#endif
