using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    static partial void TerrainTests(string[] args)
    {
        int count=args.Contains("stress")?1200:40;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        int retries=0,fallbacks=0;
        var beasts=new int[3];
        var entries=new HashSet<int>();
        for(int i=-1;i<count;i++)
        {
            var f=Architect.Generate(rules,i,out var space,attempts:i<0?0:10);
            if(i<0){Check(f.fallback,"reserve");continue;}
            if(f.fallback)fallbacks++;
            retries+=f.attempt-1;
            beasts[f.beast]++;
            entries.Add(f.entrance);
            Check(f.cells.Length==16 && f.Start.Degree()>=2 && f.Start.Degree()<=4 && f.entrance<4 && f.Start.hall==Hall.Entrance,"perimeter");
            Check(f.links.Length>=16 && space.Ramps.Count>=2 && f.Connected(),"loops");
            Check(!f.Excluded(f.chamber) && !f.Excluded(f.toys) && f.chamber!=f.toys && f.arcade!=f.entrance,"objectives");
            Check(f.cells.Count(c=>c.hall==Hall.Toys)==1 && f.cells.Count(c=>c.hall==Hall.Chamber)==1,"single encounter");
            if(i<10 || args.Contains("paths"))
            {
                var routes=new Walkways(space,f,rules.layout);
                Check(routes.Covers(f),"inaccessible "+i);
                var list=new List<V>();
                foreach(var cell in f.cells)
                {
                    Check(routes.Find(cell.p,rules.layout.Cabin,list),"lost patrol "+i);
                    Check(list.Count>0 && V.Distance(list.Last(),rules.layout.Cabin)<1,"end at lift");
                }
            }
            if(i<18)
            {
                var copy=Architect.Generate(rules,i,out _);
                string json=JsonConvert.SerializeObject(f);
                Check(json==JsonConvert.SerializeObject(copy),"identical seeds");
                var transmitted=JsonConvert.DeserializeObject<FloorPlan>(json);
                Check(Architect.Validate(rules,transmitted,out _,out _),"received plan");
            }
            var empty=new List<PlayerState>();var floor=new List<Drop>();var monsters=new List<Enemy>();
            int sealedCount=0;
            for(int j=0;j<f.links.Length;j++)
            {
                if(!f.CanCollapse(j,empty,floor,monsters))continue;
                V here=f.links[j].Center(f);
                var p=new PlayerState();p.record.hp=100;p.Warp(here,0);
                Check(!f.CanCollapse(j,new[]{p},floor,monsters),"protect players");
                Check(!f.CanCollapse(j,empty,new[]{new Drop{p=here}},monsters),"protect lost souls");
                f.links[j].blocked=true;sealedCount++;
                Check(f.Connected(),"evacuation after collapse");
                if(sealedCount==rules.test.collapseCount)break;
            }
            Check(sealedCount==rules.test.collapseCount && f.Connected(),"redundant network");
        }
        foreach(int side in new[]{3,5,6}) Check(Architect.Generate(rules,619,out _,side).side==side,"size "+side);
        Check(fallbacks==0 && entries.Count==4 && beasts.Min()>0,"variety");
        Console.WriteLine($"Factory | {count} seeds ({string.Join("/",beasts)}) | {retries} retries | {fallbacks} unexpected backups | {watch.Elapsed.TotalSeconds:F2}s");
        TravelTests(args);
    }
    static partial void TravelTests(string[] args);
}
