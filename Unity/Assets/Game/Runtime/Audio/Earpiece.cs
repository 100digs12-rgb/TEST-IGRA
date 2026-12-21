using System;
using UnityEngine;
using Object=UnityEngine.Object;
using Abyss.Core;

namespace Abyss
{
    // One circular sound per remote speaker. Short silence after the last block keeps a
    // stopped talker from replaying old samples and bounds delay on a slow client.
    internal sealed class Earpiece : IDisposable
    {
        static readonly float[] Quiet=new float[Speech.Hz];
        static readonly float[] Padding=new float[Speech.Samples*6];
        readonly AudioClip ring;
        readonly AudioSource source;
        readonly GameApp app;
        // Match the exact ring slot being heard, including radio delay and packet gaps.
        readonly Vector2[] mouths=new Vector2[Speech.Hz/Speech.Samples];
        public Vector2 Shape=>playing && source && source.isPlaying?
            mouths[(source.timeSamples/Speech.Samples)%mouths.Length]:Vector2.zero;
        int write;
        bool playing,radio;
        float low,high,amplification=1;
        public int serial;
        public double heard;
        public bool Radio=>radio;
        public Earpiece(GameApp app,int player)
        {
            this.app=app;
            if(app.WithoutGraphics)return;
            var speaker=new GameObject("Голос "+player);
            speaker.transform.SetParent(app.transform,false);
            source=speaker.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=true;source.spatialize=false;
            source.dopplerLevel=0;source.spread=24;source.priority=12;
            source.minDistance=1.6f;source.maxDistance=app.Rules.test.voiceDistance;
            source.rolloffMode=AudioRolloffMode.Linear;
            ring=AudioClip.Create("Речь "+player,Speech.Hz,1,Speech.Hz,false);
            source.clip=ring;
        }
        public void Add(float[] values,bool portable,float rms,int sequence)
        {
            serial=sequence;heard=app.Now;
            if(!source){radio=portable;return;}
            int gap=(write-source.timeSamples+Speech.Hz)%Speech.Hz;
            bool start=!playing || radio!=portable || gap>Speech.Samples*11;
            if(start)
            {
                source.Stop();
                Array.Clear(mouths,0,mouths.Length);
                ring.SetData(Quiet,0);write=Speech.Samples*3;
                radio=portable;
                source.spatialBlend=radio?0:1;
                low=high=0;amplification=1;
            }
            int slot=write/Speech.Samples;
            mouths[slot]=app.MouthShape(values,rms);
            for(int i=1;i<=Padding.Length/Speech.Samples;i++)mouths[(slot+i)%mouths.Length]=Vector2.zero;
            float target=Mathf.Clamp(.118f/Mathf.Max(.014f,rms),.32f,3.8f);
            amplification=Mathf.Lerp(amplification,target,target<amplification?.8f:.07f);
            for(int i=0;i<values.Length;i++)
            {
                float v=values[i]*amplification;
                if(radio)
                {
                    low+=(v-low)*.094f;
                    high+=((v-low)-high)*.71f;
                    v=high*1.52f;
                }
                values[i]=v/(1+.38f*Mathf.Abs(v));
            }
            ring.SetData(values,write);
            write=(write+Speech.Samples)%Speech.Hz;
            ring.SetData(Padding,write);
            if(start)
            {
                source.volume=0;
                source.timeSamples=0;
                source.Play();playing=true;
            }
        }
        public void Position(PlayerState person)
        {
            if(!source || !playing)return;
            if(app.Now-heard>.24 || person==null || !person.connected || !person.Alive)
            {
                source.Stop();ring.SetData(Quiet,0);playing=false;
                return;
            }
            source.transform.position=person.Eye(app.Rules).U();
            var cfg=app.Config;
            source.volume=cfg.chat*(radio?cfg.radio:cfg.friends);
        }
        public void Dispose()
        {
            if(source){source.Stop();Object.Destroy(source.gameObject);}
            if(ring)Object.Destroy(ring);
        }
    }
}
