#if ABYSS_QA
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        long freeze;
        void InspectMenu()
        {
            if(chapter==0)
            {
                if(frame==15){Shot("A-Start");HitUI(-337,-27);}
                if(frame==19)
                {
                    Require(page==Page.Create,"создание");
                    Shot("B-New");HitUI(322,-131);
                }
                if(frame==23){Require(targetSlot==2,"третий слот");InsertText("Проклятие старой фабрики");HitUI(131,44);}
                if(frame==25){InsertText("Ночной искатель");HitUI(-126,123);}
                if(frame==27){Require(limit==2 && alias=="Ночной искатель","имя и лимит");Shot("C-Host");HitUI(-242,123);}
                if(frame==30)HitUI(303,224);
                if(frame==33 && question==Question.Replace)HitUI(104,79);
                if(frame==44)
                {
                    Require(!IsMenu && World.Lobby.limit==1 && World.Lobby.title=="Проклятие старой фабрики" &&
                        Me.record.name=="Ночной искатель" && activeSlot==2 && files.Open(2).Available,"загрузка базы");
                    Next();
                }
                return;
            }
            if(chapter==1)
            {
                if(frame==14){Shot("D-Base");FocusPause();freeze=World.tick;}
                if(frame==21){Shot("E-Paused");Require(freeze==World.tick && Stopped,"пауза");HitUI(0,-13);}
                if(frame==25){Require(page==Page.Options,"настройки");Shot("F-Video");HitUI(-42,-113);}
                if(frame==28){Require(PendingDisplay,"изменение размера");HitUI(0,279);}
                if(frame==31)
                {
                    Require(question==Question.Display && keepDisplayUntil>Now+13,"таймер возврата");
                    Shot("G-Revert");keepDisplayUntil=Now-.01;
                }
                if(frame==34){Require(question==Question.None && !PendingDisplay,"откат");HitUI(-123,-233);}
                if(frame==38){Shot("H-Controls");HitUI(-127,36);}
                if(frame==41)
                {
                    Require(bindKey==4,"назначение "+bindKey);
                    Shot("I-Key");RequestBinding("V");
                }
                if(frame==44){Require(question==Question.Swap,"подтверждение");Shot("J-Conflict");HitUI(104,81);}
                if(frame==47){Require(Key(4)=="V" && Key(8)=="E","обмен");HitUI(163,-235);}
                if(frame==50){Shot("K-Sound");HitUI(419,-235);}
                if(frame==54){Shot("L-Game");HitUI(-140,-165);}
                if(frame==57){Require(Config.hud>1,"масштаб");HitUI(423,282);}
                if(frame==60)
                {
                    Require(page==Page.Pause && files.ReadOptions().value.keys[4]=="V" && World.tick==freeze,"запись настроек");
                    HitUI(10,146);
                }
                if(frame==63){Shot("M-Exit");HitUI(112,82);}
                if(frame==71){Require(IsMenu && lastAvailable==2,"главное меню");Next();}
                return;
            }
            if(chapter==2)
            {
                if(frame==8){Shot("N-Continue");HitUI(-345,22);}
                if(frame==12){Require(page==Page.Load,"загрузить");Shot("O-Load");HitUI(-149,227);}
                if(frame==15){Require(question==Question.Retire,"удаление");Shot("P-Retire");HitUI(-126,82);}
                if(frame==18){Require(slots[2].Available,"отмена удаления");HitUI(-361,228);}
                if(frame==21)HitUI(-345,72);
                if(frame==23){Require(page==Page.Join,"вход");Shot("Q-Join");HitUI(-205,173);}
                if(frame==26)HitUI(-345,164);
                if(frame==29){Require(page==Page.Guide,"подсказки");Shot("R-About");HitUI(0,252);}
                if(frame==32)HitUI(-345,-25);
                if(frame==35)HitUI(319,-104);
                if(frame==37)HitUI(309,221);
                if(frame==40){Require(question==Question.Replace,"перезапись");Shot("S-Replace");HitUI(114,83);}
                if(frame==46)
                {
                    Require(!IsMenu && World.Lobby.title=="Вылазка 3","перезаписано с подтверждением");
                    ToTitle();
                }
                if(frame==52)HitUI(-345,20);
                if(frame==55)HitUI(-146,229);
                if(frame==58)HitUI(108,83);
                if(frame==62)
                {
                    Require(!slots[2].Present && !files.Open(2).Present,"сохранение в архиве");Back();
                }
                if(frame==66)HitUI(-345,217);
                if(frame==69){Require(question==Question.Quit,"выход");Shot("T-Quit");Done();}
            }
        }
        void DiskScene()
        {
            if(suite=="disk")
            {
                if(chapter==0)
                {
                    if(frame!=12)return;
                    Config.Bind(14,"F");Config.hud=1.2f;SavePreferences();
                    Profile.alias="Проверка диска";SaveProfile();
                    Require(BeginRun(0,true,"Проверка погружения",1,7777,true),"старт");
                    active=true;Next();
                }
                else if(chapter==1 && frame==15)
                {
                    Me.record.hp=83.125;Sim.Coins(-23);
                    Me.record.seals=7;
                    Warp(Sim.Layout.At("Lift",-.076f,1.976f),0);
                    AimAt(Sim.Layout.LiftButton);
                    injected.down=injected.held=Buttons.Interact;
                    Next();
                }
                else if(chapter==2 && Sim.Away && Sim.Lift.stage==Passage.Ground)
                {
                    injected.held=0;
                    Sim.Hurt(Me,41);Sim.Raid.coins+=1700;Me.raidSeals+=2;Me.Bag.Take();Me.skins=9;CollectSkin(Me);
                    Shot("A-Interrupted");
                    Require(files.Open(0).value.run.trips==1,"точка отправления");Next();
                }
                else if(chapter==3)
                {
                    if(frame==6){FocusPause();HitUI(0,92);}
                    if(frame==11){Shot("B-Question");Require(question==Question.Return,"возврат");HitUI(113,81);}
                    if(frame==22)
                    {
                        Require(!Sim.Away && Me.record.hp==83.125 && Sim.Run.coins==577 &&
                            Me.Held?.Cursed==true && Me.record.seals==7 && Me.skins==9,"возврат без штрафа");
                        Next();
                    }
                }
                else if(chapter==4 && frame==12)
                {
                    Warp(Sim.Layout.At("Lift",-.076f,1.976f),0);AimAt(Sim.Layout.LiftButton);
                    injected.down=injected.held=Buttons.Interact;
                    Next();
                }
                else if(chapter==5 && Sim.Away && Sim.Lift.stage==Passage.Ground)
                {
                    Sim.Raid.coins=1465;Me.raidSeals=6;Sim.Hurt(Me,52);Me.Bag.Take();
                    Require(files.Open(0).value.run.trips==2 && files.Open(0).value.run.records[0].hp==83.125,"выход на фабрике");
                    Shot("C-Quit");Done();
                }
                return;
            }
            if(frame==17)
            {
                Require(lastAvailable==0 && Profile.alias=="Проверка диска" && Profile.skins==9 &&
                    Config.keys[14]=="F" && Config.hud==1.2f,"отдельные настройки");
                Shot("A-Slot");HitUI(-339,-77);
            }
            if(frame==40)
            {
                Require(!IsMenu && !Sim.Away && Me.record.hp==83.125 && Sim.Run.coins==577 &&
                    Me.record.seals==7 && Me.Held?.Cursed==true && Me.skins==9 && Sim.Run.trips==2,"продолжить после закрытия");
                Shot("B-Loaded");Done();
            }
        }
    }
}
#endif
