using System;
using System.Linq;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    static int RollSeed(int target)
    {
        for(int seed=1;seed<50000;seed++)
        {
            var d=new Dice(seed);
            if(d.Roll(100)+1==target)return seed;
        }
        throw new InvalidOperationException("No deterministic draw");
    }

    static void Attempt(Simulation s,PlayerState p,Item weapon,int result,int expectedPrice,bool success)
    {
        int initial=p.record.seals, level=weapon.weapon.level;
        Check(s.ForgeCost(weapon)==expectedPrice,"Displayed cost "+level);
        if(p.panel!=Panel.Forge)Approach(s,p,ActionId.Forge,time:.2);
        Choose(s,p,Choice.Smith,id:weapon.id);
        if(expectedPrice==0 || initial<expectedPrice)
        {
            Check(!s.state.smith.Used && p.record.seals==initial && weapon.weapon.level==level,"Cannot forge "+level);
            return;
        }
        var job=s.state.smith;
        Check(job.Used && job.quote==expectedPrice && initial-expectedPrice==p.record.seals,"Payment "+level);
        s.Run.dice=new Dice(RollSeed(result));
        s.Advance(3.90);
        Check(job.hits==2 && weapon.weapon.level==level,"Exactly two strikes");
        s.Advance(.144);
        Check(job.hits==3 && job.success==success && weapon.weapon.level==(success?level+1:level),"Third strike");
        s.Advance(1.48);
        Check(!s.state.smith.Used && p.record.seals==initial-expectedPrice &&
              s.InBag(p.record,weapon.id)==weapon,"One payment, weapon retained");
    }

    static void WorkshopSeries()
    {
        for(int grade=0;grade<4;grade++)
        {
            var s=Fresh();var p=s.Players[0];
            var w=s.Run.New(Kind.Staff,grade,School.Frost);
            p.Bag.Add(w,5);
            p.record.seals=100;
            for(int level=1;level<30;level++)
            {
                Check(w.weapon.level==level && s.Odds()==60,"No level or rarity bias");
                int cost=(grade<2?1:2)+(level<10?0:level<20?1:2);
                Attempt(s,p,w,60,cost,true);
            }
            Check(p.record.seals==(grade<2?41:12),"Total 59 or 88");
            Attempt(s,p,w,1,0,false);
        }
        {
            var s=Fresh();var p=s.Players[0];
            var w=s.Run.New(Kind.Staff,3,School.Poison);w.weapon.level=20;
            p.Bag.Add(w,5);
            p.record.seals=3;Attempt(s,p,w,1,4,false);
            p.record.seals=8;Attempt(s,p,w,61,4,false);
            Check(p.record.seals==4 && w.weapon.level==20,"Legendary remains 20");
            Attempt(s,p,w,60,4,true);
            Check(p.record.seals==0 && w.weapon.level==21,"Legendary to 21");
        }

        for(int type=0;type<3;type++)
        {
            var s=Fresh();var p=s.Players[0];p.record.seals=3;
            var w=s.Run.New(Kind.Staff,0,School.Fire);
            p.Bag.Add(w,5);
            for(int i=0;i<10;i++)
            {
                var relic=s.Run.New(Kind.Relic,type);
                Check(p.Bag.Add(relic,5),"Room for relic");
                Approach(s,p,ActionId.Charms,i,South*2,time:.54);
                Check(s.Store.relics[i]==relic,"Relic slot "+i);
            }
            Check(s.Odds()==90-10*type,"Full relic shelf");
            var ids=s.Store.relics.Select(it=>it.id).ToArray();
            Attempt(s,p,w,70,1,true);
            Check(ids.SequenceEqual(s.Store.relics.Select(it=>it.id)),"No relics consumed");
            for(int i=0;i<10;i++)
            {
                Approach(s,p,ActionId.Charms,i,South*2,time:.54);
                Check(s.Store.relics[i]==null && p.Held?.id==ids[i],"Return relic "+i);
                p.Bag.Take();
            }
            Check(s.Odds()==60,"Return to 60");
        }
        {
            var s=Fresh();var p=s.Players[0];
            for(int i=0;i<3;i++)
            {
                p.Bag.Add(s.Run.New(Kind.Relic,i),5);
                Approach(s,p,ActionId.Charms,i,South*2,time:.54);
                Check(s.Odds()==new[]{63,65,66}[i],"Mixed relics");
            }
            Approach(s,p,ActionId.Charms,0,South*2,time:.54);
            Approach(s,p,ActionId.Charms,5,South*2,time:.54);
            Check(s.Odds()==66,"No ordering bias");
            Approach(s,p,ActionId.Charms,1,South*2,time:.54);
            Check(s.Odds()==64,"Skull removed");
            var w=s.Run.New(Kind.Staff,1,School.Rage);
            p.Bag.Add(w,5);p.record.seals=4;
            Attempt(s,p,w,65,1,false);
        }
    }

    static void PriceAfterTrip(int type,bool success)
    {
        var s=Fresh(311+type);var p=s.Players[0];
        s.Shop.charm=type;
        int cost=new[]{500,300,150}[type],signals=0;
        var bottles=(int[])s.Shop.vial.Clone();
        s.Run.coins=cost-1;
        s.Sound=x=>{if(x.name=="refuse")signals++;};
        Approach(s,p,ActionId.Relic,10,time:.57);
        Check(s.Run.coins==cost-1 && s.Shop.charm==type && signals==1 &&
              s.Price(s.Aim(p))==cost && s.Shop.vial.SequenceEqual(bottles),"Refused relic "+type);
        s.Coins(1);
        Press(s,p,Buttons.Interact,.5);
        Check(s.Run.coins==0 && p.Held?.kind==Kind.Relic && p.Held.variant==type &&
              s.Shop.vial.SequenceEqual(bottles) && s.Shop.charm<0 && signals==1,"Exact relic price "+cost);
        Approach(s,p,ActionId.Charms,0,South*2,time:.54);
        s.Coins(300);
        int k=bottles[4],price=s.Shop.price[k],meal=s.Shop.soupPrice[2];
        Approach(s,p,ActionId.Bottle,4,time:.5);
        Approach(s,p,ActionId.Soup,2,time:4.02);
        Check(s.Shop.price[k]==price+5 && s.Shop.soupPrice[2]==meal+1,"Potion and soup increments");
        PushButton(s,p);
        s.Advance(14.20);Land(s);
        s.state.enemies.Clear();
        if(success)
        {
            s.Raid.powered=true;PushButton(s,p);s.Advance(13.13);
        }
        else {s.Die(p);s.Advance(3);}
        Land(s);
        Check(!s.Away && s.Run.level==(success?2:1),"Return "+success);
        for(int i=0;i<1400 && s.Shop.charm!=type;i++)s.Restock();
        Approach(s,p,ActionId.Relic,10,click:false);
        Check(s.Price(s.Aim(p))==cost && s.Shop.price[k]==price+5 && s.Shop.soupPrice[2]==meal+1,
              "Restock "+type+" after "+success);
        Check(s.Save(),"Save after return");
        var data=JsonConvert.DeserializeObject<SaveGameData>(JsonConvert.SerializeObject(s.state.game));
        SaveIntegrity.Check(data,rules);
        var loaded=new Simulation(rules);loaded.Load(data,new Profile{id="guest0"});
        var q=loaded.Players[0];
        Approach(loaded,q,ActionId.Relic,10,click:false);
        Check(loaded.Price(loaded.Aim(q))==cost && loaded.Shop.price[k]==price+5 && loaded.Shop.soupPrice[2]==meal+1 &&
              loaded.Store.relics[0]?.variant==type,"Prices after reload");
    }

    static void FullWorkshop()
    {
        WorkshopSeries();
        for(int type=0;type<3;type++)foreach(bool ok in new[]{true,false})PriceAfterTrip(type,ok);
        Console.WriteLine("Expedition workshop: four 1-30 runs, all shelf positions, 60-90%, three relics after win/wipe/reload OK");
    }
}
