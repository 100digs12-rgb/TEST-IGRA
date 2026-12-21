using System;
using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        readonly List<Item> weapons=new List<Item>();
        readonly int[] positions=new int[4];
        int panelNotice;
        static readonly Color wood=ConvertSpace.Hex("0d2731"),purple=ConvertSpace.Hex("32112d");
        void StationMenu()
        {
            bool closet=Me.panel==Panel.Closet;
            ink.Rect(0,0,ink.W,ink.H,A(night,.66f));
            spin=Mathf.Repeat(spin+Frame*35,360);
            swelling=Mathf.Clamp01(swelling+Frame*3.1f);
            if(panelNotice!=Me.noticeId)
            {
                panelNotice=Me.noticeId;
                if(Me.noticeTime>2 && Me.notice=="Инвентарь заполнен" && Me.panel==Panel.Arsenal) quiver=.36f;
            }
            quiver=Mathf.Max(0,quiver-Frame);
            float jolt=quiver*(2+Config.shake*24)*Mathf.Sin(quiver*72);
            if(Me.panel==Panel.Forge){SmithPanel();return;}
            float left=ink.X-548+jolt,top=ink.Y-315,w=1096,h=617;
            ink.Img(closet?Art.closetFrame:Art.arsenalFrame,left,top,w,h);
            float closeX=left+(closet?993:972),closeY=top+(closet?17:49);
            if(ink.Over(closeX,closeY,78,78))ink.Frame(closeX,closeY,78,78,gold,A(gold,.14f),14);
            if(ink.Click(closeX,closeY,78,78))Choose(Choice.Close);
            float x=left+84,y=top+(closet?125:139),width=w-168,height=closet?445:423;
            ink.Frame(x,y,width,height,quiver>0?red:closet?ConvertSpace.Hex("a94883"):brass,closet?purple:wood,4,quiver>0?6:3);
            float tabWidth=(width-22)/4;
            for(int i=0;i<4;i++)
            {
                float tx=x+11+tabWidth*i;
                bool pick=section==i,over=ink.Over(tx,y+8,tabWidth-6,50);
                Color c=Gem(i);
                ink.Frame(tx,y+9,tabWidth-6,50,pick?gold:Color.Lerp(c,milk,.31f),
                    Color.Lerp(night,c,pick?.65f:over?.48f:.28f),11,pick?3:2);
                ink.Frame(tx+5,y+14,tabWidth-16,40,A(Color.Lerp(c,milk,.32f),.5f),Color.clear,7,1);
                string name=(closet?Rules.player.skin_tabs:Rules.player.rarities)[i];
                ink.Text(name,tx,y+8,tabWidth-6,50,24,pick?milk:Color.Lerp(cream,c,.24f),C,true,ink.Title);
                if(pick)ink.Triangle(tx+tabWidth*.5f-3,y+63,24,14,180,gold);
                if(ink.Click(tx,y+8,tabWidth-6,50))
                {
                    positions[section]=scroll;
                    section=i;scroll=positions[section];selected=0;
                    if(closet && (Me.skins&(1<<(section+1)))!=0){skin=section+1;spin=swelling=0;}
                }
            }
            if(closet)ClosetGrid(x+15,y+74);
            else ArmsGrid(x+15,y+74);
            ink.Text("Esc   Закрыть",left+94,top+h+3,260,32,16,faint,L);
            if(!closet)
            {
                ink.Icon(4,left+w-106,top+h+18,29);
                ink.Text(Sim.Run.coins.ToString(),left+w-310,top+h,179,34,21,gold,R,true,ink.Title);
                Seal(left+w-307,top+h+18,32);
                ink.Text(Me.record.seals.ToString(),left+w-465,top+h,135,34,21,cream,R,true,ink.Title);
            }
        }
        void LockIcon(float x,float y)
        {
            ink.Ring(x,y-8,11,4,honey);
            ink.Frame(x-17,y-5,34,26,gold,brass,4,2);
            ink.Disc(x,y+5,4,night);ink.Rect(x-2,y+7,4,8,night);
        }
        void ClosetGrid(float x,float y)
        {
            int id=section+1;
            var set=Rules.player;
            bool available=(Me.skins&(1<<id))!=0;
            ink.Frame(x,y,507,354,A(brass,.73f),A(night,.34f),9);
            ink.Frame(x+519,y,376,354,Gem(Math.Max(0,skin-1)),slate,9);
            ink.Frame(x+18,y+13,142,163,skin==id?gold:Gem(section),Color.Lerp(night,Gem(section),.21f),8,3);
            var thumb=Stage.Thumbnail(null,id,colour);
            ink.Img(thumb,x+26,y+16,127,127,available?Color.white:Color.black);
            if(!available)LockIcon(x+90,y+103);
            ink.Text(set.locked[section],x+22,y+135,134,36,16,available?honey:faint,C,true,null,false,true,0,true);
            if(available && ink.Click(x+18,y+13,142,163)) {skin=id;spin=swelling=0;}
            ink.Text(available?"В коллекции":"Облик закрыт",x+184,y+27,306,39,23,available?gold:cream,L,true,ink.Title);
            ink.Text(available?"Нажмите на карточку,\nчтобы рассмотреть облик.":"Ищите сундуки на фабрике.\nОблик выпадет тому,\nкто откроет замок.",x+184,y+65,301,89,18,cream,L,false);
            ink.Separator(x+25,y+188,457);
            ink.Text("Цвет  ·  "+set.colors[colour],x+22,y+193,317,33,19,cream,L);
            if(colour!=Me.record.team)ink.Text("Сейчас  ·  "+set.colors[Me.record.team],x+236,y+193,248,33,16,faint,R);
            for(int i=0;i<10;i++)
            {
                float cx=x+45+i*46,cy=y+248;
                bool free=!Sim.ColorTaken(i,LocalId);
                ink.Disc(cx,cy,20,i==colour?gold:ink.Over(cx-20,cy-20,40,40)?honey:brass);
                ink.Disc(cx,cy,17,night);
                ink.Disc(cx,cy,14,A(ConvertSpace.Hex(set.teams[i]),free?1:.27f));
                if(!free){ink.Line(cx-9,cy+9,cx+9,cy-9,3,cream);continue;}
                if(ink.Click(cx-20,cy-20,40,40))colour=i;
            }
            if(ink.Button("Вернуть базовый скин",x+21,y+288,299,45,false,true,18))
            {skin=0;spin=swelling=0;}
            ink.Text("Открыто  "+CountSkins(Me.skins)+" / 5",x+325,y+287,159,43,17,faint);
            ink.Text(skin==0?"Искатель":set.locked[skin-1],x+529,y+6,356,42,24,gold,C,true,ink.Title,false,true,0,true);
            ink.Separator(x+573,y+48,268);
            float s=237*Mathf.Lerp(.51f,1,V.Smooth(swelling));
            var pic=Stage.Exhibit(null,skin,colour,spin);
            ink.Img(pic,x+707-s*.5f,y+167-s*.5f,s,s);
            ink.Triangle(x+578,y+176,19,12,-90,brass);ink.Triangle(x+836,y+176,19,12,90,brass);
            if(ink.Button("Надеть",x+577,y+290,260,49,true,!Sim.ColorTaken(colour,LocalId),23))
                Choose(Choice.Dress,skin,colour);
        }
        static int CountSkins(int n)
        {
            int count=0;for(int i=0;i<5;i++)if((n&(1<<i))!=0)count++;
            return count;
        }
        bool StaffCard(Item item,int slot,float x,float y,float s,bool selected)
        {
            Color rim=item==null?A(faint,.38f):Gem(item.weapon.rarity);
            bool hover=item!=null && ink.Over(x,y,s,s);
            var mark=selected?gold:hover?cream:rim;
            ink.Frame(x,y,s,s,mark,item!=null?Color.Lerp(night,rim,.15f):A(night,.45f),8,selected?3:2);
            if(item==null)return false;
            Symbol(item,x+s*.5f,y+s*.5f,s-7);
            if(slot!=0)ink.Text(slot.ToString(),x+6,y+1,s-12,23,18,milk,L);
            if(!item.Cursed)ink.Text("ур. "+item.weapon.level,x+3,y+s-23,s-9,21,15,milk,R,true,ink.Digits);
            return ink.Click(x,y,s,s);
        }
        void ArmsGrid(float x,float y)
        {
            var store=Sim.Store;
            weapons.Clear();
            Item preview=null;
            foreach(var item in store.arms)
                if(item.weapon.rarity==section)
                {
                    weapons.Add(item);
                    if(item.id==selected)preview=item;
                }
            int capacity=store.capacity[section];
            int last=Math.Max(0,capacity/6-1);
            if(ink.Over(x,y,569,205))scroll-=Mathf.RoundToInt(ink.Scroll);
            scroll=Mathf.Clamp(scroll,0,last);
            ink.Text("В сундуке   "+weapons.Count+" / "+capacity,x+3,y,390,31,18,cream,L);
            int price=Sim.Expansion(section);
            bool funds=Sim.Run.coins>=price;
            if(last>0)
            {
                ink.Text("Ряд "+(scroll+1)+" из "+(last+2),x+292,y,244,31,16,faint,R);
                if(ink.Button("▲",x+538,y+34,39,65,false,scroll>0))scroll--;
                if(ink.Button("▼",x+538,y+123,39,65,false,scroll<last))scroll++;
            }
            for(int j=0;j<12;j++)
            {
                int k=scroll*6+j;
                if(k>capacity)break;
                float px=x+2+89*(j%6),py=y+33+89*(j/6);
                if(k==capacity)
                {
                    bool over=ink.Over(px,py,81,81);
                    ink.Frame(px,py,81,81,over?milk:gold,coffee,8);
                    ink.Text("+",px,py-5,81,56,45,gold);
                    ink.Icon(4,px+18,py+60,22);
                    ink.Text(price.ToString(),px+30,py+44,46,29,18,funds?honey:red,C,true,ink.Digits,false,true,0,true);
                    if(ink.Click(px,py,81,81,funds))Choose(Choice.Expand,section);
                }
                else
                {
                    var item=k<weapons.Count?weapons[k]:null;
                    if(StaffCard(item,0,px,py,81,item!=null && item.id==selected))
                    {preview=item;selected=item.id;spin=swelling=0;loadout=0;}
                }
            }
            ink.Separator(x+1,y+211,568);
            ink.Text("У вас",x+1,y+217,264,32,18,cream,L);
            int count=0;Item current=null;
            for(int i=0;i<3;i++)
            {
                var item=Me.Bag.slots[i].Top;
                if(item?.Staff!=true)continue;
                if(StaffCard(item,i+1,x+1+count++*90,y+250,81,item.id==loadout))loadout=item.id;
                if(item.id==loadout)current=item;
            }
            if(current!=null)
            {
                if(current.Cursed)ink.Text("Проклятый посох\nХранить нельзя",x+285,y+252,265,76,18,faint);
                else if(ink.Button("Положить",x+300,y+266,245,48,true))Choose(Choice.Deposit,item:current.id);
            }
            else if(!Me.Bag.HasStarter)
            {
                if(ink.Button("Проклятый посох бесплатно",x+276,y+267,296,49,false,true,17))Choose(Choice.Replace);
            }
            ink.Frame(x+592,y+1,303,331,A(brass,.87f),A(night,.75f),11);
            if(preview==null)
            {
                ink.Img(Art.insignia,x+695,y+57,97,97,A(Color.white,.52f));
                ink.Text("Осмотр оружия",x+602,y+158,283,41,23,honey,C,true,ink.Title);
                ink.Text("Выберите посох в сундуке",x+594,y+202,300,35,17,cream,C,false);
                return;
            }
            var type=preview.weapon;
            ink.Text(preview.Name(Rules),x+600,y+8,285,37,22,honey,C,true,ink.Title);
            ink.Text(Rules.staff.rarities[type.rarity]+" посох",x+600,y+43,285,29,16,Color.Lerp(Gem(type.rarity),milk,.65f));
            float length=202*Mathf.Lerp(.48f,1,V.Smooth(swelling));
            var model=Stage.Exhibit(preview,0,0,spin);
            ink.Img(model,x+743-length*.5f,y+165-length*.5f,length,length);
            if(ink.Button("Взять",x+638,y+268,210,47,true,true,22))Choose(Choice.Withdraw,item:preview.id);
        }
        void SmithPanel()
        {
            float x=ink.X-401,y=ink.Y-257;
            ink.Frame(x-5,y-5,812,524,brass,night,21,4);
            ink.Frame(x,y,802,514,gold,plum,19,2);
            ink.Separator(x+42,y+74,718);
            ink.Text("Мастерская",x+7,y+14,788,50,34,honey,C,true,ink.Title);
            if(ink.Button("×",x+739,y+15,46,42,false,true,29))Choose(Choice.Close);
            ink.Text("Посохи в инвентаре",x+37,y+94,326,34,22,cream,L,true,ink.Title);
            int n=0;
            for(int i=0;i<3;i++)
            {
                var item=Me.Bag.slots[i].Top;
                if(item?.Staff!=true)continue;
                float cy=y+145+106*n++;
                bool allowed=Simulation.IsForged(item);
                var color=Gem(item.weapon.rarity);
                ink.Frame(x+33,cy,332,93,item.id==selected?gold:color,Color.Lerp(night,color,.13f),9);
                Symbol(item,x+81,cy+47,78);
                ink.Text(item.Name(Rules),x+129,cy+9,221,38,19,cream,L,true,null,false,true,0,true);
                ink.Text(!allowed?"Улучшить нельзя":Rules.staff.rarities[item.weapon.rarity],x+130,cy+44,211,38,17,allowed?Color.Lerp(color,milk,.5f):faint,L);
                if(allowed && ink.Click(x+33,cy,332,93))selected=item.id;
            }
            if(n==0)ink.Text("Пока пусто",x+36,y+160,292,40,19,faint,L);
            int odds=Sim.Odds();
            ink.Frame(x+390,y+94,378,114,brass,night,8,2);
            ink.Text("Успех",x+412,y+104,200,40,21,green,L);
            ink.Text(odds+"%",x+626,y+104,117,40,23,green,R);
            ink.Text("Без изменений",x+412,y+143,230,40,19,cream,L);
            ink.Text((100-odds)+"%",x+626,y+143,117,40,22,cream,R);
            ink.Rect(x+414,y+187,330,6,brass);ink.Rect(x+414,y+187,330*odds*.01f,6,green);
            var chosen=Sim.InBag(Me.record,selected);
            if(chosen==null)
            {
                Seal(x+574,y+295,100);
                ink.Text("Найдите посох в сундуке\nна фабрике игрушек",x+382,y+358,393,71,21,honey);
                return;
            }
            int cost=Sim.ForgeCost(chosen);
            int level=chosen.weapon.level;
            int next=level<Rules.staff.levels[1]?Rules.staff.levels[1]:
                level<Rules.staff.levels[2]?Rules.staff.levels[2]:Rules.staff.levels[3];
            string label=Talent(chosen.weapon.school,chosen.weapon.rarity,next);
            ink.Text(chosen.Name(Rules),x+395,y+220,367,41,25,honey,C,true,ink.Title);
            if(cost==0){ink.Text("Высший уровень",x+395,y+278,367,73,21,green);return;}
            bool funds=Me.record.seals>=cost;
            ink.Text("Ур. "+(level+1)+"    +2% базового урона",x+395,y+267,367,28,18,cream);
            ink.Text("Ур. "+next+"    "+label,x+395,y+300,367,30,18,aqua);
            Seal(x+459,y+366,49);
            ink.Text("Цена  "+cost+"    ·    У вас  "+Me.record.seals,x+495,y+344,270,42,20,funds?milk:red,L);
            if(ink.Button(funds?"Улучшить":"Не хватает печатей",x+419,y+409,326,57,true,funds,23))
                Choose(Choice.Smith,item:chosen.id);
        }
    }
}
