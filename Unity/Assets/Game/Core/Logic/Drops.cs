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
                p=p.Eye(rules)+new V(.362f,-.075f,.59f).Turn(p.yaw),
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
            Drops.Add(d);
            Mark();
            return d;
        }
        void PickUp(PlayerState p,int id)
        {
            var d=FindDrop(id);
            if(d==null || d.source==p.Id && d.wait>0 || d.item.Cursed && p.Bag.HasStarter)
            {
                if(d?.item.Cursed==true)p.Tell("У вас уже есть проклятый посох");
                return;
            }
            if(!p.Bag.Add(d.item,StackSize)){p.Tell("Инвентарь заполнен");Cue("full",p.p,p);return;}
            Drops.Remove(d);
            p.from=d.p;
            p.itemTime=0;
            if(d.item.Special) SpecialPickup(p,d.item);
            else p.Begin(Pose.Catch,rules.test.pickupSeconds,0,d.item);
            Cue("pickup",d.p,p,(int)d.item.kind);Mark();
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
            for(int i=Drops.Count-1;i>=0;i--)
            {
                var d=Drops[i];
                d.wait=Dec(d.wait,dt);
                if(d.resting)continue;
                float r=ItemRadius(d.item),h=ItemHeight(d.item);
                V feet=d.p-V.Up*h;
                // Keep velocity separate from spin. A low bounce cannot tunnel through a counter.
                V delta=d.velocity*dt;
                V move=map.Slide(feet,delta,h*2,r,false);
                if(Abs(move.x-feet.x-delta.x)>.00001f)d.velocity.x*=-.28f;
                if(Abs(move.z-feet.z-delta.z)>.00001f)d.velocity.z*=-.28f;
                float floor=map.FloorAt(move,r);
                float ceiling=map.Ceiling(move,h*2,r);
                float gravity=rules.test.dropGravity;
                move.y+=delta.y-gravity*dt*dt*.5f;
                d.velocity.y-=gravity*dt;
                if(move.y>=ceiling && d.velocity.y>0)
                {
                    move.y=ceiling;
                    d.velocity.y*=-.28f;
                }
                if(move.y<=floor+.00005f)
                {
                    move.y=floor;
                    float speed=-d.velocity.y;
                    d.velocity.y=Max(0,speed*.17f);
                    d.velocity.x*=.54f;d.velocity.z*=.54f;
                    if(speed>1.6f)
                    {
                        Cue("fallItem",move,null,(int)d.item.kind);
                        Noise(move,rules.test.hearing[5],-Math.Max(1,d.source));
                    }
                    if(speed<.83f && d.velocity.Flat.Sqr<.22f)
                    {
                        d.resting=true;d.velocity=default;
                        if(!Away)Mark();
                    }
                }
                d.p=move+V.Up*h;
                if(!d.resting)d.yaw=V.Wrap(d.yaw+dt*156);
                if(!d.p.Finite || d.p.y<Layout.lower-3 || Abs(d.p.x)>145 || Abs(d.p.z)>145)
                {
                    d.p=Away?Layout.Gate+V.Up:V.FromBlender(Layout.start)+V.Up;
                    d.velocity=default;
                    RestoreDrop(d);
                }
            }
        }
    }
}
