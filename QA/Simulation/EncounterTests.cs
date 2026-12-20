using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    static Enemy Ambush(Simulation s,Breed kind,float distance=1.69f,bool sleeping=false)
    {
        s.state.enemies.Clear();
        var e=new Enemy(1,kind,s.Plan.Start.p-V.Forward*2,rules.factory.monsterHealth[(int)kind]);
        s.state.enemies.Add(e);
        if(sleeping)e.Start(Mind.Disguised);
        var p=s.Players[0];
        p.Warp(e.p+V.Forward*distance,180);p.record.hp=100;
        p.attackCooldown=0;
        foreach(var q in s.Players.Skip(1))q.Warp(s.Layout.Berth(q.Id),180);
        return e;
    }
    static void Mobs()
    {
        foreach(int hz in new[]{30,60,120})
        {
            var world=RaidGame(217,1,1);
            var spy=Ambush(world,Breed.Mouse,5.63f);
            spy.frozen=world.Now+world.Ticks(4);
            var member=world.Players[0];
            member.Bag.Add(world.Run.New(Kind.Potion,0),5);
            world.Command(member.Id,new Intent{yaw=180,down=Buttons.Fire});
            for(int i=0;i<hz*2;i++)world.Advance(1d/hz);
            var clink=world.state.cues.Single(x=>x.name=="glass");
            Check(spy.source==-member.Id && V.Distance(spy.heard,clink.origin)<.001f && clink.origin.y<=.11f,"flask impact heard at "+hz);
        }
        var s=RaidGame(654,2,2);
        var actors=s.Players;
        var p=actors[0];var q=actors[1];
        Check(s.state.enemies.Count==7 && s.state.enemies.Count(x=>x.breed==Breed.Clown)==1,"second group");
        foreach(var e in s.state.enemies)Check(!s.Plan.Excluded(s.Plan.Room(e.p)),"safe start");
        var rat=Ambush(s,Breed.Mouse);
        s.Advance(.45);
        Check(rat.mind==Mind.Prime && p.record.hp==100 && s.state.cues.Count(x=>x.name=="clickKey")==2,"pair of clicks");
        s.Advance(.28);
        Near(p.record.hp,92,"gnaw");
        Near(rat.p.z-s.Plan.Start.p.z,0,"leap 2m");
        Check(rat.connectedHit && rat.cooldown>1.7,"single hit");
        rat=Ambush(s,Breed.Mouse);
        s.Advance(.38);p.Warp(p.p+V.Right*2,0);
        s.Advance(.64);
        Check(rat.mind==Mind.Recover && !rat.connectedHit && rat.duration==1 && p.record.hp==100,"missed leap");
        rat.tracking=15;s.Advance(.79);
        Check(rat.mind==Mind.WindKey && rat.age<.14 && rat.duration==2,"autowind");
        rat=Ambush(s,Breed.Mouse,4.35f);
        s.Voice(p,.89f,false);s.Advance(.18);
        Check(rat.target==p.Id && rat.mind==Mind.Chase,"heard");
        var l=rat.p-V.Right*2;
        s.Scatter(s.Run.New(Kind.Soup,0),l+V.Up*.93f,default,p);
        s.Advance(.55);
        Check(rat.source<0 && rat.mind==Mind.Check && rat.target==0,"sound lure "+rat.source+" "+rat.mind);
        var drummer=Ambush(s,Breed.Drummer,2.1f);
        q.Warp(drummer.p+V.Look(44)*2.46f,180);
        s.Advance(.9);
        Check(drummer.mind==Mind.Prime && p.record.hp==100 && q.record.hp==100,"raising clubs");
        s.Advance(.17);
        Check(p.record.hp==82 && q.record.hp==82 && drummer.cooldown>2.8,"both in sector");
        q.Warp(drummer.p+V.Look(48)*2.4f,180);
        s.Advance(3.83);
        Check(p.record.hp==64 && q.record.hp==82,"outside sector "+p.record.hp+" "+q.record.hp);
        drummer=Ambush(s,Breed.Drummer,3.8f);drummer.tracking=19.99f;
        var listener=new Enemy(2,Breed.Mouse,drummer.p+V.Right*4,36);
        s.state.enemies.Add(listener);
        s.Advance(.067);
        Check(drummer.mind==Mind.Alarm && listener.mind==Mind.Check && V.Distance(listener.heard,drummer.p)<.04f,"alarm");
        s.Advance(2.89);Check(drummer.mind==Mind.Alarm,"3s alarm");
        s.Advance(.1);Check(drummer.mind!=Mind.Alarm,"alarm ended");
        var clown=Ambush(s,Breed.Clown,5.08f,true);
        s.Advance(.5);Check(clown.mind==Mind.Disguised,"box outside 5");
        p.Warp(p.p-.33f*V.Forward,180);
        s.Advance(.57);Check(clown.mind==Mind.Wake && clown.Box,"warning");
        s.Advance(.4);
        Check(!clown.Box && clown.mind==Mind.Prime && clown.attack==3,"hand telegraph");
        s.Advance(1.37);
        Check(clown.mind==Mind.Drag && p.grabbedBy==1 && clown.special>11 && p.record.hp==100,"grab "+clown.mind);
        var from=clown.hp;
        Shoot(s,p,clown.Spring);
        Check(clown.hp<from && p.grabbedBy==1,"right hand free");
        s.Advance(1.4);
        Check(p.grabbedBy==-1 && p.record.hp==60 && clown.captive==0,"bite "+p.record.hp+" "+clown.mind);
        clown=Ambush(s,Breed.Clown,4.68f);
        s.Advance(1.58);
        Check(clown.mind==Mind.Drag && clown.captive==p.Id,"another grab");
        q.Warp(clown.p+V.Right*3.1f+V.Forward*1.95f,-90);
        Arm(s,q,School.Rage);
        V spot=V.Lerp(clown.Shoulder,clown.hand,.31f);
        Shoot(s,q,spot);
        Check(p.grabbedBy==-1 && clown.captive==0 && clown.arm==0 && clown.mind==Mind.Recover,
            "released "+clown.hp+" "+clown.arm+" "+clown.mind);
        s.Advance(.5);Near(p.record.hp,100,"no delayed bite");
        clown=Ambush(s,Breed.Clown,2.42f);
        s.Advance(1.03);Near(p.record.hp,70,"clap");
        Check(clown.cooldown>3.45f,"clap cooldown");
        clown=Ambush(s,Breed.Clown,4.8f);
        s.Advance(.7);p.Warp(p.p+V.Right*2,0);s.Advance(.934);
        Check(!clown.connectedHit && clown.mind==Mind.Recover && clown.special>11 && p.grabbedBy<0,"hand miss");
        Console.WriteLine("Sight, voice, dropped lure, leap, alarm, sectors, box, clap, drag, rescue and bite OK");
    }
    static void EnemyNumbers()
    {
        var s=RaidGame(9607,10,20);
        for(int i=1;i<=53;i++)
        {
            int Count(int n)=>s.Quantity(i,n,Breed.Mouse)+s.Quantity(i,n,Breed.Drummer)+s.Quantity(i,n,Breed.Clown);
            Check(Count(10)==Count(1)+18,"co-op extra");
            if(i>=20)Check(Count(10)==50,"cap");
            Near(s.SpawnAfter(i),Math.Max(15,180*Math.Pow(.95,i-1)),"delay "+i,1e-8);
        }
        var a=s.state.enemies;
        Check(a.Count(x=>x.breed==Breed.Mouse)==11 && a.Count(x=>x.breed==Breed.Drummer)==11 &&
            a.Count(x=>x.breed==Breed.Clown)==28,"50 full");
        var p=s.Players[0];
        GrabToy(s,p);
        Check(a.All(e=>e.target==p.Id && !e.Box),"all focus");
        foreach(var q in s.Players)s.Voice(q,1,true);
        s.Advance(.28);Check(a.All(e=>e.target==p.Id),"ignore voice");
        p.Warp(s.Plan.Start.p+V.Forward*1.5f,180);
        var focus=s.Players[1];
        focus.Warp(p.p-V.Forward*3,0);
        Press(s,p,Buttons.Drop,.125);
        var t=s.Drops.Single(d=>d.item.kind==Kind.Toy);
        s.Command(focus.Id,LookAt(s,focus,t.p,Buttons.Interact));s.Advance(.04);
        Check(a.All(e=>e.target==focus.Id),"all switch");
        s.Advance(.2);Press(s,focus,Buttons.Drop);
        s.Advance(2);
        Check(a.All(e=>e.target==focus.Id && !e.Box),"held priority");
        s.Advance(3.56);Check(s.Hunted==0 && a.Any(e=>e.target!=focus.Id),"priority expired");
        Console.WriteLine("50 enemies, group scaling, instant priority, 5s rule OK");
    }
    static void ReplaceEnemy()
    {
        var s=RaidGame(639,1,1);var p=s.Players[0];
        var e=Ambush(s,Breed.Mouse,1.81f);
        Arm(s,p,School.Rage,2);
        Shoot(s,p,e.Center);
        Check(!e.Alive && s.Drops.Count==0 && e.nextLife==s.Now+21600,"killed "+e.hp+" "+(e.nextLife-s.Now));
        foreach(var r in s.Plan.cells)r.dark=false;
        e.nextLife=s.Now+135;
        s.Advance(1.125);
        Check(e.mind==Mind.Waiting && e.nextLife==s.Now+600,"retry 5");
        foreach(var r in s.Plan.cells)r.dark=true;
        s.Advance(4.99);Check(e.mind==Mind.Waiting,"no early spawn");
        s.Advance(.025);
        Check(e.Alive && e.hp==36 && !s.Plan.Excluded(s.Plan.Room(e.p)) && !s.SeenByTeam(e.p+V.Up*.6f) &&
               V.Distance(e.p,p.p)>=10 && s.Plan.Room(p.p)!=s.Plan.Room(e.p),"unseen replacement");
        var snapshot=new Simulation(rules);
        snapshot.Mirror(JsonConvert.DeserializeObject<GameState>(JsonConvert.SerializeObject(s.state)));
        Check(snapshot.state.enemies[0].serial==e.serial && snapshot.state.enemies[0].p.Equals(e.p),"remote monster");
        Console.WriteLine("Killed, no loot, timed retry, dark and unseen spawn OK");
    }
    static partial void EncounterTests(string[] args)
    {
        Mobs();
        EnemyNumbers();
        ReplaceEnemy();
        FirstFight();
        TreasureTests(args);
    }
    static partial void TreasureTests(string[] args);
}
