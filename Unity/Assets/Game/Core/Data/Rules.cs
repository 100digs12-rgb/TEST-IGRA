using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Abyss.Core
{
    // All coordinates are in metres, Y up, heading 0 faces +Z. Blender vectors are converted once.
    public sealed class Rules
    {
        public Motion player;
        public PoseMotion motion;
        public StaffTable staff;
        public KitchenMotion kitchen;
        public ToyMotion toys;
        public SpellMotion magic;
        // Order is cursed, then four rarities for every school. Positions and radii in metres.
        // One xyzw tuple per sphere. Allow the full length plus sharp blade tips.
        public const int MaxStaffSupports=72;
        public float[][] staffContacts;
        ToolFit[] toolFits;
        public ToolFit Fit(WeaponInstance w)=>toolFits[WeaponIndex(w)];
        public static int WeaponIndex(WeaponInstance w)=>w.Cursed?0:1+4*(int)w.school+w.rarity;
        public float[] Contacts(WeaponInstance w)=>staffContacts[WeaponIndex(w)];
        public Layout layout;
        public Obstacle[] barriers;
        public Balance test;
        public ExpeditionRules factory;

        public static Rules Load(Func<string,string> asset)
        {
            T Read<T>(string name) => JsonConvert.DeserializeObject<T>(asset(name),
                new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.None, MaxDepth = 48 });
            var rules = new Rules {
                player = Read<Motion>("Rules"), motion = Read<PoseMotion>("PlayerMotion"), staff = Read<StaffTable>("staffs"),
                toys=Read<ToyMotion>("ToyMotion"),
                magic=Read<SpellMotion>("SpellMotion"),
                kitchen=Read<KitchenMotion>("Service"), staffContacts=Read<float[][]>("StaffContacts"),
                layout = Read<Layout>("Layout"), barriers = Read<Obstacle[]>("Barriers"),
                test = Read<Balance>("TestBalance"), factory = Read<ExpeditionRules>("Expedition")
            };
            var tools=Read<float[][]>("ToolContacts");
            if(tools?.Length!=21 || Array.Exists(tools,row => row==null || row.Length!=10 || Array.Exists(row,x=>!float.IsFinite(x))
                || row[5]<=0 || row[7]<=row[5] || row[7]>.49f || row[8]<1 || row[8]>2.54f || row[9]<=0 || row[9]>.89f))
                throw new FormatException("Неверные размеры посадки оружия");
            rules.toolFits=Array.ConvertAll(tools,r=>new ToolFit(r));
            if (rules.staffContacts?.Length!=21 || Array.Exists(rules.staffContacts, row =>
                row==null || row.Length%4!=0 || row.Length<20 || row.Length>4*MaxStaffSupports))
                throw new FormatException("Неверные опорные точки посохов");
            if (rules.magic?.Valid!=true || rules.toys?.Valid!=true || rules.motion?.Valid!=true || rules.player.step_hz < 30 || rules.player.teams.Length != 10 || rules.staff.stream?.Valid!=true ||
                rules.staff.power.Length != 4 || rules.test.potionPrices.Length != 5 ||
                rules.test.beamRange<=rules.test.beamHand || rules.test.beamHand<=0 ||
                rules.test.beamStep<=0 || rules.test.beamHold<=0 || rules.test.beamSpeed<=0 ||
                rules.barriers.Length < 50 || rules.test.hallSize < 16 || rules.test.factorySide < 4)
                throw new FormatException("Неверные параметры баланса или геометрии");
            return rules;
        }

        public float Dt => 1f / player.step_hz;
    }

    // Baked from the vertices of each item after its normal in-game rotation.
    // Core is a length up the staff. Face and Back are depths on the central axis.
    public readonly struct ToolFit
    {
        public readonly float Core,Face,Back,Pitch,Mid,Foot,Side,Thickness,Length,Width;
        public ToolFit(float[] r)
        {
            Core=r[0];Face=r[1];Back=r[2];Pitch=r[3];Mid=r[4];Foot=r[5];Side=r[6];Thickness=r[7];
            Length=r[8];Width=r[9];
        }
    }

    [Serializable] public sealed class KitchenMotion
    {
        public float patrol_m,patrolSpeed_m_s,step_m,pick_s,carry_s,reach_s,scoop_s,leave_s,throw_s,
            flight_s,kettlePosition_m,bowlPosition_m;
    }

    [Serializable] public sealed class Balance
    {
        public int initialDoubloons, radioPrice, startingSeed;
        public int[] potionPrices;
        public float beamHand,beamRange,beamStep,beamHold,beamSpeed;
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

    // The flywheel, lever and aiming use the same mechanical stops. Positions
    // are relative to the bench top in metres, rotation in degrees.
    public readonly struct PressMotion
    {
        public readonly float X,Z,Height,Length,Start,Stop,Bed,Gap,Hand,Stance;
        public PressMotion(float[] r)
        {
            X=r[0]; Z=r[1]; Height=r[2]; Length=r[3]; Start=r[4]; Stop=r[5];
            Bed=r[6]; Gap=r[7]; Hand=r[8]; Stance=r[9];
        }
        public float Angle(float progress)=>Start+(Stop-Start)*progress;
        public V Handle(Layout layout,float progress=0,int side=0)
        {
            float angle=Angle(progress)*MathF.PI/180;
            return layout.At("Large",X+side*Hand,Z-Length*MathF.Sin(angle),Height+Length*MathF.Cos(angle));
        }
    }

    [Serializable] public sealed class Layout
    {
        public float height, lower, relic_x, seat_pitch;
        public float[] half, range, start, vials_x, soup_x, bowl_rows_y, radii, lift, hall_posts;
        public Stair stairs;
        public Dictionary<string, float[]> zones, sizes, slots, press;
        [Newtonsoft.Json.JsonIgnore] public PressMotion Press=>new PressMotion(press["Large"]);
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
        public FlameRules stream;
        public Schools schools;
        public string Name(School s) => s == School.Heal ? schools.heal.name : schools.Get(s).name;
        public string Ultimate(School s) => s == School.Heal ? schools.heal.ultimate : schools.Get(s).ultimate;
        public string Ultimate(WeaponInstance weapon) => weapon.FireStaff ? stream.ultimates[weapon.rarity] : Ultimate(weapon.school);
    }
    [Serializable] public sealed class FlameRules
    {
        public float capacity, drain_s, regen_s, rest_s, prepare_s, range_m, pulse_s, flight_s;
        public float phoenix_min_s,phoenix_max_s;
        public float Flight(int rarity,float distance,float reach)=>rarity!=3?flight_s:
            phoenix_min_s+(phoenix_max_s-phoenix_min_s)*Math.Clamp(distance/Math.Max(.001f,reach),0,1);
        public string[] ultimates;
        public float[] duration_s;
        public bool Valid => capacity>0 && drain_s>0 && regen_s>0 && rest_s>=0 && prepare_s>0 &&
            range_m>0 && pulse_s>0 && flight_s>0 && phoenix_min_s>0 && phoenix_max_s>=phoenix_min_s &&
            ultimates?.Length==4 && duration_s?.Length==4;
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
