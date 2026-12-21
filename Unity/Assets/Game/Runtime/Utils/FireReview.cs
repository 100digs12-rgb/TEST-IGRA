#if ABYSS_QA
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        byte[] baseSlot,baseProfile,baseSettings;
        long trialStamp;
        int trialCoins,trialSeals,trialStarts,trialStops;
        string trialOwner;
        void Isolated()
        {
            Require(!DeveloperProfile && files.root==Path.GetFullPath(Path.Combine(output,"Profile")),"Вернули исходный каталог");
            Require(baseSlot.SequenceEqual(File.ReadAllBytes(files.SlotPath(0))) &&
                baseProfile.SequenceEqual(File.ReadAllBytes(files.ProfilePath)) &&
                baseSettings.SequenceEqual(File.ReadAllBytes(files.OptionsPath)),"Слот, настройки и профиль сохранились побайтно");
            Require(Profile.id==trialOwner,"Вернули прежнего игрока");
        }
        void TrialReview()
        {
            if(chapter==0)
            {
                if(frame<16 || !sound.Ready)return;
                HitUI(ink.X-166,ink.Y-55);Next();return;
            }
            if(IsMenu){Require(age<2,"Вход в тестовый профиль");return;}
            if(chapter==1)
            {
                if(frame<18)return;
                Require(DeveloperProfile && Sim.Testing,"Профиль для испытаний");
                active=true;Angle();ToggleDeveloper();Next();return;
            }
            if(chapter==2)
            {
                if(frame==4)HitUI(382,-281);
                if(frame==8)HitUI(383,-212);
                if(frame==15)Require(VoicePreview && !capture && !Paused,"Речь без микрофона");
                if(frame==40)Shot("Voice");
                if(age<8.5f)return;
                Require(!VoicePreview,"Конец демонстрации");ToggleDeveloper();Next();return;
            }
            if(chapter==3)
            {
                if(frame==4)HitUI(207,-281);
                if(frame==9){Require(battlePanel,"Раздел боя");Shot("Trials");HitUI(384,-210);}
                if(frame==24)
                {
                    Require(!Paused && Stage.Reflecting && Rules.layout.InCabin(Me.p),"Телепорт в кабину");
                    Shot("Mirror");ToggleDeveloper();Next();
                }
                return;
            }
            if(chapter==4)
            {
                if(frame==4)HitUI(207,-281);
                if(frame==9)HitUI(164,-210);
                if(frame<18)return;
                Require(age<40,"Поездка из панели");
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                ToggleDeveloper();Next();return;
            }
            if(chapter==5)
            {
                if(frame==4)HitUI(207,-281);
                if(frame==8)HitUI(411,-16);
                if(frame==15)
                {
                    Require(Sim.Beast?.variant==2,"Босс слон");
                    injected.yaw=Me.yaw;injected.pitch=Me.pitch;
                    Shot("Combat");ToggleDeveloper();Next();
                }
                return;
            }
            if(chapter==6 && age>2.7f)
            {
                Require(Stage.VisibleBoss=="Elephant","Модель слона в зале");
                Shot("Arena");ToggleDeveloper();Next();return;
            }
            if(chapter==7)
            {
                if(frame==4)HitUI(207,-281);
                if(frame==8){trialStamp=Sim.Now;HitUI(388,156);}
                if(frame==13)
                {
                    Require(Inspecting && !Paused && Stopped && !Stage.FirstPerson,"Обзор на стоп-кадре");
                    var from=Stage.eye.transform.position;
                    Stage.Fly(Vector3.right*2,Vector2.zero,.5f);
                    Require(Mathf.Abs(Vector3.Distance(from,Stage.eye.transform.position)-1)<.001f,"Сдвиг камеры на метр");
                }
                if(frame==20)
                {
                    Require(Inspecting && Sim.Now==trialStamp,"Время боя заморожено");
                    Shot("Inspect");ToggleDeveloper();Next();
                }
                return;
            }
            if(chapter==8)
            {
                if(frame==4)HitUI(207,-281);
                if(frame==8)HitUI(164,156);
                if(frame==13)
                {
                    Require(!Inspecting && Sim.Beast==null && !Sim.Power && Me.record.charge==1,"Сброс боя в том же зале");
                    HitUI(127,-16);
                }
                if(frame==19)
                {
                    Require(Sim.Beast?.variant==0 && Sim.Away,"Второй босс без возврата");
                    ToggleDeveloper();Next();
                }
                return;
            }
            if(chapter==9 && age>2.7f)
            {
                Require(Stage.VisibleBoss=="Bear","На месте слона виден медведь");
                Shot("Repeat");Done();
            }
        }
        void FireReview()
        {
            if(chapter==0)
            {
                if(frame<16 || !sound.Ready)return;
                Require(IsMenu && !DeveloperProfile,"Отдельный вход");
                if(!files.Open(0).Available)
                {
                    var game=new Simulation(Rules);game.New("Проверка изоляции",1,291,Profile);
                    files.Write(0,game.state.game);
                }
                files.Write(Config);
                baseSlot=File.ReadAllBytes(files.SlotPath(0));baseProfile=File.ReadAllBytes(files.ProfilePath);
                baseSettings=File.ReadAllBytes(files.OptionsPath);trialOwner=Profile.id;
                Shot("Entry");HitUI(ink.X-166,ink.Y-55);
                Next();return;
            }
            if(chapter==1)
            {
                if(IsMenu){if(age>1)Require(false,"Вход в тестовый профиль");return;}
                if(frame<14)return;
                Require(DeveloperProfile && Sim.Testing && !IsClient && trialOwner!=Profile.id && World.Lobby.limit==1,"Свой игрок и забег");
                active=true;Angle();Config.fov=75;
                trialCoins=Sim.Run.coins;trialSeals=Me.record.seals;
                trialStamp=Sim.Now;
                ToggleDeveloper();Next();return;
            }
            if(chapter==2)
            {
                if(frame==4)
                {
                    Require(Paused && page==Page.Developer,"Панель по F1");
                    Shot("Panel");HitUI(382,-281);
                }
                if(frame==6)HitUI(277,-151);
                if(frame==8)HitUI(214,-46);
                if(frame==10)HitUI(260,5);
                if(frame==13)
                {
                    Require(studio && Me.record.skin==2 && Me.record.team==3 && Me.Held?.Cursed==true,"Облик, цвет и стартовое оружие");
                    Shot("Studio");HitUI(382,-281);
                }
                if(frame<=15)return;
                int buttonFrame=frame-12;
                if(buttonFrame==4)HitUI(356,-159);
                if(buttonFrame==7)HitUI(265,-96);
                if(buttonFrame==10)HitUI(239,41);
                if(buttonFrame==13)HitUI(238,89);
                if(buttonFrame==16)HitUI(237,137);
                if(buttonFrame==19)HitUI(-365,177);
                if(buttonFrame==22)
                {
                    Require(Sim.Run.coins==trialCoins+1000 && Me.record.seals==trialSeals+10,"Валюты через кнопки");
                    Require(Sim.Invulnerable && Sim.Limitless && Sim.Endurance && Sim.Now==trialStamp,"Пауза и режимы");
                    Require(Me.p.y<0,"Телепорт в тир");
                    Shot("Options");HitUI(238,89);
                }
                if(buttonFrame==25)HitUI(-449,-165);
                if(buttonFrame>=28){Require(!Sim.Limitless,"Убывающая мана");Next();}
                return;
            }
            if(chapter==3)
            {
                if(frame==2)HitUI(-438+127*n,-79);
                if(frame==5)HitUI(-202,-16);
                if(frame==8)HitUI(-382,117);
                if(frame==11)
                {
                    Require(Me.Held?.weapon?.FireStaff==true && Me.Held.weapon.rarity==n && Me.Held.weapon.level==1,"Модель "+n);
                    HitUI(-22,-17);
                }
                if(frame==14)HitUI(-114,117);
                if(frame==17)HitUI(248,-33);
                if(frame==20)
                {
                    Require(Me.Held.weapon.level==30 && Me.mana==Rules.staff.stream.capacity && Me.record.charge==1,"Повышение уровня и восстановление");
                    Shot("Set-"+n);
                    HitUI(358,255);
                }
                if(frame==23)
                {
                    Require(!Paused,"Закрытие панели");
                    AimAt(World.enemies[0].Center);
                    trialStarts=sound.JetStarts;trialStops=sound.JetEnds;
                    chapter=4;frame=0;stepIndex=0;age=0;
                }
                return;
            }
            if(chapter==4)
            {
                if(frame==1)Config.fov=n==1?55:n==2?105:75;
                if(age<.51f)return;
                Shot("Hold-"+n);
                Require(sound.FiresPlaying("coalBed")==1,"Петля в чаше "+n);
                injected.down=injected.held=Buttons.Fire;
                chapter++;frame=stepIndex=0;age=0;return;
            }
            if(chapter==5)
            {
                Frames("Flow"+n,.11f,.269f,.381f,.62f,.9f,1.14f,1.29f);
                if(age>.67f && age<.849f)injected.yaw+=.45f;
                if(age>.89f)AimAt(World.enemies[0].Center);
                if(age<1.339f)return;
                Require(Me.Streaming && Me.mana<90 && Stage.FlowCount==1 && Me.poseArg==2,"Активная струя "+n);
                Require(sound.JetStarts==trialStarts+1 && sound.FiresPlaying("jetFlow")==1 &&
                    sound.FiresPlaying("jetScorch")==1,"Одна петля потока и контакта "+n);
                injected.held=0;
                if(n==3){trialStamp=Sim.Now;ToggleDeveloper();}
                chapter++;frame=stepIndex=0;age=0;return;
            }
            if(chapter==6)
            {
                if(n==3 && frame==6)
                {
                    Require(Sim.Now==trialStamp && sound.FiresPlaying("jetFlow")==0,"Прерывание звуков на паузе");
                    ToggleDeveloper();
                }
                if(frame<16 || age<.63f)return;
                Require(!Me.Streaming && Stage.FlowCount==0 && sound.JetEnds==trialStops+1 &&
                    sound.FiresPlaying("jetFlow")==0 && sound.FiresPlaying("jetScorch")==0,"Остановка струи "+n);
                AimAt(World.enemies[0].Center);injected.down=injected.held=Buttons.Use;
                chapter++;frame=stepIndex=0;age=0;return;
            }
            if(chapter==7)
            {
                injected.held=0;
                Frames("Ultimate"+n,.111f,.26f,.382f,.486f,.558f,.65f,.764f,.931f,1.125f,1.394f,1.682f,2.1f,2.46f,2.766f);
                float latest=Rules.staff.ultimate_s+(n==3?Rules.staff.stream.phoenix_max_s:Rules.staff.stream.flight_s);
                if(age>latest+.09f && age<latest+.42f)Require(Stage.FireFigures==1 && Me.record.charge<.9f,"Фигура "+n);
                if(age<Rules.staff.stream.duration_s[n]+latest+.268f)return;
                Require(Stage.FireFigures==0,"Конец ультимейта "+n);
                if(n<3){ToggleDeveloper();Phase();chapter=3;return;}
                Next();return;
            }
            if(chapter==8)
            {
                if(frame==1){Angle(true);Config.fov=75;Sim.Test(Trial.Replenish);injected.held=injected.down=Buttons.Fire;}
                if(frame>4 && age>.78f && n==0)
                {
                    Shot("Jet-Back");injected.held=0;n++;
                }
                if(n==1 && age>1.46f){injected.down=Buttons.Use;n++;}
                if(n==2 && age>1.766f){Shot("Wind-Back");n++;}
                if(n==3 && age>2.65f){Shot("Phoenix-Back");n++;}
                if(age<4.64f)return;
                trialCoins=Sim.Run.coins;trialSeals=Me.record.seals;
                active=false;ToTitle();Next();return;
            }
            if(chapter==9)
            {
                if(frame<8)return;
                Isolated();BeginTest();Next();return;
            }
            if(chapter==10)
            {
                if(frame<12)return;
                Require(Sim.Testing && Me.Held?.weapon?.rarity==3 && Me.Held.weapon.level==30 &&
                    Sim.Run.coins==trialCoins && Me.record.seals==trialSeals,"Повторный вход в тестовый профиль");
                Require(!Sim.Invulnerable && !Sim.Limitless && !Sim.Endurance,"Временные режимы сброшены");
                ToTitle();Next();return;
            }
            if(chapter==11)
            {
                if(frame<8)return;
                Isolated();
                Require(BeginRun(0,false),"Обычный забег");Next();return;
            }
            if(frame<9)return;
            ToggleDeveloper();
            Require(!DeveloperProfile && !Sim.Testing && !Paused && sound.FiresPlaying("coalBed")==0,"F1 закрыт в обычном забеге");
            Done();
        }
    }
}
#endif
