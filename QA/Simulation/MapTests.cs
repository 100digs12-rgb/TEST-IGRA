using System;
using System.Linq;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    static partial void MapTests(string[] args)
    {
        foreach(int hz in new[]{30,60,120})
        {
            var s=RaidGame(17705,3);
            s.state.enemies.Clear();
            var a=s.Players[0];var b=s.Players[1];var q=s.Players[2];
            var f=s.Plan;var c=s.Raid.chart;
            Check(c.count==1 && c.exit && c.Has(f.entrance) && !c.machine && !c.pedestal && !c.plush && !c.Has(-1),"initial chart");
            V under=f.Arena.p;
            var soul=s.Scatter(s.Run.New(Kind.Soul,q.Id),under+V.Up*.452f,staticItem:true);
            b.Warp(under-V.Look(f.frame*90)*3,f.frame*90+180);
            s.Advance(Tick);
            Check(c.Has(f.chamber) && c.count==2 && !soul.found && !c.pedestal,"team explores but looks away");
            s.Command(b.Id,LookAt(s,b,soul.p));s.Advance(Tick);
            Check(soul.found,"soul seen by one");
            s.Command(b.Id,LookAt(s,b,f.pedestal+V.Up));s.Advance(Tick);
            Check(c.pedestal && !c.plush,"separate objects");
            s.Advance(2.1);
            a.Warp(f.Start.p,0);
            s.Command(a.Id,new Intent{forward=1,yaw=0});
            V sample=default;
            for(int j=0;j<hz*2+1;j++)
            {
                if(j==3)s.Command(a.Id,default);
                s.Advance(1d/hz);
                if(j==0)sample=a.p;
                if(j==2*hz-1)Check(a.mapReady && V.Distance(a.trail,sample)>1,"not early");
            }
            Check(a.trail.Equals(sample),"two seconds "+hz+" "+a.trail+" "+sample);
            b.Warp(s.ArcadePoint(0,0,-1.691f),0);
            s.Command(b.Id,LookAt(s,b,f.Console));
            s.Advance(Tick);Check(c.machine,"machine");
            GrabToy(s,q);Check(c.plush && c.Has(f.toys),"plush");
            Press(s,q,Buttons.Drop,.3);
            foreach(var chest in s.Raid.boxes)
            {
                a.Warp(chest.p+chest.Front*1.56f,0);s.Command(a.Id,LookAt(s,a,chest.Clasp));s.Advance(.05);
                Check(chest.found,"closed coffer "+chest.id);
            }
            var client=new Simulation(rules);
            client.Mirror(JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(s.state)));
            Check(client.Raid.chart.rooms==c.rooms && client.state.Player(a.Id).trail.Equals(a.trail) &&
                client.FindDrop(soul.item.id).found && client.Raid.boxes.All(x=>x.found),"replicated discoveries");
            s.Die(b);s.Advance(Tick);Check(!b.mapReady,"no live marker after death");
        }
        Console.WriteLine("Shared squares, seen objects, sight lines, delayed position (30/60/120 Hz) OK");
        DiskTests(args);
    }
    static partial void DiskTests(string[] args);
}
