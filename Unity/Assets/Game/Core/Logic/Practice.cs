using System;

namespace Abyss.Core
{
    // Commands are local only. There is intentionally no Intent or Wire representation.
    public enum Trial { Give, Level, Coins, Seals, Replenish, Protection, Magic, Stamina, Range, Lift, Skin, Color, Cursed, Ride, Mirror, Foe, Boss, Freeze, Slow, ResetCombat }

    public sealed partial class Simulation
    {
        readonly bool practice;
        bool protection,magic,stamina,freeze,slow;
        public bool FrozenAI=>freeze && Testing && Away;
        public bool SlowMotion=>slow && Testing;
        public bool Testing => practice && state!=null && state.Lobby.limit==1 && Players.Count==1 && Players[0].connected;
        public bool Invulnerable => protection && Testing;
        public bool Limitless => magic && Testing;
        public bool Endurance => stamina && Testing;
        void ApplyTestOptions(PlayerState p)
        {
            if(magic){p.mana=rules.staff.stream.capacity;p.record.charge=1;p.manaRest=0;}
            if(stamina){p.record.stamina=p.MaxEnergy(rules);p.exhausted=false;}
        }
        public string Test(Trial action,int value=0,School school=School.Fire,int tier=0)
        {
            if(!Testing)return "Нужен одиночный тестовый профиль";
            var p=Players[0];
            if(!p.Alive || p.panel!=Panel.None || Lift.Locked)return "Дождитесь возвращения в игру";
            if(action==Trial.Coins || action==Trial.Seals)
            {
                if(value<1 || value>999999)return "Выберите сумму от 1 до 999 999";
                if(action==Trial.Coins)Coins(value,p);
                else {p.record.seals=(int)Math.Min(int.MaxValue,(long)p.record.seals+value);Mark();}
                return (action==Trial.Coins?"Дублоны":"Печати Бездны")+"   +"+value;
            }
            if(action==Trial.Protection){protection=!protection;return protection?"Защита от урона включена":"Защита от урона снята";}
            if(action==Trial.Magic || action==Trial.Stamina)
            {
                if(action==Trial.Magic)magic=!magic;else stamina=!stamina;
                ApplyTestOptions(p);
                return action==Trial.Magic?(magic?"Мана и заряд всегда полные":"Обычный расход маны и заряда"):
                    (stamina?"Выносливость всегда полная":"Обычный расход выносливости");
            }
            if(action==Trial.Replenish)
            {
                p.record.hp=p.MaxHP(rules);p.record.stamina=p.MaxEnergy(rules);p.exhausted=false;
                p.mana=rules.staff.stream.capacity;p.manaRest=0;p.record.charge=1;p.releaseFire=false;
                Mark();return "Здоровье, выносливость, мана и заряд восстановлены";
            }
            if(action==Trial.ResetCombat)
            {
                if(!Away || Lift.stage!=Passage.Ground)return "Сначала спуститесь на фабрику";
                if(Raid.powered && Beast?.trialSpawn!=true)return "Сброс доступен только для боя из F1";
                if(!state.enemies.Exists(e=>e.trialSpawn))return "Нет вызванных через F1 противников";
                if(p.Bag.carry!=null || p.lockId>=0 || p.Busy && !p.CastingFlame && p.grabbedBy<0)
                    return "Завершите действие и освободите руки";
                foreach(var e in state.enemies)if(e.trialSpawn)ReleaseVictim(e);
                state.enemies.RemoveAll(e=>e.trialSpawn);
                fireFlights.Clear();
                if(Raid.powered)
                {
                    if(Raid.settled)p.raidSeals=Math.Max(0,p.raidSeals-p.reward);
                    Raid.powered=Raid.vanquished=Raid.settled=Raid.even=false;
                    Raid.seals=Raid.boss=Raid.installedBy=0;
                    Raid.placed=Raid.blast=Raid.resultAt=0;
                    Raid.remains=default;
                    p.dealt=p.helped=p.recovered=p.missingInBattle=p.merit=p.share=0;
                    p.revivals=p.reward=0;
                }
                p.stun=p.hurt=p.attackCooldown=0;
                p.knock=default;
                p.Begin(Pose.Idle,0);
                Test(Trial.Replenish);
                return "Тестовые враги убраны, силы и заряд восстановлены";
            }
            if(!p.Controlled || p.Busy && !p.CastingFlame || p.Seated || p.grabbedBy>=0 || p.lockId>=0 ||
               p.Bag.carry!=null || p.liftHold>0)return "Завершите действие и освободите руки";
            if(action==Trial.Slow)
            {
                slow=!slow;
                return slow?"Скорость симуляции ⅓":"Обычная скорость";
            }
            if(action==Trial.Ride || action==Trial.Mirror)
            {
                if(Lift.stage!=Passage.Ground || !Away && !AtRest)return "Дождитесь остановки лифта и завершения работы станций";
                p.Warp(Layout.At("Lift",0,.89f),0,-13);
                if(action==Trial.Mirror)return "Вид на зеркало";
                freeze=slow=false;
                Lift.operatorId=p.Id;Lift.returning=Away;
                Dock();
                return Away?"Возвращение на базу":"Спуск на фабрику";
            }
            if(action==Trial.Freeze || action==Trial.Foe || action==Trial.Boss)
            {
                if(!Away || Lift.stage!=Passage.Ground)return "Сначала спуститесь на фабрику";
                if(action==Trial.Freeze)
                {
                    freeze=!freeze;
                    return freeze?"Враги остановлены":"Враги движутся";
                }
                if((uint)value>2)return "Нет такого противника";
                if(action==Trial.Boss)
                {
                    if(Raid.boss!=0 || Raid.powered)return "Сначала сбросьте предыдущий тестовый бой";
                    V look=V.Look(Plan.frame*90);
                    var entry=Plan.pedestal-look*8.6f;
                    if(!Routes.Project(entry,1.3f,out var loc))return "Нет места перед постаментом";
                    p.Warp(loc,look.Heading,7);
                    Raid.powered=true;Raid.placed=Now;Raid.installedBy=p.Id;
                    SummonBoss(p);
                    Beast.variant=value;Beast.trialSpawn=true;
                    return "Бой в главном зале";
                }
                if(state.enemies.Count>=48)return "Лимит врагов для теста";
                foreach(float angle in new[]{0,32,-32,65,-65})
                {
                    if(!Routes.Project(p.p+V.Look(p.yaw+angle)*4,.78f,out var loc) ||
                       Layout.InCabin(loc) || state.enemies.Exists(e=>e.Alive && V.Planar(e.p,loc)<1.6f) ||
                       !map.Visible(p.Eye(rules),loc+V.Up))continue;
                    var e=new Enemy(Raid.nextEnemy++,(Breed)value,loc,Field.monsterHealth[value])
                        {trialSpawn=true,destination=loc,last=loc,heard=loc,facing=(p.p-loc).Flat.Unit,serial=1};
                    e.Start(value==2?Mind.Disguised:Mind.Patrol);
                    state.enemies.Add(e);
                    return "Противник появился перед вами";
                }
                return "Повернитесь в сторону свободного прохода";
            }
            if(action==Trial.Skin)
            {
                if(value<0 || value>rules.player.locked.Length)return "Нет такого облика";
                p.record.skin=value;Mark();
                return value==0?"Искатель":rules.player.locked[value-1];
            }
            if(action==Trial.Color)
            {
                if((uint)value>=rules.player.teams.Length)return "Нет такого цвета";
                p.record.team=value;Mark();
                return rules.player.colors[value];
            }
            if(action==Trial.Range || action==Trial.Lift)
            {
                if(!state.Available || state.raid!=null)return "Переход доступен на базе";
                if(action==Trial.Range)
                {
                    var start=new V(-.055f,Layout.lower,7.58f);
                    var dir=state.enemies[0].Center-(start+V.Up*rules.player.body_m[3]);
                    p.Warp(start,dir.Heading,dir.Pitch);
                    return "Тир   ·   прицел на первом манекене";
                }
                p.Warp(Layout.Cabin,180);
                return "Переход в лифт";
            }
            if(action==Trial.Cursed){value=1;tier=-1;school=School.Fire;}
            if(value<1 || value>rules.staff.levels[3])return "Уровень вне диапазона";
            if(action==Trial.Level)
            {
                if(p.Held?.Staff!=true || p.Held.Cursed)return "Выберите непроклятый посох в руках";
                p.Held.weapon.level=value;Mark();
                return "В руках   ·   "+p.Held.Name(rules);
            }
            if(action!=Trial.Cursed && (action!=Trial.Give || (int)school>(int)School.Heal || tier<0 || tier>=rules.staff.rarities.Length))
                return "Нет такого посоха";
            var bag=p.Bag;
            bool full=bag.Fit(Kind.Staff,tier,StackSize)<0;
            if(full && p.Held?.Staff!=true)return "Нет места. Освободите ячейку или выберите посох";
            p.Begin(Pose.Idle,0);
            if(full)Scatter(bag.Take(),p.p+V.Up*.8f,default,p,p.yaw);
            var item=Run.New(Kind.Staff,tier,school);
            item.weapon.level=value;
            bag.Add(item,StackSize);
            p.itemTime=DrawTime;p.attackCooldown=0;p.releaseFire=false;
            Mark();
            return item.Name(rules)+(full?"   ·   прошлый посох лежит у ног":"   ·   ячейка "+(bag.active+1));
        }
    }
}
