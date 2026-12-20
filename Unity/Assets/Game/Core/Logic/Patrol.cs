using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public void Voice(PlayerState p,float strength,bool radio)
        {
            if(p==null || !p.connected || !p.Alive || strength<.023f || !float.IsFinite(strength))return;
            p.voiceTimer=.224f;
            float radius=rules.test.hearing[7]*Math.Clamp(strength,.04f,1);
            Noise(p.p,radius,p.Id);
            if(radio && Run.radio)
                foreach(var q in Players)if(q!=p && q.connected && q.Alive)
                    Noise(q.p,radius*rules.test.radioNoise,q.Id);
        }

        partial void Noise(V where,float distance,int source)
        {
            if(!Away || Hunted!=0 || Lift.Locked || distance<=.01f)return;
            foreach(var e in state.enemies)
            {
                if(e.Boss || e.Dummy || !e.Alive || e.Box)continue;
                float d=V.Distance(e.p,where);
                if(d>distance)continue;
                float weight=(distance-d*.93f)/(1+.111f*d);
                if(e.breed==Breed.Mouse && e.audible>Now && e.source!=source &&
                   weight<e.noise*Min(1,(e.audible-Now)*rules.Dt))continue;
                e.heard=where;e.source=source;e.noise=weight;e.audible=Now+Ticks(source<0?2.36f:1.55f);
                e.reconsider=Now;
            }
        }
        public bool Sees(Enemy e,PlayerState p)
        {
            if(!p.connected || !p.Alive)return false;
            V from=e.p+V.Up*(e.Height*.77f);
            V to=Heart(p);
            V offset=to-from;
            float range=e.Boss?32:rules.test.enemySight[(int)e.breed];
            // Waking a closed box and tracking an opponent already in reach are different checks.
            if(e.breed==Breed.Clown && !e.Box && e.target==p.Id)
                range=Max(range,Field.reach[3]+rules.test.reachMargin);
            if(p.low>.8f && e.target!=p.Id)range*=.79f;
            if(offset.Sqr>range*range)return false;
            if(e.target!=p.Id && offset.Sqr>5.76f && V.Dot(offset.Flat.Unit,e.facing)<-.26f)return false;
            return map.Visible(from,to) || map.Visible(from,p.Eye(rules));
        }
        PlayerState Nearby(Enemy enemy,float distance,bool visible)
        {
            float score=distance*distance+.0001f;
            PlayerState picked=null;
            foreach(var p in Players)
            {
                if(!p.connected || !p.Alive)continue;
                float d=(p.p-enemy.p).Sqr;
                if(d>=score || (visible&&!Sees(enemy,p)))continue;
                if(enemy.breed==Breed.Mouse && p.Id==enemy.source && enemy.audible>Now)return p;
                if(enemy.breed==Breed.Clown && p.Id==enemy.target)return p;
                score=d;picked=p;
            }
            return picked;
        }

        void AimFor(Enemy e,PlayerState p,bool instant=false)
        {
            bool different=e.target!=p.Id;
            if(e.Box || e.mind==Mind.Patrol || e.mind==Mind.Search || e.mind==Mind.Check || e.mind==Mind.Listen)
            {
                if(e.Box)Cue("jester",e.p,p,e.id);
                else if(e.mind!=Mind.Check)Cue("notice",e.p,p,e.id,default,(int)e.breed);
                e.Start(Mind.Chase);
            }
            if(different)
            {
                e.routeTime=0;
                if(instant && e.mind==Mind.Prime)
                {
                    if(e.attack==3)e.special=Field.cooldowns[3];
                    else e.cooldown=Field.cooldowns[e.attack];
                    e.Start(Mind.Chase);
                }
            }
            e.target=p.Id;e.last=e.destination=p.p;e.checkedFor=0;
        }
        partial void TrackCarrier(PlayerState p)
        {
            foreach(var e in state.enemies)
            {
                if(!e.Alive || e.Boss || e.Dummy)continue;
                e.audible=0;e.source=0;
                AimFor(e,p,true);
            }
        }
        partial void Provoked(Enemy enemy,PlayerState source,double amount)
        {
            if(!Away || enemy.Dummy || enemy.Boss || enemy.hp<=0 || Hunted!=0 || !source.Alive)return;
            if(enemy.Box)
            {
                if(enemy.mind==Mind.Disguised)Wake(enemy,source);
                return;
            }
            if(enemy.breed==Breed.Drummer && enemy.target!=0)
            {
                var old=state.Player(enemy.target);
                if(old!=null && Sees(enemy,old) && V.Distance(enemy.p,old.p)<V.Distance(enemy.p,source.p))return;
            }
            AimFor(enemy,source);
        }
        void Wake(Enemy e,PlayerState p)
        {
            e.Start(Mind.Wake,Field.wakeDelay);e.target=p.Id;e.last=p.p;e.destination=p.p;
            Cue("windBox",e.p,p,e.id);
        }
        void Listen(Enemy e,V point)
        {
            if(e.mind!=Mind.Check)e.Start(Mind.Check);
            e.target=0;e.last=e.destination=point;
        }
        void Perceive(Enemy e)
        {
            e.reconsider=Now+Ticks(.088f)+e.id%5;
            if(Hunted!=0)
            {
                var owner=state.Player(Hunted);
                if(owner!=null && owner.Alive && owner.connected)AimFor(e,owner);
                else Listen(e,Raid.lastKnown);
                return;
            }
            if(e.mind==Mind.Disguised)
            {
                PlayerState moving=Nearby(e,Field.wakeDistance,false);
                if(moving!=null)Wake(e,moving);
                else if(Escape) { e.Start(Mind.Check);e.destination=Layout.Cabin;Cue("jester",e.p,null,e.id); }
                return;
            }
            if((e.breed==Breed.Mouse || e.noise>=999) && e.source<0 && e.audible>Now && !Escape)
            {
                Listen(e,e.heard);
                return;
            }
            var target=Nearby(e,Max(13,rules.test.enemySight[(int)e.breed])+2,true);
            if(Escape && (target==null || V.Planar(target.p,Layout.Cabin)>6.67f))
            {
                Listen(e,Layout.Cabin);
                return;
            }
            if(target!=null){AimFor(e,target);return;}
            if(e.audible>Now) {Listen(e,e.heard);return;}
            if(e.mind==Mind.Chase)Listen(e,e.last);
        }

        void Face(Enemy e,V direction,float speed=1)
        {
            if(direction.Flat.Sqr<.00015f)return;
            float yaw=e.facing.Heading;
            float degree=V.Wrap(direction.Heading-yaw);
            e.facing=V.Look(yaw+degree*Clamp01(speed));
        }
        static float Clamp01(float x)=>Math.Clamp(x,0,1);
        void PatrolPoint(Enemy e)
        {
            int room=Plan.Index(e.p);
            if(room<0)room=Plan.entrance;
            var cell=Plan.cells[room];
            int roll=Raid.dice.Roll(12);
            if(e.breed==Breed.Mouse && roll<8)
            {
                int side=Raid.dice.Roll(4);
                V attempt=cell.Rim(side,cell.Across(side)*Raid.dice.Range(-.77f,.77f),0,.87f);
                if(Routes.Project(attempt,3.54f,out var loc)){e.destination=loc;return;}
            }
            int next=room,fallback=room,count=0;
            foreach(var link in Plan.links)
            {
                if(link.blocked)continue;
                int other=link.Other(room);
                if(other<0)continue;
                if(other==e.previousCell){fallback=other;continue;}
                if(Raid.dice.Roll(++count)==0)next=other;
            }
            if(count==0)next=fallback;
            e.previousCell=room;
            e.destination=Plan.cells[next].p+new V(Raid.dice.Range(-1.78f,1.78f),0,Raid.dice.Range(-1.78f,1.78f));
        }

        bool Follow(Enemy e,float dt,float gap)
        {
            var to=e.destination;
            V delta=to-e.p;
            if(delta.Flat.Sqr<=gap*gap && Abs(delta.y)<.82f)return true;
            if(e.routeTime<=Now || e.pathRevision!=Plan.revision)
            {
                e.pathRevision=Plan.revision;
                e.routeTime=Now+Ticks(delta.Sqr<85?.245f:1.064f)+e.id%6;
                e.cursor=0;e.route.Clear();
                if(!Routes.Straight(e.p,to,e.Radius,e.Height))
                {
                    if(!Routes.Find(e.p,to,e.route))return false;
                    if(e.route.Count>1 && Routes.Straight(e.p,e.route[1],e.Radius,e.Height))e.cursor++;
                }
            }
            while(e.cursor<e.route.Count && V.Planar(e.route[e.cursor],e.p)<.116f)e.cursor++;
            var aim=e.cursor<e.route.Count?e.route[e.cursor]:to;
            var d=(aim-e.p).Flat;
            var dir=d.Unit;
            Face(e,dir,dt*13);
            float speed=Field.speeds[(int)e.breed];
            float advance=Min(d.Length,speed*dt);
            V old=e.p;
            e.p=map.Slide(e.p,dir*advance,e.Height,e.Radius);
            float done=V.Planar(old,e.p);
            if(done<advance*.24f || advance<.0001f)
            {
                e.jam+=dt;
                if(e.jam>.16f)e.routeTime=0;
                if(e.jam>.42f)
                {
                    // A small nudge back to the aisle clears a seam between two offset volumes.
                    if(Routes.Project(e.p,1.3f,out var place))
                        e.p=map.Slide(e.p,(place-e.p).Flat.Unit*advance,e.Height,e.Radius);
                    if(e.jam>1.82f && e.mind!=Mind.Chase){e.jam=0;return true;}
                }
            }
            else e.jam=0;
            e.pace=Min(1,e.pace+dt*6.8f);
            e.stride+=done;
            float interval=e.breed==Breed.Mouse?.311f:e.breed==Breed.Drummer?.783f:1.063f;
            if(e.stride-e.beat>=interval)
            {
                e.beat=e.stride;
                if(e.breed==Breed.Mouse && e.mind!=Mind.Chase)return false;
                Cue(e.breed==Breed.Mouse?"scurry":e.breed==Breed.Drummer?"march":"wheel",e.p,null,e.id);
            }
            return false;
        }
        void CheckArea(Enemy e,float dt)
        {
            switch(e.mind)
            {
                case Mind.Check:
                    if(!Follow(e,dt,.514f) || Escape)return;
                    e.Start(Mind.Search,rules.test.enemySearch[(int)e.breed]);
                    e.destination=e.p;e.checkedFor=0;
                    break;
                case Mind.Search:
                    if(e.age>=e.duration)
                    {
                        e.Start(e.breed==Breed.Clown?Mind.Disguised:Mind.Patrol);
                        e.destination=e.p;e.routeTime=0;e.checkedFor=0;
                        if(e.Box)Cue("hide",e.p,null,e.id);return;
                    }
                    if(e.checkedFor<=e.age)
                    {
                        V test=e.last+V.Look(Raid.dice.Roll(360))*Raid.dice.Range(1.3f,3.23f);
                        if(Routes.Project(test,2.1f,out var search))e.destination=search;
                        e.checkedFor=e.age+Raid.dice.Range(1.114f,1.754f);
                    }
                    if(Follow(e,dt,.29f))e.facing=e.facing.Turn(dt*86);
                    break;
                case Mind.Listen:
                    if(e.age>=e.duration)
                    {
                        e.Start(Mind.Patrol);PatrolPoint(e);e.routeTime=0;
                    }
                    else e.facing=e.facing.Turn(dt*43);
                    break;
                case Mind.Patrol:
                    if(Follow(e,dt,.43f))
                    {
                        e.Start(Mind.Listen,Raid.dice.Range(.77f,2.31f));
                        if(e.breed==Breed.Drummer)Cue("roll",e.p,null,e.id);
                    }
                    break;
            }
        }
    }
}
