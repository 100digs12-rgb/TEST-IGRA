using System;
using System.IO;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static partial void PersistTests(string[] args)
    {
        var sim=Fresh(20142024);
        var host=sim.Players[0];
        var item=sim.Run.New(Kind.Staff,2,School.Poison);
        sim.Scatter(item,host.p+V.Up,staticItem:true);sim.Advance(.06);
        uint before=sim.Run.dice.state;int calls=0;
        sim.Commit=data=>{calls++;return false;};
        PushButton(sim,host);
        sim.Command(host.Id,default);sim.Advance(3.25+10+rules.test.doorSeconds+.08);
        Check(calls==1 && !sim.Away && sim.Lift.stage==Passage.Opening && sim.Raid==null &&
            sim.state.levelSerial==0 && sim.Run.dice.state==before && sim.Run.trips==0,"write failure aborts before unload");
        Check(sim.Store.arms.Single()==item && sim.Store.floor.Count==0,"no item lost on write failure");
        sim.Advance(5.68);Check(calls==1 && sim.state.Available,"write retry backoff");
        sim.Commit=data=>{calls++;SaveIntegrity.Check(data,rules);return true;};sim.Advance(.37);
        Check(calls==2 && sim.Run.trips==0,"retry when storage available");
        PushButton(sim,host);
        sim.Command(host.Id,default);sim.Advance(3.25+10+rules.test.doorSeconds+.08);
        Check(calls==3 && sim.Away && sim.Store.arms.Single()==item && sim.Run.trips==1,"one tidy and no double departure");
        Land(sim);
        var team=Fresh(7215);
        var profile=new Profile{id="guest2",alias="Фёдор"};
        var friend=team.Join(profile);
        int guestId=friend.Id;
        friend.record.team=4;friend.record.hp=29.03;
        int weapon=friend.Held.id;
        var files=new GameFiles(Path.Combine("QA","Work","Saves",Guid.NewGuid().ToString("N")),rules);
        team.Commit=data=>{files.Write(1,data);return true;};
        team.Advance(.03);
        var returned=new Simulation(rules);
        returned.Load(files.Open(1).value,new Profile{id="guest0"});
        Check(returned.Players.Count==1 && returned.Run.records.Count==2,"absent guest not counted");
        var p=returned.Join(profile);
        Check(p.Id==guestId && p.record.team==4 && p.Held.id==weapon && p.record.hp==29.03,"guest inventory and identity");
        returned.Shop.preparing=returned.Run.New(Kind.Soup,2);returned.Shop.owner=p.Id;
        int meal=returned.Shop.preparing.id;returned.Shop.mealIndex=6;
        int operations=0;returned.Commit=data=>{operations++;SaveIntegrity.Check(data,rules);return true;};
        returned.Leave(p.Id);
        Check(!returned.Save() && operations==0,"no mid-operation save");
        var q=returned.Join(profile);
        Check(q.Id==p.Id && returned.Join(profile)==null && returned.Players.Count==2,"one owner per record");
        returned.Advance(6);
        Check(operations==1 && returned.Shop.ready[6].id==meal && returned.Shop.preparing==null &&
            q.Held.id==weapon && returned.Run.records.Count==2,"consistent operation when rejoining");
        Console.WriteLine("Pre-departure write failure + retry, interrupted service, missing and returning guests OK");
        ContinueTests(args);
    }
    static partial void ContinueTests(string[] args);
}
