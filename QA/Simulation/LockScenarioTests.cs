using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void TurnAndPress()
    {
        foreach(int hz in new[]{30,60,120})
        for(int grade=0;grade<4;grade++)
        {
            var s=Chests(5719);var p=s.Players[0];var c=s.Vault(0);
            c.rarity=grade;
            int seconds=new[]{360,336,300,264}[grade];
            int latches=2+grade;
            float width=new[]{90,75,60,45}[grade];
            StartLock(s,c,p);
            Check(c.Need(rules)==latches && rules.factory.lockArc[grade]==width && c.freed==0,"Lock grade "+grade);
            c.arc=0;
            double ticks=seconds*width/720;
            Check(c.OnArc(rules,c.begin+ticks) && c.OnArc(rules,c.begin+seconds-ticks)
                 && !c.OnArc(rules,c.begin+ticks+.005) && !c.OnArc(rules,c.begin+seconds-ticks-.005),"Zero wrap");
            for(int i=1;i<=seconds*hz/120;i++)
            {
                s.Advance(1d/hz);
                var expected=(s.Now-c.begin)%seconds*360d/seconds;
                Near(c.Angle(rules,s.Now),expected,"Dial at "+hz,.0001);
            }
            Check(c.freed==0 && c.miss==0,"Holding never unlocks");
            s.Command(p.Id,new Intent{yaw=p.yaw,pitch=p.pitch});
            s.Advance(1d/hz);
            for(int hit=1;hit<=latches;hit++)
            {
                int frames=0;
                while(!c.OnArc(rules,s.Now+1) && frames<4*hz){s.Advance(1d/hz);frames++;}
                float lastArc=c.arc;
                if(hit==latches)s.Raid.dice=new Dice(SeedFor(1));
                s.Command(p.Id,new Intent{yaw=p.yaw,pitch=p.pitch,down=Buttons.Interact,held=Buttons.Interact});
                s.Advance(1d/hz);
                Check(c.freed==hit && !c.Open==(hit<latches),"Single hit "+hit+" at "+hz);
                Check((c.arc!=lastArc)==(hit<latches),"Arc changes only when locked");
                s.Advance(seconds*Tick);
                Check(c.freed==hit && c.miss==0,"No repeat across another lap");
                s.Command(p.Id,default);s.Advance(1d/hz);
            }
            Check(c.paid && c.result==Prize.Payout && c.owner==0 && p.lockId==-1,"Unlocked once");
        }
    }

    static void RestoreLatches()
    {
        foreach(int mode in new[]{0,1,2,3})
        {
            var s=Chests();var p=s.Players[0];var q=s.Players[1];var c=s.Vault(0);
            c.rarity=3;
            StartLock(s,c,p,1.51f);
            Check(p.lockId==-1,"1.51 excluded");
            StartLock(s,c,p,1.5f);
            for(int n=0;n<4;n++)Unlatch(s,c,p);
            var events=new List<long>();
            s.Sound=e=>{if(e.name=="latch")events.Add(s.Now);};
            p.p=c.p+c.Front*2.50f;s.Advance(Tick);
            Check(c.owner==p.Id,"2.50 included");
            p.p=c.p+c.Front*2.51f;s.Advance(Tick);
            long lost=s.Now;
            Check(p.lockId==-1 && c.freed==4 && c.release==lost+2400,"2.51 excluded");
            var user=mode%2==0?p:q;
            s.Advance(6-Tick);
            StartLock(s,c,user,2);
            Check(user.lockId==-1 && c.freed==4,"Cannot restart at 2 m");
            s.Advance(9);
            Check(c.freed==4 && events.Count==0,"15s");
            s.Advance(4.9);
            Check(c.freed==4 && events.Count==0,"19.9s");
            s.Advance(.1);
            Check(c.freed==3 && events.Single()==lost+2400,"20s");
            if(mode==0)
            {
                for(int j=0;j<4;j++)
                {
                    s.Advance(5);
                    Check(c.freed==Math.Max(0,2-j) && events.Count==Math.Min(2+j,4),"Restore by "+(25+j*5));
                }
                Check(c.release==0 && events.SequenceEqual(new[]{2400L,3000,3600,4200}.Select(t=>lost+t)),"No extra tick");
                continue;
            }
            s.Advance(2-Tick);
            StartLock(s,c,user,1.5f);
            Check(c.owner==user.Id && c.freed==3 && c.release==0,"Resume at 22");
            s.Advance(3);
            Check(c.freed==3 && events.Count==1,"No restore at 25");
            if(mode==1)
            {
                Unlatch(s,c,user);s.Raid.dice=new Dice(SeedFor(1));Unlatch(s,c,user);
                Check(c.Open && c.freed==5 && s.Raid.coins==500,"Two final latches");
            }
            else
            {
                Press(s,user,Buttons.Fire,Tick);
                s.Advance(2399*Tick);
                Check(c.freed==3 && c.owner==0,"New 20 second interval");
                s.Advance(Tick);
                Check(c.freed==2 && events.Count==2,"Fresh delay");
            }
        }
    }
    static void DuringLock()
    {
        foreach(string action in new[]{"ordinary","attack","ultimate","drink","stun","shove","grab","several","radio","hold"})
        {
            var s=Chests();var p=s.Players[0];var c=s.Vault(0);
            c.rarity=action=="several"?1:0;
            if(action=="ultimate"){Arm(s,p,School.Fire,0,20);p.record.charge=1;}
            if(action=="drink"){p.Bag.Add(s.Run.New(Kind.Soup,0),5);p.record.hp=83;}
            StartLock(s,c,p);Unlatch(s,c,p);
            if(action=="ordinary")
            {
                float zone=c.arc;
                s.Hurt(p,1);s.Advance(.2-Tick);
                Check(c.owner==p.Id && zone==c.arc,"Ordinary hit preserves sector");
                Unlatch(s,c,p);Check(c.Open && c.freed==2,"Open 0.2 s after damage");continue;
            }
            if(action=="radio")
            {
                s.Run.radio=true;p.p=c.p+c.Front*2;
                s.Command(p.Id,new Intent{held=Buttons.Radio|Buttons.Voice,yaw=c.yaw});
                s.Advance(3.13);
                Check(p.radio && c.owner==p.Id && c.freed==1,"Free look and PTT");
                continue;
            }
            if(action=="hold")
            {
                Unlatch(s,c,p,false);
                long missed=c.miss;
                s.Advance(.1-Tick);
                Press(s,p,Buttons.Interact,Tick);
                s.Advance(46*Tick);
                s.Command(p.Id,new Intent{held=Buttons.Interact,down=Buttons.Interact});
                s.Advance(3.17);
                Check(c.miss==missed && c.freed==1 && c.owner==p.Id && s.state.cues.Count(e=>e.name=="clang")==1,"Held from 0.49s");
                continue;
            }
            if(action=="attack" || action=="drink" || action=="ultimate")
            {
                Unlatch(s,c,p,false);s.Advance(.2-Tick);
                Press(s,p,action=="ultimate"?Buttons.Use:Buttons.Fire,Tick);
                Check(p.pose==(action=="attack"?Pose.Shoot:action=="drink"?Pose.Drink:Pose.Ultimate),"Interrupt with "+action);
            }
            else if(action=="grab")
            {
                p.grabbedBy=400;s.Advance(Tick);p.grabbedBy=-1;
            }
            else
            {
                if(action=="several")Unlatch(s,c,p);
                s.Hurt(p,7,action=="shove"?0:.42f,action=="stun"?default:V.Right);
            }
            int freed=action=="several"?2:1;
            Check(c.owner==0 && p.lockId==-1 && !c.Open && c.freed==freed && c.release==s.Now+2400,"Release for "+action);
            s.Advance(20);
            Check(c.freed==freed-1 && !c.Open && s.Raid.coins==0,"One restore after "+action);
            if(freed==2){s.Advance(5);Check(c.freed==0,"Second restore");}
        }
        var game=Chests();var a=game.Players[0];var b=game.Players[1];var box=game.Vault(0);
        box.rarity=0;
        StartLock(game,box,a);Unlatch(game,box,a);
        b.Warp(box.p+box.Front*1.14f+box.Front.Turn(90)*.79f,180);
        game.Command(a.Id,new Intent{down=Buttons.Fire});
        game.Command(b.Id,LookAt(game,b,box.Clasp,Buttons.Interact));
        game.Advance(Tick);
        Check(a.pose==Pose.Shoot && b.lockId==box.id && box.owner==b.Id && box.freed==1,"Transfer on the same tick");
        game.Raid.dice=new Dice(SeedFor(1));Unlatch(game,box,b);
        Check(box.opener==b.Id && game.Raid.coins==50,"Last player opens");
    }

    static void PayoutSeries()
    {
        foreach(bool jackpot in new[]{false,true})
        foreach(int party in new[]{1,2})
        {
            var s=Chests(7321,party);
            int payouts=0;
            s.Sound=e=>{if(e.name==(jackpot?"lottery":"doubloons"))payouts++;};
            for(int i=0;i<4;i++)
            {
                var c=s.Vault(i);
                c.rarity=i;
                var p=s.Players[i%party];
                StartLock(s,c,p);
                for(int j=0;j<=i;j++)Unlatch(s,c,p);
                s.Raid.dice=new Dice(SeedFor(jackpot?2:1));Unlatch(s,c,p);
                int total=new[]{50,150,400,900}[i]*(jackpot?5:1);
                Check(c.Open && c.opener==p.Id && s.Raid.coins==total && s.Run.coins==600,"Payout total "+total);
                s.Advance(3.4);Press(s,p,Buttons.Interact);
                Check(s.Raid.coins==total && c.paid && payouts==i+1,"One effect per chest");
            }
        }
    }

    static void LockExamples()
    {
        TurnAndPress();RestoreLatches();DuringLock();PayoutSeries();
        Console.WriteLine("Expedition locks: all tiers 30/60/120, zero wrap, restores to 40s, 10 interruptions and 1/2 player payouts OK");
    }
}
