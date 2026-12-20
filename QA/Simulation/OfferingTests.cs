using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    static void GrabToy(Simulation s,PlayerState p)
    {
        var f=s.Plan;
        p.Warp(f.toy.WithY(0)+f.ToyLook*1.15f,0);
        var aim=LookAt(s,p,f.toy.WithY(.37f),Buttons.Interact);
        s.Command(p.Id,aim);s.Advance(.05);
        Check(p.Held?.kind==Kind.Toy && p.Held.variant==f.beast,"picked up "+f.seed+" "+s.Aim(p)?.key);
    }
    static void Offer(Simulation s,PlayerState p)
    {
        var f=s.Plan;
        p.Warp(f.pedestal-V.Look(f.frame*90)*1.62f,0);
        s.Command(p.Id,LookAt(s,p,f.pedestal+V.Up*1.17f,Buttons.Interact));s.Advance(.06);
        Check(s.Power && s.Hunted==0 && p.Bag.carry==null && s.Raid.installedBy==p.Id && p.pose==Pose.Insert,"power restored");
    }
    static partial void MazeTests(string[] args)
    {
        var seen=new HashSet<int>();
        for(int i=0; i<15 && seen.Count<3; i++)
        {
            var s=RaidGame(198037+i,2);var f=s.Plan;
            s.state.enemies.Clear();
            if(!seen.Add(f.beast))continue;
            var p=s.Players[0];var q=s.Players[1];
            var toy=s.Raid.toy;
            var held=p.Held;
            p.Bag.Add(s.Run.New(Kind.Soup,2),5,false);
            p.Bag.Add(s.Run.New(Kind.Potion,3),5,false);
            GrabToy(s,p);
            Check(s.Hunted==p.Id && p.Held==toy && s.Raid.toy==null && p.Bag.slots.All(slot=>slot.Count>0),"full inventory");
            Press(s,p,Buttons.Slot2|Buttons.Use);
            Check(p.Held==toy && p.Bag.active==0 && p.pose==Pose.Idle,"cannot attack or switch");
            p.Warp(f.Stacks.p,0);
            q.Warp(f.Stacks.p+V.Forward*3.54f,180);
            Press(s,p,Buttons.Drop,.142);
            var airborne=s.FindDrop(toy.id);
            Check(airborne!=null && !airborne.resting && p.Held==held && s.Hunted==p.Id,"toss");
            s.Command(q.Id,LookAt(s,q,airborne.p,Buttons.Interact));s.Advance(.08);
            Check(q.Held==toy && s.FindDrop(toy.id)==null && s.Hunted==q.Id,"intercept");
            q.Warp(f.Stacks.p+V.Forward*2.35f,180,-36);
            Press(s,q,Buttons.Fire,4.995);
            var resting=s.FindDrop(toy.id);
            Check(s.Hunted==q.Id && resting.resting,"last carrier 5s");
            s.Advance(.023);
            Check(s.Hunted==0,"pursuit expired");
            p.Warp(resting.p.WithY(0)+V.Right,0);
            s.Command(p.Id,LookAt(s,p,resting.p,Buttons.Interact));
            s.Advance(.1);
            Check(p.Held==toy && s.Hunted==p.Id && !s.Drops.Contains(resting),"ground pickup");
            var snapshot=new Simulation(rules);snapshot.Mirror(JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(s.state)));
            Check(snapshot.Hunted==p.Id && snapshot.state.Player(p.Id)?.Held?.id==toy.id && snapshot.map.Ramps.Count>=2,"client receives pursuit");
            Offer(s,p);
            Check(f.revision==rules.test.collapseCount && f.Connected() && f.links.Count(x=>x.blocked)==f.revision,"safe rubble");
            snapshot.Mirror(JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(s.state)));
            foreach(var l in f.links.Where(x=>x.blocked))
                Check(snapshot.map.Blocked(l.Center(f),1.81f,.36f) && s.map.Blocked(l.Center(f),1.81f,.36f),"solid rubble");
        }
        Check(seen.Count==3,"all three puzzles tested");
        EncounterTests(args);
    }
    static partial void EncounterTests(string[] args);
}
