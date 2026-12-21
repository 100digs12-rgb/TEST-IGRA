using System;
using System.Linq;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public V StationPoint(ActionId key,int j=0)
        {
            return key switch {
                ActionId.Seat=>Layout.Seat(j)+V.Up*.715f,
                ActionId.Closet=>Layout.At("Closet",0,-.52f,1.44f),
                ActionId.Resurrect=>Layout.At("Arcade",0,-.49f,1.21f),
                ActionId.Arsenal=>Layout.At("Chest",0,-.59f,.646f),
                ActionId.Forge=>Layout.At("Forge",.191f,-.371f,1.126f),
                ActionId.Press or ActionId.TakePress=>Layout.At("Large",0,-.042f,Layout.Press.Bed+.106f),
                ActionId.Lever=>Layout.Press.Handle(Layout),
                ActionId.Bottle=>Layout.At("Vials",Layout.vials_x[j],-.089f,1.235f),
                ActionId.Relic=>Layout.At("Vials",Layout.relic_x,-.089f,1.234f),
                ActionId.Radio=>Layout.At("Vials",-.31f,.281f,1.712f),
                ActionId.Soup=>Layout.At("Soup",Layout.soup_x[j],Layout.bowl_rows_y[2],1.164f),
                ActionId.Meal=>Layout.Delivered(j)+V.Up*.086f,
                ActionId.Shelf=>Layout.Shelf("Stores",j)+V.Up*.205f,
                ActionId.Charms=>Layout.Shelf("Relics",j)+V.Up*.216f,
                ActionId.Lift=>Layout.LiftButton,
                _=>default
            };
        }
        public bool Taken(int seat) => Players.Exists(p=>p.connected && p.seat==seat);
        public string Busy => "Занято";
        partial void HomeFocus(PlayerState p,ref Focus f)
        {
            if(p.p.y>-2)
            {
                if(p.Bag.carry==null)
                {
                    for(int i=0;i<5;i++)
                    {
                        if(Taken(i))continue;
                        f.Test(ActionId.Seat,i,StationPoint(ActionId.Seat,i),.545f,Layout.SeatId(i));
                    }
                    var c=StationPoint(ActionId.Closet);
                    f.Test(ActionId.Closet,0,c,.98f,"Closet",blocked:state.cabinet!=0);
                    for(int i=0;i<Shop.ready.Length;i++)
                        if(Shop.ready[i]!=null)f.Test(ActionId.Meal,i,StationPoint(ActionId.Meal,i),.23f,"Soup",-.067f);
                    for(int j=0;j<3;j++)
                    {
                        if(Shop.soup[j]==0)continue;
                        bool busy=Shop.preparing!=null;
                        f.Test(ActionId.Soup,j,StationPoint(ActionId.Soup,j),.296f,"Soup",blocked:busy);
                        f.Test(ActionId.Soup,j,Layout.At("Soup",Layout.soup_x[j],-.565f,.87f),.207f,"Soup",blocked:busy);
                    }
                    for(int j=0;j<=10;j++)
                    {
                        bool charm=j==10;
                        if((charm?Shop.charm:Shop.vial[j])<0)continue;
                        var k=charm?ActionId.Relic:ActionId.Bottle;
                        f.Test(k,j,StationPoint(k,j),charm?.257f:.21f,"Vials");
                        f.Test(k,j,Layout.At("Vials",charm?Layout.relic_x:Layout.vials_x[j],-.57f,.87f),.166f,"Vials");
                    }
                    if(!Run.radio)f.Test(ActionId.Radio,0,StationPoint(ActionId.Radio),.252f,"Vials");
                }
                f.Test(ActionId.Resurrect,0,StationPoint(ActionId.Resurrect),.745f,"Arcade");
            }
            else if(p.Bag.carry==null)
            {
                var chest=StationPoint(ActionId.Arsenal);
                for(int j=-1;j<=1;j++)
                {
                    f.Test(ActionId.Arsenal,0,chest+V.Right*(j*.84f),.718f,"Chest");
                    f.Test(ActionId.Forge,0,StationPoint(ActionId.Forge)+V.Right*(j*.97f),.68f,"Forge",.08f,blocked:state.smith.Used);
                }
                for(int j=0;j<Store.supplies.Length;j++)
                    f.Test(ActionId.Shelf,j,StationPoint(ActionId.Shelf,j),.347f,"Stores");
                for(int j=0;j<Store.relics.Length;j++)
                    f.Test(ActionId.Charms,j,StationPoint(ActionId.Charms,j),.35f,"Relics",-.23f,other:"Forge");
                if(Store.press!=null)
                {
                    for(int j=-1;j<=1;j++)
                        f.Test(ActionId.Lever,0,Layout.Press.Handle(Layout,0,j),.221f,"Large",-.05f,
                            blocked:state.press.Used,other:"Bench");
                    f.Test(ActionId.Lever,0,V.Lerp(StationPoint(ActionId.Lever),
                        Layout.At("Large",Layout.Press.X,Layout.Press.Z,Layout.Press.Height),.56f),.194f,"Large",-.05f,
                            blocked:state.press.Used,other:"Bench");
                }
                var press=Store.press==null?ActionId.Press:ActionId.TakePress;
                for(int j=-3;j<=3;j++)
                    f.Test(press,0,StationPoint(press)+V.Forward*(j*.36f),Store.press==null?.464f:.307f,"Large",
                        blocked:state.press.Used,other:"Bench");
            }
        }

        partial void Station(PlayerState p,Target t)
        {
            if(Away || t==null)return;
            if(LastCall){p.Tell("Лифт уже отправляется");return;}
            int k=t.index;
            if(t.blocked){p.Tell(t.key==ActionId.Soup?"Повар занят":Busy);return;}
            switch(t.key)
            {
                case ActionId.Meal:TakeBowl(p,k);break;
                case ActionId.Radio:case ActionId.Bottle:case ActionId.Relic:case ActionId.Soup: Buy(p,t);break;
                case ActionId.Shelf:case ActionId.Charms: Shelf(p,t.zone,k);break;
                case ActionId.Seat:Sit(p,k);break;
                case ActionId.Resurrect:UseArcade(p,t.center);break;
                case ActionId.TakePress:case ActionId.Lever:case ActionId.Press: RunPress(p,t);break;
                case ActionId.Closet:
                    if(state.cabinet!=0){p.Tell(Busy);return;}
                    state.cabinet=p.Id;p.panel=Panel.Closet;
                    Cue("menu",p.p,p);break;
                case ActionId.Arsenal:
                    p.panel=Panel.Arsenal;
                    p.panelDelay=(1-state.chestOpen)*Seconds("open");
                    Cue("open",t.center,p);break;
                case ActionId.Forge:
                    if(state.smith.Used)return;
                    p.panel=Panel.Forge;
                    Cue("menu",t.center,p);break;
            }
        }
        partial void UseArcade(PlayerState p,V where);
        partial void ArcadeFrame(float dt);
        partial void MenuChoice(PlayerState p,Intent i)
        {
            if(Away || Lift.Locked || LastCall || p.Busy || p.Seated || p.Bag.carry!=null)return;
            if(p.panel==Panel.Arsenal){Arsenal(p,i);return;}
            if(p.panel==Panel.Forge && i.choice==Choice.Smith){Forge(p,i.item);return;}
            if(p.panel!=Panel.Closet || i.choice!=Choice.Dress || state.cabinet!=p.Id)return;
            int skin=i.arg,team=i.arg2;
            if(skin<0 || skin>=5 || (p.skins&(1<<skin))==0){Refuse(p,"Облик ещё закрыт");return;}
            if(team<0 || team>=rules.player.teams.Length || ColorTaken(team,p.Id)){Refuse(p,"Этот цвет уже занят");return;}
            p.panel=Panel.None;p.from=p.p;
            p.destination=Layout.At("Closet",0,-.43f);
            p.gesture=skin;p.Begin(Pose.Dress,Seconds("closet"),team);
            Cue("closet",p.destination,p);
        }

        void Sit(PlayerState p,int seat)
        {
            if(Taken(seat) || !p.grounded)return;
            p.seat=seat;
            p.from=p.p;p.destination=Layout.Seat(seat);
            p.seatYaw=V.Wrap(180-Layout.zones[Layout.SeatId(seat)][3]);
            p.input.yaw=p.pending.yaw=p.yaw=p.seatYaw;
            p.pitch=p.pending.pitch=p.input.pitch=0;
            p.Begin(Pose.Sit,Seconds("sit"),seat);
            Cue("sit",p.p,p);
        }
        public bool FreePosition(V v,int except=0)
        {
            if(map.Blocked(v,rules.player.body_m[0],Radius))return false;
            foreach(var other in Players)
                if(other.Id!=except && other.connected && other.Alive && V.Distance(v,other.p)<Radius*2)return false;
            return true;
        }
        partial void StandUp(PlayerState p)
        {
            if(!p.Seated || p.pose==Pose.Sit || p.pose==Pose.Stand)return;
            V start=Layout.Seat(p.seat);
            V to=FreePosition(p.from,p.Id)?p.from:start;
            bool found=false;
            for(int j=0;j<3 && !found;j++)
            foreach(float a in new[]{0,26,-26,45,-45,72,-72})
            {
                var goal=start+V.Look(p.seatYaw+a)*(1.003f+.37f*j);
                if(!FreePosition(goal,p.Id))continue;
                to=goal;found=true;break;
            }
            if(to.Equals(start)) {p.Tell("Нужно место, чтобы встать");return;}
            p.from=p.p;p.destination=to;
            p.Begin(Pose.Stand,Seconds("stand"));
            Cue("stand",to,p);
        }

        void Forge(PlayerState p,int id)
        {
            if(state.smith.Used){Refuse(p,Busy);return;}
            var weapon=InBag(p.record,id);
            int cost=ForgeCost(weapon);
            if(cost==0){Refuse(p,"Посох нельзя улучшить");return;}
            if(p.record.seals<cost){Refuse(p,"Не хватает Печатей Бездны");return;}
            state.smith=new Machine{operatorId=p.Id,weaponId=id,chance=Odds(),quote=cost};
            p.record.seals-=cost;
            p.Begin(Pose.Hammer,Seconds("forge"),0,weapon);
            Stance(p,Layout.At("Forge",.079f,-1.106f));
            Close(p);Cue("forge",StationPoint(ActionId.Forge),p);
            Mark();
        }
        void Smith(float dt)
        {
            var job=state.smith;
            if(!job.Used)return;
            float prev=job.time;
            job.time+=dt;
            var p=state.Player(job.operatorId);
            var record=Run.records.Find(q=>q.id==job.operatorId);
            var item=InBag(record,job.weaponId);
            var anvil=StationPoint(ActionId.Forge);
            if(prev<rules.player.events_s.@break && job.time>=rules.player.events_s.@break)
                Cue("seal",anvil,p);
            foreach(float moment in rules.player.events_s.hit)
            {
                if(prev>=moment || job.time<moment)continue;
                job.hits++;
                Cue("hammer",anvil,p,job.hits);
                if(job.hits!=3 || item==null) continue;
                job.success=Run.dice.Roll(100)+1<=job.chance;
                if(job.success)item.weapon.level++;
                p?.Tell(job.success?"Посох усилен  ·  ур. "+item.weapon.level:"Без изменений",3.1f);
                Cue(job.success?"upgradeStaff":"steady",anvil,p,item.weapon.rarity);
                Mark();
            }
            if(job.time+.00002f>=Seconds("forge"))
            {
                state.smith=new Machine();Mark();
            }
        }
        void RunPress(PlayerState p,Target t)
        {
            if(state.press.Used)return;
            if(t.key==ActionId.Press)
            {
                if(Store.press!=null)return;
                if(!IsForged(p.Held)){p.Tell(p.Held?.Cursed==true?"Проклятый посох переработать нельзя":"Выберите посох");return;}
                Store.press=p.Bag.Take();
                state.press=new Machine{quote=Salvage(Store.press)};
                p.destination=t.center;
                p.Begin(Pose.Insert,Seconds("place"),-1,Store.press);
                Cue("reels",t.center,p);Mark();return;
            }
            if(Store.press==null)return;
            if(t.key==ActionId.TakePress)
            {
                if(!p.Bag.Add(Store.press,StackSize)){Refuse(p,"Инвентарь заполнен");return;}
                p.from=StationPoint(ActionId.TakePress);p.Begin(Pose.Catch,rules.test.pickupSeconds,-1,Store.press);
                Store.press=null;state.press=new Machine();
                Cue("pickup",t.center,p);Mark();return;
            }
            if(t.key!=ActionId.Lever)return;
            state.press=new Machine{operatorId=p.Id,weaponId=Store.press.id,quote=Salvage(Store.press)};
            p.Begin(Pose.Press,Seconds("Large"));
            Stance(p,Layout.At("Large",Layout.Press.X,Layout.Press.Stance).WithY(Layout.lower));
            Cue("lever",t.center,p);Mark();
        }
        void Stance(PlayerState p,V position)
        {
            p.from=p.p;
            p.destination=p.p;
            if(!p.grounded || MathF.Abs(position.y-p.p.y)>.07f)return;
            if(FreePosition(position,p.Id))p.destination=position;
        }
        void Compress(float dt)
        {
            var job=state.press;
            job.time=Min(30,job.time+dt);
            if(!job.Used)return;
            var p=state.Player(job.operatorId);
            if(job.time+.00002f>=Seconds("Large") && Store.press?.id==job.weaponId && !job.success)
            {
                job.success=true;
                var at=StationPoint(ActionId.Press);
                Cue("crush",at,p,Store.press.weapon.rarity);
                Store.press=null;Coins(job.quote,p);
                Cue("coins",Layout.At("Large",0,-.506f,.112f),p,job.quote);
            }
            if(job.time+.00002f>=Seconds("Large")+Seconds("return_press"))
            {
                state.press=new Machine();Mark();
                Cue("returnPress",StationPoint(ActionId.Press),p);
            }
        }

        partial void Operate(float dt)
        {
            if(Shop.preparing!=null)
            {
                float old=Shop.service;
                Shop.service+=dt;
                if(old<rules.player.events_s.fill && Shop.service>=rules.player.events_s.fill)
                    Cue("ladle",Layout.At("Pot"));
                if(Shop.service+.00002f>=Seconds("serve"))
                {
                    int slot=Shop.mealIndex;
                    Shop.ready[slot]=Shop.preparing;
                    Shop.preparing=null;
                    Cue("ready",Layout.Delivered(slot),state.Player(Shop.owner));
                    Shop.service=0;Mark();
                }
            }
            Shop.reacting=Dec(Shop.reacting,dt);
            if(Shop.reacting==0)Shop.reaction=0;
            bool chest=Players.Exists(q=>q.connected && q.panel==Panel.Arsenal);
            state.chestOpen=To(state.chestOpen,chest?1:0,dt/Seconds(chest?"open":"close"));
            Smith(dt);Compress(dt);ArcadeFrame(dt);
        }

        partial void StationFrame(PlayerState p,float before,float dt)
        {
            bool done=p.poseTime+.00002f>=p.duration;
            switch(p.pose)
            {
                case Pose.Press:
                case Pose.Hammer:
                    if(p.from.Equals(p.destination) || !p.grounded)break;
                    V goal=V.Lerp(p.from,p.destination,V.Smooth(p.poseTime/(p.pose==Pose.Press?.177f:.342f)));
                    V next=map.Slide(p.p,(goal-p.p).Flat,Height(p),Radius);
                    if(FreePosition(next,p.Id))p.p=next;
                    break;
                case Pose.Sit:
                case Pose.Stand:
                    p.p=V.Lerp(p.from,p.destination,V.Smooth(p.Phase));
                    if(done)
                    {
                        p.p=p.destination;
                        if(p.pose==Pose.Stand)p.seat=-1;
                    }
                    break;
                case Pose.Dress:
                    float time=p.poseTime;
                    p.p=V.Lerp(p.from,p.destination,V.Smooth((time-.51f)/.58f)*(1-V.Smooth((time-2.084f)/.515f)));
                    if(!p.committed && time>=rules.player.events_s.color)
                    {
                        p.record.skin=p.gesture;p.record.team=p.poseArg;p.committed=true;Mark();
                    }
                    if(done)
                    {
                        p.p=p.from;state.cabinet=0;p.itemTime=DrawTime;Mark();
                    }
                    break;
            }
        }
    }
}
