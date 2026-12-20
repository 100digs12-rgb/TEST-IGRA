using System;
using System.Linq;
using System.Diagnostics;
using Abyss.Core;

internal static partial class Probe
{
    static void ScoreTests()
    {
        var clock=Stopwatch.StartNew();
        var built=WorkSounds.Build();
        clock.Stop();
        int n=0;
        foreach(var (name,values) in built)
        {
            n+=values.Length;
            Check(values.Length>=1200 && values.All(x=>float.IsFinite(x)&&Math.Abs(x)<=.81f),"real samples and peak "+name);
            double rms=Math.Sqrt(values.Average(x=>x*x));
            Check(rms>.017f && rms<.22f,"reasonable level "+name+" "+rms);
            if(name is "baseMusic" or "abandoned" or "elevatorMusic" or "pursuit" or "foundry" or "engine" or "musicBox" or "rataplan" or "quickstep")
                Check(Math.Abs(values[^1]-values[0])<.044f,"loop discontinuity "+name+" "+Math.Abs(values[^1]-values[0]));
            if(name is "quickstep" or "rataplan")
            {
                int rate=name=="rataplan"?12:5;
                double Power(int offset)
                {
                    double sum=0;
                    for(int i=0;i<240;i++)sum+=values[offset+i]*values[offset+i];
                    return sum;
                }
                for(int i=0;i<2*rate;i++)
                {
                    int at=(2*i+1)*WorkSounds.Hz/(2*rate);
                    Check(Power(at+15)>2*Power(at-260),"percussion at stick contact "+name+" "+i);
                }
            }
        }
        Check(built.Count>45 && built["elevatorMusic"].Length>WorkSounds.Hz*30,"complete score");
        Console.WriteLine($"Audio: {built.Count} generated clips, {n/(double)WorkSounds.Hz:F1}s, {n*4/1e6:F1}MB, {clock.ElapsedMilliseconds}ms");
    }
}
