#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal Rig Principal=>me!=null && rigs.TryGetValue(me.Id,out var r)?r:null;
        internal int focusTarget;
        internal Vector2 requested;
        internal void PhotographEyes(int sample)
        {
            // The camera is moved after the eyes have been posed. The real lens is restored
            // by the normal camera update before the next simulated frame.
            if(Principal==null || FirstPerson)return;
            var center=me.Eye(rules).U()+Vector3.up*.016f;
            var camera=eye.transform;
            camera.position=center+(camera.position-center).normalized*1.126f;
            if(sample>=1 && sample<=5)
            {
                float angle=sample switch { 1=>-43,2=>-73,3=>-19,4=>0,_=>11 };
                camera.position=center+Quaternion.Euler(0,angle,0)*(camera.position-center);
                if(sample==3)Principal.Expression(0,.78f,0,0,0);
                if(sample==4)Principal.Expression(0,0,0,.92f,0);
                if(sample==5)Principal.Expression(0,0,.86f,0,0);
            }
            camera.LookAt(center);eye.fieldOfView=36;
        }
    }

    public sealed partial class GameApp
    {
        Drop interest;
        PlayerState otherVoice;
        bool blinkSeen;
        int gazes,blinks;
        float reaction;
        void GazeOn(int id,string reason)
        {
            var r=Stage.Principal;
            Require(!Stage.FirstPerson && r!=null && Me.front,"Нет героя "+reason);
            if(r==null)return;
            Require(Stage.focusTarget==id,$"{reason}: взгляд на {Stage.focusTarget} вместо {id}, {r.look}");
            gazes++;
        }

        void GazeReview()
        {
            if(IsMenu){if(frame==15)NewQA(3);return;}
            if(chapter==0)
            {
                if(frame<10)return;
                Warp(new V(.05f,0,-1.98f),0);
                Me.skins=31;
                friend=Sim.Join(new Profile{id="one",alias="Искра"});
                otherVoice=Sim.Join(new Profile{id="two",alias="Якорь"});
                friend.Bag.active=otherVoice.Bag.active=1;
                otherVoice.Warp(Me.p+V.Right*3.35f,270);
                friend.Warp(Me.p-V.Right*2.444f,90);
                Angle(false,true);Next();return;
            }
            var eye=Stage.Principal;
            V left=Me.p+new V(-1.154f,0,4.528f),right=Me.p+new V(.534f,0,4.63f);
            V gone=Me.p-V.Right*2.486f;
            if(chapter<=5)
            {
                int skinTest=chapter-1;
                string prefix=$"Face{skinTest}-";
                if(eye!=null && eye.blink>=.047f && eye.blink<=.106f && !blinkSeen && eye.skin==skinTest)
                {
                    blinkSeen=true;blinks++;Shot(prefix+"Blink");
                }
                switch(n)
                {
                    case 0:
                        if(frame==1)
                        {
                            Me.record.skin=skinTest;friend.record.skin=(skinTest+2)%5;
                            blinkSeen=false;
                        }
                        injected.yaw=21*Mathf.Sin(age*5.236f);
                        injected.pitch=28*Mathf.Sin(age*5.236f);
                        Frames(prefix+"Look",.295f,.613f,.891f,1.187f);
                        if(age>1.205f)
                        {
                            injected.yaw=injected.pitch=0;
                            Phase();
                        }
                        return;
                    case 1:
                        if(age<.501f)return;
                        GazeOn(0,"Объектив");
                        Require(eye.skin==skinTest && (skinTest==0 || eye.suit?.type==skinTest),"Облик "+skinTest);
                        Require(Vector2.Distance(eye.look,Stage.requested)<.15f,"Доводка взгляда");
                        Shot(prefix+"Lens");
                        interest=Sim.Scatter(Sim.Run.New(Kind.Potion,3),Me.Eye(Rules)+new V(.923f,-.41f,4.66f),staticItem:true);
                        Phase();return;
                    case 2:
                        if(age<.48f)return;
                        GazeOn(-1,"Пузырёк справа");Require(eye.look.x>8,"Глаза направо");
                        Shot(prefix+"Item");friend.Warp(left,180);Phase();return;
                    case 3:
                        if(age<.553f)return;
                        GazeOn(friend.Id,"Лицо перед предметом");Require(eye.look.x< -10,"Глаза налево");
                        Require(Me.yaw==0 && Me.pitch==0 && Me.Look.z>.999f,"Прицел не зависит от глаз");
                        Shot(prefix+"Friend");
                        interest.p=Me.Eye(Rules)+new V(.01f,.005f,3.8f);Phase();return;
                    case 4:
                        if(age<.467f)return;
                        GazeOn(-1,"Точный выбор");Shot(prefix+"Exact");
                        interest.p=Me.Eye(Rules)+new V(.923f,-.41f,4.66f);
                        friend.Warp(gone,90);Phase();return;
                    case 5:
                        if(age<.489f)return;
                        GazeOn(-1,"Собеседник вышел");Shot(prefix+"Return");
                        Sim.Drops.Remove(interest);Phase();return;
                    default:
                        if(chapter==1 && frame<=5)Shot($"Mouth-{frame}");
                        if(age<.565f || !blinkSeen && age<3.36f)return;
                        GazeOn(0,"Предмет убран");
                        Require(blinkSeen,"Моргание "+skinTest);
                        Debug.Log($"ABYSS gaze skin {skinTest} blink {blinkSeen}, center {eye.look}, lens {Stage.requested}");
                        if(chapter==5)
                        {
                            otherVoice.Warp(right,180);
                            friend.Warp(left,180);
                        }
                        Next();return;
                }
            }
            if(chapter==6)
            {
                if(n==0 && age>.45f)
                {
                    GazeOn(otherVoice.Id,"Ближайшее к центру лицо");
                    friend.voiceTimer=2;Phase();return;
                }
                if(n==1 && age>.491f)
                {
                    GazeOn(friend.Id,"Говорящий слева");
                    Shot("VoiceOne");otherVoice.voiceTimer=2;Phase();return;
                }
                if(n==2 && age>.438f)
                {
                    GazeOn(otherVoice.Id,"Оба говорят");
                    Shot("VoiceBoth");otherVoice.voiceTimer=0;Phase();return;
                }
                if(n==3 && age>.208f)
                {
                    GazeOn(friend.Id,"Первый продолжает");
                    friend.voiceTimer=0;Phase();return;
                }
                if(n==4)
                {
                    if(frame==2)
                    {
                        reaction=age+eye.keep;
                        Require(reaction>=.996f && reaction<=3.06f,"Пауза 1–3 с "+reaction);
                        Debug.Log($"ABYSS gaze pause {reaction:F3}s");
                    }
                    if(age<reaction-.045f && frame>2)GazeOn(friend.Id,"Задержка взгляда");
                    if(age>reaction+.21f && frame>2)
                    {
                        GazeOn(otherVoice.Id,"Конец паузы");
                        friend.voiceTimer=2;Phase();
                    }
                    return;
                }
                if(n==5 && age>.32f)
                {
                    GazeOn(friend.Id,"Повторная реплика");
                    friend.voiceTimer=0;Phase();return;
                }
                if(n==6 && age>.282f)
                {
                    Require(eye.keep>0,"Вторая пауза");
                    otherVoice.voiceTimer=2;Phase();return;
                }
                if(n==7)
                {
                    if(frame==2)
                    {
                        reaction=age+eye.wait;
                        Require(reaction>=.196f && reaction<=.554f && eye.keep<=0,"Смена за 0,2–0,5 с "+reaction);
                        Debug.Log($"ABYSS gaze switch {reaction:F3}s");
                    }
                    if(age<reaction-.036f && frame>2)GazeOn(friend.Id,"Пауза перед новой репликой");
                    if(age>reaction+.149f && frame>2)
                    {
                        GazeOn(otherVoice.Id,"Новая реплика");
                        otherVoice.Warp(Me.p+V.Right*3.35f,270);
                        Phase();
                    }
                    return;
                }
                if(n==8 && age>.11f)
                {
                    GazeOn(friend.Id,"Голос вне поля зрения");
                    friend.Warp(gone,90);
                    Next();
                }
                return;
            }
            if(chapter==7)
            {
                if(frame==1)
                {
                    Warp(new V(4.62f,0,2.24f),90,10);
                    AimAt(Sim.Layout.At("Chef",0,-.17f,2.19f));
                }
                if(frame==23)
                {
                    // This counter normally contains bowls within the cone. Remove the stock
                    // from this fixture to check the merchant independently, at the same angle.
                    GazeOn(-1,"Похлёбка рядом с торговцем");
                    Shot("Bowls");
                    Array.Clear(Sim.Shop.soup,0,Sim.Shop.soup.Length);
                }
                if(frame==49)
                {
                    GazeOn(0,"Торговец");
                    Shot("Merchant");
                    Sim.Leave(friend.Id);Sim.Leave(otherVoice.Id);
                    Angle();
                    SkipLift();
                    Next();
                }
                return;
            }
            if(chapter==8)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                Isolate();
                specimen=World.enemies[0];
                var e=specimen;
                e.p=Sim.Plan.Start.p+V.Forward*2.15f;e.facing=-V.Forward;e.hp=e.maximum;e.cooldown=5;
                e.Start(Mind.Recover,4);
                Warp(Sim.Plan.Start.p-V.Forward*1.742f,0);
                AimAt(e.Center);
                Angle(false,true);Next();return;
            }
            if(chapter==9 && frame==26)
            {
                GazeOn(0,"Враг");
                Shot("Hostile");
                Require(blinks==5,"Моргание у пяти обликов");
                Debug.Log($"ABYSS gaze | {gazes} targets | {blinks} blink snapshots | 5 skins");
                Done();
            }
        }
    }
}
#endif
