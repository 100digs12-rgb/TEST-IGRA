#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        int nearCount,airCount,sampleIndex;
        bool sawSpeaker;
        double speakAt;
        readonly float[] toneBuffer=new float[Speech.Samples];
        partial void HeardQA(int player,bool radio,float rms)
        {
            if(suite!="team")return;
            Require(!Config.micEnabled && !capture && rms>.047f && rms<.086f,"Декодирование записи");
            if(radio)airCount++;else nearCount++;
        }
        void VoiceReview(int k)
        {
            if(World.players.Exists(p=>p.Id!=LocalId && p.speaking))sawSpeaker=true;
            bool portable=k==7 || k==9;
            bool talk=seat==1 && (k==1 || k==7) || seat==0 && (k==2 || k==9);
            injected.held&=~(Buttons.Voice|Buttons.Radio);
            if(k==10 && !once && Elapsed<.08)
            {
                TeamLog($"Речь рядом {nearCount} пак. | радио {airCount} пак. | говорящий {sawSpeaker}");
                once=true;
            }
            if(!talk || Elapsed>1.9f){speakAt=0;return;}
            injected.held|=portable?Buttons.Radio:Buttons.Voice;
            if(Elapsed<.2f)return;
            if(speakAt==0)speakAt=Now;
            for(int j=0;j<4 && Now>=speakAt;j++)
            {
                speakAt+=.02;
                for(int i=0;i<toneBuffer.Length;i++)
                {
                    float t=(sampleIndex++)/(float)Speech.Hz;
                    toneBuffer[i]=.085f*Mathf.Sin(2*Mathf.PI*(248+seat*113)*t)+.037f*Mathf.Cos(2*Mathf.PI*837*t);
                }
                SendSpeech(toneBuffer,portable,.0655f);
            }
        }
    }
}
#endif
