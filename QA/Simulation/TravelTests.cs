using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    static void PushButton(Simulation s,PlayerState p,double duration=3)
    {
        p.Warp(s.Layout.At("Lift",-.076f,1.976f),0);
        Check(s.Layout.InCabin(p.p),"inside lift");
        var intent=LookAt(s,p,s.Layout.LiftButton,Buttons.Interact,Buttons.Interact);
        p.yaw=intent.yaw;p.pitch=intent.pitch;
        Check(s.Aim(p)?.key==ActionId.Lift,"aim button "+s.Aim(p)?.key);
        s.Command(p.Id,intent);s.Advance(duration);
    }
    static void Land(Simulation s)
    {
        foreach(var q in s.Players)s.ReportLoaded(q.Id,s.state.levelSerial,1);
        s.Advance(s.Lift.Left+rules.test.doorSeconds+.08);
        Check(s.Lift.stage==Passage.Ground,"land "+s.Lift.stage);
    }
    static Simulation RaidGame(int seed=1209,int count=1,int level=1)
    {
        var s=Fresh(seed);s.Run.level=level;
        for(int i=1;i<count;i++)s.Join(new Profile{id="guest"+i});
        PushButton(s,s.Players[0]);
        s.Advance(3.25+10+rules.test.doorSeconds+(count>1?rules.test.pullSeconds:0)+.04);
        Check(s.Away && s.Lift.stage==Passage.Travel,"departure "+s.Lift.stage);
        Land(s);
        return s;
    }
    static void CabinChecks(int count)
    {
        var s=Fresh(2014+count);
        for(int i=1;i<count;i++)Check(s.Join(new Profile{id="guest"+i})!=null,"join "+i);
        var p=s.Players[0];var last=s.Players.Last();
        for(int i=0;i<12;i++)
            Check(!s.map.Blocked(s.Layout.Berth(i),1.86f,.36f),"cab position "+i+" "+s.Layout.Berth(i));
        p.record.hp=38;
        var it=s.Run.New(Kind.Staff,2,School.Poison);it.weapon.level=28;
        s.Scatter(it,p.p+V.Up,staticItem:true);
        s.Scatter(s.Run.New(Kind.Potion,3),p.p+V.Up,staticItem:true);
        var medallion=s.Run.New(Kind.Relic,0);s.Scatter(medallion,p.p+V.Up,staticItem:true);
        PushButton(s,p,359.0/120);
        Check(s.Lift.stage==Passage.Ground && p.liftHold>2.9,"three seconds");
        s.Command(p.Id,default);s.Advance(.05);
        Check(p.liftHold==0 && p.Held.Cursed,"release resets");
        if(count>1)s.Die(last);
        string before=null;
        int writes=0;s.Checkpoint+=data=>{if(data.run.trips==1){writes++;before=JsonConvert.SerializeObject(data);}};
        PushButton(s,p);
        Check(s.Lift.stage==Passage.Announcing,"start");
        Check(!s.state.Available && s.Join(new Profile())==null,"no new players during transition");
        s.Command(p.Id,default);
        s.Advance(3.25);
        Check(s.Counter==10 && s.Lift.stage==Passage.Countdown,"announce");
        s.Advance(9.99);
        Check(s.Counter==1,"countdown final");
        s.Advance(.01);
        Check(s.Lift.stage==(count==1?Passage.Closing:Passage.Pull) && s.Players.All(x=>x.Alive),"automatic restore");
        if(count>1)
        {
            Check(s.Players.Skip(1).All(q=>q.handType>=1 && q.handType<=3),"hands");
            Near(last.record.hp,1,"last life");
            s.Advance(rules.test.pullSeconds);
        }
        Check(!s.Away && s.Store.floor.Contains(s.FindDrop(it.id)),"not tidied early");
        s.Advance(rules.test.doorSeconds);
        Check(s.Away && s.Lift.stage==Passage.Travel && s.PartySize==count,"transition");
        Check(s.Players.All(q=>s.Layout.InCabin(q.p) && !s.map.Blocked(q.p,1.86f,.36f)),"all aboard");
        Check(s.Store.arms.Single()==it && it.weapon.level==28 && s.Store.supplies[0]!=null &&
            s.Store.floor.Any(d=>d.item==medallion) && s.Store.floor.All(d=>d.item.kind!=Kind.Soul),"tidy");
        Check(before!=null && writes==1 && JsonConvert.DeserializeObject<SaveGameData>(before).run.store.arms[0].id==it.id,"pre-trip saved "+writes);
        s.ReportLoaded(p.Id,s.state.levelSerial-1,1);
        Check(!p.ready,"stale client");
        foreach(var q in s.Players)s.ReportLoaded(q.Id,s.state.levelSerial,q==last?.62f:1);
        s.Advance(7);
        Check(s.Lift.stage==Passage.Travel && s.Lift.progress==.62f,"wait for slowest");
        Land(s);
        Check(!s.Power && s.Run.level==1 && s.Run.trips==1,"no lift on arrival");
        foreach(var x in s.Players.Skip(1))x.Warp(s.Plan.Start.p+V.Right*.81f*(x.Id-5),0);
        PushButton(s,p);
        Check(s.Lift.stage==Passage.Ground && p.liftHold==0,"cannot go before puzzle");
        s.Raid.powered=true;s.Raid.coins=365;p.raidSeals=4;
        if(count>1)last.raidSeals=3;
        PushButton(s,p);
        s.Advance(2);
        Check(s.Escape && s.Counter==10,"escape call");
        s.Advance(10);
        Check(s.Players.Count(q=>q.Alive)==1 && s.Lift.stage==Passage.Closing,"missed deadline");
        double boarded=p.record.hp;
        Check(boarded>0 && boarded<=38,"attack at lift "+boarded);
        s.Advance(rules.test.doorSeconds);
        Check(!s.Away && s.Lift.stage==Passage.Travel && !s.Save(),"no early return save");
        s.Advance(5);
        Check(s.Players.Count(q=>q.Alive)==1 && p.record.hp==boarded,"no revival in travel");
        Land(s);
        Check(p.record.seals==4 && s.Run.coins==965 && s.Run.level==2 && s.Players.All(q=>q.Alive) && writes==2,"success exactly once "+writes);
        Near(p.record.hp,boarded+10,"return heal");
        Check(Math.Ceiling(p.record.hp)==Math.Ceiling(boarded+10),"healing must not add one extra HUD point");
        if(count>1)Check(last.record.hp==1 && last.record.seals==3 && last.Held==null,"revived after travel");
        Check(s.Store.arms.Single()==it && s.Store.floor.Count(d=>d.item==medallion)==1,"no second cleanup");
    }
    static void RecallTest()
    {
        var s=Fresh();
        var p=s.Players[0];
        p.record.upgrades[1]=7;
        p.record.upgrades[2]=3;
        s.Die(p);s.Advance(.04);
        Check(s.Lift.stage==Passage.Recall && s.Drops.Count==2,"base death");
        s.Advance(3);
        Check(p.record.hp==1 && s.Drops.Count==1 && s.MapSafe(p) && s.Run.coins==600,"auto recall");
        var q=s.Join(new Profile());
        q.record.hp=37;
        s.Die(p);
        var soul=s.Drops.Find(d=>d.item.kind==Kind.Soul);
        s.Drops.Remove(soul);q.Bag.Add(soul.item,5);
        Approach(s,q,ActionId.Resurrect);
        s.Advance(.67);
        Check(s.state.tray==soul.item && q.Held.Cursed && !p.Alive,"drawer");
        Approach(s,q,ActionId.Resurrect);
        s.Advance(.51);
        Near(q.record.hp,27.75,"donor");Near(p.record.hp,3.7,"revived");
        s.Advance(3);
        Near(q.record.hp,27.75,"charged once");
        Check(p.record.upgrades[2]==3 && s.state.tray==null && s.MapSafe(p),"kept stats");
        s=RaidGame();p=s.Players[0];
        s.Run.coins=250;s.Raid.coins=300;s.Run.radio=true;p.record.seals=7;p.raidSeals=4;
        p.skins=21;
        s.Die(p);s.Advance(3);
        Check(s.Lift.stage==Passage.Travel && !p.Alive,"failed");
        Land(s);
        s.Advance(5);
        Check(s.Run.coins==225 && s.Run.level==1 && s.Run.radio && p.record.hp==1 && p.record.seals==7 && p.skins==21,"failed balance");
        Console.WriteLine("Home recall, two-step revival, failed run, one penalty and 1 HP OK");
    }
    static bool MapSafe(this Simulation s,PlayerState p)=>!s.map.Blocked(p.p,s.Height(p),s.Radius);
    static partial void TravelTests(string[] args)
    {
        CabinChecks(1);CabinChecks(2);CabinChecks(10);
        Console.WriteLine("Outbound, cleanup, loading barrier, 1/2/10 passengers, return and late deaths OK");
        RecallTest();
        RecoveryScenarios();
        MazeTests(args);
    }
    static partial void MazeTests(string[] args);
}
