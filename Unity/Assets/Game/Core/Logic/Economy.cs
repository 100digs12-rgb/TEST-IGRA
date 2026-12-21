using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public int Expansion(int rarity)
        {
            var c=rules.player.locker;
            return (int)Math.Min(int.MaxValue,(long)c.@base[rarity]+(long)c.step*(Store.capacity[rarity]-c.slots));
        }
        public int Stored(int rarity) => Store.arms.Count(it=>it.weapon.rarity==rarity);
        public bool CanStore(Item it) => it!=null && it.Staff && !it.Cursed && Stored(it.weapon.rarity)<Store.capacity[it.weapon.rarity];
        public int Credit(int rarity) => rules.player.blank_price[rarity];
        public int Salvage(Item weapon) => !IsForged(weapon)?0:Credit(weapon.weapon.rarity)+
            (weapon.weapon.level-1)*rules.player.blank_level[weapon.weapon.rarity];
        public static bool IsForged(Item item)=>item!=null && item.Staff && !item.Cursed;
        public int MaxLevel=>rules.staff.levels[rules.staff.levels.Length-1];
        public int ForgeCost(Item weapon) => !IsForged(weapon)||weapon.weapon.level>=MaxLevel?0:
            rules.player.forge.cost[weapon.weapon.rarity]+weapon.weapon.level/rules.player.forge.stepLevels;
        public int Odds()
        {
            int success=rules.player.forge.chance;
            foreach(var relic in Store.relics) if(relic!=null) success+=rules.player.forge.bonus[relic.variant];
            return Math.Clamp(success,0,100);
        }

        public void Coins(int value,PlayerState source=null)
        {
            int previous=Run.coins;
            Run.coins=(int)Math.Clamp((long)Run.coins+value,0,int.MaxValue);
            if(Run.coins==previous)return;
            state.coinChange=Run.coins-previous;state.lastCoins=previous;state.coinsTime=2.15f;
            if(source!=null)source.balanceTime=state.coinsTime;
            Mark();
        }
        public int Price(Target t) => t.key switch {
            ActionId.Bottle=>Shop.vial[t.index]<0?0:Shop.price[Shop.vial[t.index]],
            ActionId.Soup=>Shop.soupPrice[t.index],
            ActionId.Relic=>Shop.charm<0?0:rules.player.relic.price[Shop.charm],
            ActionId.Radio=>rules.test.radioPrice,_=>0};
        void Refuse(PlayerState p,string label)
        {
            p.Tell(label);
            Cue("full",p.p,p);
        }
        bool Funds(PlayerState p,int cost)
        {
            if(cost>=0 && Run.coins>=cost)return true;
            Cue("refuse",p.p,p);
            Shop.reaction=-1;Shop.reacting=Seconds("refuse");
            return false;
        }
        void Pay(PlayerState p,int cost,V where)
        {
            Coins(-cost,p);
            Cue("purchase",where,p,cost);
            Shop.reaction=1;Shop.reacting=Seconds("buy");
        }
        void Buy(PlayerState p,Target hit)
        {
            int j=hit.index;
            int price=Price(hit);
            if(!Funds(p,price))return;
            if(hit.key==ActionId.Radio)
            {
                if(Run.radio)return;
                Run.radio=true;Pay(p,price,hit.center);
                p.Tell("У всей команды появились рации");return;
            }
            if(hit.key==ActionId.Soup)
            {
                if(Shop.preparing!=null){p.Tell("Повар занят");return;}
                if(Shop.soup[j]<=0)return;
                int spot=-1;
                for(int l=j;l<Shop.ready.Length;l+=3) if(Shop.ready[l]==null){spot=l;break;}
                if(spot<0){p.Tell("Заберите готовую порцию");return;}
                Shop.soup[j]--;
                Shop.soupPrice[j]+=rules.player.soup.step;
                Shop.mealIndex=spot;Shop.owner=p.Id;Shop.service=0;
                Shop.preparing=Run.New(Kind.Soup,j);
                Pay(p,price,hit.center);
                p.Tell("Повар готовит порцию");
                Cue("serve",hit.center,p,j);
                return;
            }
            bool bottle=hit.key==ActionId.Bottle;
            Kind kind=bottle?Kind.Potion:Kind.Relic;
            int variant=bottle?Shop.vial[j]:Shop.charm;
            if(variant<0)return;
            if(p.Bag.carry!=null || p.Bag.Fit(kind,variant,StackSize)<0){Refuse(p,"Инвентарь заполнен");return;}
            if(bottle){Shop.vial[j]=-1;Shop.price[variant]+=rules.player.potion.step;}
            else Shop.charm=-1;
            var item=Run.New(kind,variant);
            p.Bag.Add(item,StackSize);
            p.Begin(Pose.Catch,rules.test.pickupSeconds,0,item);p.from=hit.center;
            Pay(p,price,hit.center);
            p.Tell(item.Name(rules));
        }
        void TakeBowl(PlayerState p,int j)
        {
            var item=Shop.ready[j];if(item==null)return;
            if(!p.Bag.Add(item,StackSize)){Refuse(p,"Инвентарь заполнен");return;}
            Shop.ready[j]=null;
            p.Begin(Pose.Catch,rules.test.pickupSeconds,0,item);
            p.from=Layout.Delivered(j);Mark();
            Cue("pickup",p.from,p);
        }

        public int NearestFree(string name,int slot)
        {
            var items=name=="Stores"?Store.supplies:Store.relics;
            if(items[slot]==null)return slot;
            int index=-1;
            float best=float.PositiveInfinity;
            V from=Layout.Shelf(name,slot);
            for(int i=0;i<items.Length;i++)
                if(items[i]==null)
                {
                    float d=(Layout.Shelf(name,i)-from).Sqr;
                    if(d<best){best=d;index=i;}
                }
            return index;
        }
        public bool CanPut(PlayerState p,string shelf) => shelf=="Stores"?p.Held?.Supply==true:p.Held?.kind==Kind.Relic;
        void Shelf(PlayerState p,string name,int slot)
        {
            var items=name=="Stores"?Store.supplies:Store.relics;
            bool area=CanPut(p,name);
            if(area)
            {
                slot=NearestFree(name,slot);
                if(slot<0) {Refuse(p,"На полке нет места");return;}
                var placed=items[slot]=p.Bag.Take();
                p.destination=Layout.Shelf(name,slot);
                p.Begin(Pose.Insert,Seconds("place"),slot,placed);
                Cue("store",p.destination,p,slot);Mark();
            }
            else if(items[slot]!=null)
            {
                var old=items[slot];
                if(!p.Bag.Add(old,StackSize)){Refuse(p,"Инвентарь заполнен");return;}
                p.from=Layout.Shelf(name,slot);items[slot]=null;
                p.Begin(Pose.Catch,rules.test.pickupSeconds,0,old);
                Cue("pickup",p.from,p,slot);Mark();
            }
            else p.Tell(name=="Stores"?"Возьмите зелье или похлёбку":"Возьмите реликвию");
        }

        public Item InBag(PlayerRecord record,int id)
        {
            foreach(var s in record.bag.slots)if(s.Top?.id==id)return s.Top;
            return null;
        }
        void Arsenal(PlayerState p,Intent input)
        {
            switch(input.choice)
            {
                case Choice.Deposit:
                {
                    var item=InBag(p.record,input.item);
                    if(item?.Staff!=true)return;
                    if(item.Cursed){p.Tell("Проклятый посох можно оставить на базе");return;}
                    if(!CanStore(item)){Refuse(p,"Раздел заполнен");return;}
                    foreach(var s in p.Bag.slots)if(s.Top==item){Store.arms.Add(s.Pop());break;}
                    p.noticeTime=0;
                    Cue("store",p.p,p);Mark();return;
                }
                case Choice.Withdraw:
                {
                    var item=Store.arms.Find(i=>i.id==input.item);
                    if(item==null){Refuse(p,"Этот посох уже забрали");return;}
                    if(!p.Bag.Add(item,StackSize)){Refuse(p,"Инвентарь заполнен");return;}
                    Store.arms.Remove(item);p.itemTime=DrawTime;p.noticeTime=0;
                    Cue("pickup",p.p,p);Mark();return;
                }
                case Choice.Expand:
                {
                    int r=input.arg;if(r<0||r>=Store.capacity.Length)return;
                    int cost=Expansion(r);
                    if(!Funds(p,cost))return;
                    Store.capacity[r]++;
                    Pay(p,cost,p.p);
                    p.Tell("Новый слот в оружейной");
                    return;
                }
                case Choice.Replace:
                    Replace(p);return;
            }
        }
        void Replace(PlayerState p)
        {
            if(p.Bag.HasStarter){p.Tell("Посох уже в инвентаре");return;}
            if(p.Bag.carry!=null || p.Bag.Fit(Kind.Staff,-1,StackSize)<0){Refuse(p,"Освободите слот");return;}
            var abandoned=Store.floor.Find(d=>d.item.Cursed && d.source==p.Id);
            var item=abandoned?.item??Run.New(Kind.Staff,-1);
            if(abandoned!=null)Store.floor.Remove(abandoned);
            p.Bag.Add(item,StackSize);
            p.itemTime=DrawTime;
            p.Tell("Проклятый посох огня получен");
            Cue("pickup",p.p,p);Mark();
        }
        void TidyBase()
        {
            var floor=new List<Drop>(Store.floor);
            Store.floor.Clear();
            if(Store.press!=null){floor.Add(new Drop{item=Store.press});Store.press=null;}
            for(int i=0;i<Shop.ready.Length;i++)
            {
                if(Shop.ready[i]==null)continue;
                floor.Add(new Drop{item=Shop.ready[i]});Shop.ready[i]=null;
            }
            int next=0,supplies=0,relics=0;
            var overflow=new List<Drop>();
            foreach(var d in floor)
            {
                var item=d.item;
                if(CanStore(item)){Store.arms.Add(item);continue;}
                if(item.Supply)
                {
                    while(next<Store.supplies.Length && Store.supplies[next]!=null)next++;
                    if(next<Store.supplies.Length){Store.supplies[next++]=item;continue;}
                }
                if(item.Staff){overflow.Add(d);continue;}
                int n=item.Supply?supplies++:relics++;
                string zone=item.Supply?"Stores":"Forge";
                int columns=item.Supply?10:6;
                const float spacing=.49f;
                d.p=Layout.At(zone,(n%columns-(columns-1)*.5f)*spacing,-1.23f-(n/columns)*.51f,ItemHeight(item));
                d.yaw=-Layout.zones[zone][3];d.velocity=default;d.wait=0;d.resting=true;
                StartMotion(d,false);
                d.p.y+=ItemPivot(item)-ItemHeight(item)+(item.kind==Kind.Soul?.143f:0);
                Store.floor.Add(d);
            }
            ArrangeArsenal(overflow);
            Mark();
        }
        // Pack by the actual width of the crown. Each horizontal row starts at
        // the chest, with the ferrules pointing out into the aisle. Preserve
        // item identity and never count overflow in the chest's UI.
        void ArrangeArsenal(List<Drop> rods)
        {
            const float stride=2.631f;
            int row=0;
            float right=0,left=0,nextHeight=0,baseHeight=0;
            for(int j=0;j<rods.Count;j++)
            {
                var d=rods[j];
                var fit=rules.Fit(d.item.weapon);
                float span=Max(.471f,fit.Width+.102f);
                float x;
                if(j==0 || left-span<-6.148f && right+span>1.579f)
                {
                    if(j!=0 && ++row==4)
                    {
                        row=0;baseHeight=nextHeight+.014f;
                    }
                    x=0;left=-span*.5f;right=span*.5f;
                }
                else if(right<=-left && right+span<=1.579f || left-span<-6.148f)
                {
                    x=right+span*.5f;right+=span;
                }
                else
                {
                    x=left-span*.5f;left-=span;
                }
                d.yaw=-Layout.zones["Chest"][3]-90;
                d.velocity=default;d.wait=0;d.resting=true;
                StartMotion(d,false);
                var axis=V.Right.Turn(d.yaw);
                var front=V.Look(d.yaw);
                float c=Cos(fit.Pitch),s=Sin(fit.Pitch);
                d.axis=axis*c+V.Up*s;
                d.ahead=axis*s-V.Up*c;
                var center=Layout.At("Chest",x,-2.085f-row*stride,baseHeight+.0005f);
                d.p=center+axis*fit.Mid+front*fit.Side+V.Up*fit.Foot+d.axis*ItemPivot(d.item);
                nextHeight=Max(nextHeight,baseHeight+fit.Thickness);
                Store.floor.Add(d);
            }
        }
    }
}
