using System;
using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        sealed class EmptyBottle
        {
            public V p,velocity;
            public int owner,level;
            public long expire;
        }
        readonly List<EmptyBottle> bottles=new();
        public const float ShellGravity=10.4f,ShellWidth=.103f;
        void DiscardFlask(PlayerState p)
        {
            var bottle=new EmptyBottle
            {
                p=p.poseArg==p.Id?p.Eye(rules)+new V(.362f,-.075f,.59f).Turn(p.yaw):
                    p.aimTarget+new V(.151f,.332f,-.096f).Turn(p.yaw),
                velocity=new V(1.63f,.38f,2.77f).Turn(p.yaw),
                owner=p.Id,level=state.levelSerial,expire=Now+Ticks(1.91f)
            };
            bottles.Add(bottle);
            Cue("discard",bottle.p,p,0,bottle.velocity);
        }
        void Glass(float dt)
        {
            for(int i=bottles.Count-1;i>=0;i--)
            {
                var b=bottles[i];
                if(b.level!=state.levelSerial){bottles.RemoveAt(i);continue;}
                V move=(b.velocity-V.Up*(.5f*ShellGravity*dt))*dt;
                b.velocity.y-=ShellGravity*dt;
                float d=move.Length;
                float hit=map.Ray(b.p,move.Unit,d,null,null,ShellWidth);
                b.p+=move.Unit*hit;
                if(hit>=d && Now<b.expire && b.p.y>map.FloorAt(b.p,ShellWidth)+ShellWidth)continue;
                Cue("glass",b.p,state.Player(b.owner));
                Noise(b.p,rules.test.hearing[6],-b.owner);
                bottles.RemoveAt(i);
            }
        }
        public float ItemRadius(Item it) => it.kind switch {
            Kind.Staff=>.109f,Kind.Toy=>.222f,Kind.Soup=>rules.layout.radii[it.variant],
            Kind.Soul=>.148f,Kind.Potion=>.135f,_=>.162f};
        public float ItemHeight(Item it) => it.kind switch {
            Kind.Staff=>.106f,Kind.Toy=>.265f,Kind.Soup=>.073f+it.variant*.014f,
            Kind.Soul=>.153f,Kind.Potion=>.206f,_=>.161f};
        public Drop FindDrop(int id)
        {
            foreach(var d in Drops)if(d.item.id==id)return d;
            return null;
        }
        public Drop Scatter(Item item,V point,V velocity=default,PlayerState source=null,float heading=0,bool staticItem=false)
        {
            var d=new Drop{item=item,p=point,velocity=velocity,yaw=heading,
                wait=source==null?0:rules.test.dropDelay,source=source?.Id??0,resting=staticItem};
            StartMotion(d,!staticItem);
            Drops.Add(d);
            Mark();
            return d;
        }
        bool PickUp(PlayerState p,int id,bool beam=false)
        {
            var d=FindDrop(id);
            if(d==null || d.grabber!=(beam?p.Id:0) || d.source==p.Id && d.wait>0 || d.item.Cursed && p.Bag.HasStarter)
            {
                if(d?.item.Cursed==true)p.Tell("У вас уже есть проклятый посох");
                return false;
            }
            if(!p.Bag.Add(d.item,StackSize)){p.Tell("Инвентарь заполнен");Cue("full",p.p,p);return false;}
            RemoveSupport(d);
            Drops.Remove(d);
            p.from=d.p;
            p.itemTime=0;
            if(d.item.Special && !beam) SpecialPickup(p,d.item);
            else
            {
                p.Begin(Pose.Catch,rules.test.pickupSeconds,beam?1:0,d.item);
                p.catchAxis=d.axis;p.catchAhead=d.ahead;
            }
            Cue("pickup",d.p,p,(int)d.item.kind);Mark();
            return true;
        }
        public void Toss(PlayerState p)
        {
            var item=p.Bag.Take();
            if(item==null)return;
            V dir=p.Look;
            V from=p.Eye(rules)-V.Up*.16f;
            float distance=map.Ray(from,dir,.64f,null,null,ItemRadius(item));
            var d=Scatter(item,from+dir*Max(0,distance-.045f),dir*rules.test.throwSpeed+V.Up*rules.test.throwLift,p,p.yaw);
            if(item.Special) SpecialDrop(p,d);
            p.Begin(Pose.Toss,rules.test.tossSeconds,0,item);
            Cue("toss",d.p,p,(int)item.kind);
        }
        partial void SpecialDrop(PlayerState p,Drop d);
        partial void SpecialPickup(PlayerState p,Item item);
        partial void RestoreDrop(Drop d);

        partial void MoveDrops(float dt)
        {
            Glass(dt);
            PhysicsStep(dt);
        }
    }
}
