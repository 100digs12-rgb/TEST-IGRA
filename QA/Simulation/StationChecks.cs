using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static V West=-V.Right;
    static V North=V.Forward;
    static V South=-V.Forward;
    static void Approach(Simulation s,PlayerState p,ActionId key,int k=0,V offset=default,bool click=true,double time=.02)
    {
        V goal=s.StationPoint(key,k);
        if(offset.Sqr<.0001f)offset=key switch{
            ActionId.Press or ActionId.Lever or ActionId.TakePress=>V.Right*1.632f,
            ActionId.Bottle or ActionId.Relic or ActionId.Shelf or ActionId.Radio=>West*1.65f,
            ActionId.Meal or ActionId.Soup=>West*2.15f,
            ActionId.Lift=>new V(-1.35f,0,1.31f),
            _=>South*1.62f};
        V position=goal.WithY(goal.y<-1?s.Layout.lower:0)+offset;
        Check(!s.map.Blocked(position,1.86f,.36f),"Stand "+key+" "+k+" at "+position);
        p.Warp(position,0);
        var intent=LookAt(s,p,goal);
        s.Command(p.Id,intent);
        s.Advance(.02);
        var target=s.Aim(p);
        Check(target?.key==key && (k<0||target.index==k),$"expected {key} {k} at {p.p} -> {goal}, got {target?.key} {target?.index}");
        if(click)Press(s,p,Buttons.Interact,time);
    }
    static void Choose(Simulation s,PlayerState p,Choice choice,int arg=0,int arg2=0,int id=0,double time=.02)
    {
        s.Command(p.Id,new Intent{choice=choice,arg=arg,arg2=arg2,item=id,yaw=p.yaw,pitch=p.pitch});
        s.Advance(time);
    }
    static void ShopTest()
    {
        var s=Fresh();var p=s.Players[0];
        var ally=s.Join(new Profile{id="ally"});
        Check(s.Shop.soup.Sum()==9 && s.Shop.vial.Length==10 && s.Shop.vial.All(k=>k>=0 && k<5),"stock");
        s.Shop.charm=2;
        for(int i=0;i<10;i++)Approach(s,p,ActionId.Bottle,i,click:false);
        for(int i=0;i<3;i++)Approach(s,p,ActionId.Soup,i,click:false);
        for(int i=0;i<30;i++)Approach(s,p,ActionId.Shelf,i,click:false);
        for(int i=0;i<10;i++)Approach(s,p,ActionId.Charms,i,offset:South*2,click:false);
        Approach(s,p,ActionId.Resurrect,click:false);
        Approach(s,p,ActionId.Lift,click:false);
        int k=s.Shop.vial[4],price=s.Shop.price[k];
        s.Run.coins=price-1;
        int refusals=0;
        s.Sound+=e=>{if(e.name=="refuse")refusals++;};
        Approach(s,p,ActionId.Bottle,4);s.Advance(.5);
        Check(refusals==1 && s.Shop.vial[4]==k && s.Run.coins==price-1 && s.Shop.price[k]==price,"refusal");
        s.Run.coins=price;
        Press(s,p,Buttons.Interact,.32);
        var item=p.Held;
        Check(s.Shop.vial[4]==-1&&s.Run.coins==0&&s.Shop.price[k]==price+5&&item.kind==Kind.Potion,"exact price");
        Approach(s,p,ActionId.Shelf,2,time:.5);
        Check(s.Store.supplies[2]==item&&p.Held==null,"shelf");
        p.Bag.Add(s.Run.New(Kind.Soup,2),5);
        p.Bag.Add(s.Run.New(Kind.Soup,2),5);
        Press(s,p,Buttons.Interact,.5);
        Check(s.Store.supplies[2]==item&&s.Store.supplies.Count(it=>it!=null)==2&&p.Bag.slots[p.Bag.active].Count==1,"nearest");
        Press(s,p,Buttons.Slot1,.3);Press(s,p,Buttons.Interact,.4);
        Check(p.Held==item&&s.Store.supplies[2]==null,"shelf pickup");
        s.Run.coins=1300;
        Approach(s,p,ActionId.Relic,10);
        Check(s.Shop.charm==2&&s.Run.coins==1300,"no slots");
        p.Bag.Take();
        Press(s,p,Buttons.Interact,.4);
        Check(s.Shop.charm==-1&&s.Run.coins==1150&&p.Held?.kind==Kind.Relic,"relic");
        Approach(s,p,ActionId.Charms,0,South*2,time:.4);
        Check(s.Odds()==61&&s.Store.relics[0]?.variant==2,"shield");
        Approach(s,p,ActionId.Radio);
        Check(s.Run.radio&&s.Run.coins==1150-rules.test.radioPrice,"radio");
        int gold=s.Run.coins;
        Approach(s,p,ActionId.Soup,1);
        Check(s.Shop.preparing?.variant==1 && s.Shop.soup[1]==2 && s.Shop.soupPrice[1]==26&&s.Run.coins==gold-25,"buy soup");
        Press(s,p,Buttons.Interact);
        Check(s.Run.coins==gold-25&&s.Shop.ready[1]==null,"busy chef");
        s.Advance(3.8);
        var bowl=s.Shop.ready[1];
        Check(bowl!=null&&s.Shop.preparing==null,"ready");
        Approach(s,ally,ActionId.Meal,1,West*1.11f,time:.4);
        Check(ally.Held==bowl&&s.Shop.ready[1]==null,"shared meal");
        s.Restock();
        Check(s.Shop.soup[1]==3 && s.Shop.soupPrice[1]==26 && s.Shop.price[k]==price+5,"restock retains prices");
    }
    static void StorageTest()
    {
        var s=Fresh();var p=s.Players[0];
        var a=s.Run.New(Kind.Staff,1,School.Frost);
        var b=s.Run.New(Kind.Staff,1,School.Frost);
        a.weapon.level=16;b.weapon.level=12;
        p.Bag.Add(a,5);p.Bag.Add(b,5);
        Approach(s,p,ActionId.Arsenal,time:1);
        Check(p.panel==Panel.Arsenal,"arsenal");
        Choose(s,p,Choice.Expand,1);
        Check(s.Store.capacity.SequenceEqual(new[]{5,6,5,5})&&s.Expansion(1)==125&&s.Run.coins==500,"expand");
        Choose(s,p,Choice.Deposit,id:a.id);
        Choose(s,p,Choice.Deposit,id:b.id);
        Check(s.Stored(1)==2 && p.Bag.slots[2].Count==0,"deposit");
        p.Bag.Add(s.Run.New(Kind.Potion,1),5);
        Choose(s,p,Choice.Withdraw,id:b.id);
        Check(p.Bag.slots[2].Top==b&&b.weapon.level==12 &&s.Stored(1)==1,"identity");
        Choose(s,p,Choice.Withdraw,id:a.id);
        Check(p.panel==Panel.Arsenal && s.Stored(1)==1 &&s.Store.arms[0]==a,"full arsenal");
        p.Bag.slots[0].Pop();
        Choose(s,p,Choice.Replace);
        Check(p.Held.Cursed && s.Run.coins==500,"free replacement");
        Choose(s,p,Choice.Close);
        Check(p.panel==Panel.None,"exit menu");
        Console.WriteLine("Shared shop, shelves, prices, slots OK");
    }
    static void ForgeTest()
    {
        foreach(int roll in new[]{1,60,61,100,65})
        {
            var s=Fresh();var p=s.Players[0];var a=s.Run.New(Kind.Staff,0,School.Rage);
            a.weapon.level=9;p.record.seals=12;p.Bag.Add(a,5);
            Check(s.ForgeCost(a)==1&&s.ForgeCost(p.Bag.slots[0].Top)==0,"level cost");
            var ally=s.Join(new Profile{id="ally"});
            if(roll==65)
            {
                for(int i=0;i<3;i++)s.Store.relics[i]=s.Run.New(Kind.Relic,i);
                Check(s.Odds()==66,"odds");
            }
            Approach(s,p,ActionId.Forge,time:.2);
            Choose(s,p,Choice.Smith,id:a.id);
            Check(s.state.smith.Used&&p.record.seals==11,"one cost");
            if(roll==65)
            {
                Approach(s,ally,ActionId.Charms,1,South*2);
                Check(s.Odds()==64&&s.state.smith.chance==66,"snapshot");
            }
            for(int seed=1;;seed++)
            {
                var dice=new Dice(seed);
                if(dice.Roll(100)+1==roll){s.Run.dice=new Dice(seed);break;}
            }
            var hash=s.Run.dice.state;
            s.Advance(3.79);
            Check(s.Run.dice.state==hash&&a.weapon.level==9&&s.state.smith.hits==2,"no early roll");
            s.Advance(.26);
            Check(s.state.smith.hits==3&&s.Run.dice.state!=hash&&a.weapon.level==(roll<=60||roll==65?10:9),"third hit "+roll);
            s.Advance(1.2);
            Check(p.pose==Pose.Idle&&!s.state.smith.Used &&s.InBag(p.record,a.id)==a &&p.record.seals==11,"smith done");
            a.weapon.level=10;Check(s.ForgeCost(a)==2,"target 11");
            a.weapon.level=30;Check(s.ForgeCost(a)==0,"target 31");
        }
        var press=Fresh();
        var op=press.Players[0];var other=press.Join(new Profile{id="other"});
        var it=press.Run.New(Kind.Staff,2,School.Heal);it.weapon.level=6;
        Approach(press,op,ActionId.Press,time:.5);
        Check(press.Store.press==null,"cursed");
        op.Bag.Add(it,5);
        Press(press,op,Buttons.Interact,.46);
        Check(press.Store.press==it&&press.state.press.quote==375&&press.Run.coins==600,"quote");
        Approach(press,other,ActionId.TakePress,offset:new V(1.2f,0,.81f),time:.3);
        Check(other.Held==it &&press.Store.press==null,"withdraw press");
        Press(press,other,Buttons.Interact,.5);
        Check(press.Store.press==it,"press returned");
        Approach(press,op,ActionId.Lever,0,time:.2);
        Check(press.state.press.Used,"start press");
        Press(press,other,Buttons.Interact,1.57);
        Check(press.Store.press==it&&press.Run.coins==600,"locked");
        press.Advance(.25);
        Check(press.Store.press==null&&press.Run.coins==975,"salvage");
        press.Advance(3);
        Check(!press.state.press.Used &&press.Run.coins==975,"no duplicate");
        Console.WriteLine("Smith limits, timing, fixed odds (1/60/61/65/100), shared press OK");
    }
    static void WardrobeTest()
    {
        var s=Fresh();var p=s.Players[0];var second=s.Join(new Profile{id="second"});
        Approach(s,p,ActionId.Closet);
        Approach(s,second,ActionId.Closet,0,new V(1,0,-1.7f));
        Check(p.panel==Panel.Closet&&second.panel==Panel.None && s.state.cabinet==p.Id,"closet exclusivity");
        Choose(s,p,Choice.Dress,0,second.record.team);
        Check(p.panel==Panel.Closet,"taken color");
        Choose(s,p,Choice.Dress,1,9);
        Check(p.panel==Panel.Closet,"locked skin");
        Choose(s,p,Choice.Dress,0,9);
        s.Advance(1.32);
        Check(p.record.team!=9&&s.state.cabinet==p.Id,"not changed outside");
        s.Advance(.35);
        Check(p.record.team==9&&p.pose==Pose.Dress,"swallowed");
        s.Advance(1.41);
        Check(p.pose==Pose.Idle && s.state.cabinet==0 && p.p.Equals(p.from),"returned");
        for(int seat=0;seat<5;seat++)
        {
            V anchor=s.Layout.Seat(seat);
            var toward=V.Look(180-s.Layout.zones[s.Layout.SeatId(seat)][3]);
            Approach(s,p,ActionId.Seat,seat,toward*1.06f,time:.85);
            Check(p.Seated && p.p.Equals(anchor) &&p.Held.Cursed,"sit "+seat);
            s.Command(p.Id,new Intent{yaw=p.seatYaw+151});
            s.Advance(.2);
            Check(Math.Abs(V.Wrap(p.yaw-p.seatYaw)-85)<.01,"seated limit");
            Choose(s,p,Choice.Gesture,seat%4);
            Check(p.Emoting,"seat gesture");
            Press(s,p,Buttons.Jump,.76);
            Check(!p.Seated && p.Held.Cursed && !s.map.Blocked(p.p,1.86f,.36f),"stand "+seat);
        }
        Console.WriteLine("Color exclusivity, wardrobe, emotes and all 5 seats OK");
    }
    static partial void Stations(string[] args)
    {
        ShopTest();StorageTest();ForgeTest();WardrobeTest();FullWorkshop();
        BattleTests(args);
    }
    static partial void BattleTests(string[] args);
}
