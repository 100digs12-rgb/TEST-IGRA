using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    // All fractional shares survive until the final integer apportionment. Shuffle before stable ordering
    // implements the draw at equal remainders without giving low player IDs a persistent advantage.
    public static class SealShares
    {
        public static bool Assign(IList<PlayerState> team,int total,double threshold,ref Dice random)
        {
            if(team.Count==0 || total<0)throw new ArgumentException("Неверная награда");
            double sum=0;
            foreach(var p in team) {sum+=p.merit;p.guaranteed=false;p.share=0;p.reward=0;}
            var order=new List<int>();
            for(int i=0;i<team.Count;i++)order.Add(i);
            random.Shuffle(order);
            if(sum<=0)
            {
                for(int j=0;j<order.Count;j++)team[order[j]].reward=total/team.Count+(j<total%team.Count?1:0);
                return true;
            }
            int budget=total;
            foreach(var p in team)
            {
                p.share=p.merit/sum;
                p.guaranteed=p.share>=threshold;
                if(p.guaranteed){p.reward=1;budget--;}
            }
            if(budget<0)throw new ArgumentException("Мало печатей для гарантий");
            var rest=new double[team.Count];
            int left=budget;
            for(int i=0;i<team.Count;i++)
            {
                var p=team[i];
                double amount=p.share*budget;
                int integer=(int)Math.Floor(amount);
                rest[i]=p.merit>0?amount-integer:-1;
                p.reward+=integer;left-=integer;
            }
            for(int i=0;i<left;i++)
            {
                int best=order[0];
                foreach(int j in order)if(rest[j]>rest[best])best=j;
                team[best].reward++;
                rest[best]=-1;
            }
            return false;
        }
    }

    public sealed partial class Simulation
    {
        public int SealCount(int level,int group)=>Field.seals+Field.sealsPerPlayer*Math.Clamp(group,1,10)+
            Math.Clamp(level,1,Field.maxLevelScale)-1;
        public bool BattleActive=>Away && Raid.boss!=0 && !Raid.vanquished && Beast?.Alive==true;
        partial void CountWound(PlayerState p,double amount)
        {
            if(!BattleActive || !InArena(p.p))return;
            p.missingInBattle+=amount;
        }
        partial void CountSupport(PlayerState target,PlayerState source,double amount)
        {
            if(!BattleActive || target.missingInBattle<=0)return;
            double n=Math.Min(target.missingInBattle,amount);
            target.missingInBattle-=n;
            if(source==null || source==target)return;
            source.helped+=100d*n/target.MaxHP(rules);
            source.recovered+=n;
        }
        partial void CountRevival(PlayerState donor,PlayerState target)
        {
            if(!BattleActive || Array.IndexOf(donor.helpedOnce,target.Id)>=0)return;
            int n=donor.helpedOnce.Length;
            Array.Resize(ref donor.helpedOnce,n+1);
            donor.helpedOnce[n]=target.Id;
            donor.revivals++;
        }

        partial void Felled(Enemy enemy,PlayerState source)
        {
            if(!Away || Raid.boss!=enemy.id || Raid.vanquished)return;
            Raid.vanquished=true;
            Raid.remains=enemy.p+enemy.facing*.729f;
            enemy.actionRate=1;
            enemy.pace=0;enemy.shove=default;enemy.frozen=enemy.slowed=0;
            enemy.since=Now;enemy.due=Now+Ticks(Field.deathSeconds);
            enemy.nextRumble=Now+Ticks(1);
            enemy.stepCount=0;
            Cue("totter",enemy.p,source,enemy.variant);
        }
        void DeathPlay(Enemy enemy)
        {
            if(Raid.settled)return;
            if(Now>=enemy.nextRumble && enemy.stepCount<4)
            {
                enemy.stepCount++;
                enemy.nextRumble=enemy.since+Ticks(enemy.stepCount+1);
                switch(enemy.stepCount)
                {
                    case 1:Cue("knees",enemy.p,null,enemy.id);break;
                    case 2:Cue("rupture",enemy.Chest-V.Up*.77f,null,enemy.id);break;
                    case 3:Cue("shrink",enemy.Center,null,enemy.id);break;
                    case 4:Cue("squeak",Raid.remains,null,enemy.variant);break;
                }
            }
            if(Now<enemy.due)return;
            Order(enemy,Mind.Waiting);
            Distribute(enemy);
        }

        void Distribute(Enemy e)
        {
            if(Raid.settled)return;
            var team=new List<PlayerState>(Raid.participants);
            foreach(int id in Raid.roster)
            {
                var p=state.Player(id);
                if(p==null)continue;
                p.merit=100*p.dealt*Raid.participants/e.maximum+p.helped+Field.reviveScore*p.revivals;
                team.Add(p);
            }
            if(team.Count==0)return;
            Raid.seals=SealCount(Raid.level,Raid.participants);
            Raid.even=SealShares.Assign(team,Raid.seals,Math.Round(Field.sealShare,6),ref Raid.dice);
            Raid.settled=true;Raid.resultAt=Now;
            foreach(var p in team)p.raidSeals+=p.reward;
            Cue("seals",Raid.remains,null,Raid.seals);
        }
    }
}
