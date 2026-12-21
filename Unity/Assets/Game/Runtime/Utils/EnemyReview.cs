#if ABYSS_QA
using System;
using System.Linq;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        Enemy specimen;
        void Isolate()
        {
            foreach(var e in World.enemies)
            {
                if(e.Boss || e.Dummy)continue;
                e.hp=0;e.nextLife=long.MaxValue;e.Start(Mind.Waiting);e.captive=0;
            }
        }
        void EncounterCheck()
        {
            if(IsMenu){if(frame==15)NewQA(2,9042);return;}
            if(chapter==0)
            {
                if(frame<10)return;
                Angle();
                friend=Sim.Join(new Profile{id="friend",alias="Винтик"});
                friend.Warp(Sim.Layout.Berth(1),180);
                Sim.Run.level=2;
                if(suite=="locks")Rules.factory.treasureChance=Enumerable.Repeat(100,5).ToArray();
                SkipLift();
                Sim.ReportLoaded(friend.Id,World.levelSerial,1);
                Next();return;
            }
            if(chapter==1)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                Isolate();Me.Bag.active=1;
                Next();return;
            }
            if(suite=="locks"){ReviewChest();return;}
            V origin=Sim.Plan.Start.p-V.Forward*1.83f;
            if(chapter==2)
            {
                if(n>=8){Next();return;}
                int kind=n<2?0:n<4?1:2;
                var species=(Breed)kind;
                if(frame==1)
                {
                    Isolate();
                    Me.Bag.active=n==4?0:1;
                    specimen=World.enemies.First(e=>e.breed==species);
                    var e=specimen;
                    e.p=origin;e.facing=V.Forward;e.hp=e.maximum;e.target=0;e.cooldown=e.special=e.tracking=0;
                    e.shove=default;e.reconsider=0;e.serial++;e.routeTime=0;
                    e.Start(n==4?Mind.Disguised:Mind.Patrol);
                    float gap=n==0?1.67f:n==1?1.79f:n==2?2.45f:n==3?3.2f:n==4?4.79f:n==5?2.44f:4.71f;
                    if(n==3)e.tracking=19.93f;
                    Me.record.hp=100;friend.record.hp=100;
                    Warp(origin+V.Forward*gap,180);
                    friend.Warp(Sim.Layout.Berth(3),180);
                    if(n==6)
                    {
                        friend.Warp(Me.p,180);Warp(origin+V.Forward*2.35f+V.Right*4.77f,0);AimAt(origin+V.Up*1.29f+V.Forward*2.03f);
                    }
                    else AimAt(origin+V.Up*(kind==0?.21f:kind==1?.72f:1.26f));
                    age=0;
                }
                if(n==1 && age>.2f && Me.p.x<origin.x+.7f)
                {
                    Warp(origin+V.Forward*2.63f+V.Right*1.19f,180);
                    AimAt(origin+V.Forward*1.9f+V.Up*.16f);
                }
                if(n==6 && frame==2)specimen.target=friend.Id;
                if(n==4 && Me.grabbedBy>=0)
                {
                    AimAt(specimen.Spring);
                    injected.held=Buttons.Fire;
                }
                else injected.held=0;
                if(n==7 && age>.6f && Me.p.x<origin.x+1)
                {
                    Warp(origin+V.Right*2.79f+V.Forward*4.45f,0);
                    AimAt(origin+V.Up*1.53f+V.Forward*2.63f);
                }
                ObserveRig(specimen);
                string id=species.ToString()+n;
                if(kind==0)Frames(id,.08f,.357f,.52f,.618f,.725f,.92f,1.12f,1.51f);
                else if(kind==1)Frames(id,.06f,.34f,.78f,.957f,1.12f,1.31f);
                else Frames(id,.1f,.56f,.743f,.824f,.954f,1.061f,1.24f,1.365f,1.47f,1.66f,1.953f,2.24f,2.697f,2.98f);
                if(age>(kind==0?1.72f:kind==1?1.48f:n==5?1.93f:n==4?3.956f:3.26f))
                {
                    ReportRig(specimen);
                    if(n==0)Require(Me.record.hp==92,"Укус");
                    if(n==1)Require(Me.record.hp==100 && !specimen.connectedHit,"Промах");
                    if(n==2)Require(Me.record.hp==82,"Удар");
                    if(n==3)Require(specimen.mind==Mind.Alarm,"Тревога");
                    if(n==4 || n==6)Require((n==4?Me:friend).record.hp==60,"Притягивание "+n+" "+specimen.mind+" "+friend.record.hp);
                    if(n==4)Require(specimen.hp<specimen.maximum,"Ответная атака во время захвата");
                    if(n==5)Require(Me.record.hp==70,"Хлопок");
                    Phase();
                }
            }
            if(chapter==3)
            {
                if(frame==1)
                {
                    Isolate();
                    specimen=World.enemies.First(e=>e.breed==Breed.Drummer);
                    specimen.hp=96;specimen.p=origin;specimen.facing=-V.Forward;specimen.Start(Mind.Listen,3);
                    specimen.reconsider=long.MaxValue;
                    Warp(origin+V.Forward*2.18f,180);AimAt(specimen.Spring);
                    Me.record.bag=new InventoryState();
                    Me.Bag.Add(Sim.Run.New(Kind.Staff,3,School.Rage),5);
                }
                if(frame==14){Shot("Back");injected.down=Buttons.Fire;age=0;}
                if(frame>14)
                {
                    Frames("Dust",.18f,.31f,.55f,.81f,1.18f,1.42f,1.83f);
                    if(age>2.12f)
                    {
                        Require(specimen.mind==Mind.Waiting,"Растворение");
                        Done();
                    }
                }
            }
        }
        partial void ReviewChest();
    }
}
#endif
