using System;

namespace Abyss.Core
{
    // Framed mono IMA ADPCM. Each 20 ms datagram starts with a predictor and a fresh index.
    // Lost, late or reordered packets do not damage any following samples.
    public static class Speech
    {
        public const int Hz=16000, Samples=320, Bytes=8+Samples/2;
        // Normalized first-difference energy weights the high end of a 16 kHz block.
        public static float Roundness(float[] samples)
        {
            float power=0,edge=0;
            for(int i=1;i<samples.Length;i++)
            {
                float v=samples[i],d=v-samples[i-1];
                power+=v*v;edge+=d*d;
            }
            return power>.0001f && float.IsFinite(power)?Math.Clamp(1.13f-MathF.Sqrt(edge/power)*1.84f,0,1):0;
        }
        const int Flag=0x5c;
        static readonly int[] Change={-1,-1,-1,-1,2,4,6,8};
        static readonly int[] Step={
            7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,66,73,80,88,97,
            107,118,130,143,157,173,190,209,230,253,279,307,337,371,408,449,494,544,598,658,724,
            796,876,963,1060,1166,1282,1411,1552,1707,1878,2066,2272,2499,2749,3024,3327,3660,4026,
            4428,4871,5358,5894,6484,7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,
            18500,20350,22385,24623,27086,29794,32767
        };
        static int Pcm(float a)=>float.IsFinite(a)?(int)MathF.Round(Math.Clamp(a,-1,1)*32767):0;
        static void Advance(int code,ref int predicted,ref int index)
        {
            int step=Step[index],delta=step>>3;
            if((code&4)!=0)delta+=step;
            if((code&2)!=0)delta+=step>>1;
            if((code&1)!=0)delta+=step>>2;
            predicted=Math.Clamp(predicted+((code&8)==0?delta:-delta),-32768,32767);
            index=Math.Clamp(index+Change[code&7],0,88);
        }
        public static ArraySegment<byte> Write(float[] mono,int sequence,bool radio,byte[] buffer)
        {
            if(mono==null || mono.Length!=Samples || sequence<=0 || buffer==null || buffer.Length<Bytes)
                throw new ArgumentException("Неверный размер голосового блока");
            int first=Pcm(mono[0]),index=0,distance=0;
            for(int j=1;j<=6;j++)distance+=Math.Abs(Pcm(mono[j])-Pcm(mono[j-1]));
            while(index<88 && Step[index]<distance/6)index++;
            buffer[0]=(byte)(Flag+(radio?1:0));
            for(int j=0;j<4;j++)buffer[1+j]=(byte)(sequence>>(8*j));
            buffer[5]=(byte)first;buffer[6]=(byte)(first>>8);buffer[7]=(byte)index;
            int predicted=first;
            for(int i=1;i<Samples;i++)
            {
                int delta=Pcm(mono[i])-predicted;
                int code=delta<0?8:0,amp=Math.Abs(delta),step=Step[index];
                if(amp>=step){code|=4;amp-=step;}
                if(amp>=(step>>1)){code|=2;amp-=step>>1;}
                if(amp>=(step>>2))code|=1;
                Advance(code,ref predicted,ref index);
                int at=8+((i-1)>>1);
                if((i&1)==1)buffer[at]=(byte)code;
                else buffer[at]|=(byte)(code<<4);
            }
            return new ArraySegment<byte>(buffer,0,Bytes);
        }
        public static bool Read(ArraySegment<byte> packet,float[] mono,out int sequence,out bool radio,out float rms)
        {
            sequence=0;radio=false;rms=0;
            if(packet.Count!=Bytes || mono==null || mono.Length!=Samples ||
                (packet[0]&254)!=Flag || packet[7]>88 || (packet[Bytes-1]&240)!=0)return false;
            sequence=packet[1]|(packet[2]<<8)|(packet[3]<<16)|(packet[4]<<24);
            if(sequence<=0)return false;
            radio=(packet[0]&1)!=0;
            int predicted=(short)(packet[5]|packet[6]<<8),index=packet[7];
            float sum=0;
            for(int i=0;i<Samples;i++)
            {
                if(i!=0)
                {
                    int pair=packet[8+((i-1)>>1)];
                    Advance((i&1)==1?pair&15:pair>>4,ref predicted,ref index);
                }
                float v=predicted*(1f/32768);
                sum+=v*v;mono[i]=v;
            }
            rms=MathF.Sqrt(sum/Samples);
            return true;
        }

        // Rectangular integration across each destination sample, including non-integer rate ratios.
        public static float Downmix(float[] raw,int channels,float[] mono)
        {
            if(channels<1 || raw==null || raw.Length<channels || raw.Length%channels!=0 || mono==null || mono.Length!=Samples)
                throw new ArgumentException("Неверные параметры микрофона");
            int samples=raw.Length/channels;
            double sum=0;
            for(int i=0;i<Samples;i++)
            {
                int begin=i*samples,end=begin+samples;
                float mix=0;
                for(int s=begin/Samples;s*Samples<end;s++)
                {
                    float sample=0;
                    for(int c=0;c<channels;c++)sample+=raw[s*channels+c];
                    int weight=Math.Min(end,(s+1)*Samples)-Math.Max(begin,s*Samples);
                    mix+=weight*sample;
                }
                float value=mix/(samples*channels);
                mono[i]=float.IsFinite(value)?Math.Clamp(value,-1,1):0;
                sum+=mono[i]*mono[i];
            }
            return MathF.Sqrt((float)(sum/Samples));
        }
    }
}
