using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        static readonly string[] cofferNames={"Обычный","Редкий","Эпический","Легендарный"};
        static readonly Color arcColor=ConvertSpace.Hex("58ee83");
        void Tumblers(Treasure c,float x,float y)
        {
            int need=c.Need(Rules);
            float miss=c.miss>0?Max(0,1-(World.tick-c.miss)*Rules.Dt/.284f):0;
            float hit=Max(0,Me.hurt-.17f);
            float tremble=Config.shake*(miss*11+hit*9);
            x+=Sin(World.tick*.63f)*tremble;
            y+=Cos(World.tick*.87f)*tremble*.65f;
            float size=58;
            float angle=c.Angle(Rules,World.tick);
            float arc=Rules.factory.lockArc[c.rarity];
            Color accent=Color.Lerp(gold,red,miss);
            ink.Disc(x,y,size+4,A(night,.82f));
            ink.Ring(x,y,size+2,1.5f,accent);
            ink.Ring(x,y,size-1,4,brass);
            ink.Disc(x,y,size-6,Color.Lerp(plum,red,miss*(Config.reduceFlash?.17f:.65f)));
            ink.Ring(x,y,size-7,14,brown);
            ink.Ring(x,y,size-6,16,arcColor,arc/360,c.arc-arc*.5f,ConvertSpace.Hex("238444"));
            for(int i=0;i<24;i++)
            {
                float q=PI*i/12;
                float px=Sin(q),py=-Cos(q);
                ink.Line(x+px*35,y+py*35,x+px*(i%3==0?43:38),y+py*(i%3==0?43:38),
                    i%3==0?1.8f:1,A(cream,.76f));
            }
            float dx=Sin(angle*Deg2Rad),dy=-Cos(angle*Deg2Rad);
            ink.Line(x-dx*13,y-dy*13,x+dx*44,y+dy*44,7,night);
            ink.Line(x-dx*13,y-dy*13,x+dx*44,y+dy*44,3.8f,gold);
            ink.Triangle(x+dx*44,y+dy*44,16,21,angle,night);
            ink.Triangle(x+dx*44,y+dy*44,12,17,angle,honey);
            ink.Disc(x,y,7,brass);ink.Disc(x,y,4.2f,milk);
            ink.Frame(x-61,y+66,122,35,brass,A(night,.94f),8,1);
            ink.KeyChip(Key(Controls.UseKey),x-37,y+83,37,c.OnArc(Rules,World.tick));
            for(int i=0;i<need;i++)
            {
                float u=x+19+12*(i-.5f*(need-1));
                ink.Rect(u-4,y+79,8,8,i<c.freed?gold:brass,45);
                if(i>=c.freed)ink.Rect(u-2.55f,y+80.45f,5.1f,5.1f,night,45);
            }
        }
        void WardInfo()
        {
            if(!Me.Alive || World.lift.Locked || wheel)return;
            var target=Me.lockId<0?Sim.Aim(Me):null;
            foreach(var c in Sim.Raid.boxes)
            {
                if(c.Open || (c.p-Me.p).Sqr>11*11)continue;
                bool focused=target?.key==ActionId.Treasure && c.id==target.index;
                bool playing=c.owner==Me.Id;
                if(!focused && !playing && c.owner==0 && c.freed==0)continue;
                if(!Project(c.Clasp+V.Up*.278f,out var loc) ||
                    !Sim.map.Visible(Me.Eye(Rules),c.Clasp,c.Volume))continue;
                float x=loc.x,y=loc.y;
                if(playing)
                {
                    Tumblers(c,Clamp(x,68,ink.W-68),Clamp(y-65,68,ink.H-124));
                    continue;
                }
                bool count=c.owner!=0 || c.freed>0;
                Color dye=Color.Lerp(Gem(c.rarity),milk,.27f);
                if(count)
                {
                    float top=y-59;
                    ink.Frame(x-40,top,80,30,brass,A(night,.91f),6,1);
                    ink.Ring(x-21,top+12,6,2,gold,.57f,267);
                    ink.Rect(x-28,top+13,14,10,gold);
                    ink.Disc(x-21,top+18,2,brown);
                    ink.Text(c.freed+"/"+c.Need(Rules),x-12,top,48,30,19,cream);
                }
                if(focused)
                {
                    float cy=Clamp(ink.Y+112,37,ink.H-189);
                    string rarity=cofferNames[c.rarity];
                    float w=rarity.Length*9.5f+28;
                    ink.Frame(ink.X-w*.5f,cy-14,w,28,A(dye,.79f),A(night,.94f),6,1);
                    ink.Text(rarity,ink.X-w*.5f,cy-14,w,28,16,dye);
                }
            }
        }
        partial void FieldHUD()
        {
            if(!Sim.Away || Sim.Raid==null)return;
            WardInfo();
            if(Me.grabbedBy>=0 && Me.Alive && !World.lift.Locked)
            {
                var e=Sim.FindEnemy(Me.grabbedBy);
                string msg=Me.Held?.Special==true?Key(14)+"   ·   Бросьте предмет, чтобы атаковать":
                    Me.Held?.Staff==true?Key(12)+"   ·   Можно стрелять":"Вас схватили";
                ink.Text(msg,ink.X-271,ink.H-151,542,36,21,honey);
                if(e!=null && Sim.PartySize>1)
                {
                    ink.Frame(ink.X-113,39,226,11,brass,night,3,1);
                    ink.Rect(ink.X-111,41,(float)(222*e.arm/Rules.factory.freeArmDamage),7,aqua);
                    ink.Text("Помощь союзников",ink.X-126,11,252,27,17,cream);
                }
            }
            ExpeditionHUD();
        }
        partial void ExpeditionHUD();
    }
}
