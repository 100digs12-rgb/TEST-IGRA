#if ABYSS_QA
using System;
using UnityEngine;

namespace Abyss
{
    // Attach only to this game's AudioListener in the mix test. Compute power and erase each
    // output buffer before the hardware can play it. Never retain the waveform.
    public sealed class MutedProbe : MonoBehaviour
    {
        readonly object gate=new object();
        int frames;
        float peak;
        double l,r;
        void OnAudioFilterRead(float[] samples,int channels)
        {
            double a=0,b=0;float m=0;
            for(int i=0;i<samples.Length;i+=channels)
            {
                float x=samples[i],y=channels==1?0:samples[i+1];
                a+=x*x;b+=y*y;m=Math.Max(m,Math.Max(Math.Abs(x),Math.Abs(y)));
            }
            Array.Clear(samples,0,samples.Length);
            lock(gate)
            {
                frames+=samples.Length/channels;
                l+=a;r+=b;peak=Math.Max(peak,m);
            }
        }
        public void Take(out int n,out float maximum,out double left,out double right)
        {
            lock(gate)
            {
                n=frames;frames=0;
                maximum=peak;peak=0;left=l;right=r;l=r=0;
            }
        }
    }
}
#endif
