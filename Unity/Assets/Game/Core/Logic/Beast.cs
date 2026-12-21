using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public Enemy Beast=>!Away || Raid.boss==0?null:FindEnemy(Raid.boss);
        public double BeastHealth(int level,int group) => Field.bossBase+
            (Math.Clamp(group,1,10)-1)*Field.bossPlayer+(Math.Clamp(level,1,Field.maxLevelScale)-1)*Field.bossLevel;
        public double BeastDamage(int level,int attack) => Field.damage[4+Math.Clamp(attack,0,2)]*
            (1d+Math.Round(Field.damageGrowth,5)*(Math.Clamp(level,1,Field.maxLevelScale)-1));
        void FadeOrdinary(Enemy e)
        {
            ReleaseVictim(e);
            e.ailments.Clear();e.hp=0;
            e.Start(Mind.Dying,1.04f);
            Slain(e,null);
            Cue("slain",e.Center,null,e.id,default,(int)e.breed);
        }
        void Retreat()
        {
            foreach(var e in state.enemies)
            {
                if(e.Boss || !e.Alive || e.Dummy)continue;
                e.audible=0;e.routeTime=e.reconsider=0;
                ReleaseVictim(e);
                if(e.Box)Cue("jester",e.p,null,e.id);
                Listen(e,Layout.Cabin);
            }
        }
        void PurgeCabin()
        {
            state.disintegrated=0;
            foreach(var e in state.enemies)if(e.Alive && !e.Boss && !e.Dummy && Layout.InCabin(e.p))
            {
                FadeOrdinary(e);state.disintegrated++;
            }
            if(state.disintegrated>0)Cue("ash",Layout.Cabin,null,state.disintegrated);
        }

        partial void SummonBoss(PlayerState p)
        {
            if(Raid.boss!=0)return;
            V forward=-V.Look(Plan.frame*90);
            var boss=new Enemy(Raid.nextEnemy++,Breed.Beast,Plan.pedestal+forward*rules.test.landingOffset,
                BeastHealth(Raid.level,Raid.participants)){
                variant=Plan.beast,facing=forward,target=p.Id,initial=true,attack=4};
            Raid.boss=boss.id;
            Raid.blast=Now;
            Order(boss,Mind.Born,rules.test.bossChangeSeconds);
            foreach(var e in state.enemies)
            {
                if(e.Boss || !e.Alive || e.Dummy)continue;
                if(V.Distance(Plan.pedestal,e.p)<=Field.waveRadius+.0001f)FadeOrdinary(e);
                else
                {
                    ReleaseVictim(e);
                    e.audible=e.reconsider=e.routeTime=0;
                    e.target=e.source=0;e.tracking=0;
                    e.destination=e.p;
                    e.Start(e.breed==Breed.Clown?Mind.Disguised:Mind.Patrol);
                }
            }
            state.enemies.Add(boss);
            Cue("wakeBeast",Plan.pedestal,p,boss.variant);
        }

        void Order(Enemy e,Mind action,float seconds=0)
        {
            e.Start(action,seconds);
            e.since=Now;e.due=seconds>0?Now+Ticks(seconds):0;
        }
        void ExpireBeast()
        {
            if(!Away || Raid.boss==0)return;
            var e=Beast;
            if(e==null || e.mind!=Mind.Dizzy || e.due>Now)return;
            // Exposure ends before resolving hits from the first tick of recovery.
            Order(e,Mind.Chase);
            e.reconsider=0;
            Cue("sew",e.Chest,null,e.id);
        }
        bool Fighter(PlayerState p)=>p!=null && p.Alive && p.connected && InArena(p.p);
        PlayerState ChooseTarget(Enemy e)
        {
            var current=state.Player(e.target);
            if(Fighter(current) && (e.initial || e.reconsider>Now))return current;
            e.reconsider=Now+Ticks(.31f);
            e.initial=false;
            PlayerState picked=null;
            double best=double.MinValue;
            foreach(var p in Players)
            {
                if(!Fighter(p))continue;
                float distance=V.Planar(p.p,e.p);
                double threat=17d*p.dealt*Raid.participants/e.maximum;
                double score=threat-distance+(p==current?1.27:0)+(map.Visible(e.Head,Heart(p))?4:0);
                if(score<=best)continue;
                best=score;picked=p;
            }
            if(picked!=current && picked!=null)Cue("challenge",e.Head,picked,e.id);
            e.target=picked?.Id??0;
            return picked;
        }

        partial void UpdateBeast(Enemy e,float dt)
        {
            if(e.mind==Mind.Waiting)return;
            e.age=Max(0,(Now-e.since)*rules.Dt);
            e.cooldown=Max(0,(e.regularDue-Now)*rules.Dt);
            e.special=Max(0,(e.chargeDue-Now)*rules.Dt);
            e.pace=Dec(e.pace,dt*3);
            float speed=e.Tempo(Now,rules.staff.schools.frost);
            e.actionRate=speed;
            if(e.mind==Mind.Dying){DeathPlay(e);return;}
            if(e.mind==Mind.Born)
            {
                if(Now<e.due)return;
                Order(e,Mind.Chase);
                Cue("heavy",e.p,null,0,default,2);
            }
            if(e.mind==Mind.Prime)
            {
                if(Now>=e.due)
                {
                    if(e.attack==6)
                    {
                        Order(e,Mind.Charge);
                        e.begin=e.p;
                        Cue("rushStart",e.p,null,e.id,e.aim);
                    }
                    else if(e.attack==4)Sweep(e);
                    else Stab(e);
                }
                return;
            }
            if(e.mind==Mind.Charge){Rush(e,dt*speed);return;}
            if(e.mind==Mind.Dizzy)
            {
                if(Now>=e.nextRumble)
                {
                    e.nextRumble=Now+Ticks(.5625f);
                    Cue("heart",e.Chest,null,e.id);
                }
                return;
            }
            if(e.mind==Mind.Recover)
            {
                if(Now<e.due)return;
                Order(e,Mind.Chase);e.reconsider=0;
            }
            var p=ChooseTarget(e);
            if(p==null)
            {
                if(V.Planar(e.p,Plan.Arena.p)>2.6f)
                    StepBeast(e,Plan.Arena.p,dt*speed*.64f);
                else e.facing=e.facing.Turn(dt*15);
                return;
            }
            V dir=p.p-e.p;
            float d=dir.Flat.Length;
            bool line=map.Visible(e.Center,Heart(p));
            if(d+.0001f>=Field.chargeThreshold && e.special<=0 && line)
            {
                e.initial=false;e.connectedHit=false;
                e.attack=6;e.aim=p.p;
                Face(e,dir);
                e.chargeDir=e.facing;
                Order(e,Mind.Prime,Field.attacks[6]);
                Cue("bellow",e.Head,p,e.id,e.aim);return;
            }
            if(d<=rules.test.swingRange && e.cooldown<=0 && line)
            {
                e.initial=false;e.attack=4;e.aim=p.p;e.connectedHit=false;
                Face(e,dir);Order(e,Mind.Prime,rules.test.swingPrepare);
                Cue("sweep",e.Head,p,e.id,e.aim);return;
            }
            if(d>2.229f || !line)StepBeast(e,p.p,dt*speed);
            else Face(e,dir,dt*12);
        }

        V Confine(Enemy e,V point)
        {
            var c=Plan.Arena;
            var d=point-c.p;
            return c.p+new V(Math.Clamp(d.x,-c.w+e.Radius,c.w-e.Radius),0,
                Math.Clamp(d.z,-c.d+e.Radius,c.d-e.Radius));
        }
        void StepBeast(Enemy e,V to,float dt)
        {
            V next=Confine(e,to);
            var pillar=new Solid("Pedestal",Plan.pedestal+V.Up*.61f,new V(1.71f,1.22f,1.71f));
            var delta=(next-e.p).Flat;
            bool bypass=pillar.Ray(e.p+V.Up*.8f,delta.Unit,delta.Length,e.Radius-.02f)<delta.Length;
            if(bypass)
            {
                // Pick the shortest reachable tangent around the only obstacle in the main hall.
                float cost=float.PositiveInfinity;
                for(int j=0;j<4;j++)
                {
                    V corner=Plan.pedestal+V.Look(j*90+45)*3.103f;
                    V aim=corner-e.p;
                    if(!Plan.Arena.Contains(corner,e.Radius) || aim.Sqr<.051f)continue;
                    if(pillar.Ray(e.p+V.Up*.8f,aim.Unit,aim.Length,e.Radius-.064f)<aim.Length)continue;
                    float score=aim.Length+V.Planar(corner,to);
                    if(score>=cost)continue;
                    cost=score;delta=aim;
                }
            }
            Face(e,delta,dt*8);
            V step=delta.Flat.Unit*(dt*rules.test.bossWalk);
            var moved=Confine(e,map.Slide(e.p,step,e.Height,e.Radius));
            StampFoot(e,moved,dt);
        }
        void StampFoot(Enemy e,V next,float dt)
        {
            float dist=V.Planar(next,e.p);
            e.stride+=dist;e.p=next;
            if(dist>.0001f)e.pace=Min(1,e.pace+dt*9.2f);
            int steps=(int)Floor(e.stride/rules.test.stepMeters);
            if(steps<=e.stepCount)return;
            e.stepCount=steps;
            Cue("heavy",e.p+e.facing.Turn(90)*((steps%2==0?1:-1)*.774f)+e.facing*.289f,null,steps&1);
        }
        void Fall(PlayerState p,V dir,float duration)
        {
            if(!p.Alive)return;
            p.toppled=Now;p.prone=duration;p.thrown=dir;p.stun=duration;
            p.Begin(Pose.Idle,0);
            Cue("knockdown",p.p,p,0,dir,duration);
        }
        void Sweep(Enemy e)
        {
            var p=state.Player(e.target);
            bool strike=Fighter(p) && InFront(e,p,rules.test.swingRange,Cos(rules.test.swingHalfDegrees*V.Rad));
            e.connectedHit=strike;
            Cue("backhand",e.p+e.facing*2,p,e.id,strike?p.p:e.aim,strike?1:.4f);
            if(strike)
            {
                bool drop=Raid.dice.Unit()<rules.test.knockdownChance;
                Hurt(p,BeastDamage(Raid.level,0),drop?rules.test.fallSeconds:0);
                if(p.Alive && drop)
                {
                    Fall(p,e.facing,rules.test.fallSeconds);
                    e.attack=5;e.aim=p.p;
                    Order(e,Mind.Prime,Field.pierceDelay);
                    Cue("pierceThreat",e.p,p,e.id,e.aim);return;
                }
            }
            EndSeries(e);
        }
        void Stab(Enemy e)
        {
            var p=state.Player(e.target);
            e.connectedHit=Fighter(p) && V.Planar(p.p,e.aim)<=rules.test.pierceRadius &&
                Abs(p.p.y-e.aim.y)<.77f && map.Visible(e.Center,Heart(p));
            if(e.connectedHit)Hurt(p,BeastDamage(Raid.level,1));
            Cue("spike",e.aim,p,e.id,default,e.connectedHit?1:.51f);
            EndSeries(e);
        }
        void EndSeries(Enemy e)
        {
            e.cooldown=Field.cooldowns[e.attack];
            e.regularDue=Now+Ticks(e.cooldown);
            Order(e,Mind.Recover,e.attack==5?.61f:.44f);
        }
        void Rush(Enemy e,float dt)
        {
            V goal=e.p+e.chargeDir*rules.test.chargeSpeed*dt;
            V actual=Confine(e,map.Slide(e.p,goal-e.p,e.Height,e.Radius));
            bool blocked=V.Planar(goal,actual)>.00011f;
            StampFoot(e,actual,dt);
            foreach(var p in Players)
            {
                if(!Fighter(p) || V.Planar(e.p,p.p)>rules.test.rushContact ||
                   !map.Visible(e.Center,Heart(p)))continue;
                e.connectedHit=true;
                Hurt(p,BeastDamage(Raid.level,2),Field.playerStun,e.chargeDir*Field.push);
                Fall(p,e.chargeDir,Field.playerStun);
                Cue("rushHit",p.p,p,e.id);
                FinishRush(e,false);return;
            }
            if(!blocked && e.age<6)return;
            bool struckWall=!Plan.Arena.Contains(goal,e.Radius+.027f);
            if(struckWall)
            {
                // Recoil turns the chest towards the arena. The wall cannot hide it for the exposure window.
                Face(e,Plan.Arena.p-e.p);
                Cue("crash",e.p,null,e.id);
            }
            else Cue("thump",e.p,null,e.id);
            FinishRush(e,struckWall);
        }
        void FinishRush(Enemy e,bool dizzy)
        {
            e.special=Field.cooldowns[6];
            e.chargeDue=Now+Ticks(e.special);
            e.nextRumble=Now;
            Order(e,dizzy?Mind.Dizzy:Mind.Recover,dizzy?Field.chargeStun:Field.chargeRecovery);
        }
    }
}
