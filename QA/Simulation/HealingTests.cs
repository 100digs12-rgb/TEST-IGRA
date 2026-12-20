using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void Vitality()
    {
        SpiritExamples();
        for(int i=0;i<4;i++)
        {
            var s=Range(out var p,out var e);
            var q=s.Join(new Profile());q.Warp(p.p+V.Forward*1.35f,180);
            q.record.hp=40;
            Shoot(s,p,e.Center);
            Check(e.series==0 && q.record.hp==40 && p.combo==1,"friendly fire");
            s.Advance(1);
            Arm(s,p,School.Heal,i,20);p.record.hp=30;
            Shoot(s,p,e.Center);
            Near(q.record.hp,40+new int[]{5,8,11,15}[i],"heal formula");
            Check(Math.Ceiling(q.record.hp)==40+new int[]{5,8,11,15}[i],"healing HUD "+i);
            Check(e.series==0 && p.record.hp==30 && p.combo==1,"heal only");
            q.record.hp=99;s.Advance(1);
            Shoot(s,p,e.Center);Near(q.record.hp,100,"cap");
            s.Advance(1);
            Arm(s,p,School.Rage,i,20);p.record.charge=1;Shoot(s,p,e.Center,true);
            Check(e.series>0 && q.record.hp==100 && p.combo==2,"pass ally");
            q.Warp(p.p+V.Right*1.22f,180);s.Advance(1);
            Arm(s,p,School.Heal,i,20);Shoot(s,p,e.Center);
            Check(e.series>0 && p.record.hp==30,"no dummy drain");
            e.breed=Breed.Drummer;e.hp=4;
            s.Advance(1);Shoot(s,p,e.Center);
            Near(p.record.hp,30+4*new double[]{.10,.15,.20,.30}[i],"real lost hp");
            Check(!e.Alive,"target died");
        }
        foreach(int count in new[]{1,5,10})
        for(int i=0;i<4;i++)
        {
            var s=Fresh();var p=s.Players[0];
            for(int j=1;j<count;j++)s.Join(new Profile());
            Arm(s,p,School.Heal,i,20);p.record.hp=1;
            p.record.charge=1;
            var times=new List<long>();
            s.Sound=c=>{if(c.name=="spirit")times.Add(s.Now);};
            s.Command(p.Id,new Intent{down=Buttons.Use,forward=1,held=Buttons.Run});
            s.Advance(1d/120);
            Check(times.Count==1 && p.pose==Pose.Summon && !p.running && p.record.charge==0,"immediate spirit");
            s.Command(p.Id,new Intent{down=Buttons.Jump|Buttons.Slot2|Buttons.Drop});
            s.Advance(1);
            Check(p.pose==Pose.Summon && p.Bag.active==0 && p.Held!=null && p.grounded,"channel input");
            s.Hurt(p,.05);
            s.Advance(1);
            int k=count+i*2+2;
            Check(p.pose==Pose.Idle && times.Count==k && times.Last()-times[0]==240,"channel length");
            for(int j=0;j<k;j++)
                Check(times[j]-times[0]==(int)Math.Ceiling(240d*j/(k-1)),"no drift");
            s.Advance(2);
            Near(p.record.hp,Math.Min(100,.95+k*new int[]{5,7,9,12}[i]),"healing sum");
        }
        {
            var s=Range(out var p,out var e);
            var b=s.Join(new Profile());var c=s.Join(new Profile());
            b.Warp(p.p+V.Forward*7,180);c.Warp(p.p+V.Forward*6,180);
            b.record.hp=1;c.record.hp=13;p.record.hp=93;
            s.map.Add("Stone",p.p+V.Up+V.Forward*3,new V(5,3,.6f));
            Arm(s,p,School.Heal,3,20);p.record.charge=1;
            var seq=new List<int>();
            s.Sound=x=>{if(x.name=="spirit")seq.Add(x.number);};
            Shoot(s,p,e.Center,true,.62);
            Check(seq.Take(4).SequenceEqual(new[]{b.Id,c.Id,p.Id,b.Id}),"spirit priorities "+string.Join(",",seq));
            int n=seq.Count;
            s.Hurt(p,1,.15f);
            s.Advance(3);
            Check(seq.Count==n && b.record.hp>1 && c.record.hp>13 && p.record.charge<.1,"interrupt, through walls");
        }
        {
            var s=Range(out var p,out var e);
            var b=s.Join(new Profile());var c=s.Join(new Profile());
            b.Warp(p.p+V.Forward*7,180);c.Warp(p.p+V.Forward*5,180);
            b.record.hp=1;c.record.hp=16;
            Arm(s,p,School.Heal,0,20);p.record.charge=1;
            Shoot(s,p,e.Center,true,.03);
            Check(s.state.spirits.Single().target==b.Id,"first");
            s.Die(p);s.Heal(b,100);
            s.Advance(.015);Check(s.state.spirits.Single().target==c.Id,"retarget");
            c.Warp(p.p+V.Forward*15,180);s.Advance(2);
            Near(c.record.hp,21,"past radius after caster death");
        }
        Console.WriteLine("Healing, allies, capped drain, 1/5/10 channel timing, retarget, interruption OK");
    }
}
