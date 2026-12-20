using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        void Think(Enemy e,float dt)
        {
            float was=e.age;
            e.age+=dt;
            e.pace=Dec(e.pace,dt*4);
            e.cooldown=Dec(e.cooldown,dt);
            int kind=(int)e.breed;
            if(kind!=1)e.special=Dec(e.special,dt);
            if(!e.Committed && e.reconsider<=Now)Perceive(e);
            if(e.target!=0 && e.mind!=Mind.Alarm && e.mind!=Mind.WindKey && !e.Box)
            {
                e.tracking+=dt;
                if(kind==1)e.special=Dec(e.special,dt);
            }
            else if(e.target==0 && kind==0)e.tracking=0;
            switch(e.mind)
            {
                case Mind.Disguised: break;
                case Mind.Wake:
                    if(e.age+.00001f>=e.duration)
                    {
                        Cue("jester",e.p,null,e.id);
                        e.Start(Mind.Chase);
                        e.reconsider=0;
                    }
                    break;
                case Mind.Chase:
                    Pursue(e,dt,kind);
                    break;
                case Mind.Prime:
                    if(kind==0 && was<e.duration*.52f && e.age>=e.duration*.52f)
                        Cue("clickKey",e.p,null,e.id);
                    if(e.age+.00001f>=e.duration)Strike(e);
                    break;
                case Mind.Strike: Leap(e,was);break;
                case Mind.Alarm:
                    if(e.age+.00001f>=e.duration)Resume(e);
                    else if(e.checkedFor<=e.age)BeatAlarm(e);
                    break;
                case Mind.WindKey: case Mind.Recover:
                    if(e.age+.00001f>=e.duration)Resume(e);
                    break;
                case Mind.Extend: ReachFor(e);break;
                case Mind.Drag: Haul(e);break;
                default: CheckArea(e,dt);break;
            }
        }

        static void Resume(Enemy e)
        {
            e.Start(Mind.Chase);
            e.checkedFor=0;e.reconsider=e.routeTime=0;
        }
        void BeatAlarm(Enemy caller)
        {
            caller.checkedFor=caller.age+.254f;
            if(Hunted!=0 || Escape)return;
            foreach(var e in state.enemies)
            {
                if(e==caller || !e.Alive || e.Boss || e.Dummy || V.Distance(caller.p,e.p)>Field.alarmRadius)continue;
                if(e.Box)Cue("jester",e.p,null,e.id);
                e.heard=caller.p;e.source=-caller.id;e.audible=Now+Ticks(1.47f);
                e.noise=999;
                if(!e.Committed || e.Box)Listen(e,caller.p);
            }
        }
        void Pursue(Enemy e,float dt,int kind)
        {
            var p=state.Player(e.target);
            if(p==null || !p.connected || !p.Alive){e.reconsider=0;Listen(e,e.last);return;}
            if(kind==0 && e.tracking+.00015f>=Field.ratRun)
            {
                e.Start(Mind.WindKey,Field.ratRest);e.tracking=0;
                Cue("ratKey",e.p,null,e.id);
                return;
            }
            if(kind==1 && e.tracking+.00015f>=Field.alarmDelay)
            {
                e.Start(Mind.Alarm,Field.alarmDuration);e.special=Field.alarmDelay;e.tracking=0;
                Cue("alarm",e.p,null,e.id);BeatAlarm(e);
                return;
            }
            V dir=p.p-e.p;
            float distance=dir.Flat.Length;
            bool vertical=Abs(dir.y)<1.17f;
            bool close=distance<=Field.reach[kind]+.0001f;
            bool cast=kind==2 && !close && distance<=Field.reach[3]+.0001f && p.grabbedBy<0;
            if((close && vertical && e.cooldown<=0 || cast && e.special<=0) && map.Visible(cast?e.Shoulder:e.Center,Heart(p)))
            {
                Face(e,dir);
                int attack=cast?3:kind;
                e.attack=attack;e.connectedHit=false;
                e.Start(Mind.Prime,Field.attacks[attack]);
                e.aim=cast?Heart(p):e.p+e.facing*Field.reach[attack];
                Cue(attack switch {0=>"clickKey",1=>"sticks",2=>"raise",_=>"laugh"},e.p,p,e.id,e.aim);
                return;
            }
            if(Follow(e,dt,kind==0?.97f:kind==1?1.39f:1.55f))Face(e,dir,dt*14);
        }
        bool InFront(Enemy e,PlayerState p,float range,float minimumDot)
        {
            if(!p.connected || !p.Alive)return false;
            V d=p.p-e.p;
            if(d.Flat.Sqr>range*range+.0001f || Abs(d.y)>1.21f)return false;
            if(d.Flat.Sqr>.006f && V.Dot(d.Flat.Unit,e.facing)+.0001f<minimumDot)return false;
            return map.Visible(e.Center,Heart(p));
        }
        void Strike(Enemy e)
        {
            int i=e.attack;
            if(i==3)
            {
                e.special=Field.cooldowns[3];
                e.Start(Mind.Extend,rules.test.clawSeconds);
                e.begin=e.hand=e.Shoulder;
                V direction=(e.aim-e.begin).Unit;
                float distance=Min(Field.reach[3]/Max(.12f,direction.Flat.Length),Field.reach[3]+.34f);
                float clear=map.Ray(e.begin,direction,distance,radius:.119f);
                e.lunge=direction*Max(0,clear-.003f);
                Cue("stretch",e.p,null,e.id,e.begin+e.lunge);
                return;
            }
            e.cooldown=Field.cooldowns[i];
            if(i==0)
            {
                e.begin=e.p;
                e.lunge=e.facing*Field.reach[0];
                e.Start(Mind.Strike,rules.test.leapSeconds);
                Cue("pounce",e.p,null,e.id,e.p+e.lunge);
                return;
            }
            foreach(var p in Players)
            {
                if(!InFront(e,p,Field.reach[i],i==1?.70710678f:.673f))continue;
                e.connectedHit=true;
                Hurt(p,Field.damage[i]);
            }
            Cue(i==1?"drumHit":"clap",e.p+e.facing*1.35f,null,e.id,default,e.connectedHit?1:.52f);
            e.Start(Mind.Recover,e.connectedHit?.32f:.64f);
        }
        void Leap(Enemy e,float was)
        {
            float reach=(e.Phase-Min(1,was/e.duration));
            V aim=e.p+e.lunge*reach;
            e.p=map.Slide(e.p,aim-e.p,e.Height,e.Radius);
            if(!e.connectedHit)
            {
                foreach(var p in Players)
                {
                    if(!p.Alive || !p.connected || V.Planar(p.p,e.p)>.532f ||
                       p.p.y>e.p.y+e.Hop+.34f || p.p.y+Height(p)<e.p.y+e.Hop ||
                       !map.Visible(e.Center+e.Hop*V.Up,Heart(p)))continue;
                    e.connectedHit=true;Hurt(p,Field.damage[0]);Cue("gnaw",e.p,p,e.id);
                    break;
                }
            }
            if(e.Phase<1 && V.Planar(aim,e.p)<.025f)return;
            if(!e.connectedHit)Cue("skid",e.p,null,e.id);
            e.Start(Mind.Recover,e.connectedHit?.174f:rules.test.missSeconds);
        }
        void ReachFor(Enemy e)
        {
            V next=e.begin+e.lunge*e.Phase;
            V step=next-e.hand;
            PlayerState victim=null;
            float best=2;
            foreach(var p in Players)
            {
                if(!p.connected || !p.Alive || p.grabbedBy>=0)continue;
                V target=Heart(p);
                float t=Clamp01(V.Dot(target-e.hand,step)/Max(.0000001f,step.Sqr));
                V nearest=e.hand+t*step;
                V delta=target-nearest;
                if(delta.Flat.Sqr>.53f*.53f || Abs(delta.y)>.772f || t>=best || !map.Visible(nearest,target))continue;
                victim=p;best=t;
            }
            e.hand=next;
            if(victim!=null)
            {
                ReleaseLock(victim);victim.liftHold=0;victim.holdTicks=0;
                victim.grabbedBy=e.id;e.captive=victim.Id;e.heldFrom=victim.p;
                e.hand=Grip(e,victim);e.arm=0;e.connectedHit=true;
                Cue("grab",e.hand,victim,e.id);
                e.Start(Mind.Drag,rules.test.clownPullSeconds);
            }
            else if(e.Phase>=1)e.Start(Mind.Recover,.53f);
        }
        // The hand wraps around the ribs. Leave the right arm and the eye line free.
        V Grip(Enemy e,PlayerState victim)=>Heart(victim)+e.facing.Turn(90)*.166f-V.Up*.067f;
        void Haul(Enemy e)
        {
            var p=state.Player(e.captive);
            if(p==null || !p.Alive || !p.connected || p.grabbedBy!=e.id)
            {
                ReleaseVictim(e);e.Start(Mind.Recover,.42f);return;
            }
            V target=V.Lerp(e.heldFrom,e.p+e.facing*.868f,V.Smooth(e.Phase));
            V step=(target-p.p).Flat;
            p.p=map.Slide(p.p,step.Unit*Min(.11f,step.Length),Height(p),rules.player.body_m[2]);
            e.hand=Grip(e,p);
            if(e.Phase<1)return;
            ReleaseVictim(e);
            if(V.Distance(p.p,e.p)<=rules.test.snapDistance && map.Visible(e.Center,Heart(p)))
            {
                Hurt(p,Field.damage[3]);Cue("bite",e.p,p,e.id);
            }
            e.Start(Mind.Recover,.54f);
        }
    }
}
