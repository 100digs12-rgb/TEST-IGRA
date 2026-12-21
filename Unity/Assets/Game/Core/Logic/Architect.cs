using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace Abyss.Core
{
    // One random stream for the building, another for occupants. Retrying a layout never re-rolls the beast.
    public static partial class Architect
    {
        public const int ReserveSeed=219421;
        public static FloorPlan Generate(Rules rules,int seed,out Space space,int side=0,int attempts=10,
            Func<FloorPlan,Space,bool> finalCheck=null)
        {
            side=side==0?rules.test.factorySide:side;
            if(side<3 || side>6)throw new ArgumentOutOfRangeException(nameof(side));
            var random=new Dice(seed);
            int beast=random.Roll(3);
            for(int i=0;i<attempts;i++)
            {
                var f=Draft(rules,(int)random.Next(),side,beast);
                if(f==null)continue;
                f.attempt=i+1;
                if(Validate(rules,f,out space,out _) && (finalCheck==null || finalCheck(f,space)))return f;
            }
            // The reserve is made out of the same modules with fixed seed, covered by a separate regression test.
            var backup=Draft(rules,ReserveSeed,4,beast);
            string error="Структура";
            if(backup==null || !Validate(rules,backup,out space,out error) || finalCheck!=null && !finalCheck(backup,space))
                throw new InvalidOperationException("Недоступен резервный маршрут фабрики. "+error);
            backup.fallback=true;backup.attempt=attempts+1;
            return backup;
        }

        static FloorPlan Draft(Rules r,int seed,int side,int beast)
        {
            var random=new Dice(seed);
            int n=side*side;
            var f=new FloorPlan{seed=seed,side=side,entrance=random.Roll(side),beast=beast,
                pitch=r.test.modulePitch,width=r.test.doorWidth,height=r.test.factoryHeight,cells=new Cell[n]};
            V origin=r.layout.Gate-6.5f*V.Forward-f.entrance*f.pitch*V.Right;
            var edges=new List<Link>();
            for(int i=0;i<n;i++)
            {
                int x=i%side,z=i/side;
                f.cells[i]=new Cell{index=i,w=6+random.Roll(5)*.62f,d=5.8f+random.Roll(5)*.58f,design=random.Roll(4),
                    p=origin+new V(x*f.pitch,0,-z*f.pitch)};
                if(x<side-1)edges.Add(new Link{a=i,b=i+1,side=1});
                if(z<side-1)edges.Add(new Link{a=i,b=i+side,side=2});
            }
            var parent=Enumerable.Range(0,n).ToArray();
            int Root(int node){while(parent[node]!=node)node=parent[node];return node;}
            var links=new List<Link>();
            void Connect(Link e)
            {
                links.Add(e);
                parent[Root(e.a)]=Root(e.b);
                f.cells[e.a].doors|=1<<e.side;
                f.cells[e.b].doors|=1<<((e.side+2)&3);
            }
            // Keep at least one real dead end on the far edge and always at least two ways out of the lift hall.
            int dead=n-side+(random.Roll(2)==0?0:side-1);
            random.Shuffle(edges);
            int wanted=2+random.Roll(2);
            foreach(var e in edges)
                if(e.Other(f.entrance)>=0 && f.Start.Degree()<wanted)Connect(e);
            foreach(var e in edges)
            {
                if(e.Other(f.entrance)>=0 || Root(e.a)==Root(e.b))continue;
                if(e.Other(dead)>=0 && f.cells[dead].Degree()!=0)continue;
                Connect(e);
            }
            foreach(var e in edges)
            {
                if(links.Count>=n-1+r.test.extraLinks)break;
                if(e.Other(dead)>=0 || links.Contains(e) || e.Other(f.entrance)>=0)continue;
                Connect(e);
            }
            f.links=links.ToArray();
            if(!f.Connected() || f.links.Length<n)return null;
            int[] distances=Enumerable.Repeat(n,n).ToArray();
            distances[f.entrance]=0;
            for(int i=0;i<n;i++)
                foreach(var e in f.links)
                {
                    distances[e.a]=Math.Min(distances[e.a],distances[e.b]+1);
                    distances[e.b]=Math.Min(distances[e.b],distances[e.a]+1);
                }
            var candidates=Enumerable.Range(0,n).Where(i=>distances[i]>=2 && f.cells[i].Degree()<4).ToList();
            random.Shuffle(candidates);
            if(candidates.Count<2)return null;
            f.chamber=candidates.OrderByDescending(i=>Math.Min(distances[i],side)).First();
            f.toys=candidates.Where(i=>i!=f.chamber).OrderByDescending(i=>Math.Min(V.Planar(f.cells[i].p,f.Arena.p),2.1f*f.pitch)).First();
            f.Start.hall=Hall.Entrance;
            f.Start.w=7.6f;f.Start.d=6.5f;
            f.Arena.hall=Hall.Chamber;f.Arena.w=f.Arena.d=r.test.hallSize*.5f;
            f.Stacks.hall=Hall.Toys;f.Stacks.w=8.5f;f.Stacks.d=8.45f;
            var ordinary=Enumerable.Range(0,n).Where(i=>i!=f.entrance && i!=f.chamber && i!=f.toys).ToList();
            random.Shuffle(ordinary);
            int decks=GalleryLayout.Count(side);
            var kinds=new[]{Hall.Stitches,Hall.Stockroom,Hall.Boiler,Hall.Workshop,Hall.Stockroom,Hall.Stitches,Hall.Workshop};
            int next=0;
            foreach(int i in ordinary)
            {
                var c=f.cells[i];
                if(decks>0 && c.Degree()<4)
                {
                    c.hall=Hall.Gallery;c.w=c.d=9.18f;decks--;
                }
                else c.hall=kinds[next++%kinds.Length];
                c.dark=random.Percent(57) || c.hall==Hall.Stockroom || c.hall==Hall.Boiler;
            }
            if(decks>0)return null;
            f.pile=random.Roll(4);
            var stack=f.Pile(f.pile);
            f.toy=stack+(f.Stacks.p-stack).Unit*1.723f+V.Up*.577f;
            f.frame=f.Arena.ClosedSide(random.Roll(4));
            f.pedestal=f.Arena.Rim(f.frame,0,0,2.7f);
            var stations=ordinary.Where(i=>f.cells[i].hall!=Hall.Gallery && f.cells[i].Degree()<4).ToList();
            if(stations.Count==0)return null;
            f.arcade=stations[random.Roll(stations.Count)];
            var room=f.cells[f.arcade];
            f.arcadeSide=room.ClosedSide(random.Roll(4));
            f.arcadeAt=room.Rim(f.arcadeSide,0,0,.99f);
            return f;
        }
    }
}
