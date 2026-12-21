#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal (float ground,float pin,float angle) HingeCheck(Treasure c)
        {
            var a=hoard[c.id].actor;
            var latch=a["Clasp"];
            var hinge=a["Cover"];
            float error=Vector3.Distance(a.root.TransformPoint(latch.at),latch.bone.position);
            return (a.soles.Lowest()-c.p.y,error,Quaternion.Angle(a.root.rotation,hinge.Rotation));
        }
    }

    public sealed partial class GameApp
    {
        static readonly int[] granted={1,0,2,7,5};
        void ArrangeRoll(int slot)
        {
            for(int i=1;i<100000;i++)
            {
                var dice=new Dice(i);
                if(Loot.Select(Rules.factory.loot,dice.Roll(1000))!=slot)continue;
                Sim.Raid.dice=new Dice(i);
                return;
            }
        }
        partial void ReviewChest()
        {
            if(n>=granted.Length){Done();return;}
            var c=Sim.Vault(n);
            if(chapter==2)
            {
                if(frame==1)
                {
                    c.rarity=n%4;
                    Warp(c.p+c.Front*2.568f+c.Front.Turn(90)*.74f,c.yaw+180);
                    AimAt(c.p+V.Up*.626f);
                }
                if(frame==11)Shot("Vault"+n);
                if(frame==13)
                {
                    Warp(c.p+c.Front*1.436f,c.yaw+180);
                    AimAt(c.Clasp);
                }
                if(frame==20)
                {
                    Shot("Prompt"+n);Require(Sim.Aim(Me)?.key==ActionId.Treasure,"Наведение "+n);
                    injected.down=Buttons.Interact;
                }
                if(frame==29)
                {
                    Shot("Started"+n);
                    Require(c.owner==Me.Id,"Замок "+n);
                    c.arc=V.Wrap(c.Angle(Rules,World.tick)+140);
                    injected.down=Buttons.Interact;
                }
                if(frame==31)Shot("Miss"+n);
                if(frame==37){chapter=3;age=0;frame=0;stepIndex=0;}
                return;
            }
            if(chapter==3)
            {
                if(age>.774f && frame%6==0)
                {
                    if(c.owner==Me.Id)
                    {
                        if(c.freed==c.Need(Rules)-1)ArrangeRoll(granted[n]);
                        c.arc=c.Angle(Rules,World.tick+7);
                        injected.down=Buttons.Interact;
                        if(c.freed==1)Shot("Hit"+n);
                    }
                }
                if(c.Open)
                {
                    Require(c.result==new[]{Prize.Payout,Prize.Staff,Prize.Jackpot,Prize.Trick,Prize.Skin}[n],"Награда "+c.result);
                    chapter=4;frame=0;age=0;stepIndex=0;
                }
                if(age>6){Require(false,"Тайм-аут "+n);Done();}
                return;
            }
            if(chapter==4)
            {
                if(frame==1)
                {
                    Warp(c.p+c.Front*2.19f,c.yaw+180);
                    AimAt(c.p+V.Up*.764f);
                }
                if(age<1.6f)
                {
                    var metrics=Stage.HingeCheck(c);
                    Require(metrics.ground>-.008f && metrics.pin<.005f,"Опора или штифт крышки "+n);
                    if(age>.62f && age<1.17f)Require(metrics.angle>94,"Неполное открытие "+n);
                }
                Frames("Reward"+n,.13f,.42f,.66f,.94f,1.18f,1.36f,1.59f,1.86f,2.19f,2.44f,2.71f,3.04f);
                if(age>3.32f)
                {
                    Require(c.paid && (c.result!=Prize.Trick || c.bit),"Доставка приза "+n);
                    chapter=2;Phase();
                }
            }
        }
    }
}
#endif
