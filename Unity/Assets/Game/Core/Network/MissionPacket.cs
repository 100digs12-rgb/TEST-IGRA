using System;

namespace Abyss.Core
{
    public sealed partial class Wire
    {
        void Mission(ExpeditionState m)
        {
            Field(ref m.participants);Field(ref m.level);Field(ref m.coins);Field(ref m.powered);
            Check(m.participants>=1 && m.participants<=10 && m.level>=1);
            Field(ref m.left);
            Fixed(ref m.roster,m.participants);
            Field(ref m.resultAt);Field(ref m.seals);Field(ref m.even);Field(ref m.remains);
            Field(ref m.boss);Field(ref m.vanquished);Field(ref m.settled);Field(ref m.blast);
            Thing(ref m.toy);Field(ref m.carrier);Field(ref m.lastCarrier);Field(ref m.installedBy);
            Field(ref m.angryUntil);Field(ref m.placed);Field(ref m.lastKnown);
            Field(ref m.removed);
            var fog=m.chart;
            Unsigned(ref fog.rooms);Field(ref fog.exit);Field(ref fog.machine);Field(ref fog.pedestal);
            Field(ref fog.plush);Field(ref fog.count);
            if(read)m.plan=new FloorPlan();
            Building(m.plan);
            Many(m.boxes,50,Lock);
            for(int i=0;i<m.boxes.Count;i++)Check(m.boxes[i].id==i);
        }
        void Building(FloorPlan f)
        {
            Field(ref f.seed);Field(ref f.side);Field(ref f.entrance);Field(ref f.chamber);
            Field(ref f.toys);Field(ref f.arcade);Field(ref f.beast);Field(ref f.pile);
            Field(ref f.frame);Field(ref f.attempt);Field(ref f.revision);
            Field(ref f.pitch);Field(ref f.height);Field(ref f.width);
            Field(ref f.arcadeAt);Field(ref f.toy);Field(ref f.pedestal);Field(ref f.arcadeSide);
            Field(ref f.fallback);
            Check(f.side>=2 && f.side<=6 && f.pitch>8 && f.pitch<=48 && f.height>2 && f.height<=24 &&
                f.width>=1 && f.width<=18 && f.beast>=0 && f.beast<3 && f.pile>=0 && f.pile<4 &&
                f.frame>=0 && f.frame<4 && f.arcadeSide>=0 && f.arcadeSide<4);
            int n=f.side*f.side;
            Check(f.entrance>=0 && f.entrance<n && f.chamber>=0 && f.chamber<n && f.toys>=0 && f.toys<n && f.arcade>=0 && f.arcade<n);
            if(read)f.cells=new Cell[n];
            Check(f.cells.Length==n);
            for(int i=0;i<n;i++)
            {
                if(read)f.cells[i]=new Cell{index=i};
                var c=f.cells[i];
                byte hall=Tag((byte)c.hall,(byte)Hall.Chamber);
                if(read)c.hall=(Hall)hall;
                Field(ref c.doors);Field(ref c.design);Field(ref c.dark);
                Field(ref c.p);Field(ref c.w);Field(ref c.d);
                Check(c.w>=2 && c.w<25 && c.d>=2 && c.d<25 && c.doors>=0 && c.doors<=15);
            }
            int edges=Count(read?0:f.links.Length,2*n);
            if(read)f.links=new Link[edges];
            for(int i=0;i<edges;i++)
            {
                if(read)f.links[i]=new Link();
                var l=f.links[i];
                Field(ref l.a);Field(ref l.b);Field(ref l.side);Field(ref l.blocked);
                Check(l.a>=0 && l.a<n && l.b>=0 && l.b<n && l.side>=0 && l.side<4 && l.a!=l.b);
            }
            if(read)Check(f.Connected());
        }
        void Lock(Treasure c)
        {
            Field(ref c.id);Field(ref c.yaw);Field(ref c.rarity);Field(ref c.freed);Field(ref c.owner);
            Field(ref c.opener);Field(ref c.coins);Field(ref c.skin);Field(ref c.arc);
            Field(ref c.begin);Field(ref c.release);Field(ref c.miss);Field(ref c.press);Field(ref c.opened);
            byte result=Tag((byte)c.result,(byte)Prize.Trick);
            if(read)c.result=(Prize)result;
            Field(ref c.p);Thing(ref c.staff);Field(ref c.paid);Field(ref c.bit);Field(ref c.found);
            Check(c.rarity>=0 && c.rarity<4 && c.freed>=0 && c.freed<=5 && c.skin>=0 && c.skin<5);
        }
        void Monster(Enemy e)
        {
            byte breed=Tag((byte)e.breed,(byte)Breed.Target);
            byte mind=Tag((byte)e.mind,(byte)Mind.Waiting);
            if(read){e.breed=(Breed)breed;e.mind=(Mind)mind;}
            Field(ref e.id);Field(ref e.variant);Field(ref e.target);Field(ref e.attack);
            Field(ref e.cold);Field(ref e.captive);Field(ref e.p);Field(ref e.facing);Field(ref e.hand);
            Field(ref e.shove);Field(ref e.hp);Field(ref e.maximum);Field(ref e.series);Field(ref e.arm);
            Field(ref e.slowed);Field(ref e.frozen);Field(ref e.immune);Field(ref e.faded);Field(ref e.wounded);
            Field(ref e.cooldown);Field(ref e.special);Field(ref e.age);Field(ref e.duration);
            Field(ref e.stride);Field(ref e.pace);Field(ref e.tracking);Field(ref e.actionRate);
            Field(ref e.connectedHit);Field(ref e.serial);Field(ref e.aim);
            Field(ref e.since);Field(ref e.due);Field(ref e.regularDue);Field(ref e.chargeDue);
            Field(ref e.initial);Field(ref e.torn);Field(ref e.chargeDir);
            Check(!e.Boss || e.variant>=0 && e.variant<3);
            Many(e.ailments,80,Status);
        }
        void Status(Ailment a)
        {
            byte school=Tag((byte)a.type,(byte)School.Heal);
            if(read)a.type=(School)school;
            Field(ref a.owner);Field(ref a.stacks);Field(ref a.left);Field(ref a.damage);Field(ref a.due);
        }
        void SpiritState(Spirit a)
        {
            Field(ref a.id);Field(ref a.caster);Field(ref a.target);Field(ref a.rarity);
            Field(ref a.start);Field(ref a.p);Field(ref a.toward);Field(ref a.inside);
            Check(a.rarity>=0 && a.rarity<4);
        }
    }
}
