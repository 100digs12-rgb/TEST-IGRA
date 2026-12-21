using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public long Now => state.tick;
        public int Ticks(float seconds) => (int)Round(seconds*rules.player.step_hz);
        public int PartySize
        {
            get
            {
                int n=state.Online();
                FixedParty(ref n);
                return n;
            }
        }
        partial void FixedParty(ref int count);
        partial void Arena(V point,ref bool inside);
        partial void Slain(Enemy enemy,PlayerState source);
        partial void Provoked(Enemy enemy,PlayerState source,double amount);
        public bool InArena(V location)
        {
            bool yes=false;
            Arena(location,ref yes);
            return yes;
        }
        void Training()
        {
            state.enemies.Clear();state.spirits.Clear();
            for(int i=0;i<2;i++)state.enemies.Add(new Enemy(-1-i,Breed.Target,Layout.At("Target"+i),1));
        }
        partial void TrySpell(PlayerState p,bool ultimate)
        {
            if(p.attackCooldown>0 || p.Held?.Staff!=true)return;
            var w=p.Held.weapon;
            var spell=new Shot(rules,w);
            if(w.FireStaff && !ultimate)
            {
                if(p.releaseFire || p.mana<=0)
                {
                    if(p.input.Press(Buttons.Fire))p.Tell("Не хватает маны",.9f);
                    p.releaseFire=true;
                    return;
                }
                p.Begin(Pose.Shoot,spell.Prepare,0,p.Held);
                Cue("flameRaise",p.Eye(rules),p,w.rarity);
                return;
            }
            if(ultimate)
            {
                if(!spell.Unlocked){p.Tell(w.Cursed?"У проклятого посоха нет ультимейта":"Ультимейт откроется на уровне "+rules.staff.levels[2]);return;}
                if(p.record.charge<1){p.Tell("Ультимейт ещё заряжается",1.3f);return;}
                p.record.charge=0;
                Mark();
                if(w.school==School.Heal)
                {
                    HealingSchool h=rules.staff.schools.heal;
                    p.Begin(Pose.Summon,h.channel_s,PartySize+h.extra[w.rarity],p.Held);
                    p.spiritTargets=new System.Collections.Generic.List<int>();
                    p.spiritIndex=0;
                    p.poseTime=-rules.Dt;
                    Cue("summon",p.p,p,w.rarity);
                    Noise(p.p,rules.test.hearing[5],p.Id);
                    return;
                }
            }
            float delay=ultimate?rules.staff.ultimate_s:spell.Prepare;
            p.Begin(ultimate?Pose.Ultimate:Pose.Shoot,delay,0,p.Held);
            p.attackCooldown=ultimate?delay:spell.Interval;
            if(w.FireStaff)Cue("fireCharge",p.Eye(rules),p,w.rarity,default,delay);
            else Cue(ultimate?"charge":"windup",p.Eye(rules),p,(int)w.school,default,delay);
        }
        partial void SpellFrame(PlayerState p,float before,float dt)
        {
            if(p.pose==Pose.Summon)
            {
                int elapsed=Ticks(p.poseTime);
                if(p.spiritIndex<p.poseArg && elapsed*(p.poseArg-1)>=Ticks(p.duration)*p.spiritIndex)ReleaseSpirit(p);
                return;
            }
            if(p.poseTime+.00002f<p.duration)return;
            var spell=new Shot(rules,p.visual.weapon);
            bool ultimate=p.pose==Pose.Ultimate;
            var w=spell.staff;
            Sight shot=Trace(p,spell.reach,ultimate);
            Noise(p.p,rules.test.hearing[ultimate?5:2],p.Id);
            if(ultimate && w.FireStaff)
            {
                LaunchFire(p,spell,shot);
                return;
            }
            Cue(ultimate?"burst":"spell",shot.from,p,(int)w.school,shot.End,w.rarity);
            ImpactSpell(p,spell,shot,ultimate);
        }
        void ImpactSpell(PlayerState p,Shot spell,Sight shot,bool ultimate)
        {
            var w=spell.staff;
            if(shot.player!=null)
            {
                if(w.school==School.Heal)
                {
                    HealingSchool heal=rules.staff.schools.heal;
                    Heal(shot.player,heal.flat[w.rarity]+shot.player.MaxHP(rules)*heal.percent[w.rarity],p);
                }
                return;
            }
            bool hit=false;
            var attack=ultimate ? rules.staff.schools.Get(w.school):null;
            bool area=ultimate && attack.radius_m>0;
            V point=shot.End;
            foreach(var e in state.enemies)
            {
                if(!e.Alive || !area && e!=shot.enemy)continue;
                double amount=ultimate?spell.Power*attack.burst:w.FireStaff?spell.PulseDamage:spell.Direct;
                bool outer=false;
                if(area && e!=shot.enemy)
                {
                    float d=V.Distance(e.Center,point);
                    if(d>attack.radius_m+.0001f)
                    {
                        if(d>attack.wave_m+.0001f)continue;
                        outer=true;
                        amount*=attack.wave;
                    }
                    if(!map.Visible(point-shot.dir*.015f,e.Center,"Target0","Target1"))continue;
                }
                Zone zone=e==shot.enemy?shot.zone:Zone.Body;
                amount*=Multiplier(e,zone);
                double dealt=Deal(e,p,amount,w.school,zone);
                if(dealt<=0)continue;
                hit=true;
                if(w.school==School.Heal && !e.Dummy)
                    Heal(p,dealt*rules.staff.schools.heal.drain[w.rarity],p);
                if(!e.Alive)continue;
                if(!outer)Afflict(e,p,spell,ultimate);
                if(ultimate && w.school==School.Fire && !e.Dummy && !e.Boss)
                    Blast(e,p,point,attack.push_m);
            }
            if(hit)
            {
                if(w.FireStaff && !ultimate)
                {
                    if(Now<p.nextCombo)return;
                    p.nextCombo=Now+Ticks(spell.Interval);
                }
                p.combo++;
                p.comboTime=rules.player.combo_s;
                Cue("confirm",shot.End,p,shot.enemy!=null && shot.zone!=Zone.Body?1:0);
            }
        }

        public float Multiplier(Enemy e,Zone z) => z switch {
            Zone.Heart when e.Exposed=>rules.factory.heartMultiplier,
            Zone.Head when e.Boss=>rules.factory.headMultiplier,
            Zone.Coil when e.breed==Breed.Drummer=>2f,
            Zone.Coil when e.breed==Breed.Clown && !e.Box=>1.5f,_=>1f
        };
        double Deal(Enemy e,PlayerState p,double amount,School school,Zone zone=Zone.Body,bool tick=false)
        {
            if(!e.Alive || p==null || e.Boss && !(InArena(p.p) && InArena(e.p)))return 0;
            if(e.Dummy)
            {
                e.series=(Now>=e.faded?0:e.series)+amount;
                e.faded=Now+Ticks(rules.player.damage_s);
            }
            else
            {
                amount=Math.Min(amount,e.hp);
                e.hp-=amount;
                if(e.Boss)p.dealt+=amount;
                if(e.hp<1e-6)e.hp=0;
                if(e.captive!=0 && zone==Zone.Hand && e.captive!=p.Id)
                {
                    e.arm+=amount;
                    if(e.arm+1e-5>=rules.factory.freeArmDamage)
                    {
                        ReleaseVictim(e);e.Start(Mind.Recover,.52f);
                        Cue("release",e.hand,p,e.id);
                    }
                }
                Provoked(e,p,amount);
                if(e.hp<=0)
                {
                    e.ailments.Clear();
                    ReleaseVictim(e);
                    if(e.Boss)e.torn=e.Exposed;
                    e.Start(Mind.Dying,e.Boss?rules.factory.deathSeconds:1.04f);
                    Cue("slain",e.Center,p,e.id,default,(int)e.breed);
                    Slain(e,p);
                }
            }
            e.wounded=Now+Ticks(.18f);
            if(tick)Cue("tick",e.Center,p,(int)school,default,(float)amount);
            return amount;
        }
        void ReleaseVictim(Enemy e)
        {
            if(e.captive==0)return;
            var q=state.Player(e.captive);
            if(q!=null && q.grabbedBy==e.id)q.grabbedBy=-1;
            e.captive=0;e.arm=0;
        }
        void Interrupt(Enemy e)
        {
            if(e.mind==Mind.Alarm)
            {
                e.special=rules.factory.alarmDelay;
                e.Start(Mind.Chase);
            }
            else if(e.mind==Mind.Prime || e.mind==Mind.Strike || e.mind==Mind.Drag || e.mind==Mind.Extend)
            {
                ReleaseVictim(e);
                if(e.attack==3)e.special=rules.factory.cooldowns[3];
                else e.cooldown=rules.factory.cooldowns[e.attack];
                e.Start(Mind.Chase);
            }
        }
        void Blast(Enemy e,PlayerState p,V origin,Push push)
        {
            V dir=(e.p-origin).Flat.Unit;
            if(dir.Sqr<.0001f)dir=(e.p-p.p).Flat.Unit;
            float length=e.breed==Breed.Mouse?push.light:e.breed==Breed.Drummer?push.medium:push.heavy;
            // A straight line stops at the wall. Sliding here would add distance along a diagonal wall.
            float free=map.Ray(e.p+V.Up*(e.Radius+.016f),dir,length,radius:e.Radius);
            e.shove=dir*Max(0,free-.0002f);
            if(e.breed!=Breed.Clown)Interrupt(e);
        }

        void Afflict(Enemy e,PlayerState p,Shot shot,bool ultimate)
        {
            var w=shot.staff;
            if(!shot.Trained || w.school==School.Heal || w.school==School.Rage)return;
            var data=rules.staff.schools.Get(w.school);
            if(w.school==School.Frost)
            {
                e.slowed=Now+Ticks(data.slow_s);
                if(e.Boss || e.immune>Now)return;
                if(shot.Master)e.cold++;
                if(ultimate || e.cold>=data.hits)
                {
                    e.cold=0;
                    e.frozen=Now+Ticks(data.freeze_s);
                    e.immune=e.frozen+Ticks(data.immune_s);
                    Interrupt(e);
                    Cue("freeze",e.Center,p,e.id);
                }
                return;
            }
            Ailment a=null;
            foreach(var old in e.ailments)
                if(old.owner==p.Id && old.type==w.school){a=old;break;}
            if(a==null)
            {
                a=new Ailment {type=w.school,owner=p.Id,due=Now+rules.player.step_hz};
                e.ailments.Add(a);
            }
            int cap=Math.Max(1,data.cap);
            a.stacks=ultimate?cap:Math.Min(cap,a.stacks+1);
            a.damage=shot.Power*data.tick[shot.Master?1:0];
            a.left=data.ticks;
        }

        void BattleClock()
        {
            foreach(var e in state.enemies)
            {
                if(!e.Alive)continue;
                if(e.slowed<=Now)e.cold=0;
                if(e.frozen==Now){e.cold=0;Cue("thaw",e.Center,null,e.id);}
                if(e.faded<=Now)e.series=0;
                if(e.shove.Sqr>1e-8f)
                {
                    float k=Min(1,rules.Dt*17);
                    e.p=map.Slide(e.p,e.shove*k,e.Height,e.Radius);
                    e.shove*=1-k;
                }
                for(int i=e.ailments.Count-1;i>=0;i--)
                {
                    var a=e.ailments[i];
                    if(a.due>Now)continue;
                    Deal(e,state.Player(a.owner),a.damage*a.stacks,a.type,Zone.Body,true);
                    if(!e.Alive)break;
                    a.due+=rules.player.step_hz;
                    if(--a.left<=0)e.ailments.RemoveAt(i);
                }
            }
        }
    }
}
