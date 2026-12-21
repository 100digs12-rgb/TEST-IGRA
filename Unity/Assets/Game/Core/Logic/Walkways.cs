using System;
using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    // Baked from the same collision volumes as player movement. The deck is a walkable surface and
    // the ramp is the only link to it. A* uses a reusable indexed heap so searches do not allocate each tick.
    public sealed class Walkways
    {
        const float Unit=.5f,Clearance=.546f;
        readonly V origin;
        readonly int stride,depth;
        readonly bool[] free;
        readonly V[] point;
        readonly byte[] edges;
        readonly int[] jumps;
        readonly Space space;
        readonly int[] heap,slot,parent,closed,opened,cost,priority;
        int n,stamp;
        public int Count {get; private set;}
        public Walkways(Space space,FloorPlan plan,Layout layout)
        {
            this.space=space;
            origin=plan.cells[0].p+new V(-plan.pitch*.5f-1,0,-plan.pitch*(plan.side-.5f)-1);
            stride=(int)Ceiling((plan.pitch*plan.side+2)/Unit)+1;
            depth=stride+9;
            int volume=stride*depth;
            jumps=new[]{1,stride,-1,-stride,1+stride,stride-1,-1-stride,1-stride};
            point=new V[volume];free=new bool[volume];edges=new byte[volume];
            slot=new int[volume];heap=new int[volume];parent=new int[volume];
            closed=new int[volume];opened=new int[volume];cost=new int[volume];priority=new int[volume];
            for(int z=1;z<depth-1;z++)for(int x=1;x<stride-1;x++)
            {
                V p=origin+new V(x*Unit,0,z*Unit);
                int ix=plan.Index(p);
                bool indoors=layout.InCabin(p) || ix>=0 && plan.cells[ix].Contains(p);
                if(!indoors)
                {
                    if(ix<0)continue;
                    foreach(var l in plan.links)
                        if((l.a==ix || l.b==ix) && l.Contains(plan,p,.04f)){indoors=true;break;}
                    if(!indoors)continue;
                }
                p.y=space.Terrain(p);
                if(space.Blocked(p,2.6f,Clearance))continue;
                point[Id(x,z)]=p;free[Id(x,z)]=true;
            }
            for(int id=0;id<volume;id++)
            {
                if(!free[id])continue;
                byte links=0;
                for(int d=0;d<8;d++)
                {
                    int next=id+jumps[d];
                    if(!free[next] || Abs(point[next].y-point[id].y)>.29f)continue;
                    if(d>=4 && (links&(1<<(d-4)))==0)continue;
                    if(d>=4 && (links&(1<<((d-3)&3)))==0)continue;
                    links|=(byte)(1<<d);
                }
                edges[id]=links;
            }
            // Drop isolated pockets that arise in tight gaps behind equipment.
            int entry=Closest(layout.Cabin);
            if(entry<0)throw new InvalidOperationException("Не найден пол в кабине");
            var queue=new Queue<int>();queue.Enqueue(entry);
            Array.Clear(free,0,volume);free[entry]=true;
            while(queue.Count>0)
            {
                int id=queue.Dequeue();Count++;
                for(int i=0;i<8;i++)if((edges[id]&(1<<i))!=0)
                {
                    int next=id+jumps[i];
                    if(!free[next]){free[next]=true;queue.Enqueue(next);}
                }
            }
        }
        int Id(int x,int z)=>z*stride+x;
        int Closest(V pos)
        {
            int x=(int)Round((pos.x-origin.x)/Unit),z=(int)Round((pos.z-origin.z)/Unit);
            float best=36;
            int found=-1;
            for(int step=0;step<=8;step++)
            {
                for(int j=z-step;j<=z+step;j++)for(int i=x-step;i<=x+step;i++)
                {
                    if(i<1 || i>=stride-1 || j<1 || j>=depth-1 || Max(Abs(j-z),Abs(i-x))!=step)continue;
                    int k=Id(i,j);
                    if(!free[k])continue;
                    V delta=pos-point[k];
                    float d=delta.Sqr+delta.y*delta.y;
                    if(d>=best)continue;
                    best=d;found=k;
                }
                if(found>=0 && best<((step+.5f)*Unit)*((step+.5f)*Unit))break;
            }
            return found;
        }
        public bool Project(V pos,float range,out V result)
        {
            int i=Closest(pos);
            result=i>=0?point[i]:pos;
            return i>=0 && V.Distance(pos,result)<=range;
        }
        public bool Covers(FloorPlan plan)
        {
            foreach(var cell in plan.cells)if(!Project(cell.p,.631f,out _))return false;
            foreach(var r in space.Ramps)
            {
                if(!Project(r.start+r.dir*.47f,.89f,out _))return false;
                // The last metres of a dead-end deck may be occupied by a chest.
                // Its interaction point is checked independently by DesignFloor.
                V to=r.end-r.dir*.89f;
                if(r.start.y==r.end.y && r.length>GalleryLayout.Span && space.Blocked(to,2.6f,Clearance))
                    to=r.start+r.dir*(r.length*.5f);
                if(!Project(to,.89f,out _))return false;
            }
            if(!Project(plan.toy.WithY(0)+plan.ToyLook*1.35f,.86f,out _))return false;
            if(!Project(plan.pedestal-V.Look(plan.frame*90)*1.8f,.86f,out _))return false;
            if(!Project(plan.arcadeAt-V.Look(plan.arcadeSide*90)*1.8f,.86f,out _))return false;
            return true;
        }

        int Heuristic(int id,int goal)
        {
            int x=Math.Abs(id%stride-goal%stride),z=Math.Abs(id/stride-goal/stride);
            return 10*Math.Max(x,z)+4*Math.Min(x,z);
        }
        void Put(int id,int prev,int price,int goal)
        {
            int i=opened[id]==stamp?slot[id]:n++;
            opened[id]=stamp;cost[id]=price;parent[id]=prev;
            priority[id]=price+Heuristic(id,goal);
            while(i>0)
            {
                int outer=(i-1)/2;
                if(priority[heap[outer]]<=priority[id])break;
                heap[i]=heap[outer];slot[heap[i]]=i;i=outer;
            }
            heap[i]=id;slot[id]=i;
        }
        int Pop()
        {
            int first=heap[0],last=heap[--n],i=0;
            while(true)
            {
                int j=i*2+1;
                if(j>=n)break;
                if(j+1<n && priority[heap[j+1]]<priority[heap[j]])j++;
                if(priority[heap[j]]>=priority[last])break;
                heap[i]=heap[j];slot[heap[i]]=i;i=j;
            }
            heap[i]=last;slot[last]=i;
            return first;
        }
        public bool Straight(V from,V to,float r,float h)
        {
            if(V.Planar(from,to)>11.53f)return false;
            var dest=space.Slide(from,to-from,h,r);
            return (dest-to).Sqr<.0026f;
        }
        public bool Find(V from,V to,List<V> path)
        {
            path.Clear();
            int originId=Closest(from),goal=Closest(to);
            if(originId<0 || goal<0)return false;
            if(stamp>=int.MaxValue-1)
            {
                Array.Clear(closed,0,closed.Length);Array.Clear(opened,0,opened.Length);stamp=0;
            }
            stamp++;n=0;Put(originId,-1,0,goal);
            while(n>0)
            {
                int id=Pop();
                if(id==goal)
                {
                    int dir=0;
                    while(parent[id]>=0)
                    {
                        int diff=id-parent[id];
                        if(diff!=dir)path.Add(point[id]);
                        dir=diff;id=parent[id];
                    }
                    if((from-point[id]).Sqr>.188f || path.Count==0)path.Add(point[id]);
                    path.Reverse();
                    return true;
                }
                closed[id]=stamp;
                for(int d=0;d<8;d++)
                {
                    if((edges[id]&(1<<d))==0)continue;
                    int next=id+jumps[d];
                    if(closed[next]==stamp || !free[next])continue;
                    int price=cost[id]+(d<4?10:14);
                    if(opened[next]!=stamp || cost[next]>price)Put(next,id,price,goal);
                }
            }
            return false;
        }
    }
}
