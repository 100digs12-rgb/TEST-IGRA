using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Abyss.Core
{
    public enum School : byte { Fire, Frost, Poison, Rage, Heal }
    public enum Kind : byte { Staff, Potion, Soup, Relic, Soul, Toy }
    public enum Panel : byte { None, Closet, Arsenal, Forge }
    public enum Pose : byte { Idle, Sit, Stand, Dress, Pour, Drink, Shoot, Ultimate, Summon, Pierce, Insert, Hammer, Press, Catch, Toss, Wave, Laugh, Yawn, Cheer, Dead, Pull, Tether }
    public enum Passage : byte { Ground, Announcing, Countdown, Pull, Closing, Travel, Opening, Failed, Recall }
    public enum ActionId : byte { None, Seat, Closet, Lift, Resurrect, Meal, Soup, Bottle, Relic, Shelf, Charms,
        Arsenal, Forge, Lever, Press, TakePress, Pickup, Toy, Pedestal, Treasure, Radio, ReturnStaff, Player }
    public enum Choice : byte { None, Close, Dress, Deposit, Withdraw, Expand, Smith, Gesture, Replace }
    [Flags] public enum Buttons : ushort { None=0, Jump=1, Run=2, Crouch=4, Interact=8, Fire=16, Use=32, Drop=64,
        Slot1=128, Slot2=256, Slot3=512, Radio=1024, Voice=2048, Map=4096, Front=8192 }
    [Serializable] public struct Intent
    {
        public float strafe, forward, yaw, pitch;
        public Buttons held, down;
        public Choice choice;
        public int arg, arg2, item, wheel;
        public bool Press(Buttons b) => (down&b)!=0;
        public bool Hold(Buttons b) => (held&b)!=0;
        public bool Valid() => float.IsFinite(yaw)&&float.IsFinite(pitch)&&float.IsFinite(strafe)&&float.IsFinite(forward)
            && Math.Abs(strafe)<=1.01f && Math.Abs(forward)<=1.01f && Math.Abs(yaw)<=3600 && Math.Abs(pitch)<=90
            && wheel>=-12 && wheel<=12;
        public void ClearEdges() { down=0; choice=0; arg=arg2=item=wheel=0; }
    }

    [Serializable] public sealed class WeaponInstance
    {
        public School school;
        public int rarity, level=1;
        public bool Cursed => rarity<0;
        [JsonIgnore] public bool FireStaff => school==School.Fire && !Cursed;
    }
    [Serializable] public sealed class Item
    {
        public int id;
        public Kind kind;
        public int variant;
        public WeaponInstance weapon;
        [JsonIgnore] public bool Staff => kind==Kind.Staff;
        [JsonIgnore] public bool Cursed => Staff && weapon.Cursed;
        [JsonIgnore] public bool Special => kind==Kind.Toy || kind==Kind.Soul;
        [JsonIgnore] public bool Supply => kind==Kind.Potion || kind==Kind.Soup;
        public string Name(Rules r) => kind switch {
            Kind.Staff => Cursed ? "Проклятый посох" : r.staff.Name(weapon.school)+" · ур. "+weapon.level,
            Kind.Soup => r.player.soup.names[variant], Kind.Potion => r.player.potion.names[variant],
            Kind.Relic => r.player.relic.names[variant], Kind.Toy => r.factory.beasts[variant], _ => "Душа"
        };
    }

    [Serializable] public sealed class Slot
    {
        public List<Item> items = new List<Item>();
        [JsonIgnore] public int Count => items.Count;
        [JsonIgnore] public Item Top => items.Count>0 ? items[items.Count-1]:null;
        public Item Pop()
        {
            var result=Top;
            if (result!=null) items.RemoveAt(items.Count-1);
            return result;
        }
    }

    [Serializable] public sealed class InventoryState
    {
        public Slot[] slots = {new Slot(),new Slot(),new Slot()};
        public int active;
        public Item carry;
        [JsonIgnore] public Item Held => carry ?? slots[active].Top;
        public int Fit(Kind kind, int variant, int stackMax)
        {
            if (kind==Kind.Soup)
                for (int i=0;i<slots.Length;i++)
                    if (slots[i].Top?.kind==kind && slots[i].Top.variant==variant && slots[i].Count<stackMax) return i;
            return Array.FindIndex(slots,s=>s.Count==0);
        }
        public bool Add(Item it, int stackMax, bool select=true)
        {
            if (it==null || carry!=null) return false;
            if (it.Special) { carry=it; return true; }
            int slot=Fit(it.kind,it.variant,stackMax);
            if (slot<0) return false;
            slots[slot].items.Add(it);
            if (select) active=slot;
            return true;
        }
        public Item Take()
        {
            if (carry==null) return slots[active].Pop();
            var it=carry; carry=null; return it;
        }
        [JsonIgnore] public bool HasStarter => Array.Exists(slots,s=>s.Top?.Cursed==true);
    }

    [Serializable] public sealed class PlayerRecord
    {
        public int id, skin, team, seals;
        public string profile, name;
        public InventoryState bag = new InventoryState();
        public int[] upgrades = new int[5];
        public double hp;
        public float stamina;
        public double charge;
    }

    [Serializable] public sealed class PlayerState
    {
        public PlayerRecord record = new PlayerRecord();
        public bool connected=true, grounded=true, exhausted, ready, radio, front, running, speaking, committed;
        public int skins, jumps, seat=-1, lockId=-1, grabbedBy=-1, handType, gesture, combo=1, poseArg,
            noticeId, reward, raidSeals, revivals, delivered, seenRoom=-1, holdTicks;
        public V p, knock, from, destination, lastLook, aimTarget;
        public V catchAxis,catchAhead;
        public float yaw, pitch, velocityY, apex, low, stride, speed, timeMoving, tiredTime, sinceShot, stepDistance,
            comboTime, attackCooldown, liftHold, stun, hurt, voiceTimer, lastDelta, poseTime, duration, noticeTime,
            balanceTime, lastStep, itemTime, motion, crouch, mouseMove, progress, lockAngle, seatYaw, loading;
        public double dealt, helped, recovered, missingInBattle, merit, share;
        public double mana;
        public float beamDistance;
        [JsonIgnore] public long manaRest, nextFlame, nextCombo;
        [JsonIgnore] public bool releaseFire;
        [JsonIgnore] public bool CastingFlame => pose==Pose.Shoot && visual?.weapon?.FireStaff==true;
        [JsonIgnore] public bool Streaming => CastingFlame && committed;
        public long toppled;
        public float prone;
        public V thrown;
        public V trail;
        public bool mapReady;
        public bool guaranteed;
        public int[] helpedOnce = Array.Empty<int>();
        public Pose pose;
        public string notice;
        public Panel panel;
        public int panelItem;
        public float panelDelay;
        public Item visual;
        public int spiritIndex;
        public List<int> spiritTargets = new List<int>();
        [JsonIgnore] public Intent input;
        [JsonIgnore] public Intent pending;
        [JsonIgnore] public int Id => record.id;
        [JsonIgnore] public bool Alive => record.hp > 0;
        [JsonIgnore] public InventoryState Bag => record.bag;
        [JsonIgnore] public Item Held => Bag.Held;
        [JsonIgnore] public bool Seated => seat>=0;
        [JsonIgnore] public bool Emoting => pose>=Pose.Wave && pose<=Pose.Cheer;
        [JsonIgnore] public bool Busy => pose!=Pose.Idle && !Emoting;
        [JsonIgnore] public bool Controlled => Alive && connected && stun<=0;
        [JsonIgnore] public V Look => V.Look(yaw,pitch);
        [JsonIgnore] public float Phase => duration<=0?0:Math.Clamp(poseTime/duration,0,1);
        public V Eye(Rules r) => p+V.Up*(r.player.body_m[3]-.394f*low-(Seated?.39f:0));
        public double MaxHP(Rules r) => r.player.health+record.upgrades[1]*r.player.potion.gain[1];
        public float MaxEnergy(Rules r) => r.player.stamina.start+record.upgrades[0]*r.player.potion.gain[0];
        public void Tell(string label,float seconds=2.2f) { noticeId++; notice=label; noticeTime=seconds; }
        public void Begin(Pose action,float time,int arg=0,Item held=null)
        {
            pose=action; poseTime=0; duration=time; poseArg=arg; visual=held;committed=false;
            catchAxis=catchAhead=default;
        }
        // Local discontinuity for the pose solver. Never stored in a run or used as a rule of play.
        [JsonIgnore] public int placement;
        public void Warp(V pos, float heading, float pitchDeg=0)
        {
            placement++;
            releaseFire=false;
            p=pos; yaw=heading; pitch=pitchDeg; velocityY=0; apex=p.y; grounded=true; jumps=0;
            low=0; motion=speed=0; knock=default; stepDistance=0; seat=-1; stun=0; hurt=0;
            panel=Panel.None; lockId=grabbedBy=-1; liftHold=0; holdTicks=0; Begin(Pose.Idle,0); input=pending=new Intent{yaw=yaw,pitch=pitch};
        }
    }

    [Serializable] public sealed class Drop
    {
        public bool found;
        public Item item;
        public V p, velocity;
        public V axis, ahead, spin;
        [JsonIgnore] public int grabber;
        [JsonIgnore] public float quiet, soundDelay;
        [JsonIgnore] public bool supported;
        [JsonIgnore] internal PropHull hull;
        public float wait, yaw;
        public int source;
        public bool resting;
    }

    [Serializable] public sealed class Market
    {
        public int[] soup, soupPrice, vial, price;
        public int charm=-1;
        public Item[] ready=new Item[9];
        public Item preparing;
        public int mealIndex, owner,reaction;
        public float service, reacting;
    }

    [Serializable] public sealed class Store
    {
        public List<Item> arms=new List<Item>();
        public int[] capacity;
        public Item[] supplies=new Item[30], relics=new Item[10];
        public Item press, soul;
        public List<Drop> floor=new List<Drop>();
    }

    [Serializable] public sealed class RunState
    {
        public int level=1, coins, nextId=1, nextPlayer=1, trips;
        public bool radio;
        public Dice dice;
        public Store store=new Store();
        public Market market=new Market();
        public List<PlayerRecord> records=new List<PlayerRecord>();
        public Item New(Kind kind,int variant=0,School school=School.Fire)
        {
            var item=new Item{id=nextId++,kind=kind,variant=variant};
            if (kind==Kind.Staff) item.weapon=new WeaponInstance{school=school,rarity=variant};
            return item;
        }
    }
    [Serializable] public sealed class LobbyState
    {
        public int limit=1, port=7777;
        public string title;
    }
    [Serializable] public sealed class SaveGameData
    {
        public const int Version=1;
        public int version=Version;
        public long savedUtc;
        public LobbyState lobby=new LobbyState();
        public RunState run;
    }
    [Serializable] public sealed class Profile
    {
        public string id=Guid.NewGuid().ToString("N"), alias="Искатель";
        public int skins=1;
    }

    [Serializable] public sealed class Machine
    {
        public int operatorId, weaponId, chance, hits, quote;
        public float time;
        public bool success;
        [JsonIgnore] public bool Used => operatorId>0;
    }
    [Serializable] public sealed class Travel
    {
        public Passage stage;
        public float time, duration, progress;
        public int operatorId;
        public bool returning, failure;
        public long started;
        [JsonIgnore] public float Fraction => duration>0 ? Math.Clamp(time/duration,0,1) : 0;
        [JsonIgnore] public float Left => Math.Max(0,duration-time);
        [JsonIgnore] public bool Locked => stage>=Passage.Pull;
        [JsonIgnore] public bool Riding => stage==Passage.Travel && !failure;
        [JsonIgnore] public bool LockMovement => Locked && !Riding;
    }
    [Serializable] public sealed class Target
    {
        public ActionId key;
        public int index;
        public V center;
        public string zone;
        public float distance;
        public bool blocked;
        public Target(ActionId key, int index, V center, float distance, string zone="", bool blocked=false)
        {
            this.key=key; this.index=index; this.center=center; this.distance=distance; this.zone=zone; this.blocked=blocked;
        }
    }

    [Serializable] public sealed class Pulse
    {
        public int seq, actor, number;
        public V origin, end;
        public string name;
        public float strength;
    }
}
