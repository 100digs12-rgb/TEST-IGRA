using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void CheckTally()
    {
        var s=Fresh();
        foreach(int group in new[]{1,2,5,10})
            foreach(int lvl in new[]{1,2,10,19,20,21,98})
            {
                Near(s.BeastHealth(lvl,group),1000+500*(group-1)+100*Math.Min(19,lvl-1),"max boss HP");
                Near(s.SealCount(lvl,group),5+2*group+Math.Min(19,lvl-1),"seals");
                for(int j=0;j<3;j++)
                    Near(s.BeastDamage(lvl,j),new[]{20,40,50}[j]*(1+.05*Math.Min(19,lvl-1)),"damage");
            }
        var team=Enumerable.Range(1,10).Select(i=>new PlayerState{merit=10}).ToList();
        var rng=new Dice(16766);
        int[] wins=new int[10];
        for(int i=0;i<1500;i++)
        {
            Check(!SealShares.Assign(team,44,.05,ref rng) && team.Count(p=>p.reward==5)==4 &&
                team.Count(p=>p.reward==4)==6 && team.All(p=>p.guaranteed),"tie 10");
            for(int j=0;j<10;j++)wins[j]+=team[j].reward==5?1:0;
        }
        Check(wins.All(n=>n>510 && n<690),"unbiased draw "+string.Join(",",wins));
        var four=team.Take(4).ToList();
        foreach(var p in four)p.merit=0;
        Check(SealShares.Assign(four,13,.05,ref rng) && four.Count(p=>p.reward==3)==3 && four.Any(p=>p.reward==4),"even 13");
        Check(SealShares.Assign(four,16,.05,ref rng) && four.All(p=>p.reward==4 && !p.guaranteed && p.share==0),"even 16");
        four[0].merit=5;four[1].merit=4.999;four[2].merit=90.001;
        SealShares.Assign(four,44,.05,ref rng);
        Check(four[0].guaranteed && !four[1].guaranteed && four[1].reward>0 && four[3].reward==0,"5 percent boundary");
        for(int i=0;i<2000;i++)
        {
            var roster=team.Take(1+rng.Roll(10)).ToList();
            int total=s.SealCount(1+rng.Roll(25),roster.Count);
            foreach(var t in roster)t.merit=rng.Roll(10)==0?0:rng.Unit()*1000;
            bool shared=SealShares.Assign(roster,total,.05,ref rng);
            Check(roster.Sum(q=>q.reward)==total && roster.All(q=>q.reward>=0 && (!q.guaranteed || q.reward>=1) && (shared || q.merit>0 || q.reward==0)),"integer shares");
        }
    }

    static void Altar()
    {
        var s=RaidGame(9082,2);
        s.state.enemies.Clear();
        var p=s.Players[0];var q=s.Players[1];
        GrabToy(s,p);V basePos=s.Plan.pedestal;
        var edge=new Enemy(s.Raid.nextEnemy++,Breed.Mouse,basePos+15*V.Right,36);
        var far=new Enemy(s.Raid.nextEnemy++,Breed.Drummer,basePos-15.15f*V.Right,96);
        var box=new Enemy(s.Raid.nextEnemy++,Breed.Clown,basePos+5*V.Forward,280);
        s.state.enemies.AddRange(new[]{edge,far,box});
        Offer(s,p);
        var e=s.Beast;V d=Across(s);
        Check(!edge.Alive && !box.Alive && far.Alive,"radius inclusive");
        s.state.enemies.Remove(far);
        edge.nextLife=box.nextLife=s.Now+2;
        e.p=s.Plan.Arena.p;
        p.Warp(e.p+d*3,0);q.Warp(e.p-d*1.6f,0);q.dealt=830;
        Reach(s,e.due);
        Check(edge.mind==Mind.Waiting && box.mind==Mind.Waiting && e.target==p.Id && e.attack==4,"no rebirth and first target");
        p.Warp(s.Plan.Start.p,0);s.Advance(1.38);
        Check(e.target==q.Id && e.maximum==1500,"new target");
        q.Warp(s.Plan.Start.p+V.Right*2.35f,0);s.Advance(1);
        Check(e.target==0 && s.InArena(e.p),"room left");
        s.state.enemies.Remove(edge);s.state.enemies.Remove(box);
        PushButton(s,p);s.Advance(2);
        Check(s.Escape && s.Counter==10 && e.Alive && !s.Raid.settled,"escape without slaying");
        s.Advance(10);
        var mouse=new Enemy(s.Raid.nextEnemy++,Breed.Mouse,s.Layout.Cabin,36);
        s.state.enemies.Add(mouse);
        s.Advance(rules.test.doorSeconds+.08);
        Check(!s.Away && s.state.disintegrated==1 && !mouse.Alive && s.state.enemies.All(x=>x.Dummy),"cabin dust");
        Land(s);
        Check(p.record.seals==0 && s.Run.level==2,"no undeserved reward");
    }
    static void DownBoss(Simulation s,bool heart)
    {
        var p=s.Players[0];var e=s.Beast;V d=Across(s);
        if(!heart)
        {
            e.p=s.Plan.Arena.p-d*2;
            e.facing=d;e.Start(Mind.Recover,2.5f);e.since=s.Now;e.due=s.Now+300;
        }
        p.Warp(e.p+e.facing*5.7f,0);
        e.hp=19;double previous=p.dealt;
        HitPart(s,e.Chest,19);
        Check(e.mind==Mind.Dying && !e.Alive && e.torn==heart && !s.BattleActive && !s.Raid.NoRebirth && !s.Raid.settled,"death start");
        Near(p.dealt,previous+19,"no overkill credit");
        long start=s.Now;
        s.Command(p.Id,new Intent{yaw=p.yaw+24,strafe=1});s.Advance(.3);
        Check(p.Controlled && p.speed>0,"can move during scene");
        s.Command(p.Id,default);
        Reach(s,start+599);
        Check(e.stepCount==4 && !s.Raid.settled && e.torn==heart && !s.state.cues.Any(c=>c.name=="seals"),"wait 5");
        foreach(string name in new[]{"totter","knees","rupture","shrink","squeak"})
            Check(s.state.cues.Count(c=>c.name==name)==1,"one "+name);
        Reach(s,start+600);
        Check(e.mind==Mind.Waiting && s.Raid.settled && s.Raid.resultAt==s.Now,"exactly 5");
        int total=s.Raid.seals;s.Advance(1.1);
        Check(s.state.cues.Count(c=>c.name=="seals")==1 && s.Players.Sum(x=>x.raidSeals)==total,"one payout");
    }
    static void Donate(Simulation s,PlayerState p,PlayerState target)
    {
        s.Die(target);
        var soul=s.Drops.Find(d=>d.item.kind==Kind.Soul && d.item.variant==target.Id);
        s.Drops.Remove(soul);
        p.Bag.Add(soul.item,5);p.Warp(s.ArcadePoint(0,0,-1.69f),0);
        for(int i=0;i<2;i++)
        {
            s.Command(p.Id,LookAt(s,p,s.Plan.Console,Buttons.Interact));
            s.Advance(s.Seconds(i==0?"insert":"revive")+.1);
            Check(i==0?s.state.tray?.variant==target.Id:target.Alive,"arcade step "+i+" | "+p.notice+" pose "+p.pose+" aim "+s.Aim(p)?.key+" from "+p.p+" to "+s.Plan.Console+" actual "+p.Held?.kind+" ang "+p.yaw+" busy "+s.state.arcade.Used);
        }
        Check(target.Alive && s.state.tray==null,"real revival");
        target.Warp(s.Plan.Start.p+V.Forward*3,0);
    }
    static void TeamBoss(bool fail,bool mixed)
    {
        var s=InHall(2,4);var e=s.Beast;
        var a=s.Players[0];var b=s.Players[1];var c=s.Players[2];var d=s.Players[3];
        double[] table=mixed?new double[]{750,900,225,625}:new double[]{750,900,850,0};
        for(int i=0;i<4;i++)s.Players[i].dealt=table[i];
        a.dealt-=19;
        b.record.upgrades[1]=(int)(100/rules.player.potion.gain[1]);
        b.record.hp=b.MaxHP(rules);
        Near(b.record.hp,200,"200hp");
        s.Hurt(b,10);s.Heal(b,11,d);
        b.Warp(s.Plan.Arena.p,0);a.Warp(b.p+V.Right*2,0);
        s.Hurt(b,30);s.Heal(b,30,b);s.Hurt(b,mixed?50:100);s.Heal(b,1000,d);
        if(!mixed){s.Hurt(a,50);s.Heal(a,87,d);}
        Near(d.helped,mixed?25:100,"valid damage only");
        a.Warp(s.Plan.Start.p+V.Right*2,0);b.Warp(s.Plan.Start.p-V.Right*2,0);
        Donate(s,d,c);
        if(mixed)Donate(s,d,c);
        Check(d.revivals==1 && d.helpedOnce.Single()==c.Id,"no duplicate");
        s.Die(d);
        DownBoss(s,false);
        Near(d.merit,mixed?175:150,"dead healer");
        if(!mixed)
        {
            Check(s.Players.Select(x=>x.merit).SequenceEqual(new double[]{120,144,136,150}),"merit example");
            Check(s.Players.Select(x=>x.reward).SequenceEqual(new[]{3,3,3,4}) && s.Raid.seals==13,"example reward");
        }
        var splits=s.Players.Select(x=>x.reward).ToArray();
        if(fail)
        {
            foreach(var q in s.Players)s.Die(q);
            s.Advance(3);Land(s);
            Check(s.Players.All(q=>q.record.seals==0 && q.record.hp==1) && s.Run.level==1,"wipe");
        }
        else
        {
            PushButton(s,a);s.Advance(12+rules.test.doorSeconds+.1);Land(s);
            Check(s.Players.Select(q=>q.record.seals).SequenceEqual(splits) && s.Run.level==2 && d.Alive,"save dead reward");
        }
    }
    static partial void SpoilsTests(string[] args)
    {
        CheckTally();Altar();
        for(int k=0;k<3;k++)
        {
            DownBoss(ChargeRun(k,true),true);
            DownBoss(InHall(k),false);
        }
        TeamBoss(false,false);TeamBoss(true,false);TeamBoss(false,true);
        Console.WriteLine("Shockwave, evacuation, five death stages, reward apportionment, support, fallen team OK");
        MapTests(args);
    }
    static partial void MapTests(string[] args);
}
