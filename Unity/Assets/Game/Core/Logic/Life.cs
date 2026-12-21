using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public V ArcadeRoot => Away?Plan.arcadeAt:Layout.At("Arcade");
        public float ArcadeAngle => Away?Plan.arcadeSide*90:-Layout.zones["Arcade"][3];
        public V ArcadePoint(float x,float y,float z) => ArcadeRoot+new V(x,y,z).Turn(ArcadeAngle);
        public V ReviveSpot(int except)
        {
            for(int j=0;j<4;j++)
                for(int k=0;k<7;k++)
                {
                    float x=(k%2==0?1:-1)*((k+1)/2)*.79f;
                    V point=ArcadePoint(x,0,-1.59f-.81f*j);
                    if(FreePosition(point,except))return point;
                }
            return Away?Plan.cells[Plan.arcade].p:V.FromBlender(Layout.start);
        }
        partial void OnDeath(PlayerState p)
        {
            DropBeam(p);
            if(p.grabbedBy>=0)
                foreach(var e in state.enemies)
                    if(e.captive==p.Id)ReleaseVictim(e);
            p.grabbedBy=-1;p.radio=p.speaking=p.running=false;
            p.combo=1;p.comboTime=0;p.knock=default;p.stun=0;p.motion=0;
            if(state.cabinet==p.Id)state.cabinet=0;
            int order=0;
            void Loose(Item item)
            {
                V v=V.Look(order*137.5f+p.yaw)*(.67f+order%3*.51f)+V.Up*(2.03f+.16f*(order%4));
                var d=Scatter(item,p.p+V.Up*.93f,v,p,p.yaw+order*107);
                if(item.Special)SpecialDrop(p,d);
                order++;
            }
            if(p.Bag.carry!=null)Loose(p.Bag.Take());
            foreach(var slot in p.Bag.slots)while(slot.Count>0)Loose(slot.Pop());
            var soul=Run.New(Kind.Soul,p.Id);
            Scatter(soul,p.p+V.Up*.816f,V.Up*1.54f,null,p.yaw);
            Cue("soul",p.p,p,soul.id);
            Mark();
        }
        void Raise(PlayerState target,double hp)
        {
            target.record.hp=Math.Min(hp,target.MaxHP(rules));
            target.Warp(ReviveSpot(target.Id),V.Wrap(ArcadeAngle+180));
            target.record.stamina=target.MaxEnergy(rules);
            target.exhausted=false;target.tiredTime=0;
            target.missingInBattle=0;
            target.toppled=0;target.prone=0;
            target.itemTime=DrawTime;
            Cue("awake",target.p,target);
            Mark();
        }
        void RecallSouls(bool everyone)
        {
            foreach(var p in Players)
            {
                if(p.Bag.carry?.kind==Kind.Soul)p.Bag.carry=null;
                if(!p.Alive)
                {
                    Raise(p,rules.player.revive.all_dead_hp);
                    if(everyone)p.Tell("Автоматическое воскрешение  ·  1 HP");
                }
            }
            foreach(var r in Run.records)
            {
                if(r.bag.carry?.kind==Kind.Soul)r.bag.carry=null;
                if(r.hp<=0)r.hp=rules.player.revive.all_dead_hp;
            }
            state.tray=null;state.arcade=new Machine();
            Drops.RemoveAll(d=>d.item.kind==Kind.Soul);
        }
        partial void UseArcade(PlayerState p,V where)
        {
            if(state.arcade.Used){p.Tell("Аппарат занят");return;}
            if(state.tray==null)
            {
                if(p.Bag.carry?.kind!=Kind.Soul){p.Tell("Принесите душу погибшего союзника");return;}
                state.tray=p.Bag.Take();
                state.arcade=new Machine{operatorId=p.Id,weaponId=state.tray.id};
                p.Begin(Pose.Insert,Seconds("insert"),-2,state.tray);
                p.destination=ArcadePoint(.23f,1.165f,-.79f);
                Cue("drawer",where,p);
            }
            else
            {
                var target=state.Player(state.tray.variant);
                if(target==null || !target.connected || target.Alive)
                {
                    state.tray=null;
                    p.Tell("Игрок уже покинул команду");
                    Mark();return;
                }
                if(p.Bag.carry!=null){p.Tell("Освободите руки");return;}
                state.arcade=new Machine{operatorId=p.Id,weaponId=state.tray.id,hits=1};
                p.Begin(Pose.Pierce,Seconds("revive"),target.Id);
                p.destination=ArcadePoint(-.25f,1.316f,-.468f);
                Cue("pierce",where,p);
            }
            Mark();
        }
        partial void ArcadeFrame(float dt)
        {
            var a=state.arcade;
            if(!a.Used)return;
            var donor=state.Player(a.operatorId);
            a.time+=dt;
            bool needle=a.hits!=0;
            if(!a.success && needle)
            {
                bool valid=donor!=null && donor.Alive && donor.connected && donor.pose==Pose.Pierce &&
                    donor.stun<=0 && donor.grabbedBy<0 && V.Distance(donor.Eye(rules),donor.destination)<=rules.player.reach_m+.23f;
                if(!valid){state.arcade=new Machine();return;}
                if(a.time+.00001f>=rules.player.events_s.needle)
                {
                    var q=state.Player(state.tray?.variant??-1);
                    if(q!=null && !q.Alive && q.connected && state.tray.id==a.weaponId)
                    {
                        double before=donor.record.hp;
                        var r=rules.player.revive;
                        donor.record.hp=before*(1-Math.Round(r.sacrifice,5));
                        Raise(q,before*Math.Round(r.restore,5));
                        CountRevival(donor,q);
                        q.Tell("Вас воскресил "+donor.record.name);
                        Cue("needle",donor.destination,donor,q.Id);
                        Cue("revive",ArcadeRoot+V.Up,q);
                    }
                    else donor.Tell("Воскрешение отменено");
                    state.tray=null;
                    a.success=true;
                }
            }
            if(a.time+.00002f>=Seconds(needle?"revive":"insert"))
            {
                if(!needle)donor?.Tell("Душа принята  ·  Активируйте иглу");
                state.arcade=new Machine();Mark();
            }
        }
        partial void CountRevival(PlayerState donor,PlayerState target);
    }
}
