using System;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void HitVolumes()
    {
        Sight FireAt(Enemy e,V from,V to)
        {
            var ray=new Sight{from=from,dir=(to-from).Unit,range=18};
            ray.Test(e);
            Check(ray.enemy==e,"miss "+e.breed+" at "+to);
            return ray;
        }
        var s=Fresh();
        var boss=new Enemy(5,Breed.Beast,default,1000);
        V front=V.Forward*6+V.Up*1.52f;
        Near(s.Multiplier(boss,FireAt(boss,front,boss.Chest).zone),1,"closed");
        Near(s.Multiplier(boss,FireAt(boss,front,boss.Head).zone),1.25,"head");
        boss.Start(Mind.Dizzy,3);
        Near(s.Multiplier(boss,FireAt(boss,front,boss.Chest).zone),3,"heart");
        Near(s.Multiplier(boss,FireAt(boss,front,boss.Head).zone),1.25,"head only");
        Near(s.Multiplier(boss,FireAt(boss,-front+V.Up*3,boss.Chest).zone),1,"back");
        var d=new Enemy(7,Breed.Drummer,default,96);
        Near(s.Multiplier(d,FireAt(d,front,d.Spring).zone),1,"front");
        Near(s.Multiplier(d,FireAt(d,-front+V.Up*3,d.Spring).zone),2,"exposed spring");
        var c=new Enemy(8,Breed.Clown,default,280);
        Near(s.Multiplier(c,FireAt(c,front,c.Spring).zone),1.5,"coil");
        c.captive=1;c.hand=front;
        Check(FireAt(c,V.Right*3+V.Up*1.5f+front*.5f,(c.Shoulder+c.hand)*.5f).zone==Zone.Hand,"long arm");
        for(int i=0;i<3;i++)
        {
            s=Range(out var p,out var e);
            e.breed=(Breed)i;e.hp=e.maximum=1000;e.attack=i;
            e.Start(Mind.Prime,1);
            s.state.enemies.RemoveAt(1);
            e.p+=V.Forward*1.15f;
            var position=e.p;
            Check(!s.map.Blocked(position,e.Height,e.Radius),"push start overlaps prior obstacle");
            Arm(s,p,School.Fire,0,20);p.record.charge=1;
            Shoot(s,p,e.Center,true);
            Check(e.hp<1000,"blast hit");
            Check((i<2 && e.mind==Mind.Chase && e.cooldown==rules.factory.cooldowns[i]) ||
                (i==2 && e.mind==Mind.Prime && e.cooldown==0),"class interrupt "+i);
            s.Advance(.71);
            Near(V.Planar(e.p,position),new[]{3,1.5,.3}[i],"shove "+i,.008);
        }
        Console.WriteLine("Oriented hit volumes, class interrupts, blast distance OK");
    }
}
