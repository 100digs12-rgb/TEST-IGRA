using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    // Exact cases from the first expedition. The open strip is outside the decorated
    // tavern, so the 30 m measurement is not shortened by furniture or a stair.
    static Simulation Infirmary(int rank,float distance,out PlayerState caster,out PlayerState target)
    {
        var s=Fresh();
        caster=s.Players[0];target=s.Join(new Profile());
        caster.Warp(new V(0,0,66),0);target.Warp(caster.p+V.Forward*distance,180);
        Arm(s,caster,School.Heal,rank,20);
        caster.record.charge=1;target.record.hp=7;
        return s;
    }

    static void Launch(Simulation s,PlayerState p,double duration=Tick)
    {
        s.Command(p.Id,new Intent{down=Buttons.Use,held=Buttons.Use,yaw=p.yaw});
        s.Advance(duration);
        s.Command(p.Id,new Intent{yaw=p.yaw});
    }
    static void BoundariesAndWalls()
    {
        for(int k=0;k<4;k++)
        {
            int radius=new[]{10,15,20,30}[k];
            foreach(float distance in new[]{radius-.01f,(float)radius,radius+.01f})
            {
                var s=Infirmary(k,distance,out var p,out var q);
                Launch(s,p);
                Check((s.state.spirits.SingleOrDefault()?.target==q.Id)==(distance<=radius),"Search "+k+" at "+distance);
                s.Advance(4.5);
                Check((q.record.hp>7)==(distance<=radius),"Heal "+k+" at "+distance);
            }
        }
        foreach(string barrier in new[]{"Stone","Gate","Floor","Ceiling"})
        {
            var s=Infirmary(0,9,out var p,out var q);
            if(barrier=="Floor" || barrier=="Ceiling")
            {
                if(barrier=="Floor")q.Warp(q.p.WithY(s.Layout.lower)-V.Forward*2,180);
                else p.Warp(p.p.WithY(s.Layout.lower)+V.Forward*2,0);
                s.map.Add(barrier,p.p.WithY(-.42f)+V.Forward*4,new V(20,.56f,20));
            }
            else s.map.Add(barrier,p.p+V.Up*1.6f+V.Forward*4.5f,new V(12,3.2f,.75f));
            Check(!s.map.Visible(s.Heart(p),s.Heart(q)),"Obstacle "+barrier);
            Launch(s,p);
            Check(s.state.spirits.Count==1,"Cast across "+barrier+" at "+V.Distance(p.p,q.p));
            var spirit=s.state.spirits.Single();
            bool inside=false,through=false;
            for(int j=0;j<120 && s.state.spirits.Contains(spirit);j++)
            {
                s.Advance(Tick);
                inside|=spirit.inside;
                through|=inside&&!spirit.inside;
            }
            Check(inside && through && q.record.hp==12,"Through "+barrier);
        }
    }

    static void HealingFigures()
    {
        foreach(int hp in new[]{500,980,1000})
        {
            var s=Infirmary(3,3,out var p,out var q);
            q.record.upgrades[1]=90;q.record.hp=hp;
            Shoot(s,p,s.Heart(q));
            Near(q.record.hp,Math.Min(1000,hp+60),"HP of 1000");
            Check(p.combo==1,"Healing never raises combo");
        }
        for(int k=0;k<4;k++)
        foreach(int hp in new[]{50,98})
        {
            var s=Range(out var p,out var e);
            Arm(s,p,School.Heal,k,1);
            var beam=new Shot(rules,p.Held.weapon);
            Near(beam.Direct*80/beam.Power,24+8*k,"Heal damage scaled to 80 power "+k);
            // Ensure even the common staff can remove the last 20 hp.
            p.Held.weapon.level=1;e.breed=Breed.Drummer;e.hp=e.maximum=20;
            p.record.hp=hp;
            int hits=(int)Math.Ceiling(20/beam.Direct);
            for(int j=0;j<hits;j++)
            {
                Shoot(s,p,e.Center);
                if(j<hits-1)s.Advance(1.25);
            }
            Check(!e.Alive && p.combo==hits+1,"Damage and combo "+k);
            Near(p.record.hp,Math.Min(100,hp+new int[]{2,3,4,6}[k]),"Actual HP drain "+k);
            double retained=p.record.hp;
            s.Advance(1.5);Shoot(s,p,e.Center);
            Near(p.record.hp,retained,"No life drain on a dead enemy");
            float normal=rules.staff.power[k];
            try
            {
                // The design examples use the same nominal 80 damage at every rarity.
                // Keep that hypothetical table local to the check.
                rules.staff.power[k]=80;
                var match=Range(out var healer,out var enemy);
                Arm(match,healer,School.Heal,k,1);
                healer.record.hp=hp;
                enemy.breed=Breed.Drummer;enemy.maximum=enemy.hp=20;
                Shoot(match,healer,enemy.Center);
                Check(!enemy.Alive && healer.combo==2,"One hit with base power 80");
                Near(healer.record.hp,Math.Min(100,hp+new int[]{2,3,4,6}[k]),"Single-hit overkill drain");
            }
            finally {rules.staff.power[k]=normal;}
        }
    }

    static void ExpectedHealing()
    {
        var s=Infirmary(0,7,out var p,out var q);
        var r=s.Join(new Profile());r.Warp(p.p+V.Forward*9,180);
        p.record.hp=20;q.record.upgrades[1]=90;q.record.hp=300;
        r.record.upgrades[1]=490;r.record.hp=100;
        var order=new List<int>();
        s.Sound=x=>{if(x.name=="spirit")order.Add(x.number);};
        Launch(s,p,3.5);
        Check(order.SequenceEqual(new[]{r.Id,p.Id,q.Id,r.Id,r.Id}),"Five recipients "+string.Join(",",order));
        Near(p.record.hp,25,"First 25%");
        Near(q.record.hp,350,"Second 35%");
        Near(r.record.hp,850,"Third 17%");
        // A spirit already travelling to a player is counted once.
        s=Infirmary(0,9.82f,out p,out q);
        p.record.hp=20;
        q.record.upgrades[1]=90;q.record.hp=230;
        s.state.spirits.Add(new Spirit{caster=q.Id,target=p.Id,rarity=0,p=q.p+V.Up,start=s.Now,visited=new List<int>()});
        Launch(s,p);
        Check(s.state.spirits.Count==2 && s.state.spirits[1].target==q.Id,"23% before expected 25%");
        s=Infirmary(0,9.91f,out p,out q);
        q.record.hp=98;
        order.Clear();
        s.Sound=x=>{if(x.name=="spirit" && x.number==q.Id)order.Add(x.number);};
        Launch(s,p,3.2);
        Check(order.Count==1 && q.record.hp==100,"No additional spirit after 98%");
    }

    static void PursuitAndLoss()
    {
        {
            var s=Infirmary(3,25,out var p,out var q);
            q.record.upgrades[1]=990;q.record.hp=1;
            var starts=new List<long>();
            int measured=0;
            s.Sound=x=>{if(x.name=="spirit")starts.Add(s.Now);};
            var start=p.Eye(rules)+new V(.47f,.67f,.46f);
            s.Command(p.Id,new Intent{down=Buttons.Use});
            var previous=new Dictionary<int,V>();
            int arrivals=0;
            for(int i=0;i<451;i++)
            {
                s.Advance(Tick);
                if(q.record.hp>1){Near(q.record.hp,1201,"12% per spirit");arrivals++;q.record.hp=1;}
                foreach(var spirit in s.state.spirits)
                {
                    var before=previous.TryGetValue(spirit.id,out var v)?v:start;
                    double speed=V.Distance(before,spirit.p)/Tick;
                    long age=s.Now-spirit.start;
                    if(age==0 || age==60)
                    {
                        Near(speed,age==0?5:25,"Spirit acceleration "+age,.002);
                        measured++;
                    }
                    previous[spirit.id]=spirit.p;
                }
            }
            Check(measured==20 && starts.Count==10 && starts.Last()-starts.First()==240,"First and last spirit");
            Check(arrivals==10,"All legendary spirits arrive");
        }
        {
            var s=Infirmary(3,1,out var p,out var q);
            Launch(s,p);s.Advance(.36);
            Check(q.record.hp>7,"Contact before 0.5s");
        }
        {
            var s=Infirmary(3,8,out var p,out var q);
            q.record.upgrades[2]=20;
            s.Command(q.Id,new Intent{forward=1,held=Buttons.Run});
            Launch(s,p);
            s.Advance(.93);
            Near(q.speed,10,"Runner 10 m/s",.002);
            Check(q.record.hp>7,"Catching a runner");
        }
        foreach(string outcome in new[]{"partial","full","dead","alone"})
        {
            var s=Infirmary(0,9,out var p,out var q);
            var next=s.Join(new Profile());next.Warp(p.p+V.Forward*20,180);next.record.hp=42;
            int faded=0;s.Sound=n=>{if(n.name=="fadeSpirit")faded++;};
            Launch(s,p,.45);
            var sp=s.state.spirits.Single();
            Check(sp.target==q.Id,"First target");
            s.Hurt(p,.001,.1f);
            s.Heal(p,1); // Stop channelling and remove the caster from the replacement pool.
            q.Warp(p.p+V.Forward*12,0);
            if(outcome!="alone")next.Warp((sp.p+V.Forward*8).WithY(0),180);
            if(outcome=="dead")s.Die(q);
            else s.Heal(q,outcome=="partial"?91:100);
            s.Advance(Tick);
            if(outcome=="partial")Check(sp.target==q.Id,"Keep original beyond radius");
            else if(outcome=="alone")Check(faded==1 && !s.state.spirits.Any(),"Fade without replacement");
            else Check(sp.target==next.Id && V.Distance(next.p,p.p)>10,"Replacement uses spirit location");
            s.Advance(2);
            if(outcome=="partial")Near(q.record.hp,100,"Only 2 HP missing");
            Near(next.record.hp,outcome=="full" || outcome=="dead"?47:42,"Retarget final "+outcome);
        }
    }

    static void ChannelCases()
    {
        foreach(string stop in new[]{"hurt","stun","shove","dead","late"})
        {
            var s=Infirmary(0,9,out var p,out var q);
            int launches=0;
            s.Sound=e=>{if(e.name=="spirit")launches++;};
            Launch(s,p,(stop=="late"?2:1)+Tick);
            Check(launches==(stop=="late"?4:2),"Launches before "+stop);
            if(stop=="dead")s.Die(p);
            else s.Hurt(p,1,stop=="stun" || stop=="late"?.41f:0,stop=="shove"?V.Right:default);
            s.Advance(2.4);
            bool full=stop=="hurt" || stop=="late";
            Check(launches==(full?4:2),"Launches after "+stop);
            Check(q.record.hp>=(full?22:17) && s.state.spirits.Count==0,"Heal after "+stop);
            Check(p.record.charge<.05,"No charge refund");
        }
    }
    static void SpiritExamples()
    {
        BoundariesAndWalls();
        HealingFigures();
        ExpectedHealing();
        PursuitAndLoss();
        ChannelCases();
        Console.WriteLine("Expedition healing: 10/15/20/30m, 4 walls/floors, 5 to 25m/s, 10m/s runner, allocation, 5 interruptions OK");
    }
}
