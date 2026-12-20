using System;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void ClownAtReach(int mode,int hz)
    {
        var s=RaidGame(654,mode==0?1:2,2);
        var e=Ambush(s,Breed.Clown,5,true);
        var p=s.Players[0];
        e.p=s.Plan.Start.p-4*V.Forward;
        p.Warp(e.p+5.01f*V.Forward,180);
        s.Advance(.375);
        Check(e.mind==Mind.Disguised,"5.01m safe");
        p.Warp(e.p+5*V.Forward,180);
        s.Advance(.52);
        Check(e.mind==Mind.Wake && e.duration==.7f && e.target==p.Id,"5m wake");
        p.Warp(e.p+8*V.Forward,180);
        s.Advance(.31);
        Check(e.mind==Mind.Prime && e.attack==3 && e.duration==1.2f,
            $"visibly tracking target at 8m, got {e.mind}, id={e.target}, distance={V.Planar(p.p,e.p)}");
        if(mode==0)
        {
            s.Advance(.62);
            p.Warp(p.p+V.Right*2,180);
            for(int i=0;i<99 && e.mind==Mind.Prime;i++)s.Advance(1d/120);
            Check(e.mind==Mind.Extend && e.special==12,"12s from release");
            s.Advance(.38);
            Check(!e.connectedHit && e.mind==Mind.Recover && p.grabbedBy<0 && e.special>11.58f,"sidestep at max reach "+e.mind+" "+e.special);
            p.Warp(s.Plan.cells.First(r=>V.Planar(r.p,e.p)>35).p,0);
            s.Advance(16);
            Check(e.mind==Mind.Disguised && e.target==0,"back to waiting after losing target "+e.mind);
            GrabToy(s,p);
            Check(e.mind==Mind.Chase && e.target==p.Id && V.Planar(p.p,e.p)>5,"instant even at long range");
            return;
        }
        for(int i=0;i<hz*2 && e.captive==0;i++)s.Advance(1d/hz);
        Check(e.mind==Mind.Drag && e.captive==p.Id && p.grabbedBy==e.id && e.special>11.5f,"grab at 8m "+e.mind);
        var q=s.Players[1];
        q.Warp(e.p+V.Right*3.1f+V.Forward*1.41f,-90);
        Arm(s,q,School.Fire,mode-1);
        bool first=false;
        long start=s.Now;
        while(e.captive!=0 && s.Now-start<s.Ticks(1.7f))
        {
            Check(s.Command(q.Id,LookAt(s,q,V.Lerp(e.Shoulder,e.hand,.39f),0,Buttons.Fire)),"ally holds fire");
            s.Advance(1d/hz);
            if(e.arm>0)
            {
                Near(e.arm,20,"one shot insufficient");
                first=true;
            }
        }
        Check(first==(mode==1) && e.captive==0 && p.grabbedBy<0 && e.arm==0 && p.record.hp==100 && e.mind==Mind.Recover,
            $"before bite {hz}Hz, rarity {mode-1}, elapsed={(s.Now-start)/120d}, hp={p.record.hp} arm={e.arm} clown={e.hp} state={e.mind}");
        Near(e.hp,mode==1?240:250,"rescue damage");
        long release=s.Now;
        Check(s.state.cues.Count(c=>c.name=="release")==1 && !s.state.cues.Any(c=>c.name=="bite"),"rescued once");
        s.Command(q.Id,default);s.Advance(.37);
        Check(p.record.hp==100 && e.special>9.75f,"no delayed bite");
        Console.WriteLine($"8m / {hz} Hz / fire {mode-1} released in {(release-start)/120d:F3}s");
    }

    // Both enemies start in the same open lane every time. Only stick and attack input after the bell.
    static void PairedEnemies(int school,int hz,bool circle)
    {
        var s=RaidGame(654,1,1);
        var p=s.Players[0];
        var mouse=s.state.enemies.Single(e=>e.breed==Breed.Mouse);
        var drums=s.state.enemies.Single(e=>e.breed==Breed.Drummer);
        var mid=s.Plan.Start.p;
        p.Warp(mid+3.33f*V.Forward,180);
        mouse.p=mid-3*V.Forward-.94f*V.Right;
        drums.p=mid-4*V.Forward+1.26f*V.Right;
        mouse.facing=drums.facing=V.Forward;
        if(school>=0)Arm(s,p,(School)school);
        else Check(p.Held.weapon.Cursed,"starter without a chest");
        long start=s.Now;
        int shots=0,hits=0;
        s.Sound=c=>{if(c.name=="spell")shots++;if(c.name=="confirm")hits++;};
        while(p.Alive && (mouse.Alive || drums.Alive) && s.Now-start<120*51)
        {
            long step=s.Now-start;
            V target=mouse.Alive?mouse.p+V.Up*(.193f+mouse.Hop):drums.p+V.Up*.563f;
            var input=LookAt(s,p,target,0,Buttons.Fire);
            if(circle && step>=120)
            {
                var heading=V.Look((step-120)*.534f+11f);
                V desired=mid+3.33f*heading;
                var local=(desired-p.p).Flat.Turn(-input.yaw);
                local=local.Length>.336f?local.Unit:local*(1/.336f);
                input.strafe=local.x;input.forward=local.z;
            }
            s.Command(p.Id,input);
            s.Advance(1d/hz);
        }
        Console.WriteLine($"{(school<0?"starter":((School)school).ToString()),8} {(circle?"circle":"still ")} {hz}Hz {(s.Now-start)/120d:F3}s {hits}/{shots} loss {100-p.record.hp:F2} foes {mouse.hp:F1} {drums.hp:F1}");
        if(circle || school!=(int)School.Heal)
            Check(p.Alive && !mouse.Alive && !drums.Alive,"both defeated "+school+" "+hz);
        else Check(!p.Alive || !mouse.Alive && !drums.Alive,"stationary test timeout");
    }

    static void TrackingIntervals(Breed species)
    {
        var s=RaidGame(654,1,1);
        var e=Ambush(s,species,5);
        e.cooldown=90; // isolate tracking time from pauses caused by ordinary hits
        bool mouse=species==Breed.Mouse;
        Mind special=mouse?Mind.WindKey:Mind.Alarm;
        int chase=mouse?15:20;
        int length=mouse?2:3;
        for(int i=1;i<=2;i++)
        {
            long start=s.Now;
            s.Advance(chase-.03);
            Check(e.mind==Mind.Chase,"not early "+species+" "+i+" "+e.mind);
            while(e.mind==Mind.Chase && s.Now-start<120*chase+4)s.Advance(1d/120);
            Check(e.mind==special && e.duration==length && Math.Abs((s.Now-start)-120*chase)<=1,
                $"pause {species} {i} tick {s.Now-start} {e.mind}");
            var origin=e.p;
            start=s.Now;
            s.Advance(length-.02);
            Check(e.mind==special && e.p.Equals(origin),"stationary "+special);
            while(e.mind==special && s.Now-start<120*length+4)s.Advance(1d/120);
            Check(e.mind==Mind.Chase && Math.Abs((s.Now-start)-120*length)<=1,"restart "+species+" "+i+" "+e.mind);
        }
    }

    static void Parade()
    {
        foreach(var species in new[]{Breed.Mouse,Breed.Drummer})TrackingIntervals(species);
        var s=RaidGame(654,1,1);
        var p=s.Players[0];
        var drummer=Ambush(s,Breed.Drummer,4.1f);
        drummer.tracking=20;
        var near=new Enemy(2,Breed.Mouse,drummer.p-V.Right*25,36);
        var far=new Enemy(3,Breed.Mouse,drummer.p+V.Right*25.003f,36);
        s.state.enemies.Add(near);s.state.enemies.Add(far);
        near.reconsider=far.reconsider=long.MaxValue;
        s.Advance(1d/120);
        Check(drummer.mind==Mind.Alarm && near.source==-drummer.id && near.heard.Equals(drummer.p) && near.mind==Mind.Check,
            "25m inclusive");
        Check(far.source==0 && far.mind!=Mind.Check,"25.003m excluded");
        foreach(var interrupted in new[]{"windup","shove","freeze","lethal","miss","reach"})
        {
            s=RaidGame(654,1,1);
            p=s.Players[0];
            bool alarm=interrupted is "shove" or "freeze" or "lethal";
            drummer=Ambush(s,Breed.Drummer,2.5f);
            if(alarm)drummer.tracking=20;
            s.Advance(.16);
            Check(drummer.mind==(alarm?Mind.Alarm:Mind.Prime),"attack for "+interrupted);
            if(interrupted is "miss" or "reach")
            {
                if(interrupted=="miss")p.Warp(p.p+.013f*V.Forward,180);
                s.Advance(.792);
                Check(drummer.connectedHit==(interrupted=="reach") && drummer.mind==Mind.Recover && drummer.cooldown>2.91f,
                    "range "+interrupted+" "+drummer.mind);
                Near(p.record.hp,interrupted=="reach"?82:100,"stick range");
                continue;
            }
            bool wave=interrupted is "shove" or "windup";
            Arm(s,p,interrupted=="freeze"?School.Frost:School.Fire,0,20);
            p.record.charge=1;
            var old=drummer.p;
            Shoot(s,p,wave?old+V.Right*4.43f:old+V.Up*.56f,true);
            Check(drummer.mind!=Mind.Alarm && (alarm || drummer.mind!=Mind.Prime),"interrupted "+interrupted+" "+drummer.mind);
            if(interrupted=="lethal")
            {
                Check(!drummer.Alive && drummer.mind==Mind.Dying,"drop sticks");
                continue;
            }
            Check(drummer.Alive && drummer.hp<96 && (drummer.mind==Mind.Chase ||
                interrupted=="shove" && drummer.mind==Mind.Prime && drummer.attack==1),
                "survives "+interrupted+" "+drummer.hp+" "+drummer.mind);
            if(interrupted=="freeze")
            {
                Check(drummer.Frozen(s.Now) && drummer.special>19.97f,"alarm freeze");
                s.Command(p.Id,new Intent{yaw=180,strafe=-1,forward=1});
                s.Advance(.61);
                s.Command(p.Id,new Intent{yaw=180,forward=1});
                s.Advance(.81);
                Check(drummer.p.Equals(old) && drummer.Frozen(s.Now) && p.p.z<old.z-.53f && p.record.hp==100,"pass frozen drummer");
            }
            if(wave)
            {
                Check(drummer.shove.Sqr>0,"outer ring kick");
                if(alarm)Check(drummer.special>19.97f && drummer.tracking<.03f,"drum interrupted");
                else Near(drummer.cooldown,3,"swing interrupted",.009);
                s.Advance(2.94);
                if(!alarm)Check(drummer.mind!=Mind.Prime && p.record.hp==100,"wait full recharge");
                else Check(drummer.mind!=Mind.Alarm,"no instant repeat");
            }
        }
        Console.WriteLine("Repeated tracking, 25m boundary, shatter, freeze, blast, swing miss and frozen detour OK");
    }
    static void FirstFight()
    {
        var s=RaidGame(654,1,2);
        var e=Ambush(s,Breed.Clown,4.95f,true);
        var p=s.Players[0];
        s.Advance(.68);
        p.Warp(e.p+6*V.Forward,180);
        s.map.Add("Shield",e.p+V.Up*1.6f+V.Forward*3,new V(12,3.2f,.75f));
        s.Advance(.18);
        Check(!s.Sees(e,p) && e.target==0 && e.mind==Mind.Check,"lost behind partition");
        foreach(var hz in new[]{30,60,120})for(int mode=0;mode<3;mode++)ClownAtReach(mode,hz);
        Parade();
        foreach(bool moving in new[]{false,true})
            foreach(var hz in new[]{60,30,120})
                for(int school=-1;school<=4;school++)PairedEnemies(school,hz,moving);
    }
}
