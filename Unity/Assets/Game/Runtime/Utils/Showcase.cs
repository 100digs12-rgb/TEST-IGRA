#if ABYSS_QA
using System;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    // Reproducible showcase of the running player. Only the test render target and
    // Unity's manual mix are recorded. No window, microphone or system loopback.
    public sealed partial class GameApp
    {
        const int ReelFPS=30;
        int reelFrame,recorded;
        Texture2D filmFrame;
        MemoryStream waveform;
        float windowPeak;
        double windowEnergy;
        int windowSamples;
        readonly string[] impactVoice={"fireRupture","fireCyclone","fireSickles","firePhoenix"};
        void ReelStart()
        {
            Time.captureFramerate=ReelFPS;
            renderManually=AudioRenderer.Start();
            Require(renderManually,"Рендер игровой звуковой дорожки");
            if(!renderManually)return;
            listening=true;channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
            waveform=new MemoryStream();
            filmFrame=new Texture2D(reviewTarget.width,reviewTarget.height,TextureFormat.RGB24,false);
            Directory.CreateDirectory(Path.Combine(output,"Frames"));
            Config.master=.81f;Config.sfx=1;Config.music=0;Config.ambience=.12f;Config.ui=.25f;
            Config.micEnabled=false;Config.tips=true;
            Debug.Log($"ABYSS Capture | {ReelFPS} fps / {AudioSettings.outputSampleRate} Hz, channels={channels}");
        }
        void ReelFrame(bool capture)
        {
            int amount=AudioRenderer.GetSampleCountForCaptureFrame();
            if(amount<1)amount=AudioSettings.outputSampleRate/ReelFPS;
            using var buffer=new NativeArray<float>(amount*channels,Allocator.Temp);
            if(!AudioRenderer.Render(buffer)){Require(false,"Сведение игры");return;}
            for(int j=0;j<buffer.Length;j++)
            {
                float value=buffer[j];
                if(capture)
                {
                    int sample=Mathf.RoundToInt(Mathf.Clamp(value,-1,1)*32767);
                    waveform.WriteByte((byte)sample);waveform.WriteByte((byte)(sample>>8));
                }
                windowPeak=Math.Max(windowPeak,Math.Abs(value));
                windowEnergy+=value*value;windowSamples++;
            }
            if(!capture)return;
            var old=RenderTexture.active;RenderTexture.active=reviewTarget;
            filmFrame.ReadPixels(new Rect(0,0,filmFrame.width,filmFrame.height),0,0,false);
            RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(output,"Frames",$"{reelFrame++:D4}.jpg"),filmFrame.EncodeToJPG(94));
            recorded+=amount;
        }
        void ReelMeter(string action)
        {
            double rms=Math.Sqrt(windowEnergy/Math.Max(1,windowSamples));
            Debug.Log($"ABYSS Capture {action} | {reelFrame} frames | peak {windowPeak:F4}, rms {rms:F6}");
            Require(windowSamples>0 && rms>.0001 && windowPeak<1,"Пик и ненулевой сигнал "+action);
            windowSamples=0;windowPeak=0;windowEnergy=0;
        }
        void ReelFinish()
        {
            int rate=AudioSettings.outputSampleRate;
            using var writer=new BinaryWriter(File.Create(Path.Combine(output,"Gameplay.wav")));
            writer.Write(0x46464952);writer.Write((int)waveform.Length+36);writer.Write(0x45564157);
            writer.Write(0x20746d66);writer.Write(16);writer.Write((short)1);writer.Write((short)channels);
            writer.Write(rate);writer.Write(rate*2*channels);writer.Write((short)(2*channels));writer.Write((short)16);
            writer.Write(0x61746164);writer.Write((int)waveform.Length);writer.Write(waveform.GetBuffer(),0,(int)waveform.Length);
            waveform.Dispose();Destroy(filmFrame);
            Require(Math.Abs(recorded/(double)rate-reelFrame/(double)ReelFPS)<1d/ReelFPS,"Совпадают длительности аудио и видео");
            Debug.Log($"ABYSS Capture file {reelFrame} frames, {recorded} stereo samples");
        }
        void ShowStaff(int tier,float z)
        {
            Angle();
            Warp(new V(-.56f,Rules.layout.lower,z),0);
            Me.record.bag=new InventoryState();
            var staff=Sim.Run.New(Kind.Staff,tier,School.Fire);
            staff.weapon.level=30;Me.Bag.Add(staff,5);
            Me.record.charge=1;Me.mana=Rules.staff.stream.capacity;Me.attackCooldown=0;Me.itemTime=0;
            AimAt(World.enemies[1].Center);
        }
        void Showcase()
        {
            if(IsMenu){if(frame>18 && sound.Ready)NewQA(10);return;}
            if(chapter==0)
            {
                if(frame<16)return;
                ReelStart();Config.fov=75;
                ShowStaff(0,7.44f);Next();return;
            }
            if(chapter==1)
            {
                ReelFrame(false);
                if(frame==8){windowSamples=0;windowPeak=0;windowEnergy=0;Next();}
                return;
            }
            if(chapter==2)
            {
                ReelFrame(true);
                if(frame==14){ReelMeter("cup"+n);injected.down=injected.held=Buttons.Fire;}
                if(frame==31)Require(Me.Streaming && Stage.FlowCount==1 && sound.FiresPlaying("jetFlow")==1,"Огонь в ролике "+n);
                if(frame>=28 && frame<55)
                {
                    AimAt(World.enemies[1].Center);
                    float sweep=(frame-28)/26f;
                    injected.yaw-=7.4f*Mathf.Pow(Mathf.Sin(Mathf.PI*sweep),2);
                    injected.pitch+=1.75f*Mathf.Sin(2*Mathf.PI*sweep);
                }
                if(frame==58){ReelMeter("stream"+n);injected.held=0;}
                if(frame==75)
                {
                    Require(!Me.Streaming && Stage.FlowCount==0 && sound.FiresPlaying("jetFlow")==0,"Струя завершена "+n);
                    AimAt(World.enemies[1].Center);injected.down=injected.held=Buttons.Use;
                }
                if(frame==76)injected.held=0;
                int extra=n==3?Mathf.CeilToInt((Rules.staff.stream.phoenix_max_s-Rules.staff.stream.flight_s)*ReelFPS):0;
                if(frame==99+extra)
                {
                    Require(Stage.FireFigures==1 && sound.IsPlaying(impactVoice[n]),"Фигура и звук "+n);
                    Shot("Hit-"+n);
                }
                if(frame==110+extra)Shot("Shape-"+n);
                if(frame<104+extra+Mathf.RoundToInt(ReelFPS*Rules.staff.stream.duration_s[n]))return;
                ReelMeter("ultimate"+n);
                if(n<3)
                {
                    Phase();ShowStaff(n,7.44f);
                    if(n==1)Angle(true);
                    return;
                }
                Me.record.bag=new InventoryState();
                Warp(new V(0,0,-2.36f),0,-18);
                subject=Sim.Scatter(Sim.Run.New(Kind.Potion,2),new V(.18f,1.08f,1.19f),new V(.16f,.315f,.391f));
                AimAt(subject.p);
                Next();return;
            }
            if(chapter==3)
            {
                ReelFrame(true);
                if(frame<52)AimAt(subject.p);
                if(frame==52)injected.held=injected.down=Buttons.Use;
                if(frame>=58 && frame<=84)injected.pitch=Mathf.Lerp(injected.pitch,-2,.153f);
                if(frame==87)injected.wheel=2;
                if(frame>=97 && frame<=116 && frame%3==1)injected.wheel=-2;
                if(frame==138)
                {
                    Require(Me.Held?.id==subject.item.id,"Хват в демо");
                    injected.held=0;injected.pitch=-7;
                }
                if(frame==151){injected.down=Buttons.Drop;}
                if(frame>=153 && frame<=201)
                {
                    var d=Sim.FindDrop(subject.item.id);
                    if(d!=null)AimAt(d.p);
                }
                if(frame<204)return;
                ReelMeter("beam");ReelFinish();
                Next();return;
            }
            if(chapter==4)
            {
                // All ten voices must remain independent and release, even after their
                // owners change the view or are interrupted.
                if(frame==1)
                {
                    ShowStaff(3,6.99f);
                    for(int i=1;i<10;i++)
                    {
                        var q=Sim.Join(new Profile{id="caster"+i,alias="Факел "+i});
                        q.Warp(new V((i-5)*.81f,Rules.layout.lower,8.48f),0);
                        q.record.bag=new InventoryState();
                        q.Bag.Add(Sim.Run.New(Kind.Staff,i%4,School.Fire),Sim.StackSize);
                        var to=World.enemies[1].Center-q.Eye(Rules);
                        Sim.Command(q.Id,new Intent{held=Buttons.Fire,down=Buttons.Fire,yaw=to.Heading,pitch=to.Pitch});
                    }
                    injected.held=injected.down=Buttons.Fire;
                }
                ReelFrame(false);
                if(frame==37)
                {
                    Require(World.players.Count==10 && Stage.FlowCount==10 &&
                        sound.FiresPlaying("coalBed")==10 && sound.FiresPlaying("jetFlow")==10,"Десять огнемётов");
                    Shot("Ten");Angle(true);
                }
                if(frame==49)
                {
                    Shot("TenBack");injected.held=0;
                    foreach(var q in World.players.Skip(1))Sim.Command(q.Id,default);
                }
                if(frame==62)
                {
                    Require(Stage.FlowCount==0 && sound.FiresPlaying("jetFlow")==0 &&
                            sound.FiresPlaying("jetScorch")==0,"Десять остановок");
                    ReelMeter("ten");
                    Done();
                }
            }
        }
    }
}
#endif
