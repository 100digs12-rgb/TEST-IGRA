using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    public sealed partial class Wire
    {
        void State(GameState w,int after)
        {
            Field(ref w.tick);Field(ref w.clock);Field(ref w.serial);Field(ref w.revision);Field(ref w.levelSerial);
            Field(ref w.cabinet);Field(ref w.signal);Field(ref w.lastCoins);Field(ref w.coinChange);
            Field(ref w.coinsTime);Field(ref w.closetOpen);Field(ref w.chestOpen);Field(ref w.disintegrated);
            Field(ref w.Away);
            Check(w.tick>=0 && w.levelSerial>=0);
            Service(w.smith);Service(w.press);Service(w.arcade);Car(w.lift);
            Thing(ref w.fieldSoul);
            Many(w.loose,4096,Loose);
            Field(ref w.Lobby.limit);Field(ref w.Lobby.port);String(ref w.Lobby.title,40);
            Check(w.Lobby.limit>=1 && w.Lobby.limit<=10 && w.Lobby.port>0 && w.Lobby.port<65536);
            var run=w.Run;
            Field(ref run.level);Field(ref run.coins);Field(ref run.radio);Field(ref run.trips);
            Check(run.coins>=0 && run.level>=1);
            Supplies(run.store);Stalls(run.market);
            Many(w.players,10,Person);
            Check(w.players.Count>0 && w.players.Count<=w.Lobby.limit);
            // Profiles, offline users and the host random stream never leave the host.
            if(read)
            {
                foreach(var p in w.players)
                {
                    foreach(var q in run.records)Check(p.Id!=q.id);
                    run.records.Add(p.record);
                }
            }
            if(Exists(w.raid!=null))
            {
                if(read)w.raid=new ExpeditionState();
                Mission(w.raid);
            }
            Check(!w.Away || w.raid!=null);
            Many(w.enemies,51,Monster);
            Many(w.spirits,256,SpiritState);
            int start=0;
            if(!read)while(start<w.cues.Count && w.cues[start].seq<=after)start++;
            int size=Count(w.cues.Count-start,40);
            for(int i=0;i<size;i++)
            {
                if(read)w.cues.Add(new Pulse());
                var cue=w.cues[start+i];
                Field(ref cue.seq);Field(ref cue.actor);Field(ref cue.number);
                Field(ref cue.origin);Field(ref cue.end);String(ref cue.name,48);Field(ref cue.strength);
                Check(!string.IsNullOrEmpty(cue.name));
            }
        }
        void Service(Machine m)
        {
            Field(ref m.operatorId);Field(ref m.weaponId);Field(ref m.chance);Field(ref m.hits);
            Field(ref m.quote);Field(ref m.time);Field(ref m.success);
        }
        void Car(Travel t)
        {
            byte mode=Tag((byte)t.stage,(byte)Passage.Recall);
            if(read)t.stage=(Passage)mode;
            Field(ref t.time);Field(ref t.duration);Field(ref t.progress);
            Field(ref t.operatorId);Field(ref t.returning);Field(ref t.failure);Field(ref t.started);
        }
        void Thing(ref Item item)
        {
            if(!Exists(item!=null))return;
            if(read)item=new Item();
            Equipment(item);
        }
        void Equipment(Item it)
        {
            var k=Tag((byte)it.kind,(byte)Kind.Toy);
            if(read)it.kind=(Kind)k;
            Field(ref it.id);Field(ref it.variant);
            Check(it.id>0);
            if(it.Staff)
            {
                if(read)it.weapon=new WeaponInstance{rarity=it.variant};
                var w=it.weapon;
                byte school=Tag((byte)w.school,(byte)School.Heal);
                if(read)w.school=(School)school;
                Field(ref w.level);
                Check(w.rarity>=-1 && w.rarity<4 && w.level>=1 && w.level<=30);
            }
            else Check(it.variant>=0 && (it.kind==Kind.Soul || it.variant<(it.kind==Kind.Potion?5:3)));
        }
        void Loose(Drop d)
        {
            if(read)d.item=new Item();
            Equipment(d.item);Field(ref d.found);Field(ref d.p);Field(ref d.velocity);
            Field(ref d.wait);Field(ref d.yaw);Field(ref d.source);Field(ref d.resting);
            Field(ref d.axis);Field(ref d.ahead);Field(ref d.spin);Field(ref d.grabber);
            Check(d.grabber>=0 && d.axis.Sqr<1.01f && d.ahead.Sqr<1.01f);
        }
        void Stalls(Market m)
        {
            Fixed(ref m.soup,3);Fixed(ref m.soupPrice,3);Fixed(ref m.vial,10);Fixed(ref m.price,5);
            Field(ref m.charm);Thing(ref m.preparing);
            Field(ref m.mealIndex);Field(ref m.owner);Field(ref m.reaction);
            Field(ref m.service);Field(ref m.reacting);
            foreach(int i in m.vial)Check(i>=-1 && i<5);
            Check(m.charm>=-1 && m.charm<=2 && m.mealIndex>=0 && m.mealIndex<9);
            for(int i=0;i<9;i++)Thing(ref m.ready[i]);
        }
        void Supplies(Store s)
        {
            Many(s.arms,4096,Equipment);
            Fixed(ref s.capacity,4);
            for(int i=0;i<30;i++)Thing(ref s.supplies[i]);
            for(int i=0;i<10;i++)Thing(ref s.relics[i]);
            Thing(ref s.press);Thing(ref s.soul);
            Many(s.floor,4096,Loose);
        }
        void Person(PlayerState p)
        {
            var rec=p.record;
            Field(ref rec.id);Field(ref rec.skin);Field(ref rec.team);Field(ref rec.seals);
            String(ref rec.name,24);Fixed(ref rec.upgrades,5);
            Field(ref rec.hp);Field(ref rec.stamina);Field(ref rec.charge);
            Field(ref p.mana);Field(ref p.beamDistance);
            var bag=rec.bag;
            Field(ref bag.active);Thing(ref bag.carry);
            foreach(var slot in bag.slots)Many(slot.items,5,Equipment);
            Check(rec.id>0 && rec.skin>=0 && rec.skin<5 && rec.team>=0 && rec.team<10 && bag.active>=0 && bag.active<3);
            byte pose=Tag((byte)p.pose,(byte)Pose.Tether),panel=Tag((byte)p.panel,(byte)Panel.Forge);
            if(read){p.pose=(Pose)pose;p.panel=(Panel)panel;}
            Field(ref p.connected);Field(ref p.grounded);Field(ref p.exhausted);Field(ref p.ready);
            Field(ref p.radio);Field(ref p.front);Field(ref p.running);Field(ref p.speaking);Field(ref p.committed);
            Field(ref p.skins);Field(ref p.jumps);Field(ref p.seat);Field(ref p.lockId);Field(ref p.grabbedBy);
            Field(ref p.handType);Field(ref p.gesture);Field(ref p.combo);Field(ref p.poseArg);Field(ref p.noticeId);
            Field(ref p.reward);Field(ref p.raidSeals);Field(ref p.revivals);Field(ref p.delivered);
            Field(ref p.seenRoom);Field(ref p.p);Field(ref p.knock);Field(ref p.from);Field(ref p.destination);
            if(p.pose==Pose.Catch){Field(ref p.catchAxis);Field(ref p.catchAhead);}
            Field(ref p.lastLook);Field(ref p.aimTarget);Field(ref p.yaw);Field(ref p.pitch);Field(ref p.velocityY);
            Field(ref p.apex);Field(ref p.low);Field(ref p.stride);Field(ref p.speed);Field(ref p.timeMoving);
            Field(ref p.tiredTime);Field(ref p.sinceShot);Field(ref p.comboTime);Field(ref p.attackCooldown);
            Field(ref p.liftHold);Field(ref p.stun);Field(ref p.hurt);Field(ref p.voiceTimer);Field(ref p.lastDelta);
            Field(ref p.poseTime);Field(ref p.duration);Field(ref p.noticeTime);Field(ref p.balanceTime);
            Field(ref p.lastStep);Field(ref p.itemTime);Field(ref p.motion);Field(ref p.crouch);Field(ref p.mouseMove);
            Field(ref p.progress);Field(ref p.lockAngle);Field(ref p.seatYaw);Field(ref p.loading);
            Field(ref p.dealt);Field(ref p.helped);Field(ref p.recovered);Field(ref p.missingInBattle);
            Field(ref p.merit);Field(ref p.share);Field(ref p.toppled);Field(ref p.prone);
            Field(ref p.thrown);Field(ref p.trail);Field(ref p.mapReady);Field(ref p.guaranteed);
            String(ref p.notice,320);Field(ref p.panelItem);Field(ref p.panelDelay);Thing(ref p.visual);
            Field(ref p.spiritIndex);
            Check(p.seat>=-1 && p.seat<5 && p.skins>=1 && p.skins<=31 && p.handType>=0 && p.handType<=3);
        }
    }
}
