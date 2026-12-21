#if ABYSS_QA
using System;
using System.Linq;
using UnityEngine;
using Unity.Collections;
using Abyss.Core;

namespace Abyss
{
    // Measure the mix on the game's own listener and zero its output.
    // This never reads an input device or any desktop audio.
    public sealed partial class GameApp
    {
        readonly string[] mixCues={"music","room","closet","left","right","far","refuse","uiOff","hover",
            "muted","glass","voice","radio","hammer","departure","return","crush","hit","hold","stopped","busy"};
        double leftSum,rightSum,nearSum,nearVoice;
        int captured,channels;
        float maximum;
        bool listening,renderManually;
        MutedProbe meterProbe;
        Earpiece headset;
        double dspStart;
        void RecordMix()
        {
            if(renderManually)
            {
                int amount=AudioRenderer.GetSampleCountForCaptureFrame();
                if(amount<1)amount=AudioSettings.outputSampleRate/60;
                using var buffer=new NativeArray<float>(amount*channels,Allocator.Temp);
                if(!AudioRenderer.Render(buffer)){Require(false,"Аудиовыход");return;}
            }
            meterProbe.Take(out int count,out float peak,out double a,out double b);
            if(frame<4)return;
            leftSum+=a;rightSum+=b;captured+=count;
            maximum=Math.Max(maximum,peak);
        }
        void SilenceOutput()
        {
            if(!listening)return;
            Config.master=0;AudioListener.volume=0;
            headset?.Dispose();headset=null;
            if(renderManually)AudioRenderer.Stop();
            Time.captureFramerate=0;
            listening=false;
        }
        void MixReview()
        {
            if(chapter==0)
            {
                if(!sound.Ready || frame<13)return;
                Require(sound.Count==54+67,$"Библиотека из 54 WAV и 67 рабочих звуков, загружено {sound.Count}");
                channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
                meterProbe=Stage.eye.gameObject.AddComponent<MutedProbe>();
                listening=true;
                dspStart=AudioSettings.dspTime;
                Debug.Log($"ABYSS Audio | {AudioSettings.outputSampleRate} Гц | {AudioSettings.speakerMode} | DSP {dspStart:F4}");
                Next();return;
            }
            if(chapter==1)
            {
                if(frame==1 && IsMenu)NewQA(2);
                else if(frame>29)
                {
                    meterProbe.Take(out int count,out _,out _,out _);
                    Debug.Log($"ABYSS Audio | Начальные отсчёты {count}, DSP {AudioSettings.dspTime-dspStart:F4}");
                    if(count==0)
                    {
                        if(!renderManually)
                        {
                            Time.captureFramerate=60;
                            renderManually=AudioRenderer.Start();
                            Require(renderManually,"Ручное сведение");
                            if(renderManually)
                            {
                                using var testBuffer=new NativeArray<float>((AudioSettings.outputSampleRate/60)*channels,Allocator.Temp);
                                for(int j=0;j<4;j++)Require(AudioRenderer.Render(testBuffer),"Проба синхронного сведения");
                            }
                            frame=25;return;
                        }
                        Require(false,"Игра не получила обратного вызова звукового выхода");return;
                    }
                    friend=Sim.Join(new Profile{alias="Звук",id="output"});
                    Warp(new V(.05f,0,-1.23f),0);
                    Angle();
                    friend.Warp(Me.p+V.Right*2.7f,30);
                    Next();
                }
                return;
            }
            if(chapter>=3){EnemyMix();return;}
            if(n>=mixCues.Length)
            {
                Config.master=0;AudioListener.volume=0;
                Sim.Run.level=2;
                friend.Warp(Sim.Layout.Berth(1),180);
                SkipLift();
                Require(Sim.Away && Sim.Lift.stage==Passage.Travel,"Выезд до сообщения о готовности второго клиента");
                Sim.ReportLoaded(friend.Id,World.levelSerial,1);
                Next();return;
            }
            string label=mixCues[n];
            bool voice=label=="voice" || label=="radio";
            if(frame==1)
            {
                sound.Reset();leftSum=rightSum=0;maximum=0;captured=0;
                Config.master=label=="muted"?0:.67f;
                Config.music=label=="music"?1:0;
                Config.sfx=1;
                Config.chat=Config.friends=Config.radio=1;
                Config.ui=label=="uiOff"?0:1;
                Config.ambience=label=="room"?1:0;
                if(label=="hold")OperateLift();
                if(label=="stopped")injected.held=0;
                if(voice)
                {
                    headset=new Earpiece(this,friend.Id);
                    sampleIndex=0;
                }
            }
            V eye=Me.Eye(Rules);
            if(frame==5)
            {
                void Emit(string name,V where,int who=0,float gain=1)
                    =>LocalSound(new Pulse{name=name,origin=where,actor=who,strength=gain,end=where+V.Forward*3});
                switch(label)
                {
                    case "left": Emit("closet",eye-V.Right*2.5f);break;
                    case "right":Emit("closet",eye+V.Right*2.5f);break;
                    case "far":Emit("closet",eye+V.Forward*12.61f);break;
                    case "muted":Emit("closet",eye);break;
                    case "music":case "room":case "radio":case "voice":break;
                    case "uiOff":Emit("refuse",eye);break;
                    case "hit":Emit("spell",eye,LocalId);Emit("confirm",eye+V.Forward*2.66f);break;
                    case "hold":case "stopped":break;
                    case "busy":
                        for(int i=0;i<10;i++)
                        {
                            Emit("spell",eye+V.Look(36*i)*1.97f,friend.Id);
                            Emit("heavy",eye+V.Look(36*i)*2.87f,friend.Id);
                        }
                        Emit("hurt",eye,LocalId);Emit("drumHit",eye,friend.Id);
                        break;
                    default:Emit(label,eye+V.Forward,LocalId);break;
                }
            }
            if(voice && frame>4 && frame<44)
            {
                bool portable=label=="radio";
                if((frame-5)%6!=5)
                {
                    for(int j=0;j<toneBuffer.Length;j++)
                        toneBuffer[j]=.089f*Mathf.Sin(2*Mathf.PI*438*(sampleIndex++)/Speech.Hz);
                    var msg=Speech.Write(toneBuffer,frame,portable,encoded);
                    Require(Speech.Read(msg,decoded,out var seq,out var useRadio,out var rms),"Декодирование голоса");
                    headset.Add(decoded,useRadio,rms,seq);
                }
                headset.Position(friend);
            }
            if(frame==22 && (label=="radio" || label=="closet" || label=="hold"))Shot("Mix-"+label);
            RecordMix();
            if(frame<(label=="music" || label=="room" || label=="hold" || label=="departure" || label=="return"?91:43))return;
            double left=Math.Sqrt(leftSum/Math.Max(1,captured));
            double right=Math.Sqrt(rightSum/Math.Max(1,captured));
            double total=left+right;
            Debug.Log($"ABYSS MIX {label} frames {captured} | {left:F6} {right:F6} | peak {maximum:F4}");
            Require(captured>0 && double.IsFinite(total) && maximum<1,"Пик аудио "+label);
            if(label=="muted" || label=="uiOff" || label=="stopped")Require(total<.0004,"Тишина "+label);
            else Require(total>.00014,"Слышимость "+label);
            if(label=="closet")nearSum=total;
            if(label=="far")Require(nearSum>total*3.1,"Затухание");
            if(channels==2 && label=="left")Require(left>right*1.35,"Источник слева");
            if(channels==2 && label=="right")Require(right>left*1.35,"Источник справа");
            if(label=="voice")
            {
                nearVoice=total;
                if(channels==2)Require(right>left*1.2,"Голос справа");
            }
            if(label=="radio")Require(nearVoice>0 && (channels==1 || Math.Abs(left-right)<total*.04),"Рация по центру");
            headset?.Dispose();headset=null;
            Phase();
        }
        readonly string[] machineSounds={"musicBox","quickstep","rataplan","rataplan","rataplan","unravel"};
        void EnemyMix()
        {
            if(chapter==3)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                Require(Stage.eye.GetComponent<MutedProbe>()==meterProbe,"Выходной канал при смене сцены");
                Isolate();Angle();
                friend.Warp(Sim.Layout.Berth(1),180);
                Next();return;
            }
            if(n>=machineSounds.Length){SilenceOutput();Done();return;}
            string key=machineSounds[n];
            if(frame==1)
            {
                Isolate();sound.Reset();
                captured=0;maximum=0;leftSum=rightSum=0;
                var breed=n==0 || n==5?Breed.Clown:Breed.Drummer;
                specimen=World.enemies.First(e=>e.breed==breed);
                var e=specimen;
                e.p=Sim.Plan.Start.p-3.1f*V.Forward;e.facing=V.Forward;
                e.hp=e.maximum;e.serial++;e.target=e.source=0;e.frozen=e.reconsider=e.audible=e.slowed=0;
                e.cooldown=e.special=e.tracking=0;e.shove=default;
                e.Start(n==0?Mind.Disguised:Mind.Patrol);
                if(n>=2 && n<=4)e.tracking=20;
                Warp(e.p+V.Forward*(n<2?6.14f:3.47f),180);AimAt(e.Center);
                if(n==0)e.age=(8.61f-(e.id%11)*1.103f%8.61f)+.067f;
                if(n==5)
                {
                    e.hp=0;e.nextLife=long.MaxValue;e.Start(Mind.Dying,1.04f);
                    Sim.Cue("slain",e.Center,null,e.id,default,(int)e.breed);
                }
                Config.master=.67f;Config.ambience=Config.music=Config.ui=0;Config.sfx=1;
            }
            if(frame==11 && n!=5)Require(sound.IsPlaying(key),"Начало "+key+" "+specimen.mind);
            if(frame>=13 && frame<36)RecordMix();
            if(frame==26)Shot("Sound-"+key+"-"+n);
            if(frame==36)
            {
                double total=Math.Sqrt((leftSum+rightSum)/Math.Max(1,captured));
                Debug.Log($"ABYSS MIX {key} {n} frames {captured} | stereo {total:F6} | peak {maximum:F4}");
                Require(captured>0 && total>.0001 && maximum<1,"Звучание "+key);
                if(n==0)Warp(specimen.p+V.Forward*4.83f,180);
                if(n==1)Warp(specimen.p+V.Forward*2.35f,180);
                if(n==2)specimen.frozen=Sim.Now+Sim.Ticks(3);
                if(n==3){specimen.hp=0;specimen.Start(Mind.Dying,1.04f);}
                if(n==4)specimen.Start(Mind.Recover,.485f);
            }
            if(n!=5 && frame==45)Require(!sound.IsPlaying(key),"Остановка "+key+" "+n);
            if(frame>(n==5?87:49))Phase();
        }
    }
}
#endif
