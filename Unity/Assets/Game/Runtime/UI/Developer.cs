using System;
using UnityEngine;
using Abyss.Core;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        School trialSchool=School.Fire;
        int trialTier=3,trialLevel=30;
        string trialMessage;
        bool studio,battlePanel;
        static readonly Color blueMana=ConvertSpace.Hex("58bcff");
        void ManaBar(PlayerState p)
        {
            float cap=Rules.staff.stream.capacity,fraction=Mathf.Clamp01((float)p.mana/cap);
            Color tint=fraction>0?blueMana:faint;
            ink.Frame(22,99,224,45,A(night,.87f),A(night,.8f),8,1);
            ink.Rect(33,111,12,12,tint,45);
            ink.Rect(36,114,6,6,night,45);
            ink.Text("Мана",58,102,84,26,18,tint,L);
            ink.Text(Math.Ceiling(p.mana)+" / "+cap,123,102,111,26,18,cream,R);
            ink.Rect(32,131,204,6,slate);
            if(fraction>0)ink.Rect(32,131,204*fraction,6,blueMana,0,aqua);
        }
        void DevLabel()
        {
            float y=ink.H-113;
            ink.Frame(21,y,216,34,A(brass,.85f),A(night,.86f),6,1);
            ink.Text("F1   •   Разработчик",27,y,204,34,17,honey);
            string flags=(Sim.Invulnerable?"Защита  ":"")+(Sim.Limitless?"Магия  ":"")+(Sim.Endurance?"Бег":"");
            if(flags.Length>0)ink.Text(flags,27,y-27,234,25,16,aqua,L);
        }
        void ToggleDeveloper()
        {
            if(!DeveloperProfile || Sim?.Testing!=true || IsClient || !Ready || Me==null)return;
            if(Paused && page==Page.Developer){SetPause(false);return;}
            if(Me.panel!=Panel.None || World.lift.Locked || !Me.Alive)
            {Notify("Закройте окно станции или дождитесь возвращения в игру");return;}
            inspecting=false;
            wheel=false;clearMessage=0;
            SetPause(true);Open(Page.Developer);
            studio=battlePanel=false;
            trialMessage=null;
        }
        void ApplyTrial(Trial action,int value=0)
        {
            if(!DeveloperProfile || !Paused || page!=Page.Developer || Sim?.Testing!=true || IsClient)return;
            trialMessage=Sim.Test(action,value,trialSchool,trialTier);
            if(action==Trial.ResetCombat && Sim.Away)Stage.RemoveTrialModels();
            if(action==Trial.Range || action==Trial.Lift || action==Trial.Mirror ||
               action==Trial.Ride || action==Trial.Boss)Input.Sync(Me);
            if(action==Trial.Ride && World.lift.Locked){Input.view.Reset(false);SetPause(false);}
            if(action==Trial.Mirror && Rules.layout.InCabin(Me.p)){Input.view.Reset(false);SetPause(false);}
        }
        void Funds(Trial action,float x,float y)
        {
            bool coins=action==Trial.Coins;
            if(coins)ink.Icon(4,x+16,y+18,33);else Seal(x+16,y+18,32);
            ink.Text(coins?"Дублоны":"Печати",x+41,y,120,35,18,cream,L);
            ink.Text((coins?Sim.Run.coins:Me.record.seals).ToString(),x+34,y+30,128,26,19,coins?honey:aqua,L);
            int add=coins?100:10;
            for(int i=0;i<3;i++,add*=10)
                if(ink.Button("+"+add,x+158+91*i,y+9,84,40,false,true,17))ApplyTrial(action,add);
        }
        void TrialToggle(Trial action,string title,bool on,float x,float y)
        {
            if(ink.Button(title,x,y,345,40,on,true,18))ApplyTrial(action);
            ink.Text(on?"Вкл.":"Выкл.",x+355,y,76,40,17,on?aqua:faint);
        }
        static readonly string[] enemyLabels={"Щёлка","Грохотун","Сюрпризник"};
        static readonly string[] bossLabels={"Медведь","Заяц","Слон"};
        void BattlePanel(float x,float y)
        {
            bool away=Sim.Away;
            if(ink.Button(away?"Вернуться на базу":"На фабрику",x,y,210,41,true,true,17))ApplyTrial(Trial.Ride);
            if(ink.Button("К зеркалу",x+218,y,210,41,false,true,17))ApplyTrial(Trial.Mirror);
            ink.Text("Враг перед игроком",x,y+55,428,32,20,honey,L);
            ink.Text("Босс в главном зале",x,y+155,428,32,20,honey,L);
            for(int i=0;i<3;i++)
            {
                float a=x+145*i;
                if(ink.Button(enemyLabels[i],a,y+94,138,39,false,away,16))ApplyTrial(Trial.Foe,i);
                if(ink.Button(bossLabels[i],a,y+194,138,39,false,away && !Sim.Power,16))ApplyTrial(Trial.Boss,i);
            }
            TrialToggle(Trial.Freeze,"Остановить врагов",Sim.FrozenAI,x,y+254);
            TrialToggle(Trial.Slow,"Замедлить втрое",Sim.SlowMotion,x,y+306);
            if(ink.Button("Сбросить бой",x,y+365,210,41,false,away,17))ApplyTrial(Trial.ResetCombat);
            if(ink.Button("Свободная камера",x+218,y+365,210,41,false,true,17))
            {
                demoSpeech=0;
                Stage.BeginInspection();
                SetPause(false);
                inspecting=true;
            }
        }
        void Studio(float x,float y)
        {
            int current=Me.record.skin,team=Me.record.team;
            var set=Rules.player;
            ink.Text("Облик и цвет",x,y,206,35,23,honey,L,true,ink.Title);
            if(ink.Button("Показать речь",x+217,y,207,35,false,true,17))
            {demoSpeech=8;SetPause(false);return;}
            for(int i=0;i<5;i++)
            {
                float a=x+86*i;
                ink.Frame(a,y+44,80,82,i==current?gold:brass,night,7,2);
                ink.Img(Stage.Thumbnail(null,i,team),a+2,y+46,76,76,Color.white);
                if(ink.Click(a,y+44,80,82))ApplyTrial(Trial.Skin,i);
            }
            ink.Text((current==0?"Искатель":set.locked[current-1])+"   ·   "+set.colors[team],x,y+128,430,31,18,cream,L);
            for(int i=0;i<10;i++)
            {
                float a=x+20+43*i;
                ink.Disc(a,y+183,19,i==team?gold:brass);
                ink.Disc(a,y+183,15,ConvertSpace.Hex(set.teams[i]));
                if(ink.Click(a-19,y+164,38,38))ApplyTrial(Trial.Color,i);
            }
            if(ink.Button("Выдать проклятый посох",x,y+216,428,39,false,true,18))ApplyTrial(Trial.Cursed);
            ink.Separator(x,y+268,428,brass);
            bool changed=SelectOption(x,y+277,"Тени",ref Config.shadows,shadows,428);
            changed|=SelectOption(x,y+327,"Свет",ref Config.lighting,levels,428);
            changed|=SelectOption(x,y+377,"Частицы",ref Config.particles,particles,428);
            if(changed)Stage.Configure();
        }
        void DeveloperMenu()
        {
            if(!DeveloperProfile || Sim?.Testing!=true){Open(Page.Pause);return;}
            const int width=1084,height=638;
            float x=ink.X-width*.5f,y=ink.Y-height*.5f;
            Folio(x,y,width,height,"Испытания");
            ink.Text("ТЕСТОВЫЙ ПРОФИЛЬ",x+36,y+17,226,40,15,aqua,L);
            if(ink.Button(battlePanel?"Ресурсы":"Бой и лифт",x+677,y+17,143,41,battlePanel,true,16))
            {battlePanel=!battlePanel;studio=false;trialMessage=null;}
            if(ink.Button(studio?"Валюты и ресурсы":"Облик и графика",x+826,y+17,230,41,studio,true,18))
            {studio=!studio;battlePanel=false;trialMessage=null;}
            float left=x+44,right=x+607;
            ink.Frame(x+24,y+80,544,452,brass,A(brown,.32f),12,1);
            ink.Frame(x+586,y+80,474,452,brass,A(brown,.32f),12,1);
            ink.Text("Посох",left,y+90,145,35,24,honey,L,true,ink.Title);
            ink.Text("В руках   ·   "+(Me.Held?.Name(Rules)??"пусто"),left+132,y+92,371,32,17,cream,R,true,null,false,true,0,true);
            for(int i=0;i<5;i++)
            {
                School school=(School)i;
                if(ink.Button(Rules.staff.Name(school),left+102*i,y+135,96,39,trialSchool==school,true,16))trialSchool=school;
            }
            ink.Text("Редкость",left,y+187,500,28,18,faint,L);
            for(int i=0;i<4;i++)
            {
                float start=left+127*i;
                if(ink.Button(Rules.staff.rarities[i],start,y+219,121,42,trialTier==i,true,16))trialTier=i;
                ink.Rect(start+13,y+263,95,3,Gem(i));
            }
            ink.Text("Уровень",left,y+283,112,40,18,cream,L);
            if(ink.Button("−",left+102,y+284,45,38,false,trialLevel>1,23))trialLevel--;
            ink.Text(trialLevel.ToString(),left+148,y+282,56,41,23,honey,C,true,ink.Title);
            if(ink.Button("+",left+204,y+284,45,38,false,trialLevel<Rules.staff.levels[3],22))trialLevel++;
            for(int i=0;i<4;i++)
            {
                int value=Rules.staff.levels[i];
                if(ink.Button(value.ToString(),left+270+i*60,y+284,54,38,trialLevel==value,true,18))trialLevel=value;
            }
            string ultimate=trialSchool==School.Fire?Rules.staff.stream.ultimates[trialTier]:Rules.staff.Ultimate(trialSchool);
            ink.Text(ultimate+(trialLevel>=Rules.staff.levels[2]?"  •  "+Key(13):"  •  с уровня "+Rules.staff.levels[2]),
                left,y+337,502,31,18,Color.Lerp(Gem(trialTier),cream,.36f),L);
            bool full=Me.Bag.Fit(Kind.Staff,trialTier,Sim.StackSize)<0;
            bool available=Me.Bag.carry==null && (!full || Me.Held?.Staff==true);
            ink.Text(!available?"Освободите руки или ячейку инвентаря":full?"Прежний посох останется у ног":"Новый посох займёт свободную ячейку",
                left,y+369,502,30,17,full || !available?honey:faint,L);
            if(ink.Button("Выдать посох",left,y+411,242,48,true,available))ApplyTrial(Trial.Give,trialLevel);
            if(ink.Button("Уровень в руках",left+253,y+411,250,48,false,Me.Held?.Staff==true && !Me.Held.Cursed,18))
                ApplyTrial(Trial.Level,trialLevel);
            if(battlePanel)BattlePanel(right,y+90);
            else if(studio)Studio(right,y+90);
            else ResourcesPanel(right,y);
            if(ink.Button("В тир",left,y+476,242,39,false,World.Available,18))ApplyTrial(Trial.Range);
            if(ink.Button("В лифт",left+253,y+476,250,39,false,World.Available,18))ApplyTrial(Trial.Lift);
            ink.Text(trialMessage??"Обычные забеги и коллекция хранятся отдельно",left,y+549,704,51,19,
                trialMessage==null?faint:aqua,L,true,null,false,true,0,true);
            if(ink.Button("F1    Вернуться в игру",x+784,y+549,256,51,true,true,19))Back();
        }
        void ResourcesPanel(float right,float y)
        {
            ink.Text("Валюты и ресурсы",right,y+90,430,35,23,honey,L,true,ink.Title);
            Funds(Trial.Coins,right,y+133);Funds(Trial.Seals,right,y+195);
            if(ink.Button("Восстановить всё и зарядить ультимейт",right,y+267,430,42,true,true,18))
                ApplyTrial(Trial.Replenish);
            ink.Separator(right,y+326,430,brass);
            TrialToggle(Trial.Protection,"Защита от урона",Sim.Invulnerable,right,y+340);
            TrialToggle(Trial.Magic,"Бесконечные мана и заряд",Sim.Limitless,right,y+388);
            TrialToggle(Trial.Stamina,"Бесконечная выносливость",Sim.Endurance,right,y+436);
            ink.Text("Переключатели действуют до выхода из забега",right,y+485,430,28,16,faint);
        }
    }
}
