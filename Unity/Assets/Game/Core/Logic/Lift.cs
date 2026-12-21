using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public ExpeditionState Raid => state.raid;
        public FloorPlan Plan => state.raid?.plan;
        public bool Power => !Away || Raid?.powered==true;
        public bool LastCall => !Away && Lift.stage==Passage.Countdown && Lift.Left<=Seconds("forge")+.21f;
        public bool Escape => Lift.returning && Lift.stage==Passage.Countdown;
        public int Counter => Lift.stage==Passage.Countdown?(int)Ceiling(Lift.Left-.0001f):0;

        partial void FixedParty(ref int count)
        {
            if(Raid!=null)count=Raid.participants;
        }
        partial void Arena(V point,ref bool inside)
        {
            inside=Away && Plan!=null && Plan.Arena.Contains(point);
        }
        int mappedRevision, mappedChests;
        void MakeSpace()
        {
            if(Away)
            {
                map=Architect.Make(rules,Plan);
                foreach(var c in Raid.boxes)if(!c.Open)c.Block(map);
                mappedChests=Raid.removed;
                mappedRevision=Plan.revision;
            }
            else map=home;
        }
        partial void Reconstruct() => MakeSpace();
        partial void RefreshObstacles()
        {
            if(Away && (mappedRevision!=Plan.revision || mappedChests!=Raid.removed))MakeSpace();
        }
        void Collapse(int index)
        {
            var link=Plan.links[index];
            if(!Plan.CanCollapse(index,Players,Drops,state.enemies))return;
            link.blocked=true;
            Plan.revision++;
            var b=Architect.Rubble(Plan,index);
            map.Add(b.id,b.c,b.size,b.angle);mappedRevision=Plan.revision;
            Cue("rubble",b.c,null,index);
        }
        void StopHold(PlayerState p)
        {
            if(p.liftHold>0)
            {
                Cue("stopHold",Layout.LiftButton,p);
                p.itemTime=DrawTime;
            }
            p.liftHold=0;p.holdTicks=0;
        }
        partial void LiftCommand(PlayerState p,bool valid,float dt)
        {
            var f=rules.factory;
            if(!valid || Lift.stage!=Passage.Ground || !Layout.InCabin(p.p) || !Power || !p.grounded)
            {
                if(valid && !Power && p.input.Press(Buttons.Interact))p.Tell("Нет питания. Найдите игрушку и постамент");
                StopHold(p);return;
            }
            if(p.holdTicks==0)Cue("hold",Layout.LiftButton,p);
            p.liftHold=++p.holdTicks*dt;
            if(p.holdTicks<Ticks(f.liftHold))return;
            foreach(var q in Players)StopHold(q);
            Lift.operatorId=p.Id;Lift.returning=Away;
            SwitchTo(Passage.Announcing,f.countdownIntro[Away?1:0]);
            Cue(Away?"return":"departure",Layout.Gate,p);
        }

        void SwitchTo(Passage stage,float seconds)
        {
            Lift.stage=stage;Lift.started=Now;Lift.time=0;Lift.duration=seconds;
        }
        static void SetView(PlayerState p,float yaw,float pitch)
        {
            p.yaw=yaw;p.pitch=pitch;
            p.pending.yaw=yaw;p.pending.pitch=pitch;
        }
        void Dock()
        {
            if(!Away)RecallSouls(false);
            else foreach(var p in Players)
                if(p.connected && p.Alive && !Layout.InCabin(p.p))Die(p);
            if(!Players.Exists(p=>p.connected && p.Alive)){Fail();return;}
            var berths=Enumerable.Range(0,12).Select(Layout.Berth).ToList();
            bool late=false;
            foreach(var p in Players.OrderBy(q=>Layout.InCabin(q.p)?0:1))
            {
                DropBeam(p);Close(p);ReleaseLock(p);
                if(p.grabbedBy>=0)
                    foreach(var e in state.enemies)if(e.captive==p.Id)ReleaseVictim(e);
                p.seat=-1;p.grabbedBy=-1;p.low=0;p.stun=0;p.liftHold=0;p.knock=default;
                p.velocityY=0;p.handType=0;p.holdTicks=0;
                if(!p.connected || !p.Alive)continue;
                p.from=p.p;p.lastLook=new V(p.yaw,p.pitch,0);
                p.destination=berths.OrderBy(b=>V.Planar(p.p,b)).First();
                berths.Remove(p.destination);
                if(state.Online()==1 && Layout.InCabin(p.p) && p.p.z>=Layout.Gate.z+Radius+.27f)
                    p.destination=p.p.WithY(0);
                if(!Away && !Layout.InCabin(p.p))
                {
                    p.handType=Run.dice.Roll(3)+1;
                    p.Begin(Pose.Pull,rules.test.pullSeconds,p.handType);
                    Cue("ghost",p.p,p,p.handType,p.destination);
                    late=true;
                }
                else p.Begin(Pose.Idle,0);
            }
            state.cabinet=0;
            if(late)SwitchTo(Passage.Pull,rules.test.pullSeconds);
            else CloseGrille();
        }
        void CloseGrille()
        {
            SwitchTo(Passage.Closing,rules.test.doorSeconds);
            foreach(var p in Players)if(p.Alive)
            {
                p.from=p.p;p.lastLook=new V(p.yaw,p.pitch,0);
                p.handType=0;p.Begin(Pose.Idle,0);
            }
            Cue("gate",Layout.Gate);
        }
        void DrawIn()
        {
            foreach(var p in Players)
            {
                if(!p.Alive || !p.connected)continue;
                bool taken=p.handType!=0;
                float t=V.Smooth((Lift.Fraction-(taken?.247f:0))/(taken?.735f:1));
                var loc=V.Lerp(p.from,p.destination,t);
                float y=taken?Sin(t*PI)*(p.handType==2?.09f:.74f):0;
                p.p=loc+V.Up*y;
                if(taken)
                {
                    float yaw=V.Wrap(p.lastLook.x+V.Wrap(180-p.lastLook.x)*t);
                    SetView(p,yaw,p.lastLook.y*(1-t)+9*t);
                }
            }
        }
        void ChangeLevel(bool failure=false)
        {
            bool outgoing=!Away;
            if(outgoing)
            {
                if(!AtRest)return;
                state.disintegrated=0;
                Run.trips++;
                TidyBase();
                Dice before=Run.dice;
                int seed=(int)Run.dice.Next();
                var next=DesignFloor(seed,(int)Run.dice.Next(),out var floor);
                if(!Save())
                {
                    // A storage fault must leave the party at a playable base with all items accounted for.
                    Run.dice=before;Run.trips--;
                    SwitchTo(Passage.Opening,rules.test.doorSeconds);
                    foreach(var q in Players)q.Tell("Не удалось сохранить забег. Проверьте свободное место.",6);
                    return;
                }
                state.raid=next;
                state.Away=true;map=floor;mappedRevision=mappedChests=0;
                state.enemies.Clear();state.spirits.Clear();state.loose.Clear();
                foreach(var p in Players)ClearResult(p);
                Populate();
            }
            else
            {
                if(!failure)PurgeCabin();
                FinishFloor(failure);
                state.Away=false;map=home;
                state.loose.Clear();state.fieldSoul=null;
                Training();
                Restock();
            }
            state.arcade=new Machine();
            Lift.failure=failure;
            state.levelSerial++;
            SwitchTo(Passage.Travel,failure?1.31f:rules.test.liftTravelSeconds);
            foreach(var p in Players)
            {
                p.handType=0;p.ready=false;p.loading=0;
                if(p.Alive)
                {
                    p.p=p.destination;p.apex=0;p.grounded=true;
                    p.Begin(Pose.Idle,0);SetView(p,p.yaw,p.pitch);
                    p.itemTime=0;
                }
            }
            Lift.progress=0;
            Cue(failure?"recallBase":"motor",Layout.Gate,null,outgoing?0:1);
            LocationChanged?.Invoke(state.levelSerial);
        }
        public void ReportLoaded(int player,int serial,float fraction)
        {
            if(serial!=state.levelSerial || Lift.stage!=Passage.Travel || !float.IsFinite(fraction))return;
            var p=state.Player(player);
            if(p==null || !p.connected)return;
            p.loading=Max(p.loading,Math.Clamp(fraction,0,1));
            p.ready=p.loading>=1;
        }
        partial void Populate();
        partial void FinishFloor(bool failure);
        partial void Settled();
        void ClearResult(PlayerState p)
        {
            p.raidSeals=p.revivals=p.delivered=p.reward=0;
            p.dealt=p.helped=p.recovered=p.missingInBattle=p.merit=p.share=0;
            p.prone=0;p.toppled=0;
            p.helpedOnce=Array.Empty<int>();p.guaranteed=false;p.seenRoom=-1;
        }
        void Arrive()
        {
            SwitchTo(Passage.Opening,rules.test.doorSeconds);
            if(!Away)
            {
                if(!Lift.failure)
                {
                    Run.level++;
                    Coins(Raid.coins);
                }
                else
                {
                    int penalty=(int)Math.Round(Run.coins*rules.factory.failurePenalty,MidpointRounding.AwayFromZero);
                    Coins(-penalty);
                }
                foreach(var p in Players)
                {
                    if(!Lift.failure)p.record.seals=(int)Math.Min(int.MaxValue,(long)p.record.seals+p.raidSeals);
                    if(p.Bag.carry!=null)p.Bag.carry=null;
                    if(!p.Alive)
                    {
                        p.record.hp=rules.player.revive.all_dead_hp;
                        p.Warp(ReviveSpot(p.Id),180);
                        Cue("returnLife",p.p,p);
                        p.Tell(Lift.failure?"Вылазка провалена  ·  1 HP":"Возвращение  ·  1 HP",4);
                    }
                    else if(!Lift.failure)
                    {
                        Heal(p,p.MaxHP(rules)*rules.factory.returnHeal);
                        Cue("safe",p.p,p);
                        p.Tell($"Вылазка завершена   ·   +{Raid.coins} дубл.   ·   +{p.raidSeals} печ.",4);
                    }
                    ClearResult(p);
                }
                Players.RemoveAll(p=>!p.connected);
                state.raid=null;Mark();Save();
            }
            Cue(Lift.failure?"home":"landLift",Layout.Gate,null,Away?1:0);
            Settled();
        }

        void Fail()
        {
            if(Lift.stage==Passage.Failed || Lift.stage==Passage.Travel || !Away)return;
            Lift.returning=true;Lift.failure=true;
            SwitchTo(Passage.Failed,2.38f);
            Cue("failure",Layout.Gate);
        }
        partial void Transit(float dt)
        {
            if(Lift.started==Now)return;
            Lift.time=Min(Lift.duration,(Now-Lift.started)*dt);
            bool done=Now-Lift.started>=Ticks(Lift.duration);
            if(Lift.stage!=Passage.Travel && Lift.stage!=Passage.Recall && Lift.stage!=Passage.Failed &&
               !Players.Exists(p=>p.Alive && p.connected))
            {
                if(Away){Fail();return;}
                if(Lift.stage==Passage.Ground)
                {
                    SwitchTo(Passage.Recall,Seconds("auto"));
                    Cue("auto",Layout.At("Arcade"));return;
                }
            }
            switch(Lift.stage)
            {
                case Passage.Announcing:
                    if(!done)return;
                    SwitchTo(Passage.Countdown,rules.factory.countdown);
                    if(Away){Cue("rush",Layout.Gate);Retreat();}
                    break;
                case Passage.Countdown:
                    if(done)Dock();
                    break;
                case Passage.Pull:
                    DrawIn();
                    if(done)CloseGrille();
                    break;
                case Passage.Closing:
                    DrawIn();
                    if(done)ChangeLevel();
                    break;
                case Passage.Travel:
                    float min=1;
                    foreach(var p in Players)if(p.connected)min=Min(min,p.loading);
                    float target=Min(min,Lift.Fraction);
                    Lift.progress=Min(target,Lift.progress+dt*2.7f);
                    if(done && min>=1 && Lift.progress>=1)Arrive();
                    break;
                case Passage.Opening:
                    if(done)
                    {
                        state.lift=new Travel();state.lift.started=Now;
                    }
                    break;
                case Passage.Failed:
                    if(done)ChangeLevel(true);
                    break;
                case Passage.Recall:
                    if(done){RecallSouls(true);state.lift=new Travel();Mark();}
                    break;
            }
        }
    }
}
