using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        ExpeditionState DesignFloor(int seed,int inhabitants,out Space space)
        {
            int party=state.Online();
            var draw=new Dice(inhabitants);
            int total=Loot.Count(Field,ref draw,party);
            ExpeditionState next=null;
            var group=new int[party];
            int roster=0;
            foreach(var p in Players)if(p.connected)group[roster++]=p.Id;
            bool Fits(FloorPlan f,Space scene)
            {
                next=new ExpeditionState{plan=f,participants=party,level=Run.level,left=Now,dice=draw,roster=group};
                if(!Loot.Furnish(next,scene,Field,total))return false;
                var nav=new Walkways(scene,f,Layout);
                if(!nav.Covers(f))return false;
                foreach(var c in next.boxes)if(!nav.Project(c.p+c.Front*1.35f,.655f,out _))return false;
                Routes=nav;
                return true;
            }
            Architect.Generate(rules,seed,out space,finalCheck:Fits);
            return next;
        }
        public Treasure Vault(int id) => Away && id>=0 && id<Raid.boxes.Count?Raid.boxes[id]:null;
        partial void ChestFocus(PlayerState p,ref Focus focus)
        {
            foreach(var c in Raid.boxes)
            {
                if(c.Open || V.Planar(p.p,c.p)>Field.startLockRange+.0001f || Abs(p.p.y-c.p.y)>1.45f)continue;
                bool taken=c.owner!=0 && c.owner!=p.Id;
                focus.Test(ActionId.Treasure,c.id,c.p+V.Up*.687f,.75f,c.Volume,0,3,taken);
                focus.Test(ActionId.Treasure,c.id,c.Clasp,.441f,c.Volume,-.02f,3,taken);
            }
        }
        partial void OpenLock(PlayerState p,int chest)
        {
            var c=Vault(chest);
            if(c==null || c.Open || p.lockId>=0 || p.grabbedBy>=0)return;
            if(c.owner!=0){p.Tell("Занято",.91f);return;}
            if(V.Planar(p.p,c.p)>Field.startLockRange+.0001f)return;
            p.lockId=c.id;
            c.owner=p.Id;c.begin=Now;c.release=c.miss=c.press=0;
            c.arc=Raid.dice.Range(16,357);
            c.audible=Now;
            Cue("lockIn",c.Clasp,p,c.id);
        }
        partial void ReleaseLock(PlayerState p)
        {
            var c=Vault(p.lockId);
            p.lockId=-1;
            if(c==null || c.owner!=p.Id)return;
            c.owner=0;c.begin=c.press=c.miss=0;
            if(c.freed>0 && !c.Open)c.release=Now+Ticks(Field.latchDelay+Field.latchPeriod);
        }
        partial void WorkLock(PlayerState p,float dt)
        {
            var c=Vault(p.lockId);
            if(c==null || c.Open || c.owner!=p.Id || V.Planar(p.p,c.p)>Field.breakLockRange+.0001f)
            {
                ReleaseLock(p);return;
            }
            if(!p.input.Press(Buttons.Interact) || c.miss!=0 && Now-c.miss<Ticks(Field.lockRest))return;
            if(c.OnArc(rules,Now))
            {
                c.freed++;c.press=Now;
                Cue("unlatch",c.Clasp,p,c.freed);
                if(c.freed>=c.Need(rules))
                {
                    Award(p,c);return;
                }
            }
            else
            {
                c.miss=Now;
                Cue("clang",c.p,p,c.id);
                Noise(c.p,rules.test.hearing[5],p.Id);
            }
            c.arc=V.Wrap(c.arc+Raid.dice.Range(68,292));
            if(c.arc<0)c.arc+=360;
        }

        void Award(PlayerState p,Treasure c)
        {
            if(c.Open)return;
            int roll=Loot.Select(Field.loot,Raid.dice.Roll(1000));
            c.opener=p.Id;c.opened=Now;
            switch(roll)
            {
                case 0:
                    c.result=Prize.Staff;
                    c.staff=Run.New(Kind.Staff,c.rarity,(School)Raid.dice.Roll(5));
                    break;
                case 1:
                case 2:
                    c.result=roll==1?Prize.Payout:Prize.Jackpot;
                    c.coins=Credit(c.rarity)*(roll==1?1:5);
                    break;
                case 7:c.result=Prize.Trick;break;
                default:
                    c.result=Prize.Skin;
                    c.skin=roll-2;
                    if((p.skins & (1<<c.skin))!=0)c.coins=Field.skinRefund[c.skin-1];
                    else
                    {
                        p.skins|=1<<c.skin;
                        CollectionChanged?.Invoke(p);
                    }
                    break;
            }
            Raid.coins+=c.coins;
            ReleaseLock(p);
            Cue("coffer",c.p,p,c.id);
            // Rebuilding only on a removed volume or rubble keeps host and remote collision in sync.
            Raid.removed++;
            MakeSpace();
            navigationRevision=-1;
        }

        void Deliver(Treasure c)
        {
            if(c.paid)return;
            c.paid=true;
            var p=state.Player(c.opener);
            if(c.staff!=null)
            {
                Scatter(c.staff,c.p+V.Up*.976f,V.Up*3.48f+c.Front*1.694f,null,c.yaw);
                p?.Tell(c.staff.Name(rules)+"   ·   Заберите оружие",3.1f);
            }
            else if(c.skin!=0)
            {
                var title=rules.player.locked[c.skin-1];
                p?.Tell(c.coins==0?"Новый облик   ·   "+title:title+"   ·   Дубликат   +"+c.coins+" дубл.",4.1f);
            }
            else if(c.coins>0)
                p?.Tell((c.result==Prize.Jackpot?"Джекпот!    ":"")+"+"+c.coins+" дубл. в добычу",3.1f);
            Cue(c.result switch {Prize.Staff=>"prize",Prize.Payout=>"doubloons",Prize.Jackpot=>"lottery",
                Prize.Skin=>c.coins>0?"doubloons":"outfit",_=>"confetti"},c.p+V.Up*.83f,p,c.id,default,c.coins);
        }
        partial void UpdateTreasure(float dt)
        {
            foreach(var c in Raid.boxes)
            {
                if(c.Open)
                {
                    if(!c.paid && Now-c.opened>=Ticks(rules.test.prizeSeconds))Deliver(c);
                    if(!c.bit && c.result==Prize.Trick && Now-c.opened>=Ticks(rules.test.biteSeconds))
                    {
                        c.bit=true;
                        var p=state.Player(c.opener);
                        Cue("snap",c.p,p,c.id,p?.p??c.p);
                        if(p!=null && p.Alive && p.connected)
                            Hurt(p,p.MaxHP(rules)*Math.Round(Field.biteFraction,5));
                    }
                }
                else if(c.owner!=0)
                {
                    var p=state.Player(c.owner);
                    if(p==null || !p.connected || !p.Alive || p.lockId!=c.id || p.grabbedBy>=0 ||
                        V.Planar(p.p,c.p)>Field.breakLockRange+.0001f)
                    {
                        if(p!=null && p.lockId==c.id)ReleaseLock(p);
                        else {c.owner=0;c.release=Now+Ticks(Field.latchDelay+Field.latchPeriod);}
                    }
                    else if(c.audible<=Now)
                    {
                        Noise(c.p,rules.test.hearing[4],p.Id);
                        Cue("lockTick",c.Clasp,p,c.id);
                        c.audible=Now+Ticks(.493f);
                    }
                }
                else if(c.release!=0 && Now>=c.release && c.freed>0)
                {
                    c.freed--;
                    c.release=c.freed==0?0:Now+Ticks(Field.latchPeriod);
                    Cue("latch",c.Clasp,null,c.id);
                }
            }
        }
    }
}
