using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void Near(double actual, double expected, string title, double tol=.00005)
        =>Check(Math.Abs(actual-expected)<=tol,title+" "+actual+" expected "+expected);
    static Simulation Range(out PlayerState p,out Enemy e)
    {
        var s=Fresh();
        p=s.Players[0];e=s.state.enemies[0];
        p.Warp(new V(-1.42f,rules.layout.lower,7.88f),0);
        return s;
    }
    static void Arm(Simulation s,PlayerState p,School school,int rarity=0,int level=1)
    {
        var item=s.Run.New(Kind.Staff,rarity,school);
        item.weapon.level=level;p.record.bag=new InventoryState();p.Bag.Add(item,5);
    }
    static void Shoot(Simulation s,PlayerState p,V target,bool ultimate=false,double seconds=0,bool hold=false)
    {
        var v=target-p.Eye(rules);
        s.Command(p.Id,new Intent{yaw=v.Heading,pitch=v.Pitch,down=ultimate?Buttons.Use:Buttons.Fire,held=hold?Buttons.Fire:0});
        if(seconds<=0)seconds=ultimate?.5:(double)s.Ticks(new Shot(rules,p.Held.weapon).Prepare)/rules.player.step_hz;
        s.Advance(seconds);
    }
    static void BattleBasics()
    {
        var direct=new double[]{20,30,45,80,20,30,45,80,20,30,45,80,32,48,72,128,6,12,22.5,48};
        for(int i=0;i<20;i++)
        {
            var s=Range(out var p,out var e);
            Arm(s,p,(School)(i/4),i%4);
            var shot=new Shot(rules,p.Held.weapon);
            Near(shot.Direct,direct[i],"normal "+i);
            Near(shot.Interval,1.2-.2*(i%4),"cadence "+i);
            Shoot(s,p,e.Center,false,shot.Prepare-1.0/120);
            Check(e.series==0 && p.pose==Pose.Shoot,"windup "+i);
            s.Advance(1.0/120);
            Near(e.series,direct[i],"release "+i);
            Check(p.pose==Pose.Idle && p.combo==2,"combo");
            s.Advance(119.0/120);
            Check(e.series>0 && p.combo==2,"fade");
            s.Advance(1.0/120);
            Check(e.series==0,"reset exactly 1");
            s.Advance(4);
            Check(p.combo==1,"reset exactly 5 "+p.comboTime);
        }
        {
            var s=Range(out var p,out var e);
            Shoot(s,p,e.Center);
            Near(e.series,12,"starter");
            Check(new Shot(rules,p.Held.weapon).reach==14 && !new Shot(rules,p.Held.weapon).Unlocked,"starter limit");
            s.Advance(1);
            p.record.charge=1;
            Shoot(s,p,e.Center,true);
            Check(e.series==0 && p.record.charge==1,"starter ult denied");
            Arm(s,p,School.Fire,3,19);Shoot(s,p,e.Center,true);
            Check(e.series==0 && p.record.charge==1,"ult requires 20");
            Arm(s,p,School.Fire,3,20);p.record.charge=.5;Shoot(s,p,e.Center,true);
            Check(e.series==0 && p.record.charge<1,"ult requires charge");
            p.record.charge=1;
            Shoot(s,p,e.Center,true);
            Check(p.record.charge<.01 && p.combo==3,"spent charge kept combo");
            Near(e.series,441.6,"ult damage");
        }
        {
            var s=Range(out var p,out var e);
            s.Advance(120-1d/120);
            Check(p.record.charge<1,"early charge");
            s.Advance(1d/120);Check(p.record.charge==1,"full charge");
            int[] levels={1,10,20,30};
            for(int i=0;i<4;i++)
            {
                Arm(s,p,School.Fire,0,levels[i]);
                Near(new Shot(rules,p.Held.weapon).Direct,new[]{20,23.6,27.6,31.6}[i],"growth");
                Arm(s,p,School.Heal,0,levels[i]);
                Near(new Shot(rules,p.Held.weapon).reach,new[]{18,20,20,22}[i],"range");
                Arm(s,p,School.Rage,0,levels[i]);
                Near(new Shot(rules,p.Held.weapon).Direct,new[]{32,41.3,48.3,60.04}[i],"rage");
            }
            Arm(s,p,School.Fire,3,1);
            Shoot(s,p,e.Center,false,6.21,true);
            Check(p.combo==12,"hold repeat "+p.combo);Near(e.series,880,"unbroken series");
            var original=p.attackCooldown;
            p.Bag.Add(s.Run.New(Kind.Staff,3,School.Rage),5,false);
            Press(s,p,Buttons.Slot2);
            Check(p.Bag.active==1 && p.attackCooldown>0 && p.attackCooldown<original && p.combo==12 && p.record.charge==1,"retain");
        }
        {
            var s=Range(out var p,out var e);
            Shoot(s,p,e.Center,false,.11);
            s.Command(p.Id,new Intent{yaw=79});s.Advance(.19);
            Check(e.series==0,"aim on release");
            s.Advance(1.0);
            s.map.Add("Shield",p.p+V.Up+V.Forward,new V(.8f,2,.1f));
            Shoot(s,p,e.Center);
            Check(e.series==0 && p.combo==1,"wall");
        }
        Console.WriteLine("20 normal attacks, intervals, combo, release, charge and level boundaries OK");
    }
    static void BattleEffects()
    {
        var schools=new[]{School.Fire,School.Frost,School.Poison,School.Rage};
        for(int i=0;i<4;i++)
        {
            var s=Range(out var p,out var e);
            var other=s.state.enemies[1];
            Arm(s,p,schools[i],0,20);p.record.charge=1;
            Shoot(s,p,e.Center,true);
            Near(e.series,new[]{110.4,55.2,82.8,220.8}[i],"ultimate "+i);
            Near(other.series,i==0?44.16:0,"wave "+i);
            Check(p.combo==2 && !other.ailments.Any(),"one combo per hit");
            double ticks=0;
            s.Sound=cue=>{if(cue.name=="tick")ticks+=cue.strength;};
            s.Advance(5);
            Near(ticks,new[]{16.56,0,62.1,0}[i],"ticks "+i);
            Check(e.Alive && !e.ailments.Any() && p.combo==1 && (i==2?e.series>0:e.series==0),"timers");
        }
        {
            var s=Range(out var p,out var e);
            s.map.Add("Screen",e.p+new V(1,1,1),new V(6,3,.4f));
            Arm(s,p,School.Fire,0,20);p.record.charge=1;
            Shoot(s,p,e.Center,true);
            Check(e.series>0 && s.state.enemies[1].series==0,"wave blocked");
        }
        {
            var s=Range(out var p,out var e);
            var q=s.Join(new Profile());q.Warp(p.p+V.Right*1.06f,0);
            Arm(s,p,School.Poison,3,10);Arm(s,q,School.Fire,3,10);
            Shoot(s,p,e.Center);long at=s.Now;
            s.Advance(.15);Shoot(s,q,e.Center);
            Near(e.series,2*94.4,"two players sum");
            Check(e.ailments.Count==2,"compatible");
            s.Advance(.15);
            p.Held.weapon.level=30;Shoot(s,p,e.Center);
            Check(e.ailments[0].due==at+120 && e.ailments[0].stacks==2 && e.ailments[0].left==5,"refresh");
            double n=0;s.Sound=cue=>{if(cue.name=="tick")n+=cue.strength;};
            s.Advance(.4);
            Near(n,63.2,"new strength, existing timer");
            Arm(s,q,School.Poison,3,10);Shoot(s,q,e.Center);
            Check(e.ailments.Count==3,"independent doses");
            Check(p.combo==3 && q.combo==3,"independent combo");
        }
        {
            var s=Range(out var p,out var e);
            Arm(s,p,School.Frost,3,30);
            Shoot(s,p,e.Center,false,1.35,true);
            Check(e.Frozen(s.Now) && e.frozen-s.Now==600 && e.immune-s.Now==1800,"three hits");
            s.Command(p.Id,default);s.Advance(5);
            Check(!e.Frozen(s.Now) && e.cold==0 && e.immune-s.Now==1200,"thaw");
            p.record.charge=1;Shoot(s,p,e.Center,true);
            Check(!e.Frozen(s.Now) && e.slowed>s.Now,"shared immunity");
            s.Advance(9);p.record.charge=1;Shoot(s,p,e.Center,true);
            Check(e.Frozen(s.Now),"new freeze");
        }
        Console.WriteLine("Ultimate areas, wave, multi-player series, DoT stacking, frost and immunity OK");
    }
    static partial void BattleTests(string[] args)
    {
        BattleBasics();BattleEffects();Vitality();HitVolumes();
        TerrainTests(args);
    }
    static partial void TerrainTests(string[] args);
}
