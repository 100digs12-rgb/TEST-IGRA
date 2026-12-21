using System;
using System.Collections.Generic;
using Newtonsoft.Json;
namespace Abyss.Core
{
    public enum Prize : byte { None, Staff, Payout, Jackpot, Skin, Trick }

    [Serializable] public sealed class Treasure
    {
        public int id,yaw,rarity,freed,owner,opener,coins,skin;
        public float arc;
        public long begin,release,miss,press,opened;
        public Prize result;
        public V p;
        public Item staff;
        public bool paid,bit,found;
        [JsonIgnore] public long audible;
        [JsonIgnore] public bool Open=>result!=Prize.None;
        [JsonIgnore] public V Front=>V.Look(yaw);
        [JsonIgnore] public V Clasp=>p+V.Up*.532f+Front*.486f;
        [JsonIgnore] public string Volume=>"Vault"+id;
        public void Block(Space space)=>space.Add(Volume,p+V.Up*.544f,new V(1.38f,1.088f,1.014f),yaw);
        public float Angle(Rules r,double tick)
        {
            double laps=(tick-begin)/(r.player.step_hz*Math.Round(r.factory.lockTurn[rarity],5));
            return (float)((laps-Math.Floor(laps))*360);
        }
        public bool OnArc(Rules r,double tick)=>MathF.Abs(V.Wrap(Angle(r,tick)-arc))<=r.factory.lockArc[rarity]*.5f+.0001f;
        public int Need(Rules r)=>r.factory.latches[rarity];
    }

    public sealed partial class ExpeditionState
    {
        public List<Treasure> boxes=new List<Treasure>();
        public int removed;
    }

    // Placement and all rolls are made by the host. A retry of the floor keeps the original reward budget.
    public static class Loot
    {
        public static int Count(ExpeditionRules rules,ref Dice dice,int group)
        {
            int n=0;
            for(int i=0;i<group;i++)
                foreach(var chance in rules.treasureChance)
                {
                    if(!dice.Percent(chance))break;
                    n++;
                }
            return n;
        }
        public static int Select(int[] weights,int roll)
        {
            if(roll<0)throw new ArgumentOutOfRangeException(nameof(roll));
            for(int i=0;i<weights.Length;i++)if((roll-=weights[i])<0)return i;
            throw new ArgumentOutOfRangeException(nameof(roll));
        }
        public static bool Furnish(ExpeditionState raid,Space space,ExpeditionRules rules,int count)
        {
            if(count==0)return true;
            var preferred=new List<(V p,int yaw)>();
            var reserve=new List<(V p,int yaw)>();
            var central=new List<(V p,int yaw)>();
            var lofts=new List<(V p,int yaw)>();
            var f=raid.plan;
            foreach(var cell in f.cells)
            {
                if(cell.index==f.entrance || cell.index==f.chamber)continue;
                if(cell.hall==Hall.Gallery && !f.ThroughGallery(cell) && !f.SortingGallery(cell))
                {
                    int side=cell.ClosedSide(cell.design);
                    lofts.Add((cell.Rim(side,GalleryLayout.ChestOffset,Architect.DeckHeight,GalleryLayout.Inset),
                        (side*90+270)%360));
                }
                for(int s=0;s<4;s++)
                {
                    int yaw=(s*90+180)%360;
                    if(cell.hall==Hall.Gallery && cell.ClosedSide(cell.design)==s)continue;
                    var inner=cell.Local(s,2.18f,0,2.117f);
                    if(!space.Blocked(inner,2.14f,.923f) && V.Planar(f.toy,inner)>2.72f)central.Add((inner,yaw));
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        for(int k=0;k<4;k++)
                        {
                            float inset=k==0?1.12f:k==1?1.91f:k==2?2.89f:cell.Side(s)-2.79f;
                            V pt=cell.Rim(s,sign*(k==0?2.97f:2.79f),0,inset);
                            if(space.Blocked(pt,2,.945f) || V.Planar(f.toy,pt)<2.82f ||
                               !Architect.ClearLane(space,pt+V.Look(yaw)*1.31f,cell.p,.51f,2))continue;
                            if(k<2)preferred.Add((pt,yaw));else reserve.Add((pt,yaw));
                        }
                    }
                }
            }
            raid.dice.Shuffle(preferred);raid.dice.Shuffle(reserve);preferred.AddRange(reserve);preferred.AddRange(central);
            // A loft replaces a floor slot. Keep the roll independent of prize rarity.
            var placement=new Dice(f.seed);
            if(lofts.Count>0 && placement.Percent(GalleryLayout.LoftChance))
                preferred.Insert(0,lofts[placement.Roll(lofts.Count)]);
            foreach(var spot in preferred)
            {
                bool near=false;
                V approach=spot.p+V.Look(spot.yaw)*1.31f;
                foreach(var old in raid.boxes)
                    if(V.Distance(old.p,spot.p)<2.13f || V.Distance(old.p,approach)<1.46f ||
                        V.Distance(old.p+old.Front*1.31f,spot.p)<1.46f){near=true;break;}
                if(near)continue;
                var box=new Treasure{id=raid.boxes.Count,p=spot.p,yaw=spot.yaw,rarity=Select(rules.rarityChance,raid.dice.Roll(100))};
                box.Block(space);
                raid.boxes.Add(box);
                if(raid.boxes.Count==count)return true;
            }
            return false;
        }
    }
}
