using System;
using UnityEngine;
using Abyss.Core;
using static Abyss.Ink;

namespace Abyss
{
    // Never open a microphone merely because the game, settings, or a lobby was opened.
    // The local test displays a meter only and does not send audio.
    public sealed partial class GameApp
    {
        AudioClip capture;
        string device;
        string[] sources=Array.Empty<string>();
        double refreshDevices,checkEnds,micStarted,canRetry;
        int readPoint,perFrame;
        float[] raw;
        readonly float[] mono=new float[Speech.Samples];
        float meter,demoSpeech;
        internal bool VoicePreview=>DeveloperProfile && Sim?.Testing==true && demoSpeech>0;
        Vector2 localSpeech;
        double sampled;
        internal Vector2 Articulation(int id,float dt)
        {
            if(id!=LocalId)return speakers.TryGetValue(id,out var ear)?ear.Shape:Vector2.zero;
            if(VoicePreview)
            {
                float t=demoSpeech;
                return new Vector2(Mathf.Max(0,.35f+.44f*Mathf.Sin(21*t)+.21f*Mathf.Sin(7*t)),
                    .5f+.5f*Mathf.Sin(9*t));
            }
            return sending && Now-sampled<.09?localSpeech:Vector2.zero;
        }
        internal Vector2 MouthShape(float[] samples,float rms)
        {
            float open=Mathf.Sqrt(VoicePower(Mathf.Max(0,rms-.0035f)));
            return open>0?new Vector2(open,Speech.Roundness(samples)):Vector2.zero;
        }
        bool sending,usingRadio;
        bool Testing=>checkEnds>Now;
        void ListMicrophones()
        {
            if(Now<refreshDevices)return;
            refreshDevices=Now+3;
            try { sources=IsQA?Array.Empty<string>():Microphone.devices; }
            catch(Exception){sources=Array.Empty<string>();}
        }
        void MicrophoneProblem()
        {
            EndMicrophoneCheck();canRetry=Now+4;refreshDevices=Now+1;
            Notify("Нет доступа к микрофону. Проверьте устройство в настройках звука.",5);
        }
        void BeginRecording()
        {
            ListMicrophones();
            if(IsQA || sources.Length==0){MicrophoneProblem();return;}
            device=string.IsNullOrEmpty(Config.microphone)?sources[0]:Config.microphone;
            if(Array.IndexOf(sources,device)<0){MicrophoneProblem();return;}
            Microphone.GetDeviceCaps(device,out int min,out int max);
            int hz=max==0?Speech.Hz:Math.Clamp(Speech.Hz,Math.Max(1,min),max);
            capture=Microphone.Start(device,true,2,hz);
            if(!capture){MicrophoneProblem();return;}
            readPoint=0;micStarted=Now;
            perFrame=(int)Math.Round(capture.frequency/50d);
            if(perFrame<80 || perFrame>7680 || capture.channels<1 || capture.channels>16)
            {MicrophoneProblem();return;}
            raw=new float[capture.channels*perFrame];
        }
        void StopRecording()
        {
            if(capture)
            {
                try {Microphone.End(device);} catch(Exception) {}
                Destroy(capture);
            }
            capture=null;readPoint=0;meter=0;device=null;sending=false;usingRadio=false;
            if(raw!=null)Array.Clear(raw,0,raw.Length);
            Array.Clear(mono,0,mono.Length);
        }
        partial void EndMicrophoneCheck()
        {
            checkEnds=0;StopRecording();
        }
        void MicrophoneFrame()
        {
            if(IsQA || !Config.micEnabled || !Focused || quitting)
            {
                if(capture || checkEnds!=0)EndMicrophoneCheck();
                return;
            }
            if(checkEnds>0 && !Testing)EndMicrophoneCheck();
            bool can=CanPlay && Me.Alive && !World.lift.LockMovement;
            bool portable=can && Sim.Run.radio && Input.Held(17);
            bool press=can && (portable || Input.Held(18));
            if(!press && !Testing)
            {
                if(capture)StopRecording();
                return;
            }
            if(Now<canRetry)return;
            try
            {
                if(!capture)BeginRecording();
                if(!capture)return;
                int at=Microphone.GetPosition(device);
                if(at<0 || Now-micStarted>1.3 && !Microphone.IsRecording(device)){MicrophoneProblem();return;}
                sending=press && !Testing;
                usingRadio=portable;
                int count=(at-readPoint+capture.samples)%capture.samples;
                if(count>perFrame*8)
                {
                    count=perFrame*3;
                    readPoint=(at-count+capture.samples)%capture.samples;
                }
                while(count>=perFrame)
                {
                    if(!capture.GetData(raw,readPoint)){MicrophoneProblem();return;}
                    readPoint=(readPoint+perFrame)%capture.samples;
                    count-=perFrame;
                    float rms=Speech.Downmix(raw,capture.channels,mono);
                    meter=Mathf.Max(meter*.87f,VoicePower(rms));
                    if(sending)
                    {
                        localSpeech=MouthShape(mono,rms);sampled=Now;
                        if(World.Online()>1)SendSpeech(mono,usingRadio,rms);
                    }
                }
            }
            catch(Exception){MicrophoneProblem();}
        }
        partial void MicrophoneUi(float x,float y)
        {
            ListMicrophones();
            if(sources.Length==0)
            {
                ink.Text("Нет доступных устройств",x,y,502,39,19,faint,L);
                ink.Text("Подключите микрофон для проверки",x,y+41,502,35,17,faint,L);
                return;
            }
            int pick=Array.IndexOf(sources,Config.microphone)+1;
            bool lost=pick==0 && !string.IsNullOrEmpty(Config.microphone);
            string label=lost?"Недоступен":pick==0?"По умолчанию":sources[pick-1];
            if(Spinner(x,y,"Устройство",label,ref pick,sources.Length+1))
            {
                EndMicrophoneCheck();canRetry=0;
                Config.microphone=pick==0?"":sources[pick-1];
            }
            ink.Text((string.IsNullOrEmpty(Config.microphone)?sources[0]:Config.microphone),
                x,y+43,505,33,16,lost?red:faint,L,false,null,false,true,0,true);
            if(ink.Button(Testing?"Остановить":"Проверить",x,y+86,211,38,Testing,!lost,18))
            {
                if(Testing)EndMicrophoneCheck();
                else {canRetry=0;checkEnds=Now+7;}
            }
            for(int i=0;i<22;i++)
                ink.Rect(x+241+i*12,y+94,8,22,meter*22>i?(i<15?aqua:i<20?honey:red):brown);
            ink.Text(Testing?"Говорите. Звук виден на шкале и остаётся у вас.":"Микрофон работает при удержании клавиши",
                x,y+135,505,38,16,Testing?cream:faint,L,true,null,false,true,0,true);
        }
        void VoiceIndicators()
        {
            if(IsMenu || Me==null || Paused || Me.panel!=Panel.None || !Ready)return;
            float y=102;
            if(sending)
            {
                ink.Frame(25,y,144,30,brass,A(night,.78f),6,1);
                ink.Text(usingRadio?"Рация":"Голос",34,y+1,70,26,16,honey,L);
                for(int i=0;i<7;i++)ink.Rect(106+i*8,y+9,5,12,meter*7>i?aqua:brown);
                y+=34;
            }
            foreach(var pair in speakers)
            {
                if(y>ink.Y+71 || Now-pair.Value.heard>.24)continue;
                var who=World.Player(pair.Key);
                if(who?.speaking!=true || !who.Alive)continue;
                string prefix=pair.Value.Radio?"Рация   ":"Рядом   ";
                ink.Frame(25,y,216,30,brass,A(night,.78f),6,1);
                ink.Text(prefix+who.record.name,33,y+1,200,26,16,cream,L,true,null,false,true,0,true);
                y+=34;
            }
        }
    }
}
