#if ABYSS_QA
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Abyss.Core;

namespace Abyss.Inspection
{
    internal sealed partial class Traveller
    {
        IEnumerable<Intent> CheckChest(Treasure c)
        {
            Say("К сундуку "+c.id);
            foreach(var cmd in Walk(c.p+c.Front*1.275f,.147f))yield return cmd;
            foreach(var cmd in Press(c.Clasp,ActionId.Treasure,c.id))yield return cmd;
            Say("Замок "+c.Need(r));
            long started=s.Now;
            bool last=false;
            while(!c.Open)
            {
                Expect(s.Now-started<s.Ticks(28) && p.Alive,"Взлом");
                if(p.lockId<0){yield return Look(c.Clasp,Buttons.Interact,Buttons.Interact);continue;}
                bool hit=!last && c.OnArc(r,s.Now) && c.OnArc(r,s.Now+3);
                yield return Look(c.Clasp,0,hit?Buttons.Interact:0);
                last=hit;
            }
            Say("Открыт "+c.result);
            boxes++;
            while(!c.paid)yield return Still();
            if(c.staff!=null)
            {
                var drop=s.FindDrop(c.staff.id);
                Expect(drop!=null,"Появление оружия");
                while(!drop.resting && s.Now-c.opened<s.Ticks(3.21f))yield return Look(drop.p);
                if(V.Planar(drop.p,p.p)<.48f)
                {
                    var pass=drop.p.WithY(p.p.y)-c.Front*.817f;
                    foreach(var cmd in Walk(pass,.213f,false,false))yield return cmd;
                }
                else if(V.Planar(drop.p,p.p)>1.56f)
                {
                    foreach(var cmd in Walk(drop.p.WithY(p.p.y),1.25f,false))yield return cmd;
                }
                foreach(var cmd in Press(drop.p,ActionId.Pickup,c.staff.id))yield return cmd;
                Expect(p.Held?.id==c.staff.id,"Подбор оружия");
                foundWeapon=true;Say(c.staff.Name(r));
            }
            foreach(var cmd in Stay(.45f))yield return cmd;
        }
        IEnumerable<Intent> Offering()
        {
            Say("Поиск по рисункам");
            foreach(var cmd in Walk(s.Plan.toy.WithY(0)+s.Plan.ToyLook*1.359f,.162f))yield return cmd;
            Say("Куча "+s.Plan.pile);
            foreach(var cmd in Press(s.Plan.toy.WithY(.348f),ActionId.Toy))yield return cmd;
            Expect(p.Bag.carry!=null && s.Hunted==p.Id,"Игрушка");
            Say("Погоня");
            goals++;
            V near=s.Plan.pedestal-V.Look(s.Plan.frame*90)*1.744f;
            long start=s.Now;
            while(true)
            {
                foreach(var cmd in Walk(near,.153f))
                {
                    if(p.Bag.carry==null && p.grabbedBy<0)break;
                    yield return cmd;
                }
                if(p.Bag.carry!=null)break;
                Expect(s.Now-start<s.Ticks(160) && p.Alive,"Повторный захват");
                var toy=s.Drops.FirstOrDefault(d=>d.item.kind==Kind.Toy);
                Expect(toy!=null,"Возврат игрушки");
                while(!toy.resting && toy.wait>0)yield return Still();
                foreach(var cmd in Walk(toy.p.WithY(0),.94f))yield return cmd;
                foreach(var cmd in Press(toy.p,ActionId.Pickup,toy.item.id))yield return cmd;
            }
            foreach(var cmd in Press(s.Plan.pedestal+V.Up*1.169f,ActionId.Pedestal))yield return cmd;
            Expect(s.Power && s.Raid.installedBy==p.Id,"Питание");
            Say("Постамент");
            while(p.Busy)yield return Look(s.Plan.pedestal+V.Up*1.3f);
        }
        IEnumerable<Intent> Duel()
        {
            var e=s.Beast;
            Say("Дуэль "+r.factory.beasts[e.variant]);
            V center=s.Plan.Arena.p;
            var before=s.Now;
            int way=1;
            float lastHP=(float)e.hp;
            long lastHit=s.Now;
            V blocked=p.p;long checkedAt=s.Now;
            while(!s.Raid.vanquished)
            {
                Expect(p.Alive && s.Now-before<s.Ticks(162) && s.InArena(p.p),"Дуэль");
                if((float)e.hp<lastHP){lastHit=s.Now;lastHP=(float)e.hp;}
                Expect(s.Now-lastHit<s.Ticks(18),"Нет попаданий");
                V away=(p.p-e.p).Flat;
                float d=away.Length;
                V polar=(p.p-center).Flat;
                float radius=polar.Length;
                bool care=e.attack==6 && (e.mind==Mind.Prime || e.mind==Mind.Charge);
                V tangent=polar.Unit.Turn(90*way);
                V dir=tangent+polar.Unit*(.82f*(5.42f-radius));
                V pillar=(p.p-s.Plan.pedestal).Flat;
                if(pillar.Length<2.6f)dir+=pillar.Unit*(2.67f-pillar.Length)*2;
                if(d<5.4f && !e.Exposed)dir+=away.Unit*(5.4f-d)*.61f;
                if(care)
                {
                    var evade=e.facing.Turn(90);
                    if(V.Dot(evade,dir)<0)evade=-evade;
                    dir=evade-polar.Unit*Max(0,radius-6.1f)*.65f;
                }
                if(radius>7.23f)dir=-polar.Unit+.47f*tangent;
                if(s.Now-checkedAt>s.Ticks(1))
                {
                    if(V.Planar(blocked,p.p)<.371f)way=-way;
                    blocked=p.p;checkedAt=s.Now;
                }
                if(e.Exposed && d<8.5f && s.map.Visible(p.Eye(r),e.Chest))dir=default;
                yield return March(dir,care || (d<4.6f && !e.Exposed),true,e.Alive?e:null);
            }
            Say("Гибель босса");killed=true;
            while(!s.Raid.settled)yield return Look(e.p+V.Up*1.48f);
            Expect(p.raidSeals>0,"Награда");
            Say("Печати "+p.raidSeals);
            foreach(var cmd in Stay(.94f))yield return cmd;
        }
        public IEnumerable<Intent> Run(int layers=2,bool requireStaff=true,bool wipe=false)
        {
            Expect(p.Held?.Cursed==true,"Проклятый посох");
            foreach(var cmd in Start())yield return cmd;
            for(int i=1;i<=layers;i++)
            {
                int level=s.Run.level;
                foreach(var cmd in Lift(true))yield return cmd;
                Say("Прибытие "+i+" / "+s.Plan.seed+" / "+s.Raid.boxes.Count);
                var hold=Still();hold.held=Buttons.Map;
                foreach(var cmd in Stay(.61f))yield return hold;
                if(!foundWeapon)
                {
                    foreach(var c in s.Raid.boxes.OrderBy(q=>V.Planar(p.p,q.p)))
                    {
                        foreach(var cmd in CheckChest(c))yield return cmd;
                        if(foundWeapon)break;
                    }
                    if(requireStaff && (i==2 || layers==1))Expect(foundWeapon,"Не выпал посох");
                }
                foreach(var cmd in Offering())yield return cmd;
                if(i==2)
                    foreach(var cmd in Duel())yield return cmd;
                foreach(var cmd in Lift(false))yield return cmd;
                Expect(s.Run.level==level+1,"Повышение уровня");
                Say("На базе "+s.Run.level);
                foreach(var cmd in Stay(.75f))yield return cmd;
            }
            if(killed && foundWeapon)
            {
                foreach(var cmd in Forge())yield return cmd;
                Say(forged?"Оружие усилено":"Ковка завершена без успеха");
                foreach(var cmd in Stay(.8f))yield return cmd;
                if(wipe)
                {
                    foreach(var waypoint in new[]{new V(-5.09f,-4.4f,-1.4f),new V(-1.65f,-4.4f,-1.4f),
                        new V(-1.65f,-3.2f,-5.4f),new V(-8.48f,0,-5.4f),new V(-8.48f,0,-2.45f),new V(1.25f,0,-2.45f)})
                        foreach(var cmd in Walk(waypoint,.18f))yield return cmd;
                }
            }
            if(wipe)
            {
                int prior=s.Run.coins,level=s.Run.level;
                foreach(var cmd in Lift(true))yield return cmd;
                Say("Проверка поражения");
                var start=s.Now;
                while(p.Alive)
                {
                    Expect(s.Now-start<s.Ticks(100),"Монстры не добежали");
                    var e=s.state.enemies.Where(q=>q.Alive && !q.Box).OrderBy(q=>V.Planar(q.p,p.p)).First();
                    if(V.Planar(e.p,p.p)<=1.97f)yield return Look(e.Center);
                    else
                    {
                        Expect(s.Routes.Find(p.p,e.p,path),"Цель недоступна");
                        V goal=path.Find(v=>V.Planar(v,p.p)>.31f);
                        yield return March(goal-p.p,true,false);
                    }
                }
                while(s.Away || s.Lift.stage!=Passage.Ground)yield return Still();
                int expected=prior-(int)Math.Round(prior*.1,MidpointRounding.AwayFromZero);
                Expect(p.record.hp==1 && s.Run.level==level && s.Run.coins==expected,"Штраф");
                Say("После гибели");
                foreach(var cmd in Stay(.85f))yield return cmd;
            }
            Say("Финиш");
        }
    }
}
#endif
