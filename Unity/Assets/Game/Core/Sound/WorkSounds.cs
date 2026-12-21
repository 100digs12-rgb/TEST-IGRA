using System;
using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    // Temporary in-game sounds, generated in memory on a worker. Keys match the event library.
    // Tone, brush and bandpass models are independent of frame rate and of the gameplay RNG.
    public static partial class WorkSounds
    {
        public const int Hz=24000;
        const int Mask=4095;
        static readonly float[] wave=MakeWave();
        static float[] MakeWave()
        {
            var w=new float[Mask+1];
            for(int i=0;i<w.Length;i++)w[i]=Sin(i*2*PI/w.Length);
            return w;
        }
        static float Osc(double phase)=>wave[(int)(phase*(Mask+1))&Mask];
        enum Voice { Round, Reed, Bell, Pluck, Teeth, Animal, String }
        sealed class Bed
        {
            readonly float[] track;
            Dice dice;
            public Bed(float duration,int seed)
            {
                track=new float[(int)Round(duration*Hz)];
                dice=new Dice(seed);
            }
            public float R(float min,float max)=>dice.Range(min,max);
            static float Shape(float t,float fade,float bite)
            {
                float a=Min(t/bite,1)*Min((1-t)*13,1);
                float tail=1-t;
                return a*(tail+(1-tail)*(1-fade))*(1-fade*t);
            }
            public void Note(float start,float length,float f0,float f1,float gain,Voice voice=Voice.Round,
                float attack=.014f,float fade=.89f,float tremolo=0)
            {
                int begin=(int)Round(start*Hz),n=(int)Round(length*Hz);
                float rise=Math.Clamp(attack/length,.002f,.65f);
                double phase=0;
                for(int j=0;j<n;j++)
                {
                    float t=(float)j/n,seconds=(float)j/Hz;
                    float freq=f0+(f1-f0)*(t*(2-t));
                    phase+=freq/Hz;
                    float env=Shape(t,fade,rise);
                    float v=voice switch{
                        Voice.Reed=>.81f*Osc(phase+.023f*Osc(seconds*4.7f))+.19f*Osc(phase*2)+.066f*Osc(phase*3.017),
                        Voice.Bell=>Osc(phase+.028*Osc(seconds*3.3))+.42f*Osc(phase*2.013)*(1-t)+.137f*Osc(phase*5.064)*(1-t),
                        Voice.Pluck=>Osc(phase)+(.38f*Osc(phase*2)+.22f*Osc(phase*3))*(1-t)*(1-t),
                        Voice.Teeth=>Osc(phase+.21*Osc(phase*5.01))+.38f*Osc(phase*2.891)+.15f*Osc(phase*8.435),
                        Voice.Animal=>.83f*Osc(phase+.115f*Osc(phase*1.873)+.15f*Osc(seconds*11.372))
                            +.48f*Osc(phase*2.846+.245f*Osc(seconds*5.1))+.2f*Osc(phase*4.2),
                        Voice.String=>.59f*Osc(phase)+.36f*Osc(phase*.993)+.25f*Osc(phase*2.012)+.13f*Osc(phase*2.998),
                        _=>Osc(phase)
                    };
                    if(tremolo>0)v*=.59f+.41f*Osc(seconds*tremolo);
                    track[(begin+j)%track.Length]+=v*gain*env;
                }
            }
            public void Air(float start,float length,float low,float high,float volume,
                float attack=.008f,float fade=.92f,float tremolo=0)
            {
                int begin=(int)Round(start*Hz),n=(int)Round(length*Hz);
                float large=0,small=0,mid=0;
                float af=1-Exp(-2*PI*high/Hz),bf=1-Exp(-2*PI*low/Hz);
                float rise=Math.Clamp(attack/length,.002f,.65f);
                for(int i=0;i<n;i++)
                {
                    float t=(float)i/n;
                    float r=dice.Unit()*2-1;
                    large+=af*(r-large);mid+=af*(large-mid);
                    small+=bf*(mid-small);
                    float v=(mid-small)*Shape(t,fade,rise);
                    if(tremolo>0)v*=.56f+.44f*Osc(i*(double)tremolo/Hz);
                    track[(begin+i)%track.Length]+=volume*v;
                }
            }
            public float[] Finish(float level=.146f,float peak=.78f)
            {
                float max=0;double sum=0;
                foreach(float v in track){max=Max(max,Abs(v));sum+=v*v;}
                if(max<.000001f)throw new InvalidOperationException("Пустая дорожка");
                float scale=Min(peak/max,level/(float)Math.Sqrt(sum/track.Length));
                for(int i=0;i<track.Length;i++)track[i]*=scale;
                return track;
            }
        }

        public static Dictionary<string,float[]> Build()
        {
            var bank=new Dictionary<string,float[]>();
            void Make(string key,float seconds,Action<Bed> lay,float rms=.132f)
            {
                var clip=new Bed(seconds,734864+bank.Count*74);
                lay(clip);bank.Add(key,clip.Finish(rms));
            }
            Make("hop",.258f,b=>{
                b.Air(0,.204f,540,4700,.72f,.046f);
                b.Note(.026f,.21f,116,253,.122f,Voice.Reed,.027f);
            });
            Make("breath",1.397f,b=>{
                b.Air(0,.486f,440,2310,.51f,.28f,.22f);
                b.Air(.503f,.86f,286,1270,.94f,.205f,.67f,3.8f);
                b.Note(.584f,.65f,182,91,.034f,Voice.Reed,.213f,.56f);
            },.091f);
            Make("yawn",1.43f,b=>{
                b.Note(.026f,1.37f,169,96,.31f,Voice.Reed,.408f,.37f,2.38f);
                b.Note(.351f,.92f,184,111,.15f,Voice.Round,.26f,.31f);
                b.Air(.092f,1.287f,220,1475,.93f,.57f,.44f);
            });
            Make("pain",.405f,b=>{
                b.Note(0,.32f,247,83,.51f,Voice.Animal,.032f);
                b.Air(.001f,.404f,384,3469,.85f,.019f);
                b.Note(.014f,.205f,79,44,.4f);
            });
            Make("faint",1.36f,b=>{
                b.Note(0,1.34f,211,47,.35f,Voice.Animal,.124f,.45f);
                b.Note(.08f,1.25f,580,195,.13f,Voice.String,.13f,.61f);
                b.Air(.05f,1.19f,325,1616,.53f,.245f,.49f);
            });
            Make("bell",1.01f,b=>b.Note(0,1,1186,1186,.62f,Voice.Bell,.002f));
            Make("tingle",.467f,b=>{
                b.Note(.001f,.325f,2048,2020,.34f,Voice.Teeth,.001f);
                b.Note(.19f,.275f,2885,2875,.19f,Voice.Bell,.002f);
            },.094f);
            Make("soup",.424f,b=>{
                for(int i=0;i<11;i++)
                {
                    float at=i*.033f,f=b.R(250,666);
                    b.Note(at,.077f,f,f*1.887f,b.R(.035f,.09f),Voice.Round,.013f);
                }
                b.Air(0,.42f,559,4655,.22f,.13f,.6f);
            });
            Make("board",.33f,b=>{
                b.Air(0,.23f,254,4390,.6f,.001f,.98f);
                b.Note(.001f,.317f,228,167,.52f,Voice.Pluck,.001f);
                for(int i=0;i<5;i++)b.Air(.013f+i*.009f,.056f,1734,7501,b.R(.15f,.7f),.002f);
            });
            Make("snap",.077f,b=>{
                b.Note(0,.074f,1184,374,.39f,Voice.Teeth,.001f);
                b.Air(0,.053f,1561,7640,.92f,.001f);
            },.106f);
            Make("whip",.384f,b=>{
                b.Air(0,.381f,550,5441,.94f,.169f,.48f);
                b.Note(.006f,.303f,365,136,.093f,Voice.Round,.11f,.48f);
            });
            Make("thud",.548f,b=>{
                b.Note(0,.423f,122,36,.57f,Voice.Pluck,.004f);
                b.Note(.009f,.537f,63,38,.51f,Voice.Round,.041f);
                b.Air(.004f,.307f,54,1322,1.3f,.004f);
                b.Air(.045f,.095f,651,6931,.37f);
            });
            Make("rustle",.613f,b=>b.Air(.012f,.58f,552,5520,.71f,.148f,.33f,8));
            Devices(Make);Foes(Make);Charms(Make);
            Score(bank);
            Factories(Make);
            return bank;
        }
    }
}
