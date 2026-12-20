using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    const double Tick=1d/120;
    static Simulation Chests(int seed=9042,int party=2)
    {
        int[] save=rules.factory.treasureChance;
        try
        {
            rules.factory.treasureChance=Enumerable.Repeat(100,5).ToArray();
            var s=RaidGame(seed,party,20);
            Check(s.Raid.boxes.Count==party*5,"budget");
            s.state.enemies.Clear();
            return s;
        }
        finally {rules.factory.treasureChance=save;}
    }
    static void StartLock(Simulation s,Treasure c,PlayerState p,float distance=1.35f)
    {
        p.Warp(c.p+c.Front*distance,c.yaw+180);
        s.Command(p.Id,LookAt(s,p,c.Clasp,Buttons.Interact,Buttons.Interact));s.Advance(Tick);
    }
    static void Unlatch(Simulation s,Treasure c,PlayerState p,bool right=true)
    {
        c.arc=c.Angle(rules,s.Now+1)+(right?0:167);
        Press(s,p,Buttons.Interact,Tick);
    }
    static void Progress()
    {
        var s=Chests();var p=s.Players[0];var q=s.Players[1];
        var c=s.Raid.boxes[0];c.rarity=3;
        StartLock(s,c,p,1.52f);Check(p.lockId<0,"far");
        q.Warp(c.p+c.Front*1.22f+c.Front.Turn(90)*.79f,180);
        s.Command(q.Id,LookAt(s,q,c.Clasp,Buttons.Interact));
        StartLock(s,c,p,1.5f);
        Check(c.owner==p.Id && p.lockId==c.id && q.lockId==-1 && c.freed==0 && s.Aim(q)?.blocked==true,"one user");
        q.Warp(s.Layout.Berth(1),0);
        s.Advance(3);
        Check(c.freed==0 && c.miss==0,"holding does nothing");
        Unlatch(s,c,p);
        Check(c.freed==1,"first latch");
        Unlatch(s,c,p,false);
        long error=c.miss;
        float arc=c.arc;
        for(int i=1;i<60;i++)Press(s,p,Buttons.Interact,Tick);
        Check(c.arc==arc && c.miss==error && c.freed==1 && s.state.cues.Count(x=>x.name=="clang")==1,"0.5s strict");
        Unlatch(s,c,p);
        Check(c.freed==2 && s.Now==error+60,"resume");
        s.Hurt(p,7);Check(p.lockId==c.id && c.freed==2,"ordinary hit");
        p.p=c.p+c.Front*2.5f;
        s.Command(p.Id,new Intent{yaw=c.yaw,held=Buttons.Radio});s.Advance(.125);
        Check(c.owner==p.Id && c.freed==2,"free look to 2.50");
        p.p+=c.Front*.017f;
        s.Advance(Tick);
        Check(c.owner==0 && c.release==s.Now+2400,"2.517 interrupt");
        s.Advance(Tick*2399);
        Check(c.freed==2,"delay");
        s.Advance(Tick);Check(c.freed==1 && c.release==s.Now+600,"one closed");
        StartLock(s,c,q);
        Check(c.freed==1 && c.release==0 && c.owner==q.Id,"ally resumes");
        s.Advance(5);Check(c.freed==1,"no timer during use");
        Unlatch(s,c,q,false);
        Press(s,q,Buttons.Fire,Tick);
        Check(q.pose==Pose.Shoot && q.lockId<0 && c.release==s.Now+2400,"shoot on miss");
        s.Advance(20);
        Check(c.freed==0 && c.release==0,"reset closes all");
        StartLock(s,c,q);s.Hurt(q,7,1);
        Check(c.owner==0 && q.lockId<0,"stun");
        q.Warp(s.Layout.Berth(2),0);
        StartLock(s,c,p);
        s.Leave(p.Id);
        Check(c.owner==0 && p.lockId<0,"disconnect");
        c.begin=0;c.arc=0;
        Check(c.OnArc(rules,16.5) && !c.OnArc(rules,16.501) && c.OnArc(rules,264-16.5),"fractional 0.275s inclusive");
        Console.WriteLine("Locks 1.5/2.5 m, shared state, fresh taps, 0.5/20/25 s, interruption and disconnect OK");
    }
    static int SeedFor(int category)
    {
        for(int i=0;i<100000;i++)
        {
            var rng=new Dice(i);
            if(Loot.Select(rules.factory.loot,rng.Roll(1000))==category)return i;
        }
        throw new Exception("never rolled "+category);
    }
    static void Rewards()
    {
        int[] table=new int[8];
        foreach(int i in Enumerable.Range(0,1000))table[Loot.Select(rules.factory.loot,i)]++;
        Check(table.SequenceEqual(new[]{300,600,9,35,30,20,5,1}),"rates");
        var s=Chests(5381,3);
        var p=s.Players[0];var q=s.Players[1];
        int saves=0;
        s.CollectionChanged+=who=>{Check(who==p,"owner of skin");saves++;};
        int[] payouts={0,500,2500,0,0,0,0,0,100,300,500,1000};
        int expected=0;
        foreach(int index in new[]{0,1,2,3,4,5,6,8,9,10,11,7})
        {
            int roll=index>=8?index-5:index;
            var c=s.Raid.boxes[index];
            c.rarity=3;
            StartLock(s,c,p);
            Check(p.lockId==index && c.owner==p.Id,"lock "+index+" position "+p.p);
            if(roll==7)p.record.hp=5;
            for(int j=0;j<4;j++)Unlatch(s,c,p);
            s.Raid.dice=new Dice(SeedFor(roll));
            Unlatch(s,c,p);
            expected+=payouts[index];
            Check(c.Open && c.freed==5 && s.Raid.coins==expected && c.coins==payouts[index] && p.lockId==-1,"roll "+index);
            Check(!s.map.Blocked(c.p,1,.356f),"clear");
            s.Advance(.75);
            Check(s.Drops.Count==(roll==0?0:1) && p.Alive,"before effect");
            s.Advance(.4);
            Check(s.Drops.Count==1 && s.Drops[0].item.weapon.rarity==3 && p.Alive && c.paid,"single delivery");
            s.Advance(2.5);
            Check(s.Raid.coins==expected && (roll==7?!p.Alive:p.Alive),"no duplicate payment / lethal "+index);
        }
        Check(q.skins==1 && p.skins==31 && saves==4 && s.Run.coins==600,"persistent personal collection, raid gold");
        s.Die(q);s.Die(s.Players[2]);s.Advance(2.46);Land(s);
        Check(p.skins==31 && s.Run.coins==540 && s.Run.level==20,"skin survives failure");
        Console.WriteLine("8 weighted buckets, single payment, jackpot x5, personal unlock, 4 duplicate refunds and lethal confetti OK");
    }
    static void TreasurePlacement(string[] args)
    {
        var die=new Dice(7231);
        int[] amounts=new int[6];
        for(int i=0;i<1000000;i++)amounts[Loot.Count(rules.factory,ref die,1)]++;
        int[] expected={400000,360000,168000,57600,12960,1440};
        for(int i=0;i<6;i++)Check(Math.Abs(expected[i]-amounts[i])<=3300,"bin "+i+" total "+amounts[i]);
        int count=args.Contains("stress")?120:5;
        for(int i=-1;i<count;i++)
        {
            var f=Architect.Generate(rules,i,out var map,attempts:i<0?0:10);
            var raid=new ExpeditionState{plan=f,dice=new Dice(i)};
            Check(Loot.Furnish(raid,map,rules.factory,50),"need 50 places on "+i+" got "+raid.boxes.Count);
            var nav=new Walkways(map,f,rules.layout);
            Check(nav.Covers(f),"cluttered exits "+i);
            foreach(var c in raid.boxes)
                Check(nav.Project(c.p+1.35f*c.Front,.655f,out _),"no access to "+i+" "+c.id);
        }
        Console.WriteLine("Independent chest draws | "+string.Join("/",amounts)+" | maximum 50 reachable chests");
    }
    static partial void TreasureTests(string[] args)
    {
        TreasurePlacement(args);Progress();Rewards();LockExamples();
        BeastTests(args);
    }
    static partial void BeastTests(string[] args);
}
