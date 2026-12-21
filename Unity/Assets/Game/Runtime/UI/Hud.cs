using System;
using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using static Abyss.Ink;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        static readonly Color green=ConvertSpace.Hex("72ff69"),yellow=ConvertSpace.Hex("ffdc3c"),
            amber=ConvertSpace.Hex("ff8e27"),coffee=ConvertSpace.Hex("311a1c"),slate=ConvertSpace.Hex("151423");
        class Change
        {
            public bool seals;
            public int amount;
            public float remaining=2.1f;
        }
        Simulation tracked;
        int previousCoins,previousSeals;
        readonly List<Change> changes=new List<Change>();
        void MonitorBalance()
        {
            if(Sim==null || Me==null){tracked=null;changes.Clear();return;}
            int coin=Sim.Run.coins,seal=Me.record.seals;
            if(tracked==Sim)
            {
                if(coin!=previousCoins)changes.Add(new Change{amount=coin-previousCoins});
                if(seal!=previousSeals)changes.Add(new Change{amount=seal-previousSeals,seals=true});
            }
            else{tracked=Sim;changes.Clear();}
            previousCoins=coin;previousSeals=seal;
            if(changes.Count>9)changes.RemoveRange(0,changes.Count-9);
        }
        void Seal(float x,float y,float size)
        {
            var pic=Stage.Thumbnail();
            if(pic) {ink.Img(pic,x-size*.5f,y-size*.5f,size,size);return;}
            float r=size*.45f;
            ink.Disc(x,y,r,slate);
            for(int i=0;i<5;i++)
            {
                float t=i*1.257f;
                ink.Line(x+Mathf.Sin(t)*r,y-Mathf.Cos(t)*r,x+Mathf.Sin(t+1.257f)*r,y-Mathf.Cos(t+1.257f)*r,2,brass);
            }
            ink.Ring(x,y,r*.74f,3,red,.82f,92);
            ink.Ring(x,y+1,r*.41f,3,red,.83f,225);
            ink.Disc(x,y,2,milk);
        }
        void Purse(float right,float y)
        {
            int amount=Sim.Run.coins;
            const int height=35;
            ink.Icon(4,right-16,y+17,38);
            ink.Text(amount.ToString(),right-210,y-3,168,38,27,honey,R,true,ink.Title);
            Seal(right-16,y+height+17,38);
            ink.Text(Me.record.seals.ToString(),right-210,y+height-3,168,38,27,cream,R,true,ink.Title);
            int coinsShown=0,sealsShown=0;
            for(int i=changes.Count-1;i>=0;i--)
            {
                var value=changes[i];
                float t=Mathf.Clamp01(value.remaining/2.1f);
                string delta=(value.amount>0?"+":"−")+Math.Abs(value.amount);
                int length=(value.seals?Me.record.seals:amount).ToString().Length;
                int order=value.seals?sealsShown++:coinsShown++;
                float px=right-51-17*length-60*t-72*order;
                ink.Text(delta,px-135,y+(value.seals?height:0)-1+16*t,135,27,21,A(value.amount>0?green:red,Mathf.Min(1,2.1f*t)),R);
                if((value.remaining-=Frame)<=0)changes.RemoveAt(i);
            }
        }
        void Vitals(double amount,double cap,bool life,float x,float y)
        {
            var c=life?green:yellow;
            for(int j=0;j<2;j++)
            {
                float offset=j==0?1:0;Color pigment=j==0?A(night,.94f):c;
                if(life)
                {
                    ink.Rect(x+1+offset,y+12+offset*2,26,8,pigment);
                    ink.Rect(x+10+offset,y+3+offset*2,8,26,pigment);
                }
                else
                {
                    ink.Triangle(x+17+offset,y+9+offset*2,11,21,34,pigment);
                    ink.Rect(x+15+offset,y+15+2*offset,16,5,pigment);
                    ink.Triangle(x+13+offset,y+23+offset*2,11,22,211,pigment);
                }
            }
            string num=Math.Max(0,(int)Math.Ceiling(amount)).ToString();
            float left=x+36,upper=left+num.Length*17.4f+3;
            ink.Text(num,left+1,y-6,124,44,35,A(c,.29f),L,true,ink.Digits,true,false);
            ink.Text(num,left,y-7,124,44,34,Color.Lerp(c,milk,.55f),L,true,ink.Digits,true);
            ink.Text("/ "+Mathf.RoundToInt((float)cap),upper,y-2,149,25,20,Color.Lerp(c,milk,.39f),L,true,ink.Digits,true);
        }
        void Meter()
        {
            float x=ink.W-86,y=ink.H-84,a=(float)Me.record.charge;
            ink.Disc(x,y,46,A(night,.79f));
            var arc=a>=1?gold:amber;
            if(a>=1)ink.Ring(x,y,52,5,A(gold,.11f+.045f*Mathf.Sin(Stage.TimeInScene*3)));
            ink.Ring(x,y,46,1.6f,cream);
            ink.Ring(x,y,43,9,A(brass,.32f));
            ink.Ring(x,y,43,9,arc,a,0,gold);
            ink.Ring(x,y,32,1.4f,honey);
            ink.Text(Mathf.FloorToInt(a*100)+"%",x-32,y-17,64,34,22,a>=1?milk:cream,C,true,ink.Digits,false);
            string combo="×"+Me.combo;
            ink.Text(combo,x-70,y+27,129,40,27,gold,R,true,ink.Digits,true,true,0,true);
        }
        void Symbol(Item it,float x,float y,float size)
        {
            if(it==null)return;
            if(it.kind==Kind.Staff || it.kind==Kind.Toy)
                ink.Img(Stage.Thumbnail(it),x-size*.5f,y-size*.5f,size,size);
            else ink.Icon(it.kind switch {Kind.Potion=>9+it.variant, Kind.Relic=>14+it.variant, Kind.Soup=>18+it.variant,_=>17},x,y,size);
        }
        void Pocket()
        {
            float left=ink.X-109,y=ink.H-85;
            var bag=Me.Bag;
            for(int i=0;i<3;i++)
            {
                bool on=i==bag.active && bag.carry==null;
                var slot=bag.slots[i];
                float x=left+76*i;
                if(on)ink.Frame(x-3,y-3,72,72,A(amber,.41f),A(amber,.19f),10,3);
                ink.Frame(x,y,66,66,on?gold:A(brass,.87f),A(coffee,on?.97f:.72f),7,on?3:2);
                ink.Frame(x+5,y+5,56,56,on?A(honey,.35f):A(brass,.31f),A(night,.31f),4,1);
                string key=Key(9+i);
                if(slot.Top==null)ink.Text(key,x+1,y+1,64,64,30,A(on?gold:cream,.72f),C,true,ink.Title,false,true,0,true);
                else
                {
                    Symbol(slot.Top,x+33,y+33,58);
                    ink.Text(key,x+4,y,31,23,17,cream,L,true,ink.Digits,false,true,0,true);
                    if(slot.Count>1)ink.Text("×"+slot.Count,x+14,y+38,46,24,18,cream,R);
                    if(Simulation.IsForged(slot.Top))
                        ink.Text(slot.Top.weapon.level.ToString(),x+12,y+38,48,24,17,Color.Lerp(Gem(slot.Top.weapon.rarity),milk,.65f),R);
                }
            }
            Item held=bag.Held;
            if(held==null || !Config.tips || Me.noticeTime>.01f || Me.Busy || Me.Seated || Me.Emoting)return;
            bool extra=held.Special;
            string line=held.Name(Rules);
            if(extra)line+="  ·  "+Key(14)+"  бросить";
            if(held.kind==Kind.Soup)line+="  ·  "+Key(12)+"  выпить";
            if(held.kind==Kind.Potion)line+="  ·  "+Key(12)+"  себе    "+Key(13)+"  союзнику";
            if(Me.itemTime>0 || extra || !held.Staff)
                ink.Text(line,ink.X-275,y-36,550,32,17,cream,C,true,null,false,true,0,true);
        }
        void BeamPrompt(PlayerState p)
        {
            bool holding=p.pose==Pose.Tether;
            if(p.Busy && !holding || p.front || p.Seated || p.noticeTime>.01f && !holding)return;
            var target=holding?null:Sim.BeamAim(p);
            var drop=holding?Sim.FindDrop(p.poseArg):null;
            var item=holding?drop?.item:Sim.BeamItem(target);
            if(item==null)return;
            float distance=holding?V.Distance(p.Eye(Rules),drop.p):target.distance;
            string line=holding?"Колесо вниз — ближе     вверх — дальше":
                "Удерживайте "+Key(13)+"   ·   "+item.Name(Rules);
            string label=line+"    "+distance.ToString("0.0")+" м";
            float width=Mathf.Clamp(36+label.Length*9.3f,222,ink.W-36);
            float y=ink.Y-152;
            ink.Frame(ink.X-width*.5f,y,width,36,A(holding?cream:gold,.77f),A(night,.89f),8,1.35f);
            ink.Text(label,ink.X-width*.5f+6,y,width-12,36,17,holding?milk:cream,C,true,null,false,true,0,true);
        }
        void ActiveHUD()
        {
            var p=Me;
            if(p.hurt>0 && !Config.reduceFlash)
            {
                float a=p.hurt*.52f;
                ink.Rect(0,0,ink.W,ink.H*.21f,A(red,a),0,A(red,0));
                ink.Rect(0,ink.H*.79f,ink.W,ink.H*.21f,A(red,0),0,A(red,a));
            }
            if(World.lift.Locked)return;
            if(!Sim.Away)Purse(ink.W-27,19);
            if(!p.Alive)
            {
                var ally=Stage.PointOfView;
                if(ally!=null && ally.Alive && !ReadingMap)
                {
                    int count=0;
                    foreach(var q in World.players)if(q.connected && q.Alive)count++;
                    bool options=count>1 && Config.tips;
                    float h=options?71:46;
                    ink.Frame(ink.X-233,ink.H-h-24,466,h,brass,A(night,.92f),10,2);
                    ink.Text("Наблюдение    ·    "+ally.record.name,ink.X-219,ink.H-h-19,438,34,21,honey,C,true,null,false,true,0,true);
                    if(options)ink.Text(Key(13)+"   назад         "+Key(12)+"   следующий союзник",ink.X-220,ink.H-56,440,25,16,cream,C,true,null,false,true,0,true);
                }
                return;
            }
            if(VoicePreview || ReadingMap && ink.W<1200)return;
            Vitals(p.record.hp,p.MaxHP(Rules),true,25,20);
            Vitals(p.record.stamina,p.MaxEnergy(Rules),false,25,56);
            if(ReadingMap)return;
            if(p.Held?.weapon?.FireStaff==true || p.mana<Rules.staff.stream.capacity)ManaBar(p);
            if(DeveloperProfile)DevLabel();
            Pocket();
            Meter();
            if(p.pose==Pose.Dress || p.pose==Pose.Hammer || p.pose==Pose.Press || p.lockId>=0 || wheel)return;
            if(!p.Seated)
            {
                ink.Disc(ink.X,ink.Y,3.8f,A(night,.84f));ink.Disc(ink.X,ink.Y,2.15f,milk);
            }
            if(p.liftHold>0)return;
            if(!Config.tips)return;
            var t=p.Busy?null:Sim.Aim(p);
            if(t?.key!=ActionId.TakePress && t?.key!=ActionId.Lever)BeamPrompt(p);
            if(t==null)return;
            string prompt=Caption(t);
            if(string.IsNullOrEmpty(prompt))return;
            int price=Sim.Price(t);
            var key=Key(Controls.UseKey);
            float kw=Math.Max(31,key.Length*9+10);
            float w=Mathf.Clamp(32+kw+prompt.Length*10+(price>0?82:0),138,ink.W-34);
            float x=ink.X-w*.5f,y=p.Seated||p.front?ink.H-156:ink.Y+52;
            ink.Frame(x,y,w,42,A(t.blocked?brass:gold,.77f),A(night,.87f),8,1.5f);
            ink.KeyChip(key,x+kw*.5f+10,y+21,kw,!t.blocked);
            ink.Text(prompt,x+kw+19,y,w-kw-29-(price>0?82:0),42,18,t.blocked?faint:milk,C,true,null,false,true,0,true);
            if(price>0)
            {
                ink.Text(price.ToString(),x+w-91,y,54,42,19,price>Sim.Run.coins?red:gold,R,true,ink.Digits);
                ink.Icon(4,x+w-21,y+21,25);
            }
        }
        string Caption(Target t)
        {
            if(t.blocked)return t.key==ActionId.Soup?"Повар занят":"Занято";
            int i=t.index;
            var shop=Sim.Shop;
            var r=Rules.player;
            switch(t.key)
            {
                case ActionId.Meal:return "Забрать  ·  "+shop.ready[i]?.Name(Rules);
                case ActionId.Soup:return r.soup.names[i]+"   +"+r.soup.heal[i]+" HP";
                case ActionId.Bottle:
                    int k=shop.vial[i];
                    return k<0?null:r.potion.names[k]+"   +"+r.potion.gain[k].ToString("0.#");
                case ActionId.Relic:return shop.charm<0?null:r.relic.names[shop.charm]+"   +"+r.forge.bonus[shop.charm]+"%";
                case ActionId.Radio:return "Купить рации для команды";
                case ActionId.Seat:return Me.Seated?"Встать":"Сесть";
                case ActionId.Closet:return "Гардероб";
                case ActionId.Arsenal:return "Оружейная";
                case ActionId.Lift:return World.lift.stage!=Passage.Ground?null:!Sim.Power?"Нет питания":Sim.Away?"Удерживать 3 с для подъёма":"Удерживать 3 с для спуска";
                case ActionId.Resurrect:return World.tray!=null?"Уколоть палец  ·  −25% HP":Me.Bag.carry?.kind==Kind.Soul?"Вставить душу":"Для воскрешения нужна душа";
                case ActionId.Forge:return "Ковка оружия";
                case ActionId.TakePress:return "Забрать";
                case ActionId.Press:return "Положить в пресс";
                case ActionId.Lever:return "Переработать  ·  +"+Sim.Salvage(Sim.Store.press)+" дубл.";
                case ActionId.Shelf:case ActionId.Charms:
                    bool shelf=t.key==ActionId.Shelf;
                    if(Sim.CanPut(Me,t.zone))return Sim.NearestFree(t.zone,i)<0?"На полке нет места":"Поставить  ·  "+Me.Held.Name(Rules);
                    var item=(shelf?Sim.Store.supplies:Sim.Store.relics)[i];
                    return item!=null?"Взять  ·  "+item.Name(Rules):shelf?"Полка припасов":"Полка реликвий";
                case ActionId.Pickup:return "Подобрать  ·  "+Sim.FindDrop(i)?.item.Name(Rules);
                case ActionId.Pedestal:return "Поставить игрушку";
                case ActionId.Toy:return "Взять игрушку";
                case ActionId.Treasure:return Sim.Vault(i)?.freed>0?"Продолжить":"Вскрыть сундук";
                default:return null;
            }
        }
    }
}
