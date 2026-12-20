using System;
using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        static readonly Color sea=ConvertSpace.Hex("0d2835"),bayInk=ConvertSpace.Hex("164251"),
            gridInk=ConvertSpace.Hex("37616b"),water=ConvertSpace.Hex("90c3c0"),icy=ConvertSpace.Hex("7cf6ff"),
            lilac=ConvertSpace.Hex("c198ff"),flare=ConvertSpace.Hex("ff7c68");
        static readonly string[] legends={"Вы здесь","Союзники","Лифт","Сундук","Душа","Воскрешение","Игрушка","Постамент","Завал"};
        Color[] teamInk;
        readonly List<Vector2> occupiedPins=new List<Vector2>(80);
        bool ReadingMap=>Sim.Away && !wheel && !World.lift.Locked && (IsQA?Me.input.Hold(Buttons.Map):Input.Held(15));
        ExpeditionState lootAt;
        int lootMoney,lootSeals;
        float readout;
        partial void MapHUD()
        {
            if(World.lift.Locked || wheel)return;
            var raid=Sim.Raid;
            if(lootAt!=raid)
            {
                lootAt=raid;readout=0;
                lootMoney=lootSeals=0;
            }
            if(lootMoney!=raid.coins || lootSeals!=Me.raidSeals)
            {
                lootMoney=raid.coins;lootSeals=Me.raidSeals;readout=2.58f;
            }
            readout=Max(0,readout-Frame);
            if(ReadingMap)
            {
                DrawChart(raid);
                return;
            }
            if(readout<=0)return;
            bool report=raid.settled && (World.tick-raid.resultAt)*Rules.Dt<Rules.factory.reportSeconds;
            float y=report?ink.H*.03f+391:23;
            float x=ink.W-249;
            if(y+49>ink.H-165){y=27;x=ink.X-115;}
            float previous=ink.Alpha;
            ink.Alpha*=V.Smooth(readout/.683f);
            ink.Frame(x,y,226,43,brass,A(night,.87f),9,2);
            LootStrip(x+2,y+2);
            ink.Alpha=previous;
        }
        void LootStrip(float x,float y)
        {
            ink.Icon(4,x+21,y+19,34);
            ink.Text(lootMoney.ToString(),x+43,y,74,37,23,honey,L,true,ink.Digits,false,true,0,true);
            Seal(x+143,y+19,37);
            ink.Text(lootSeals.ToString(),x+165,y,56,37,23,milk,L,true,ink.Digits,false,true,0,true);
        }
        void MarkChart(int kind,float x,float y,Color hue,float yaw=0)
        {
            if(kind==8)
            {
                ink.Line(x-6,y-6,x+6,y+6,5,night);ink.Line(x-6,y+6,x+6,y-6,5,night);
                ink.Line(x-6,y-6,x+6,y+6,3,flare);ink.Line(x-6,y+6,x+6,y-6,3,flare);
                return;
            }
            ink.Disc(x,y,11.43f,A(night,.971f));
            switch(kind)
            {
                case 0:
                    ink.Ring(x,y,12,1.42f,cream);
                    ink.Triangle(x,y,13,16,yaw,hue);break;
                case 1:
                    ink.Disc(x,y,7.63f,milk);ink.Disc(x,y,6,hue);break;
                case 2:
                    ink.Frame(x-8,y-7,16,15,hue,sea,1,1.68f);
                    ink.Line(x,y-7,x,y+7,1.3f,hue);
                    ink.Triangle(x-3.5f,y,4.4f,5,0,hue);ink.Triangle(x+3.5f,y,4.4f,5,180,hue);break;
                case 3:
                    ink.Frame(x-8.5f,y-6,17,13,hue,coffee,3.54f,1.92f);
                    ink.Line(x-8,y-1,x+8,y-1,1.9f,hue);ink.Rect(x-2,y-2,4,5,hue);break;
                case 4:
                    ink.Disc(x,y-2,6,hue);ink.Triangle(x,y+5,9,8,180,hue);
                    ink.Disc(x-2,y-3,1.57f,sea);ink.Disc(x+2,y-3,1.57f,sea);break;
                case 5:
                    ink.Rect(x-7,y-2.27f,14,4.54f,hue);ink.Rect(x-2.27f,y-7,4.54f,14,hue);break;
                case 6:
                    ink.Disc(x-5,y-4,3.63f,hue);ink.Disc(x+5,y-4,3.63f,hue);
                    ink.Disc(x,y+1.27f,6.17f,hue);ink.Disc(x-2.3f,y+.24f,1.37f,night);
                    ink.Disc(x+2.3f,y+.24f,1.37f,night);break;
                case 7:
                    ink.Rect(x-7,y-6,14,3,hue);ink.Rect(x-6,y+5,12,2,hue);
                    ink.Rect(x-3,y-3,6,9,hue);break;
            }
        }
        void DrawChart(ExpeditionState raid)
        {
            var f=raid.plan;var seen=raid.chart;
            teamInk??=Array.ConvertAll(Rules.player.teams,ConvertSpace.Hex);
            float h=Min(606,ink.H-48),size=h-111,w=size+311;
            float left=ink.X-w*.5f,top=ink.Y-h*.5f;
            float x=left+26,y=top+78,legend=x+size+32,legendTop=top+86;
            float stride=(size-19)/f.side;
            float scale=stride/f.pitch;
            Vector2 Point(V pos)
            {
                var off=pos-f.cells[0].p;
                return new Vector2(x+9.5f+stride*.5f+off.x*scale,y+16+stride*.5f-off.z*scale);
            }
            ink.Rect(0,0,ink.W,ink.H,A(blackInk,.476f));
            ink.Frame(left-4,top-4,w+8,h+10,A(night,.91f),night,22);
            ink.Frame(left,top,w,h,brass,shadowBar,21,4);
            ink.Frame(left+5,top+5,w-10,h-10,gold,sea,16,1.36f);
            ink.Frame(x-4,y-4,size+8,size+8,gridInk,A(blackInk,.68f),9,1);
            ink.Text("ФАБРИКА ИГРУШЕК",x+1,top+12,size-4,41,26,cream,L,true,ink.Title);
            ink.Text("Уровень "+raid.level+"    ·    Открыто "+seen.count+" из "+f.cells.Length,x+2,top+46,size,24,16,water,L);
            ink.Frame(legend-7,top+20,237,42,brass,shadowBar,9,1.45f);
            LootStrip(legend,top+21);
            for(int i=0;i<=f.side*2;i++)
            {
                var tint=(i&1)==0?A(gridInk,.49f):A(gridInk,.224f);
                float a=i*stride*.5f;
                ink.Line(x+9.5f+a,y+3,x+9.5f+a,y+size-3,1,tint);
                ink.Line(x+4,y+16+a,x+size-4,y+16+a,1,tint);
            }
            foreach(var cell in f.cells)
            {
                var center=Point(cell.p);
                if(!seen.Has(cell.index))
                {
                    ink.Line(center.x-3,center.y,center.x+3,center.y,1,gridInk);
                    ink.Line(center.x,center.y-3,center.x,center.y+3,1,gridInk);
                    continue;
                }
                float rw=cell.w*scale,rh=cell.d*scale;
                bool here=cell.index==Me.seenRoom && Me.Alive;
                ink.Frame(center.x-rw,center.y-rh,rw*2,rh*2,here?gold:water,here?gridInk:bayInk,4.6f,here?2.45f:1.55f);
            }
            foreach(var link in f.links)
            {
                bool near=seen.Has(link.a),far=seen.Has(link.b);
                if(!near && !far)continue;
                Vector2 c=Point(link.Center(f)),a=near?Point(link.Start(f)):c,b=far?Point(link.End(f)):c;
                var dir=(b-a).normalized;
                float width=Max(10,f.width*scale*.9f);
                var perpendicular=new Vector2(-dir.y,dir.x)*width*.5f;
                a-=dir*2;b+=dir*2;
                ink.Line(a.x,a.y,b.x,b.y,width,bayInk);
                for(int s=-1;s<=1;s+=2)
                {
                    var q=a+perpendicular*s;var r=b+perpendicular*s;
                    ink.Line(q.x,q.y,r.x,r.y,1.56f,water);
                }
                if(link.blocked)MarkChart(8,c.x,c.y,flare);
                else if(!near || !far)ink.Disc(c.x,c.y,2.52f,honey);
            }
            occupiedPins.Clear();
            if(Me.Alive)occupiedPins.Add(Point(Me.p));
            bool Overlaps(Vector2 spot)
            {
                foreach(var other in occupiedPins)if((spot-other).sqrMagnitude<22*22)return true;
                return false;
            }
            void Pin(int kind,V p,Color color)
            {
                var location=Point(p);
                var at=location;
                if(Overlaps(at))
                {
                    for(int i=1;i<=38;i++)
                    {
                        float r=2+i*1.14f;
                        var candidate=location+r*new Vector2(Mathf.Sin(i*2.4f),Mathf.Cos(i*2.4f));
                        if(candidate.x<x+7 || candidate.y<y+7 || candidate.x>x+size-7 || candidate.y>y+size-7 || Overlaps(candidate))continue;
                        at=candidate;break;
                    }
                    ink.Line(location.x,location.y,at.x,at.y,2.1f,night);
                    ink.Line(location.x,location.y,at.x,at.y,1.3f,cream);
                    ink.Disc(location.x,location.y,2.4f,color);
                }
                occupiedPins.Add(at);
                MarkChart(kind,at.x,at.y,color);
            }
            if(seen.exit)Pin(2,Rules.layout.Gate+V.Forward*1.19f,raid.powered?green:cream);
            if(seen.pedestal)Pin(7,f.pedestal,lilac);
            if(seen.machine)Pin(5,f.arcadeAt,green);
            if(seen.plush && raid.toy!=null)Pin(6,f.toy,flare);
            foreach(var b in raid.boxes)if(!b.Open && b.found)Pin(3,b.p,gold);
            foreach(var d in World.loose)if(d.found)
            {
                if(d.item.kind==Kind.Soul)Pin(4,d.p,icy);
                if(d.item.kind==Kind.Toy)Pin(6,d.p,flare);
            }
            foreach(var p in World.players)
                if(p.mapReady && p.Alive && p.connected && p!=Me)Pin(1,p.trail,teamInk[p.record.team]);
            if(Me.Alive)MarkChart(0,occupiedPins[0].x,occupiedPins[0].y,gold,Me.yaw);

            float gap=Min(33,(h-198)/9);
            for(int i=0;i<legends.Length;i++)
            {
                float py=legendTop+i*gap;
                if(i==8 && f.revision==0)continue;
                Color hue=i switch {0=>gold,1=>gridInk,2=>raid.powered?green:cream,3=>gold,4=>icy,5=>green,6=>flare,7=>lilac,_=>red};
                MarkChart(i,legend+8,py,hue);
                string name=legends[i];
                if(i==1)name+="  ·  2 с назад";
                if(i==2 && seen.exit)name+=raid.powered?"  ·  есть питание":"  ·  обесточен";
                ink.Text(name,legend+31,py-13,192,26,17,milk,L,true,null,false,true,0,true);
            }
            float lower=legendTop+9*gap;
            ink.Separator(legend-3,lower,230,brass);
            float row=Min(23,(top+h-lower-31)/5);
            int k=0;
            foreach(var p in World.players)
            {
                if(!p.connected)continue;
                float px=legend+4+(k/5)*117,py=lower+16+(k%5)*row;
                ink.Disc(px,py,6.24f,cream);
                ink.Disc(px,py,5,teamInk[p.record.team]);
                ink.Text(p==Me?"Вы":p.record.name,px+12,py-row*.5f,91,row,15,p.Alive?cream:faint,L,true,null,false,true,0,true);
                k++;
            }
        }
    }
}
