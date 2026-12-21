#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        void Approach(ActionId key,int k=0,V offset=default)
        {
            V target=Sim.StationPoint(key,k);
            if(offset.Sqr<.0001f)offset=key switch{
                ActionId.Press or ActionId.Lever or ActionId.TakePress=>V.Right*1.632f,
                ActionId.Bottle or ActionId.Relic or ActionId.Shelf or ActionId.Radio=>-V.Right*1.65f,
                ActionId.Meal or ActionId.Soup=>-V.Right*2.15f,
                ActionId.Lift=>new V(-1.35f,0,1.31f),
                ActionId.Charms=>-V.Forward*2,
                _=>-V.Forward*1.62f};
            V position=target.WithY(target.y<-1?Sim.Layout.lower:0)+offset;
            V d=target-(position+V.Up*Rules.player.body_m[3]);
            Warp(position,d.Heading,d.Pitch);
        }
        void Use(ActionId key)
        {
            var hit=Sim.Aim(Me);
            Require(hit?.key==key,"Действие "+key+" вместо "+hit?.key);
            injected.down|=Buttons.Interact;
            age=0;
        }
        void StationCheck()
        {
            if(IsMenu){if(frame==15)NewQA(2);return;}
            if(chapter==0)
            {
                if(frame==8)
                {
                    Me.record.bag=new InventoryState();
                    Sim.Shop.charm=2;
                    Approach(ActionId.Bottle,4);Me.record.seals=7;
                    Me.skins=31;
                    Sim.Run.coins=4;
                    Angle(suite=="observer");
                }
                if(frame==17){Shot("StockLow");Use(ActionId.Bottle);}
                if(frame==25)
                {
                    Require(Sim.Run.coins==4 && Me.Held==null,"отказ");
                    Sim.Coins(1200);
                }
                if(frame==34){Shot("Stock");Use(ActionId.Bottle);}
                if(frame>=34 && age>.65f)
                {
                    Require(Me.Held?.kind==Kind.Potion,"покупка");
                    Shot("Bought");Approach(ActionId.Shelf,16);Next();
                }
                return;
            }
            if(chapter==1)
            {
                if(frame==9){Shot("Shelving");Use(ActionId.Shelf);}
                if(frame<9)return;
                Frames("Place",.081f,.183f,.248f,.384f,.713f);
                if(age>.85f)
                {
                    Require(Sim.Store.supplies[16]!=null && Me.Held==null,"припасы");
                    Approach(ActionId.Relic,10);Next();
                }
                return;
            }
            if(chapter==2)
            {
                if(frame==9){Shot("Charms");Use(ActionId.Relic);}
                if(frame<9)return;
                if(n==0 && age>.45f)
                {
                    Require(Me.Held?.kind==Kind.Relic,"покупка реликвии");
                    Shot("CharmHeld");Approach(ActionId.Charms);n++;
                    return;
                }
                if(n==1 && age>.83f){Use(ActionId.Charms);n++;return;}
                if(n==2 && age>.57f)
                {
                    Require(Sim.Odds()==61,"табличка");Shot("Installed");Approach(ActionId.Soup,2);Next();
                }
                return;
            }
            if(chapter==3)
            {
                if(frame==10){Shot("Soup");Use(ActionId.Soup);}
                if(frame<10)return;
                if(n==0)
                {
                    Frames("Kitchen",.19f,.641f,.927f,1.296f,1.55f,1.833f,2.104f,2.276f,2.562f,2.88f,3.073f,3.243f,3.493f,3.787f);
                    if(age>=3.942f)
                    {
                        Require(Sim.Shop.ready[2]!=null,"выдача");
                        Approach(ActionId.Meal,2,-V.Right*1.121f);
                        n++;
                    }
                }
                else if(n==1 && age>=4.24f){Shot("Serving");Use(ActionId.Meal);n++;}
                else if(n==2 && age>=.54f)
                {
                    Require(Me.Held?.kind==Kind.Soup,"получение");
                    Approach(ActionId.Closet);Next();
                }
                return;
            }
            if(chapter==4)
            {
                if(frame==9)Use(ActionId.Closet);
                if(frame==22)
                {
                    Require(Me.panel==Panel.Closet,"старт шкафа");
                    Require(Stage.CabinetDetail().shapes,"Три фазы языка гардероба");
                    injected.choice=Choice.Dress;injected.arg=1;injected.arg2=6;age=0;
                }
                if(frame<22)return;
                if(age>.539f && age<.578f)Require(Stage.CabinetDetail().reach>.9f,"Досягаемость языка");
                Frames("Changing",.149f,.39f,.525f,.663f,.721f,.857f,.981f,1.109f,1.238f,1.49f,1.87f,2.05f,2.225f,2.339f,2.575f,2.797f,3.067f);
                if(age>3.32f)
                {
                    Require(Me.record.skin==1 && Me.record.team==6 && Me.pose==Pose.Idle,"облик");
                    Me.Bag.Add(Sim.Run.New(Kind.Staff,2,School.Fire),5);
                    Me.Held.weapon.level=9;
                    Approach(ActionId.Forge);Next();
                }
                return;
            }
            if(chapter==5)
            {
                if(frame==9){Shot("Smith");Use(ActionId.Forge);}
                if(frame==24)
                {
                    Shot("ForgePanel");injected.choice=Choice.Smith;injected.item=Me.Held.id;age=0;
                }
                if(frame<24)return;
                Frames("Hammer",.155f,.362f,.58f,.825f,1.29f,1.68f,1.966f,2.128f,2.334f,2.51f,2.691f,2.785f,2.917f,3.142f,3.387f,3.605f,3.929f,3.996f,4.118f,4.33f,4.526f,4.91f);
                if(age>Rules.player.durations_s["forge"]+.328f)
                {
                    Require(Me.record.seals==5 && Me.Held!=null && Me.pose==Pose.Idle,"три удара молота");
                    Approach(ActionId.Press);Next();
                }
                return;
            }
            if(chapter==6)
            {
                if(frame==8){Shot("Press");Use(ActionId.Press);}
                if(frame<8)return;
                if(n==0 && age>.66f){Shot("Inserted");Approach(ActionId.Lever);n++;return;}
                if(n==1 && age>1.072f){Shot("Handle");Use(ActionId.Lever);n++;return;}
                if(n<2)return;
                Frames("Crushing",.111f,.346f,.53f,.767f,.998f,1.316f,1.548f,1.795f,1.939f,2.036f,2.135f,2.431f,2.95f);
                if(age>3.16f)
                {
                    Require(Sim.Store.press==null && !World.press.Used,"переработка");
                    Approach(ActionId.Seat,1,V.Forward*1.06f);Next();
                }
                return;
            }
            if(chapter==7)
            {
                if(frame==8){Shot("Seat");Use(ActionId.Seat);}
                if(frame<8)return;
                if(Me.pose==Pose.Sit){injected.yaw=Me.seatYaw;injected.pitch=0;}
                Frames("Sitting",.104f,.222f,.345f,.527f,.689f,.87f,1.27f,1.623f,2.187f,2.727f,3.284f,3.612f,3.89f,4.26f);
                if(n==0 && age>.945f)
                {
                    Require(Me.Seated,"посадка");injected.choice=Choice.Gesture;injected.arg=1;n++;
                    injected.yaw=Me.seatYaw;injected.pitch=0;
                }
                if(n==1 && age>3.32f){injected.down=Buttons.Interact;n++;}
                if(age>4.39f)
                {
                    Require(!Me.Seated,"встать");Done();
                }
            }
        }
    }
}
#endif
