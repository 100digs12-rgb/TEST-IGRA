using System;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void VoiceTests()
    {
        const int n=Speech.Samples;
        var mono=new float[n];
        var values=new float[n];
        var bytes=new byte[Speech.Bytes];
        double worst=99;
        foreach(int rate in new[]{8000,16000,22050,24000,44100,48000,96000})foreach(int channels in new[]{1,2})
        {
            float[] sample=new float[rate/50*channels];
            for(int j=0;j<sample.Length;j++)
            {
                double phase=Math.PI*2*(j/channels)/rate;
                sample[j]=(float)(Math.Sin(phase*251)*.49+Math.Sin(phase*689)*.24+Math.Cos(phase*1300)*.113);
            }
            float level=Speech.Downmix(sample,channels,mono);
            var data=Speech.Write(mono,1234567,channels==1,bytes);
            Check(Speech.Read(data,values,out int id,out bool r,out float rms) && id==1234567 && r==(channels==1) &&
                level>.28 && level<.57 && Math.Abs(level-rms)<.005f,"speaking level");
            double error=0;
            for(int j=0;j<n;j++)error+=(values[j]-mono[j])*(values[j]-mono[j]);
            worst=Math.Min(worst,10*Math.Log10(level*level*n/error));
            Check(data.Count==168 && data.Count<n*2*.27,"packet size");
        }
        Check(worst>25,"voice quality "+worst);
        var silent=Speech.Write(new float[n],1,false,bytes);
        Check(Speech.Read(silent,values,out _,out _,out float mean) && mean==0,"silence");
        var bad=new float[n];
        bad[12]=float.NaN;bad[7]=float.NegativeInfinity;bad[98]=50f;bad[127]=-2;
        Check(Speech.Downmix(bad,1,mono)>0 && mono.All(x=>x>=-1&&x<=1),"invalid capture samples");
        var packet=Speech.Write(bad,3,true,bytes);
        Check(Speech.Read(packet,values,out _,out _,out _) && values.All(x=>x>=-1&&x<=1),"no overshoot");
        for(int i=1;i<Speech.Bytes;i++)
            Check(!Speech.Read(new ArraySegment<byte>(bytes,0,i),values,out _,out _,out _),"voice length "+i);
        foreach(int i in new[]{0,7,Speech.Bytes-1})
        {
            byte keep=packet[i];packet[i]=255;
            Check(!Speech.Read(packet,values,out _,out _,out _),"bad voice header "+i);packet[i]=keep;
        }
        var sim=Fresh();
        var p=sim.Players[0];
        sim.Voice(p,0,true);sim.Advance(.05);
        Check(!p.speaking,"silent");
        sim.Voice(p,.182f,false);sim.Advance(.05);
        Check(p.speaking,"voice");sim.Advance(.2);Check(!p.speaking,"end");
        Console.WriteLine($"Voice: mono {Speech.Hz} Hz, 20 ms, {Speech.Bytes} bytes, test signal SNR >= {worst:F1} dB");
    }
}
