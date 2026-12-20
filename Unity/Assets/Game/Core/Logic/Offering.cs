using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    public sealed partial class ExpeditionState
    {
        public Item toy;
        public int carrier,lastCarrier,installedBy;
        public long angryUntil,placed;
        public V lastKnown;
    }
    public sealed partial class Simulation
    {
        public int Hunted => !Away || Raid.powered ? 0 : Raid.carrier!=0 ? Raid.carrier :
            Raid.angryUntil>Now?Raid.lastCarrier:0;
        partial void Populate()
        {
            Raid.toy=Run.New(Kind.Toy,Plan.beast);
            MakeEnemies();
            ResetDiscovery();
        }
        partial void MakeEnemies();
        partial void ResetDiscovery();
        partial void ChestFocus(PlayerState p,ref Focus focus);
        partial void OpenLock(PlayerState p,int chest);
        partial void SummonBoss(PlayerState p);
        partial void FieldFocus(PlayerState p,ref Focus focus)
        {
            if(Raid.toy!=null && p.Bag.carry==null)
                focus.Test(ActionId.Toy,Plan.pile,Plan.toy.WithY(.348f),.418f,"Pile"+Plan.pile,-.13f,rules.test.toyReach);
            if(!Raid.powered)
                focus.Test(ActionId.Pedestal,0,Plan.pedestal+V.Up*1.169f,1.012f,"Pedestal");
            if(p.Bag.carry?.kind!=Kind.Toy)
                focus.Test(ActionId.Resurrect,0,Plan.Console,.763f,"Arcade");
            if(p.Bag.carry==null)ChestFocus(p,ref focus);
        }
        partial void FieldAction(PlayerState p,Target target)
        {
            switch(target.key)
            {
                case ActionId.Toy:
                    if(Raid.toy==null || !p.Bag.Add(Raid.toy,StackSize))return;
                    SpecialPickup(p,Raid.toy);
                    p.from=Plan.toy;p.itemTime=DrawTime;
                    Raid.toy=null;break;
                case ActionId.Pedestal:
                    if(Raid.powered)return;
                    if(p.Held?.kind!=Kind.Toy || p.Held.variant!=Plan.beast)
                    {
                        p.Tell("Нужна рогатая игрушка из кучи");return;
                    }
                    var toy=p.Bag.Take();
                    p.Begin(Pose.Insert,Seconds("insert"),-3,toy);
                    p.destination=Plan.pedestal+1.238f*V.Up;
                    Raid.placed=Now;Raid.powered=true;Raid.installedBy=p.Id;
                    Raid.lastCarrier=Raid.carrier=0;
                    Cue("power",Plan.pedestal+V.Up,p,Plan.beast);
                    Cue("wakeLift",Layout.Gate);
                    var links=new List<int>();
                    for(int i=0;i<Plan.links.Length;i++)links.Add(i);
                    Raid.dice.Shuffle(links);
                    foreach(var i in links)
                    {
                        if(Plan.revision>=rules.test.collapseCount)break;
                        Collapse(i);
                    }
                    SummonBoss(p);
                    break;
                case ActionId.Resurrect:UseArcade(p,target.center);break;
                case ActionId.Treasure:OpenLock(p,target.index);break;
            }
        }
        partial void SpecialPickup(PlayerState p,Item item)
        {
            if(!Away || item.kind!=Kind.Toy)return;
            Raid.carrier=Raid.lastCarrier=p.Id;Raid.lastKnown=p.p;
            Raid.angryUntil=0;
            Cue("hunt",p.p,p,Plan.beast);
            TrackCarrier(p);
        }
        partial void TrackCarrier(PlayerState p);
        partial void SpecialDrop(PlayerState p,Drop d)
        {
            if(!Away || d.item.kind!=Kind.Toy)return;
            Raid.carrier=0;Raid.lastCarrier=p.Id;Raid.lastKnown=p.p;
            Raid.angryUntil=Now+Ticks(rules.factory.huntSeconds);
        }
        partial void RestoreDrop(Drop d)
        {
            if(!Away || d.item.kind!=Kind.Toy)return;
            d.p=Plan.toy+Plan.ToyLook*.956f;d.velocity=default;
        }
    }
}
