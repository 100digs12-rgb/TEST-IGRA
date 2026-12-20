#if ABYSS_QA
using System.Linq;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        void ChartCheck()
        {
            if(IsMenu){if(frame==15)NewQA(10,51289);return;}
            if(chapter==0)
            {
                if(frame<10)return;
                Angle();
                for(int j=1;j<10;j++)
                {
                    var q=Sim.Join(new Profile{id="guest"+j,alias="Фитиль "+j});
                    if(j==1)friend=q;
                    q.Warp(Sim.Layout.Berth(j),180);
                }
                Rules.factory.treasureChance=new[]{100,100,0,0,0};
                SkipLift();
                foreach(var q in World.players)Sim.ReportLoaded(q.Id,World.levelSerial,1);
                Next();return;
            }
            if(chapter==1)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                Isolate();
                injected.held=Buttons.Map;
                Next();return;
            }
            var f=Sim.Plan;var r=Sim.Raid;
            if(chapter==2)
            {
                if(frame==7)
                {
                    Shot("First");
                    Require(r.chart.count==1 && r.chart.exit,"Открыта кабина");
                    for(int i=1;i<10;i++)
                    {
                        var p=World.players[i];var c=f.cells[(f.entrance+i)%16];
                        p.Warp(c.p,c.design*90);
                    }
                    Sim.Advance(.11);
                }
                if(frame==12)
                {
                    Shot("Some");
                    Sim.Advance(2.1);
                }
                if(frame==18)
                {
                    Shot("Allies");
                    foreach(var c in f.cells)
                    {
                        Warp(c.p,180);
                        Sim.Advance(.035);
                    }
                    foreach(var c in r.boxes)
                    {
                        Warp(c.p+c.Front*1.59f,0);AimAt(c.Clasp);
                        Sim.Command(Me.Id,injected);Sim.Advance(.048);
                    }
                    Warp(Sim.ArcadePoint(0,0,-1.7f),0);
                    AimAt(f.Console);Sim.Command(Me.Id,injected);Sim.Advance(.047);
                    Warp(f.pedestal-V.Look(f.frame*90)*1.57f,0);
                    AimAt(f.pedestal+V.Up);Sim.Command(Me.Id,injected);Sim.Advance(.037);
                    Warp(f.toy.WithY(0)+f.ToyLook*1.94f,0);
                    AimAt(f.toy.WithY(.37f));injected.held=Buttons.Map;
                    Sim.Die(friend);
                    r.coins=2089;Me.raidSeals=17;
                }
                if(frame==25)
                {
                    Shot("Full");
                    Require(r.chart.count==16 && r.chart.machine && r.chart.pedestal && r.chart.plush &&
                        r.boxes.All(c=>c.found),"Все отметки "+r.chart.count+" "+r.chart.machine+" "+r.chart.pedestal+" "+r.chart.plush+" "+r.boxes.Count(c=>c.found));
                    injected.held=Buttons.None;
                }
                if(frame==32){Shot("Loot");injected.held=Buttons.Map;Config.hud=1.4f;}
                if(frame==40){Shot("Largest");Config.hud=.75f;}
                if(frame==46){Shot("Smallest");Config.hud=1;injected.held=0;Done();}
                return;
            }
        }
    }
}
#endif
