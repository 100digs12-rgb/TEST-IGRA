using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Abyss.Core
{
    // All coordinates are in metres, Y up, heading 0 faces +Z. Blender vectors are converted once.
    public sealed class Rules
    {
        public Motion player;
        public StaffTable staff;
        public Layout layout;
        public Obstacle[] barriers;
        public Balance test;
        public ExpeditionRules factory;

        public static Rules Load(Func<string,string> asset)
        {
            T Read<T>(string name) => JsonConvert.DeserializeObject<T>(asset(name),
                new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.None, MaxDepth = 48 });
            var rules = new Rules {
                player = Read<Motion>("Rules"), staff = Read<StaffTable>("staffs"),
                layout = Read<Layout>("Layout"), barriers = Read<Obstacle[]>("Barriers"),
                test = Read<Balance>("TestBalance"), factory = Read<ExpeditionRules>("Expedition")
            };
            if (rules.player.step_hz < 30 || rules.player.teams.Length != 10 ||
                rules.staff.power.Length != 4 || rules.test.potionPrices.Length != 5 ||
                rules.barriers.Length < 50 || rules.test.hallSize < 16 || rules.test.factorySide < 4)
                throw new FormatException("Неверные параметры баланса или геометрии");
            return rules;
        }

        public float Dt => 1f / player.step_hz;
    }

    [Serializable] public sealed class Balance
    {
        public int initialDoubloons, radioPrice, startingSeed;
        public int[] potionPrices;
        public float throwSpeed, throwLift, catchRadius, toyReach, liftTravelSeconds, doorSeconds,
            pullSeconds, bossChangeSeconds, swingPrepare, swingRange, swingHalfDegrees, knockdownChance,
            chargeSpeed, bossWalk, clownPullSeconds, modulePitch, hallSize, doorWidth, factoryHeight,
            baseCameraDistance, cameraRadius, pourDistance, pourApplySeconds, pickupSeconds, tossSeconds,
            switchSeconds, dropDelay, dropGravity;
        public float[] enemySight, enemySearch, hearing;
        public float voiceDistance, voiceLevel, radioNoise;
        public float leapSeconds, clawSeconds, missSeconds, snapDistance, stepAvoid, reachMargin;
        public float lidSeconds, prizeSeconds, biteSeconds, vortexSeconds;
        public float fallSeconds,pierceRadius,stepMeters,rushContact,landingOffset,threatSeconds;
        public int factorySide, extraLinks, collapseCount;
    }

    [Serializable] public sealed class Layout
    {
        public float height, lower, relic_x, seat_pitch;
        public float[] half, range, start, vials_x, soup_x, bowl_rows_y, radii, lift, hall_posts;
        public Stair stairs;
        public Dictionary<string, float[]> zones, sizes, slots, press;
        public V At(string id, float x=0, float z=0, float y=0)
        {
            var a = zones[id];
            return V.FromBlender(a) + new V(x,y,z).Turn(-a[3]);
        }
        public V Shelf(string id, int cell)
        {
            var a = slots[id];
            return At(id,(cell%(int)a[0] - (a[0]-1)*.5f)*a[2],a[5],a[4]+cell/(int)a[0]*a[3]);
        }
        public V Delivered(int cell) => At("Soup",soup_x[cell%3],bowl_rows_y[cell/3],1.022f);
        public string SeatId(int index) => index < 3 ? "Sofa" : index==3 ? "ChairL" : "ChairR";
        public V Seat(int index) => At(SeatId(index),index < 3 ? seat_pitch*(index-1) : 0,-.055f,0);
        public V LiftButton => At("Lift",1.493f,.35f,1.281f);
        public V Gate => At("Lift");
        public V Cabin => At("Lift",0,lift[2]*.5f);
        public V Berth(int i) => At("Lift", (i%4-1.5f)*.8f, 1.12f+.94f*(i/4));
        public bool InCabin(V p) => MathF.Abs(p.x-Gate.x)<lift[1] && p.z>=Gate.z && p.z<Gate.z+lift[2] && p.y>-.2f;
        public bool InRange(V p) => p.z>half[1]+.23f && p.z<range[1] && MathF.Abs(p.x)<range[0] && p.y<-.3f;
    }

    [Serializable] public sealed class Stair
    {
        public float[] top, run, steps;
        public float width, rise;
    }
    [Serializable] public sealed class Obstacle
    {
        public string name, surface;
        public float[] center, size;
        public float degrees;
    }

    [Serializable] public sealed class Motion
    {
        public int step_hz, soup_stack;
        public float walk_m_s, sprint_m_s, crouch_m_s, gravity_m_s2, jump_m, health, reach_m,
            press_radius_m, sit_limit_deg, attack_range_m, combo_s, damage_s, charge_s;
        public float[] body_m;
        public Energy stamina;
        public Dictionary<string,float> durations_s;
        public Moments events_s;
        public string[] rarities, skin_tabs, locked, teams, colors, gems;
        public int[] blank_price, blank_level;
        public Shop soup, potion, relic, locker, forge;
        public Revival revive;
    }
    [Serializable] public sealed class Revival { public float sacrifice, restore, all_dead_hp; }
    [Serializable] public sealed class Shop
    {
        public string[] names, colors;
        public int[] price, cap, heal, bonus, cost, @base;
        public float[] gain;
        public int step, stock, chance_each, slots, chance, stepLevels;
    }
    [Serializable] public sealed class Energy { public float start, run_s, jump, rest_s, walk_s, delay_s; }
    [Serializable] public sealed class Moments
    {
        public float[] hit;
        public float @break, swallow, surface, release, fill, needle, color;
    }
    [Serializable] public sealed class StaffTable
    {
        public string[] rarities;
        public float[] power, interval_s;
        public double growth;
        public float windup_fraction, ultimate_s;
        public int[] levels;
        public Starter starter;
        public Schools schools;
        public string Name(School s) => s == School.Heal ? schools.heal.name : schools.Get(s).name;
        public string Ultimate(School s) => s == School.Heal ? schools.heal.ultimate : schools.Get(s).ultimate;
    }
    [Serializable] public sealed class Starter { public float damage, interval_s, range_m; }
    [Serializable] public sealed class Schools
    {
        public AttackSchool fire, frost, poison, rage;
        public HealingSchool heal;
        public AttackSchool Get(School s) => s switch {
            School.Fire=>fire, School.Frost=>frost, School.Poison=>poison, School.Rage=>rage,
            _ => throw new ArgumentOutOfRangeException(nameof(s)) };
    }
    [Serializable] public sealed class AttackSchool
    {
        public string name, ultimate;
        public double direct, burst, wave, trained, master;
        public float radius_m, wave_m, slow, slow_s, freeze_s, immune_s, boss_slow;
        public int hits, ticks, cap;
        public Push push_m;
        public double[] tick;
    }
    [Serializable] public sealed class Push { public float light, medium, heavy; }
    [Serializable] public sealed class HealingSchool
    {
        public string name, ultimate;
        public double[] direct, flat, percent, drain, spirit;
        public float[] radius_m, bonus_m, speed_m_s;
        public int[] extra;
        public float channel_s, accel_s, brake_m;
    }

    [Serializable] public sealed class ExpeditionRules
    {
        public int[] treasureChance, rarityChance, loot, skinRefund, monsterHealth;
        public float mapDelay=2;
        public float[] lockTurn, lockArc, speeds, countdownIntro;
        public string[] beasts, monsters;
        public float[] attacks, damage, cooldowns, reach;
        public int[] counts, pair, latches;
        public float biteFraction;
        public int maxLevelScale, extraPerPlayer;
        public float huntSeconds, waveRadius, liftHold, countdown, lockRest, latchDelay, latchPeriod,
            startLockRange, breakLockRange, respawn, respawnFactor, minimumRespawn, respawnRadius, retry,
            ratRun, ratRest, alarmDelay, alarmDuration, alarmRadius, wakeDistance, wakeDelay,
            freeArmDamage, chargeThreshold, chargeStun, chargeRecovery, playerStun, push, pierceDelay,
            deathSeconds, headMultiplier, heartMultiplier, bossBase, bossPlayer, bossLevel, damageGrowth;
        public double returnHeal, failurePenalty, sealShare;
        public int seals, sealsPerPlayer;
        public float reportSeconds, reportFade, reviveScore;
    }
}
