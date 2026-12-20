#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        void DisplayReview()
        {
            if(chapter==0)
            {
                if(frame==22){Shot("01-Start");Open(Page.Guide);}
                if(frame==26){Shot("02-How");Open(Page.Options);}
                if(frame==31){Shot("03-Picture");tab=1;}
                if(frame==35){Shot("04-Keys");tab=2;Config.micEnabled=true;}
                if(frame==39){Shot("05-Mute");Config.micEnabled=false;tab=3;}
                if(frame==43){Shot("06-Options");Open(Page.Join);}
                if(frame==47){Shot("07-Join");Open(Page.Create);runName="Очень долгий забег до рассвета";}
                if(frame==53){Shot("08-Run");Open(Page.Start);NewQA(3);Next();}
                return;
            }
            if(chapter==1)
            {
                if(frame==12)
                {
                    Require(!IsMenu && reviewTarget && ink.W>=1279 && ink.H>=719,"Размер окна");
                    Shot("09-Base");
                    Me.record.upgrades[1]=Me.record.upgrades[0]=990;
                    Me.record.hp=10000;Me.record.stamina=10000;Me.record.charge=.985;
                    Me.combo=245;Me.comboTime=120;
                    Me.record.seals=50;
                    var weapon=Sim.Run.New(Kind.Staff,1,School.Poison);weapon.weapon.level=25;
                    Me.Bag.Add(weapon,5);
                    Me.Bag.Add(Sim.Run.New(Kind.Staff,3,School.Heal),5);
                    Warp(new V(-2.97f,0,3.55f),0);
                    AimAt(Sim.StationPoint(ActionId.Closet));
                    Config.hud=1.4f;
                }
                if(frame==21)
                {
                    Shot("10-Scale");Config.hud=1;
                    Me.skins=31;injected.down=Buttons.Interact;
                }
                if(frame==27)
                {
                    Require(Me.panel==Panel.Closet,"Гардероб");HitUI(331,-151);
                }
                if(frame==45){Shot("11-King");Sim.Close(Me);Me.panel=Panel.Forge;}
                if(frame==54){Shot("12-Forge");Sim.Close(Me);Me.panel=Panel.Arsenal;}
                if(frame==63)
                {
                    Shot("13-Vault");Sim.Close(Me);
                    Warp(new V(0,-4.4f,7.88f),0);
                    AimAt(World.enemies[0].Center);
                    Me.record.charge=1;Me.Bag.active=1;
                    injected.down=Buttons.Fire;
                    Sim.Advance(.053);
                }
                if(frame>64 && World.enemies[0].series>0)
                {
                    Shot("14-Range");
                    friend=Sim.Join(new Profile{alias="Полуночный искатель"});
                    var ally=Sim.Join(new Profile{alias="Фитиль"});
                    friend.Warp(new V(-.62f,0,.03f),12);
                    ally.Warp(new V(2.46f,0,1.3f),130);
                    Sim.Die(Me);Next();
                }
                else if(frame>=148)Require(false,"Стрелковая проверка "+Sim.Trace(Me,20,false).End);
                return;
            }
            if(chapter==2)
            {
                if(frame==12)
                {
                    Require(Stage.PointOfView==friend,"Первый союзник");
                    Shot("15-Watching");injected.down=Buttons.Fire;
                }
                if(frame==18)
                {
                    Require(Stage.PointOfView==Sim.Players[2],"Следующий союзник");
                    Shot("16-Next");injected.down=Buttons.Use;
                }
                if(frame==23)
                {
                    Require(Stage.PointOfView==friend,"Предыдущий союзник");
                    Sim.Leave(friend.Id);
                }
                if(frame==31)
                {
                    Require(Stage.PointOfView==Sim.Players[1],"Камера после выхода");
                    Done();
                }
            }
        }
    }
}
#endif
