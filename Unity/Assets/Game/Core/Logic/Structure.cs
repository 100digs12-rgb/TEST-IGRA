using System;
using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    public enum BuildPart : byte { Floor, Roof, Wall, Beam, Arch, Tubes, Machine, Belt, Pile, Crates, Boiler,
        Sewing, Stand, Arcade, Balcony, Ramp, Collapse }
    public readonly struct Block
    {
        public readonly BuildPart style;
        public readonly string id;
        public readonly V c,size;
        public readonly int angle, cell;
        public Block(BuildPart style,int cell,V center,V size,int angle=0,string id=null)
        {
            this.style=style;this.cell=cell;c=center;this.size=size;this.angle=angle;
            this.id=id??style.ToString();
        }
        public V Bottom=>c-V.Up*size.y*.5f;
    }

    public static partial class Architect
    {
        public const float Lintel=3.68f,WallDepth=.38f,DeckHeight=2.56f;
        public static IEnumerable<Block> Structure(FloorPlan plan)
        {
            foreach(var c in plan.cells)
            {
                float y=c.hall==Hall.Chamber?plan.height+1.6f:plan.height;
                int index=c.index;
                yield return new Block(BuildPart.Floor,index,c.p-V.Up*.126f,new V(c.w*2+.32f,.252f,c.d*2+.32f));
                yield return new Block(BuildPart.Roof,index,c.p+V.Up*(y+.17f),new V(c.w*2+.64f,.34f,c.d*2+.64f));
                for(int s=0;s<4;s++)
                {
                    bool gate=index==plan.entrance && s==0;
                    float half=c.Across(s)+WallDepth;
                    float opening=gate?1.87f:c.Has(s)?.5f*plan.width:0;
                    if(opening==0)
                        yield return new Block(BuildPart.Wall,index,c.Rim(s,0,y*.5f,-WallDepth*.5f),new V(half*2,y,WallDepth),s*90);
                    else
                    {
                        float b=half-opening;
                        for(int sign=-1;sign<=1;sign+=2)
                            yield return new Block(BuildPart.Wall,index,c.Rim(s,(opening+b*.5f)*sign,y*.5f,-WallDepth*.5f),
                                new V(b,y,WallDepth),s*90);
                        float low=gate?4.65f:Lintel;
                        yield return new Block(BuildPart.Beam,index,c.Rim(s,0,(y+low)*.5f,-WallDepth*.5f),
                            new V(opening*2,y-low,WallDepth),s*90);
                        if(!gate)yield return new Block(BuildPart.Arch,index,c.Rim(s),new V(plan.width,Lintel,1),s*90);
                    }
                }
                if(index==plan.chamber)
                    yield return new Block(BuildPart.Stand,index,plan.pedestal+.61f*V.Up,new V(1.71f,1.22f,1.71f),plan.frame*90,"Pedestal");
                if(index==plan.arcade)
                    yield return new Block(BuildPart.Arcade,index,plan.arcadeAt+1.204f*V.Up,new V(1.77f,2.408f,1.15f),plan.arcadeSide*90,"Arcade");
                if(c.hall==Hall.Gallery)
                {
                    int s=c.ClosedSide(c.design);
                    V low=c.Rim(s,-4.75f,0,1.72f);
                    V high=c.Rim(s,1.15f,DeckHeight,1.72f);
                    yield return new Block(BuildPart.Ramp,index,.5f*(low+high),new V(5.9f,DeckHeight,2.46f),s*90);
                    yield return new Block(BuildPart.Balcony,index,c.Rim(s,3.98f,DeckHeight*.5f,1.72f),
                        new V(5.66f,DeckHeight,2.46f),s*90);
                }
                // Long walls get the production line of this room. Keep open corners for short-cuts
                // and leave the approach to the lift, medical cabinet, objective and stairs clear.
                for(int s=0;s<4;s++)
                {
                    if(c.Has(s) || index==plan.arcade && s==plan.arcadeSide)continue;
                    if(c.hall==Hall.Gallery || c.hall==Hall.Entrance || c.hall==Hall.Toys || c.hall==Hall.Chamber)continue;
                    var item=c.hall switch {
                        Hall.Boiler=>BuildPart.Tubes, Hall.Workshop=>BuildPart.Belt,
                        Hall.Stitches=>BuildPart.Sewing, _=>BuildPart.Crates };
                    float h=item==BuildPart.Sewing?1.88f:item==BuildPart.Tubes?2.54f:1.55f;
                    yield return new Block(item,index,c.Rim(s,0,h*.5f,1.357f),
                        new V(item==BuildPart.Belt?3.15f:2.41f,h,1.927f),s*90);
                }
                for(int k=0;k<4;k++)
                {
                    if(c.hall==Hall.Toys)
                    {
                        V pile=plan.Pile(k);
                        yield return new Block(BuildPart.Pile,index,pile+.924f*V.Up,new V(2.84f,1.848f,2.86f),k*90,"Pile"+k);
                        continue;
                    }
                    if(c.hall==Hall.Chamber || c.hall==Hall.Gallery)continue;
                    bool front=k==1 || k==0;
                    if(c.hall==Hall.Entrance && (k==3 || (k+c.design)%3!=0))continue;
                    int style=(k+c.design)%4;
                    var machine=style%2==0?BuildPart.Crates:c.hall switch {
                        Hall.Stitches=>BuildPart.Sewing, Hall.Workshop=>style==1?BuildPart.Machine:BuildPart.Belt,
                        Hall.Boiler=>BuildPart.Boiler,Hall.Stockroom=>BuildPart.Crates,_=>BuildPart.Tubes};
                    float height=machine switch {BuildPart.Boiler=>3.16f, BuildPart.Sewing=>1.88f,BuildPart.Crates=>1.71f,
                        BuildPart.Belt=>1.45f,_=>2.73f};
                    var size=new V(machine==BuildPart.Belt?3.15f:2.41f,height,1.96f);
                    yield return new Block(machine,index,c.Corner(k,2.1f,1.73f)+height*.5f*V.Up,size,front?0:180);
                }
            }
            for(int i=0;i<plan.links.Length;i++)
            {
                var link=plan.links[i];
                float len=link.Length(plan),w=plan.width,h=Lintel;
                V center=link.Center(plan);
                int angle=link.side*90,group=plan.cells.Length+i;
                yield return new Block(BuildPart.Floor,group,center-V.Up*.121f,new V(w+.52f,.24f,len+.16f),angle);
                yield return new Block(BuildPart.Roof,group,center+V.Up*(h+.16f),new V(w+.71f,.32f,len),angle);
                for(int sign=-1;sign<=1;sign+=2)
                    yield return new Block(BuildPart.Wall,group,center+new V(sign*(w+WallDepth)*.5f,h*.5f,0).Turn(angle),
                        new V(len,h,WallDepth),angle+sign*90);
                if(link.blocked)yield return Rubble(plan,i);
            }
        }

        public static Block Rubble(FloorPlan f,int index)
        {
            var l=f.links[index];
            return new Block(BuildPart.Collapse,f.cells.Length+index,l.Center(f)+.5f*Lintel*V.Up,
                new V(f.width+.14f,Lintel,1.58f),90*l.side,"Rubble"+index);
        }
        public static Space Make(Rules rules,FloorPlan plan)
        {
            var space=new Space(rules,true);
            space.Add("CabinFloor",rules.layout.Cabin-V.Up*.05f,new V(4.1f,.1f,rules.layout.lift[2]));
            foreach(var b in Structure(plan))
            {
                if(b.style==BuildPart.Arch)continue;
                if(b.style==BuildPart.Ramp)
                {
                    var dir=V.Right.Turn(b.angle);
                    var rise=new V(0,b.size.y*.5f,0)+dir*(b.size.x*.5f);
                    space.AddRamp(b.c-rise,b.c+rise,b.size.z);
                    // Offset rail spans leave the full lane clear and stop a sideways step through the ironwork.
                    for(int i=0;i<8;i++)
                    {
                        V pt=V.Lerp(b.c-rise,b.c+rise,(i+.5f)/8);
                        for(int s=-1;s<=1;s+=2)
                            space.Add("Rail",pt+new V(0,.517f,s*1.196f).Turn(b.angle),new V(.746f,1.43f,.106f),b.angle);
                    }
                    continue;
                }
                if(b.style==BuildPart.Balcony)
                {
                    var dir=V.Right.Turn(b.angle);
                    var top=b.c+.5f*b.size.y*V.Up;
                    space.AddRamp(top-.5f*b.size.x*dir,top+.5f*b.size.x*dir,b.size.z);
                    // The terrain provides the step at the lip. Recess the solid so wide bodies can crest the ramp.
                    space.Add(b.id,b.c+.325f*dir,new V(b.size.x-.65f,b.size.y,b.size.z),b.angle,true);
                    for(int s=-1;s<=1;s+=2)
                        space.Add("Rail",top+new V(0,.59f,s*1.196f).Turn(b.angle),new V(5.71f,1.18f,.106f),b.angle);
                    space.Add("Rail",top+new V(2.83f,.59f,0).Turn(b.angle),new V(.078f,1.18f,2.4f),b.angle);
                    continue;
                }
                space.Add(b.id,b.c,b.size,b.angle,b.style==BuildPart.Balcony);
            }
            return space;
        }

        public static bool ClearLane(Space space,V a,V b,float radius=.56f,float height=2.55f)
        {
            float distance=V.Distance(a,b);
            int steps=Math.Max(1,(int)Ceiling(distance/.32f));
            for(int i=0;i<=steps;i++)
            {
                V pt=V.Lerp(a,b,i/(float)steps);
                if(space.Blocked(pt,height,radius) || Abs(space.Terrain(pt)-pt.y)>.11f)return false;
            }
            return true;
        }

        public static bool Validate(Rules rules,FloorPlan f,out Space space,out string reason)
        {
            space=Make(rules,f);
            reason="Вход";
            if(f.entrance>=f.side || f.Start.Degree()<2 || f.Start.Degree()>4 ||
                !ClearLane(space,rules.layout.Cabin,f.Start.p) || !f.Connected())return false;
            int count=0,decks=0;
            foreach(var c in f.cells)
            {
                reason="Модуль "+c.index;
                if(c.Degree()==0 || c.w*2+WallDepth*2>=f.pitch || c.d*2+WallDepth*2>=f.pitch || space.Blocked(c.p,2.55f,.56f))return false;
                if(c.Degree()==1)count++;
                if(c.hall==Hall.Gallery)decks++;
                foreach(var other in f.cells)
                {
                    if(other.index==c.index)continue;
                    if(Abs(other.p.x-c.p.x)<c.w+other.w && Abs(other.p.z-c.p.z)<c.d+other.d)return false;
                }
            }
            if(count==0 || decks==0 || f.links.Length<f.cells.Length)return false;
            foreach(var l in f.links)
            {
                if(l.blocked)continue;
                reason="Переход "+l.a+"—"+l.b;
                if(l.Length(f)<1.9f || !f.cells[l.a].Has(l.side) || !f.cells[l.b].Has(l.side+2) ||
                    !ClearLane(space,f.cells[l.a].p,f.cells[l.b].p))return false;
            }
            reason="Верхняя площадка";
            for(int i=0;i<space.Ramps.Count;i+=2)
            {
                var ramp=space.Ramps[i];var loft=space.Ramps[i+1];
                var start=ramp.start-ramp.dir*.73f;
                var middle=f.cells[f.Index(start)].p;
                V approach=middle+ramp.dir*V.Dot(start-middle,ramp.dir);
                if(!ClearLane(space,middle,approach) || !ClearLane(space,approach,start))return false;
                var landing=loft.end-loft.dir*.77f;
                var end=space.Slide(start,landing-start,2.55f,.56f);
                if(V.Distance(end,landing)>.15f) {reason+=" ↑ "+end+" к "+landing;return false;}
                var foot=space.Slide(end,start-end,2.55f,.56f);
                if(V.Distance(foot,start)>.15f){reason+=" ↓ "+foot+" к "+start;return false;}
            }
            var toy=f.toy.WithY(0)+f.ToyLook*1.07f;
            V desk=f.pedestal-V.Look(f.frame*90)*1.75f,console=f.arcadeAt-V.Look(f.arcadeSide*90)*1.52f;
            reason="Постамент";
            if(!ClearLane(space,f.Arena.p,desk))return false;
            reason="Куча игрушек";
            if(!ClearLane(space,f.Stacks.p,toy))return false;
            reason="Аппарат";
            if(!ClearLane(space,f.cells[f.arcade].p,console))return false;
            reason=null;
            return true;
        }
    }
}
