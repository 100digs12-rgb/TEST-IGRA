using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public float Seconds(string action)=>rules.player.durations_s[action];
        public int StackSize=>rules.player.soup_stack;
        public float DrawTime=>rules.test.switchSeconds;
        public PlayerState Recipient(PlayerState p)
        {
            V eye=p.Eye(rules);
            PlayerState best=null;
            float closest=2f;
            foreach(var q in Players)
            {
                if(q==p || !q.connected || !q.Alive) continue;
                V target=q.Eye(rules);
                V delta=target-eye;
                float z=V.Dot(p.Look,delta);
                if(delta.Length>rules.test.pourDistance || z<.1f || !map.Visible(eye,target)) continue;
                float miss=(p.Look*z-delta).Length;
                if(miss<.39f && miss<closest) {best=q;closest=miss;}
            }
            return best;
        }

        // Only the simulation chooses an object. Both the prompt and the host use this same query.
        struct Focus
        {
            readonly Simulation sim;
            readonly V from,dir;
            readonly float limit;
            public Target best;
            float score;
            public Focus(Simulation sim,PlayerState p)
            {
                this.sim=sim;from=p.Eye(sim.rules);dir=p.Look;best=null;
                limit=sim.rules.player.reach_m;score=float.PositiveInfinity;
            }
            public void Test(ActionId key,int number,V point,float radius,string zone="",float priority=0,
                float max=0,bool blocked=false,string other=null)
            {
                V delta=point-from;
                float reach=max>0?max:limit;
                if(delta.Sqr>reach*reach)return;
                float z=V.Dot(dir,delta);
                if(z<=0)return;
                float miss=(delta-dir*z).Length;
                if(miss>radius) return;
                float weight=miss/radius+.187f*z+priority;
                if(weight>=score || !sim.map.Visible(from,point,zone,other))return;
                best=new Target(key,number,point,delta.Length,zone,blocked);
                score=weight;
            }
        }
        public Target Aim(PlayerState p)
        {
            if(p==null || !p.Controlled || p.panel!=Panel.None || Lift.Locked || p.grabbedBy>=0)return null;
            if(p.Seated)return new Target(ActionId.Seat,p.seat,p.p,0);
            var focus=new Focus(this,p);
            if(p.Bag.carry==null)
            {
                foreach(var d in Drops)
                {
                    if(d.grabber!=0 || d.wait>0 && d.source==p.Id)continue;
                    float r=d.item.kind==Kind.Toy ? (d.resting?.43f:rules.test.catchRadius):d.item.Staff?.42f:.27f;
                    focus.Test(ActionId.Pickup,d.item.id,d.p,r,priority:-.16f);
                }
            }
            if(Layout.InCabin(p.p) && p.Bag.carry?.kind!=Kind.Toy)
                focus.Test(ActionId.Lift,0,Layout.LiftButton,.29f,"Lift",-.11f);
            if(Away) FieldFocus(p,ref focus);
            else HomeFocus(p,ref focus);
            return focus.best;
        }
        partial void FieldFocus(PlayerState p,ref Focus focus);
        partial void HomeFocus(PlayerState p,ref Focus f);
        partial void Station(PlayerState p,Target t);
        partial void FieldAction(PlayerState p,Target target);
        partial void MenuChoice(PlayerState p,Intent i);
        partial void StandUp(PlayerState p);
        partial void LiftCommand(PlayerState p,bool valid,float dt);
        partial void WorkLock(PlayerState p,float dt);
        partial void TrySpell(PlayerState p,bool ultimate);
        partial void SpellFrame(PlayerState p,float before,float dt);
        partial void StationFrame(PlayerState p,float before,float dt);

        partial void Control(PlayerState p,float dt)
        {
            Intent i=p.input;
            bool pressing=i.Press(Buttons.Interact);
            bool usingItem=i.Press(Buttons.Fire|Buttons.Use) || i.Hold(Buttons.Fire) && !p.releaseFire && p.Held?.Staff==true;
            bool move=i.strafe!=0 || i.forward!=0 || i.Press(Buttons.Jump);
            bool act=pressing || usingItem || i.Press(Buttons.Drop|Buttons.Slot1|Buttons.Slot2|Buttons.Slot3);
            if(!p.Controlled || Lift.LockMovement){p.liftHold=0;return;}
            if(p.liftHold>0 && (!i.Hold(Buttons.Interact) || move || usingItem || p.grabbedBy>=0))StopHold(p);
            if(p.panel!=Panel.None)
            {
                if(i.choice==Choice.Close)Close(p);
                else if(i.choice!=Choice.None && p.panelDelay<=0)MenuChoice(p,i);
                return;
            }
            if(p.Emoting && (act||move))p.Begin(Pose.Idle,0);
            if(p.Busy)return;
            if(p.Seated && (pressing||move)) {StandUp(p);return;}
            if(i.choice==Choice.Gesture && !move && !act && i.arg>=0 && i.arg<4 && p.grounded && p.grabbedBy<0 && p.lockId<0 && p.Bag.carry==null)
            {
                p.Begin((Pose)((int)Pose.Wave+i.arg),i.arg==2?2.45f:1.75f,i.arg);
                Cue("emote",p.p,p,i.arg);
                return;
            }
            if(p.Seated || Lift.Riding)return;
            if(p.lockId>=0)
            {
                if(usingItem || i.Press(Buttons.Drop)) ReleaseLock(p);
                else { WorkLock(p,dt); return; }
            }
            if(p.grabbedBy>=0)
            {
                if(i.Press(Buttons.Drop) && p.Held?.Special==true) Toss(p);
                else if(usingItem && p.Held?.Staff==true) TrySpell(p,i.Press(Buttons.Use));
                return;
            }
            if(i.Press(Buttons.Drop) && p.Held!=null){p.liftHold=0;Toss(p);return;}
            if(p.Bag.carry==null)
            {
                int slot=i.Press(Buttons.Slot1)?0:i.Press(Buttons.Slot2)?1:i.Press(Buttons.Slot3)?2:-1;
                if(slot>=0 && slot!=p.Bag.active)
                {
                    p.Bag.active=slot;p.itemTime=DrawTime;
                    Cue("equip",p.p,p);Mark();
                }
            }
            Target hit=pressing || i.Hold(Buttons.Interact) ? Aim(p):null;
            bool lift=hit?.key==ActionId.Lift && i.Hold(Buttons.Interact);
            if(move || usingItem)lift=false;
            if(lift || p.liftHold>0) LiftCommand(p,lift,dt);
            if(lift)return;
            if(pressing && hit!=null)
            {
                if(hit.key==ActionId.Pickup) PickUp(p,hit.index);
                else if(hit.key!=ActionId.Lift)
                {
                    if(Away) FieldAction(p,hit);
                    else Station(p,hit);
                }
                return;
            }
            var item=p.Held;
            if(i.Press(Buttons.Use) && StartBeam(p))return;
            if(!usingItem || item==null)return;
            switch(item.kind)
            {
                case Kind.Staff: TrySpell(p,i.Press(Buttons.Use));break;
                case Kind.Soup:
                    if(!i.Press(Buttons.Fire))return;
                    p.Begin(Pose.Drink,Seconds("drink"),0,item);
                    Cue("drink",p.p,p,item.variant);
                    break;
                case Kind.Potion:
                    var target=i.Press(Buttons.Use)?Recipient(p):p;
                    if(target==null) { p.Tell("Наведитесь на голову союзника вблизи");return; }
                    if(!CanUpgrade(target,item.variant)){p.Tell("Предел улучшения уже достигнут");return;}
                    p.Begin(Pose.Pour,Seconds("pour"),target.Id,item);
                    p.aimTarget=HeadTop(target);
                    Cue("uncork",p.p,p,item.variant);
                    break;
                case Kind.Toy:
                case Kind.Soul:
                    if(i.Press(Buttons.Fire))Toss(p);
                    break;
            }
        }

        public V HeadTop(PlayerState p) => p.Eye(rules)+V.Up*(rules.player.body_m[0]-rules.player.body_m[3]+.025f);
        public bool CanUpgrade(PlayerState p,int variant) => p.record.upgrades[variant]<rules.player.potion.cap[variant];
        void Pour(PlayerState p,float prev)
        {
            var q=state.Player(p.poseArg);
            if(q!=null && q.connected && q.Alive && V.Distance(p.Eye(rules),q.Eye(rules))<=rules.test.pourDistance+.22f &&
               map.Visible(p.Eye(rules),q.Eye(rules)))p.aimTarget=HeadTop(q);
            if(prev<.216f && p.poseTime>=.216f)
                Cue("cork",p.Eye(rules)+V.Look(p.yaw)*.46f,p,0,new V(-1.3f,2.38f,1).Turn(p.yaw));
            if(prev<.58f && p.poseTime>=.58f)Cue("splash",p.aimTarget,p);
            if(prev<1.265f && p.poseTime>=1.265f)DiscardFlask(p);
            if(p.committed)return;
            if(q==null||!q.Alive||!q.connected || !CanUpgrade(q,p.visual.variant)
               || V.Distance(p.Eye(rules),q.Eye(rules))>rules.test.pourDistance+.22f || !map.Visible(p.Eye(rules),q.Eye(rules)))
            {
                p.Tell("Не удалось применить зелье");
                p.Begin(Pose.Idle,0);
                return;
            }
            if(p.poseTime<rules.test.pourApplySeconds || p.Held?.id!=p.visual.id)return;
            int k=p.Bag.Take().variant;
            q.record.upgrades[k]++;
            if(k==0)q.record.stamina=Min(q.MaxEnergy(rules),q.record.stamina+rules.player.potion.gain[0]);
            if(k==1)q.record.hp=Math.Min(q.MaxHP(rules),q.record.hp+rules.player.potion.gain[1]);
            q.Tell(rules.player.potion.names[k]+"  +1");
            if(p!=q)p.Tell("Улучшение получает "+q.record.name);
            p.committed=true;Mark();
            Cue("upgrade",p.aimTarget,q,k);
        }

        partial void AdvanceAction(PlayerState p,float dt)
        {
            if(p.pose==Pose.Idle || p.pose==Pose.Dead) return;
            Pose action=p.pose;
            float prev=p.poseTime;
            p.poseTime+=dt;
            bool done=p.poseTime+.00002f>=p.duration;
            if(p.pose==Pose.Tether){BeamFrame(p);return;}
            if(p.CastingFlame)
            {
                if(done)FlameFrame(p);
                return;
            }
            switch(action)
            {
                case Pose.Pour:
                    Pour(p,prev);
                    break;
                case Pose.Drink:
                    if(done && p.visual!=null && p.Held?.id==p.visual.id)
                    {
                        var meal=p.Bag.Take();
                        Heal(p,rules.player.soup.heal[meal.variant],p);
                        Cue("gulp",p.Eye(rules),p,meal.variant);
                        p.Begin(Pose.Toss,rules.test.tossSeconds,1,meal);
                        Mark();
                    }
                    break;
                case Pose.Shoot:
                case Pose.Summon:
                case Pose.Ultimate:
                    SpellFrame(p,prev,dt);break;
                default:
                    StationFrame(p,prev,dt);break;
            }
            if(!done || p.pose!=action)return;
            if(action==Pose.Toss || action==Pose.Pour || p.Emoting || action==Pose.Stand)
                p.itemTime=DrawTime;
            p.Begin(Pose.Idle,0);
        }
    }
}
