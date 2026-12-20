using System;
using System.Globalization;
using Abyss.Core;
using UnityEngine;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        static readonly CultureInfo numerals=CultureInfo.GetCultureInfo("ru-RU");
        static readonly Color board=ConvertSpace.Hex("062634"),reed=ConvertSpace.Hex("0d5363"),
            rim=ConvertSpace.Hex("df8414"),shadowBar=ConvertSpace.Hex("090f20");
        static string SealLabel(int count)
        {
            if(count%100>=11 && count%100<=14)return "Печатей Бездны";
            int units=count%10;
            return units==1?"Печать Бездны":units>1 && units<5?"Печати Бездны":"Печатей Бездны";
        }
        void ReportFrame(float x,float y,float w,float h)
        {
            ink.Frame(x-3,y-2,w+6,h+7,A(night,.8f),night,19);
            ink.Frame(x,y,w,h,brass,rim,18,2);
            ink.Frame(x+1.6f,y+2,w-3.2f,h-4,honey,rim,17,1.3f);
            ink.Frame(x+7,y+7,w-14,h-14,shadowBar,board,12,2.3f);
            float cx=x+w*.5f;
            for(int i=1;i<27;i++)ink.Rect(x+14,y+11+i*13,w-28,1,A(blackInk,.245f));
            for(int i=-1;i<=1;i+=2)
            {
                float edge=cx+i*(w*.5f-15);
                for(int j=0;j<=1;j++)
                {
                    float top=j==0?y+15:y+h-15;
                    int sign=j==0?1:-1;
                    ink.Rect(edge-6,top-16,12,32,brass,-i*sign*45);
                    ink.Rect(edge-5,top-15,10,30,rim,-i*sign*45);
                    for(int n=-1;n<=1;n++)
                    {
                        float a=edge+n*6.2f*i;
                        float b=top+n*6.2f*sign;
                        ink.Disc(a,b,3.54f,brown);ink.Disc(a,b-.5f,2.7f,gold);ink.Disc(a-.7f,b-1.42f,1.26f,milk);
                    }
                }
                ink.Line(cx+i*81,y+30,cx+i*104,y+33,2,honey);
                ink.Disc(cx+i*104,y+32,3.2f,gold);
            }
            ink.Text("ИТОГ БОЯ",x+18,y+11,w-36,37,25,gold,C,true,ink.Title);
        }
        static readonly Color blackInk=new Color(.01f,.018f,.05f);
        void ResultPanel(ExpeditionState r,float elapsed)
        {
            var p=Me;
            float old=ink.Alpha;
            ink.Alpha*=V.Smooth((Rules.factory.reportSeconds-elapsed)/Rules.factory.reportFade);
            const float width=282,height=380;
            float x=ink.W-width-ink.W*.016f,y=.03f*ink.H,cx=x+width*.5f;
            ReportFrame(x,y,width,height);
            int facts=(p.dealt>0?1:0)+(p.recovered>0?1:0)+(p.revivals>0?1:0);
            float compress=Math.Max(0,facts-1)*21;
            float pivot=y+120-compress*.5f;
            ink.Disc(cx,pivot,69-compress*.5f,A(red,.095f));
            Seal(cx,pivot,156-compress);
            for(int j=0;j<6;j++)
            {
                float d=elapsed*1.6f+j*1.381f;
                float px=cx+(j%2==0?1:-1)*(68-compress*.31f+8*Mathf.Sin(2*d));
                float py=pivot+40*Mathf.Cos(d);
                ink.Rect(px-5,py-5,10,10,A(red,.18f));
                ink.Rect(px-2,py-2,4,4,Color.Lerp(red,milk,Mathf.Pow(Mathf.Sin(d),4)));
            }
            int amount=p.reward;
            ink.Text("+"+amount+"  "+SealLabel(amount),x+11,y+178-compress,width-22,42,22,gold,C,true,ink.Title,false,true,0,true);
            float sy=y+226-compress;
            ink.Separator(x+22,sy,width-44,gold);
            void Stat(string label,string value,float top,Color hue)
            {
                float inset=top>=y+295?10:0;
                ink.Text(label,x+23+inset,top,160,24,16,honey,L,true,ink.Title,false,true,0,true);
                ink.Text(value,x+180-inset,top,80,24,17,hue,R,true,null,false,true,0,true);
            }
            ink.Frame(x+20,y+294,width-40,65,reed,shadowBar,8,2);
            if(!r.even)
            {
                Stat("Ваш вклад",(p.share*100).ToString("0.00",numerals)+"%",sy+7,milk);
                float at=sy+32;
                if(p.dealt>0){Stat("Урон боссу",p.dealt.ToString("0.#",numerals)+" HP",at,milk);at+=22;}
                if(p.recovered>0){Stat("Лечение союзников","+"+p.recovered.ToString("0.#",numerals)+" HP",at,green);at+=22;}
                if(p.revivals>0)Stat("Воскрешения",p.revivals.ToString(),at,aqua);
                int kept=p.guaranteed?1:0;
                Stat("За вклад от 5%","+"+kept,y+301,gold);
                Stat("По доле вклада","+"+(amount-kept),y+326,gold);
            }
            else
            {
                int each=r.seals/r.participants;
                ink.Text("Награду поделили поровну",x+14,sy+7,width-28,28,16,honey);
                ink.Text("На команду   ·   "+r.seals,x+14,sy+32,width-28,25,17,milk);
                Stat("Поровну","+"+each,y+301,gold);
                Stat("По жребию","+"+(amount-each),y+326,gold);
            }
            ink.Alpha=old;
        }
        partial void ExpeditionHUD()
        {
            var raid=Sim.Raid;
            if(raid.settled)
            {
                float dt=(World.tick-raid.resultAt)*Rules.Dt;
                if(dt>=0 && dt<Rules.factory.reportSeconds)ResultPanel(raid,dt);
            }
            MapHUD();
        }
        partial void MapHUD();
    }
}
