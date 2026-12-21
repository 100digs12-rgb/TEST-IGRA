#if ABYSS_QA
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Abyss.Core;

namespace Abyss.Inspection
{
    // Long regression walks. The only output to the game is an Intent, as for an ordinary player.
    // No item, money, position, damage, timer, camera or world writes are made by this driver.
    internal sealed partial class Traveller
    {
        readonly Simulation s;
        readonly PlayerState p;
        readonly Rules r;
        readonly List<V> path=new List<V>();
        public Action<string> note;
        public string action {get;private set;}
        public bool foundWeapon,killed,usedPotion,forged;
        public int boxes,goals,bossHits;
        public double travelled;
        V previous;
        public Traveller(Simulation sim,int id)
        {
            s=sim;p=s.state.Player(id);r=s.rules;previous=p.p;
        }
        void Say(string act)
        {
            action=act;
            note?.Invoke(act);
        }
        void Expect(bool condition,string name)
        {
            if(!condition)throw new InvalidOperationException(name+" | "+Details());
        }
        public string Details()
        {
            var a=s.Aim(p);
            return FormattableString.Invariant($"{s.state.clock:F2}s  {action}  hp={p.record.hp:F2} loc={p.p} {p.pose} {p.panel} aim={a?.key}/{a?.index} {p.Held?.Name(r)} {p.notice} carry={p.Bag.carry?.id} grab={p.grabbedBy} {s.Lift.stage} L{s.Run.level} boss={s.Beast?.mind}/{s.Beast?.hp}");
        }
        Intent Still()=>new Intent{yaw=p.yaw,pitch=p.pitch};
        Intent Look(V target,Buttons held=0,Buttons tap=0)
        {
            V d=target-p.Eye(r);
            return new Intent{yaw=d.Heading,pitch=Math.Clamp(d.Pitch,-81,82),held=held,down=tap};
        }
        IEnumerable<Intent> Stay(float seconds)
        {
            var end=s.Now+s.Ticks(seconds);
            while(s.Now<end)yield return Still();
        }
        IEnumerable<Intent> Press(V mark,ActionId expected,int index=-1)
        {
            while(p.Busy)yield return Still();
            var view=Look(mark);
            for(int i=0;i<5;i++)yield return view;
            var target=s.Aim(p);
            Expect(target?.key==expected && (index<0 || target.index==index),"Перед взаимодействием "+expected+" "+index);
            view.down=view.held=Buttons.Interact;
            yield return view;
            yield return Still();
        }
        int BestWeapon()
        {
            int best=-1;
            double power=0;
            for(int i=0;i<3;i++)
            {
                var item=p.Bag.slots[i].Top;
                if(item?.Staff!=true)continue;
                var shot=new Shot(r,item.weapon);
                double dps=shot.Direct/shot.Interval;
                if(dps>power){best=i;power=dps;}
            }
            return best;
        }
        static Buttons Choose(int i)=>(Buttons)((int)Buttons.Slot1<<i);
        V Spot(Enemy e)
        {
            switch(e.breed)
            {
                case Breed.Beast:return e.Exposed?e.Chest:e.Head;
                case Breed.Clown:
                    if(e.captive!=0 || e.mind==Mind.Extend)return V.Lerp(e.Shoulder,e.hand,.65f);
                    return e.Box?e.Center:e.Spring;
                case Breed.Drummer:return e.p+V.Up*.563f;
                case Breed.Mouse:return e.p+V.Up*(.199f+e.Hop);
                default:return e.Center;
            }
        }
        Enemy Near(float reach,bool boss=false)
        {
            Enemy pick=null;
            V from=p.Eye(r);
            float best=float.MaxValue;
            foreach(var e in s.state.enemies)
            {
                if(!e.Alive || e.Dummy || e.Boss!=boss || e.Box)continue;
                V point=Spot(e);float d=V.Distance(from,point);
                if(d>reach || d>=best || !s.map.Visible(from,point))continue;
                pick=e;best=d;
            }
            return pick;
        }
        Intent March(V direction,bool run,bool fight,Enemy prefer=null)
        {
            direction=direction.Flat;
            var order=new Intent{yaw=direction.Sqr>0?direction.Heading:p.yaw,pitch=-6};
            int weapon=BestWeapon();
            if(p.grabbedBy>=0 && p.Bag.carry!=null && !p.Busy){order.down=Buttons.Drop;return order;}
            if(fight && p.Bag.carry==null && weapon>=0)
            {
                var spell=new Shot(r,p.Bag.slots[weapon].Top.weapon);
                var other=Near(spell.Range-.21f);
                var lockOn=other??prefer;
                if(lockOn!=null)
                {
                    order=Look(Spot(lockOn),Buttons.Fire);
                    if(lockOn.Boss)bossHits++;
                }
                if(weapon!=p.Bag.active && !p.Busy)order.down|=Choose(weapon);
            }
            if(direction.Sqr>.0001f)
            {
                V local=direction.Turn(-order.yaw).Unit;
                order.forward=Abs(local.z)>.38268f?Sign(local.z):0;
                order.strafe=Abs(local.x)>.38268f?Sign(local.x):0;
                // Rounding to eight keyboard directions during combat can aim a step into a door
                // jamb. Look down the route and walk through, then acquire the enemy again.
                if(s.Away && (order.held&Buttons.Fire)!=0 && prefer==null)
                {
                    var step=new V(order.strafe,0,order.forward).Turn(order.yaw).Unit*.174f;
                    if(V.Planar(s.map.Slide(p.p,step,s.Height(p),s.Radius),p.p)<.079f)
                    {
                        order.yaw=direction.Heading;order.pitch=-5;
                        order.forward=1;order.strafe=0;
                        order.held&=~Buttons.Fire;
                    }
                }
                if(run && !p.exhausted && p.record.stamina>(prefer==null?7:2))order.held|=Buttons.Run;
            }
            return order;
        }
        IEnumerable<Intent> Walk(V to,float radius=.16f,bool fight=true,bool run=true)
        {
            int next=0;
            long update=0;
            V last=p.p;long check=s.Now;
            Walker:
            while(V.Planar(p.p,to)>radius || Abs(p.p.y-to.y)>.62f)
            {
                Expect(p.Alive,"Гибель при переходе к "+to);
                if(s.Now-check>s.Ticks(4.5f))
                {
                    if(V.Planar(last,p.p)<=.34f && p.stun<=0 && p.grabbedBy<0)
                    {
                        var nearby=s.map.solids.Where(b=>b.Touches(p.p,1.53f)).Select(b=>b.id+" "+b.c+" / "+b.h);
                        var input=p.input;
                        var deltaIn=new V(input.strafe,0,input.forward).Turn(input.yaw);
                        Expect(false,"Остановка перед "+to+" via "+(next<path.Count?path[next].ToString():"direct")+
                            " from "+last+" input "+deltaIn+" terrain "+s.map.Terrain(p.p)+" last solids: "+string.Join(", ",nearby));
                    }
                    last=p.p;check=s.Now;
                }
                V goal=to;
                if(s.Away)
                {
                    if(s.Now>=update)
                    {
                        next=0;update=s.Now+s.Ticks(1.13f);
                        Expect(s.Routes.Find(p.p,to,path),"Нет маршрута "+to);
                    }
                    while(next<path.Count && V.Planar(p.p,path[next])<=.29f)next++;
                    if(next<path.Count)
                    {
                        while(next+1<path.Count && s.Routes.Straight(p.p,path[next+1],s.Radius+.068f,s.Height(p)))next++;
                        if(!s.Routes.Straight(p.p,to,s.Radius+.02f,s.Height(p)))goal=path[next];
                    }
                }
                float len=V.Planar(p.p,goal);
                V delta=p.p-previous;
                if(delta.Sqr<1)travelled+=delta.Length;
                previous=p.p;
                yield return March(goal-p.p,run && len>.84f,fight && (V.Planar(p.p,to)>1.24f || p.grabbedBy>=0));
                if(s.Away && p.grabbedBy>=0)update=0;
            }
            if(!p.grounded){yield return Still();goto Walker;}
        }
        IEnumerable<Intent> Start()
        {
            Say("Лавка");
            int j=Array.IndexOf(s.Shop.vial,0);
            if(j<0)j=4;
            V bottle=s.StationPoint(ActionId.Bottle,j);
            foreach(var cmd in Walk(new V(4.38f,0,-2.62f)))yield return cmd;
            foreach(var cmd in Walk(bottle.WithY(0)-V.Right*1.65f))yield return cmd;
            foreach(var cmd in Press(bottle,ActionId.Bottle,j))yield return cmd;
            while(p.Busy)yield return Still();
            Expect(p.Held?.kind==Kind.Potion,"Покупка");
            Say("Зелье");
            var use=Still();use.down=Buttons.Fire;yield return use;
            foreach(var cmd in Stay(2.05f))yield return cmd;
            usedPotion=p.record.upgrades.Sum()==1;Expect(usedPotion,"Применение зелья");
            yield return new Intent{yaw=p.yaw,down=Buttons.Slot1};
            Say("Подготовка");
            foreach(var cmd in Walk(new V(1.25f,0,-2.51f)))yield return cmd;
        }
        IEnumerable<Intent> Lift(bool down)
        {
            Say(down?"Посадка":"Уход к лифту");
            if(!s.Away && !s.Layout.InCabin(p.p))
            {
                foreach(var cmd in Walk(new V(1.25f,0,3.55f)))yield return cmd;
            }
            foreach(var cmd in Walk(s.Layout.Cabin,.36f))yield return cmd;
            foreach(var cmd in Walk(s.Layout.At("Lift",-.076f,1.976f),.135f))yield return cmd;
            var aim=Look(s.Layout.LiftButton,Buttons.Interact);
            Say(down?"Спуск":"Эвакуация");
            var start=s.Now;
            while(s.Lift.stage==Passage.Ground)
            {
                Expect(s.Now-start<s.Ticks(12) && p.Alive,"Кнопка лифта");
                yield return aim;
            }
            while(s.Lift.stage!=Passage.Ground)
            {
                Expect(p.Alive && s.Now-start<s.Ticks(55),"Поездка");
                if(!down && !s.Lift.Locked)yield return March(default,false,true);
                else yield return Still();
            }
            Expect(down==s.Away,"Не прибыли");
        }
        IEnumerable<Intent> Forge()
        {
            Say("Подвал");
            foreach(var waypoint in new[]{new V(1.25f,0,-2.45f),new V(-8.48f,0,-2.45f),
                new V(-8.48f,0,-5.4f),new V(-1.65f,-3.2f,-5.4f),
                new V(-1.65f,s.Layout.lower,-1.4f),new V(-5.09f,s.Layout.lower,-1.4f)})
                foreach(var cmd in Walk(waypoint,.18f))yield return cmd;
            var table=s.StationPoint(ActionId.Forge);
            foreach(var cmd in Walk(table.WithY(s.Layout.lower)-V.Forward*1.62f,.166f))yield return cmd;
            var it=p.Bag.slots[BestWeapon()].Top;
            Expect(p.record.seals>=s.ForgeCost(it) && s.ForgeCost(it)>0,"Материалы для ковки");
            int start=it.weapon.level;
            int attempts=0;
            while(it.weapon.level==start && p.record.seals>=s.ForgeCost(it))
            {
                Say("Ковка "+(++attempts));
                foreach(var cmd in Press(table,ActionId.Forge))yield return cmd;
                Expect(p.panel==Panel.Forge,"Вход в кузницу");
                foreach(var cmd in Stay(.64f))yield return cmd;
                yield return new Intent{choice=Choice.Smith,item=it.id,yaw=p.yaw,pitch=p.pitch};
                foreach(var cmd in Stay(s.Seconds("forge")+.24f))yield return cmd;
                Expect(attempts<10,"Завершение ковки");
            }
            forged=it.weapon.level>start;
        }
    }
}
#endif
