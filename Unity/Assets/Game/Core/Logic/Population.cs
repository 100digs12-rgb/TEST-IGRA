using System;
using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public Walkways Routes {get; private set;}
        int navigationRevision;
        ExpeditionRules Field => rules.factory;
        public int Quantity(int level,int players,Breed kind)
        {
            int k=(int)kind;
            if(k<0 || k>2)return 0;
            int group=Math.Clamp(level,1,Field.maxLevelScale)-1;
            return Field.counts[3*group+k]+(Math.Clamp(players,1,10)-1)*Field.pair[(group/5)*3+k];
        }
        public double SpawnAfter(int level) => Math.Max(Field.minimumRespawn,Field.respawn*Math.Pow(Math.Round(Field.respawnFactor,5),Math.Clamp(level,1,50)-1));
        public Enemy FindEnemy(int id)
        {
            foreach(var e in state.enemies)if(e.id==id)return e;
            return null;
        }
        partial void MakeEnemies()
        {
            navigationRevision=Plan.revision;
            for(int i=0;i<3;i++)
            {
                var kind=(Breed)i;
                int n=Quantity(Raid.level,Raid.participants,kind);
                for(int j=0;j<n;j++)
                {
                    var e=new Enemy(Raid.nextEnemy++,kind,default,Field.monsterHealth[i]);
                    if(!Replace(e,false))
                        throw new InvalidOperationException("Недостаточно места в цехах для патруля");
                    state.enemies.Add(e);
                }
            }
        }
        public void BakeRoutes()
        {
            Routes=new Walkways(map,Plan,Layout);navigationRevision=Plan.revision;
            if(!Routes.Covers(Plan))throw new InvalidOperationException("Сбой проверки путей патруля, карта "+Plan.seed);
        }
        public bool SeenByTeam(V point)
        {
            foreach(var p in Players)
            {
                if(!p.connected || !p.Alive)continue;
                V from=p.Eye(rules),toward=point-from;
                // Include peripheral and third person views. The host can conservatively wait another five seconds.
                if(!p.front && V.Dot(p.Look,toward.Unit)<-.32f && toward.Sqr>16)continue;
                if(map.Visible(from,point))return true;
            }
            return false;
        }
        public bool SpawnAllowed(V point,bool again,int except=0)
        {
            int i=Plan.Room(point);
            if(Plan.Excluded(i) || again && !Plan.cells[i].dark || map.Blocked(point,2.6f,.63f))return false;
            if(Abs(map.Terrain(point)-point.y)>.07f)return false;
            foreach(var e in state.enemies)
                if(e.id!=except && e.Alive && (point-e.p).Sqr<3.36f)return false;
            if(!again)return true;
            foreach(var p in Players)
                if(p.connected && (Plan.cells[i].Contains(p.p) || V.Distance(p.p,point)<Field.respawnRadius))return false;
            return !SeenByTeam(point+V.Up*.66f);
        }
        bool Replace(Enemy e,bool again)
        {
            int n=Plan.cells.Length,index=Raid.dice.Roll(n);
            for(int q=0;q<n;q++)
            {
                int i=(index+q)%n;
                var c=Plan.cells[i];
                if(Plan.Excluded(i) || again && !c.dark)continue;
                int offset=Raid.dice.Roll(49);
                for(int j=0;j<49;j++)
                {
                    int k=(j*19+offset)%49;
                    V test=c.p+new V((k%7-3)*1.48f,0,(k/7-3)*1.48f);
                    if(!Routes.Project(test,.65f,out var loc) || !SpawnAllowed(loc,again,e.id))continue;
                    e.p=loc;e.facing=V.Look(Raid.dice.Roll(360));e.target=e.source=e.captive=0;
                    e.destination=e.last=e.heard=loc;e.connectedHit=false;
                    e.hp=e.maximum;e.arm=0;e.serial++;
                    e.stride=e.tracking=e.cooldown=e.pace=e.beat=e.jam=e.noise=e.special=e.checkedFor=0;
                    e.immune=e.slowed=e.frozen=e.wounded=e.nextLife=e.audible=e.reconsider=e.routeTime=0;
                    e.cold=0;e.shove=default;e.ailments.Clear();e.contacts.Clear();e.route.Clear();
                    e.Start(e.breed==Breed.Clown?Mind.Disguised:Mind.Patrol);
                    if(again)Cue("rewind",loc,null,e.id);
                    return true;
                }
            }
            return false;
        }

        partial void Slain(Enemy enemy,PlayerState source)
        {
            if(enemy.Boss){Felled(enemy,source);return;}
            if(!Away)return;
            enemy.nextLife=Now+(long)Math.Ceiling(SpawnAfter(Raid.level)*rules.player.step_hz-1e-8);
            enemy.frozen=enemy.slowed=0;
            enemy.pace=0;enemy.shove=default;
        }
        partial void Felled(Enemy enemy,PlayerState source);

        void RestoreEnemy(Enemy e,float dt)
        {
            if(e.mind==Mind.Dying)
            {
                e.age+=dt;
                if(e.age>=e.duration)e.Start(Mind.Waiting);
            }
            if(Raid.NoRebirth || e.mind!=Mind.Waiting || Now<e.nextLife)return;
            if(!Replace(e,true))e.nextLife=Now+Ticks(Field.retry);
        }
        partial void Expedition(float dt)
        {
            if(!Away || Lift.Locked)return;
            UpdateTreasure(dt);
            if(navigationRevision!=Plan.revision)BakeRoutes();
            for(int i=0;i<state.enemies.Count;i++)
            {
                var enemy=state.enemies[i];
                if(FrozenAI && enemy.hp>0)
                {
                    if(enemy.Boss){enemy.since++;if(enemy.due>0)enemy.due++;}
                    enemy.actionRate=0;
                    continue;
                }
                if(enemy.Boss){UpdateBeast(enemy,dt);continue;}
                if(enemy.Dummy)continue;
                if(enemy.hp<=0){RestoreEnemy(enemy,dt);continue;}
                float tempo=enemy.Tempo(Now,rules.staff.schools.frost);
                enemy.actionRate=tempo;
                if(tempo>0)Think(enemy,dt*tempo);
            }
            if(!FrozenAI && Now%5==0)KeepApart();
            Discover();
        }
        partial void UpdateTreasure(float dt);
        partial void UpdateBeast(Enemy e,float dt);
        partial void Discover();
        void KeepApart()
        {
            var a=state.enemies;
            for(int i=0;i<a.Count;i++)
            {
                var p=a[i];
                if(!p.Alive || p.Dummy || p.Boss)continue;
                bool grounded=!p.Committed && !p.Frozen(Now) && !p.Box;
                for(int j=i+1;j<a.Count;j++)
                {
                    var q=a[j];
                    if(!q.Alive || q.Dummy || Abs(p.p.y-q.p.y)>.61f)continue;
                    V d=p.p-q.p;
                    float desired=p.Radius+q.Radius+.063f;
                    if(d.Sqr>=desired*desired)continue;
                    var u=d.Flat.Sqr<.000001f?V.Right:d.Flat.Unit;
                    var push=u*Min(.087f,(desired-d.Flat.Length)*.5f);
                    if(grounded)p.p=map.Slide(p.p,push,p.Height,p.Radius);
                    if(!q.Boss && !q.Committed && !q.Box && !q.Frozen(Now))q.p=map.Slide(q.p,-push,q.Height,q.Radius);
                }
            }
        }
    }
}
