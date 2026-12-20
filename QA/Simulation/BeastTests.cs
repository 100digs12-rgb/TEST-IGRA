using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static Simulation InHall(int kind=0,int group=1,int level=1,bool born=false)
    {
        var s=RaidGame(17703+kind,group,level);
        s.state.enemies.Clear();
        s.Plan.beast=kind;s.Raid.toy.variant=kind;
        var p=s.Players[0];
        GrabToy(s,p);Offer(s,p);
        var e=s.Beast;
        Check(e!=null && e.mind==Mind.Born && e.variant==kind && !e.Alive && s.Raid.NoRebirth,"birth "+kind);
        Check(e.target==p.Id && s.Raid.powered && s.Raid.roster.Length==group,"installer");
        if(!born)
        {
            p.Warp(s.Plan.Start.p,0);
            s.Advance((e.due-s.Now)*Tick);
            Check(e.Alive && s.InArena(e.p) && e.target==0,"empty room");
        }
        return s;
    }
    static void Reach(Simulation s,long t)
    {
        Check(s.Now<=t,"tick passed "+s.Now+" / "+t);
        if(t>s.Now)s.Advance((t-s.Now)*Tick);
        Check(s.Now==t,"exact tick "+s.Now+" / "+t);
    }
    static V Across(Simulation s)=>V.Right.Turn(s.Plan.frame*90);
    static void EndRush(Simulation s)
    {
        var e=s.Beast;V d=e.chargeDir;
        int n=0;
        while(e.mind==Mind.Charge && ++n<300)
        {
            Check(V.Dot(d,e.facing)>.999f && Math.Abs(V.Dot(e.p-e.begin,d.Turn(90)))<.003f,"linear");
            s.Advance(Tick);
        }
        Check(n>30 && n<300 && e.chargeDue-s.Now==1440 && e.special==12,"charge finished "+n+" "+e.mind);
    }
    static Simulation ChargeRun(int kind,bool wall,int level=1)
    {
        var s=InHall(kind,1,level,true);
        var p=s.Players[0];var e=s.Beast;V d=Across(s);
        e.p=s.Plan.Arena.p-d*4.7f;
        p.Warp(e.p+d*10,(-d).Heading);
        Reach(s,e.due);
        Check(e.mind==Mind.Prime && e.attack==6 && e.duration==1.5 && e.due-e.since==180,"prime "+kind+" "+e.mind+" "+V.Planar(p.p,e.p));
        V start=e.p;
        if(wall)p.Warp(p.p-d.Turn(-90)*3.1f,(-d).Heading);
        s.Advance(179*Tick);
        Check(e.mind==Mind.Prime && e.p.Equals(start),"bellow");
        s.Advance(Tick);
        Check(e.mind==Mind.Charge && e.p.Equals(start),"rush begin");
        EndRush(s);
        return s;
    }
    static void Knock(int kind,int level)
    {
        var s=ChargeRun(kind,false,level);var p=s.Players[0];var e=s.Beast;
        Near(p.record.hp,100-s.BeastDamage(level,2),"ram");
        Check(!e.Exposed && e.connectedHit && e.mind==Mind.Recover && p.prone==2 && p.stun==2 && p.toppled==s.Now,"stun");
        long impact=s.Now;
        V before=p.p;
        s.Command(p.Id,new Intent{yaw=p.yaw,strafe=1,held=Buttons.Run});
        s.Advance(239*Tick);
        Near(V.Planar(p.p,before),3,"push",.0003);
        Check(!p.Controlled && !p.running,"not up yet");
        s.Advance(Tick);
        Check(p.Controlled && p.running && p.speed>0 && s.Now==impact+240,"rise at 2 "+p.stun);
        s.Command(p.Id,default);Reach(s,impact+299);
        Check(e.mind==Mind.Recover && e.attack==6 && !e.Exposed,"still shaken");
        Reach(s,impact+300);
        Check(e.mind==Mind.Chase,"resume "+e.mind);
        Near(e.special,9.5,"9.5 remaining");
        p.Warp(e.p+e.facing*2.7f,0);s.Advance(Tick);
        Check(e.mind==Mind.Prime && e.attack==4,"regular available");
        p.Warp(s.Plan.Start.p,0);
        Reach(s,impact+1440-1);
        V d=Across(s);
        e.p=s.Plan.Arena.p-d*5;p.Warp(e.p+d*9.99f,0);
        s.Advance(Tick);
        Check(e.mind==Mind.Chase && e.special==0,"requires distance");
        p.Warp(e.p+d*10.4f,0);s.Advance(Tick);
        Check(e.mind==Mind.Prime && e.attack==6,"second rush");
        p.Warp(p.p+d.Turn(90)*3,0);
        Reach(s,e.due);EndRush(s);
        Check(e.mind==Mind.Dizzy && !e.connectedHit && e.Exposed && e.due==s.Now+360,"second wall");
        Reach(s,e.due);
        Near(e.special,9,"9 left");
        Check(!e.Exposed && e.mind!=Mind.Dizzy && s.InArena(e.p),"closed after wall");
    }
    static void HitPart(Simulation s,V part,double expected)
    {
        var p=s.Players[0];var e=s.Beast;
        double before=e.hp;
        Arm(s,p,School.Fire);
        p.attackCooldown=0;Shoot(s,p,part);
        Near(before-e.hp,expected,"part "+part+" "+e.mind);
    }
    static void WeakSpot(int kind)
    {
        var s=ChargeRun(kind,true);var e=s.Beast;var p=s.Players[0];
        Check(e.Exposed && e.mind==Mind.Dizzy && p.Controlled && p.record.hp==100 && e.due-s.Now==360,"dodge");
        p.Warp(e.p+e.facing*5,0);
        HitPart(s,e.Head,25);HitPart(s,e.Chest,60);
        HitPart(s,e.Chest+e.facing.Turn(90)*.647f,20);
        Reach(s,e.due-1-s.Ticks(new Shot(rules,p.Held.weapon).Prepare));
        HitPart(s,e.Chest,60);
        Check(e.Exposed && e.due==s.Now+1,"last tick");
        V aim=e.Chest;
        s.Advance(Tick);
        Check(!e.Exposed,"closed at 3");
        HitPart(s,aim,20);
        s=ChargeRun(kind,false);e=s.Beast;p=s.Players[0];s.Advance(2);
        HitPart(s,e.Head,25);HitPart(s,e.Chest,20);
        Check(!e.Exposed,"no opening on player");
        s=InHall(kind);e=s.Beast;p=s.Players[0];
        var l=s.Plan.links.First(x=>!x.blocked && x.Other(s.Plan.chamber)!=-1);
        var door=l.a==s.Plan.chamber?l.Start(s.Plan):l.End(s.Plan);
        V path=(door-s.Plan.Arena.p).Unit;
        e.p=door-path*2.1f;e.facing=path;
        e.Start(Mind.Dizzy,3);e.since=s.Now;e.due=s.Now+360;
        p.Warp(door+path*.64f,0);
        Check(!s.InArena(p.p) && s.map.Visible(p.Eye(rules),e.Chest),"across threshold");
        HitPart(s,e.Chest,0);Check(s.Trace(p,20,false).zone==Zone.Heart,"eligible geometry");
        p.Warp(door-path*.12f,0);
        HitPart(s,e.Chest,60);
        Arm(s,p,School.Poison,1,30);p.attackCooldown=0;Shoot(s,p,e.Chest);
        Check(e.ailments.Count>0,"poison in room");
        p.Warp(door+path*.53f,0);double held=e.hp;s.Advance(1.2);
        Near(e.hp,held,"poison across threshold");
        s.Advance(6);Check(e.target==0 && s.InArena(e.p),"boss stays");
    }
    static void Swipe(int kind,int outcome,int level)
    {
        var s=InHall(kind);var e=s.Beast;var p=s.Players[0];
        s.Raid.level=level;
        V d=Across(s);e.p=s.Plan.Arena.p;
        p.record.hp=200;
        p.Warp(e.p+d*2.66f,0);
        s.Advance(Tick);Check(e.attack==4 && e.mind==Mind.Prime,"ordinary");
        if(outcome==0)p.Warp(e.p-d*3,0);
        float prob=rules.test.knockdownChance;
        try {rules.test.knockdownChance=outcome>=2?1:0;Reach(s,e.due);}
        finally {rules.test.knockdownChance=prob;}
        double hp=200-(outcome==0?0:s.BeastDamage(level,0));
        Near(p.record.hp,hp,"swipe");
        if(outcome>=2)
        {
            Check(e.attack==5 && e.mind==Mind.Prime && e.due-s.Now==144 && p.stun>0,"knockdown 1.2");
            s.Advance(.93);Check(p.Controlled,"escape window");
            if(outcome==2)p.Warp(e.p-d*3,0);
            Reach(s,e.due);
            Near(p.record.hp,hp-(outcome==3?s.BeastDamage(level,1):0),"pierce");
        }
        Check(e.regularDue==s.Now+420 && e.cooldown==3.5 && e.chargeDue==0 && e.mind==Mind.Recover,"wait after series");
        p.Warp(e.p+d*2.4f,0);
        s.Advance(419*Tick);
        Check(e.mind==Mind.Chase && e.cooldown>0,"before next");
        s.Advance(Tick);
        Check(e.mind==Mind.Prime && e.attack==4,"exactly ready");
    }
    static void Survival(int kind,int level,int group,bool fall)
    {
        var s=InHall(kind,group,level);
        var e=s.Beast;var p=s.Players[0];
        V d=Across(s);
        e.p=s.Plan.Arena.p;
        p.Warp(e.p+d*2.52f,0);s.Advance(Tick);
        Check(p.record.hp==100 && e.mind==Mind.Prime && e.attack==4,"approach at 100");
        float chance=rules.test.knockdownChance;
        try{rules.test.knockdownChance=fall?1:0;Reach(s,e.due);}
        finally{rules.test.knockdownChance=chance;}
        double after=level switch{1=>80,14=>67,15=>66,_=>0};
        Near(p.record.hp,after,"after swing");
        if(!fall)
        {
            Check(e.mind==Mind.Recover && e.attack==4 && p.Controlled,"standing");
            s.Advance(1.3);
            Near(p.record.hp,after,"no stab");
            return;
        }
        Check(!p.Controlled && e.mind==Mind.Prime && e.attack==5,"follow through");
        Reach(s,e.due);
        Near(p.record.hp,level==1?40:level==14?1:0,"survival threshold");
        Check(p.Alive==(level<15),"death threshold");
    }

    static void Survivors()
    {
        foreach(var pair in new[]{(1,2),(2,5),(3,7),(4,8),(20,32),(21,32)})
        {
            var scene=RaidGame(654,1,pair.Item1);
            Check(scene.state.enemies.Count==pair.Item2,"group at level "+pair.Item1);
            if(pair.Item1==21)Check(scene.SpawnAfter(21)<scene.SpawnAfter(20),"respawn continues after level 20");
        }
        for(int kind=0;kind<3;kind++)
        {
            foreach(int level in new[]{1,14,15})
            {
                Survival(kind,level,1,false);
                Survival(kind,level,1,true);
            }
            Survival(kind,1,10,true);
            var s=InHall(kind,2,2);
            var boss=s.Beast;var p=s.Players[0];var q=s.Players[1];
            Check(s.state.Lobby.limit==10 && s.Raid.participants==2 && boss.maximum==1600 && boss.hp==1600,"two of ten");
            var d=Across(s);
            boss.p=s.Plan.Arena.p;boss.facing=d;
            p.Warp(boss.p+4*d,(-d).Heading);
            q.Warp(boss.p-4*d,d.Heading);
            HitPart(s,boss.Chest,20);
            q.Warp(s.Layout.Berth(1),180);s.Advance(.67);
            Check(boss.maximum==1600 && boss.hp==1580 && boss.target==p.Id,"left hall after hit");
            s.Leave(q.Id);s.Advance(.41);
            Check(boss.maximum==1600 && boss.hp==1580 && s.Raid.participants==2,"no rescale on disconnect");
            foreach(var pair in new[]{(19,7300),(20,7400),(21,7400)})
            {
                s=InHall(kind,10,pair.Item1);
                Near(s.Beast.hp,pair.Item2,"health threshold");
                Near(s.Beast.maximum,pair.Item2,"maximum threshold");
            }
        }
        Console.WriteLine("Factory counts, 3 bosses, 1/2/10 members, 14-15 survival and 19-21 cap OK");
    }

    static partial void BeastTests(string[] args)
    {
        Survivors();
        for(int k=0;k<3;k++)
        {
            foreach(int l in new[]{1,20,21})
            {
                Knock(k,l);
                for(int n=0;n<4;n++)Swipe(k,n,l);
            }
            WeakSpot(k);
        }
        Console.WriteLine("All three bosses | straight rush, stun, miss, 3s heart, corridor and independent timers OK");
        SpoilsTests(args);
    }
    static partial void SpoilsTests(string[] args);
}
