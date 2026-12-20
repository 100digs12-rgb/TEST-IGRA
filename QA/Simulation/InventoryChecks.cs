using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static Intent LookAt(Simulation s,PlayerState p,V target,Buttons tap=0,Buttons held=0)
    {
        var v=target-p.Eye(rules);
        return new Intent{yaw=v.Heading,pitch=v.Pitch,down=tap,held=held};
    }
    static void Press(Simulation s,PlayerState p,Buttons button,double time=.02)
    {
        s.Command(p.Id,new Intent{yaw=p.yaw,pitch=p.pitch,down=button});s.Advance(time);
    }
    static void Inventory()
    {
        var s=Fresh();
        var p=s.Players[0];
        var q=s.Join(new Profile{id="ally",alias="Маяк"});
        Check(q.Id!=p.Id && p.Held.Cursed && q.Held.Cursed && q.Held.id!=p.Held.id,"individual starter");
        Check(!s.Command(p.Id,new Intent{yaw=float.NaN}) && !s.Command(155,new Intent()),"unknown player");
        var bag=new InventoryState();
        for(int i=0;i<15;i++)Check(bag.Add(s.Run.New(Kind.Soup,2),s.StackSize),"stack "+i);
        Check(bag.slots.All(x=>x.Count==5)&&!bag.Add(s.Run.New(Kind.Soup,2),5),"stack denied");
        Check(bag.slots.SelectMany(x=>x.items).Select(x=>x.id).Distinct().Count()==15,"all different");
        bag.Take();
        Check(!bag.Add(s.Run.New(Kind.Soup,1),5),"stack sizes");
        var toy=s.Run.New(Kind.Toy,2);
        Check(bag.Add(toy,5) && bag.carry==toy && !bag.Add(s.Run.New(Kind.Staff,0),5) && bag.Take()==toy && bag.Held.kind==Kind.Soup,"special");
        var starter=p.Held;
        Press(s,p,Buttons.Slot2);
        Check(p.Held==null,"empty hands");
        Press(s,p,Buttons.Slot1);
        Check(p.Held==starter,"weapon id");
        p.record.hp=38;
        var food=s.Run.New(Kind.Soup,0);
        p.Bag.Add(food,5);
        s.Command(p.Id,new Intent{down=Buttons.Fire|Buttons.Jump,forward=1,held=Buttons.Run});
        s.Advance(.61);
        Check(p.pose==Pose.Drink&&p.Held==food&&p.record.hp==38&&p.running,"moving drink");
        s.Advance(.38);
        Check(p.record.hp==38&&p.Held==food,"healing too early");
        s.Advance(.01);
        Check(p.record.hp==63&&p.Held==null,"healing time");
        s.Command(p.Id,new Intent());s.Advance(.4);
        Check(p.pose==Pose.Idle,"after drink");
        p.Warp(new V(0,0,-1),0);
        q.Warp(new V(0,0,.2f),180);
        var potion=s.Run.New(Kind.Potion,3);
        p.Bag.Add(potion,5);
        Press(s,p,Buttons.Use,.8);
        Check(p.pose==Pose.Pour && p.poseArg==q.Id && q.record.upgrades[3]==0,"aim ally");
        s.Advance(.8);
        Check(p.Held==null && q.record.upgrades[3]==1 && p.record.upgrades[3]==0,"apply ally");
        p.Bag.Add(s.Run.New(Kind.Potion,1),5);
        Press(s,p,Buttons.Fire,1.53);
        Check(p.MaxHP(rules)==110 && p.record.hp==73&&q.MaxHP(rules)==100,"apply self");
        p.record.upgrades[2]=rules.player.potion.cap[2];
        potion=s.Run.New(Kind.Potion,2);
        p.Bag.Add(potion,5);
        Press(s,p,Buttons.Fire);
        Check(p.Held==potion && p.pose==Pose.Idle,"speed cap");
        Press(s,p,Buttons.Use,.52);q.Warp(new V(2,0,-2),0);s.Advance(1.3);
        Check(p.Held==potion&&q.record.upgrades[2]==0,"ally moved");
        Press(s,p,Buttons.Drop,3);
        var d=s.FindDrop(potion.id);
        Check(p.Held==null && d!=null && d.resting && d.p.Finite,"drop");
        Check(d.p.z<s.Layout.half[1]+4.24f && d.p.y>=.1f,"walls floor");
        q.Warp(d.p.WithY(0)-V.Forward*1.22f,0);
        s.Command(q.Id,LookAt(s,q,d.p,Buttons.Interact));
        s.Advance(.3);
        Check(q.Held==potion && !s.Drops.Any(),"passed item "+d.p+" "+q.p);
        q.record.hp=20;q.Bag.Add(s.Run.New(Kind.Soup,1),5);
        Press(s,q,Buttons.Fire,.34);s.Hurt(q,5,.3f);s.Advance(.75);
        Check(q.record.hp==15&&q.Held?.kind==Kind.Soup,"stun interrupts");
        Press(s,q,Buttons.Fire,1.3);
        Check(q.record.hp==65&&q.Held==null,"resume");
        Console.WriteLine("Inventory, pouring, interruption, transfer and movement OK");
    }
    static partial void MoreTests(string[] args)
    {
        Inventory();
        Stations(args);
    }
    static partial void Stations(string[] args);
}
