using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static partial void ContinueTests(string[] args)
    {
        foreach(int hz in new[]{30,60,120})
        {
            var episodes=new Episodes(44445);
            var events=new HashSet<Episode>();
            Episode prev=Episode.Rest;
            for(int i=0;i<100;i++)
            {
                int ticks=0;
                while(episodes.scene==Episode.Rest && ticks<26*hz)
                {
                    ticks++;
                    episodes.Advance(1f/hz);
                }
                Check(episodes.scene!=prev && ticks>=12*hz-1 && ticks<=25*hz+1,"event "+ticks+"/"+hz);
                events.Add(prev=episodes.scene);
                float duration=Episodes.Duration(prev);
                int active=0;
                while(episodes.scene!=Episode.Rest && active<6*hz){episodes.Advance(1f/hz);active++;}
                Check(Math.Abs((double)active/hz-duration)<=1.05/hz,"menu clip length");
            }
            Check(events.Count==7,"all 7 events");
        }
        Console.WriteLine("Menu | 7 episodes, 12–25 second pauses, no repeats (30/60/120 Hz)");
        LoopTests(args);
    }
    static partial void LoopTests(string[] args);
}
