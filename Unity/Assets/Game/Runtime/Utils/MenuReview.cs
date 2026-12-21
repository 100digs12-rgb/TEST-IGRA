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
        double lastLogoTime;
        void InspectStartup()
        {
            // Synchronous PNG encoding can block the very transition being timed.
            void Capture(string name)
            {
                if(suite=="startup")Shot(name);
            }
            if(frame==1)
            {
                BeginStartup();
                Require(startup.Current==StartupSequence.Screen.Logo,"логотип разработчика");
                return;
            }
            Require(IsMenu && page==Page.Start && question==Question.None,"ввод под заставкой");
            if(startup==null)
            {
                Require(stepIndex==5,"исчезновение логотипа, показ предупреждений и подсказки");
                Capture("Menu");Done();return;
            }
            if(startup.Current==StartupSequence.Screen.Logo)
            {
                if(lastLogoTime<9 && startup.Elapsed>=9)
                    Debug.Log($"ABYSS Logo fade starts at {startup.Elapsed:F3} s");
                lastLogoTime=startup.Elapsed;
                if(stepIndex==0 && startup.Elapsed>=2){Capture("Reveal");stepIndex++;}
                if(stepIndex==1 && startup.CanSkip){Capture("Logo");stepIndex++;}
                if(stepIndex==2 && startup.Elapsed>=10)
                {
                    Debug.Log($"ABYSS Logo fading at {startup.Elapsed:F3} s, opacity {startup.Opacity:F3}");
                    Require(startup.Opacity>0 && startup.Opacity<=.5f,"затухание логотипа");
                    Capture("Fade");stepIndex++;
                }
                return;
            }
            if(startup.Elapsed==0)
            {
                Debug.Log($"ABYSS Last logo frame {lastLogoTime:F3} s, first warning opacity {startup.Opacity:F3}");
                Require(lastLogoTime>=10 && lastLogoTime<11 && startup.Opacity==0,"переход через чёрный экран");
                if(suite=="startupTiming")Require(lastLogoTime>=10.9,"последние кадры затухания");
            }
            if(stepIndex==3 && startup.Elapsed>=.5){Capture("Warning");stepIndex++;}
            if(stepIndex==4 && startup.CanSkip){Capture("Skip");stepIndex++;}
        }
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
                if(frame==23)
                {
                    Require(page==Page.Options && Config.matteMaterials,"матовые материалы по умолчанию");
                    Shot("F-Video");HitUI(-42,-113);
                }
                if(frame==25)
                {
                    HitUI(430,-232);
                }
                if(frame==26)HitUI(-240,-126);
                if(frame==27)
                {
                    Require(tab==ShaderTab && !Config.matteMaterials && Shader.GetGlobalFloat("_AbyssMatte")==0,"отключение матовых материалов");
                    HitUI(-430,-232);
                }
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
                if(frame==47){Require(Key(4)=="V" && Key(8)=="E","обмен");HitUI(0,-235);}
                if(frame==50){Shot("K-Sound");HitUI(215,-235);}
                if(frame==54){Shot("L-Game");HitUI(-140,-165);}
                if(frame==57){Require(Config.hud>1,"масштаб");HitUI(423,282);}
                if(frame==60)
                {
                    var saved=files.ReadOptions().value;
                    Require(page==Page.Pause && saved.keys[4]=="V" && !saved.matteMaterials && World.tick==freeze,"запись настроек");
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
        void ShaderReview()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            if(chapter==0)
            {
                if(frame==5)Warp(new V(-1.65f,-4.4f,-1.4f),4,-4);
                if(frame==23){Shot("Base");FocusPause();freeze=World.tick;}
                if(frame==26)HitUI(0,-13);
                if(frame==29)HitUI(430,-232);
                if(frame==33){Require(tab==ShaderTab && page==Page.Options,"вкладка");Shot("Shaders");HitUI(0,280);}
                if(frame==35){Shot("Reference");Next();}
                return;
            }
            if(chapter==1)
            {
                bool[] states={Config.matteMaterials,Config.roughness,Config.relief,Config.detailMaps,
                    Config.steppedLight,Config.ssao,Config.contactShadows,Config.colorGrade,Config.shafts,
                    Config.lightCookies,Config.heightFog,Config.bloom,Config.vignette,Config.aberration,
                    Config.pixelation>0,Config.grain>0,Config.dither,Config.posterize,Config.lens,
                    Config.interference,Config.motionBlur};
                bool initial=n!=4 && n<16;
                bool spinner=n is 14 or 15;
                float x=-240+360*(n/7),y=-126+n%7*49;
                if(frame==1)
                {
                    Require(states[n]==initial,"рекомендовано "+n);
                    HitUI(x,y);
                }
                if(frame==3)
                {
                    Require((spinner?(n==14?Config.pixelation:Config.grain)==2:states[n]!=initial)
                        && freeze==World.tick,"переключатель "+n);
                    HitUI(0,280);
                }
                if(frame==5){Require(previewHeld,"просмотр");Shot("Effect-"+n.ToString("00"));}
                if(spinner && frame is 6 or 8 or 10)HitUI(x,y);
                if(spinner && frame is 7 or 9)
                    Require((n==14?Config.pixelation:Config.grain)==(frame==7?3:0),"сила эффекта");
                if(!spinner && frame==7)HitUI(x,y);
                if(frame==(spinner?12:9))
                {
                    Require(states[n]==initial && !previewHeld && freeze==World.tick,"возврат "+n);
                    if(n==states.Length-1)Next();else Phase();
                }
                return;
            }
            if(chapter==2)
            {
                if(frame==1)Shot("Restored");
                if(frame==2)HitUI(-240,-126+5*49);
                if(frame==4){Require(!Config.ssao,"отключение SSAO");HitUI(-420,280);}
                if(frame==6)Require(Config.ssao && Config.pixelation==1 && Config.grain==1,"рекомендации");
                if(frame>=7 && frame<28)
                {
                    int k=frame-7;
                    if(k==4 || k>=16)HitUI(-240+360*(k/7),-126+k%7*49);
                }
                if(frame==30){Shot("Combined");HitUI(420,280);}
                if(frame==34)
                {
                    var s=files.ReadOptions().value;
                    Require(s.matteMaterials && s.roughness && s.relief && s.steppedLight && s.colorGrade &&
                        s.shafts && s.bloom && s.vignette && s.pixelation==1 && s.grain==1 && s.dither &&
                        s.posterize && s.aberration && s.lens && s.interference && s.motionBlur &&
                        s.ssao && s.contactShadows && s.detailMaps && s.lightCookies && s.heightFog,"запись всех эффектов");
                    HitUI(0,-65);
                }
                if(frame==40)Shot("All");
                if(frame>=45 && frame<=70)injected.yaw+=2.2f;
                if(frame==62)Shot("Turn");
                if(frame==75){Config.RecommendedShaders();Stage.ApplyFinish();SkipLift();Next();}
                return;
            }
            if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
            if(stepIndex++==0)Warp(Sim.Plan.Start.p,180,4);
            if(stepIndex==22)Shot("Factory");
            if(stepIndex>=30 && stepIndex<85)samples.Add(interval);
            if(stepIndex==86)
            {
                Stats("Recommended");
                Config.heightFog=false;
                Stage.ApplyFinish();
            }
            if(stepIndex==92)
            {
                Shot("FactoryNoFog");
                Config.ssao=Config.contactShadows=Config.lightCookies=Config.detailMaps=false;
                Stage.ApplyFinish();
            }
            if(stepIndex==104)Shot("FactoryWithoutFive");
            if(stepIndex>=110 && stepIndex<165)samples.Add(interval);
            if(stepIndex==166){Stats("WithoutFive");Done();}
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
