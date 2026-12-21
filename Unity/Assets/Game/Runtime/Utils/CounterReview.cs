#if ABYSS_QA
using Abyss.Core;
using System;
using UnityEngine;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        bool clickNow;
        Vector2 clickOffset;
        void HitUI(float x,float y)
        {
            clickOffset=new Vector2(x,y);clickNow=true;
        }
        partial void OverlayQA()
        {
            if(IsQA && landscape)ink.Img(landscape,0,0,ink.W,ink.H);
            if(suite=="shaders" && previewHeld && frame is 4 or 34)ink.available=ink.down=true;
            if(!IsQA || !clickNow)return;
            ink.MX=ink.X+clickOffset.x;ink.MY=ink.Y+clickOffset.y;
            ink.available=ink.pressed=ink.down=true;clickNow=false;
        }
        void CounterCheck()
        {
            if(IsMenu){if(frame==15)NewQA(2);return;}
            if(chapter==0)
            {
                if(frame==11)Shot("Home");
                if(frame==13)
                {
                    Me.record.upgrades[1]=Me.record.upgrades[0]=990;
                    Me.record.hp=10000;Me.record.stamina=10000;
                    Me.record.charge=.934f;
                    Me.combo=245;Me.comboTime=4;
                    Me.record.seals=50;
                    Sim.Coins(550);
                    Me.Bag.Add(Sim.Run.New(Kind.Staff,1,School.Poison),5);
                    Me.Bag.Add(Sim.Run.New(Kind.Staff,3,School.Heal),5);
                }
                if(frame==26)Shot("Limit");
                if(frame==29)
                {
                    Warp(new V(-2.97f,0,3.55f),0);
                    AimAt(Sim.StationPoint(ActionId.Closet));
                    Next();
                }
                return;
            }
            if(chapter==1)
            {
                if(frame==10){Shot("Interact");injected.down=Buttons.Interact;}
                if(frame==22){Require(Me.panel==Panel.Closet,"шкаф");Shot("Closet");}
                if(frame==24){Me.skins=31;HitUI(331,-151);}
                if(frame==42){Require(skin==4,"вкладки");Shot("Royal");}
                if(frame==46)HitUI(-220,132);
                if(frame==53)
                {
                    Shot("Colour");injected.choice=Choice.Close;
                    for(int i=0;i<5;i++)
                    {
                        var staff=Sim.Run.New(Kind.Staff,0,(School)i);
                        staff.weapon.level=1+3*i;
                        Sim.Store.arms.Add(staff);
                    }
                }
                if(frame==61)
                {
                    Warp(new V(5.65f,-4.4f,3.08f),0);
                    AimAt(Sim.StationPoint(ActionId.Arsenal));Next();
                }
                return;
            }
            if(chapter==2)
            {
                if(n==0)
                {
                    if(frame==10){Shot("Chest");injected.down=Buttons.Interact;age=0;}
                    if(frame<=10)return;
                    Frames("Open",.09f,.47f,.76f,.90f,1.065f);
                    if(age>=1.2f){Require(Me.panel==Panel.Arsenal,"оружейная");Phase();}
                    return;
                }
                if(frame==7)HitUI(-407,-25);
                if(frame==24){Shot("Inspect");Require(selected==Sim.Store.arms[0].id,"осмотр");}
                if(frame==27)HitUI(293,188);
                if(frame==33){Shot("Full");Require(Sim.Store.arms.Count==5,"полный инвентарь");}
                if(frame==46)HitUI(-317,182);
                if(frame==54){Shot("Deposit");HitUI(-44,195);}
                if(frame==66)
                {
                    Require(Sim.Store.arms.Count==6 && Me.Bag.slots[1].Count==0,"положить");
                    HitUI(290,188);
                }
                if(frame==77)
                {
                    Require(Me.Bag.slots[1].Top?.weapon.rarity==0,"взять");Shot("Taken");
                    Sim.Run.coins=49;
                    HitUI(35,-27);
                }
                if(frame==87){Require(Sim.Store.capacity[0]==5,"цена");Shot("Poor");Sim.Run.coins=50;HitUI(35,-27);}
                if(frame==97){Require(Sim.Store.capacity[0]==6,"расширение");Shot("Extra");injected.choice=Choice.Close;}
                if(frame==105)
                {
                    Warp(new V(-5.09f,-4.4f,3.34f),0);AimAt(Sim.StationPoint(ActionId.Forge));Next();
                }
                return;
            }
            if(frame==10){Shot("Anvil");injected.down=Buttons.Interact;}
            if(frame==23){Require(Me.panel==Panel.Forge,"наковальня");Shot("Forging");Done();}
        }
    }
}
#endif
