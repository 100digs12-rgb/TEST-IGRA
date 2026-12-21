using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using static System.MathF;

namespace Abyss.Core
{
    public enum Hall : byte { Entrance, Workshop, Stitches, Stockroom, Toys, Boiler, Gallery, Chamber }

    // Dimensions in metres, shared by collision, navigation, treasure and rendering.
    public static class GalleryLayout
    {
        public const float Run=5.9f, Width=2.46f, Span=2.8f, Inset=1.72f, Rise=.16f;
        public const float Aisle=5.08f,ShortRun=4.90f,StoreSpan=2*Aisle+Width;
        public const float ChestOffset=5.55f;
        public const int LoftChance=35;
        public static int Count(int side)=>side-1;
    }

    [Serializable] public sealed class Cell
    {
        public int index, doors, design;
        public Hall hall;
        public bool dark;
        public V p;
        public float w,d;
        public bool Has(int side) => (doors & (1<<(side&3)))!=0;
        public float Side(int side) => (side&1)==0?d:w;
        public float Across(int side) => (side&1)==0?w:d;
        public int Degree()
        {
            int n=0;
            for(int j=0;j<4;j++) if(Has(j))n++;
            return n;
        }
        public bool Contains(V point,float margin=0) => Abs(p.x-point.x)<=w-margin && Abs(p.z-point.z)<=d-margin;
        public V Local(int side,float x,float y,float z) => p+new V(x,y,z).Turn(side*90);
        public V Rim(int side,float x=0,float height=0,float inset=0) => Local(side,x,height,Side(side)-inset);
        public V Corner(int corner,float insetX,float insetZ) => p+new V((corner==0 || corner==3?-1:1)*(w-insetX),0,(corner<2?1:-1)*(d-insetZ));
        public int ClosedSide(int initial=0)
        {
            for(int j=0;j<4;j++)
                if(!Has((initial+j)&3))return (initial+j)&3;
            return -1;
        }
    }

    [Serializable] public sealed class Link
    {
        public int a,b,side;
        public bool blocked;
        public int Other(int node) => node==a?b:node==b?a:-1;
        public V Start(FloorPlan f) => f.cells[a].Rim(side);
        public V End(FloorPlan f) => f.cells[b].Rim(side+2);
        public V Center(FloorPlan f) => .5f*(Start(f)+End(f));
        public float Length(FloorPlan f) => V.Distance(Start(f),End(f));
        public V Local(FloorPlan f,V point) => (point-Center(f)).Turn(-side*90);
        public bool Contains(FloorPlan f,V point,float extra=0)
        {
            V pos=Local(f,point);
            return Abs(pos.x)<=f.width*.5f+extra && Abs(pos.z)<=.5f*Length(f)+extra;
        }
    }

    [Serializable] public sealed class FloorPlan
    {
        public int seed, side, entrance, chamber, toys, arcade, beast, pile, frame, attempt, revision;
        public float pitch, height, width;
        public Cell[] cells;
        public Link[] links;
        public V arcadeAt, toy, pedestal;
        public int arcadeSide;
        public bool fallback;
        [JsonIgnore] public Cell Start => cells[entrance];
        [JsonIgnore] public Cell Arena => cells[chamber];
        [JsonIgnore] public Cell Stacks => cells[toys];
        // Stable cell order is shared with the host. No additional dice rolls
        // or messages are needed to reconstruct the different upper floors.
        bool GalleryNumber(Cell c,int n)
        {
            if(c.hall!=Hall.Gallery)return false;
            foreach(var room in cells)if(room.hall==Hall.Gallery && --n==0)return room.index==c.index;
            return false;
        }
        public bool ThroughGallery(Cell c)=>GalleryNumber(c,1);
        public bool SortingGallery(Cell c)=>GalleryNumber(c,3);
        [JsonIgnore] public V ToyLook => (Stacks.p-toy).Flat.Unit;
        [JsonIgnore] public V Console => arcadeAt-V.Look(arcadeSide*90)*.49f+V.Up*1.21f;
        public V Pile(int i) => Stacks.Corner(i,2.4f,2.24f);
        public int Index(V p)
        {
            V off=p-cells[0].p;
            int x=(int)Round(off.x/pitch),z=(int)Round(-off.z/pitch);
            if(x<0 || z<0 || x>=side || z>=side)return -1;
            return z*side+x;
        }
        public int Room(V p)
        {
            int i=Index(p);
            return i>=0 && cells[i].Contains(p)?i:-1;
        }
        public bool Excluded(int index) => index<0 || index==entrance || Adjacent(index,entrance);
        public bool Adjacent(int i,int j)
        {
            foreach(var l in links)if(l.Other(i)==j)return true;
            return false;
        }
        public bool Connected(int omit=-1)
        {
            int n=cells.Length,count=1;
            Span<int> queue=stackalloc int[n];
            Span<byte> seen=stackalloc byte[n];seen.Clear();
            queue[0]=entrance;seen[entrance]=1;
            for(int head=0;head<count;head++)
            {
                int here=queue[head];
                for(int i=0;i<links.Length;i++)
                {
                    if(i==omit || links[i].blocked)continue;
                    int j=links[i].Other(here);
                    if(j==-1 || seen[j]!=0)continue;
                    seen[j]=1;
                    queue[count++]=j;
                }
            }
            return count==n;
        }
        public bool CanCollapse(int index,IEnumerable<PlayerState> players,IEnumerable<Drop> drops,IEnumerable<Enemy> enemies)
        {
            var l=links[index];
            if(l.blocked || !Connected(index))return false;
            foreach(var p in players)if(p.Alive && l.Contains(this,p.p,.64f))return false;
            foreach(var d in drops)if(l.Contains(this,d.p,.49f))return false;
            foreach(var e in enemies)if(e.Alive && l.Contains(this,e.p,.61f))return false;
            return true;
        }
    }

    [Serializable] public sealed partial class ExpeditionState
    {
        public int participants, level, coins;
        public bool powered;
        public FloorPlan plan;
        public long left;
        public Dice dice;
    }

    public sealed partial class GameState
    {
        public ExpeditionState raid;
    }
}
