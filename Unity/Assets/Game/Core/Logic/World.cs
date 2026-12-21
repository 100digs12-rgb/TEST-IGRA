using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using static System.MathF;

namespace Abyss.Core
{
    [Serializable] public sealed partial class GameState
    {
        public SaveGameData game;
        public List<PlayerState> players=new List<PlayerState>();
        public double clock;
        public long tick;
        public int serial, revision, levelSerial, cabinet, signal, lastCoins, coinChange;
        public float coinsTime, closetOpen, chestOpen;
        public Machine smith=new Machine(), press=new Machine();
        public Travel lift=new Travel();
        public Machine arcade=new Machine();
        public Item fieldSoul;
        [JsonIgnore] public Item tray { get=>Away?fieldSoul:Run.store.soul; set{if(Away)fieldSoul=value;else Run.store.soul=value;} }
        public List<Drop> loose=new List<Drop>();
        public List<Pulse> cues=new List<Pulse>();
        [JsonIgnore] public RunState Run => game.run;
        [JsonIgnore] public LobbyState Lobby => game.lobby;
        public PlayerState Player(int id)
        {
            foreach(var p in players) if(p.Id==id) return p;
            return null;
        }
        public int Online()
        {
            int n=0;
            foreach(var p in players) if(p.connected) n++;
            return n;
        }
        [JsonIgnore] public bool Available => lift.stage==Passage.Ground && !Away;
        public bool Away;
    }

    public sealed partial class Simulation
    {
        public readonly Rules rules;
        public GameState state {get; private set;}
        public Space map {get; private set;}
        public RunState Run => state.Run;
        public Layout Layout => rules.layout;
        public bool Away => state.Away;
        public List<PlayerState> Players => state.players;
        public Travel Lift => state.lift;
        public Store Store => Run.store;
        public Market Shop => Run.market;
        public List<Drop> Drops => Away?state.loose:Store.floor;
        public event Action<SaveGameData> Checkpoint;
        public Func<SaveGameData,bool> Commit;
        public event Action<PlayerState> CollectionChanged;
        public event Action<int> LocationChanged;
        double remainder;
        bool dirty;
        long retryAfter;
        readonly Space home;
        public Action<Pulse> Sound;
        public Simulation(Rules table,bool developer=false)
        {
            practice=developer;
            rules=table;
            map=home=new Space(rules);
        }
        public void New(string label,int limit,int seed,Profile profile,int port=7777)
        {
            var r=rules.player;
            var run=new RunState { coins=rules.test.initialDoubloons, dice=new Dice(seed) };
            run.market.price=(int[])rules.test.potionPrices.Clone();
            run.market.soupPrice=(int[])r.soup.price.Clone();
            run.store.capacity=Enumerable.Repeat(r.locker.slots,4).ToArray();
            var data=new SaveGameData{
                lobby=new LobbyState{title=label,limit=Math.Clamp(limit,1,10),port=Math.Clamp(port,1,65535)},
                run=run };
            Load(data,profile);
            Restock();
            Save();
        }
        public void Load(SaveGameData saved, Profile profile)
        {
            remainder=0;retryAfter=0;map=home;bottles.Clear();fireFlights.Clear();
            state=new GameState{game=saved, lastCoins=saved.run.coins};
            Training();
            if (Join(profile)==null) throw new InvalidOperationException("Не удалось восстановить профиль");
            dirty=false;
        }
        public void Mirror(GameState snapshot)
        {
            int previous=state?.levelSerial??-1;
            state=snapshot;
            if(previous!=snapshot.levelSerial) {
                map=home;
                Reconstruct();
                LocationChanged?.Invoke(snapshot.levelSerial);
            }
            else RefreshObstacles();
        }
        partial void Reconstruct();
        partial void RefreshObstacles();

        public PlayerState Join(Profile profile)
        {
            if (!state.Available || state.Online()>=state.Lobby.limit || profile==null ||
                string.IsNullOrEmpty(profile.id) || Players.Any(p=>p.connected && p.record.profile==profile.id)) return null;
            var data=Run.records.Find(p=>p.profile==profile.id);
            if (data==null)
            {
                data=new PlayerRecord {id=Run.nextPlayer++, profile=profile.id, hp=rules.player.health,
                    stamina=rules.player.stamina.start, team=0};
                data.bag.Add(Run.New(Kind.Staff,-1),rules.player.soup_stack);
                Run.records.Add(data);
            }
            data.name=profile.alias;
            if ((profile.skins & (1<<data.skin))==0) data.skin=0;
            if (ColorTaken(data.team,0)) data.team=Enumerable.Range(0,10).First(i=>!ColorTaken(i,0));
            var p=new PlayerState { record=data, skins=(profile.skins&31)|1, mana=rules.staff.stream.capacity };
            V spawn=V.FromBlender(Layout.start);
            for (int i=0;i<10;i++)
            {
                V q=spawn+new V(i%5*(i%2==0?-.92f:.92f),0,i/5*1.04f);
                if (map.Blocked(q,rules.player.body_m[0],rules.player.body_m[2]) ||
                    Players.Exists(o=>V.Distance(o.p,q)<.76f)) continue;
                spawn=q; break;
            }
            p.Warp(spawn,180-Layout.start[3],Layout.start[4]);
            Players.Add(p); Mark();
            return p;
        }
        public bool ColorTaken(int color,int except) => Players.Exists(p=>p.connected && p.Id!=except &&
            (p.record.team==color||p.pose==Pose.Dress && p.poseArg==color));
        public void Leave(int id)
        {
            var p=state.Player(id);
            if (p==null || !p.connected) return;
            DropBeam(p);Close(p); ReleaseLock(p);
            if(state.cabinet==p.Id)state.cabinet=0;
            if (Away && p.Alive) Die(p);
            p.connected=false; p.input=p.pending=default;
            if (!Away && Lift.stage==Passage.Ground && state.raid==null)
            {
                if(p.Bag.carry!=null)Scatter(p.Bag.Take(),p.p+V.Up,default,p);
                Players.Remove(p);Mark();
            }
        }
        public void Restock()
        {
            var m=Shop; var p=rules.player;
            m.soup=Enumerable.Repeat(p.soup.stock,3).ToArray();
            m.vial=new int[10];
            for(int i=0;i<m.vial.Length;i++) m.vial[i]=Run.dice.Roll(p.potion.names.Length);
            int slot=Run.dice.Roll(100)/p.relic.chance_each;
            m.charm=slot<3?slot:-1;
        }
        public void Mark() { dirty=true;state.revision++; }
        public bool AtRest => !Away && !state.smith.Used && !state.press.Used && !state.arcade.Used && Shop.preparing==null
            && !Players.Exists(p=>p.pose==Pose.Pour || p.pose==Pose.Drink || p.pose==Pose.Dress ||
                p.pose==Pose.Insert || p.pose==Pose.Pierce);
        public bool Save()
        {
            if (!AtRest || state.raid!=null || Lift.stage==Passage.Recall || Lift.stage==Passage.Failed) return false;
            state.game.savedUtc=DateTime.UtcNow.Ticks;
            if(Commit!=null && !Commit(state.game))
            {
                dirty=true;
                retryAfter=Now+Ticks(6);
                return false;
            }
            retryAfter=0;
            Checkpoint?.Invoke(state.game); dirty=false; return true;
        }
        public void Cue(string name,V where,PlayerState source=null,int number=0,V end=default,float strength=1)
        {
            var evt=new Pulse{seq=++state.serial,origin=where,end=end,name=name,number=number,
                actor=source?.Id??0,strength=strength};
            if (state.cues.Count>=40) state.cues.RemoveAt(0);
            state.cues.Add(evt);Sound?.Invoke(evt);
        }
        public bool Command(int player,Intent input)
        {
            var p=state.Player(player);
            if (p==null || !p.connected || !input.Valid()) return false;
            input.down|=p.pending.down;
            input.wheel=Math.Clamp(input.wheel+p.pending.wheel,-12,12);
            if (p.pending.choice!=Choice.None) {
                input.choice=p.pending.choice; input.arg=p.pending.arg; input.arg2=p.pending.arg2; input.item=p.pending.item;
            }
            p.pending=input;
            return true;
        }
        public void Advance(double seconds)
        {
            if (seconds<0 || !double.IsFinite(seconds)) return;
            remainder+=seconds;
            double step=1.0/rules.player.step_hz;
            while (remainder+1e-10>=step) { Tick((float)step); remainder-=step; }
        }
        static float Dec(float t,float dt) => t>dt+.000004f ? t-dt : 0;
        static float To(float from,float to,float step) => from+Math.Clamp(to-from,-step,step);
        void Tick(float dt)
        {
            state.clock=(double)++state.tick/rules.player.step_hz;
            ExpireBeast();
            BattleClock();
            LandFire();
            state.coinsTime=Dec(state.coinsTime,dt);
            foreach (var p in Players)
            {
                if(p.liftHold<=0)p.holdTicks=0;
                p.input=p.pending;
                p.pending.ClearEdges();
                p.noticeTime=Dec(p.noticeTime,dt);
                p.balanceTime=Dec(p.balanceTime,dt);
                p.itemTime=Dec(p.itemTime,dt);
                p.hurt=Dec(p.hurt,dt); p.stun=Dec(p.stun,dt);
                p.voiceTimer=Dec(p.voiceTimer,dt);
                p.attackCooldown=Dec(p.attackCooldown,dt);
                p.panelDelay=Dec(p.panelDelay,dt);
                if (!p.Alive || !p.connected) {
                    if(p.pose==Pose.Dead) p.poseTime=Min(p.duration,p.poseTime+dt);
                    continue;
                }
                double accrued=p.record.charge+(double)p.combo/(rules.player.step_hz*rules.player.charge_s);
                p.record.charge=accrued>1-1e-10?1:accrued;
                p.comboTime=Dec(p.comboTime,dt);
                if (p.comboTime<.00005f) {p.combo=1;p.comboTime=0;}
                p.front=p.input.Hold(Buttons.Front);
                p.radio=Run.radio && p.input.Hold(Buttons.Radio);
                p.speaking=p.voiceTimer>0;
                if (p.panel==Panel.None && !Lift.LockMovement)
                {
                    p.yaw=p.Seated ? p.seatYaw+Math.Clamp(V.Wrap(p.input.yaw-p.seatYaw),-rules.player.sit_limit_deg,rules.player.sit_limit_deg) : V.Wrap(p.input.yaw);
                    p.pitch=Math.Clamp(p.input.pitch,-81,82);
                }
                FlameControl(p);
                Control(p,dt);
                if (!p.Alive) continue;
                Move(p,dt);
                AdvanceAction(p,dt);
                if(practice && Testing)ApplyTestOptions(p);
            }
            CollidePlayers();
            MoveDrops(dt);
            if (!Away) Operate(dt);
            else ArcadeFrame(dt);
            Combat(dt);
            Expedition(dt);
            Transit(dt);
            if (dirty && Now>=retryAfter && AtRest && Lift.stage==Passage.Ground && state.raid==null) Save();
        }
        partial void Control(PlayerState p,float dt);
        partial void AdvanceAction(PlayerState p,float dt);
        partial void MoveDrops(float dt);
        partial void Operate(float dt);
        partial void Combat(float dt);
        partial void Expedition(float dt);
        partial void Transit(float dt);
        partial void ReleaseLock(PlayerState p);
        partial void Noise(V where,float distance,int source);
        partial void OnDeath(PlayerState p);
        public void Close(PlayerState p)
        {
            if (state.cabinet==p.Id && p.pose!=Pose.Dress) state.cabinet=0;
            p.panel=Panel.None; p.panelItem=0; p.panelDelay=0;
        }
        public void Die(PlayerState p)
        {
            if (p.pose==Pose.Dead) return;
            p.record.hp=0; p.liftHold=0; p.seat=-1; p.stun=0;
            p.Begin(Pose.Dead,1); Close(p); ReleaseLock(p);
            Cue("death",p.p,p);
            OnDeath(p);
        }
        public bool Hurt(PlayerState p,double amount,float stun=0,V shove=default)
        {
            if(!p.Alive || amount<=0 || Lift.stage==Passage.Travel || Invulnerable) return false;
            amount=Math.Min(amount,p.record.hp);
            p.record.hp-=amount;
            p.hurt=.48f;
            CountWound(p,amount);
            Cue("hurt",p.p,p,(int)Math.Ceiling(amount));
            if (p.record.hp<=1e-9) { Die(p); return true; }
            if (stun>0 || shove.Sqr>0)
            {
                ReleaseLock(p); p.liftHold=0;
                p.stun=Max(p.stun,stun); p.knock=shove;
                if (p.pose==Pose.Summon || p.pose==Pose.Shoot || p.pose==Pose.Ultimate || p.pose==Pose.Pour || p.pose==Pose.Drink)
                    p.Begin(Pose.Idle,0);
            }
            return false;
        }
        partial void CountWound(PlayerState p,double amount);
        public double Heal(PlayerState p,double amount,PlayerState source=null)
        {
            if (!p.Alive) return 0;
            double delta=Math.Min(Math.Max(0,amount),Math.Max(0,p.MaxHP(rules)-p.record.hp));
            if (delta<=0) return 0;
            p.record.hp+=delta;
            CountSupport(p,source,delta);
            Cue("heal",p.p+V.Up,p,(int)Math.Ceiling(delta));
            return delta;
        }
        partial void CountSupport(PlayerState target,PlayerState source,double amount);
    }
}
