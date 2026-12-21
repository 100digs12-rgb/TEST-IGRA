using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Abyss.Core
{
    public enum Breed : byte { Mouse, Drummer, Clown, Beast, Target }
    public enum Mind : byte { Patrol, Listen, Check, Search, Chase, Disguised, Wake, Prime, Strike, Recover,
        WindKey, Alarm, Extend, Drag, Born, Charge, Dizzy, Dying, Waiting }
    public enum Zone : byte { Body, Head, Heart, Coil, Hand }

    [Serializable] public sealed class Ailment
    {
        public int owner, stacks, left;
        public School type;
        public double damage;
        public long due;
    }
    [Serializable] public sealed partial class Enemy
    {
        public Breed breed;
        public int id, variant, target, attack, cold, captive;
        public V p, facing=V.Forward, hand, shove;
        public double hp, maximum, series, arm;
        public long slowed, frozen, immune, faded, wounded;
        public Mind mind;
        public float cooldown, special, age, duration;
        public List<Ailment> ailments=new List<Ailment>();
        public Enemy() {}
        public Enemy(int id,Breed breed,V p,double hp)
        {
            this.id=id;this.breed=breed;this.p=p;this.hp=maximum=hp;
        }
        [JsonIgnore] public bool Dummy => breed==Breed.Target;
        [JsonIgnore] public bool Boss => breed==Breed.Beast;
        [JsonIgnore] public bool Box => mind==Mind.Disguised || mind==Mind.Wake;
        [JsonIgnore] public bool Alive => hp>0 && mind!=Mind.Born;
        [JsonIgnore] public bool Exposed => Boss && mind==Mind.Dizzy;
        [JsonIgnore] public float Radius => breed switch {Breed.Mouse=>.202f,Breed.Drummer=>.363f,Breed.Clown=>.54f,Breed.Beast=>1.15f,_=>.36f};
        [JsonIgnore] public float Height => breed switch {Breed.Mouse=>.45f,Breed.Drummer=>1.45f,Breed.Clown=>Box?.9f:2.6f,Breed.Beast=>4.64f,_=>1.95f};
        [JsonIgnore] public V Center => p+V.Up*(Dummy?1.10f:Height*.49f);
        [JsonIgnore] public V Crown => p+V.Up*Height;
        [JsonIgnore] public V Chest => p+2.35f*V.Up+facing*1.03f;
        [JsonIgnore] public V Head => p+3.624f*V.Up+facing*.342f;
        [JsonIgnore] public V Spring => breed==Breed.Drummer?p+.568f*V.Up-.315f*facing:p+1.19f*V.Up;
        [JsonIgnore] public V Shoulder => p+V.Up*1.71f+facing.Turn(90)*.46f;
        [JsonIgnore] public float Phase => duration<=0?0:Math.Clamp(age/duration,0,1);
        public bool Frozen(long tick) => tick<frozen;
        public float Tempo(long tick,AttackSchool frost) => tick<frozen?0:tick<slowed?1-(Boss?frost.boss_slow:frost.slow):1;
        public void Start(Mind action,float seconds=0)
        {
            mind=action;age=0;duration=seconds;
        }
    }

    [Serializable] public sealed class Spirit
    {
        public int id, caster, target, rarity;
        public long start;
        public V p, toward;
        public bool inside;
        [JsonIgnore] public List<int> visited;
    }

    public sealed partial class GameState
    {
        public List<Enemy> enemies=new List<Enemy>();
        public List<Spirit> spirits=new List<Spirit>();
        public int nextSpirit;
    }

    public readonly struct Shot
    {
        public readonly StaffTable table;
        public readonly WeaponInstance staff;
        public Shot(Rules rules,WeaponInstance weapon)
        {
            table=rules.staff;staff=weapon;
            float range=rules.player.attack_range_m;
            if(weapon.Cursed)range=table.starter.range_m;
            else if(weapon.school==School.Heal && weapon.level>=table.levels[1])
                range+=table.schools.heal.bonus_m[weapon.level>=table.levels[3]?1:0];
            reach=range;
        }
        public readonly float reach;
        public bool Trained => !staff.Cursed && staff.level>=table.levels[1];
        public bool Unlocked => !staff.Cursed && staff.level>=table.levels[2];
        public bool Master => !staff.Cursed && staff.level>=table.levels[3];
        public float Interval => staff.Cursed?table.starter.interval_s:table.interval_s[staff.rarity];
        public float Prepare => staff.FireStaff?table.stream.prepare_s:Interval*table.windup_fraction;
        public float Range => staff.FireStaff?table.stream.range_m:reach;
        public double PulseDamage => Direct*table.stream.pulse_s/Interval;
        public double Power => staff.Cursed?table.starter.damage:table.power[staff.rarity]*(1d+table.growth*(staff.level-1));
        public double Direct => staff.Cursed ? Power : Power*(staff.school switch {
            School.Heal=>table.schools.heal.direct[staff.rarity],
            School.Rage when Master=>table.schools.rage.master,
            School.Rage when Trained=>table.schools.rage.trained,
            _=>table.schools.Get(staff.school).direct });
    }
}
